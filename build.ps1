$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    New-Item -ItemType Directory -Force dist | Out-Null
    & $csc /nologo /target:winexe /platform:x64 /optimize+ /win32icon:assets\shredder-metal-empty.ico /resource:assets\shred.wav,shred.wav /reference:Accessibility.dll /out:dist\RecycleShredder.exe src\RecycleEffect.cs src\IconGeometry.cs
    if ($LASTEXITCODE) { throw 'C# compilation failed.' }
    Copy-Item assets\*.ico dist -Force
    Copy-Item install.ps1,uninstall.ps1,README.md,LICENSE dist -Force
    New-Item -ItemType Directory -Force dist\docs | Out-Null
    Copy-Item docs\demo.gif dist\docs -Force
} finally { Pop-Location }
