---
name: sap-lesen
description: Verwenden, wenn Tabellen, Quelltext oder Listen aus T76 gelesen und ausgewertet werden, vor allem mit RunSapProbe.ps1 (table-read, abap-read) oder aus GUI-Listen und ALV-Grids. Legt die feste Aufrufform fest, schreibt das Ergebnis in eine Datei und bringt nur Treffer, Zahl oder Abweichung in den Chat.
---

# Aus T76 lesen, tokensparend

Die Sicherheitsgrenzen (kein Passwort, welches System, P76 nur mit Freigabe) stehen in `.claude/agents/sap-t76.md` unter
„Zugang“ und „Grenzen“ und gelten hier unverändert. Die Token-Regel steht in `router.md` „Vorrang 0“. Das Wissen dahinter:
`saptasks/SAP_ARBEITSWEISE_UND_WERKZEUGE.md` Abschnitt 1 (Zugangswege), Abschnitt 3 (`RFC_READ_TABLE`, `table-read`),
Abschnitt 6 „Auswerten“ und Abschnitt 9 (Passwortablage).

T76 ist eine Datenkopie mit Lücken. Was hier gelesen wird, ist für P76 nur ein Hinweis, und Belegnummern (Infosatz,
Bestellung, Auftrag) vergibt jedes System selbst. In Berichten und Mails immer das System dazuschreiben.

## 1. Weg wählen

| Frage | Weg |
| --- | --- |
| Tabelleninhalt, Feldliste, Auftragsstatus | RFC `table-read` (Abschnitt 2) |
| Quelltext von Report, Include oder Klassenmethode | RFC `abap-read` (Abschnitt 4) |
| Auswertung über viele Tabellen | ABAP-Report, den Ingo ausführt (Arbeitsweise Abschnitt 1) |
| Liste, ALV-Grid, Kurzdumps (ST22), was RFC nicht liefert | GUI in eigener Sitzung, Skill `sap-gui-sitzung` |

In T76 im GUI SE16 statt SE16N verwenden; SE16N bricht dort mit Kurzdumps ab.

## 2. `table-read`: feste Aufrufform

Zuerst prüfen, ob die Passwortablage da ist (PowerShell):

```
. .\.tmp_sap_probe\SapCredential.ps1; Test-SapPassword
```

Steht dort `Vorhanden: False`, anhalten und melden. `RunSapProbe.ps1` würde sonst nach dem Passwort fragen, und das wird
nie ausgelöst und nie beantwortet.

Danach jeder Lesezugriff aus Bash in genau dieser Form:

```
powershell -NoProfile -ExecutionPolicy Bypass -File .tmp_sap_probe/RunSapProbe.ps1 table-read E070 --where "TRKORR = '<auftrag>' OR STRKORR = '<auftrag>'" --fields "TRKORR,STRKORR,TRSTATUS,TARSYSTEM" --rowcount 100 --format csv --quiet > <scratchpad>/e070.txt 2>&1
```

- `--rowcount` **immer** setzen. Ohne ihn kommen stumm nur 10 Zeilen. Zum Zählen grosszügig (`99999`); liegt das
  Ergebnis knapp unter der Grenze, hat sie gegriffen und der Bestand ist grösser.
- `--format csv` **immer**. Die Tabellenansicht zeigt höchstens 100 Zeilen, auch wenn mehr gelesen wurden.
- `--fields` immer mit Kommas und in Anführungszeichen; nur die gebrauchten Spalten. Breite Tabellen (über 512 Byte je
  Zeile) scheitern sonst ganz.
- `--where` kurz halten; lange OR- oder IN-Ketten in mehrere Abfragen teilen. Kein `<>`, sondern `NE` oder `>`, und ein
  Leerergebnis dann gegenprüfen.
- Ohne `--where` ist die Liste abgeschnitten. Nie aus einer ungefilterten Liste auf Nichtexistenz schliessen.
- `table-read` liest nur den Anmeldemandanten 100.
- Beginnt ein Argument mit `/` (Namensraum-Objekte wie `/IWBEP/...` bei `abap-read`), schreibt Git-Bash es in einen
  Pfad um; dann `MSYS_NO_PATHCONV=1` im selben Befehl voranstellen (Skill `sap-gui-sitzung`).

## 3. Ergebnisdatei säubern und auswerten

Die Datei enthält vor der Kopfzeile „Passwort aus der lokalen Ablage verwendet.“ und am Ende „Exitcode: <n>“. Erst den
Exitcode prüfen, dann beide Zeilen entfernen:

```
grep '^Exitcode:' <scratchpad>/e070.txt
grep -v -e '^Passwort aus der lokalen Ablage' -e '^Exitcode:' <scratchpad>/e070.txt > <scratchpad>/e070.csv
```

