param(
    [string]$OutputDirectory,
    [string]$Version
)
$ErrorActionPreference = 'Stop'
$repository = Split-Path $PSScriptRoot -Parent
if ([string]::IsNullOrWhiteSpace($OutputDirectory)) {
    $OutputDirectory = Join-Path $repository 'artifacts/packages'
}
$OutputDirectory = [IO.Path]::GetFullPath($OutputDirectory)
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
if (!(Test-Path "$PSScriptRoot/chromium/runtime/chromium_headless_shell-1260/chrome-headless-shell-win64/chrome-headless-shell.exe")) {
    & "$PSScriptRoot/chromium/bootstrap-chromium.ps1"
}

$projects = @(
    'DocumentProcessing.Contracts',
    'DocumentProcessing.Core',
    'DocumentProcessing.Infrastructure.ProcessExecution',
    'DocumentProcessing.Conversion',
    'DocumentProcessing.Storage',
    'DocumentProcessing.Client',
    'DocumentProcessing.Polling',
    'Converters/DocumentProcessing.Converters.Office',
    'Converters/DocumentProcessing.Converters.Text',
    'Converters/DocumentProcessing.Converters.Html',
    'Converters/DocumentProcessing.Converters.Image'
)
foreach ($project in $projects) {
    $name = Split-Path $project -Leaf
    $projectFile = Join-Path $repository "src/$project/$name.csproj"
    # Keep each project version unless a coordinated release is explicitly requested.
    $versionArgs = @()
    if ($Version) { $versionArgs += "-p:PackageVersion=$Version" }
    & dotnet pack $projectFile -c Release -o $OutputDirectory @versionArgs --verbosity minimal
    if ($LASTEXITCODE -ne 0) {
        throw "Packaging failed for $name."
    }
    if ($name -eq 'DocumentProcessing.Converters.Html') {
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $packageVersion = if ($Version) { $Version } else { ([xml](Get-Content $projectFile -Raw)).Project.PropertyGroup.Version }
        $archive = [IO.Compression.ZipFile]::OpenRead((Join-Path $OutputDirectory "$name.$packageVersion.nupkg"))
        try {
            foreach ($entry in @("buildTransitive/$name.targets",
                'runtimes/chromium/win-x64/chrome-headless-shell.exe',
                'runtimes/chromium/win-x64/LICENSE.headless_shell',
                'runtimes/chromium/win-x64/icudtl.dat')) {
                if (!$archive.GetEntry($entry)) { throw "Missing HTML package file: $entry" }
            }
        } finally { $archive.Dispose() }
    }
}
Write-Output "NuGet feed created at $OutputDirectory"
