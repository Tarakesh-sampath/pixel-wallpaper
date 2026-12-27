# Compiles PixelDesk.exe with the C# compiler that ships with Windows.
$ErrorActionPreference = 'Stop'
$net = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$winrt = "$env:WINDIR\System32\WinMetadata" # descriptions of the Windows media functions
$csc = "$net\csc.exe"
& $csc /nologo /target:winexe /optimize+ /unsafe /warn:4 /warnaserror+ /platform:x64 `
  "/win32manifest:$PSScriptRoot\app.manifest" "/out:$PSScriptRoot\PixelDesk.exe" `
  /r:System.dll /r:System.Drawing.dll /r:System.Data.dll /r:System.Xml.dll "/r:$net\System.Runtime.dll" "/r:$net\System.Runtime.InteropServices.WindowsRuntime.dll" `
  "/r:$winrt\Windows.Foundation.winmd" "/r:$winrt\Windows.Media.winmd" "/r:$winrt\Windows.Graphics.winmd" "/r:$winrt\Windows.Storage.winmd" "/r:$winrt\Windows.Devices.winmd" `
  "/r:$winrt\Windows.UI.winmd" "/r:$winrt\Windows.ApplicationModel.winmd" "/r:$winrt\Windows.Data.winmd" "/r:$winrt\Windows.System.winmd" "$PSScriptRoot\src\*.cs"
if ($LASTEXITCODE -ne 0) { throw "Build failed ($LASTEXITCODE)" }
"Built $PSScriptRoot\PixelDesk.exe"
