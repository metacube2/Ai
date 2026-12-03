---
name: wochen-todo
description: Verwenden, wenn in projektmanagement/Wochen_Todo.tsv eine Zeile angelegt, geändert oder erledigt wird, wenn Wochen_Todo.xlsx neu erzeugt werden muss oder wenn nach dem Stand und den offenen Punkten gefragt ist (Antwort als Rahmentabelle im Chat).
---

# Wochen_Todo: Zeilen pflegen, xlsx erzeugen, Stand im Chat zeigen

Dass der Stand nachgeführt wird, verlangt `CLAUDE.md` Abschnitt 3 Punkt 3. Dieser Skill beschreibt nur, **wie**.

## Was wo steht

- `projektmanagement/Wochen_Todo.tsv` ist führend, die `.xlsx` nur die lesbare Ausgabe. Die TSV hat 13 Spalten: Nr,
  Dringlichkeit, Bereich, ID, Thema, Wer, Prio, Status, Fällig, Nächster Schritt, Erledigt am, Vorhaben, HERMES-Stufe.
- Statuswerte seit 26.11.2026: Offen, In Arbeit, Wartet auf andere, Wartet auf Entscheid, Zurückgestellt, Erledigt.
- Erledigte Zeilen, die älter als 14 Tage sind, stehen in `Wochen_Todo_Archiv.tsv` (gleiche Spalten).
- `Status_kurz.tsv` fasst je Bereich in wenigen Zeilen zusammen; `Vorhaben_HERMES.tsv` führt die Vorhaben. Neue Vorhaben dort
  pflegen, nicht in einer dritten Liste.
- Für Finance-Issues gilt `docs/Issue_Log_Konsolidiert_2026-08-12.tsv` (`router.md` Vorrangregel 2).

## Bestehende Zeile ändern oder erledigen

Immer über das Werkzeug, aus dem Projektordner:

```
dotnet run --project Tools/Ablauf -- todo setze --nr <Nr> --schritt "<nächster Schritt>" [--status "<Status>"] [--erledigt]
```

- `--schritt` ersetzt nichts: das Werkzeug stellt „Stand TT.MM. HH:mm: <Text>“ vor den bisherigen Inhalt der Zelle „Nächster
  Schritt“. Überholtes im alten Text bei Bedarf danach gezielt kürzen.
- `--erledigt` setzt Status „Erledigt“ und „Erledigt am“ aus der Uhr und lässt den nächsten Schritt unverändert, wenn kein
  `--schritt` dabei ist. Das Werkzeug prüft die Feldzahl und lehnt Tabulator oder Zeilenumbruch im Text ab.
- Die Nummer vorher in der TSV nachsehen, nicht aus einer Übergabe oder einem Fliesstext übernehmen (LEARNINGS 30.11.2026).

## Neue Zeile anlegen

Dafür gibt es noch keinen Werkzeugbefehl; von Hand, mit diesen Prüfungen:

1. Nummer: höchste Nr aus `Wochen_Todo.tsv` und `Wochen_Todo_Archiv.tsv` plus eins.
2. Genau 13 Felder, leere Felder als leere Zellen zwischen zwei Tabulatoren. Mit dem Edit-Werkzeug den `new_string` nicht auf
   Tabulatoren enden lassen, sondern einen Anker davor wählen (LEARNINGS 11.11.2026: zwei Endspalten fehlten danach).
3. Uhrzeiten im Text aus `dotnet run --project Tools/Ablauf -- zeit`, keine Tageszeiten wie „nachmittags“ (LEARNINGS 12.11.2026).
4. Danach die Feldzahl zählen; es darf nur eine Zahl erscheinen:

   ```
   awk -F'\t' '{print NF}' projektmanagement/Wochen_Todo.tsv | sort | uniq -c
   ```

Skripte, die die TSV umschreiben, teilen nur mit Limit `-1` und nie mit `perl -a`, das leere Endfelder wegwirft (LEARNINGS
11.11.2026). In Zellen nur gezielt ersetzen, nie die ganze Zelle neu setzen (LEARNINGS 12.11.2026).

