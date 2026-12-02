# ShopZd05Set rechnet wie ZD05 (Weg a), T76, 2026-12-01

Stand: 2026-12-01 15:55, Agent sap-t76 im Auftrag der Hauptsitzung, Freigabe Ingo „Weg a“ (Plan = Abschnitt 2.4 in
`T76_LESEN_2026-12-01_KNMT_ZD05.md`, Punkte 1, 2 und 4). **Nur T76 Mandant 100.** P76 nicht beruehrt (auch nicht lesend).
Zugang: RFC `.tmp_sap_probe/RunSapProbe.ps1` (DPAPI-Ablage), GUI-Scripting in einer eigenen Sitzung (`ses[1]`, am Ende mit `/i`
geschlossen; Ingos `ses[0]` SE10 und eine weitere SE11-Sitzung, die nicht meine war, nicht angefasst). Fuer die Sitzungs-Id
wurde eine private Kopie von `SapGuiT76Hilfe.vbs` im Scratchpad benutzt, weil `t76_eigene_sitzung.txt` sonst mit dem parallel
arbeitenden Agenten geteilt waere.

## 1. Transport und Objekt

| Was | Wert |
| --- | --- |
| Auftrag | **`T76K912969`** Workbench K, Ziel P76, Status D, KOI, 01.12.2026 15:36:52, Text „Shopfloor ZD05: ShopZd05Set wie Report (Gateway)“; Aufgabe `T76K912970` (S, D) |
| E071 (Aufgabe) | genau eine Zeile: `LIMU METH ZCL_ZPOWERBI_EINKAUF_DPC_EXT /IWBEP/IF_MGW_APPL_SRV_RUNTIME~GET_ENTITYSET` |
| TLOCK | `T76K912970 CLAS ZCL_ZPOWERBI_EINKAUF_DPC_EXT METH/IWBEP/IF_MGW_APPL_SRV_RUNTIME~GET_ENTITYSET` |
| Vorher geprueft | `abap-read ...DPC_EXT==CM01W` 3'243 Zeilen, 0 Unterschiede (Gross/Klein beachtet) zu `DPC_EXT_GET_ENTITYSET_2026-11-27_zd05_neu.abap`; E071 auf `ZCL_ZPOWERBI_EINKAUF_DPC_EXT%` 212 Zeilen, Schnitt mit 706 offenen Auftraegen (D/L/O) **0**; TLOCK auf `ZCL_ZPOWERBI_EINKAUF%` leer; unmittelbar vor dem Sichern wiederholt, gleiches Ergebnis |
| Sichern | Auftragsdialog war leer, neuer Auftrag mit `btn[8]` angelegt, Nummer in E070/E07T geprueft, dann bestaetigt |
| Syntax, Aktivierung | Syntaxpruefung „Es wurden keine Syntaxfehler gefunden“; Klasse ueber das SE24-Einstiegsbild aktiviert („Objekt(e) wurde(n) aktiviert“, kein Dialog „Inaktive Objekte“); DWINACTIV fuer `ZCL_ZPOWERBI_EINKAUF%` danach leer |
| Fremde inaktive Objekte | Beim Aktivieren des Testreports kam der Dialog „Inaktive Objekte von KOI“: Reiter Transportierbare Objekte ohne Eintrag (Skript `SapGuiInaktiveMarkieren.vbs pruefen`: TREFFER 0, FREMD 0), Reiter Lokale Objekte `ZMM_REPLACE_UL_TEXTS`, `ZM_LZCODE10_OPT4`, `ZTEST5`, `Z_IKO_TEST_UL`, `Z_KOI_ZD05_VGL`; nur die eigene Zeile markiert (Markierung zurueckgelesen). DWINACTIV `UNAME = 'KOI'` danach genau diese vier fremden REPS, also nichts Fremdes aktiviert. E070 `T76K912969`/`970` am Ende beide D |
| Caches | nicht noetig (nur DPC, keine MPC-Aenderung) |
| **Nicht freigegeben, nicht importiert.** | |

