. .\build.ps1
& "$f\csc.exe" /nologo /define:TEST /platform:x64 /resource:Main.xaml /resource:Rotor.png /resource:Sunset.png /resource:Key.png /resource:Flags.xaml /resource:Carbon.png  /resource:FiveStrap.ico /out:Test.exe /resource:Overlay.xaml @refs /resource:Counter.xaml App.cs Overlay.cs Lines.cs Frames.cs Custom.cs Visibility.cs
if(!$LASTEXITCODE){.\Test.exe}








