$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    New-Item -ItemType Directory -Path 'build','dist','docs' -Force | Out-Null
    $common = @('/nologo','/warnaserror+','/platform:x64','/optimize+','/codepage:65001','/win32manifest:app.manifest')
    & $csc @common /target:exe /main:MoonSweepGuide.Checks /out:build\Checks.exe src\*.cs tests\Checks.cs
    if ($LASTEXITCODE) { throw 'Test build failed' }
    & .\build\Checks.exe
    if ($LASTEXITCODE) { throw 'Checks failed' }
    & $csc @common /target:winexe /win32icon:build\Guide.ico /out:dist\MoonSweepGuide.exe src\*.cs
    if ($LASTEXITCODE) { throw 'Overlay build failed' }
    Get-FileHash -Algorithm SHA256 -LiteralPath '.\dist\MoonSweepGuide.exe'
}
finally { Pop-Location }
