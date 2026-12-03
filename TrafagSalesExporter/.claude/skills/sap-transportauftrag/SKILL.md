---
name: sap-transportauftrag
description: Verwenden, wenn in T76 ein Entwicklungsobjekt oder Customizing gesichert wird und dafür ein Transportauftrag gewählt, angelegt, gebündelt oder geprüft werden muss, und vor jeder Frage an Ingo, in welchen Auftrag etwas gehört. Freigeben und Importieren gehören nicht dazu, das macht nur Ingo.
---

# Transportauftrag in T76: wählen, anlegen, prüfen

**Freigeben und Importieren gehören nicht zu diesem Skill.** Das macht ausschliesslich Ingo; ein Agent drückt in SE01,
SE09, SE10 oder STMS keinen Freigabe- oder Importknopf. Die übrigen Sicherheitsgrenzen stehen in
`.claude/agents/sap-t76.md` unter „Grenzen“. Wissen dahinter: `saptasks/SAP_ARBEITSWEISE_UND_WERKZEUGE.md` Abschnitt 3
„Beim Anlegen schlägt SAP den zuletzt benutzten Transportauftrag vor“ und der Nachtrag vom 06.11.2026 (SE09) am Ende der
Datei; ein ausführliches Beispiel ist `saptasks/ZZPRDAT_TRANSPORTPLAN.md`.

Lesezugriffe in der festen Form aus dem Skill `sap-lesen` (immer `--rowcount`, `--format csv`, Ausgabe in eine Datei).
GUI-Schritte in der eigenen Sitzung nach dem Skill `sap-gui-sitzung`.

## 1. Grundsatz

- Ein eigener Auftrag je Vorhaben. Test-Customizing in einem eigenen **lokalen** Auftrag ohne Zielsystem, Kurztext mit
  „NICHT FREIGEBEN“.
- Den Vorschlag im Auftragsdialog nie übernehmen. Im Feld `KO008-TRKORR` steht der zuletzt benutzte Auftrag, oft der eines
  anderen Vorhabens, eines parallelen Agenten oder einer wartenden Abnahme.
- Vor jeder Frage an Ingo „in welchen Auftrag?“ den Status des Auftrags in `E070` lesen. Status R heisst freigegeben.

## 2. Vor dem ersten Sichern: Sperren prüfen

Ein Objekt, das schon in einem offenen Auftrag steckt, sichert SAP ohne Rückfrage in diesen Auftrag (in SE24 zu erkennen
an „KEINE_TRANSPORTABFRAGE“). Deshalb vor jeder Änderung:

1. Alle Einträge zum Objekt in `E071`:
   `table-read E071 --where "OBJ_NAME LIKE '<OBJEKT>%'" --fields "TRKORR,PGMID,OBJECT,OBJ_NAME,LOCKFLAG" --rowcount 99999 --format csv --quiet`
2. Alle offenen Aufträge und Aufgaben in `E070`:
   `table-read E070 --where "TRSTATUS IN ('D','L','O')" --fields "TRKORR,STRKORR,TRSTATUS" --rowcount 99999 --format csv --quiet`
3. Beide Dateien über `TRKORR` abgleichen. Gesperrt ist ein Objekt, wenn es in einem offenen Auftrag mit `LOCKFLAG X`
   steht. `TLOCK` taugt als Sperrbeleg nicht.

Gibt es einen Treffer: nicht sichern, sondern anhalten und Ingo die Kopplung nennen (welcher Auftrag, wessen Vorhaben,
welche Importreihenfolge). Ein Objekt in einem offenen Auftrag nur im Mandanten dieses Auftrags ändern (`E070C`).

## 3. Auftrag setzen oder anlegen

Die Skripte nehmen den Sitzungsindex in der T76-Verbindung und prüfen die eigene Id nicht: Index immer aus dem
unmittelbar davor gelesenen `SapGuiT76Hilfe.vbs info` nehmen.

| Lage im Dialog „Abfrage transportierbarer Workbench-Auftrag“ | Skript |
| --- | --- |
| neuer Auftrag nötig | `SapGuiAuftragNeu.vbs <n> "<Kurztext>"`, meldet `AUFTRAG=` |
| vorhandenen eigenen Auftrag setzen | `SapGuiAuftragDialog.vbs <n> <Auftrag>` |
| erst eine Information (etwa „Auftrag bereits freigegeben“), dann neu | `SapGuiAuftragNeuImDialog.vbs <n> "<Kurztext>"` |
| Aktivieren in SE11 mit Paket und Auftrag | `SapGuiAktivierenNeuerAuftrag.vbs <n> <Paket> <Auftrag\|NEU> ["<Kurztext>"]` |

