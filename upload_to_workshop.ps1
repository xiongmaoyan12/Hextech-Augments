param(
    [Parameter(Mandatory = $true)]
    [string]$SteamUsername,
    [string]$SteamCmdPath = "steamcmd.exe",
    [string]$ContentFolder,
    [string]$PublishedFileId = "3854777493"
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
if (-not $ContentFolder) { $ContentFolder = Join-Path $root "workshop_content" }

if (-not (Test-Path (Join-Path $ContentFolder "DeepSpaceHextech.dll"))) {
    throw "未找到 $ContentFolder\DeepSpaceHextech.dll，请先把构建产物复制到 workshop_content（连同 workshop\manifest.xml）。"
}
if (-not (Test-Path (Join-Path $ContentFolder "manifest.xml"))) {
    throw "未找到 $ContentFolder\manifest.xml，请从 workshop\manifest.xml 复制一份。"
}
$preview = Join-Path $root "media\preview.jpg"
if (-not (Test-Path $preview)) { throw "未找到预览图: $preview" }

$template = Join-Path $root "workshop\workshop.vdf.template"
if (-not (Test-Path $template)) { throw "未找到模板: $template" }

$vdfText = Get-Content -LiteralPath $template -Raw -Encoding UTF8
$vdfText = $vdfText.Replace('__CONTENT_FOLDER__', $ContentFolder).Replace('__PREVIEW_FILE__', $preview)
$vdfText = $vdfText -replace '("publishedfileid"\s+")[^"]*(")', "`$1$PublishedFileId`$2"
$vdf = Join-Path $env:TEMP "deepspace-hextech-workshop.vdf"
[IO.File]::WriteAllText($vdf, $vdfText, (New-Object System.Text.UTF8Encoding($false)))

Write-Host "准备使用 SteamCMD 上传《Hextech Augments (海克斯强化符文)》到 Steam 创意工坊 (AppID: 4348910)..." -ForegroundColor Cyan
Write-Host "提示：默认 visibility=2（仅自己可见），上传成功后请到 Steam 创意工坊网页预览无误再切换为公开。" -ForegroundColor Yellow

& $SteamCmdPath +login $SteamUsername +workshop_build_item $vdf +quit