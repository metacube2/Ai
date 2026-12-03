# Agenten-Monitor: Paket zum Einrichten

Kleines Windows-Fenster, das live zeigt, was jede Claude-Code-Sitzung auf deinem Rechner gerade tut: Hauptagent und
Unteragenten, jede Aktion mit Balken und Prozent, Aufgaben-Fortschritt, Planverbrauch (5 Stunden und Woche) und Tokens
des Tages. Er hört nur zu. Claude arbeitet genauso weiter, wenn er läuft oder nicht.

Dieses Paket enthält das Programm samt .NET-Laufzeit. Du musst nichts installieren und brauchst keine
Administratorrechte. Spätere Versionen kommen von selbst (siehe „Auto-Update“).

## Einrichten

1. ZIP entpacken (irgendein Ordner, zum Beispiel `C:\Tools\AgentMonitor_Paket`). Den Ordner nach dem Einrichten nicht
   mehr brauchen; das Programm wird nach `%LOCALAPPDATA%\AgentMonitor\app` kopiert.
2. **`Setup-AgentMonitor.cmd` doppelklicken.** Falls Windows warnt („Der Computer wurde durch Windows geschützt“):
   „Weitere Informationen“ und „Trotzdem ausführen“. Das Programm ist nicht signiert.
3. Das Skript kopiert das Programm, trägt in `~\.claude\settings.json` die Hooks und die Statuszeile ein (vorher wird
   eine Sicherung `settings.json.before-agentmonitor-<Zeit>.bak` angelegt), und startet den Monitor.
4. **Alle offenen Claude-Sitzungen neu starten.** Hooks und Statuszeile gelten erst für neue Sitzungen.

Das Skript kann beliebig oft laufen (Aktualisierung). Bestehende Hooks anderer Werkzeuge in der `settings.json` bleiben
erhalten. Gibt es schon eine andere Statuszeile, bleibt sie, und das Skript meldet das; mit
`Setup-AgentMonitor.cmd -Force` ersetzt man sie, dann fehlt aber deren Anzeige.

## Prüfen

- Im Tray (Taskleiste unten rechts) erscheint das Symbol „Agenten-Monitor“, und das Fenster öffnet sich, sobald ein
  Agent arbeitet.
- Test ohne Claude: im Browser `http://127.0.0.1:47811/health` öffnen. Antwort 200 (leere Seite) heisst: läuft.
- In einer neuen Claude-Sitzung eine Frage stellen: Der Monitor zeigt „denkt“ und danach jede Aktion. Unten in Claude
  Code steht eine Zeile wie „Modell · 5h 34 % · Woche 12 % · Kontext 45 %“.

## Bedienung (kurz)

- Fenster: Nadel = immer im Vordergrund; es erscheint ohne Fokus zu stehlen, sobald ein Agent arbeitet, und blendet
  sich 8 Sekunden nach dem Ende aus. Schliessen blendet nur aus (Beenden über das Tray-Menü).
- Vergrössern: Strg + Mausrad, Strg + Plus/Minus, Strg + 0.
- Tray-Menü: Anzeigen, Modus, Grösse, Im Vordergrund, Klänge, Vorlesen, „Beim Anmelden starten“, Update, Beenden.
- Klänge für „Agent fertig“, „wartet auf dich“, „Fehler“: Systemsteuerung › Sound › Sounds › Programm „Agenten-Monitor“.
- Der Prozentbalken einer Aktion ist eine Schätzung nach der Dauer gleichartiger früherer Aktionen (der Monitor lernt
  sie). 100 % gibt es erst beim echten Ende.
- Den Planverbrauch (5 Stunden und Woche) meldet Claude Code nur bei manchen Abos. Fehlt er, steht dort
  „wird für dein Abo nicht gemeldet“. Das ist kein Fehler des Monitors.

## Vorlesen

Am Ende jeder Antwort liest der Monitor eine kurze Zusammenfassung vor (Stimme commanderdataTNG3, Sprachdienst
`tts.ingok.ch`). Dafür schreibt Claude am Ende jeder Antwort eine Zeile, die mit 🔊 beginnt; die Anweisung dazu trägt
das Setup in `~\.claude\CLAUDE.md` ein (markierter Block, Sicherung vorher).

- **Wichtig:** Der vorzulesende Text geht an den Sprachdienst `tts.ingok.ch` (privat betrieben vom Autor des Monitors). Wer das nicht
  will: Tray-Menü › Vorlesen › „Antwort vorlesen“ ausschalten.
- Tray-Menü › Vorlesen: an/aus, „Probe vorlesen“, Stimme wählen (z. B. horst oder commanderdataTNG3).
- Der Schlüssel für den Sprachdienst liegt dem Paket bei und wird beim ersten Start verschlüsselt. Bekommst du einen
  neuen Schlüssel: Tray-Menü › Vorlesen › „Neuen Schlüssel eintragen …“.
