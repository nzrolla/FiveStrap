$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
$f="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$refs=@("/r:$f\WPF\WindowsBase.dll","/r:$f\WPF\PresentationCore.dll","/r:$f\WPF\PresentationFramework.dll","/r:System.Xaml.dll","/r:System.Web.Extensions.dll")
& "$f\csc.exe" /nologo @refs Logo.cs
if($LASTEXITCODE){throw 'Icon build failed'}
.\Logo.exe
if(!(Test-Path App.cs)){return}
. .\refs.ps1
& "$f\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /win32icon:FiveStrap.ico /resource:Main.xaml /resource:Launch.xaml /resource:Rotor.png /resource:Sunset.png /resource:Key.png /resource:Flags.xaml /resource:Carbon.png  /resource:FiveStrap.ico /out:FiveStrap.exe /resource:Overlay.xaml @refs /resource:Counter.xaml App.cs Overlay.cs Lines.cs Frames.cs Custom.cs Visibility.cs Updates.cs Browser.cs PlayerUpdate.cs Discord.cs /resource:..\update-key.txt,update-key.txt /resource:..\update-test.txt,update-test.txt
if($LASTEXITCODE){throw 'Build failed'}
