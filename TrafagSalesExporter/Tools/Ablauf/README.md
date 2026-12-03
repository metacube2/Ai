# ablauf: Zeitstempel und Standardzeilen fuer den Abschluss

Stand: 2026-12-03 (neu, gehoert zu den Skills unter `.claude/skills/`)

Kleines Konsolenwerkzeug fuer die wiederkehrenden Schritte beim Arbeiten im Repository. **Jede Uhrzeit kommt aus der Uhr**,
nie aus dem Kopf: neun Eintraege in `docs/rag/LEARNINGS.md` bis zum 02.12.2026 betreffen von Hand getippte Zeiten.
Zeilenenden und BOM jeder Datei bleiben erhalten, geschrieben wird ueber eine Zwischendatei.

Aufruf aus dem Projektordner (Git-Bash oder PowerShell):

```
dotnet run --project Tools/Ablauf -- <befehl> …
```

| Befehl | Wirkung |
|---|---|
| `zeit` | zeigt die Uhrzeit in den drei ueblichen Formen |
| `koord offen` | listet nur die offenen Zeilen aus „Aktive Bereiche“ (statt die Datei ganz zu lesen) |
| `koord reservieren --agent "…" --bereich "…" --dateien "…"` | neue Zeile oben, Status „in Arbeit seit TT.MM. HH:mm“ |
| `koord schliessen --treffer "<Teil des Sitzungsnamens>" --ergebnis "…"` | setzt den Status der einen passenden offenen Zeile auf „abgeschlossen TT.MM. HH:mm, Reservierung frei.“ |
| `koord aufraeumen [--tage 7] [--probe]` | verschiebt abgeschlossene Zeilen und alte Kurzindex-Zeilen unveraendert in die Historie; juengere bekommen eine Kurzindex-Zeile; prueft, dass keine Zeile verloren geht |
| `stand --datei <md> --text "…" [--im-titel]` | setzt „Stand: JJJJ-MM-TT HH:mm (…); davor …“ voran; mit `--im-titel` in der Titelzeile hinter „nachgefuehrt bis “ |
| `lastchange --titel "…" --punkt "…"` | neuer Abschnitt oben in `lastchange.md` |
| `todo setze --nr <Nr> --schritt "…" [--status "…"] [--erledigt]` | stellt „Stand TT.MM. HH:mm: …“ vor den naechsten Schritt, prueft die Feldzahl; danach `wochen_todo_xlsx.py` laufen lassen |
| `selbsttest` | prueft alle Befehle an Wegwerfdateien |

Regeln, die das Werkzeug durchsetzt: genau eine passende offene Zeile beim Schliessen; Tabulator oder Zeilenumbruch im
Todo-Text wird abgelehnt; `aufraeumen` laesst alles stehen, was nicht eindeutig abgeschlossen ist, und nennt diese Zeilen.

Nicht im Werkzeug: der Deploy-Befehl (muss genau und allein abgesetzt werden, `CLAUDE.md` Abschnitt 5), das Erzeugen der
`.xlsx` und Git.