- Ohne Schlüssel oder ohne Netz spricht die Windows-Stimme. Die erste Ansage nach längerer Pause kann bis zwei Minuten
  dauern (der Dienst lädt die Stimme); eine Ansage, die zu spät käme, fällt weg.

## Auto-Update

Der Monitor aktualisiert sich selbst (seit Version 1.4.0, Dezember 2026). Wer noch eine ältere Version hat, richtet dieses
Paket einmal neu ein; danach kommt jede neue Version von selbst.

- **Prüfen:** 2 Minuten nach dem Start und dann alle 6 Stunden fragt er bei GitHub (öffentliches Repo `metacube2/Ai`,
  Releases mit Tag `agentmonitor-v…`) nach einer neueren Version. Mitgeschickt wird nur „AgentMonitor/<Version>“, nichts
  über dich oder deinen Rechner.
- **Installieren:** Er lädt das Update nach `%LOCALAPPDATA%\AgentMonitor\update`, prüft die Prüfsumme und installiert es,
  **sobald keine Claude-Sitzung arbeitet** (keine denkt, arbeitet oder wartet auf dich, seit 3 Minuten Ruhe). Dafür
  beendet sich der Monitor kurz; das Hilfsprogramm `AgentMonitorUpdater.exe` sichert das alte Programm nach
  `%LOCALAPPDATA%\AgentMonitor\app_vorher_<Version>`, kopiert das neue und startet den Monitor wieder unsichtbar im Tray.
- **Rückfall:** Startet die neue Version nicht, legt das Hilfsprogramm die alte zurück und startet sie. Der Monitor meldet
  das im Tray und versucht diese Version nicht noch einmal von selbst.
- **Nie angefasst:** Einstellungen und Schlüssel (`%APPDATA%\AgentMonitor`), gelernte Dauern, Mail- und Ampeldaten. Ein
  Update enthält nur Programmdateien.
- **Schalter:** Tray-Menü › Update. „Automatisch prüfen“ und „Automatisch installieren, wenn keine Sitzung arbeitet“ sind
  ab Werk an. Nur prüfen: Installieren ausschalten; dann meldet der Monitor ein neues Update, und „Jetzt installieren“
  holt es. Dort steht auch die laufende Version (ebenso vorne in der Fusszeile des Fensters, z. B. „v1.4.0“).
- Protokoll: `%LOCALAPPDATA%\AgentMonitor\update\update.log`. Ohne Netz oder bei einem Fehler passiert nichts Sichtbares.

## Entfernen

`Entfernen-AgentMonitor.cmd` doppelklicken. Es nimmt nur die eigenen Hooks und die eigene Statuszeile aus der
`settings.json` (Sicherung vorher), entfernt den Autostart und löscht das Programm und den Update-Ordner. Einstellungen und
gelernte Dauern bleiben unter `%APPDATA%\AgentMonitor`, Sicherungen `app_vorher_*` unter `%LOCALAPPDATA%\AgentMonitor`.
Danach Claude-Sitzungen neu starten.

## Für Claude: was du über den Monitor wissen musst

Diese Abschnitte sind für Claude-Sitzungen auf diesem Rechner geschrieben. Wer eine Sitzung bittet, den Monitor zu
betreuen, kann auf diese Datei verweisen.

**Was er ist.** Ein lokaler Empfänger auf `127.0.0.1:47811`. Claude Code schickt ihm über HTTP-Hooks jedes Ereignis
(Auftrag, Werkzeugaufruf, Ende) und über die Statuszeile Modell und Planverbrauch. Der Monitor gibt nie Inhalt zurück,
speichert keine Befehle oder Pfade. Ins Netz gehen nur der Vorlesetext (Zeile 🔊 bzw. erster Absatz der Antwort) an den
Sprachdienst `tts.ingok.ch`, solange „Antwort vorlesen“ eingeschaltet ist, und die Update-Abfrage an GitHub (Release-Liste
und Download, ohne Inhalte, siehe „Auto-Update“). Gespeichert werden nur Einstellungen, die gelernten Dauern (Aktionsart
und Sekunden) und der letzte Planverbrauch unter `%APPDATA%\AgentMonitor`, dazu Zustand und Protokoll des Updates unter
`%LOCALAPPDATA%\AgentMonitor\update`.
Ein Update tauscht `%LOCALAPPDATA%\AgentMonitor\app` aus; dort keine eigenen Dateien ablegen.

**Was du beachten musst.**

- Die Hooks und die Statuszeile stehen in der **globalen** `~/.claude/settings.json` und gelten für alle Sitzungen und
  Projekte auf diesem Rechner. Nicht entfernen, nicht umformatieren, nicht überschreiben. Änderungen an der
  `settings.json` immer als Zusammenführen (nur den eigenen Schlüssel ändern), nie als Neuschreiben der Datei.
