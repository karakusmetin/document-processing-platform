#requires -Version 7.0
param(
    [Parameter(Mandatory)][string]$PackageDirectory,
    [switch]$CleanWorkspace
)

$ErrorActionPreference = 'Stop'
$feed = (Resolve-Path -LiteralPath $PackageDirectory).ProviderPath
$packages = @(Get-ChildItem -LiteralPath $feed -File -Filter 'DocumentProcessing.*.nupkg')
if ($packages.Count -ne 12) { throw 'Expected 11 managed packages and the LibreOffice runtime in a clean folder.' }

$root = Join-Path ([Environment]::GetFolderPath("LocalApplicationData")) ("dpp-" + [guid]::NewGuid().ToString('N').Substring(0, 8))
Write-Output "Consumer workspace: $root"
$workspace = New-Item -ItemType Directory -Path $root
try {
    $project = "$root/app"
    $source = "$PSScriptRoot/../samples/DocumentProcessing.Sample.NuGet"
    New-Item -ItemType Directory -Path $project, "$root/input" | Out-Null
    Copy-Item "$source/*.csproj", "$source/Program.cs" -Destination $project
    # Prevent the repository's Directory.Build.props and compiler defaults from leaking into this test.
    Set-Content "$project/Directory.Build.props" '<Project><PropertyGroup><LangVersion>latest</LangVersion><ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable><TreatWarningsAsErrors>true</TreatWarningsAsErrors></PropertyGroup></Project>'
    Set-Content "$project/Directory.Build.targets" '<Project />'
    Set-Content "$project/Directory.Packages.props" '<Project />'
    [xml]$config = Get-Content "$source/NuGet.Config" -Raw
    $config.SelectSingleNode('//packageSources/add[@key="local-converters"]').SetAttribute('value', $feed)
    $config.Save("$project/NuGet.Config")

    dotnet restore $project --configfile "$project/NuGet.Config" --packages "$root/cache" -p:NuGetAuditMode=all
    if ($LASTEXITCODE) { throw 'Clean restore failed.' }
    foreach ($package in $packages) {
        $cached = @(Get-ChildItem "$root/cache/documentprocessing.*/*/$($package.Name.ToLowerInvariant())" -File)
        if ($cached.Count -ne 1 -or (Get-FileHash $cached[0].FullName).Hash -ne (Get-FileHash $package.FullName).Hash) {
            throw "Consumer did not restore the supplied package: $($package.Name)"
        }
    }

    Set-Content "$root/input/text.txt" 'İstanbul, ölçü, ığüşöç' -Encoding utf8
    Set-Content "$root/input/table.csv" "Id,Name`n1,Example" -Encoding utf8
    Set-Content "$root/input/page.html" '<html><body><h1>Örnek</h1></body></html>' -Encoding utf8
    Set-Content "$root/input/office.rtf" '{\rtf1\ansi Office test}' -Encoding ascii
    Add-Type -AssemblyName System.Drawing
    $bitmap = [Drawing.Bitmap]::new(64, 64)
    try {
        $bitmap.SetPixel(10, 10, [Drawing.Color]::Red)
        $bitmap.Save("$root/input/image.png", [Drawing.Imaging.ImageFormat]::Png)
    } finally { $bitmap.Dispose() }

    foreach ($target in 'net10.0', 'net48') {
        dotnet build $project -c Release -f $target --no-restore
        if ($LASTEXITCODE) { throw "Build failed for $target" }
        $output = "$root/out-$target"
        & "$project/bin/Release/$target/DocumentProcessing.Sample.NuGet.exe" "$root/input" $output
        if ($LASTEXITCODE) { throw "Conversion failed for $target" }
        $pdfs = @(Get-ChildItem $output -Recurse -File -Filter '*.pdf')
        if ($pdfs.Count -ne 5) { throw "Expected five PDFs for $target" }
        foreach ($pdf in $pdfs) {
            if ([Text.Encoding]::ASCII.GetString([IO.File]::ReadAllBytes($pdf.FullName), 0, 5) -ne '%PDF-') {
                throw "Invalid PDF header: $($pdf.Name)"
            }
        }
        Write-Output "$target passed: $($pdfs.Count) PDFs"
    }
} finally {
    if ($CleanWorkspace) {
        $actual = Get-Item -LiteralPath $workspace.FullName -Force
        if ($actual.Parent.FullName -ne [Environment]::GetFolderPath('LocalApplicationData') -or
            $actual.Name -notmatch '^dpp-[0-9a-f]{8}$' -or $actual.LinkType) {
            throw 'Unexpected workspace path. Cleanup skipped.'
        }
        Remove-Item -LiteralPath $actual.FullName -Recurse -Force
    }
}
