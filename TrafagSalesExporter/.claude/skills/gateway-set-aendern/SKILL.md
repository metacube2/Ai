---
name: gateway-set-aendern
description: Verwenden beim Bau oder Ändern eines OData-EntitySets in T76 (ZPOWERBI_EINKAUF_SRV, Klassen ZCL_ZPOWERBI_EINKAUF_MPC_EXT und DPC_EXT). Führt durch Sperrprüfung, Änderung von Modell und Datenmethode, Zurücklesen, Leeren der Gateway-Caches und die Prüfung im Gateway Client mit Filter und Zeilenzahl.
---

# OData-Set in T76 bauen oder ändern

Die Sicherheitsgrenzen (nur T76 schreiben, P76 und seine Caches nur nach den Regeln dort) stehen in
`.claude/agents/sap-t76.md` unter „Grenzen“ und gelten hier unverändert. Wissen dahinter:
`saptasks/SAP_ARBEITSWEISE_UND_WERKZEUGE.md` Abschnitt 3 ab „OData prüfen, ohne sich anzumelden“ bis „Ohne Antwortrumpf
trotzdem messen“ und Abschnitt 7 Schritt 7. Vollständige Beispiele mit Vorher- und Nachher-Ständen liegen unter
`saptasks/shopfloor_sap/` (etwa `VERRECHNUNG_T76_2026-12-02.md`, `KUNDE_KDTERM_T76_2026-12-02.md`).

Ein Schreibauftrag läuft in zwei Phasen (Skill `sap-plan-zwei-phasen`). GUI-Schritte nach `sap-gui-sitzung`, Lesen nach
`sap-lesen`, Auftrag nach `sap-transportauftrag`.

## 1. Vorher, nur lesend

1. **Sperren prüfen.** `E071` mit `OBJ_NAME LIKE 'ZCL_ZPOWERBI_EINKAUF_%'` (und den beteiligten Strukturen) gegen die
   offenen Aufträge in `E070` abgleichen (`sap-transportauftrag` Abschnitt 2). Steckt eine Klasse in einem offenen
   Auftrag, sichert SAP ohne Rückfrage dorthin oder schlägt den fremden Auftrag vor: anhalten und Ingo fragen.
   Jeder Auftrag nimmt die ganze Methode mit (`LIMU METH … DEFINE`, `LIMU METH … GET_ENTITYSET`), nicht nur den eigenen
   Zweig. Liegen zwei Aufträge auf derselben Methode, zählt die Importreihenfolge; sie gehört in den Bericht.
2. **Vorher-Stand ablegen.** Die betroffenen Methoden mit `abap-read <KLASSE>==CMxxx --out … --quiet` lesen (Index aus
   `TMDIR`, siehe `sap-lesen` Abschnitt 4) und unter `saptasks/<thema>/` als `*_vorher.abap` ablegen.
3. **Vorlage lesen, nicht erinnern.** Die generierte Klasse `ZCL_ZPOWERBI_EINKAUF_MPC` enthält je Entity eine Methode
   `DEFINE_<NAME>`; sie zeigt die gültige Schreibweise. Die Umrechnung der DDIC-Typen steht in der Arbeitsweise im
   Abschnitt „Gateway-Modell im Code“.
4. **Testdaten zählen.** Bevor eine Fachdefinition gebaut wird, die Verteilung der entscheidenden Werte (Status, Art,
   Kennzeichen) in T76 zählen. Fehlen passende Daten, das sofort melden und die Definition mit dem Fachbereich klären,
   statt „0 Zeilen = richtig“ abzuhaken.
5. Bildet das Set einen Report nach, das Verhalten des Reports lesen (auch tote Prüfungen) und tote Prüfungen als
   Entscheidfrage in den Plan schreiben.

## 2. Ändern

- **Modell nur über `MPC_EXT->DEFINE`**, nie in der generierten `MPC`. Jede Property einzeln mit `create_property`
  anlegen, erst danach `bind_structure`; `bind_structure` legt keine Properties an.
- **Datenmethode:** in `DPC_EXT` nur den eigenen Zweig ändern. Fremde Zweige bleiben zeichengleich.
- **Sprache fest:** Texte und Kürzel mit fester Sprache lesen (etwa `( spras = lv_spras OR spras = 'D' )` oder fest `D`),
  nie allein über `sy-langu`. Im Gateway ist `sy-langu` oft Englisch, ohne Fehlermeldung.
- `set_sortable`, `set_filterable` und `set_pageable` sind reine Metadaten. Wer Filter oder Paging braucht, wertet
  `it_filter_select_options` bzw. `is_paging` im Data Provider aus; eine eigene `GET_ENTITYSET` setzt `$top` und `$skip`
  selbst um.
- Zeilengrenzen wie `UP TO n ROWS` ohne `ORDER BY` schneiden still ab; vermeiden oder im Bericht nennen.
- Ablauf in der eigenen Sitzung (Index jeweils aus dem letzten `info`, die Skripte prüfen die Id nicht):
  1. `SapGuiKlasseAendernMitAuftrag.vbs <n> <Klasse> <Auftrag>` öffnet die Klasse im Ändern-Modus.
  2. `SapGuiKlassenMethodeQuelltext.vbs <n> <Methode> <Datei>` setzt den Quelltext. Die Datei enthält `METHOD … ENDMETHOD`,
     weil der ganze Puffer ersetzt wird. Methodennamen wie `/IWBEP/IF_MGW_APPL_SRV_RUNTIME~GET_ENTITYSET` beginnen mit
     `/`; aus Bash deshalb `MSYS_NO_PATHCONV=1` im selben Befehl voranstellen.
  3. Beim Sichern den Auftrag ausdrücklich setzen (`SapGuiAuftragDialog.vbs <n> <Auftrag>`).
  4. Syntaxprüfung, dann die ganze Klasse über das SE24-Einstiegsbild aktivieren (Strg+F3) und im Dialog „Inaktive Objekte“
     nur die eigene Klasse markieren (`SapGuiInaktiveMarkieren.vbs <n> aktivieren <Klasse>`). Aus dem Methodeneditor
     aktiviert man nur die Methode.

