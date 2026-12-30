# 做一個假桌面，拍說明圖用（不含任何人的真實檔案）
param([Parameter(Mandatory=$true)][string]$Out)
New-Item -ItemType Directory -Force $Out, "$Out\desk", "$Out\data" | Out-Null
$sh = New-Object -ComObject WScript.Shell
function Lnk($name, $exe) { $p = (Get-Command $exe -ErrorAction SilentlyContinue).Source; if (-not $p -and (Test-Path $exe)) { $p = $exe }; if ($p) { $l = $sh.CreateShortcut("$Out\desk\$name.lnk"); $l.TargetPath = $p; $l.Save() } }
Lnk 'Notepad' 'notepad.exe'; Lnk 'Task Manager' 'taskmgr.exe'; Lnk 'Character Map' 'charmap.exe'; Lnk 'Control Panel' 'control.exe'; Lnk 'Resource Monitor' 'resmon.exe'; Lnk 'Magnifier' 'magnify.exe'; Lnk 'Remote Desktop' 'mstsc.exe'; Lnk 'Terminal' 'powershell.exe'; Lnk 'On-Screen Keyboard' 'osk.exe'
foreach ($f in 'Trip plan.txt','Budget 2027.csv','Meeting notes.txt','Recipe.md','Reading list.txt','Invoice.pdf','Garden plan.txt','New Text Document.txt','New Text Document (2).txt','New Text Document (3).txt','Packing list.txt','Untitled.txt') { Set-Content "$Out\desk\$f" 'demo' }
foreach ($f in 'Photos','Work','Music','Home','Travel','Ideas','Archive') { New-Item -ItemType Directory -Force "$Out\desk\$f" | Out-Null }
$here = [Environment]::GetFolderPath('DesktopDirectory'), [Environment]::GetFolderPath('CommonDesktopDirectory')
foreach ($n in 'Discord','Google Chrome','Microsoft Edge','Blender 5.3','Unity Hub','GoldWave','Battle.net') { foreach ($h in $here) { if (Test-Path "$h\$n.lnk") { Copy-Item "$h\$n.lnk" "$Out\desk" -Force } } }   # 有裝才放
$n = @{ todos = @(@{id='1';text='Water the plants';done=$false},@{id='2';text='Send the slides';done=$false},@{id='3';text='Book the train';done=$true}); cards = @(@{id='a';text="Weekend`nMarket, then lunch by the river";color=0},@{id='b';text="Gift ideas`nPuzzle, tea, a good pen";color=2},@{id='c';text='Wi-Fi in the meeting room: ask at reception';color=3}) }
[IO.File]::WriteAllText("$Out\data\notes.json", ($n | ConvertTo-Json -Depth 5), (New-Object Text.UTF8Encoding($false)))
