using System.Text.Json;
using Xunit;

namespace CodexHp.App.Tests.Application;

public sealed class ReleaseConfigurationTests
{
    [Fact]
    public void Simulation_is_compiled_only_for_explicit_Development_flavor()
    {
        var project = System.Xml.Linq.XDocument.Parse(ReadRequiredRepositoryFile("src", "CodexHp.App", "CodexHp.App.csproj"));
        var symbolGroup = project.Root!.Elements("PropertyGroup").Single(group =>
            group.Element("DefineConstants")?.Value.Contains("CODEXHP_DEVELOPMENT") == true);
        Assert.Equal("'$(CodexHpBuildFlavor)' == 'Development'", symbolGroup.Attribute("Condition")!.Value);
        var exclusion = project.Descendants("Compile").Single(item => item.Attribute("Remove")?.Value == @"Development\**\*.cs");
        Assert.Equal("'$(CodexHpBuildFlavor)' != 'Development'", exclusion.Parent!.Attribute("Condition")!.Value);
        Assert.NotNull(project.Root.Elements("Target").Single(target => target.Attribute("Name")?.Value == "ValidateBuildFlavor"));
    }

    [Fact]
    public void Local_release_is_the_only_official_binary_source_and_enforces_publication_safeguards()
    {
        var repositoryRoot = FindCodexHpRoot();
        var localRelease = ReadRequiredRepositoryFile("scripts", "Publish-LocalRelease.ps1");
        var actionsReleasePath = Path.Combine(repositoryRoot, ".github", "workflows", "release.yml");

        Assert.False(File.Exists(actionsReleasePath));
        Assert.Contains("[switch]$AllowUnsignedRelease", localRelease, StringComparison.Ordinal);
        Assert.Contains("git status --porcelain=v1 --untracked-files=all", localRelease, StringComparison.Ordinal);
        Assert.Contains("refs/remotes/origin/main", localRelease, StringComparison.Ordinal);
        Assert.Contains("Build-Installer.ps1", localRelease, StringComparison.Ordinal);
        Assert.Contains("Stage-Release.ps1", localRelease, StringComparison.Ordinal);
        Assert.Contains("gh release create", localRelease, StringComparison.Ordinal);
        Assert.Contains("gh release download", localRelease, StringComparison.Ordinal);
        Assert.Contains("Get-FileHash", localRelease, StringComparison.Ordinal);
        Assert.Contains("ProductVersion", localRelease, StringComparison.Ordinal);
        Assert.Contains("CodexHp-Setup-$version-x64.exe", localRelease, StringComparison.Ordinal);
        Assert.Contains("CodexHp-Portable-$version-x64.exe", localRelease, StringComparison.Ordinal);
        Assert.Contains("SHA256SUMS.txt", localRelease, StringComparison.Ordinal);
        Assert.Contains("/VERYSILENT", localRelease, StringComparison.Ordinal);
        Assert.Contains("/TASKS=autostart", localRelease, StringComparison.Ordinal);
        Assert.DoesNotContain("WINDOWS_SIGNING_CERTIFICATE_BASE64", localRelease, StringComparison.Ordinal);
        Assert.DoesNotContain("signtool.exe", localRelease, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Build_uses_the_newest_installed_stable_dotnet_11_sdk()
    {
        using var global = JsonDocument.Parse(ReadRequiredRepositoryFile("global.json"));
        var sdk = global.RootElement.GetProperty("sdk");
        var minimum = Version.Parse(sdk.GetProperty("version").GetString()!);

        Assert.Equal(11, minimum.Major);
        Assert.Equal(0, minimum.Minor);
        Assert.Equal("latestFeature", sdk.GetProperty("rollForward").GetString());
        Assert.False(sdk.GetProperty("allowPrerelease").GetBoolean());
    }

    [Fact]
    public void Local_release_pins_the_installer_compiler_and_derives_assets_from_the_project_version()
    {
        var localRelease = ReadRequiredRepositoryFile("scripts", "Publish-LocalRelease.ps1");

        Assert.Contains("$requiredInnoSetupVersion = '6.7.3'", localRelease, StringComparison.Ordinal);
        Assert.Contains("Resolve-InnoSetupCompiler.ps1", localRelease, StringComparison.Ordinal);
        Assert.Contains("-CompilerPath $CompilerPath -RequiredVersion $requiredInnoSetupVersion", localRelease, StringComparison.Ordinal);
        Assert.Contains("$tag = \"v$version\"", localRelease, StringComparison.Ordinal);
        Assert.Contains("CodexHp-Setup-{version}-x64.exe", localRelease, StringComparison.Ordinal);
        Assert.Contains("CodexHp-Portable-{version}-x64.exe", localRelease, StringComparison.Ordinal);
        Assert.Contains(".Replace('{version}', $version)", localRelease, StringComparison.Ordinal);
    }

    [Fact]
    public void Local_release_builds_an_official_flavor_before_staging_release_assets()
    {
        var localRelease = ReadRequiredRepositoryFile("scripts", "Publish-LocalRelease.ps1");
        var verification = ReadRequiredRepositoryFile("scripts", "Verify-Core.ps1");

        Assert.Contains("$sdkVersion = Get-CheckedCommandOutput $dotnet @('--version')", localRelease, StringComparison.Ordinal);
        Assert.Contains("& $verifyScript -BuildFlavor Official -ExpectedSdkVersion $sdkVersion", localRelease, StringComparison.Ordinal);
        Assert.Contains(".Replace('{sdkVersion}', $sdkVersion)", localRelease, StringComparison.Ordinal);
        Assert.Contains("[ValidateSet('Development', 'Official')]", verification, StringComparison.Ordinal);
        Assert.Contains("-p:CodexHpBuildFlavor=$BuildFlavor", verification, StringComparison.Ordinal);
    }

    [Fact]
    public void Local_release_normalizes_padded_installer_product_versions_before_validating_them()
    {
        var localRelease = ReadRequiredRepositoryFile("scripts", "Publish-LocalRelease.ps1");

        Assert.Contains("$ActualVersion = $ActualVersion.Trim()", localRelease, StringComparison.Ordinal);
    }

    [Fact]
    public void Local_release_marks_process_shutdown_before_installation_so_failures_restore_the_installed_build()
    {
        var localRelease = ReadRequiredRepositoryFile("scripts", "Publish-LocalRelease.ps1");

        Assert.Contains(
            "$applicationProcessesStopped = $true\r\n    Stop-CodexHpProcesses\r\n    $downloadedInstallerPath",
            localRelease,
            StringComparison.Ordinal);
        Assert.Contains(
            "if ($applicationProcessesStopped) {\r\n        Restore-InstalledApplicationAfterFailure",
            localRelease,
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Publish-LocalRelease.ps1")]
    [InlineData("Update-InstalledCodexHp.ps1")]
    public void Download_cleanup_runs_in_finally_for_only_the_created_directory(string script)
    {
        var workflow = ReadRequiredRepositoryFile("scripts", script);
        var cleanup = workflow[workflow.LastIndexOf("finally {", StringComparison.Ordinal)..];
        Assert.Contains("$createdDownload = New-Item -ItemType Directory -Path $downloadDirectory", workflow, StringComparison.Ordinal);
        Assert.Contains("if ($createdDownload)", cleanup, StringComparison.Ordinal);
        Assert.Contains("'Remove-CodexHpDownload.ps1') -Directory $createdDownload.FullName", cleanup, StringComparison.Ordinal);
    }

    [Fact]
    public void Release_staging_requires_signatures_by_default_with_an_explicit_unsigned_override()
    {
        var staging = ReadRequiredRepositoryFile("scripts", "Stage-Release.ps1");

        Assert.Contains("[switch]$AllowUnsignedRelease", staging, StringComparison.Ordinal);
        Assert.Contains("Get-AuthenticodeSignature", staging, StringComparison.Ordinal);
        Assert.Contains("if (-not $AllowUnsignedRelease", staging, StringComparison.Ordinal);
        Assert.Contains("Signature status", staging, StringComparison.Ordinal);
        Assert.Contains("Staging an explicitly approved unsigned release", staging, StringComparison.Ordinal);
        Assert.Contains("CodexHp-Setup-$version-x64.exe", staging, StringComparison.Ordinal);
        Assert.Contains("CodexHp-Portable-$version-x64.exe", staging, StringComparison.Ordinal);
        Assert.Contains("SHA256SUMS.txt", staging, StringComparison.Ordinal);
    }

    [Fact]
    public void WinGet_generation_uses_a_signed_inno_user_installer_and_paired_locales()
    {
        var generator = ReadRequiredRepositoryFile("scripts", "New-WinGetManifest.ps1");
        var localRelease = ReadRequiredRepositoryFile("scripts", "Publish-LocalRelease.ps1");

        Assert.Contains("Get-AuthenticodeSignature", generator, StringComparison.Ordinal);
        Assert.Contains("[switch]$AllowUnsignedDevelopmentBuild", generator, StringComparison.Ordinal);
        Assert.Contains("if (-not $AllowUnsignedDevelopmentBuild", generator, StringComparison.Ordinal);
        Assert.Contains("$packageIdentifier = 'netics01.CodexHp'", generator, StringComparison.Ordinal);
        Assert.Contains("$manifestVersion = '1.12.0'", generator, StringComparison.Ordinal);
        Assert.Contains("InstallerType: inno", generator, StringComparison.Ordinal);
        Assert.Contains("Scope: user", generator, StringComparison.Ordinal);
        Assert.Contains("{4B302CDD-065E-4C2F-A0CD-DC430E4B03A8}_is1", generator, StringComparison.Ordinal);
        Assert.Contains("PackageLocale: en-US", generator, StringComparison.Ordinal);
        Assert.Contains("PackageLocale: ko-KR", generator, StringComparison.Ordinal);
        Assert.DoesNotContain("New-WinGetManifest.ps1", localRelease, StringComparison.Ordinal);
        Assert.DoesNotContain("winget validate", localRelease, StringComparison.Ordinal);
    }

    [Fact]
    public void Readme_pair_discloses_unsigned_GitHub_distribution()
    {
        var english = ReadRequiredRepositoryFile("README.md");
        var korean = ReadRequiredRepositoryFile("README.ko.md");

        Assert.Contains("The release has no Authenticode signature", english, StringComparison.Ordinal);
        Assert.Contains("Download only from this repository", english, StringComparison.Ordinal);
        Assert.Contains("현재 릴리스는 Authenticode 코드 서명이 없습니다", korean, StringComparison.Ordinal);
        Assert.Contains("이 저장소에서만 내려받으세요", korean, StringComparison.Ordinal);
    }

    [Fact]
    public void Continuous_integration_runs_the_repository_verification_entrypoint()
    {
        var workflow = ReadRequiredRepositoryFile(".github", "workflows", "verify.yml");

        Assert.Contains("scripts/Verify-Core.ps1", workflow, StringComparison.Ordinal);
        Assert.Contains("windows-latest", workflow, StringComparison.Ordinal);
        Assert.DoesNotContain("gh release create", workflow, StringComparison.Ordinal);
        Assert.DoesNotContain("contents: write", workflow, StringComparison.Ordinal);
    }

    private static string ReadRequiredRepositoryFile(params string[] segments)
    {
        var path = Path.Combine([FindCodexHpRoot(), .. segments]);
        Assert.True(File.Exists(path), $"Required release file is missing: {path}");
        return File.ReadAllText(path);
    }

    private static string FindCodexHpRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "CodexHp.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("Unable to locate the CodexHp repository root.");
    }
}
