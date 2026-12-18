$ErrorActionPreference='Stop'
Set-Location (Split-Path $PSScriptRoot)
Add-Type -Path @("$PWD\Source\Blocks.cs","$PWD\Source\Reader.cs")
function New-TestAxis($layer,$label,$x,$y,$u,$v){
 "LINE|$layer||||$x,$y|$u,$v||||"
 foreach($p in "$x,$y","$u,$v"){
  "CIRCLE|SYMBOLS||||$p||||0.15|"
  "TEXT|LABELS|$label|||$p|||||"
 }
}
function Test-Layout($title,$lines,$expected){
 $scan=[DirectCad.Scan]::new([string[]](@("4")+$lines),$true)
 $counts=($scan.Plans | ForEach-Object {$_.Axes.Count}) -join ','
 if($counts -ne $expected){throw "$title expected [$expected], got [$counts]"}
 "PASS $title [$counts]"
}
$split=@(
 New-TestAxis 'X' A 2 0 2 10
 New-TestAxis 'X' B 8 0 8 10
 New-TestAxis 'Y' 1 0 2 10 2
 New-TestAxis 'Y' 2 0 8 10 8
 "LINE|BEAMS||||0,0|9,0||||"
 "LINE|WALLS||||4,4|4,7||||"
)
Test-Layout 'split layers with unrelated lines' $split '4'
Test-Layout 'same layer' ($split -replace '^LINE\|Y\|','LINE|X|') '4'
Test-Layout 'separate plans with repeated names' ($split+@(
 New-TestAxis 'X' A 22 0 22 10
 New-TestAxis 'Y' 1 20 2 30 2
)) '4,2'
Test-Layout 'overlapping bounds without intersection' @(
 New-TestAxis 'GRID' A 0 0 10 7
 New-TestAxis 'GRID' B 1 4 3 10
) ''
Test-Layout 'rotated grid at 45 degrees' @(
 New-TestAxis 'GRID' C 0 0 10 10
 New-TestAxis 'GRID' D 0 10 10 0
) '2'
Test-Layout 'parallel axes' @(
 New-TestAxis 'A' A 0 0 10 0
 New-TestAxis 'B' B 0 2 10 2
) ''
Test-Layout 'unlabelled background' @("LINE|A||||0,0|10,10||||","LINE|B||||0,10|10,0||||") ''

$sample=[DirectCad.Scan]::new([string[]](@('4')+$split),$true)
if(($sample.Plans[0].Axes.SourceLayer | Sort-Object -Unique) -join ',' -ne 'X,Y'){throw 'Lost layer provenance'}
