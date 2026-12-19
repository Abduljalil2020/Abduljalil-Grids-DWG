$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$payload=2021..2027 | ForEach-Object {"/resource:Versions\$_\AbduljalilGridsDWG.dll,$_"}
$version=[regex]::Match((Get-Content Source/Version.cs -Raw),'Number = "([\d.]+)"').Groups[1].Value
$exe="AJ-GRIDS-v$version-Setup.exe"
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /win32icon:assets\AJ-GRIDS.ico /codepage:65001 /platform:x64 /optimize+ "/out:$exe" /resource:About.html,About @payload Setup.cs Source\Language.cs Source\Version.cs
if($LASTEXITCODE){throw 'Setup build failed'}
$p=Start-Process -FilePath "$PWD\$exe" -ArgumentList '--self-test' -WindowStyle Hidden -PassThru -Wait
if($p.ExitCode -ne 0){throw "Self-test failed $($p.ExitCode)"}
"PASS: $exe, 7 install, duplicate, uninstall, preservation and reinstall checks"
@($exe,"AJ-GRIDS-v$version-Exporter.exe")|ForEach-Object {(Get-FileHash $_).Hash+'  '+$_}|Set-Content SHA256SUMS.txt
