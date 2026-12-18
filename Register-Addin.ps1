#Requires -Version 5.1
#Requires -RunAsAdministrator
param([switch]$Unregister)
$ErrorActionPreference='Stop'
if (![Environment]::Is64BitProcess) {throw 'Use x64 PowerShell.'}
if (Get-Process SLDWORKS,SolidPilotPanel -ErrorAction SilentlyContinue) {throw 'Close SOLIDWORKS and the panel first.'}
$id='{7E642B01-CA43-4A10-BEB8-F3CB025C912D}'
$dll=Join-Path $PSScriptRoot 'chat\bin\SolidPilotChatCommunity.dll'
$hk=[Microsoft.Win32.Registry]::CurrentUser
$machine=[Microsoft.Win32.Registry]::LocalMachine
$com="Software\Classes\CLSID\$id\InprocServer32"
$add="SOFTWARE\SolidWorks\Addins\$id"
$startup="Software\SolidWorks\AddInsStartup\$id"
$uri=([uri]$dll).AbsoluteUri
$old=$hk.OpenSubKey($com)
if ($old) {
    try {if ($old.GetValue('CodeBase') -ne $uri) {throw 'Another installation uses this CLSID. Unregister it from its own directory first.'}} finally {$old.Close()}
}
$entry=$machine.OpenSubKey($add)
if ($entry) {
    try {if ($entry.GetValue('Title') -ne 'SolidPilot Chat Community') {throw 'Unexpected add-in registry entry.'}} finally {$entry.Close()}
}
if ($Unregister) {
    if (!$old) {throw 'No registration for this user and folder.'}
    $hk.DeleteSubKeyTree($startup,$false)
    $machine.DeleteSubKeyTree($add,$false)
    $hk.DeleteSubKeyTree("Software\Classes\CLSID\$id",$false)
    Write-Host 'Community add-in unregistered. Chat data retained.'
    return
}
if (!(Test-Path "$PSScriptRoot\chat\bin\bridge.txt")) {throw 'Run Install.ps1 first.'}
$a=[Reflection.AssemblyName]::GetAssemblyName($dll)
if ($a.Name -ne 'SolidPilotChatCommunity') {throw 'Unexpected assembly.'}
$key=$hk.CreateSubKey($com)
try {
    $key.SetValue('','mscoree.dll')
    $key.SetValue('ThreadingModel','Both')
    $key.SetValue('Class','SolidPilotChatDelivery')
    $key.SetValue('Assembly',$a.FullName)
    $key.SetValue('RuntimeVersion','v4.0.30319')
    $key.SetValue('CodeBase',$uri)
} finally {$key.Close()}
$key=$machine.CreateSubKey($add)
try {
    $key.SetValue('',0,[Microsoft.Win32.RegistryValueKind]::DWord)
    $key.SetValue('Title','SolidPilot Chat Community')
    $key.SetValue('Description','SolidPilot Chat for SOLIDWORKS')
} finally {$key.Close()}
$key=$hk.CreateSubKey($startup)
try {$key.SetValue('',1,[Microsoft.Win32.RegistryValueKind]::DWord)} finally {$key.Close()}
Write-Host 'Start SOLIDWORKS and check Tools > Add-Ins.'
