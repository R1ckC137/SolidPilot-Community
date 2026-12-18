#Requires -Version 5.1
param([string]$SwInterop="$env:ProgramFiles\SOLIDWORKS Corp\SOLIDWORKS\api\redist",
    [string]$Python='python.exe',[string]$MSBuild='MSBuild.exe',[switch]$SkipMcp,[switch]$ChatOnly)
$ErrorActionPreference='Stop'
if (![Environment]::Is64BitProcess) {throw 'Use 64-bit PowerShell.'}
$dest=Join-Path $PSScriptRoot 'chat\bin'
$core=Join-Path $PSScriptRoot 'execution\solidworks'
$bridge="$core\SolidworksExecution\bin\Debug\SolidworksExecution.exe"
$SwInterop=(Resolve-Path -LiteralPath $SwInterop).Path
foreach ($name in 'sldworks','swpublished','swconst') {
    if (!(Test-Path -LiteralPath "$SwInterop\SolidWorks.Interop.$name.dll")) {throw "Missing $name in $SwInterop. Specify -SwInterop."}
}
if (!$ChatOnly) {
    if ($MSBuild -eq 'MSBuild.exe' -and !(Get-Command $MSBuild -ErrorAction SilentlyContinue)) {
        $locator=Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Microsoft Visual Studio\Installer\vswhere.exe'
        if (!(Test-Path $locator)) {throw 'Install Visual Studio Build Tools with MSBuild and .NET Framework 4.8 targeting pack.'}
        $MSBuild=& $locator -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
        if (!$MSBuild) {throw 'MSBuild missing. Use -MSBuild with its full path.'}
    }
    & $MSBuild "$core\SolidworksExecution.sln" /restore /p:RestorePackagesConfig=true /p:Configuration=Debug "/p:SwInterop=$SwInterop" /nologo
    if ($LASTEXITCODE -or !(Test-Path -LiteralPath $bridge)) {throw 'Bridge build failed. Check NuGet and .NET 4.8 developer pack.'}
    if (!$SkipMcp) {
        & $Python -m venv "$PSScriptRoot\.venv"
        if ($LASTEXITCODE) {throw 'Provide Python 3.12 via -Python.'}
        $py="$PSScriptRoot\.venv\Scripts\python.exe"
        & $py -m pip install -r "$PSScriptRoot\requirements.txt"
        if ($LASTEXITCODE) {throw 'Python dependency installation failed.'}
        & "$PSScriptRoot\Test-SolidPilot.ps1" -Python $py
    }
}
New-Item -ItemType Directory -Force -Path $dest | Out-Null
$compiler="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$flags=@('/nologo','/codepage:65001','/platform:x64','/r:System.Web.Extensions.dll','/r:System.Security.dll','/r:System.Windows.Forms.dll','/r:System.Net.Http.dll','/r:System.Drawing.dll')
foreach ($name in 'SolidWorks.Interop.sldworks.dll','SolidWorks.Interop.swpublished.dll') {
    Copy-Item -LiteralPath "$SwInterop\$name" -Destination $dest -Force
    $flags+="/r:$dest\$name"
}
foreach ($part in 'SolidPilotChat','CadViewFeed','Gradient','CodexClient','WorkTrail','GlassSurface','PilotUI','PilotText','PilotDialogs','SnipMode') {
    $flags+="$PSScriptRoot\chat\$part.cs"
}
& $compiler /target:library "/out:$dest\SolidPilotChatCommunity.dll" @flags
if ($LASTEXITCODE) {throw 'Add-in compilation failed.'}
& $compiler /target:winexe "/out:$dest\SolidPilotPanel.exe" @flags "$PSScriptRoot\chat\Session.cs"
if ($LASTEXITCODE) {throw 'Panel compilation failed.'}
if (Test-Path -LiteralPath $bridge) {
    [IO.File]::WriteAllText("$dest\bridge.txt",$bridge)
    Write-Host 'Ready. Open a saved model in SOLIDWORKS, then run .\Start-Panel.ps1'
} else {Write-Host 'Panel compiled only. Run the full installation before use.'}
