$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Windows.Forms,System.IO.Compression,System.IO.Compression.FileSystem
[void][Reflection.Assembly]::LoadFrom((Resolve-Path "$PSScriptRoot\..\dist\MoonSweepGuideSetup.exe").Path)
"Detected: $([Setup]::Detect())"
$root=Join-Path ([IO.Path]::GetTempPath()) ('guide-test-'+[guid]::NewGuid().ToString('N'))
$game=Join-Path $root 'steamapps\common\Moon Sweepers'
New-Item -ItemType Directory -Path "$game\MoonSweepers_Data" -Force | Out-Null
try {
    New-Item -ItemType File -Path "$game\MoonSweepers.exe","$game\GameAssembly.dll" | Out-Null
    Set-Content "$root\steamapps\appmanifest_5335510.acf" '"installdir" "Moon Sweepers"'
    if ([Setup]::Find($root) -ne $game) {throw 'Detection failed'}
    $zip=Join-Path $root 'loader.zip'
    Set-Content $zip 'bad'
    try {[Setup]::Install($game,$zip); throw 'Bad download accepted'} catch {if($_.Exception.Message -notmatch 'verification failed'){throw}}
    Set-Content "$game\winhttp.dll" 'keep'
    try {[Setup]::Install($game,$zip); throw 'Conflict accepted'} catch {if($_.Exception.Message -notmatch 'Existing loader'){throw}}
    if ((Get-Content "$game\winhttp.dll") -ne 'keep') {throw 'Conflict overwritten'}
    Remove-Item -LiteralPath "$game\winhttp.dll"
    [Setup]::Download($zip)
    [Setup]::Install($game,$zip)
    [Setup]::Install($game,$zip)
    if (![Setup]::AlreadyInstalled($game)) {throw 'Install failed'}
    if ((Get-FileHash "$game\BepInEx\plugins\MoonSweepGuide\MoonSweepGuide.dll").Hash -ne (Get-FileHash "$PSScriptRoot\..\plugin\bin\Release\net6.0\MoonSweepGuide.dll").Hash) {throw 'DLL mismatch'}
    'PASS detection, corrupt archive, conflict, live download, install, repeat and DLL hash'
} finally {
    if ((Resolve-Path -LiteralPath $root).Path -eq $root -and (Split-Path $root -Leaf) -match '^guide-test-[a-f0-9]{32}$') {Remove-Item -LiteralPath $root -Recurse -Force}
}