- „**Hook error … ECONNREFUSED**“ bei jedem Schritt heisst: Der Monitor läuft nicht. Claude arbeitet normal weiter. Dann
  den Monitor starten (`%LOCALAPPDATA%\AgentMonitor\app\AgentMonitor.exe`, am besten über das Tray-Symbol oder Autostart)
  und **nicht** die Hooks löschen.
- `statusLine.command` läuft unter Windows in der Git-Bash. Pfade dort immer mit Schrägstrichen
  (`C:/Users/…/AgentMonitorStatus.exe`), Backslashes werden verschluckt.
- Nicht `SessionStart` als HTTP-Hook eintragen; dafür unterstützt Claude Code keine HTTP-Hooks.
- Die Statuszeile wird bei jeder Antwort gestartet. Sie muss schnell sein und darf nie leer ausgeben, sonst blendet
  Claude Code sie aus. Nichts an `AgentMonitorStatus.exe` ändern.
- Erfundene Probewerte für den Planverbrauch nie stehen lassen: Nach einem Test den Monitor neu starten.

**Einrichten, wenn der Benutzer dich darum bittet.**

1. Prüfen, ob das ZIP vollständig entpackt ist (`bin\AgentMonitor.exe` neben `Setup-AgentMonitor.ps1`).
2. In PowerShell ausführen: `powershell -NoProfile -ExecutionPolicy Bypass -File .\Setup-AgentMonitor.ps1`
   (kein Passwort, kein Administrator nötig).
3. Die Ausgabe lesen: „Hooks: 14 neu“ oder „14 waren schon da“, „Statuszeile eingetragen/aktualisiert“ oder eine
   Warnung zu einer fremden Statuszeile (dann den Benutzer fragen, ob mit `-Force` ersetzt werden soll), „Monitor läuft
   (Health 200)“.
4. Dem Benutzer sagen, dass offene Claude-Sitzungen neu gestartet werden müssen.
5. Bei Fehlern: nichts von Hand in der `settings.json` flicken; die Sicherung `settings.json.before-agentmonitor-*.bak`
   zeigt den Stand vor dem Skript.

**Fehlersuche.**

| Beobachtung | Ursache und Schritt |
| --- | --- |
| Fenster bleibt leer | Sitzung wurde vor dem Einrichten gestartet: Claude neu starten |
| `Hook error … ECONNREFUSED` | Monitor läuft nicht: Tray prüfen, `AgentMonitor.exe` starten |
| `http://127.0.0.1:47811/health` antwortet nicht | Port belegt oder Monitor beendet: Prozess `AgentMonitor` im Task-Manager prüfen, neu starten |
| Statuszeile fehlt | Sitzung neu starten; `settings.json` muss `statusLine.command` mit Schrägstrichen enthalten |
| Keine 5h-/Wochenbalken | Abo meldet das Fenster nicht oder noch keine Antwort seit dem Start: normal |
| Skript meldet „bin fehlt“ | ZIP nicht vollständig entpackt |
| SmartScreen-Warnung | unsigniertes Programm: „Weitere Informationen“, „Trotzdem ausführen“ |
| Update kommt nicht | Tray › Update zeigt den Stand („wartet (eine Claude-Sitzung arbeitet)“, „Prüfung fehlgeschlagen …“); Protokoll `update\update.log`. Nichts von Hand in `app` kopieren |
| Nach einem Update fehlt etwas | `%LOCALAPPDATA%\AgentMonitor\app_vorher_<Version>` ist der vorige Stand; Monitor beenden, Ordner zurückkopieren, starten |

## Technik

| Teil | Inhalt |
| --- | --- |
| `bin\AgentMonitor.exe` | WPF-Fenster, Tray, Empfänger (`POST /hook`, `POST /status`, `GET /health`), nur auf 127.0.0.1, Port 47811 |
| `bin\AgentMonitorStatus.exe` | Statuszeile: liest das JSON von Claude Code, gibt es an den Monitor weiter, schreibt die Zeile |
| Autostart | `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, Wert `AgentMonitor` (trägt der Monitor beim ersten Start selbst ein) |
| `bin\AgentMonitorUpdater.exe` | Update-Hilfsprogramm: installiert ein Release mit Sicherung und Rückfall (läuft aus dem entpackten Update, nie aus `app`) |
| Einzelinstanz | ein zweiter Start beendet sich |
| Einstellungen | `%APPDATA%\AgentMonitor\settings.json` (auch die Update-Schalter), `dauern.json`, `planverbrauch.json` |
| Update | `%LOCALAPPDATA%\AgentMonitor\update` (Download, `zustand.json`, `ergebnis.json`, `update.log`) |
| Hooks | 14 Ereignisse als `{"type":"http","url":"http://127.0.0.1:47811/hook","timeout":2}` |

Quellcode, Tests und Verlauf: Repo `AgentMonitor`; dort steht in der README die ausführliche Fassung.
