#requires -Version 7.0
param(
    [string]$RuntimePackage = $env:DPP_RUNTIME_PACKAGE,
    [string]$RuntimeSha256 = $env:DPP_RUNTIME_SHA256
)

$ErrorActionPreference = 'Stop'
if (!$IsWindows -or [Runtime.InteropServices.RuntimeInformation]::ProcessArchitecture -ne 'X64') {
    throw 'Use a Windows x64 agent with 64-bit PowerShell 7.'
}
if (!$RuntimePackage -or !(Test-Path -LiteralPath $RuntimePackage -PathType Leaf)) {
    throw 'DPP_RUNTIME_PACKAGE must point to the approved LibreOffice nupkg.'
}
$runtime = Get-Item -LiteralPath $RuntimePackage
if ($RuntimeSha256 -notmatch '^[a-fA-F0-9]{64}$') { throw 'Set DPP_RUNTIME_SHA256 to the approved SHA-256.' }

Push-Location "$PSScriptRoot/.."
try {
    $sample = [xml](Get-Content samples/DocumentProcessing.Sample.NuGet/DocumentProcessing.Sample.NuGet.csproj -Raw)
    $id = 'DocumentProcessing.Runtime.LibreOffice.WinX64'
    $version = $sample.SelectSingleNode("//PackageReference[@Include='$id']").Version
    if (!$version -or $runtime.Name -ne "$id.$version.nupkg") { throw "Expected $id.$version.nupkg" }
    if ((Get-FileHash -LiteralPath $runtime.FullName).Hash -ne $RuntimeSha256) { throw 'LibreOffice runtime SHA-256 mismatch.' }

    $feed = Join-Path $PWD "artifacts/ci/$([guid]::NewGuid().ToString('N'))"
    New-Item -ItemType Directory -Path $feed | Out-Null
    Write-Output "CI feed: $feed"
    foreach ($name in 'DocumentProcessing.UnitTests', 'DocumentProcessing.Api.Tests') {
        dotnet test "tests/$name" -c Release
        if ($LASTEXITCODE) { throw "Test failed: $name" }
    }
    pwsh -NoProfile -File ./tools/pack-converters.ps1 -OutputDirectory $feed
    if ($LASTEXITCODE) { throw 'Managed package build failed.' }
    $copy = Join-Path $feed $runtime.Name
    Copy-Item -LiteralPath $runtime.FullName -Destination $copy
    if ((Get-FileHash -LiteralPath $copy).Hash -ne $RuntimeSha256) { throw 'Copied runtime SHA-256 mismatch.' }
    pwsh -NoProfile -File ./tools/test-nuget-consumer.ps1 -PackageDirectory $feed -CleanWorkspace
    if ($LASTEXITCODE) { throw 'NuGet consumer validation failed.' }
    Write-Output "Validated NuGet packages: $feed"
} finally {
    Pop-Location
}
