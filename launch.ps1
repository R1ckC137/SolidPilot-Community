$ErrorActionPreference = "Stop"
$exe = Join-Path $PSScriptRoot "execution\solidworks\SolidworksExecution\bin\Debug\SolidworksExecution.exe"
if (!(Get-Process SolidworksExecution -ErrorAction SilentlyContinue)) {
    Start-Process -FilePath $exe -WorkingDirectory (Split-Path $exe) -WindowStyle Hidden
}
Set-Location (Join-Path $PSScriptRoot "adapters\claude")
& (Join-Path $PSScriptRoot ".venv\Scripts\python.exe") -u server.py
exit $LASTEXITCODE
