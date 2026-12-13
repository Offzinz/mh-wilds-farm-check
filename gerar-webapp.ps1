# Gera o webapp v2 (index.html + copia de release) a partir de template-webapp.html + builds.json + images/*.png
$ErrorActionPreference = "Stop"
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$template = Get-Content (Join-Path $here "template-webapp.html") -Raw -Encoding UTF8
$builds = Get-Content (Join-Path $here "builds.json") -Raw -Encoding UTF8
$images = @{}
Get-ChildItem (Join-Path $here "images\*.png") | ForEach-Object {
    $images[$_.BaseName] = "data:image/png;base64," + [Convert]::ToBase64String([IO.File]::ReadAllBytes($_.FullName))
}
$imagesJson = $images | ConvertTo-Json -Compress
$html = $template.Replace("__APP_VERSION__", "2.0.0").Replace("__BUILDS_JSON__", $builds).Replace("__IMAGES_JSON__", $imagesJson)
$enc = New-Object Text.UTF8Encoding $false
[IO.File]::WriteAllText((Join-Path $here "index.html"), $html, $enc)
[IO.File]::WriteAllText((Join-Path $here "MHWildsFarmCheck.html"), $html, $enc)
Write-Host "index.html gerado: $(([IO.FileInfo](Join-Path $here 'index.html')).Length) bytes"
