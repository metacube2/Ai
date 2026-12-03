# Plan Disponent (MARC-DISPO) in ShopKdTerminSet, T76/100 (Phase 1 Plan, Phase 2 offen)

Stand: 2026-12-03 15:35 (Phase 1 geschrieben, wartet auf Freigabe Ingo)

Auftrag Ingo vom 03.12.2026: „leg los“ auf den Plan im Chat. Punkt 2 dort: „Das Feld MARC-DISPO kommt in den Abruf
ShopKdTerminSet. Dafür erst eine Plan-Datei, dann der Agent sap-t76, dann dein Import.“ Freigegeben ist damit **nur diese
Plan-Datei**, nicht ihre Ausführung.

In Phase 1 wurde in SAP **nichts** geändert: kein Auftrag angelegt, nichts gesichert, keine GUI-Sitzung. P76 nicht berührt.

Zugang in Phase 1: nur lesend, `RunSapProbe.ps1` mit `table-read` und `abap-read` (Skill `sap-lesen`).

Grundlagen: Mail Fabio 03.12.2026 14:45 „Shopfloor: Entscheide Rückstands-Schnappschuss, ZD05 «neu», Freitag Gäste“ samt
Anhang `Entscheide_Rueckstand_Schnappschuss_2026-12-03.txt` (Entscheid 4: Linie über den Disponenten, TR5 EK*, TX EL*, DW D*);
Board-Teil `42dae5cc`/`79cb7f71` (deployed 03.12. 15:2x) liest die Eigenschaft `Dispo` schon, sobald das Set sie liefert
(`ShopfloorSapKdTermin.Position.Dispo`, `ShopfloorRueckstandSnap`); bis dahin Übergang über die Vorrats-Auftragsliste
(nur Materialien mit offenem FA/PA).

Alle Werte stammen aus T76 Mandant 100. Für P76 sind sie Hinweise.

## 1. Ist-Stand T76 je Objekt (mit Belegen)

| Objekt | Schlüssel | Wert heute | Beleg |
| --- | --- | --- | --- |
| Struktur `ZSTR_SHOP_KDTERM` | DD03L, AS4LOCAL A | 25 Felder, letztes `NAME1` (Pos. 0025, NAME1_GP); **kein `DISPO`** | `table-read DD03L --where "TABNAME = 'ZSTR_SHOP_KDTERM' AND AS4LOCAL = 'A'"` am 03.12. 15:3x |
| `ZCL_ZPOWERBI_EINKAUF_DPC_EXT` `GET_ENTITYSET` (`CM01W`) | Quelltext | 3'475 Zeilen, zeilengleich mit `DPC_EXT_GET_ENTITYSET_2026-12-02_kunde_neu.abap` | `abap-read`, `diff` 0 (ohne Zeilenende-Leerzeichen) |
| `ZCL_ZPOWERBI_EINKAUF_MPC_EXT` `DEFINE` (`CM001`) | Quelltext | 3'460 Zeilen, zeilengleich mit `MPC_EXT_DEFINE_2026-12-02_kunde_neu.abap` | `abap-read`, `diff` 0 |

Die beiden `_kunde_neu`-Dateien sind damit der Vorher-Stand für diesen Plan (keine neue Kopie nötig).

### 1.1 Sperren und offene Aufträge

`E071` mit `OBJ_NAME LIKE 'ZCL_ZPOWERBI_EINKAUF%'` oder `ZSTR_SHOP_KDTERM`: jüngste Aufträge `T76K912974/975` und
`T76K912978/979`, laut `E070` alle Status **R** (02.12. bzw. 03.12.). Kein offener Auftrag (D/L/O) an diesen Objekten.

### 1.2 Testdaten in T76

Nicht gezählt in Phase 1. Schritt 0 von Phase 2 zählt die Disponenten der Materialien aus dem Werksabruf (siehe Testplan).

## 2. Abweichungen zwischen Annahmen und T76

| Annahme | Befund T76 | Folge |
| --- | --- | --- |
| Das Set liefert den Disponenten schon | nein, weder Struktur noch MPC kennen `Dispo` | dieser Plan |
| Linie aus FA-Disponent (`AFKO-DISPO`) reicht | nur für Positionen mit Fertigungsauftrag; Fabio zählt nach `MARC-DISPO` des Materials | `MARC-DISPO` je Material und Werk |

## 3. Ausführungsplan Phase 2 (T76, Mandant 100)

