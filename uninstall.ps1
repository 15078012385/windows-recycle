$ErrorActionPreference = 'Stop'
$exe = Join-Path $PSScriptRoot 'RecycleShredder.exe'
$backup = Join-Path $PSScriptRoot 'previous-icons.clixml'
if (!(Test-Path -LiteralPath $backup)) { throw 'Installation backup missing. No changes made.' }
$subkey = 'Software\Microsoft\Windows\CurrentVersion\Explorer\CLSID\{645FF040-5081-101B-9F08-00AA002F954E}\DefaultIcon'
$key = [Microsoft.Win32.Registry]::CurrentUser.CreateSubKey($subkey)
foreach ($s in (Import-Clixml -LiteralPath $backup)) {
    $variant = if ($s.Name -eq 'empty') { 'empty' } else { 'full' }
    if ($key.GetValue($s.Name) -ne ((Join-Path $PSScriptRoot "shredder-metal-$variant.ico")+',0')) { continue }
    if ($s.Exists) { $key.SetValue($s.Name,$s.Value,[Microsoft.Win32.RegistryValueKind]$s.Kind) }
    else { $key.DeleteValue($s.Name,$false) }
}
$key.Close()
$link = Join-Path ([Environment]::GetFolderPath('Startup')) 'RecycleShredder.lnk'
if ((Test-Path -LiteralPath $link) -and (New-Object -ComObject WScript.Shell).CreateShortcut($link).TargetPath -eq $exe) { Remove-Item -LiteralPath $link }
Get-Process -Name RecycleShredder -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe } | Stop-Process
if (-not ('RecycleIconRefresh' -as [type])) {
    Add-Type 'using System; using System.Runtime.InteropServices; public class RecycleIconRefresh { [DllImport("shell32")] public static extern void SHChangeNotify(int e,uint f,IntPtr a,IntPtr b); }'
}
[RecycleIconRefresh]::SHChangeNotify(0x08000000,0,[IntPtr]::Zero,[IntPtr]::Zero)
Remove-Item -LiteralPath $backup
