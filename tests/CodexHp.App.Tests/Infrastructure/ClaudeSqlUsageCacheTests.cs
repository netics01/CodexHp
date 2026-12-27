using System.Runtime.InteropServices;
using CodexHp.App.Application;
using CodexHp.App.Infrastructure;
using Xunit;

namespace CodexHp.App.Tests.Infrastructure;

public sealed class ClaudeSqlUsageCacheTests : IDisposable, IDiagnosticLogger
{
    private const long Now = 1_792_000_000_000;
    private readonly string root = Path.Combine(Path.GetTempPath(), "CodexHp.Tests", Guid.NewGuid().ToString("N"), "캐시 #1");
    private readonly ClaudeDesktopUsageSource source;
    private string Cache => Path.Combine(this.root, "Cache", "Cache_Data");
    private int warnings;

    public ClaudeSqlUsageCacheTests()
    {
        Directory.CreateDirectory(this.Cache);
        File.WriteAllBytes(Path.Combine(this.Cache, "index"), "SQLCacheWal3"u8.ToArray());
        File.WriteAllText(Path.Combine(this.root, "plan-usage-history.json"),
            """{"samples":[{"t":1791999900000,"org":"work","u":{"fh":25,"sd":20}}]}""");
        this.source = new ClaudeDesktopUsageSource([this.root], this);
    }

    [Fact]
    public void Reads_the_newest_complete_usage_across_shards_without_modifying_files()
    {
        this.WriteShard(0, Now - 5000, 55);
        File.WriteAllBytes(Path.Combine(this.Cache, "sqldb1"), [0, 1, 2]);
        this.WriteShard(2, Now - 2000, 91);
        var before = Directory.GetFiles(this.Cache).ToDictionary(p => p, File.GetLastWriteTimeUtc);

        var snapshot = this.source.Read(Now);

        Assert.NotNull(snapshot);
        Assert.Equal("cache", snapshot.Source);
        Assert.Equal(9, snapshot.SessionRemainingPercent);
        Assert.Equal(87, snapshot.WeeklyRemainingPercent);
        Assert.Equal(Now - 2000, snapshot.ObservedUnixMs);
        Assert.True(snapshot.WeeklyResetUnixMs > Now);
        Assert.Equal(before, Directory.GetFiles(this.Cache).ToDictionary(p => p, File.GetLastWriteTimeUtc));
    }

    [Fact]
    public void A_locked_database_or_wal_falls_back_silently_then_retries()
    {
        var path = this.WriteShard(0, Now, 40);
        using (File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            Assert.Equal("history", this.source.Read(Now)?.Source);
        }

        File.WriteAllBytes(path + "-wal", [1]);
        Assert.Equal("history", this.source.Read(Now)?.Source);
        File.Delete(path + "-wal");
        Assert.Equal(60, this.source.Read(Now)?.SessionRemainingPercent);
        Assert.Equal(0, this.warnings);
    }

    [Fact]
    public void Ignores_gaps_and_wrong_organizations_and_refreshes_changed_shards()
    {
        var path = this.WriteShard(0, Now, 75, gap: 1);
        Assert.Equal("history", this.source.Read(Now)?.Source);
        File.Delete(path);
        this.WriteShard(0, Now, 30);
        File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddMinutes(-1));
        Assert.Equal(70, this.source.Read(Now)?.SessionRemainingPercent);
    }

    private string WriteShard(int shard, long time, int percent, int gap = 0)
    {
        var path = Path.Combine(this.Cache, $"sqldb{shard}");
        var head = Convert.ToHexString(ChromiumCacheFixture.CreateMetadata(time,
            "HTTP/1.1 200 OK\r\ncontent-encoding: zstd", 3));
        var body = ChromiumCacheFixture.Zstd($$$"""
            {"five_hour":{"utilization":{{{percent}}}},"seven_day":{"utilization":13,"resets_at":"2026-12-31T00:00:00Z"}}
            """);
        var key = "1/0/https://claude.ai/api/organizations/";
        var sql = $"""
            CREATE TABLE resources(res_id INTEGER PRIMARY KEY,cache_key TEXT,body_end INTEGER,head BLOB,doomed INTEGER);
            CREATE TABLE blobs(res_id INTEGER,start INTEGER,end INTEGER,blob BLOB);
            INSERT INTO resources VALUES(1,'{key}other/usage',{body.Length},X'{head}',0);
            INSERT INTO resources VALUES(2,'{key}work/usage?skip_spend=1',{body.Length},X'{head}',0);
            INSERT INTO resources VALUES(3,'{key}work/usage',{body.Length},X'{head}',1);
            INSERT INTO blobs VALUES(1,0,{body.Length},X'{Convert.ToHexString(body)}');
            INSERT INTO blobs VALUES(3,0,{body.Length},X'{Convert.ToHexString(body)}');
            INSERT INTO blobs VALUES(2,{8 + gap},{body.Length},X'{Convert.ToHexString(body[8..])}');
            INSERT INTO blobs VALUES(2,0,8,X'{Convert.ToHexString(body[..8])}');
            """;
        Assert.Equal(0, sqlite3_open(path, out var db));
        try
        {
            Assert.Equal(0, sqlite3_exec(db, sql, 0, 0, 0));
        }
        finally
        {
            sqlite3_close(db);
        }

        return path;
    }

    void IDiagnosticLogger.Log(DiagnosticLevel level, string component, string message, Exception? exception) => this.warnings++;

    public void Dispose() => Directory.Delete(Path.GetDirectoryName(this.root)!, recursive: true);

    [DllImport("winsqlite3.dll")] private static extern int sqlite3_open([MarshalAs(UnmanagedType.LPUTF8Str)] string path, out nint db);
    [DllImport("winsqlite3.dll")] private static extern int sqlite3_exec(nint db, [MarshalAs(UnmanagedType.LPUTF8Str)] string sql, nint callback, nint arg, nint error);
    [DllImport("winsqlite3.dll")] private static extern int sqlite3_close(nint db);
}
