$ErrorActionPreference='Stop'
$dir=Join-Path $PSScriptRoot 'chat\bin'
$exe=Join-Path $dir 'SolidPilotPanel.exe'
if (!(Test-Path $exe) -or !(Test-Path "$dir\bridge.txt")) {throw 'Run Install.ps1 first.'}
if (!(Test-Path -LiteralPath ([IO.File]::ReadAllText("$dir\bridge.txt").Trim()))) {throw 'Bridge moved. Run Install.ps1 again.'}
if (!(Get-Process SLDWORKS -ErrorAction SilentlyContinue)) {throw 'Start SOLIDWORKS and open a saved document first.'}
if (Get-Process SolidPilotPanel -ErrorAction SilentlyContinue) {throw 'Panel already running.'}
$panel=Start-Process -FilePath $exe -WorkingDirectory $dir -PassThru
if ($panel.WaitForExit(2000)) {throw 'Panel exited. See chat\bin\session.log.'}
