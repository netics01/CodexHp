using System.IO;
using System.Runtime.InteropServices;
using CachedUsage = CodexHp.App.Infrastructure.ClaudeDesktopUsageSource.CachedUsage;

namespace CodexHp.App.Infrastructure;

// Chromium SQLCacheWal3 uses three SQLite shards. Never open a live WAL or create
// SQLite sidecars in Claude's profile. Cache only the parsed usage, not HTTP data.
internal sealed class ClaudeSqlUsageCache
{
    private const int MaxBytes = ChromiumBlockFileCache.MaxStreamBytes;
    private readonly Shard?[] shards = new Shard?[3];

    private sealed record Shard(string Path, DateTime Modified, long Length, string? Organization, CachedUsage? Usage);

    public static bool IsSqlCache(string directory)
    {
        var index = new FileInfo(Path.Combine(directory, "index"));
        if (!index.Exists || index.Length != "SQLCacheWal3"u8.Length)
        {
            return false;
        }

        using var stream = index.Open(FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        Span<byte> marker = stackalloc byte[12];
        stream.ReadExactly(marker);
        return marker.SequenceEqual("SQLCacheWal3"u8);
    }

    public CachedUsage? Read(string directory, string? organization, long nowUnixMs)
    {
        CachedUsage? latest = null;
        for (var i = 0; i < this.shards.Length; i++)
        {
            var file = new FileInfo(Path.Combine(directory, $"sqldb{i}"));
            try
            {
                if (!file.Exists || File.Exists(file.FullName + "-wal"))
                {
                    continue;
                }

                var prior = this.shards[i];
                if (prior is null || prior.Path != file.FullName || prior.Modified != file.LastWriteTimeUtc
                    || prior.Length != file.Length || prior.Organization != organization)
                {
                    // Hold a read-only snapshot stable for the lifetime of the immutable connection.
                    using var guard = file.Open(FileMode.Open, FileAccess.Read, FileShare.Read);
                    if (File.Exists(file.FullName + "-wal"))
                    {
                        continue;
                    }

                    var usage = ClaudeDesktopUsageSource.SelectLatest(ReadResponses(file.FullName, organization), nowUnixMs);
                    prior = new Shard(file.FullName, file.LastWriteTimeUtc, file.Length, organization, usage);
                    this.shards[i] = prior;
                }

                if (prior.Usage is { } candidate && (latest is null || candidate.ObservedUnixMs > latest.ObservedUnixMs))
                {
                    latest = candidate;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                or ChromiumCacheFormatException or InvalidDataException)
            {
                // A locked, incomplete or incompatible shard must not hide the other shards or history.
                this.shards[i] = null;
            }
        }

        return latest;
    }

    private static IEnumerable<ChromiumCachedResponse> ReadResponses(string path, string? organization)
    {
        const int readOnlyUri = 0x01 | 0x40;
        var uri = new Uri(path).AbsoluteUri + "?immutable=1";
        var result = sqlite3_open_v2(uri, out var db, readOnlyUri, 0);
        try
        {
            if (result != 0)
            {
                throw new ChromiumCacheFormatException("Cannot open the SQLite cache.");
            }

            const string query = """
                SELECT res_id, cache_key, body_end, head FROM resources
                WHERE doomed = 0 AND length(cache_key) <= 4096
                  AND cache_key GLOB '*https://claude.ai/api/organizations/*/usage*'
                """;
            foreach (var row in Rows(db, query))
            {
                var key = Marshal.PtrToStringUTF8(sqlite3_column_text(row, 1), sqlite3_column_bytes(row, 1));
                var length = sqlite3_column_int64(row, 2);
                if (key is null || !ClaudeDesktopUsageSource.MatchesUsageKey(key, organization)
                    || length is <= 0 or > MaxBytes || sqlite3_column_bytes(row, 3) is <= 0 or > MaxBytes)
                {
                    continue;
                }

                var metadata = new byte[sqlite3_column_bytes(row, 3)];
                Marshal.Copy(sqlite3_column_blob(row, 3), metadata, 0, metadata.Length);
                if (ChromiumBlockFileCache.TryParseResponseInfo(metadata) is { StatusCode: 200 } info
                    && ReadBody(db, sqlite3_column_int64(row, 0), (int)length) is { } body)
                {
                    yield return new ChromiumCachedResponse(key, info.ResponseUnixMs, info.StatusCode, info.Headers, body);
                }
            }
        }
        finally
        {
            if (db != 0) sqlite3_close(db);
        }
    }

    private static byte[]? ReadBody(nint db, long id, int length)
    {
        var body = new byte[length];
        var offset = 0;
        foreach (var row in Rows(db, $"SELECT start, end, blob FROM blobs WHERE res_id = {id} ORDER BY start"))
        {
            var size = sqlite3_column_bytes(row, 2);
            if (size <= 0 || size > length - offset || sqlite3_column_int64(row, 0) != offset
                || sqlite3_column_int64(row, 1) != offset + size)
            {
                return null;
            }

            Marshal.Copy(sqlite3_column_blob(row, 2), body, offset, size);
            offset += size;
        }

        return offset == length ? body : null;
    }

    private static IEnumerable<nint> Rows(nint db, string sql)
    {
        if (sqlite3_prepare_v2(db, sql, -1, out var statement, 0) != 0)
        {
            throw new ChromiumCacheFormatException("Unsupported SQLite cache schema.");
        }

        try
        {
            const int row = 100, done = 101;
            int result;
            while ((result = sqlite3_step(statement)) == row)
            {
                yield return statement;
            }

            if (result != done)
            {
                throw new ChromiumCacheFormatException("Cannot read the SQLite cache.");
            }
        }
        finally
        {
            sqlite3_finalize(statement);
        }
    }

    // Windows 11 ships SQLite. The app targets win-x64 exclusively.
    private const string SQLite = "winsqlite3.dll";
    [DllImport(SQLite)] private static extern int sqlite3_open_v2([MarshalAs(UnmanagedType.LPUTF8Str)] string path, out nint db, int flags, nint vfs);
    [DllImport(SQLite)] private static extern int sqlite3_close(nint db);
    [DllImport(SQLite)] private static extern int sqlite3_prepare_v2(nint db, [MarshalAs(UnmanagedType.LPUTF8Str)] string sql, int length, out nint statement, nint tail);
    [DllImport(SQLite)] private static extern int sqlite3_step(nint statement);
    [DllImport(SQLite)] private static extern int sqlite3_finalize(nint statement);
    [DllImport(SQLite)] private static extern nint sqlite3_column_text(nint statement, int column);
    [DllImport(SQLite)] private static extern long sqlite3_column_int64(nint statement, int column);
    [DllImport(SQLite)] private static extern int sqlite3_column_bytes(nint statement, int column);
    [DllImport(SQLite)] private static extern nint sqlite3_column_blob(nint statement, int column);
}
