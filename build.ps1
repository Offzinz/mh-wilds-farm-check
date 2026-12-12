# Compila o MHWildsFarmCheck.exe a partir do FarmCheck.cs (usa o csc do .NET Framework, sem instalar nada)
$ErrorActionPreference = "Stop"
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) { $csc = "C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe" }
$out = Join-Path $here "MHWildsFarmCheck.exe"
$resArgs = @()
Get-ChildItem (Join-Path $here "images\*.png") -ErrorAction SilentlyContinue | ForEach-Object {
    $resArgs += "/resource:$($_.FullName),images.$($_.BaseName).png"
}
& $csc /nologo /codepage:65001 /target:winexe /platform:anycpu `
  /reference:System.Windows.Forms.dll `
  /reference:System.Drawing.dll `
  /reference:System.Web.Extensions.dll `
  /out:$out `
  @resArgs `
  (Join-Path $here "FarmCheck.cs")
if ($LASTEXITCODE -ne 0) { throw "Falha na compilação (código $LASTEXITCODE)" }
Write-Host "OK -> $out"