Danach mit `grep -c`, `diff`, `Select-String`, `Measure-Object` oder einem kurzen Python-Skript filtern und zählen.
In den Chat kommen nur Ergebnis, Zahl, Abweichung und eine Belegzeile, keine Dumps. Vorher-Nachher-Vergleiche immer nach
Schlüssel, nie nach Zeilenposition; RFC liefert geänderte Zeilen oft an anderer Stelle.

## 4. Feldnamen und Quelltext

Feldnamen nie raten, sondern einmal aus `DD03L` ziehen:

```
powershell -NoProfile -ExecutionPolicy Bypass -File .tmp_sap_probe/RunSapProbe.ps1 table-read DD03L --where "TABNAME = '<TABELLE>' AND AS4LOCAL = 'A'" --fields "FIELDNAME,POSITION" --rowcount 500 --format csv --quiet > <scratchpad>/dd03l.txt 2>&1
```

Quelltext mit `abap-read <programm> --quiet > <scratchpad>/<name>.txt 2>&1`, danach die zwei Werkzeugzeilen wie in Abschnitt 3
entfernen. *`--out <datei>` geht über `RunSapProbe.ps1` nicht: PowerShell deutet `--out` als gemeinsamen Parameter und bricht
mit `AmbiguousParameter` ab, ohne SAP aufzurufen (LEARNINGS 03.12.2026).* Für Klassen wird der Name mit `=` auf 30 Zeichen aufgefüllt: `<KLASSE>==CP` für den Klassenpool, `CU`, `CO`,
`CI` für die Deklarationen, `CMxxx` für Methoden. Den Methodenindex liefert `TMDIR` (Felder `CLASSNAME`, `METHODINDX`);
der Index ist dezimal, das Suffix zur Basis 36 (Index 68 ergibt `CM01W`). Vergleiche zweier Stände mit `diff`, nicht
durch Lesen beider Fassungen.

## 5. `TABLE_WITHOUT_DATA` und andere Fehlermeldungen

`TABLE_WITHOUT_DATA` heisst erst einmal „Aufruf prüfen“ und nicht „Tabelle leer“:

1. `--fields` mit Kommas und in Anführungszeichen? Leerzeichen statt Kommas oder fehlende Anführungszeichen in PowerShell
   führen genau zu dieser Meldung.
2. Gibt es jedes Feld in `DD03L`?
3. Steht `<>` im Filter?
4. Mit einem einzigen Feld gegenprüfen.

Erst danach als „keine Treffer“ werten. Weitere Meldungen: `OPTION_NOT_VALID` (Bedingung zu lang oder Feldname falsch),
`DATA_BUFFER_EXCEEDED` (Felder zu breit, weglassen), `TABLE_NOT_AVAILABLE` bei `SNAP` (Kurzdumps in ST22 in eigener
Sitzung lesen).

## 6. Listen und Grids aus dem GUI

In der eigenen Sitzung (Skill `sap-gui-sitzung`) mit der Hilfe lesen und die Ausgabe in eine Datei umleiten:

- ALV-Grid: `SapGuiT76Hilfe.vbs gridcols <n> <gridId> F1,F2` liest nur die genannten Spalten und blättert selbst;
  `grid` kürzt jede Zeile auf 400 Zeichen und liefert bei grossen Grids nur geladene Zeilen.
- Klassische Liste: als Datei exportieren (`%PC`, „Text mit Tabulatoren“) und die Datei auswerten. Bei SE16 in der
  Spaltenauswahl zuerst „Alle Mark. löschen“, sonst fehlen die Kundenfelder am Ende.
- `Get-SapList.ps1` und `SapGuiGridLesen.vbs` suchen die Sitzung über den Transaktionscode und können Ingos Sitzung
  treffen; nur verwenden, wenn `info` zeigt, dass keine andere Sitzung dieselbe Transaktion hat.

## Fallstricke

- `table-read` ohne `--rowcount` lieferte stumm 10 Zeilen, `DD03L` war unvollständig, eine eigene Aufgabe fehlte in
  der Liste (LEARNINGS 06.11., 01.12. und 02.12.2026).
- Tabellenansicht mit genau 100 Zeilen sah plausibel aus und war die Ausgabegrenze (Fall 11.09.2026, `router.md` „Vorrang 0“).
- Die CSV mit den zwei Werkzeugzeilen las `Import-Csv` als „0 offene Aufträge“ (LEARNINGS 02.12.2026).
- `TABLE_WITHOUT_DATA` wegen `--fields` ohne Anführungszeichen, mit Leerzeichen oder mit geratenem Feld als „leer“
  gedeutet (LEARNINGS 19.10., 03.11., 05.11., 26.11.2026); `<>` im Filter lieferte fälschlich nichts (LEARNINGS 06.11.2026).
- SE16N in T76 brach mit Kurzdumps ab (LEARNINGS 20.11.2026).
- T76-Belegnummer in einer Mail genannt, als stamme sie aus P76 (LEARNINGS 02.12.2026).
