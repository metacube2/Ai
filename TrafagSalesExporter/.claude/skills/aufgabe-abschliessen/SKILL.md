---
name: aufgabe-abschliessen
description: Verwenden, wenn eine Aufgabe im TrafagSalesExporter etwas geändert hat (Code, Daten, Doku, SAP, Deploy) und abgeschlossen wird. Führt in fester Reihenfolge durch Commit, Kopfstände, Issue-Log, Wochen_Todo samt xlsx, RAG-Kurzdateien, lastchange, LEARNINGS, Suche nach dem alten Stand, Ampel, Koordination und Suchindex. Nicht nötig für reine Auskünfte.
---

# Aufgabe abschliessen: eine Liste in fester Reihenfolge

Die Pflicht steht in `CLAUDE.md` Abschnitt 3 und gilt immer. Dieser Skill beschreibt nur, **wie** der Abschluss geht. Er
vereinigt die Fassungen aus `CLAUDE.md` 3, der Abschlussregel in `docs/rag/init.md` und dem Gedächtnis und nimmt
`lastchange.md`, Ampel und Suchindex dazu, die bisher in keiner Liste standen.

Uhrzeiten nie von Hand schreiben, sondern vom Werkzeug setzen lassen (LEARNINGS 17.11., 18.11., 19.11., 30.11., 01.12. und
zweimal 02.12.2026). Aufruf immer aus dem Projektordner `TrafagSalesExporter`:

```
dotnet run --project Tools/Ablauf -- <befehl>
```

Wo das Werkzeug nicht schreibt (Commit-Text, Issue-Log, Vermerk in einer Fachdatei), die Zeit vorher mit `zeit` ablesen.

## Kurzauskunft oder Abschluss?

- Hat sich im Repository und im Produktivsystem nichts geändert, ist die Aufgabe eine Kurzauskunft (`CLAUDE.md` 3a): Antwort
  im Chat, kein Commit, keine Doku, kein Koordinationseintrag. Ein dauerhafter Befund (Messung, Entscheid, widersprüchliche
  Doku) wird trotzdem im Chat ausdrücklich genannt, mit dem Angebot, ihn nachzuführen.
- Sagt Ingo „nur Auskunft“, „nur schauen“ oder „nur sagen“, gilt die Kurzauskunft; sagt er „vollständig“ oder
  „nachdokumentieren“, gilt die ganze Liste.
- Sobald Code, Daten, SAP, der Produktivstand oder eine Doku-Datei geändert wurde, gilt die ganze Liste. Ein angefangener Fix
  ist keine Kurzauskunft mehr.

## Die Liste

**1. Commit.** Entweder ein Commit am Ende für alles oder jetzt ein Funktionscommit (Code und Tests) und am Ende ein
Doku-Commit (Schritt 11). Zwei Bindungen gelten dabei: Eine Datei, die im Funktionscommit steckt, bekommt ihren Kopfstand im
selben Commit (LEARNINGS 13.10.2026), und eine LEARNINGS-Zeile zu einem Fehler, den dieser Commit behebt, gehört in denselben
Commit (`CLAUDE.md` 3 Punkt 6).

- Nur benannte Dateien stagen (`git add <pfad> …`), nie `git add -A` oder `git add .`; fremde unkommittierte Änderungen
  bleiben liegen (LEARNINGS 23.11.2026: ein 207-MB-Dump aus `TestResults` ging mit).
