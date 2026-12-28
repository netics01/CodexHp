[CmdletBinding()]
[OutputType([string])]
param(
    [string]$CompilerPath,
    [string]$RequiredVersion
)

$ErrorActionPreference = 'Stop'
$explicitPath = -not [string]::IsNullOrWhiteSpace($CompilerPath)
if ($explicitPath) {
    $CompilerPath = [IO.Path]::GetFullPath($CompilerPath)
    if (-not (Test-Path -LiteralPath $CompilerPath -PathType Leaf)) {
        throw "ISCC.exe was not found at '$CompilerPath'."
    }
    if (-not $RequiredVersion) {
        return $CompilerPath
    }
}

# A user installation can be outside LocalAppData or Program Files.
$uninstallKeys = @(
    'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Inno Setup 6_is1',
    'HKLM:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Inno Setup 6_is1',
    'HKLM:\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\Inno Setup 6_is1'
)
$foundVersion = 'unknown'
foreach ($key in $uninstallKeys) {
    $installation = Get-ItemProperty -LiteralPath $key -ErrorAction SilentlyContinue
    if ($null -eq $installation) { continue }
    $location = $installation.InstallLocation
    if ([string]::IsNullOrWhiteSpace($location) -or -not [IO.Path]::IsPathFullyQualified($location)) {
        continue
    }

    $candidate = [IO.Path]::GetFullPath([IO.Path]::Combine($location, 'ISCC.exe'))
    if (($explicitPath -and $CompilerPath -ne $candidate) -or -not (Test-Path -LiteralPath $candidate -PathType Leaf)) {
        continue
    }
    $foundVersion = $installation.DisplayVersion
    if ($RequiredVersion -and $foundVersion -ne $RequiredVersion) {
        continue
    }
    return $candidate
}

# Release builds require a matching registered version even for an explicit path.
if ($RequiredVersion) {
    throw "Inno Setup version '$foundVersion' was found; required version is '$RequiredVersion'."
}

$defaults = @((Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe'))
foreach ($base in @(${env:ProgramFiles(x86)}, $env:ProgramFiles)) {
    if (-not [string]::IsNullOrWhiteSpace($base)) {
        $defaults += Join-Path $base 'Inno Setup 6\ISCC.exe'
    }
}
foreach ($candidate in $defaults) {
    if (Test-Path -LiteralPath $candidate -PathType Leaf) {
        return $candidate
    }
}
throw 'ISCC.exe was not found. Install Inno Setup 6 or pass -CompilerPath.'
