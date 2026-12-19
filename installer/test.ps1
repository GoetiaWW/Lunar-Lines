param([string]$LoaderZip)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Windows.Forms,System.IO.Compression,System.IO.Compression.FileSystem
[void][Reflection.Assembly]::LoadFrom((Resolve-Path "$PSScriptRoot\..\dist\LunarLinesSetup.exe").Path)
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
    if ($LoaderZip) { Copy-Item -LiteralPath $LoaderZip -Destination $zip -Force } else { [Setup]::Download($zip) }
    [Setup]::Install($game,$zip)
    [Setup]::Install($game,$zip)
    if (![Setup]::AlreadyInstalled($game)) {throw 'Install failed'}
    if ((Get-FileHash "$game\BepInEx\plugins\MoonSweepGuide\MoonSweepGuide.dll").Hash -ne (Get-FileHash "$PSScriptRoot\..\plugin\bin\Release\net6.0\MoonSweepGuide.dll").Hash) {throw 'DLL mismatch'}
    'PASS detection, corrupt archive, conflict, verified package, install, repeat and DLL hash'
    $dir="$game\BepInEx\plugins\MoonSweepGuide"
    $dll="$dir\MoonSweepGuide.dll"
    $expected=(Get-FileHash $dll).Hash
    $loader=(Get-FileHash "$game\winhttp.dll").Hash
    Set-Content "$dir\keep.txt" 'keep'
    Set-Content "$game\BepInEx\plugins\Other.dll" 'keep'
    [Setup]::Uninstall($game)
    if ((Test-Path $dll) -or (Get-Content "$dir\keep.txt") -ne 'keep' -or (Get-Content "$game\BepInEx\plugins\Other.dll") -ne 'keep' -or (Get-FileHash "$game\winhttp.dll").Hash -ne $loader) {throw 'Unsafe removal'}
    [Setup]::Install($game,$null)
    if ((Get-FileHash $dll).Hash -ne $expected) {throw 'Offline reinstall failed'}
    Set-Content $dll 'changed'
    try {[Setup]::Uninstall($game);throw 'Changed plugin removed'} catch {if($_.Exception.Message -notmatch 'differs'){throw}}
    if ((Get-Content $dll) -ne 'changed') {throw 'Changed file damaged'}
    'PASS uninstall, preserved loader and other files, offline reinstall, modified plugin protection'
} finally {
    if ((Resolve-Path -LiteralPath $root).Path -eq $root -and (Split-Path $root -Leaf) -match '^guide-test-[a-f0-9]{32}$') {Remove-Item -LiteralPath $root -Recurse -Force}
}