- Danach `git show --stat HEAD` gegen Nachricht und erwartete Grösse prüfen (LEARNINGS 15.10.2026: die Nachricht nannte eine
  Datei, die nicht im Commit war; 25.11.2026: Zeilenenden machten aus wenigen Zeilen 4'000).
- Geschäftsdaten von aussen (Dateien von Kollegen) vor dem Commit Ingo nennen (`router.md` Auto-Modus Punkt 4, LEARNINGS
  14.10.2026).

**2. Kopfstände der berührten Doku.** Jede inhaltlich geänderte Markdown-Datei bekommt einen neuen Kopfstand:

```
dotnet run --project Tools/Ablauf -- stand --datei <pfad.md> --text "<was sich geändert hat>"
```

Mit `--im-titel` für Dateien, deren Titelzeile „nachgefuehrt bis …“ trägt. Danach Titel, Abschnitt 1 und frühere Abschnitte
derselben Datei auf Widersprüche lesen: Überholtes als überholt markieren, die datierte Historie nicht umschreiben. Erledigtes
bekommt am betroffenen Absatz den Vermerk `*Erledigt JJJJ-MM-TT HH:MM:*` (`router.md` Regel 10), unveränderte Absätze keinen.

**3. Issue-Log.** `docs/Issue_Log_Konsolidiert_2026-08-12.tsv` ist die gültige Statusquelle (`router.md` Vorrangregel 2).
Ändert sich ein Issue, Status, Nächster Schritt und „Letztes Update“ nachführen. Das Datum kommt aus `zeit`; die Spalte
schreibt es überwiegend als `TT.MM.JJJJ`, `router.md` Regel 10 wünscht dazu die Uhrzeit.

- Das Werkzeug kennt das Issue-Log nicht. Nur gezielt ersetzen: der alte Teiltext muss genau einmal vorkommen, nie die ganze
  Zelle neu setzen (LEARNINGS 12.11.2026).
- Danach die Feldzahl prüfen: `awk -F'\t' '{print NF}' docs/Issue_Log_Konsolidiert_2026-08-12.tsv | sort | uniq -c`
  (LEARNINGS 11.11.2026: `perl -a` warf leere Endfelder weg).
- „Wartet auf X“ nur eintragen, wenn X die Frage nachweislich bekommen hat (LEARNINGS 12.11.2026).

**4. Wochen_Todo samt xlsx.** Ablauf im Skill `wochen-todo`. Kurz: `todo setze --nr <Nr> --schritt "…"` (mit `--status` oder
`--erledigt`), danach die xlsx neu erzeugen. Nach einem Transportimport auch `projektmanagement/Status_kurz.tsv` umstellen
(LEARNINGS 10.11.2026). Was an Ingo übergeben wird, bekommt eine Zeile mit Prüfschritt (LEARNINGS 02.12.2026).

**5. RAG-Kurzdateien.** `docs/rag/*.md` werden zu Sitzungsbeginn geladen; eine veraltete Aussage dort startet die nächste
Sitzung falsch. Die betroffenen Kurzdateien lesen und nachführen, Kopfstand wie in Schritt 2. Nach einem Deploy gehört die
Zeile in den Kurzstand von `docs/rag/DEPLOYMENT.md`, mit der Uhrzeit aus dem Deploy-Protokoll. Ändert sich eine Regel, auch
`docs/router/*.md` und die Agentendefinitionen unter `.claude/agents/` im selben Commit nachziehen.

**6. lastchange.md.**

```
dotnet run --project Tools/Ablauf -- lastchange --titel "<Thema>" --punkt "<Zeile>" --punkt "<Zeile>"
```

Das Werkzeug setzt einen neuen Abschnitt mit Datum und Uhrzeit oben in `lastchange.md`.

**7. LEARNINGS bei Fehlern.** Ist ein Fehler passiert oder ein alter wiederholt worden, eine Zeile in `docs/rag/LEARNINGS.md`
im passenden Abschnitt (Deploy und Server, SAP, Code Tests Werkzeuge, Arbeitsweise und Fachliches), direkt unter dem
Tabellenkopf:
`| JJJJ-MM-TT | was passiert ist | Regel daraus | Verweis auf die Fachdatei |`. Bei einer Wiederholung „Wiederholt (Fall
TT.MM.)“ voranstellen. Kopfstand mit `stand`. Commit siehe Schritt 1.

**8. Suche nach dem alten Stand.** Der häufigste Abschlussfehler ist ein Nachtrag, während Kopf, Router, RAG-Kurzdatei oder
Agentendefinition weiter den alten Stand sagen (LEARNINGS 29.10., 12.11., 16.11.2026). `git grep` sucht vom Projektordner aus
nur in diesem Ordner:

```
git grep -n -e "<alter Commit>" -e "<Transportnummer>" -e "<Basis des Arbeitszweigs>" -- "*.md" "*.tsv"
git grep -n -i -E "nicht deployed|nicht freigegeben|offen" -- <Dateien, die das Thema nennen>
```

Nach einem Deploy zusätzlich den bisherigen Produktiv-Commit suchen. Besonders prüfen: `docs/rag/`, `docs/router/`,
`.claude/agents/`, `zlo03/CLAUDE.md`, `projektmanagement/PROJEKTSTATUS.md`, `Status_kurz.tsv` und das Handbuch unter
`wwwroot/handbuch/kapitel/`. Jede Fundstelle nachführen oder als überholt markieren.

**9. Ampel im Agenten-Monitor.** Hat sich der Stand eines Themas geändert (erledigt, wartet, entschieden, deployed), die Ampel
über den privaten Skill `ampel-pflegen` nachführen. Er liegt nicht im Repository; fehlt er, den Schritt überspringen und es im
Bericht sagen. Statusquelle bleiben Issue-Log und Wochen_Todo.

**10. Koordination schliessen.** Nach Skill `koordination` Abschnitt 3: `koord schliessen` mit Ergebnis (Commits, Tests n/n,
Deploy ja oder nein mit Commit, SAP-Auftrag und Status, nachgeführte Doku), danach `stand --datei docs/AGENT_COORDINATION.md`.

**11. Doku-Commit.** Alle in Schritt 2 bis 10 geänderten Dateien benannt stagen (auch `Wochen_Todo.xlsx` und
`Status_kurz.xlsx`), committen und wieder `git show --stat HEAD` prüfen.

**12. Suchindex.** Nur wenn Markdown geändert wurde. Ein voller Lauf dauert lange, deshalb losgelöst starten und nicht als
Werkzeugaufruf mit Zeitgrenze (PowerShell, Projektordner):

```
Start-Process powershell -ArgumentList '-NoProfile','-ExecutionPolicy','Bypass','-File','Tools\Qdrant\Reindex-Docs.ps1','-WennVeraltet' -WindowStyle Hidden
```

Später mit `.\Tools\Qdrant\Reindex-Docs.ps1 -NurPruefen` nachsehen (Exitcode 0 aktuell, 3 veraltet). Ein Zweigwechsel kann
„veraltet“ melden, obwohl der Inhalt gleich ist (`Tools/Qdrant/README.md`).

## Fallstricke

- Uhrzeit vorab als Konstante in ein Skript geschrieben oder aus dem Gesprächsverlauf geschätzt (LEARNINGS 02.12.2026,
  zweimal): nur Werkzeug oder `zeit`, auch keine Tageszeiten wie „nachmittags“ (LEARNINGS 12.11.2026).
- Kopfzeile „Stand“ beim Nachtrag stehen gelassen (LEARNINGS 13.10.2026): Schritt 2 gilt auch für eine einzelne angehängte Zeile.
- Ergebnis gemeldet, bevor die Ausgabe gelesen war (LEARNINGS 23.11.2026): Tests, Commit und Werkzeugmeldungen erst lesen,
  dann berichten.