### 3.0 Rahmen

- Ausführung nur mit ausdrücklicher Freigabe Ingos für genau diese Schritte, durch den Agenten `sap-t76`.
- Kein Passwort. GUI nur in eigener Sitzung (Skill `sap-gui-sitzung`); Ingos `ses[0]` nie benutzen; am Ende `zu`.
- Vorgehen wie bei `T76K912978` (Kundenname, `saptasks/shopfloor_sap/KUNDE_KDTERM_T76_2026-12-02.md`): gleiche drei
  Objektarten, gleiche Stellen. Skill `gateway-set-aendern`.
- Bei einer E-Meldung, einem unerwarteten Fenster oder einer Abweichung: Schritt abbrechen, nichts sichern, anhalten.

### 3.1 Schritt 0: Vorprüfung (nur lesen)

1. `Test-SapPassword` = vorhanden, `Get-Process saplogon` läuft.
2. `E071`/`E070` wie 1.1; erwartet: kein offener Auftrag an den drei Objekten.
3. `abap-read` beider Methoden, `diff` gegen die `_kunde_neu`-Dateien = 0. Sonst anhalten.

### 3.2 Schritt 1: neuer Transportauftrag

- Workbench-Auftrag, Kurztext **„Shopfloor Schnappschuss: Disponent in ShopKdTerminSet“**, Ziel P76 wie `T76K912978`
  (Skill `sap-transportauftrag`). Nicht freigeben.

### 3.3 Schritt 2: Struktur `ZSTR_SHOP_KDTERM` (SE11)

- Neues Feld am Ende, nach `NAME1`: Komponente **`DISPO`**, Datenelement **`DISPO`** (CHAR 3).
- Aktivieren. Rückleseprobe: `DD03L` zeigt `DISPO` an Position 0026, ROLLNAME `DISPO`; 26 Felder.

### 3.4 Schritt 3: `MPC_EXT->DEFINE` (`CM001`)

Direkt nach dem Block `Name1` (heute Zeilen 1226 bis 1230), vor `bind_structure` (Zeile 1232):

```abap
* Disponent MARC-DISPO des Materials im Werk (Shopfloor Rueckstands-Schnappschuss, Fabio 03.12.), nur Zeilen Typ KD
  lo_property = lo_entity_type->create_property( iv_property_name = 'Dispo' iv_abap_fieldname = 'DISPO' ).
  lo_property->set_type_edm_string( ).
  lo_property->set_maxlength( iv_max_length = 3 ).
  lo_property->set_creatable( abap_false ).
  lo_property->set_updatable( abap_false ).
```

Rückleseprobe: `abap-read`, `diff` gegen `_kunde_neu` = genau diese 7 Zugänge (Leerzeile davor), 0 Abgänge.

### 3.5 Schritt 4: `DPC_EXT->GET_ENTITYSET` (`CM01W`), Zweig `ShopKdTerminSet`

1. TYPES, nach `END OF ty_kt_mara,` (heute Zeile 1018):

   ```abap
              BEGIN OF ty_kt_marc,
                matnr TYPE marc-matnr,
                dispo TYPE marc-dispo,
              END OF ty_kt_marc,
   ```

2. DATA, nach `ls_kt_mara TYPE ty_kt_mara,` (heute Zeile 1072):

   ```abap
             lt_kt_marc   TYPE SORTED TABLE OF ty_kt_marc WITH UNIQUE KEY matnr,
             ls_kt_marc   TYPE ty_kt_marc,
   ```

3. SELECT, direkt nach dem SELECT auf MARA (heute Zeilen 1157 bis 1159), im selben `IF lt_kt_pos IS NOT INITIAL`:

   ```abap
         SELECT matnr dispo FROM marc INTO TABLE lt_kt_marc
           FOR ALL ENTRIES IN lt_kt_mat
           WHERE matnr = lt_kt_mat-matnr AND werks = lv_kt_werks.
   ```

4. KD-Zeile, nach dem `READ TABLE lt_kt_kd ... ENDIF.` (heute Zeilen 1183 bis 1187):

   ```abap
         READ TABLE lt_kt_marc INTO ls_kt_marc WITH TABLE KEY matnr = ls_kt_vbap-matnr.
         IF sy-subrc = 0.
           ls_kt_out-dispo = ls_kt_marc-dispo.
         ENDIF.
   ```

