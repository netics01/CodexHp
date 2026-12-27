using System.Buffers;
using System.IO;
using System.Text;
using System.Text.Json;

namespace CodexHp.App.Infrastructure;

// Keep decoded events only. An unterminated row is provisional: re-read it from its
// byte offset on append, including when a UTF-8 character was split across writes.
internal sealed class TokenFileCursorCache<T>(Func<ReadOnlyMemory<byte>, T?> parse) where T : struct
{
    private readonly Dictionary<string, CacheEntry> entries = new(StringComparer.OrdinalIgnoreCase);
    private readonly object sync = new();

    public void RemoveExcept(IReadOnlySet<string> activeFiles)
    {
        lock (this.sync)
        {
            foreach (var path in this.entries.Keys)
            {
                if (!activeFiles.Contains(path))
                {
                    this.entries.Remove(path);
                }
            }
        }
    }

    public IReadOnlyList<T> Read(string file)
    {
        lock (this.sync)
        {
            var info = new FileInfo(file);
            if (!info.Exists)
            {
                throw new FileNotFoundException("Token activity file is not available.", file);
            }

            this.entries.TryGetValue(file, out var entry);
            if (entry is not null && info.Length == entry.Length && info.LastWriteTimeUtc == entry.Modified)
            {
                return entry.Events;
            }

            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            var length = stream.Length;
            var append = entry is not null && length > entry.Length && info.LastWriteTimeUtc >= entry.Modified;
            var updated = this.ReadEvents(stream, length, info.LastWriteTimeUtc, append ? entry : null);
            this.entries[file] = updated;
            return updated.Events;
        }
    }

    private CacheEntry ReadEvents(FileStream stream, long length, DateTime modified, CacheEntry? previous)
    {
        stream.Position = previous?.ResumeOffset ?? 0;
        var events = new List<T>();
        var buffer = ArrayPool<byte>.Shared.Rent(64 * 1024);
        try
        {
            var pending = 0;
            var rowStart = stream.Position;
            while (stream.Position < length)
            {
                if (pending == buffer.Length)
                {
                    var larger = ArrayPool<byte>.Shared.Rent(checked(buffer.Length * 2));
                    buffer.CopyTo(larger, 0);
                    ArrayPool<byte>.Shared.Return(buffer, clearArray: true);
                    buffer = larger;
                }

                var count = (int)Math.Min(buffer.Length - pending, length - stream.Position);
                stream.ReadExactly(buffer.AsSpan(pending, count));
                var end = pending + count;
                var start = 0;
                var newline = Array.IndexOf(buffer, (byte)'\n', pending, count);
                while (newline >= 0)
                {
                    ParseRow(buffer.AsMemory(start, newline - start), rowStart);
                    rowStart += newline - start + 1;
                    start = newline + 1;
                    newline = Array.IndexOf(buffer, (byte)'\n', start, end - start);
                }

                pending = end - start;
                buffer.AsSpan(start, pending).CopyTo(buffer);
            }

            var prefix = previous?.CompleteCount ?? 0;
            var completeCount = prefix + events.Count;
            ParseRow(buffer.AsMemory(0, pending), rowStart);

            // Copy the unchanged prefix only once, and not at all for ignored rows.
            T[] snapshot;
            if (previous is not null && events.Count == 0 && prefix == previous.Events.Length)
            {
                snapshot = previous.Events;
            }
            else
            {
                snapshot = new T[prefix + events.Count];
                previous?.Events.AsSpan(0, prefix).CopyTo(snapshot);
                events.CopyTo(snapshot, prefix);
            }

            return new CacheEntry(length, modified, rowStart, completeCount, snapshot);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer, clearArray: true);
        }

        void ParseRow(ReadOnlyMemory<byte> row, long offset)
        {
            if (offset == 0 && row.Span.StartsWith(Encoding.UTF8.Preamble))
            {
                row = row[Encoding.UTF8.Preamble.Length..];
            }

            if (!row.IsEmpty && row.Span[^1] == '\r')
            {
                row = row[..^1];
            }

            try
            {
                if (!row.IsEmpty && parse(row) is { } value)
                {
                    events.Add(value);
                }
            }
            catch (JsonException)
            {
                // Malformed lines don't invalidate the rest of a session.
            }
        }
    }

    private sealed record CacheEntry(long Length, DateTime Modified, long ResumeOffset, int CompleteCount, T[] Events);
}
