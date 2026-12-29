$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot '../../src/Converters/DocumentProcessing.Converters.Html'
& dotnet build $project -c Release -f net10.0
if ($LASTEXITCODE) { throw 'Playwright driver build failed.' }
$driver = Join-Path $project 'bin/Release/net10.0/.playwright'
$previous = $env:PLAYWRIGHT_BROWSERS_PATH
try {
    $env:PLAYWRIGHT_BROWSERS_PATH = Join-Path $PSScriptRoot 'runtime'
    & "$driver/node/win32_x64/node.exe" "$driver/package/cli.js" install chromium --only-shell
    if ($LASTEXITCODE) { throw 'Chromium download failed.' }
} finally {
    $env:PLAYWRIGHT_BROWSERS_PATH = $previous
}
