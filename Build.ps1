param([string]$Refs="$PSScriptRoot\refs")
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$id='AbduljalilGridsDWG'
foreach($y in 2021..2027){
$dir=New-Item -ItemType Directory -Force "Versions\$y"
if($y -lt 2025){
 $files=@('mscorlib','System','System.Core','System.Drawing','System.Windows.Forms','System.Net.Http','System.Xml','System.Xml.Linq','System.Data','System.Numerics') | ForEach-Object {"$env:windir\Microsoft.NET\Framework64\v4.0.30319\$_.dll"}
$files+=@("$env:windir\Microsoft.NET\Framework64\v4.0.30319\WPF\WindowsBase.dll","$env:windir\Microsoft.NET\Framework64\v4.0.30319\WPF\PresentationCore.dll")
}else{
 $major=if($y -eq 2027){10}else{8}
 $files=foreach($runtime in 'Microsoft.NETCore.App','Microsoft.WindowsDesktop.App'){
  $base=Get-ChildItem "C:\Program Files\dotnet\shared\$runtime" -Directory -Filter "$major.*" | Sort-Object {[version]$_.Name} -Descending | Select-Object -First 1
  if(!$base){throw "Missing $runtime $major"}
  Get-ChildItem $base.FullName -Filter *.dll | Where-Object Name -NotMatch 'native|clrjit|coreclr|mscorrc|mscord|hostpolicy|hostfxr|msquic|clrgc|clretwrc|dbgshim|wpfgfx|PresentationNative|vcruntime|D3DCompiler|PenImc' | ForEach-Object FullName
 }
}
$files+=@("$Refs\$y\RevitAPI.dll","$Refs\$y\RevitAPIUI.dll")
$meta=[Microsoft.CodeAnalysis.MetadataReference[]]@($files | ForEach-Object {[Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile($_)})
$src=Get-ChildItem Source\*.cs | ForEach-Object {[Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText((Get-Content $_.FullName -Raw),$null,$_.Name)}
$ico=[Convert]::ToBase64String([IO.File]::ReadAllBytes("$PSScriptRoot/assets/AJ-GRIDS.ico"))
$iconSource=[Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText('internal static class GridLogo { public static System.IO.MemoryStream Open(){return new System.IO.MemoryStream(System.Convert.FromBase64String("'+$ico+'"));} }')
$src+=$iconSource
if($y -lt 2025){$src+=[Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText('namespace System.Runtime.CompilerServices { internal static class IsExternalInit {} }')}
$opt=[Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new([Microsoft.CodeAnalysis.OutputKind]::DynamicallyLinkedLibrary)
$c=[Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create($id,[Microsoft.CodeAnalysis.SyntaxTree[]]$src,$meta,$opt)
$f=[IO.MemoryStream]::new()
$resources=$c.CreateDefaultWin32Resources($true,$true,$null,$null)
try{$r=$c.Emit($f,$null,$null,$resources)}finally{$resources.Dispose()}
if(!$r.Success){$r.Diagnostics | Where-Object Severity -eq Error | ForEach-Object ToString;throw "Build failed $y"}
[IO.File]::WriteAllBytes("$dir\$id.dll",$f.ToArray());$f.Dispose()
"$id $y OK"
if($y -eq 2021){
 $version=[regex]::Match((Get-Content Source/Version.cs -Raw),'Number = "([\d.]+)"').Groups[1].Value
 $sources=Get-ChildItem Source\*.cs|Where-Object Name -NotIn 'Model.cs','Commands.cs','Elevations.cs'|ForEach-Object {[Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText("#define EXPORTER`n"+(Get-Content $_.FullName -Raw),$null,$_.Name)}
 $sources+=$src[-1];$sources+=$iconSource
 $options=[Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new([Microsoft.CodeAnalysis.OutputKind]::WindowsApplication)
 $app=[Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create('AbduljalilExporter',[Microsoft.CodeAnalysis.SyntaxTree[]]$sources,[Microsoft.CodeAnalysis.MetadataReference[]]$meta[0..($meta.Count-3)],$options)
 $stream=[IO.MemoryStream]::new()
 $icon=[IO.File]::OpenRead("$PSScriptRoot/assets/AJ-GRIDS.ico");$resources=$app.CreateDefaultWin32Resources($true,$false,$null,$icon);$icon.Dispose()
 $result=$app.Emit($stream,$null,$null,$resources)
 if(!$result.Success){$result.Diagnostics|Where-Object Severity -eq Error|ForEach-Object ToString;throw 'Exporter build failed'}
 [IO.File]::WriteAllBytes("$PSScriptRoot\AJ-GRIDS-v$version-Exporter.exe",$stream.ToArray())
 $resources.Dispose();$stream.Dispose()
}
}
