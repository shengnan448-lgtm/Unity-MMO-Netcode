$ErrorActionPreference = 'SilentlyContinue'
Write-Output "===== ServerData 当前结构 ====="
Get-ChildItem "ServerData" -Recurse -Depth 4 | ForEach-Object { $_.FullName.Replace((Get-Location).Path + "\ServerData\", "") } | Where-Object { $_ -notmatch '\.meta$' } | Sort-Object

Write-Output ""
Write-Output "===== 找最新 catalog json 及其中烧录的地址 ====="
$catalogs = Get-ChildItem "ServerData" -Recurse -Filter "catalog_*.json" | Sort-Object LastWriteTime
foreach ($cat in $catalogs) {
    Write-Output ("catalog: " + $cat.FullName.Replace((Get-Location).Path + "\", "") + "  time=" + $cat.LastWriteTime)
    $txt = Get-Content $cat.FullName -Raw
    $urls = ([regex]::Matches($txt, 'https?://[^"\\]*') | ForEach-Object { $_.Value } | Sort-Object -Unique | Select-Object -First 3)
    if ($urls) { $urls | ForEach-Object { Write-Output ("   URL: " + $_) } }
    $locals = ([regex]::Matches($txt, 'ServerData[^"\\]*') | ForEach-Object { $_.Value } | Sort-Object -Unique | Select-Object -First 2)
    if ($locals) { $locals | ForEach-Object { Write-Output ("   本地路径: " + $_) } }
}
