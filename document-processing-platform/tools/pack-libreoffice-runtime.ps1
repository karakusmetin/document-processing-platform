param(
    [Parameter(Mandatory = $true)]
    [string]$RuntimeSource,
    [string]$OutputDirectory,
    [string]$Version = '0.1.0-preview.2'
)
$ErrorActionPreference = 'Stop'
$repository = Split-Path $PSScriptRoot -Parent
$RuntimeSource = (Resolve-Path -LiteralPath $RuntimeSource).ProviderPath
if (-not (Test-Path -LiteralPath $RuntimeSource -PathType Container)) {
    throw 'RuntimeSource must be a directory containing the complete prepared runtime.'
}
foreach ($required in @('program/soffice.exe', 'program/soffice.com', 'program/python.exe', 'profile-template.zip', 'LICENSE.html', 'license.txt', 'NOTICE')) {
    if (-not (Test-Path -LiteralPath (Join-Path $RuntimeSource $required) -PathType Leaf)) {
        throw "The runtime distribution is missing $required."
    }
}
if (-not (Test-Path -LiteralPath (Join-Path $RuntimeSource 'share/fonts') -PathType Container)) {
    throw 'The runtime distribution is missing share/fonts.'
}
if ([string]::IsNullOrWhiteSpace($OutputDirectory)) {
    $OutputDirectory = Join-Path $repository 'artifacts/packages'
}
$OutputDirectory = [IO.Path]::GetFullPath($OutputDirectory)
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
$project = Join-Path $repository 'src/Runtime/DocumentProcessing.Runtime.LibreOffice.WinX64/DocumentProcessing.Runtime.LibreOffice.WinX64.csproj'
& dotnet pack $project -c Release -o $OutputDirectory "-p:PackageVersion=$Version" "-p:LibreOfficeRuntimeSource=$RuntimeSource" --verbosity minimal
if ($LASTEXITCODE -ne 0) {
    throw 'LibreOffice runtime packaging failed.'
}

# Check every file, including notices and fonts, so NuGet excludes cannot silently
# produce an incomplete distribution. Do not unpack another 1.5 GB just to verify it.
$package = Join-Path $OutputDirectory "DocumentProcessing.Runtime.LibreOffice.WinX64.$Version.nupkg"
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [IO.Compression.ZipFile]::OpenRead($package)
try {
    $prefix = 'runtimes/libreoffice/win-x64/'
    $sourceFiles = @(Get-ChildItem -LiteralPath $RuntimeSource -File -Recurse -Force)
    $runtimeEntries = @($archive.Entries | Where-Object { $_.FullName.StartsWith($prefix, [StringComparison]::Ordinal) -and $_.Name -ne '' })
    if ($runtimeEntries.Count -ne $sourceFiles.Count) {
        throw "Runtime inventory mismatch: source has $($sourceFiles.Count) files, package has $($runtimeEntries.Count)."
    }
    $sourceRoot = $RuntimeSource.TrimEnd('\', '/') + [IO.Path]::DirectorySeparatorChar
    [long]$bytes = 0
    foreach ($file in $sourceFiles) {
        $relativePath = $file.FullName.Substring($sourceRoot.Length).Replace('\', '/')
        $entry = $archive.GetEntry($prefix + $relativePath)
        if ($null -eq $entry -or $entry.Length -ne $file.Length) {
            throw "Runtime package file missing or size differs: $relativePath"
        }
        $bytes += $file.Length
    }
    if ($null -eq $archive.GetEntry('buildTransitive/DocumentProcessing.Runtime.LibreOffice.WinX64.targets')) {
        throw 'The runtime package is missing its buildTransitive copy targets.'
    }
    Write-Output "Verified $($sourceFiles.Count) runtime files ($bytes bytes) in $package"
}
finally {
    $archive.Dispose()
}
