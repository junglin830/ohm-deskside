# 編譯 OhmDeskside：只用 Windows 內建的 .NET Framework，不用裝任何東西
param([string]$Name = 'OhmDeskside.exe')   # 程式正在執行時，先編成別的檔名再換
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"; $wpf = "$fw\WPF"
New-Item -ItemType Directory -Force "$root\dist" | Out-Null
$ref = "$wpf\PresentationCore.dll","$wpf\PresentationFramework.dll","$wpf\WindowsBase.dll","$fw\System.Xaml.dll","$fw\System.dll","$fw\System.Core.dll","$fw\System.Drawing.dll","$fw\System.Windows.Forms.dll","$fw\System.Web.Extensions.dll","$wpf\System.Speech.dll","$root\lib\Microsoft.Web.WebView2.Core.dll","$root\lib\Microsoft.Web.WebView2.Wpf.dll" | ForEach-Object { "/r:$_" }
$src = Get-ChildItem "$root\src\*.cs" | ForEach-Object { $_.FullName }
& "$fw\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /utf8output /out:"$root\dist\$Name" /win32manifest:"$root\src\app.manifest" /win32icon:"$root\src\app.ico" "/resource:$root\src\speaker.png,speaker.png" $ref $src
if ($LASTEXITCODE -ne 0) { exit 1 }
Copy-Item "$root\lib\*.dll" "$root\dist" -Force -ErrorAction SilentlyContinue
if (Test-Path "$root\wallpapers") { Copy-Item "$root\wallpapers" "$root\dist" -Recurse -Force }
"OK  $root\dist\$Name  $([math]::Round((Get-Item "$root\dist\$Name").Length/1KB)) KB"