## Was in eine Zeile gehört

- „Wartet auf X“ nur, wenn X die Frage nachweislich bekommen hat; sonst „Frage an X noch zu stellen“ und den Entwurf liefern
  (LEARNINGS 12.11.2026).
- Was an Ingo übergeben wird (Import, Freigabe, Test), bekommt eine eigene Zeile mit Prüfschritt, etwa „im nächsten Export
  nachsehen“ (LEARNINGS 02.12.2026).
- Nach einem Transportimport die betroffenen Zeilen und `Status_kurz.tsv` im selben Zug umstellen (LEARNINGS 10.11.2026).
- Wird ein Auftrag nur teilweise gebaut oder nur geplant, das im nächsten Schritt klar sagen und festhalten, ob die Mitteilung
  an den Anfragenden gesendet ist (LEARNINGS 30.11.2026).

## xlsx neu erzeugen

Nach jeder Änderung an `Wochen_Todo.tsv`, `Status_kurz.tsv` oder `Vorhaben_HERMES.tsv`, im Ordner `projektmanagement`:

```
python wochen_todo_xlsx.py
```

- `python` steht hier für ein Python 3.12 mit `openpyxl`. Die Platzhalter `python` und `python3` aus dem Microsoft Store taugen
  nicht; wo auf diesem Rechner ein passendes Python liegt, steht im Gedächtnis des Benutzers. Der Skriptkopf nennt als zweiten
  Weg `uv run --python 3.12 projektmanagement/wochen_todo_xlsx.py` aus dem Projektordner, falls `uv` verfügbar ist.
- Das Skript ersetzt in `Wochen_Todo.xlsx` nur seine eigenen Blätter (Wochen-Todo, HERMES Übersicht, die zwei Vorlagen) und
  schreibt `Status_kurz.xlsx` neu. Das Blatt „Zusammenfassung“ fasst es nicht an: bei einer Statusänderung eines Vorhabens von
  Hand nachführen (LEARNINGS 01.10.2026).
- Exitcode und Ausgabe lesen, danach die geänderten Zeilen im Blatt „Wochen-Todo“ gegen die TSV halten.
- TSV, `Wochen_Todo.xlsx` und gegebenenfalls `Status_kurz.tsv` und `Status_kurz.xlsx` zusammen committen (Skill
  `aufgabe-abschliessen`).

## Stand im Chat zeigen

Bei Fragen nach Stand, offenen Punkten oder Aufgaben die Antwort ganz im Chat geben, nicht auf eine Datei verweisen. Quelle
ist die TSV (für Finance das Issue-Log), nie eine Arbeitsnotiz; bei „bereit“ oder „übergeben“ den Produktivstand messen statt
die Notiz zu zitieren (LEARNINGS 02.12.2026).

Form: Unicode-Rahmentabelle in einem Codeblock, Spalten mit fester Breite, Text in der Zelle umbrochen, die Ampel vorn in der
Bewertungsspalte:

```
┌─────┬──────────────────────┬────────────────────────────┐
│ Nr  │ Thema                │ Stand                      │
├─────┼──────────────────────┼────────────────────────────┤
│ 172 │ Beispielthema        │ 🟡 In Arbeit, Test morgen  │
│ 181 │ Zweites Beispiel     │ 🟢 Erledigt 03.12.         │
└─────┴──────────────────────┴────────────────────────────┘
```

- 🟢 erledigt oder auf Kurs, 🟡 offen, in Arbeit oder wartend, 🔴 überfällig, blockiert oder kritisch.
- Breiten mit einem kurzen Skript rechnen; Emoji zählen doppelt, sonst verrutschen die Rahmen.
- Unter der Tabelle wenige ganze Sätze zur Einordnung; ein Dateiverweis höchstens als Fussnote.
- Keine `.eml` oder Datei erzeugen, wenn nur die Antwort im Chat gewünscht ist.