## 3. Zurücklesen

Jede geänderte Methode per `abap-read … --out` lesen, als `*_nachher.abap` ablegen und mit `diff` gegen den Vorher-Stand
vergleichen. Erlaubt sind nur Zugänge und Änderungen im eigenen Block; jede andere Abweichung heisst anhalten. Zugänge und
Abgänge zählen und im Bericht nennen.

## 4. Caches in T76 leeren

Reihenfolge immer: zuerst `/IWBEP/CACHE_CLEANUP`, dann `/IWFND/CACHE_CLEANUP`.

1. `/IWBEP/CACHE_CLEANUP` hat nur die Option „Cache f. alle Modelle“. Mit der Hilfe: `ok <n> /n/IWBEP/CACHE_CLEANUP`,
   `dump <n>` (die Id des Ankreuzfelds dort ablesen, dokumentiert ist `chkALLMODEL`), `check <n> <id> 1`, `vkey <n> 8`,
   Meldung lesen.
2. `/IWFND/CACHE_CLEANUP` für das Modell `ZPOWERBI_EINKAUF_MDL`, entweder mit der Hilfe oder mit
   `SapGuiCacheCleanup.vbs <n> ZPOWERBI_EINKAUF_MDL` (setzt „Alle Modelle“ bewusst nicht).
3. Ein **neues Set** liefert danach oft noch 404; dann die **ganze Runde** (`/IWBEP`, dann `/IWFND`) wiederholen. Neue
   Eigenschaften an einem **bestehenden** Set waren nach einer Runde da.

Caches in P76 gehören nicht zu diesem Skill; nach einem Import nennt der Bericht Ingo dieselbe Reihenfolge und die
Wiederholung bei 404.

## 5. Im Gateway Client prüfen

In der eigenen Sitzung `ok <n> /n/IWFND/GW_CLIENT`, dann aus **PowerShell** (der Skriptkopf verlangt das):

```
cscript //nologo .tmp_sap_probe\SapGuiT76GatewayGet.vbs <n> '/sap/opu/odata/sap/ZPOWERBI_EINKAUF_SRV/<Set>?$filter=<filter>&$format=json&sap-language=DE' <scratchpad>\<set>.json
```

Das Skript bricht ab, wenn der Gateway Client nicht das aktive Bild ist; es meldet Dauer, Statuscode, Begründung und
`content-length` und schreibt den Antwortrumpf als UTF-8 in die Datei. Drei Prüfungen, alle mit `sap-language=DE`,
Sets immer mit Filter:

1. `$metadata`: 200, und die neuen Properties stehen darin (zählen, nicht nur den Status ansehen).
2. Das neue oder geänderte Set: 200, Zeilenzahl aus der Datei zählen. `$top` nicht vertrauen.
3. Ein bestehendes Set: 200. Das ist die wichtigste Prüfung, sobald eine generische Methode geändert wurde.

Ein Aufruf ohne Filter kann minutenlang laufen und mit 500 enden; das ist kein Transportfehler. Bei 500 steht der Klartext
in `/IWFND/ERROR_LOG`, unteres Grid, Spalte `..ERROR_INFO`. Bildet das Set einen Report nach, vor dem Go-live je
Disponent gegen den Report zählen.

## 6. Bericht

Auftrag und Aufgabe, `E071`-Objektliste, Diff-Zahlen je Methode, Cache-Runden mit Uhrzeit, Statuscodes und Zeilenzahlen
der drei Prüfungen, Ergebnis der Testdatenzählung, offene Entscheide und was Ingo tun muss (Freigabe, Import, Caches in
P76, Importreihenfolge).

## Fallstricke

- Nur `/IWFND` geleert, neue Sets blieben 404 (LEARNINGS 07.10.2026); Reihenfolge `/IWFND` vor `/IWBEP` (LEARNINGS
  02.11.2026); neues Set erst nach der zweiten ganzen Runde (LEARNINGS 26.11.2026, wieder 02.12.2026).
- Klassen steckten in einem offenen Auftrag, die Änderung landete dort (LEARNINGS 05.10., 08.10., 16.10.2026); der
  Auftragsdialog schlug einen fremden offenen Auftrag vor (02.12.2026).
- `sy-langu` lieferte englische Kürzel oder leere Texte (LEARNINGS 13.11. und 18.11.2026).
- `$top` ignoriert, 48'838 statt 50 Zeilen (LEARNINGS 15.10.2026); ungefiltertes Set lief 154 s in einen 500er
  (LEARNINGS 01.10.2026).
- Set nach der Absicht eines Reports gebaut und nie gegen ihn gezählt (LEARNINGS 27.11.2026); `UP TO n ROWS` ohne
  `ORDER BY` (LEARNINGS 01.12.2026).
- Testsystem ohne passende Daten, das Set lieferte 0 Zeilen (LEARNINGS 02.12.2026).
