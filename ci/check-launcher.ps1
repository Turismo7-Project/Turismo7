# FEAT-RT-301: cross-compile for validation only. Never publish this binary.
param([Parameter(Mandatory)][string]$References, [Parameter(Mandatory)][string]$Output)
$ErrorActionPreference='Stop'
Add-Type -Path "$PSHOME/Microsoft.CodeAnalysis.dll"
Add-Type -Path "$PSHOME/Microsoft.CodeAnalysis.CSharp.dll"
Add-Type -IgnoreWarnings -ReferencedAssemblies (@(Get-ChildItem "$PSHOME/ref/*.dll" | % FullName) + @("$PSHOME/Microsoft.CodeAnalysis.dll","$PSHOME/Microsoft.CodeAnalysis.CSharp.dll")) -TypeDefinition @'
using System;
using System.Linq;
using System.IO;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
public class BuildLauncher {
 public static void Run(string refs, string output) {
  var cmd=File.ReadAllText("loader/build.cmd").Replace("%~dp0","loader/").Replace('\\','/');
  var inputs=Regex.Matches(cmd,"\"([^\"]+\\.cs)\"").Cast<Match>().Select(m=>m.Groups[1].Value).ToArray();
  var trees=inputs.Select(p=>CSharpSyntaxTree.ParseText(File.ReadAllText(p),new CSharpParseOptions(LanguageVersion.CSharp5),p));
  var libs=Regex.Matches(cmd,"/r:([^ ]+\\.dll)").Cast<Match>().Select(m=>m.Groups[1].Value).Append("mscorlib.dll").Select(p=>MetadataReference.CreateFromFile(Path.Combine(refs,p)));
  var resources=Regex.Matches(cmd,"/resource:\"([^\"]+)\",([^\\s]+)").Cast<Match>().Select(m=>new ResourceDescription(m.Groups[2].Value,()=>File.OpenRead(m.Groups[1].Value),true)).ToArray();
  if(inputs.Length == 0 || resources.Length == 0) throw new Exception("Cannot parse loader/build.cmd");
  var compiler=CSharpCompilation.Create("Turismo7",trees,libs,new CSharpCompilationOptions(OutputKind.WindowsApplication,optimizationLevel:OptimizationLevel.Release,platform:Platform.X64,deterministic:true));
  using(var icon=File.OpenRead("assets/turismo7/turismo7.ico"))
  using(var native=compiler.CreateDefaultWin32Resources(true,false,null,icon))
  using(var dest=File.Open(output,FileMode.CreateNew,FileAccess.Write)){
   var result=compiler.Emit(dest,win32Resources:native,manifestResources:resources);
   foreach(var diagnostic in result.Diagnostics) Console.WriteLine(diagnostic);
   if(!result.Success)throw new Exception("Compilation failed");
   Console.WriteLine(inputs.Length+" sources, "+resources.Length+" resources");
  }
 }
}
'@
$dest = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
if (Test-Path -LiteralPath $dest) { throw 'Output already exists' }
[BuildLauncher]::Run((Resolve-Path -LiteralPath $References).Path,$dest)
[Diagnostics.FileVersionInfo]::GetVersionInfo($dest) | Select-Object ProductName,ProductVersion,FileVersion
Get-FileHash -LiteralPath $dest -Algorithm SHA256
