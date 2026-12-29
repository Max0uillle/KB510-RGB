# Fabrique "KB510 RGB.exe" avec le compilateur fourni par Windows : rien a installer.
# Builds "KB510 RGB.exe" with the C# compiler that ships with Windows: nothing to install.
Set-Location $PSScriptRoot; $f = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$m = "$env:WINDIR\System32\WinMetadata"; $gac = "$env:WINDIR\Microsoft.NET\assembly\GAC_MSIL"
$rt = @((Get-ChildItem "$gac\System.Runtime\*\System.Runtime.dll")[0].FullName, (Get-ChildItem "$gac\System.Runtime.InteropServices.WindowsRuntime\*\*.dll")[0].FullName, "$f\System.Runtime.WindowsRuntime.dll", "$m\Windows.Foundation.winmd", "$m\Windows.Storage.winmd", "$m\Windows.Media.winmd") | ForEach-Object { "/r:$_" }   # musique en cours
$src = (Get-ChildItem app\*.cs).FullName
& "$f\csc.exe" /nologo /utf8output /codepage:65001 /optimize+ /target:winexe /platform:x64 "/win32icon:app\icone.ico" "/win32manifest:app\app.manifest" "/out:KB510 RGB.exe" "/res:app\ui.xaml,ui.xaml" "/res:app\effets.bin,effets.bin" "/res:app\icone.ico,icone.ico" "/lib:$f\WPF" /r:PresentationFramework.dll /r:PresentationCore.dll /r:WindowsBase.dll /r:System.Xaml.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /r:Microsoft.CSharp.dll /r:System.Core.dll /r:Microsoft.VisualBasic.dll $rt $src
exit $LASTEXITCODE
