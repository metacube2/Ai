---
name: sap-gui-sitzung
description: Verwenden vor jedem SAP-GUI-Scripting in T76 mit den Skripten unter .tmp_sap_probe/*.vbs, um eine eigene Sitzung zu öffnen, nur in ihr zu arbeiten, Dialoge zu lesen und sie wieder zu schliessen. Auch nötig, wenn ein OK-Code oder SAP-Name mit führendem / aus Git-Bash übergeben wird oder sich keine eigene Sitzung öffnen lässt.
---

# SAP-GUI-Sitzung in T76: öffnen, bedienen, schliessen

Die Sicherheitsgrenzen (kein Passwort, welches System beschrieben werden darf, P76, Transporte) stehen in
`.claude/agents/sap-t76.md` unter „Zugang“ und „Grenzen“ und gelten hier unverändert. Dieser Skill beschreibt nur das Wie
für T76 Mandant 100. Das Wissen dahinter steht in `saptasks/SAP_ARBEITSWEISE_UND_WERKZEUGE.md`, Abschnitte 0 bis 2 und 6;
die Befehle der Hilfe und der übrige Skriptbestand mit ihrem Sitzungsschutz stehen in [werkzeuge.md](werkzeuge.md).

Alle Aufrufe aus dem Projektordner `TrafagSalesExporter`. Das zentrale Werkzeug ist `.tmp_sap_probe/SapGuiT76Hilfe.vbs`.

## 1. Vor dem ersten Schritt

1. **SAP Logon läuft?** In PowerShell `Get-Process saplogon`. Fehlt der Prozess, meldet die Hilfe nur „Ungültige Syntax“.
   Dann Ingo bitten, SAP Logon zu starten und sich an T76 anzumelden; selbst nie anmelden.
2. **Scripting erlaubt?** Kommt „Erlaubnis verweigert: 'a.GetScriptingEngine'“, den Aufruf einmal wiederholen. Bleibt es,
   muss Ingo die Warnungen mit `.tmp_sap_probe/Set-SapScriptingWarnings.ps1 -Aus` abschalten (Abschnitt 0). Dieses Skript
   startet nie ein Agent.
3. **Shell wählen.** Git-Bash schreibt jedes Argument mit führendem `/` in einen Pfad um: aus `/nSE16` wird
   `C:/Program Files/Git/nSE16`, aus `/i` wird `I:/`, und SAP meldet „Transaktion C:/PROGRAM FILES/GIT existiert nicht“.
   Das betrifft OK-Codes, Element-Ids und Namen wie `/IWBEP/...`. Aus Bash deshalb jeden cscript-Aufruf mit der Variablen
   im selben Befehl absetzen:

   ```
   MSYS_NO_PATHCONV=1 cscript //nologo .tmp_sap_probe/SapGuiT76Hilfe.vbs ok <n> /nSE16 > <scratchpad>/t76_ok.txt 2>&1
   ```

   Ein `export` in einem früheren Aufruf wirkt nicht, weil die Bash-Sitzung keine Variablen behält. Aus PowerShell tritt
   die Umschreibung nicht auf. Mit der Variablen werden auch Dateipfade wie `/c/...` nicht mehr umgeschrieben; Dateien
   deshalb als Windows-Pfad oder relativ zum Projektordner angeben. In OData-Adressen `$filter` und `$top` in einfache
   Anführungszeichen setzen.
4. **Ausgabe immer in eine Datei umleiten** und danach gezielt lesen oder zählen. Eine in der Pipeline gekappte
   cscript-Ausgabe liefert Exitcode 255 statt eines Ergebnisses.

## 2. Eigene Sitzung öffnen

```
MSYS_NO_PATHCONV=1 cscript //nologo .tmp_sap_probe/SapGuiT76Hilfe.vbs info > <scratchpad>/t76_vorher.txt 2>&1
MSYS_NO_PATHCONV=1 cscript //nologo .tmp_sap_probe/SapGuiT76Hilfe.vbs neu  > <scratchpad>/t76_neu.txt 2>&1
MSYS_NO_PATHCONV=1 cscript //nologo .tmp_sap_probe/SapGuiT76Hilfe.vbs info > <scratchpad>/t76_nachher.txt 2>&1
```

- `neu` meldet `neue Index=<n> ID=/app/con[x]/ses[y]` und merkt sich die Id in `.tmp_sap_probe/t76_eigene_sitzung.txt`.
  Weiter nur, wenn `info` nachher genau eine Sitzung mehr zeigt und die gemeldete Id darunter ist.
- `<n>` ist der Index innerhalb der T76-Verbindung, nicht die Id. Die Hilfe prüft bei jedem Befehl, dass `<n>` auf die
  gemerkte Id zeigt, und bricht bei `ses[0]` ab. Die Sitzung `ses[0]` gehört Ingo und wird nie angefasst, auch nicht lesend.
- Indizes verschieben sich, wenn jemand eine Sitzung schliesst, und nach einer Neuanmeldung kann P76 vor T76 stehen. Vor
  jedem Schritt mit einem anderen Skript als der Hilfe deshalb `info` lesen und den Index neu bestimmen.
- **Öffnet `neu` keine Sitzung** („ABBRUCH: keine neue Sitzung entstanden“): höchstens noch einmal versuchen, dann
  aufhören. Keine andere Sitzung übernehmen, nicht über `ses[0]` ausweichen. Ingo bitten, ein zweites T76-Fenster zu öffnen
  oder den Schritt selbst auszuführen, und danach mit `info` neu beginnen.
- **Parallele Agenten** teilen sich sonst die Id-Datei, weil sie neben dem Skript liegt. Jeder Agent kopiert
  `SapGuiT76Hilfe.vbs` (und bei Bedarf `SapGuiT76GatewayGet.vbs`) in einen eigenen Ordner im Scratchpad und ruft die Kopie
  auf; die Id-Datei entsteht dann dort.

## 3. Bedienen

Jeder Befehl der Hilfe gibt am Ende System, Transaktion, offene Fenster und Statuszeile aus. Ein zusätzlicher Dump ist
nach einem Knopfdruck meist unnötig.

1. Navigieren: `ok <n> /nSE16`.
2. Bild verstehen: `dump <n> [fenster] [tiefe]` liefert Id, Typ, Text und Tooltip. Die Ids aus dem Dump nehmen, nie aus
   der Erinnerung.
3. Handeln: `set <n> <id> <wert>` (misst den Wert zurück), `press`, `vkey <n> <taste> [fenster]`, `select`, `check`,
   `combo` über den Schlüssel.
4. **Vor dem bestätigenden Enter** alle gesetzten Feldwerte im Bild zurücklesen. Ein zweites Enter übernimmt sonst eine
   Warnung samt fehlender Eingaben.
5. **Unbekannte Fenster zuerst lesen** (`dump <n> 1`, Meldungstexte und Tooltips), dann entscheiden. Nie auf Verdacht
   wegklicken, nie Knöpfe nach ihrer Lage deuten.
6. Die Statuszeile ist nach manchen Schritten leer, obwohl ein Fehler am Bildschirm steht. Schreibschritte über ein
   Zustandsfeld oder per RFC zurückmessen (Abschnitt 2 und Skill `sap-lesen`).
7. Meldet ein Skript „The control could not be found by id“, hat sich das Bild geändert: neu dumpen, nicht wiederholen.
8. Andere Skripte aus `.tmp_sap_probe/` prüfen die gemerkte Id meist nicht; manche nehmen fest die erste Verbindung oder
   suchen die Sitzung über den Transaktionscode und können so Ingos Sitzung treffen. Welche das sind, steht in
   [werkzeuge.md](werkzeuge.md). Vor jedem solchen Aufruf `info` lesen.
9. Laufen Skripte still ohne Wirkung, ist oft die GUI-Verbindung abgerissen; das zeigt nur ein Windows-Dialog von saplogon.
   Dann anhalten und Ingo melden, nicht blind wiederholen.
10. Lehnt der Auto-Modus einen Befehl ab: nicht mit Varianten weiterprobieren, anhalten und den Befehl nennen.

## 4. Schliessen

```
MSYS_NO_PATHCONV=1 cscript //nologo .tmp_sap_probe/SapGuiT76Hilfe.vbs zu <n> > <scratchpad>/t76_zu.txt 2>&1
MSYS_NO_PATHCONV=1 cscript //nologo .tmp_sap_probe/SapGuiT76Hilfe.vbs info > <scratchpad>/t76_ende.txt 2>&1
```

- `zu` schickt den OK-Code `/i`, löscht die gemerkte Id und meldet die verbleibende Zahl der Sitzungen. Danach dürfen in
  `info` nur noch Ingos Sitzungen stehen.
- Hängt ein Dialog, ihn erst lesen, mit F12 (`vkey <n> 12`) abbrechen und dann `zu` aufrufen. Fremde Sitzungen nie
  schliessen.
- Nach dem Aktivieren einer Klasse bricht eine Sitzung, die die alte Fassung geladen hat, mit
  `LOAD_PROGRAM_CLASS_MISMATCH` ab. Eigene Sitzung mit `zu` schliessen und mit `neu` eine frische öffnen.
- Ob die Scripting-Warnungen wieder eingeschaltet werden (`Set-SapScriptingWarnings.ps1 -Ein`), entscheidet Ingo.

## Fallstricke

- Arbeiten in Ingos Sitzung über einen festen oder veralteten Index (LEARNINGS 16.10., 09.11., 27.11.2026). Nur den
  Index aus `neu` bzw. dem letzten `info` verwenden.
- `neu` nahm früher still die letzte Sitzung der Liste; heute gilt der Id-Vergleich vorher und nachher, trotzdem
  `info` davor und danach lesen (LEARNINGS 11.11.2026).
- OK-Codes mit `/` aus Git-Bash ohne `MSYS_NO_PATHCONV` (LEARNINGS 01.10., 07.10., 15.10., 02.11., 25.11.2026).
- `CreateSession` blieb in P76 zweimal ohne Wirkung, weil dort nur `ses[0]` offen war (LEARNINGS 02.12.2026); für T76
  gilt dasselbe Vorgehen.
- Dialog ungelesen weggeklickt, das Sichern war nicht erfolgt (LEARNINGS 05.10.2026); Layoutknopf nach der Lage gedeutet
  (LEARNINGS 03.11.2026).
- `set` kann kein Feld leeren, weil cscript leere Argumente weglässt (LEARNINGS 18.11.2026).
- Zwei Agenten mit derselben Id-Datei (LEARNINGS 01.12.2026) und parallel laufende Agenten, die Indizes verschieben
  (LEARNINGS 02.12.2026).