- Kurztext höchstens 60 Zeichen, sonst bricht `SapGuiAuftragNeu.vbs` mit „invalid argument“ ab.
- Neue Workbench-Aufträge haben das Ziel P76 vorbelegt. Für einen lokalen Testauftrag muss das Zielfeld leer sein; die
  Hilfe kann mit `set` kein Feld leeren, deshalb gehört dieser Schritt mit seinem Weg vorher in den Plan. Die Warnung
  „Lokaler Auftrag … wird nicht transportiert“ kommt erst beim Bestätigen.
- In SE24 fragt das Öffnen mit F6 nicht nach dem Auftrag; die Abfrage kommt beim Sichern der Methode. Nach jedem Sichern
  auf `wnd[1]` prüfen und den Auftrag dort ausdrücklich setzen.
- In SM30 kommt der Auftragsdialog bei jedem Sichern, auch wenn der Schlüssel schon in der eigenen Aufgabe steht, und
  schlägt bei jedem Wechsel der Sicht den zuletzt benutzten Auftrag vor. Jedes Mal ausdrücklich setzen und die Nummer
  vor Enter per `dump` zurückmessen.
- Werte, die in T76 schon richtig stehen, kommen über das SM30-Einstiegsbild in einen Auftrag: Knopf „Transport“, Zeile
  markieren, „In Auftr. aufnehmen“, sichern, ohne Ändern-Modus.

## 4. Bündeln und von Hand aufnehmen (SE09)

- Aufträge verschmelzen: SE09, Auswahlliste, Cursor auf den Quellauftrag, „Hilfsmittel > Reorganisieren > Aufträge
  verschmelzen“. Der Quellauftrag verschwindet, seine Aufgaben hängen danach am Ziel.
- Objekte von Hand in eine Aufgabe aufnehmen: Aufgabe öffnen, Reiter „Objekte“, Zeilen eintragen, sichern. Danach sind die
  Zeilen **nicht** gesperrt: „Alle markieren“ und „Objekt sperren“, dann `LOCKFLAG` in `E071` prüfen.
- Generierte Objekte sind nicht transportierbar. Vor einem Transportvorschlag `TADIR` (`GENFLAG`, `SRCSYSTEM`) und `E071`
  lesen.

## 5. Prüfen und übergeben

1. `table-read E070 --where "TRKORR = '<auftrag>' OR STRKORR = '<auftrag>'" --fields "TRKORR,STRKORR,TRFUNCTION,TRSTATUS,TARSYSTEM" --rowcount 100 --format csv --quiet`:
   Auftrag und Aufgabe mit Status D, Ziel wie geplant (P76 oder leer beim lokalen Testauftrag).
2. `E071` der Aufgabe (`TRKORR = '<aufgabe>'`): genau die eigenen Objekte, alle mit `LOCKFLAG X`, keine fremden. Bei
   Customizing zusätzlich `E071K` auf fremde Schlüssel prüfen.
3. Im Bericht: Auftrag, Aufgabe, Objektliste, Status, Ziel und jede Abhängigkeit zu anderen offenen Aufträgen samt
   Importreihenfolge. Freigabe und Import bleiben ausdrücklich bei Ingo; was bei ihm liegen bleibt, gehört ins Ergebnis
   der Koordination und in die `projektmanagement/Wochen_Todo.tsv` (Skill `koordination`).

## Fallstricke

- Vorgeschlagener Auftrag gehörte einem anderen, abzunehmenden Vorhaben (LEARNINGS 10.09.2026); Auftragsdialog schlug
  den Auftrag eines parallelen Agenten vor (LEARNINGS 02.12.2026).
- Klassen steckten noch in einem offenen Auftrag, die Änderung landete still dort (LEARNINGS 05.10., 08.10., 16.10.2026).
- Objekt in einem Auftrag eines anderen Mandanten gesperrt (LEARNINGS 20.10.2026).
- Frage „in welchen Auftrag?“ zu einem längst freigegebenen Auftrag (LEARNINGS 29.10.2026).
- Test-Customizing wäre beinahe in einem Auftrag mit Ziel P76 gelandet (LEARNINGS 20.10. und 18.11.2026).
- SM30-Dialog schlug bei jedem Sichtwechsel den anderen Auftrag vor (LEARNINGS 20.11.2026); F6 in SE24 fragt nicht
  (LEARNINGS 01.10.2026).
- Von Hand aufgenommene Objekte waren nicht gesperrt (LEARNINGS 06.11.2026); `TLOCK` lieferte für eine gesperrte Methode
  keine Zeile (LEARNINGS 27.11.2026).
- Transport eines generierten Includes vorgeschlagen, leerer Auftrag entstand (LEARNINGS 10.11.2026).
