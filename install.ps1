$ErrorActionPreference = 'Stop'
$exe = Join-Path $PSScriptRoot 'RecycleShredder.exe'
foreach ($name in 'RecycleShredder.exe','shredder-metal-empty.ico','shredder-metal-full.ico') {
    if (!(Test-Path -LiteralPath (Join-Path $PSScriptRoot $name) -PathType Leaf)) { throw "Missing $name" }
}
$subkey = 'Software\Microsoft\Windows\CurrentVersion\Explorer\CLSID\{645FF040-5081-101B-9F08-00AA002F954E}\DefaultIcon'
$key = [Microsoft.Win32.Registry]::CurrentUser.CreateSubKey($subkey)
$backup = Join-Path $PSScriptRoot 'previous-icons.clixml'
$link = Join-Path ([Environment]::GetFolderPath('Startup')) 'RecycleShredder.lnk'
$shell = New-Object -ComObject WScript.Shell
if ((Test-Path -LiteralPath $link) -and $shell.CreateShortcut($link).TargetPath -ne $exe) { throw 'Another installation owns the startup shortcut.' }
if (!(Test-Path -LiteralPath $backup)) {
    $saved = foreach ($name in '','empty','full') {
        $exists = $key.GetValueNames() -contains $name
        $kind = if ($exists) { $key.GetValueKind($name).ToString() }
        [pscustomobject]@{ Name=$name; Exists=$exists; Kind=$kind; Value=$key.GetValue($name,$null,'DoNotExpandEnvironmentNames') }
    }
    $saved | Export-Clixml -LiteralPath $backup
}
foreach ($name in '','empty','full') {
    $variant = if ($name -eq 'empty') { 'empty' } else { 'full' }
    $key.SetValue($name,(Join-Path $PSScriptRoot "shredder-metal-$variant.ico")+',0')
}
$key.Close()
$shortcut = $shell.CreateShortcut($link)
$shortcut.TargetPath = $exe
$shortcut.WorkingDirectory = $PSScriptRoot
$shortcut.Save()
if (-not ('RecycleIconRefresh' -as [type])) {
    Add-Type 'using System; using System.Runtime.InteropServices; public class RecycleIconRefresh { [DllImport("shell32")] public static extern void SHChangeNotify(int e,uint f,IntPtr a,IntPtr b); }'
}
[RecycleIconRefresh]::SHChangeNotify(0x08000000,0,[IntPtr]::Zero,[IntPtr]::Zero)
Start-Process -FilePath $exe
