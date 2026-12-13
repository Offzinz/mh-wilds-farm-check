# Extrai as builds do FarmCheck.cs (fonte C#) para builds.json, usado pelo webapp v2.
$ErrorActionPreference = "Stop"
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$src = Get-Content (Join-Path $here "FarmCheck.cs") -Raw -Encoding UTF8
$start = $src.IndexOf("    public class FarmItem")
$end = $src.IndexOf("    public class MainForm")
if ($start -lt 0 -or $end -lt 0) { throw "marcadores nao encontrados no FarmCheck.cs" }
$segment = $src.Substring($start, $end - $start)
$code = @"
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
namespace MHWildsFarmCheck {
$segment
}
class DumpProg {
    static void Main() {
        var js = new JavaScriptSerializer();
        js.MaxJsonLength = 10000000;
        var list = new List<object>();
        foreach (var b in MHWildsFarmCheck.Data.Builds) {
            var items = new List<object>();
            foreach (var it in b.Items) {
                items.Add(new Dictionary<string, object> { {"section", it.Section}, {"name", it.Name}, {"detail", it.Detail}, {"priority", it.Priority} });
            }
            list.Add(new Dictionary<string, object> { {"id", b.Id}, {"weapon", b.Weapon}, {"name", b.Name}, {"summary", b.Summary}, {"minHR", b.MinHR}, {"items", items} });
        }
        File.WriteAllText("builds.json", js.Serialize(list), new UTF8Encoding(false));
        Console.WriteLine("BUILDS=" + list.Count);
    }
}
"@
$tmp = Join-Path $env:TEMP "mhwfarm_dump"
New-Item -ItemType Directory -Force -Path $tmp | Out-Null
[IO.File]::WriteAllText((Join-Path $tmp "Dump.cs"), $code, (New-Object Text.UTF8Encoding $false))
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$outExe = Join-Path $tmp "dump.exe"
$srcCs = Join-Path $tmp "Dump.cs"
& $csc /nologo /codepage:65001 "/out:$outExe" /reference:System.Web.Extensions.dll $srcCs
if ($LASTEXITCODE -ne 0) { throw "falha ao compilar o dump" }
Push-Location $here
& (Join-Path $tmp "dump.exe")
Pop-Location
$j = Get-Content (Join-Path $here "builds.json") -Raw | ConvertFrom-Json
$total = ($j | ForEach-Object { $_.items.Count } | Measure-Object -Sum).Sum
Write-Host "builds.json OK: $($j.Count) builds, $total itens, armas: $(($j.weapon | Select-Object -Unique) -join ', ')"
