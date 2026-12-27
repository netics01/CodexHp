using System.Diagnostics;
using System.IO;
using CodexHp.App.Application;
using Microsoft.VisualBasic.FileIO;

namespace CodexHp.App.Infrastructure;

internal static class BundleCacheCleanup
{
    private static readonly HashSet<string> LegacyFiles = new(StringComparer.OrdinalIgnoreCase)
    {
        "D3DCompiler_47_cor3.dll", "PenImc_cor3.dll", "PresentationNative_cor3.dll",
        "vcruntime140_cor3.dll", "wpfgfx_cor3.dll",
    };

    public static void Run(IDiagnosticLogger logger)
    {
        try
        {
            if (!Environment.UserInteractive || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DOTNET_BUNDLE_EXTRACT_BASE_DIR")))
            {
                return;
            }

            // Only clean the standard extraction tree when this process actually loaded
            // its application assembly there. Framework-dependent builds do nothing.
            using var process = Process.GetCurrentProcess();
            var module = process.Modules.Cast<ProcessModule>().FirstOrDefault(m =>
                string.Equals(m.ModuleName, "CodexHp.dll", StringComparison.OrdinalIgnoreCase));
            if (module is null || Path.GetDirectoryName(module.FileName) is not { } active) return;

            var root = Path.Combine(Path.GetTempPath(), ".net", "CodexHp");
            var installed = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs", "CodexHp", "CodexHp.exe");
            var protectedVersion = File.Exists(installed) && !Same(installed, Environment.ProcessPath)
                ? FileVersionInfo.GetVersionInfo(installed).ProductVersion
                : null;

            Clean(root, active, protectedVersion, process.StartTime.ToUniversalTime(), path =>
                FileSystem.DeleteDirectory(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin,
                    UICancelOption.ThrowException), logger);
        }
        catch (Exception error)
        {
            logger.Log(DiagnosticLevel.Warning, "BundleCache", "Skipped extraction cache cleanup.", error);
        }
    }

    internal static void Clean(string root, string active, string? protectedVersion, DateTime startedUtc,
        Action<string> recycle, IDiagnosticLogger logger)
    {
        var current = new DirectoryInfo(active);
        if (current.Parent is not { } parent || !Same(parent.FullName, Path.GetFullPath(root))
            || !Same(parent.Name, "CodexHp") || !Same(parent.Parent?.Name, ".net")
            || !IsBundleId(current.Name) || new DriveInfo(parent.Root.FullName).DriveType != DriveType.Fixed)
        {
            return;
        }

        for (DirectoryInfo? dir = current; dir is not null; dir = dir.Parent)
        {
            if (dir.Attributes.HasFlag(FileAttributes.ReparsePoint)) return;
        }

        var allowed = ListFiles(current);
        if (allowed is null || !IsFullBundle(allowed)) return;
        foreach (var candidate in parent.EnumerateDirectories())
        {
            if (!IsBundleId(candidate.Name) || Same(candidate.FullName, current.FullName)) continue;
            try
            {
                if (candidate.Attributes.HasFlag(FileAttributes.ReparsePoint) || candidate.CreationTimeUtc >= startedUtc) continue;

                var files = ListFiles(candidate);
                if (files is null || files.Count == 0) continue;
                if (!files.IsSubsetOf(LegacyFiles))
                {
                    if (!IsFullBundle(files) || !files.IsSubsetOf(allowed)) continue;
                    var version = FileVersionInfo.GetVersionInfo(Path.Combine(candidate.FullName, "CodexHp.dll"));
                    if (!Same(version.ProductName, "CodexHp") || !Same(version.OriginalFilename, "CodexHp.dll")
                        || string.IsNullOrEmpty(version.ProductVersion) || Same(version.ProductVersion, protectedVersion))
                    {
                        continue;
                    }
                }

                // A second process may still be using the files, even after a version change.
                foreach (var file in files)
                {
                    using var handle = File.OpenHandle(Path.Combine(candidate.FullName, file), FileMode.Open, FileAccess.Read, FileShare.None);
                }

                recycle(candidate.FullName);
                logger.Log(DiagnosticLevel.Information, "BundleCache", $"Recycled old extraction cache {candidate.Name}.");
            }
            catch (Exception error)
            {
                logger.Log(DiagnosticLevel.Warning, "BundleCache", $"Could not recycle extraction cache {candidate.Name}.", error);
            }
        }
    }

    private static bool Same(string? left, string? right) => string.Equals(left, right, StringComparison.OrdinalIgnoreCase);

    private static bool IsBundleId(string name) =>
        name.Length == 12 && name.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');

    private static bool IsFullBundle(HashSet<string> files) =>
        files.Contains("CodexHp.dll") && files.Contains("CodexHp.deps.json")
        && files.Contains("CodexHp.runtimeconfig.json") && files.Contains("DirectWriteForwarder.dll");

    private static HashSet<string>? ListFiles(DirectoryInfo directory)
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in directory.EnumerateFileSystemInfos())
        {
            if (item.Attributes.HasFlag(FileAttributes.ReparsePoint)) return null;
            if (item is DirectoryInfo subdirectory)
            {
                if (!Same(item.Name, "ko")) return null;
                foreach (var resource in subdirectory.EnumerateFileSystemInfos())
                {
                    if (resource is not FileInfo || resource.Attributes.HasFlag(FileAttributes.ReparsePoint)
                        || !resource.Name.EndsWith(".resources.dll", StringComparison.OrdinalIgnoreCase)) return null;
                    names.Add(Path.Combine(item.Name, resource.Name));
                }
            }
            else
            {
                if (!Same(item.Extension, ".dll") && !Same(item.Name, "CodexHp.deps.json")
                    && !Same(item.Name, "CodexHp.runtimeconfig.json")) return null;
                names.Add(item.Name);
            }
        }

        return names;
    }
}
