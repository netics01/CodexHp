#requires -Version 7.0
[CmdletBinding(SupportsShouldProcess)]
param([Parameter(Mandatory)][string]$Directory)

# Only the caller's unique download directory is disposable. Never sweep out/ or TEMP.
$ErrorActionPreference = 'Stop'
try {
    $folder = [IO.DirectoryInfo]::new($Directory)
    if (-not $folder.Exists) { return }
    if ($folder.Name -cnotmatch '^(CodexHp-update|release-download)-v(\d+\.\d+\.\d+)-[0-9a-f]{32}$') {
        throw 'Unrecognized download directory name.'
    }

    $release = $Matches[1] -ceq 'release-download'
    $version = $Matches[2]
    $root = if ($release) { Join-Path $PSScriptRoot '..\out' } else { [IO.Path]::GetTempPath() }
    $root = [IO.Path]::TrimEndingDirectorySeparator([IO.Path]::GetFullPath($root))
    if ($folder.Parent.FullName -ne $root -or $folder.Parent.Parent -eq $null -or
        [IO.DriveInfo]::new($folder.Root.FullName).DriveType -ne [IO.DriveType]::Fixed) {
        throw 'Unexpected download location.'
    }

    for ($item = $folder; $null -ne $item; $item = $item.Parent) {
        if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw "Linked path: $($item.FullName)" }
    }

    $allowed = @('SHA256SUMS.txt', "CodexHp-Setup-$version-x64.exe")
    if ($release) { $allowed += "CodexHp-Portable-$version-x64.exe" }
    foreach ($file in $folder.EnumerateFileSystemInfos()) {
        if ($file -isnot [IO.FileInfo] -or $file.Name -cnotin $allowed -or
            ($file.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw "Unexpected download entry: $($file.Name)"
        }
        # An installer may still be running after a launch timeout.
        $handle = $file.Open([IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::None)
        $handle.Dispose()
    }

    if (-not [Environment]::UserInteractive) { throw 'No interactive Recycle Bin is available.' }
    if ($PSCmdlet.ShouldProcess($folder.FullName, 'Move temporary CodexHp downloads to the Recycle Bin')) {
        [Microsoft.VisualBasic.FileIO.FileSystem]::DeleteDirectory(
            $folder.FullName,
            [Microsoft.VisualBasic.FileIO.UIOption]::OnlyErrorDialogs,
            [Microsoft.VisualBasic.FileIO.RecycleOption]::SendToRecycleBin,
            [Microsoft.VisualBasic.FileIO.UICancelOption]::ThrowException)
        if ([IO.Directory]::Exists($folder.FullName)) { throw 'Directory still exists.' }
    }
}
catch {
    Write-Warning "Could not recycle CodexHp downloads at '$Directory': $($_.Exception.Message)"
}
