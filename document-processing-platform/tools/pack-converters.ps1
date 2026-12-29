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
}
Write-Output "NuGet feed created at $OutputDirectory"
