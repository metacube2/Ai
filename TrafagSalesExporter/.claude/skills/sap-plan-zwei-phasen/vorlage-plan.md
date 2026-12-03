# Vorlage: Plan für einen SAP-Schreibauftrag

Gehört zum Skill [sap-plan-zwei-phasen](SKILL.md). Kopieren nach `saptasks/<thema>/PLAN_<THEMA>_<JJJJ-MM-TT>.md` und die
Platzhalter in spitzen Klammern ersetzen. Abschnitte, die nicht passen, mit „entfällt, weil …“ stehen lassen statt löschen.
Muster: `saptasks/ic_preisfindung/PLAN_V1_CUSTOMIZING_2026-11-11.md`.

---

# Plan <Thema> in T76/100 (Phase 1 Plan, Phase 2 <offen | ausgeführt am JJJJ-MM-TT>)

Stand: <JJJJ-MM-TT HH:mm aus der Uhr> (<was zuletzt geändert wurde>)

Auftrag Ingo vom <TT.MM.JJJJ>: „<Wortlaut>“.

In Phase 1 wurde in SAP **nichts** geändert: kein Auftrag angelegt, nichts gesichert, keine schreibende GUI-Sitzung.
P76 nicht berührt.

Zugang in Phase 1: nur lesend, `RunSapProbe.ps1` mit `table-read` und `abap-read` (Skill `sap-lesen`).
Vorher-Stände als Dateien unter `saptasks/<thema>/<kurz>_vorher_<JJJJ-MM-TT>/`.

Grundlagen: <Dateien, Mails, Spezifikation mit Version und Datum>.

Alle Werte stammen aus T76 Mandant 100 (Datenkopie). Für P76 sind sie Hinweise.

## 1. Ist-Stand T76 je Objekt (mit Belegen)

| Objekt | Schlüssel | Wert heute | Beleg (Tabelle, Bedingung, Datei) |
| --- | --- | --- | --- |
| <…> | <…> | <…> | `table-read <TAB> --where "…"`, `<datei>.csv` |

### 1.x Sperren und offene Aufträge

`E071` der betroffenen Objekte gegen offene Aufträge in `E070` (Status D, L, O): <Ergebnis, Zahl, Auftragsnummern>.

### 1.y Testdaten in T76

Verteilung der entscheidenden Werte (<Feld>): <Wert = Anzahl, …>. Reicht das für die Tests? <ja | nein, dann Entscheid 5.1>

## 2. Abweichungen zwischen Annahmen und T76

| Annahme (Quelle) | Befund T76 | Folge für den Plan |
| --- | --- | --- |

## 3. Ausführungsplan Phase 2 (T76, Mandant 100)

### 3.0 Rahmen

- Ausführung nur mit ausdrücklicher Freigabe Ingos für genau diese Schritte; Zeitfenster <…> (T76-Wartung beachten).
- Kein Passwort. GUI nur in eigener Sitzung (Skill `sap-gui-sitzung`); Ingos `ses[0]` nie benutzen; am Ende `zu`.
- Element-Ids je Bild aus `dump`; die fachlichen Werte stehen unten fest, es gibt nichts zu entscheiden.
- Rückleseproben nach Skill `sap-lesen` (`--rowcount`, `--format csv`, Ausgabe in Datei).
- Bei einer E-Meldung, einem unerwarteten Fenster oder einer Abweichung: Schritt abbrechen, nichts sichern, anhalten.

### 3.1 Schritt 0: Vorprüfung (nur lesen)

1. Passwortablage vorhanden (`Test-SapPassword`), SAP Logon läuft (`Get-Process saplogon`).
2. Sperren erneut prüfen; erwartet: <keine Zeile | nur Aufträge mit Status R>.
3. Vorher-Stand gegen die Ablage aus Phase 1 vergleichen; weicht etwas ab: anhalten.

### 3.2 Schritt 1: <Transaktion, Kurzbeschreibung>

- Transaktion `<…>`, Sicht oder Bild `<…>`, Schlüssel `<…>`.
- Feldwerte:

  | Feld | Wert | Hinweis (Länge, Format) |
  | --- | --- | --- |

- Auftrag: <neu mit Kurztext „…“ (höchstens 60 Zeichen), Ziel P76 | lokal ohne Ziel, Text „NICHT FREIGEBEN“ | vorhandenen `<AUF>` ausdrücklich setzen>.
- Rückleseprobe: `table-read <TAB> --where "…" --fields "…" --rowcount <n> --format csv --quiet` ergibt <erwarteter Wert>.

### 3.n Abschluss

1. `E070` von Auftrag und Aufgabe: Status D, Ziel <…>. `E071`/`E071K` der Aufgabe: nur <eigene Objekte und Schlüssel>.
2. Auftrag **nicht** freigeben; das macht Ingo.
3. Eigene Sitzung schliessen (`zu`), danach `info`: nur noch Ingos Sitzungen.
4. Nachher-Stände nach `saptasks/<thema>/<kurz>_nachher_<JJJJ-MM-TT>/`.

### 3.m Rückbau (nur auf Anweisung Ingos)

In umgekehrter Reihenfolge, im selben Auftrag: <Schritt für Schritt>. Rückleseprobe: Tabellen gleich dem Vorher-Stand.

## 4. Testplan nach der Umsetzung (T76)

| Testfall | Eingabe | Erwartung (gerechnet) | Rechenweg mit Beispiel vorher und nachher |
| --- | --- | --- | --- |

## 5. Offene Entscheide, Risiken, Vermutungen

### 5.1 Entscheide Ingo (vor Phase 2)

### 5.2 Risiken

### 5.3 Vermutungen (nach dem Lauf berichtigen)

### 5.4 Kandidaten für `docs/rag/LEARNINGS.md`

## 6. Ausführung Phase 2 (erst in Phase 2 füllen)

| Uhrzeit (aus der Uhr) | Schritt | Ergebnis | Abweichung |
| --- | --- | --- | --- |

Auftrag `<AUF>` (Aufgabe `<…>`), Status, offen für Ingo: <Freigabe, Import, Caches in P76, Importreihenfolge>.
