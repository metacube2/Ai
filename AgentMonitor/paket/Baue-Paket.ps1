# Baut das Paket fuer andere Benutzer: eigenstaendiges Programm (mit .NET-Laufzeit), Skripte, Anleitung, ZIP.
# Aufruf aus dem Repo-Ordner: powershell -ExecutionPolicy Bypass -File .\paket\Baue-Paket.ps1 [-ZipPfad <Datei>]
[CmdletBinding()]
param(
    [string]$ZipPfad = (Join-Path $env:USERPROFILE ("Downloads\AgentMonitor_Paket_{0}.zip" -f (Get-Date -Format 'yyyy-MM-dd'))),
    # Bereitstellung als entpackter Ordner (zum Verteilen auf ein Laufwerk); leer = nur ZIP
    [string]$Ordner = (Join-Path $env:USERPROFILE ("Downloads\AgentMonitor_Paket_{0}" -f (Get-Date -Format 'yyyy-MM-dd'))),
    # Gemeinsamer Schluessel fuer tts.ingok.ch (Datei ausserhalb des Repos, das Repo ist oeffentlich).
    # Kommt als tts_schluessel.txt ins Paket und steht dort LESBAR: wer das Paket hat, hat den Schluessel.
    [string]$SchluesselDatei = (Join-Path $env:APPDATA 'AgentMonitor\paket_tts_schluessel.txt')
)
$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
$work = Join-Path ([System.IO.Path]::GetTempPath()) ("AgentMonitor_Paket_" + [guid]::NewGuid().ToString('N'))
$pkg = Join-Path $work 'AgentMonitor_Paket'
$bin = Join-Path $pkg 'bin'
New-Item -ItemType Directory -Force -Path $bin | Out-Null

Push-Location $repo
try {
    # Beide Programme in denselben Ordner: gleiche Laufzeit, die Dateien werden gemeinsam genutzt
    dotnet publish src/AgentMonitor.App -c Release -r win-x64 --self-contained true -p:PublishReadyToRun=true -o $bin --nologo
    if ($LASTEXITCODE -ne 0) { throw 'Build der App fehlgeschlagen' }
    dotnet publish src/AgentMonitor.StatusLine -c Release -r win-x64 --self-contained true -p:PublishReadyToRun=true -o $bin --nologo
    if ($LASTEXITCODE -ne 0) { throw 'Build der Statuszeile fehlgeschlagen' }
    # Update-Helfer (seit 03.12.2026): installiert spaetere Releases von GitHub, waehrend der Monitor beendet ist
    dotnet publish src/AgentMonitor.Updater -c Release -r win-x64 --self-contained true -p:PublishReadyToRun=true -o $bin --nologo
    if ($LASTEXITCODE -ne 0) { throw 'Build des Update-Helfers fehlgeschlagen' }
} finally { Pop-Location }

Get-ChildItem $bin -Filter '*.pdb' | Remove-Item -Force
foreach ($f in 'Setup-AgentMonitor.ps1', 'Setup-AgentMonitor.cmd', 'Entfernen-AgentMonitor.ps1', 'Entfernen-AgentMonitor.cmd', 'ANLEITUNG.md', 'vorlesen_claude_md.txt') {
    Copy-Item (Join-Path $PSScriptRoot $f) $pkg
}
$hatSchluessel = $false
if ($SchluesselDatei -and (Test-Path $SchluesselDatei) -and ((Get-Content $SchluesselDatei -Raw).Trim().Length -gt 0)) {
    Copy-Item $SchluesselDatei (Join-Path $pkg 'tts_schluessel.txt')
    $hatSchluessel = $true
} else {
    Write-Warning "Kein Sprachschluessel ($SchluesselDatei): Paket ohne Schluessel, andere hoeren die Windows-Stimme."
}
Set-Content -Path (Join-Path $pkg 'VERSION.txt') -Encoding UTF8 -Value @(
    "Agenten-Monitor Paket vom $(Get-Date -Format 'yyyy-MM-dd HH:mm')",
    "Repo-Stand: $(git -C $repo rev-parse --short HEAD)",
    "Sprachschluessel enthalten: $(if ($hatSchluessel) { 'ja (tts_schluessel.txt)' } else { 'nein' })")

if (Test-Path $ZipPfad) { Remove-Item $ZipPfad -Force }
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($pkg, $ZipPfad, [System.IO.Compression.CompressionLevel]::Optimal, $true)
if ($Ordner) {
    if (Test-Path $Ordner) { Remove-Item -Recurse -Force $Ordner }
    Copy-Item -Recurse $pkg $Ordner
    "Ordner: $Ordner"
}
Remove-Item -Recurse -Force $work
"{0}  ({1:N1} MB)" -f $ZipPfad, ((Get-Item $ZipPfad).Length / 1MB)
