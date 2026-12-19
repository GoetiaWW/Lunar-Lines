$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $plugin = '..\plugin\bin\Release\net6.0\MoonSweepGuide.dll'
    if (!(Test-Path -LiteralPath $plugin)) { throw 'Build the plugin first.' }
    New-Item -ItemType Directory -Force -Path '..\dist' | Out-Null
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /codepage:65001 /optimize+ /reference:System.IO.Compression.dll /reference:System.IO.Compression.FileSystem.dll "/resource:$plugin,Guide" /out:..\dist\MoonSweepGuideSetup.exe Setup.cs
    if ($LASTEXITCODE) { throw 'Build failed' }
}
finally { Pop-Location }
