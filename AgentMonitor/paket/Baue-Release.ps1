# Baut ein Release fuer das Auto-Update (seit 03.12.2026): Tests, Programm wie im Paket (win-x64, mit .NET-Laufzeit),
# Zip AgentMonitor_win-x64_<Version>.zip mit app\ (Monitor, Statuszeile, Update-Helfer), werkzeug\ampel.exe und
# release.json, dazu die Pruefsumme .sha256. Prueft das Zip auf verbotene Dateien, Mailadressen und Schluessel und bricht
# sonst ab. Veroeffentlicht NICHTS: Am Ende steht der fertige gh-Befehl; ausfuehren nur nach ausdruecklicher Freigabe.
#
# Aufruf aus dem Repo-Ordner:
#   powershell -NoProfile -ExecutionPolicy Bypass -File .\paket\Baue-Release.ps1 [-Ausgabe <Ordner>] [-OhneTests]
#
# Version: Directory.Build.props im Repo (vor jedem Release erhoehen, sonst findet der Updater nichts Neues).
# Das Repo ist oeffentlich: keine Namen, Adressen, Schluessel, Einstellungen oder Daten ins Zip.
[CmdletBinding()]
param(
    [string]$Ausgabe = (Join-Path $env:USERPROFILE 'Downloads\AgentMonitor_Release'),
    # Dateien mit bekannten Geheimnissen (je Zeile eines); keines davon darf im Zip vorkommen
    [string[]]$GeheimnisDateien = @((Join-Path $env:APPDATA 'AgentMonitor\paket_tts_schluessel.txt')),
    # Lokale Liste gesperrter Namen (Personen, Firma, Benutzerpfad; je Zeile einer, # = Kommentar), ausserhalb des
    # oeffentlichen Repos. Gesucht in Textdateien und den eigenen Programmen. Fehlt sie, warnt das Skript.
    [string[]]$NamenDateien = @((Join-Path $env:APPDATA 'AgentMonitor\release_gesperrte_namen.txt')),
    [switch]$OhneTests,
    # Bauen trotz nicht eingecheckter Aenderungen (nur zum Ausprobieren; so ein Stand ist nicht reproduzierbar)
    [switch]$TrotzAenderungen
)
$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent

[xml]$props = Get-Content -Raw (Join-Path $repo 'Directory.Build.props')
$version = @($props.Project.PropertyGroup | ForEach-Object { $_.Version } | Where-Object { $_ })[0]
if (-not $version -or $version -notmatch '^\d+\.\d+\.\d+$') { throw "Version in Directory.Build.props fehlt oder ist nicht x.y.z: '$version'" }

