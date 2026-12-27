using System.Diagnostics;
using CodexHp.App.Application;
using CodexHp.App.Infrastructure;
using Xunit;

namespace CodexHp.App.Tests.Infrastructure;

public sealed class BundleCacheCleanupTests : IDisposable, IDiagnosticLogger
{
    private readonly string temp = Path.Combine(Path.GetTempPath(), "CodexHp.Tests", Guid.NewGuid().ToString("N"));
    private readonly List<string> recycled = [];
    private readonly List<string> warnings = [];
    private string Root => Path.Combine(this.temp, ".net", "CodexHp");
    private readonly string active;

    public BundleCacheCleanupTests()
    {
        this.active = this.CreateBundle("active000001");
    }

    [Fact]
    public void Recycles_only_known_old_bundles_and_protects_the_running_one()
    {
        var old = this.CreateBundle("old-cache_01");
        var legacy = this.CreateLegacy("old-cache_02");
        this.CreateBundle("not-a-bundle-name");
        var mixed = this.CreateBundle("old-cache_03");
        File.WriteAllText(Path.Combine(mixed, "other.dll"), "unrelated");
        var unknown = this.CreateLegacy("old-cache_04");
        Directory.CreateDirectory(Path.Combine(unknown, "personal"));

        this.Clean();

        Assert.Equal(new[] { old, legacy }.Order(), this.recycled.Order());
        Assert.Empty(this.warnings);
    }

    [Fact]
    public void Protects_the_installed_version_when_a_different_build_is_running()
    {
        var installed = this.CreateBundle("installed001");
        var version = FileVersionInfo.GetVersionInfo(Path.Combine(installed, "CodexHp.dll")).ProductVersion;
        Assert.NotNull(version);

        this.Clean(version);

        Assert.Empty(this.recycled);
    }

    [Fact]
    public void Requires_an_identified_active_cache_and_skips_newer_directories()
    {
        this.CreateLegacy("old-cache_01");
        BundleCacheCleanup.Clean(this.Root, this.temp, null, DateTime.MaxValue, this.recycled.Add, this);
        BundleCacheCleanup.Clean(this.Root, this.active, null, DateTime.MinValue, this.recycled.Add, this);
        File.Delete(Path.Combine(this.active, "CodexHp.runtimeconfig.json"));
        this.Clean();

        Assert.Empty(this.recycled);
    }

    [Fact]
    public void A_locked_file_or_failed_recycle_does_not_prevent_other_cleanup()
    {
        var locked = this.CreateLegacy("old-cache_01");
        var rejected = this.CreateLegacy("old-cache_02");
        var eligible = this.CreateLegacy("old-cache_03");
        using var handle = File.OpenRead(Path.Combine(locked, "PenImc_cor3.dll"));

        BundleCacheCleanup.Clean(this.Root, this.active, null, DateTime.MaxValue, path =>
        {
            if (path == rejected) throw new IOException("Recycle Bin unavailable");
            this.recycled.Add(path);
        }, this);

        Assert.Equal([eligible], this.recycled);
        Assert.Equal(2, this.warnings.Count);
        Assert.True(Directory.Exists(rejected));
    }

    private void Clean(string? protectedVersion = null) =>
        BundleCacheCleanup.Clean(this.Root, this.active, protectedVersion, DateTime.MaxValue, this.recycled.Add, this);

    private string CreateLegacy(string name)
    {
        var directory = Directory.CreateDirectory(Path.Combine(this.Root, name));
        File.WriteAllBytes(Path.Combine(directory.FullName, "PenImc_cor3.dll"), []);
        return directory.FullName;
    }

    private string CreateBundle(string name)
    {
        var directory = this.CreateLegacy(name);
        File.Copy(typeof(BundleCacheCleanup).Assembly.Location, Path.Combine(directory, "CodexHp.dll"));
        foreach (var file in new[] { "CodexHp.deps.json", "CodexHp.runtimeconfig.json", "DirectWriteForwarder.dll" })
        {
            File.WriteAllBytes(Path.Combine(directory, file), []);
        }

        return directory;
    }

    void IDiagnosticLogger.Log(DiagnosticLevel level, string component, string message, Exception? exception)
    {
        if (level == DiagnosticLevel.Warning) this.warnings.Add(message);
    }

    public void Dispose() => Directory.Delete(this.temp, recursive: true);
}
