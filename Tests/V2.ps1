param([string]$SourceFile)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Windows.Forms
[void][Reflection.Assembly]::LoadFrom((Resolve-Path "$PSScriptRoot/../Versions/2025/AbduljalilGridsDWG.dll").Path)
$one=[DirectCad.Scan]::new([string[]]@('6','LINE|X||||0,0|0,10||||','CIRCLE|B||||0,0||||0.2|','TEXT|T|A|||0,0|||||'),$true,$true,$false)
if(!$one.Plans[0].Axes[0].Inferred){throw 'one end'}
$none=[DirectCad.Scan]::new([string[]]@('6','LINE|X||||0,0|0,10||||','LINE|X||||0.004,10|0.004,0||||'),$true,$false,$true)
$a=$none.Plans[0].Axes[0];$b=$none.Plans[1].Axes[0]
if(!$a.Inferred -or ![DirectCad.Preview]::Near($a,$b,.005) -or [DirectCad.Preview]::Near($a,$b,.003)){throw 'duplicate'}
'PASS single-ended, unnamed, reversed geometry and tolerance'
if($SourceFile){
 $rows=[IO.File]::ReadAllLines((Resolve-Path $SourceFile).Path)
 $layers=[string[]]($rows|Where-Object {$_ -match '^(LINE\|HATSH\||CIRCLE\|Axis\||M?TEXT\|Axis\||INFO\||[0-9]+$)'})
 $s=[DirectCad.Scan]::new($layers,$true)
 if($s.Plans[0].Axes.Count -ne 20){throw "layers $($s.Plans[0])"}
 $f=[DirectCad.Preview]::new($s,$true,'Test.dwg')
 try{
 $table=$f.GetType().GetField('table',36).GetValue($f)
 $f.GetType().GetField('unit',36).GetValue($f).SelectedIndex=0
 $f.SelectWindow([Drawing.Rectangle]::new(0,0,500,455))
 $full=@($table.Rows|Where-Object {$_.Cells[0].Value}).Count
 $f.SelectWindow([Drawing.Rectangle]::new(80,150,90,100))
 $partial=@($table.Rows|Where-Object {$_.Cells[0].Value}).Count
 if($full -ne 19 -or $partial -ge 19 -or $partial -lt 1){throw "window $full $partial"}
 "PASS filtered layers 20, safe selection $full, partial window $partial"
 }finally{$f.Dispose()}
}
$mm=[DirectCad.Scan]::new([string[]]@('4','LINE|X||||0,0|0,10000||||','CIRCLE|B||||0,0||||200|','TEXT|T|A|||0,0|||||'),$true,$true,$false)
$preview=[DirectCad.Preview]::new($mm,$true,'Metric.dwg')
try{
 $units=$preview.GetType().GetField('unit',36).GetValue($preview)
 if($units.SelectedIndex -ne 1){throw 'INSUNITS 4 must select millimetres'}
 'PASS millimetre default'
}finally{$preview.Dispose()}