Aktivieren. Rückleseprobe: `abap-read`, `diff` gegen `_kunde_neu` = nur diese vier Zugangsblöcke, 0 Abgänge; die übrigen Sets
bytegleich. Ablage: `DPC_EXT_GET_ENTITYSET_2026-12-03_dispo_neu.abap`, `MPC_EXT_DEFINE_2026-12-03_dispo_neu.abap`.

### 3.6 Schritt 5: Gateway-Caches in T76

`/IWBEP/CACHE_CLEANUP` (alle Modelle), dann `/IWFND/CACHE_CLEANUP` Modell `ZPOWERBI_EINKAUF_MDL`. Eine Runde genügte bei
`T76K912978` (neue Eigenschaft an bestehendem Set); bei 404 zweite Runde.

### 3.7 Abschluss

1. `E071` der Aufgabe: genau `LIMU TABD ZSTR_SHOP_KDTERM`, `LIMU METH` MPC_EXT `DEFINE`, `LIMU METH` DPC_EXT `GET_ENTITYSET`.
2. Auftrag **nicht** freigeben; das macht Ingo.
3. Eigene Sitzung schliessen (`zu`), danach `info`: nur noch Ingos Sitzungen.
4. Bauprotokoll `saptasks/shopfloor_sap/DISPO_KDTERM_T76_2026-12-03.md`.

### 3.8 Rückbau (nur auf Anweisung Ingos)

Umgekehrte Reihenfolge im selben Auftrag: Methoden auf die `_kunde_neu`-Dateien zurück, Feld `DISPO` aus der Struktur löschen,
aktivieren, Caches. Rückleseprobe: `diff` 0 gegen `_kunde_neu`, `DD03L` wieder 25 Felder.

## 4. Testplan nach der Umsetzung (T76)

| Testfall | Eingabe | Erwartung | Prüfweg |
| --- | --- | --- | --- |
| T1 Einzelposition | `ShopKdTerminSet?$filter=Werks eq '1100' and Vbeln eq '<VBELN aus 978-Abnahme>'` | KD-Zeile hat `Dispo` = `MARC-DISPO` des Materials in 1100 | `table-read MARC --where "MATNR = '<matnr>' AND WERKS = '1100'" --fields "MATNR,DISPO"` |
| T2 Werksabruf | `$filter=Werks eq '1100'` | Laufzeit nicht spürbar länger als heute (ein SELECT mehr); KD-Zeilen mit `Dispo` gezählt je Präfix S/EK/EL/D/sonst | Ausgabe in Datei, `grep -c` |
| T3 FA/PA-Zeilen | dieselbe Abfrage | `Dispo` leer in Zeilen Typ FA/PA (nur KD wird gefüllt) | Stichprobe |
| T4 Board | nach P76-Import: `api/sap/rueckstand-snap` | Positionen ohne Linie gehen deutlich zurück (Board liest `Dispo` ohne neuen Deploy) | Arbeits-Chrome |

## 5. Offene Entscheide, Risiken, Vermutungen

### 5.1 Entscheide Ingo (vor Phase 2)

1. Plan so ausführen lassen (Agent `sap-t76`, nur T76)?
2. Danach: Freigabe und Import nach P76 sowie Caches in P76 macht Ingo (Regel 03.12.: Transporte nur Ingo).

### 5.2 Risiken

- Material ohne `MARC`-Satz im Werk (Fremdwerk-Position): `Dispo` bleibt leer, Board zählt „ohne Linie“. Unkritisch.
- `FOR ALL ENTRIES` über ~2'000 Materialien: ein Zugriff mehr über den Primärschlüssel von MARC, Laufzeit gering (Vermutung).

### 5.3 Vermutungen (nach dem Lauf berichtigen)

- Eine Cache-Runde genügt (wie bei `T76K912978`).
- Die Zeilennummern in 3.4/3.5 gelten für den Stand `_kunde_neu`; Schritt 0 bestätigt das per `diff`.

### 5.4 Kandidaten für `docs/rag/LEARNINGS.md`

- `abap-read ... --out <datei>` scheitert in `RunSapProbe.ps1` mit `AmbiguousParameter` (PowerShell deutet `--out` als
  gemeinsamen Parameter); Ausgabe stattdessen umleiten und die beiden Werkzeugzeilen entfernen (03.12.2026).

## 6. Ausführung Phase 2 (erst in Phase 2 füllen)

| Uhrzeit (aus der Uhr) | Schritt | Ergebnis | Abweichung |
| --- | --- | --- | --- |
