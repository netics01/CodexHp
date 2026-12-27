using System.Text;
using CodexHp.App.Infrastructure;
using Xunit;

namespace CodexHp.App.Tests.Infrastructure;

public sealed class TokenFileCursorCacheTests : IDisposable
{
    private readonly string directory = Path.Combine(
        Path.GetTempPath(),
        "CodexHp.Tests",
        Guid.NewGuid().ToString("N"));

    public TokenFileCursorCacheTests()
    {
        Directory.CreateDirectory(this.directory);
    }

    [Fact]
    public void Read_reuses_snapshot_when_file_is_unchanged()
    {
        var file = this.FilePath();
        File.WriteAllText(file, "one" + Environment.NewLine);
        var cache = CreateCache();

        var first = cache.Read(file);
        var second = cache.Read(file);

        Assert.Equal(["one"], first);
        Assert.Same(first, second);
    }

    [Fact]
    public void Read_appends_only_new_complete_lines()
    {
        var file = this.FilePath();
        File.WriteAllText(file, "one" + Environment.NewLine);
        var cache = CreateCache();
        cache.Read(file);

        File.AppendAllText(file, "two" + Environment.NewLine);
        var lines = cache.Read(file);

        Assert.Equal(["one", "two"], lines);
    }

    [Fact]
    public void Read_appends_when_length_grows_without_a_last_write_time_change()
    {
        var file = this.FilePath();
        var firstLine = $"first-{Guid.NewGuid():N}";
        var staleLastWriteTime = DateTime.UtcNow.AddHours(-1);
        File.WriteAllText(file, firstLine + Environment.NewLine);
        File.SetLastWriteTimeUtc(file, staleLastWriteTime);
        var cache = CreateCache();
        var first = cache.Read(file);

        File.AppendAllText(file, "second" + Environment.NewLine);
        File.SetLastWriteTimeUtc(file, staleLastWriteTime);
        var second = cache.Read(file);

        Assert.Equal([firstLine, "second"], second);
        Assert.Same(first[0].Text, second[0].Text);
    }

    [Fact]
    public void Read_replaces_a_previous_unterminated_tail_when_it_is_completed()
    {
        var file = this.FilePath();
        File.WriteAllText(file, "one");
        var cache = CreateCache();

        Assert.Equal(["one"], cache.Read(file));
        File.AppendAllText(file, Environment.NewLine + "two");

        Assert.Equal(["one", "two"], cache.Read(file));
    }

    [Fact]
    public void Read_restarts_after_file_is_truncated()
    {
        var file = this.FilePath();
        File.WriteAllText(file, "first-long-line" + Environment.NewLine + "second" + Environment.NewLine);
        var cache = CreateCache();
        cache.Read(file);

        File.WriteAllText(file, "replacement" + Environment.NewLine);
        var lines = cache.Read(file);

        Assert.Equal(["replacement"], lines);
    }

    [Fact]
    public void Instance_scanner_replays_cached_lines_once_after_append()
    {
        var sessionDirectory = Path.Combine(this.directory, "sessions", "2026", "05", "25");
        Directory.CreateDirectory(sessionDirectory);
        var file = Path.Combine(sessionDirectory, "active.jsonl");
        File.WriteAllText(file, TokenCountLine("2026-05-25T15:17:55.000Z", 11) + Environment.NewLine);
        var scanner = new CodexTokenUsageScanner(
            new Dictionary<string, string> { ["CODEX_HOME"] = this.directory });
        var now = DateTimeOffset.Parse("2026-05-25T15:18:00.000Z").ToUnixTimeMilliseconds();

        Assert.Equal([0, 0, 11], scanner.ReadRecentTokenBuckets(now, 10, 3));
        File.AppendAllText(file, TokenCountLine("2026-05-25T15:17:56.000Z", 7) + Environment.NewLine);

        Assert.Equal([0, 0, 18], scanner.ReadRecentTokenBuckets(now, 10, 3));
    }

    [Fact]
    public void Parses_only_new_rows_and_releases_inactive_files()
    {
        var file = this.FilePath();
        File.WriteAllText(file, "first\nsecond\n");
        var parsed = 0;
        var cache = new TokenFileCursorCache<int>(row => { parsed++; return row.Length; });
        Assert.Equal([5, 6], cache.Read(file));
        File.AppendAllText(file, "third\n");
        Assert.Equal([5, 6, 5], cache.Read(file));
        Assert.Equal(3, parsed);
        cache.RemoveExcept(new HashSet<string>());
        Assert.Equal([5, 6, 5], cache.Read(file));
        Assert.Equal(6, parsed);
    }

    [Fact]
    public void Replays_a_partial_utf8_character_after_a_long_row_and_bom()
    {
        var file = this.FilePath();
        var row = new string('x', 200_000);
        File.WriteAllText(file, row + "\r\n", Encoding.UTF8);
        var bytes = Encoding.UTF8.GetBytes("한글\n");
        using (var stream = File.OpenWrite(file))
        {
            stream.Position = stream.Length;
            stream.Write(bytes.AsSpan(0, 2));
        }

        var cache = CreateCache();
        Assert.Equal(row, cache.Read(file)[0].Text);
        using (var stream = new FileStream(file, FileMode.Append))
        {
            stream.Write(bytes.AsSpan(2));
        }

        Assert.Equal([row, "한글"], cache.Read(file));
    }

    [Fact]
    public void Recalculates_the_window_and_completes_a_partial_json_event_once()
    {
        var sessions = Directory.CreateDirectory(Path.Combine(this.directory, "sessions"));
        var file = Path.Combine(sessions.FullName, "active.jsonl");
        var first = TokenCountLine("2026-05-25T15:17:55Z", 11);
        var next = TokenCountLine("2026-05-25T15:17:56Z", 7);
        File.WriteAllText(file, first + "\n" + next[..^1]);
        var scanner = new CodexTokenUsageScanner(new Dictionary<string, string> { ["CODEX_HOME"] = this.directory });
        var now = DateTimeOffset.Parse("2026-05-25T15:18:00Z").ToUnixTimeMilliseconds();

        Assert.Equal([0, 0, 11], scanner.ReadRecentTokenBuckets(now, 10, 3));
        File.AppendAllText(file, "}\n");
        Assert.Equal([0, 18, 0], scanner.ReadRecentTokenBuckets(now + 10_000, 10, 3));
        Assert.Equal([0, 0, 0], scanner.ReadRecentTokenBuckets(now + 30_000, 10, 3));
        Assert.Equal([18, 0, 0, 0], scanner.ReadRecentTokenBuckets(now + 30_000, 10, 4));
    }

    public void Dispose()
    {
        if (Directory.Exists(this.directory))
        {
            Directory.Delete(this.directory, recursive: true);
        }
    }

    private readonly record struct Row(string Text)
    {
        public static implicit operator Row(string text) => new(text);
    }

    private static TokenFileCursorCache<Row> CreateCache() =>
        new(row => new Row(Encoding.UTF8.GetString(row.Span)));

    private string FilePath() => Path.Combine(this.directory, "active.jsonl");

    private static string TokenCountLine(string timestamp, int totalTokens) =>
        "{\"timestamp\":\"" + timestamp + "\",\"type\":\"event_msg\",\"payload\":{\"type\":\"token_count\",\"info\":{\"last_token_usage\":{\"total_tokens\":" + totalTokens + "}}}}";
}
