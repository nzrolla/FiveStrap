$w="$env:windir\System32\WinMetadata"
$refs+=@("/r:$w\Windows.Foundation.winmd","/r:$w\Windows.Media.winmd","/r:System.Runtime.WindowsRuntime.dll","/r:System.Runtime.dll","/r:System.Runtime.InteropServices.WindowsRuntime.dll","/r:$f\WPF\UIAutomationClient.dll","/r:$f\WPF\UIAutomationTypes.dll")