$commit = (git -C $repo rev-parse --short HEAD).Trim()
$changes = git -C $repo status --porcelain
if ($changes -and -not $TrotzAenderungen) {
    throw "Nicht eingecheckte Aenderungen im Repo. Erst committen (oder -TrotzAenderungen fuer einen Probelauf).`n$($changes -join "`n")"
}

$zipName = "AgentMonitor_win-x64_$version.zip"
$tag = "agentmonitor-v$version"
Write-Host "Release $tag (Repo-Stand $commit)"

if (-not $OhneTests) {
    # Tests im Debug-Bau: ein Release-Bau mit .pdb wuerde sonst von publish wiederverwendet und braechte den Pfad des
    # Bau-Rechners (C:\Users\<name>\...\AgentMonitor.Core.pdb) ins Zip (am 03.12.2026 von der Namensliste gefunden).
    dotnet test (Join-Path $repo 'tests\AgentMonitor.Tests') --nologo
    if ($LASTEXITCODE -ne 0) { throw 'Tests fehlgeschlagen' }
}
# Release-Ausgaben vorher loeschen, damit publish alles mit DebugType=none neu baut (keine alten Teile mit Pfaden).
Get-ChildItem (Join-Path $repo 'src') -Directory | ForEach-Object {
    foreach ($d in 'bin\Release', 'obj\Release') {
        $p = Join-Path $_.FullName $d
        if (Test-Path $p) { Remove-Item -Recurse -Force $p }
    }
}

$work = Join-Path ([System.IO.Path]::GetTempPath()) ("AgentMonitor_Release_" + [guid]::NewGuid().ToString('N'))
$inhalt = Join-Path $work 'inhalt'
$app = Join-Path $inhalt 'app'
$werkzeug = Join-Path $inhalt 'werkzeug'
$ampelTmp = Join-Path $work 'ampel'
New-Item -ItemType Directory -Force -Path $app, $werkzeug, $ampelTmp | Out-Null

try {
    Push-Location $repo
    try {
        # Monitor, Statuszeile und Helfer in denselben Ordner: gemeinsame .NET-Laufzeit (wie im Paket).
        # DebugType=none: keine .pdb und kein Pfad des Bau-Rechners im Programm.
        $common = @('-c', 'Release', '-r', 'win-x64', '--self-contained', 'true', '-p:PublishReadyToRun=true', '-p:DebugType=none', '-p:DebugSymbols=false', '-o', $app, '--nologo')
        foreach ($p in 'src/AgentMonitor.App', 'src/AgentMonitor.StatusLine', 'src/AgentMonitor.Updater') {
            dotnet publish $p @common
            if ($LASTEXITCODE -ne 0) { throw "Build fehlgeschlagen: $p" }
        }
        # ampel.exe wie bisher: eine Datei, nutzt die installierte .NET-Laufzeit
        dotnet publish src/AgentMonitor.Ampel -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:DebugType=none -p:DebugSymbols=false -o $ampelTmp --nologo
        if ($LASTEXITCODE -ne 0) { throw 'Build von ampel.exe fehlgeschlagen' }
    } finally { Pop-Location }

    Copy-Item (Join-Path $ampelTmp 'ampel.exe') $werkzeug
    Get-ChildItem $app -Recurse -Filter '*.pdb' | Remove-Item -Force
    $utf8 = New-Object System.Text.UTF8Encoding($false)
    $manifest = [ordered]@{ version = $version; tag = $tag; commit = $commit; gebaut = (Get-Date -Format 'yyyy-MM-ddTHH:mm:sszzz') }
    [System.IO.File]::WriteAllText((Join-Path $inhalt 'release.json'), ($manifest | ConvertTo-Json), $utf8)

    # Eigene Version im gebauten Programm muss stimmen
    $helper = Join-Path $app 'AgentMonitorUpdater.exe'
    $built = (& $helper --version).Trim()
    if ($built -ne $version) { throw "Gebaute Version '$built' passt nicht zu '$version'" }

    New-Item -ItemType Directory -Force -Path $Ausgabe | Out-Null
    $zip = Join-Path $Ausgabe $zipName
    if (Test-Path $zip) { Remove-Item $zip -Force }
    # Eintraege einzeln mit "/" anlegen: ZipFile.CreateFromDirectory unter Windows PowerShell 5.1 schreibt "\" in die
    # Namen (am 03.12.2026 gesehen), das ist nicht normgerecht.
    Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
    $archive = [System.IO.Compression.ZipFile]::Open($zip, [System.IO.Compression.ZipArchiveMode]::Create)
    try {
        $base = (Resolve-Path $inhalt).Path.TrimEnd('\') + '\'
        foreach ($f in Get-ChildItem $inhalt -Recurse -File) {
            $name = $f.FullName.Substring($base.Length) -replace '\\', '/'
            [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $f.FullName, $name, [System.IO.Compression.CompressionLevel]::Optimal) | Out-Null
        }
    } finally { $archive.Dispose() }

    # Pruefung mit genau dem Code, der auch in den Tests steckt (Core/Update/ReleaseCheck)
    $checkArgs = @('--pruefe-release', $zip)
    foreach ($g in $GeheimnisDateien) { if ($g -and (Test-Path $g)) { $checkArgs += @('--geheimnis-datei', $g) } }
    $hatNamen = $false
    foreach ($n in $NamenDateien) { if ($n -and (Test-Path $n)) { $checkArgs += @('--namen-datei', $n); $hatNamen = $true } }
    if (-not $hatNamen) { Write-Warning 'Keine lokale Namensliste: Personen- und Firmennamen werden nicht geprueft.' }
    & $helper @checkArgs
    if ($LASTEXITCODE -ne 0) {
        Remove-Item $zip -Force
        throw 'Release-Pruefung fehlgeschlagen: Zip geloescht, nichts veroeffentlichen.'
    }

    $hash = (Get-FileHash -Algorithm SHA256 -Path $zip).Hash.ToLowerInvariant()
    $sha = "$zip.sha256"
    [System.IO.File]::WriteAllText($sha, "$hash  $zipName`n", $utf8)
} finally {
    Remove-Item -Recurse -Force $work -ErrorAction SilentlyContinue
}

$mb = (Get-Item $zip).Length / 1MB
Write-Host ''
Write-Host ("Zip:        {0}  ({1:N1} MB)" -f $zip, $mb)
Write-Host "Pruefsumme: $sha  ($hash)"
Write-Host ''
Write-Host 'Vor dem Veroeffentlichen (nur nach ausdruecklicher Freigabe):'
Write-Host '  1. Stand in den oeffentlichen Branch bringen: in ..\Ai-werkzeuge'
Write-Host "     git subtree pull --prefix=AgentMonitor $(($repo -replace '\\', '/')) main ; git push"
Write-Host '  2. Dann diesen Befehl ausfuehren (legt den Tag auf den Branch, nicht auf main; nicht als "latest"):'
Write-Host ''
$notes = "Agenten-Monitor $version (Repo-Stand $commit). Nur Programmdateien fuer Windows x64: app (Monitor, Statuszeile, Update-Helfer, .NET-Laufzeit), werkzeug/ampel.exe. Keine Einstellungen, keine Daten, keine Schluessel. Installation automatisch ueber den Update-Helfer, wenn keine Claude-Sitzung arbeitet."
$cmd = "gh release create $tag `"$zip`" `"$sha`" --repo metacube2/Ai --target werkzeuge/agentmonitor-videodoku --title `"Agenten-Monitor $version`" --notes `"$notes`" --latest=false"
Write-Host $cmd
Write-Host ''
Write-Host 'NICHT ausgefuehrt.'
