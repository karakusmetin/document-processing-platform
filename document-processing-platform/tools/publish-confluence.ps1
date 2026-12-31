#requires -Version 7.0
param([switch]$Publish)

$ErrorActionPreference = 'Stop'
$base = 'https://ftaconfluence.innova.com.tr'
$api = "$base/rest/api/content"
$parentTitle = 'Ortak Çözümler ve Teknik Kazanımlar'
$file = Get-Item -LiteralPath "$PSScriptRoot/../docs/CONFLUENCE.md"
$html = (ConvertFrom-Markdown -Path $file.FullName).Html
if ($html -notmatch '^<h1[^>]*>([^<]+)</h1>') { throw 'Expected a Markdown page title.' }
$title = [Net.WebUtility]::HtmlDecode($Matches[1])
$body = $html -replace '^<h1[^>]*>[^<]+</h1>', '' -replace ' id="[^"]*"', ''
$body = [regex]::Replace($body,'(?s)<pre><code[^>]*>(.*?)</code></pre>', {
    param($block)
    $code = [Net.WebUtility]::HtmlDecode($block.Groups[1].Value)
    if ($code.Contains(']]>')) { throw 'Unsupported code block.' }
    '<ac:structured-macro ac:name="code"><ac:plain-text-body><![CDATA[' + $code + ']]></ac:plain-text-body></ac:structured-macro>'
})
[void][xml]("<root xmlns:ac='http://atlassian.com/content'>$body</root>")
Write-Output "EDITT / $parentTitle / $title"
Write-Output "Attachment: $($file.Name)"
if (!$Publish) {
    Write-Output 'Local preview only. Use -Publish to create the page and attach the Markdown file.'
    return
}

$auth = @{
    Authentication = 'Bearer'
    Token = Read-Host 'Confluence personal access token' -AsSecureString
    MaximumRedirection = 0
    TimeoutSec = 60
}
function Find-EdittPage([string]$Name) {
    $query = [uri]::EscapeDataString($Name)
    $response = Invoke-RestMethod @auth -Uri "${api}?spaceKey=EDITT&type=page&status=current&title=$query"
    if ($null -eq $response.results) { throw 'Unexpected Confluence search response.' }
    $response.results
}

$parent = @(Find-EdittPage $parentTitle)
if ($parent.Count -ne 1 -or $parent[0].title -ne $parentTitle) { throw 'Expected one accessible parent in EDITT.' }
if (@(Find-EdittPage $title).Count) { throw 'Page already exists. No changes made.' }
$data = @{
    type = 'page'
    title = $title
    space = @{ key = 'EDITT' }
    ancestors = @(@{ id = $parent[0].id })
    body = @{ storage = @{ representation = 'storage'; value = $body } }
} | ConvertTo-Json -Depth 8
$page = Invoke-RestMethod @auth -Method Post -Uri $api -ContentType 'application/json; charset=utf-8' -Body $data
if ($page.id -notmatch '^\d+$') { throw 'Check the page tree before retrying.' }
Write-Output "Created: $base/pages/viewpage.action?pageId=$($page.id)"
$created = Invoke-RestMethod @auth -Uri "$api/$($page.id)?expand=ancestors,space"
if ($created.title -ne $title -or $created.space.key -ne 'EDITT' -or $created.ancestors[-1].id -ne $parent[0].id) {
    throw 'Check page location before attaching the Markdown file.'
}
$upload = Invoke-RestMethod @auth -Method Post -Uri "$api/$($page.id)/child/attachment" -Headers @{'X-Atlassian-Token'='no-check'} -Form @{file=$file}
if ($upload.results.title -notcontains $file.Name) { throw 'Check the attachment on the created page.' }
Write-Output "Attached: $($file.Name)"