Ablagen: vorher `DPC_EXT_GET_ENTITYSET_2026-12-01_zd05_wie_report_vorher.abap` (3'243 Zeilen, = Live-Stand vor der Aenderung),
nachher `DPC_EXT_GET_ENTITYSET_2026-12-01_zd05_wie_report_neu.abap` (3'213 Zeilen). Ruecklesen nach der Aktivierung: `abap-read`
3'213 Zeilen, **0 Unterschiede** zu `_neu`; `git diff` vorher/nachher nur Bloecke innerhalb des Zweigs `ShopZd05Set`
(vorher Z. 424–669), sonst nichts.

## 2. Aenderung (Diff vorher -> nachher, Zeilennummern der Vorher-Datei)

| Vorher Z. | Aenderung | Report-Beleg |
| --- | --- | --- |
| 430–436 | `TYPES ty_sh_fa` geloescht | – |
| 453–455 | `lt_sh_fa`, `ls_sh_fa`, `lv_sh_objnr` geloescht | – |
| 468–470 | `lv_sh_vbwbz`, `lv_sh_opt`, `lv_sh_ant` von `p LENGTH 15 DECIMALS 3` auf `TYPE zmm_check_umterm-zzvbwbz` / `-zzsibe_opt` / `-zzantpl` (DEC 8,0, DD03L) | R 231–247 rechnen direkt in diesen Feldern |
| 499 | `UP TO 4000 ROWS` gestrichen | R 134–136 ohne Grenze |
| 545–566 | Fertigungsauftrag als Zugang (AFPO/AUFK/JEST) geloescht | R 177–190: nur Bestellungen |
| vor 632 | zwei Kommentarzeilen „Rechnung und Rundung wie ZD05 …“ | – |

36 Zeilen weg, 6 dazu. Die Rechenanweisungen (vorher Z. 632–648) waren schon Anweisung fuer Anweisung gleich R 231–247; mit den
Report-Typen rundet das Set jetzt bei jeder Zuweisung wie der Report (Festpunktarithmetik in beiden: TRDIR-FIXPT = X fuer
`ZMM_CHECK_UMTERMINIERUNG` und `ZCL_ZPOWERBI_EINKAUF_DPC_EXT==CP`). Filter Werk/Disponent, Feldstruktur `ZSTR_SHOP_ZD05`
(12 Felder, DD03L), Sortierung und Paging unveraendert; das Board braucht keine Code-Aenderung.

Bewusst **nicht** geaendert (offen, Abschnitt 5): MAKT ueber `sy-langu` (wie der Report), `REFRESH lt_sh_verb` (Randfall).

**Rechenbeispiel Rundung, C35319 (Disp. 001):** PLIFZ 40 (MARC), Verbrauch im Fenster 01.12.2025–30.11.2026 = 20 ST (MVER 2026
Periode 04), Bedarf im Horizont 20 ST. VBWBZ = 20 · (40 + 40) / 365 = 4,384. Report: auf 4 gerundet, Anteil Plan = 20 · 100 / 4 =
**500**. Set vorher: 20 · 100 / 4,384 = **456**. Set nachher: **500**.

**C24254 (Disp. 003):** vorher nur im Report (FA 1236376 und 1240567 als Zugang, Set ohne Unterdeckung), nachher im Set mit
Udek **20260825**, VerbrWbz 1420, SibeOpt 160, SibeAkt 180, AntPlan 89, Tendenz G, gleich dem Report.
**B66360:** Udek vorher Set 20261029 / Report 20260924, nachher beide **20260924**.
**E11229:** in T76 ohne Unterdeckung (Befund vom Vormittag), nicht nachstellbar; vermerkt.

## 3. Test in T76

Testreport **`Z_KOI_ZD05_VGL`** (`$TMP`, nicht transportiert, Quelltext `Z_KOI_ZD05_VGL.abap` hier im Ordner). Er laedt
`ZMM_CHECK_UMTERMINIERUNG`, setzt `P_WERKS`, `S_DISPO[]`, `W_DATUM_VON/BIS` (wie START-OF-SELECTION) und ruft die Report-Formen
`read_material` und `check_unterdeckung` per externem PERFORM; Ergebnis ist die Report-Tabelle `IT_MATNR` vor der ALV-Anzeige. Im
selben Lauf ruft er `ZCL_ZPOWERBI_EINKAUF_DPC_EXT->GET_ENTITYSET` wie das Gateway (Filter Werks 1100, Dispo) und vergleicht je
Material alle Felder (Udek, VerbrWbz, SibeOpt, SibeAkt, AntPlan, Tendenz ueber die Ikonen, Dismm, Lzcode, Maktx, Werks, Dispo).

**Harness gegen die echte ZD05 geprueft:** ZD05 im GUI (eigene Sitzung, Disp. 003, Werk 1100) zeigte im Grid **65 Zeilen**; Material,
UD-Datum, VBWBZ, Sibe opt., Sibe akt., Anteil Plan aller 65 gleich der Harness-Ausgabe (0 Abweichungen). Damit filtert das
Standardlayout `/TRAFAG` in T76 fuer 003 nichts weg (RowCount = IT_MATNR).

Ergebnis je Disponent (Werk 1100, Lauf am 01.12.2026, Verbrauchsfenster 20251201–20261130):

| Disp. | vorher Report / Set | vorher nur Report | vorher Feld anders | **nachher Report / Set** | **nachher Abweichungen** | Laufzeit Set nachher |
| --- | --- | --- | --- | --- | --- | --- |
| 001 | 43 / 39 | 4 (C18438, D24059, D64014, D64354) | 4 (nur Anteil Plan) | **43 / 43** | **0** | 12,6 s |
| 002 | 1 / 1 | 0 | 1 (E11282 Anteil Plan 300/292) | **1 / 1** | **0** | 0,15 s |
| 003 | 65 / 64 | 1 (C24254) | 10 (9× Anteil Plan, B66360 Udek) | **65 / 65** | **0** | 15,3 s |
| 004 | 0 / 0 | 0 | 0 | **0 / 0** | **0** | 2,6 s |
| 005 | 0 / 0 | 0 | 0 | **0 / 0** | **0** | 0,1 s |
| 006 | 0 / 0 | 0 | 0 | **0 / 0** | **0** | 0,05 s |
| A99 (Zusatz; 4'162 DISGR-0011-Materialien laut `T76_LESEN_2026-12-01_KNMT_ZD05.md` 2.2, also ueber der alten Grenze 4'000; ohne Vorher-Lauf, zeigt nur die Gleichheit) | – | – | – | **4 / 4** | **0** | 16,9 s |

Laufzeit Set 003 vorher 19,5 s, nachher 15,3 s (ohne FA-Lesen); Report-Teil 13,1 s.

**Gateway-Weg:** `/IWFND/GW_CLIENT` GET `ShopZd05Set?$format=json&$filter=Werks eq '1100' and Dispo eq '003'` (ohne
`sap-language`, wie das Board): HTTP 200, 14,3 s, **65 Saetze**; alle 65 offline Feld fuer Feld (Udek, VerbrWbz, SibeOpt, SibeAkt,
AntPlan, Tendenz, Dismm, Lzcode) gegen die Report-Zeilen des Testlaufs verglichen: **0 Abweichungen**, C24254 wie oben.
ST22 „Heute“ nach den Tests: 3 Dumps, alle Benutzer FPA (`RFC_NO_AUTHORITY`, 13:32–13:45), keiner von KOI oder aus der Klasse.

## 4. Rueckbau

Methode in `T76K912969` mit `DPC_EXT_GET_ENTITYSET_2026-12-01_zd05_wie_report_vorher.abap` zurueckschreiben
(`SapGuiKlasseAendernMitAuftrag.vbs` + `SapGuiKlassenMethodeQuelltext.vbs`, Auftrag ausdruecklich setzen), Klasse ueber das SE24-
Einstiegsbild aktivieren, `abap-read` gegen die Vorher-Datei 0 Unterschiede. Oder den Auftrag nie freigeben und so zuruecksetzen.
Testreport loeschen: SE38 `Z_KOI_ZD05_VGL` (lokal, ohne Transport). *Erledigt 02.12. (Agent sap-t76, nach Abnahme ZD05 durch Fabio): in T76 geloescht, TADIR/TRDIR/E071 leer; Quelltext bleibt hier im Ordner.*

## 5. Offen / fuer Ingo

1. *(Erledigt: R 02.12. 06:42, laut Ingo in P76.)* **`T76K912969` freigeben und nach P76 importieren** (Ingo). Nur DPC, Caches nicht noetig.
2. **Texte:** Set und Report lesen MAKT mit `sy-langu`. Das Board ruft ohne `sap-language`; im P76-Gateway kann das EN sein
   (LEARNINGS 2026-11-13/18), ZD05 im Dialog zeigt die Anmeldesprache. Wirkt nur auf den Kurztext. Entscheid: im Set fest `'D'`
   oder im Board `sap-language=DE` anhaengen (Vorschlag: Board, dann bleibt das Set wortgleich zum Report).
3. **Verbrauchs-Randfall:** Das Set leert `lt_sh_verb` vor jedem `VERBRAUCH_LESEN`, der Report nie. Gleich, solange der Baustein
   nicht vor dem eigenen Leeren mit Ausnahme abbricht (T76_LESEN 2.2). In T76 kein Fall (0 Abweichungen).
4. **Ueberlauf DEC 8,0 (neu im Set, Preis fuer 1:1):** Mit den Report-Typen kann `Anteil Plan` (oder VBWBZ) ueber 99'999'999
   laufen, etwa bei VBWBZ 1 und Bedarf ueber 1 Mio.; dann bricht der Report mit Kurzdump ab und das Set ebenso fuer den ganzen
   Disponenten. Vorher galt im Set nur die INT4-Grenze. ZD05 hat in P76 dieselbe Grenze. In T76 kein Fall. Nicht abgefangen.
5. **Layout `/TRAFAG` in P76:** in T76 ohne Wirkung fuer 003 (65 = 65). In P76 nicht geprueft (nicht freigegeben).
6. In P76 nachpruefen (nur mit Freigabe): Zaehlung je Disponent Board gegen ZD05 nach dem Import; B66360, C24254, E11229.
7. **Testreport `Z_KOI_ZD05_VGL`** lag als `$TMP`-Objekt in T76 (aktiv, nicht transportiert; *am 02.12. geloescht*). Fruehere Testreports wurden nach
   dem Test geloescht (Plan 13.11.); hier stehen gelassen, damit der Vergleich nach dem P76-Import oder einer Aenderung in T76 mit
   einem Klick wiederholt werden kann. Entscheid Ingo: behalten oder loeschen (SE38).
8. Nebenwirkung: Der ZD05-Lauf im GUI hat den Benutzerparameter `DGR` (Disponent) von KOI in T76 auf 003 gesetzt (Memory-Id des
   Selektionsfelds). Harmlos.
