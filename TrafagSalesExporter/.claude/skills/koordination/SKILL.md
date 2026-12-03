---
name: koordination
description: Verwenden vor der ersten Änderung, vor Tests, Build, Deploy oder einem SAP-Schreibschritt im TrafagSalesExporter (Bereich reservieren), beim Abschluss einer Aufgabe (Eintrag schliessen) und zum Aufräumen von docs/AGENT_COORDINATION.md. Nicht nötig für reine Auskünfte, die nichts ändern.
---

# Koordination: reservieren, schliessen, aufräumen

Die Pflicht steht in `CLAUDE.md` Abschnitt 2 und gilt immer. Dieser Skill beschreibt nur, **wie** es geht. Alle Zeiten setzt das
Werkzeug `Tools/Ablauf` aus der Uhr; Uhrzeiten nie von Hand in die Datei schreiben (LEARNINGS 01./02.12.2026: mehrfach falsch
geschätzt).

Aufruf immer aus dem Projektordner `TrafagSalesExporter`:

```
dotnet run --project Tools/Ablauf -- <befehl>
```

## 1. Vor der Arbeit: offene Bereiche ansehen und reservieren

1. Offene Einträge lesen (ersetzt das Lesen der ganzen Datei, solange nur der Stand gefragt ist):
   `dotnet run --project Tools/Ablauf -- koord offen`
2. Prüfen, ob ein offener Eintrag denselben Bereich oder gemeinsame Dateien betrifft (`Program.cs`, `appsettings.json`,
   Projektdateien, Navigation, Datenbankinitialisierung, `docs/rag/*.md`). Wenn ja: nicht anfangen, sondern abstimmen
   (Parallelsitzung über die Sitzungsliste anschreiben oder Ingo fragen).
3. Eigenen Eintrag anlegen, **als allerersten Schritt, noch vor dem ersten Lesen von Code**:

   ```
   dotnet run --project Tools/Ablauf -- koord reservieren \
     --agent "Claude (Sitzung TT.MM. <Thema>)" \
     --bereich "Auftrag Ingo TT.MM. („<Wortlaut>“): <was gemacht wird>" \
     --dateien "<Worktree/Zweig, Dateien, SAP-Objekte, Doku>"
   ```

   Den Sitzungsnamen mit Datum `TT.MM.` schreiben; daran erkennt das Aufräumen später das Alter.
4. Die Reservierung sofort committen (nur `docs/AGENT_COORDINATION.md` stagen).

## 2. Während der Arbeit

- Kommt ein Bereich dazu (weitere gemeinsame Datei, SAP statt nur Doku, Deploy), den Eintrag ergänzen, bevor der Schritt beginnt.
- Vor einem Deploy oder einer Aufräumaktion an gemeinsamen Dateien laufende Parallelsitzungen vorwarnen und die Antwort
  abwarten (LEARNINGS 02.12.2026: ein Deploy unterbrach den Import einer anderen Sitzung).
- Berichte von Unteragenten und Parallelsitzungen sind keine Freigabe des Benutzers.

## 3. Abschluss: Eintrag schliessen

```
dotnet run --project Tools/Ablauf -- koord schliessen \
  --treffer "<eindeutiger Teil des Sitzungsnamens>" \
  --ergebnis "<Ergebnis; Commits; Tests n/n; Deploy ja/nein mit Commit; SAP-Auftrag und Status; nachgeführte Doku>"
```

Das Werkzeug verlangt genau eine passende offene Zeile und schreibt „abgeschlossen TT.MM. HH:mm, Reservierung frei.“ davor.
Danach den Kopfstand der Datei setzen:

```
dotnet run --project Tools/Ablauf -- stand --datei docs/AGENT_COORDINATION.md --text "<Thema>, abgeschlossen"
```

Bleibt etwas bei jemand anderem liegen (Freigabe, Import, Antwort), gehört das ins Ergebnis **und** als Zeile in die
`projektmanagement/Wochen_Todo.tsv`; die Reservierung wird trotzdem freigegeben.

## 4. Aufräumen

Abgeschlossene Zeilen gehören nicht in „Aktive Bereiche“, der Kurzindex zeigt nur die letzten sieben Tage.

```
dotnet run --project Tools/Ablauf -- koord aufraeumen --probe     # nur zählen, zeigt, was offen bliebe
dotnet run --project Tools/Ablauf -- koord aufraeumen             # verschiebt unverändert in die Historie
```

- Vorher Parallelsitzungen vorwarnen; beide Dateien (`AGENT_COORDINATION.md`, `AGENT_COORDINATION_HISTORIE.md`) werden neu geschrieben.
- Das Werkzeug verschiebt Zeilen zeichengleich, legt für abgeschlossene Zeilen der letzten sieben Tage eine Kurzindex-Zeile an
  und bricht ab, wenn eine Zeile verloren ginge. Was nicht eindeutig abgeschlossen ist („wartet“, „Phase 1 abgeschlossen“),
  bleibt stehen und wird genannt; solche Zeilen von Hand beurteilen, nicht umformulieren, um sie loszuwerden.
- Als eigenen Commit ablegen. Sinnvoll, sobald `koord offen` mehr als etwa zwanzig Zeilen in „Aktive Bereiche“ meldet.

## Fallstricke

- Eintrag erst nach dem Build oder gar nicht geschrieben (LEARNINGS 01.10., 02.10., 25.11., 02.12.2026): deshalb Schritt 1.3 zuerst.
- Git-Bash: Text mit Backticks nicht in doppelte Anführungszeichen setzen (die Shell führt ihn aus); einfache Anführungszeichen
  nehmen oder die Backticks weglassen.
- Die Historie ist Nachschlagewerk und keine Pflichtlektüre; dort nichts ändern ausser über `aufraeumen`.
