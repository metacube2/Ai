# Shopfloor Punkt 8: „Verrechnung bis morgen“ als `ShopVerrSet` (T76, 2026-12-02)

Stand: 2026-12-02 14:15. Gebaut vom Agenten sap-t76 im Auftrag der Hauptsitzung („bereite alles vor“, Captain 02.12. 13:45).
Nur T76 Mandant 100; P76 weder gelesen noch beschrieben. **Auftrag `T76K912974` ist nicht freigegeben.** *(Ueberholt 02.12. 15:50: von Ingo freigegeben 14:43 und nach P76 importiert; Caches in P76 stehen aus, Vorschau dort noch 404.)*
Board-Seite (C#) baut die Hauptsitzung getrennt.

## 1. Fachliche Definition (Fabio, unveraendert uebernommen)

- Transporte VTTK-STTRG = '1' und VTTK-STDIS = 'X'. Domaenentext T76 (`DD07T STTRG`, Sprache D): 1 „Disposition beendet“,
  5 „Abfertigung“, 0 „In Disposition“, 7 „Transport Ende“.
- Ueber VTTP die Lieferungen, davon LIPS mit FKSTA ungleich 'C'.
- Wert = VBAP-NETWR / VBAP-KWMENG × LIPS-LFIMG (Referenz LIPS-VGBEL/VGPOS) in Belegwaehrung VBAP-WAERK; CHF mit
  `CONVERT_TO_LOCAL_CURRENCY`, Kurstyp M, Datum sy-datum. LIPS-NETWR wird nicht verwendet (in T76 im gelesenen Bereich
  0080431146 bis 0080432804 bei allen 2'025 Positionen 0,00).
- Intercompany CZ (Auftraggeber 24687, 301497) wird nicht im SAP gefiltert; `Kunag` (LIKP-KUNAG) geht mit, das Board filtert.

Belege T76 (DD03L, AS4LOCAL A): `LIPS-FKSTA` CHAR1 existiert und ist gefuellt (A, C, leer); `VBUP` ist zwar TRANSP, hat fuer
die Lieferungen 0080432700 bis 0080432804 aber keinen Satz (S/4, `RFC_SYSTEM_INFO` RFCSAPRL 758). Quelle ist also LIPS.
`VTTK-DTDIS` DATS existiert, `LIKP-KUNAG`, `LIKP-VSTEL`, `VBAP-WAERK` ebenso.

## 2. Eigene Entscheide (bitte bestaetigen)

1. **Optionale Testfilter `Sttrg` und `Stdis`.** T76 hat **keinen** Transport mit STTRG 1 (VTTK ohne Status 7: 39 × 0/leer,
   33 × 5/X, 1 × 6/X; mit 1/X: 0). Ohne Filter gilt Fabios Definition (1 und X). Wird `Sttrg` gefiltert, gilt `Stdis` nur, wenn es
   ebenfalls gefiltert ist. Das Board ruft **ohne** Filter auf. Der Filter ist zugleich der Ausweg, falls Fabio „disponiert“
   anders meint (Abschnitt 5, Summen): dann ruft das Board z. B. `Sttrg eq '0'` auf, ohne neuen Transport. Von den 1'377
   VTTK-Saetzen mit ERDAT 2026 stehen in T76 1'304 auf 7/X, 39 auf 0/leer, 33 auf 5/X, 1 auf 6/X und keiner auf 1.
2. **VBAP nur bei LIPS-VGTYP = 'C'.** Die NLC-Positionen (Umlagerung) verweisen mit VGTYP V auf eine Bestellung (`45…`); sie
   bekommen Netwr/Kwmeng/Waerk leer und Wert 0. In T76 sind alle offenen Positionen mit FKSTA leer genau diese (12 von 12).
3. **Rechenreihenfolge** NETWR × LFIMG / KWMENG (mathematisch gleich Fabios Formel, weniger Rundung), Ergebnis kaufmaennisch
   auf 2 Stellen. KWMENG 0 oder kein VBAP: Wert 0, keine Division.
4. **`Kurs`** = CHF je 1 Einheit Belegwaehrung mit TCURF-Faktoren (Kurs > 0: Kurs × TFACT / FFACT; < 0, Mengennotierung:
   TFACT / (|Kurs| × FFACT)). Belegwaehrung CHF: Kurs 1, kein Bausteinaufruf. Kein Kurs: Zeile trotzdem, WertChf 0, Kurs 0.
5. **Typen:** Mengen und Betraege als `Edm.Decimal` ueber `/SCMTMS/DECIMAL_VALUE` (DEC 28,6), wie `CoPaSumSet`/`ZloTopDownSet`;
   `Dtdis` CHAR8 (JJJJMMTT, leer wenn initial), keine DATS (Falle `Zc23Set` 15.10.). `iv_bind_conversions = abap_true` wie
   `ShopKdTerminSet`: Nummern kommen ohne fuehrende Nullen.

## 3. Objekte, Auftrag `T76K912974` „Shopfloor P8: Verrechnung bis morgen, ShopVerrSet (Gateway)“

Workbench K, Ziel P76, Status D, KOI; Aufgabe `T76K912975` (S, D). `E071` der Aufgabe genau:
`R3TR TABL ZSTR_SHOP_VERR`, `LIMU METH ZCL_ZPOWERBI_EINKAUF_MPC_EXT DEFINE`,
`LIMU METH ZCL_ZPOWERBI_EINKAUF_DPC_EXT /IWBEP/IF_MGW_APPL_SRV_RUNTIME~GET_ENTITYSET`; `E071K` leer.

| Objekt | Aenderung | Ruecklesen |
| --- | --- | --- |
| `ZSTR_SHOP_VERR` (neu, Paket `ZPP`, „Shopfloor Verrechnung Lieferpositionen (ShopVerrSet)“) | 22 Felder, `ZSTR_SHOP_VERR_felder.txt` | `DD03L` 22 Felder in Dateireihenfolge, alle A; `DD02L` INTTAB A |
| `MPC_EXT->DEFINE` (`CM001`) | Block `ShopVerr`/`ShopVerrSet` (166 Zeilen) vor `* LogKap` | `abap-read` 3'447 Zeilen = `MPC_EXT_DEFINE_2026-12-02_verrechnung_neu.abap` (`diff` 0); gegen `_vorher` (3'281) `1230a1231,1396`, 166 Zugaenge, 0 Abgaenge |
| `DPC_EXT->GET_ENTITYSET` (`CM01W`) | Block `ShopVerrSet` (243 Zeilen) vor `* Logistik live Teil C` | `abap-read` 3'456 Zeilen = `DPC_EXT_GET_ENTITYSET_2026-12-02_verrechnung_neu.abap` (`diff` 0); gegen `_vorher` (3'213) `1274a1275,1517`, 243 Zugaenge, 0 Abgaenge |

Vorher-Stand: `abap-read` zu Beginn und erneut unmittelbar vor dem Schreiben zeilengleich mit
`DPC_EXT_GET_ENTITYSET_2026-12-01_zd05_wie_report_neu.abap` und `MPC_EXT_DEFINE_2026-11-26_welle2_neu.abap`.
Sperrpruefung vor dem Schreiben zweimal: `E071` auf `ZCL_ZPOWERBI_EINKAUF_%`/`ZSTR_SHOP%` gegen alle offenen Auftraege (D/L/O,
705) **0 Treffer**; letzter DPC-Auftrag `T76K912969` ist R (02.12. 06:42).

Ablauf: eigene Sitzung (`SapGuiT76Hilfe.vbs neu`, Ingos `ses[0]` SE10 nicht angefasst), SE11 mit `SapGuiStrukturAnlegen.vbs` und
`SapGuiStrukturFelder.vbs`, Paket ZPP; der Auftragsdialog schlug den fremden offenen Auftrag `T76K912971` vor, deshalb neuer
Auftrag mit `SapGuiAuftragNeu.vbs`. Beide Klassen mit `SapGuiKlasseAendernMitAuftrag.vbs … T76K912974`, Methode mit
`SapGuiKlassenMethodeQuelltext.vbs`; beim Sichern Auftrag ausdruecklich auf `T76K912974` gesetzt. Syntaxpruefung je „Es wurden
keine Syntaxfehler gefunden“, Aktivieren vom Klassenbild je „Objekt(e) wurde(n) aktiviert“, kein Fehlerdialog. Eigene Sitzung am
Ende mit `zu` geschlossen.

## 4. Caches T76

14:06 `/IWBEP/CACHE_CLEANUP` (alle Modelle, „Bereinig. Modell-Cache erfolgr.abgschlssn“), 14:07 `/IWFND/CACHE_CLEANUP`
`ZPOWERBI_EINKAUF_MDL` („Modellcachebereinigung erfolgreich beendet“): danach `ShopVerrSet` **404**, bestehende Sets 200.
Zweite ganze Runde `/IWBEP` dann `/IWFND` (14:07:46) gab das Set frei. Gleiches Bild wie Welle 2 (NOTES 11.2, LEARNINGS
2026-11-26). Fuer P76: nach dem Import beide Caches in dieser Reihenfolge leeren und bei 404 die Runde wiederholen.

## 5. Tests (Gateway Client, eigene Sitzung, Rumpf gelesen, `sap-language=DE`)

| Aufruf | Ergebnis |
| --- | --- |
| `ShopVerrSet` vorher | 404 (Set unbekannt) |
| `ShopVerrSet` ohne Filter (Fabios Definition) | 200, **0 Zeilen** (`{"d":{"results":[]}}`), gleich VTTK (0 Transporte 1/X) |
| `$filter=Sttrg eq '1' and Stdis eq 'X'` | 200, 0 Zeilen |
| `$filter=Sttrg eq '0'` | 200, **122 Zeilen, 70 Lieferungen, 38 Transporte**, 85'095 Byte, 1,0 s |
| `$filter=Sttrg eq '0'&$skip=120&$top=5` | 2 Zeilen (Paging wirkt) |
| `$filter=Sttrg eq '5'` und `Sttrg eq '5' and Stdis eq 'X'` | je 12 Zeilen, 12 Lieferungen, 8 Transporte, alle NLC, Wert 0 |
| `ShopKdTerminSet` 409313, `ShopAufSet` VR `$top=3`, `ShopRmSet` DLQ72 14.04., `CoPaSumSet` 1100/2026/003, `QmMeldungSet` `$top=2` | vorher und nachher 200, Rumpf bytegleich |
| `$metadata` | 200, 394'259 Byte (Rumpf im Gateway Client nicht lesbar, NOTES 10.8) |

ST22 „Heute“ (alle Mandanten) nach den Tests: drei Dumps `RFC_NO_AUTHORITY` eines anderen Benutzers (11:53, 13:51, 13:52),
keiner aus den Tests oder aus `ZCL_ZPOWERBI_EINKAUF_DPC_EXT`.

**Vollvergleich zweiter Weg** (`table-read` VTTK, VTTP, LIPS, LIKP, VBAP, TCURR, TCURF, offline gerechnet): Fall `Sttrg = 0` alle
122 Zeilen in allen 22 Eigenschaften gleich (Schluessel, Kunag, Vgbel, Vgpos, Matnr, Lfimg, Vrkme, Netwr, Kwmeng, Waerk, Wert,
WertChf, Kurs, Fksta, Uecha, Pstyv, Sttrg, Stdis, Dtdis, Vstel), keine fehlt, keine zusaetzlich; Nummern nur in der Ausgabeform
ohne fuehrende Nullen (Konvertierung). Fall `Sttrg = 5` alle 12 Zeilen ebenso gleich.

**Summen Fall `Sttrg = 0` (T76, nur Testdaten, nicht mit P76 vergleichbar):**

| Waehrung | Zeilen | Wert Belegwaehrung | Kurs M (gueltig ab) | WertChf |
| --- | ---: | ---: | --- | ---: |
| CHF | 103 | 374'262.79 | 1 | 374'262.79 |
| EUR | 10 | 68'082.69 | 0.94 (01.01.2026, TCURF 1:1) | 63'997.73 |
| USD | 9 | 166'140.00 | 0.80 (01.01.2026, TCURF 1:1) | 132'912.00 |
| **Summe** | **122** | | | **571'172.52** |

Ohne IC CZ (Kunag 24687/301497): eine Zeile faellt weg (Lieferung 0080432703/10, Kunag 24687, VBAP 411153/10 NETWR 0,00, Wert 0),
also **571'172.52 CHF, 69 Lieferungen**.

**Auffaellig, Vermutung:** Nur die CHF-Zeilen dieses Falls ergeben 374'262.79 CHF in **54 Lieferungen** (53 ohne die IC-Lieferung);
Fabios Kontrollwert (P76, 02.12. 11:00) ist „rund 374'000 CHF, 55 Lieferungen“. Moeglich ist, dass sein Wert auf denselben Daten
beruht wie T76 Status 0 (also STTRG 0 statt 1, oder aus T76 gerechnet) und keine Fremdwaehrung enthaelt. Geprueft ist das nicht
(P76 nicht gelesen); vor der Abnahme mit Fabio klaeren (Abschnitt 9 Punkt 1).

**Handrechnung einer Position** (USD, Teillieferung): Transport 0000002704 (VTTK STTRG 0, STDIS leer, DTDIS 00000000), VTTP
TPNUM 0001 → Lieferung 0080432019; LIPS /10 LFIMG 300,000 ST, VGBEL 0000393539, VGPOS 000070, VGTYP C, FKSTA A, NETWR 0,00;
VBAP 393539/70 NETWR 103'837.50 USD, KWMENG 750,000 ST; TCURR M USD→CHF GDATU 79739898 (= 01.01.2026, juengster Kurs vor dem
02.12.2026) UKURS 0,80000, TCURF 1:1.
Wert = 103'837.50 × 300 / 750 = **41'535.00 USD**; WertChf = 41'535.00 × 0,80 = **33'228.00 CHF**.
Set-Zeile: `Wert` "41535.000000", `WertChf` "33228.000000", `Kurs` "0.800000" → gleich. Dieselbe VBAP-Position steckt noch in
0080432035 (200) und 0080432507 (250); zusammen 750 = KWMENG, die drei Werte ergeben genau NETWR.

## 6. Randfaelle (Zaehlung T76)

| Randfall | Fall 0 (122) | Fall 5 (12) | Im Code |
| --- | ---: | ---: | --- |
| KWMENG = 0 bei vorhandener VBAP-Position | 0 | 0 | Wert 0, keine Division |
| ohne VBAP (VGTYP V, NLC) | 0 | 12 | Netwr/Kwmeng 0, Waerk leer, Wert/WertChf/Kurs 0 |
| FKSTA leer (nicht fakturarelevant) | 0 | 12 | Zeile wird geliefert, `Fksta` leer |
| Chargensplit (UECHA ≠ 0) | 2 Unterpositionen + 1 Hauptposition | 0 | alle Zeilen mit `Uecha` |
| Fremdwaehrung | 19 (10 EUR, 9 USD) | 0 | `CONVERT_TO_LOCAL_CURRENCY` |
| fehlender Kurs | 0 | 0 | WertChf 0, Kurs 0 |
| Einheit LIPS-VRKME ≠ VBAP-VRKME | 0 | 0 | **nicht abgefangen** (Formel nach Fabio) |
| Waehrung mit ≠ 2 Dezimalen (TCURX) | 0 | 0 | `Wert` bleibt im internen Format; dass WertChf dann stimmt, ist Vermutung (Baustein rechnet mit TCURX) |
| Lieferung in mehr als einem gewaehlten Transport | 0 | 0 | je Transport eine Zeile; Board zaehlt Lieferungen ueber `Vbeln` |

**Nicht mit Daten getestet** (in T76 kein Fall): KWMENG 0, fehlender Kurs, negativer Kurs (Mengennotierung) in der `Kurs`-Formel,
TCURX-Waehrungen und der Standardweg STTRG 1/X ausser „leeres Ergebnis“. Diese Zweige sind nur durch Syntaxpruefung und Lesen belegt.
Wer Lieferungen ueber `Vbeln` zaehlt, zaehlt NLC-Lieferungen mit `Fksta` leer und Wert 0 mit; ob sie zaehlen, entscheidet das Board.

**Chargensplit in T76:** Die Hauptposition traegt **LFIMG 0**, die Unterpositionen 9xxxxx tragen die Mengen. Beleg 0080432776:
/10 LFIMG 0, FKSTA A; /900001 und /900002 je 50, UECHA 000010, Wert je 168.00 CHF, Hauptposition Wert 0. Ebenso in den schon
fakturierten 0080431221 /10 und /20 (Hauptposition 0, Unterpositionen 9+1 bzw. 8+2). Damit zaehlt der Wert in T76 nicht doppelt;
das Board kann Unterpositionen ueber `Uecha` ≠ "000000" erkennen. Ob P76 genauso bucht, ist nicht geprueft.

## 7. Schnittstelle fuer die Board-Seite

`ShopVerrSet` (Entitaet `ShopVerr`, Schluessel `Tknum`, `Vbeln`, `Posnr`), kein Pflichtfilter, kein `UP TO`, Paging ueber
`$skip`/`$top` (Sortierung Tknum, Vbeln, Posnr). Aufruf: `/sap/opu/odata/sap/ZPOWERBI_EINKAUF_SRV/ShopVerrSet?$format=json&sap-language=DE`.

| Eigenschaft | Edm | Inhalt |
| --- | --- | --- |
| `Tknum` | String 10 | Transport, ohne Nullen ("2652") |
| `Vbeln` | String 10 | Lieferung, ohne Nullen ("80432113") |
| `Posnr` | String 6 | Lieferposition mit Nullen ("000010") |
| `Kunag` | String 10 | Auftraggeber LIKP, ohne Nullen ("24687") |
| `Vgbel` | String 10 | Kundenauftrag (bei NLC Bestellung), ohne Nullen |
| `Vgpos` | String 6 | Auftragsposition mit Nullen |
| `Matnr` | String 40 | Material, ohne Nullen |
| `Lfimg` | Decimal (Scale 6) | Liefermenge in `Vrkme` |
| `Vrkme` | String 3 | Verkaufseinheit (gemessen "ST") |
| `Netwr` | Decimal | VBAP-Nettowert, Belegwaehrung |
| `Kwmeng` | Decimal | VBAP-Auftragsmenge |
| `Waerk` | String 5 | Belegwaehrung VBAP |
| `Wert` | Decimal | anteiliger Wert, Belegwaehrung, auf 2 Stellen gerundet |
| `WertChf` | Decimal | Wert in CHF (Kurstyp M, Abrufdatum) |
| `Kurs` | Decimal | CHF je Einheit Belegwaehrung |
| `Fksta` | String 1 | Fakturastatus LIPS (in T76 gemessen A oder leer; C ist ausgeschlossen) |
| `Uecha` | String 6 | Hauptposition bei Chargensplit, sonst "000000" |
| `Pstyv` | String 4 | Positionstyp |
| `Sttrg`, `Stdis` | String 1 | Status VTTK (filterbar, nur fuer Tests) |
| `Dtdis` | String 8 | Datum Disposition JJJJMMTT, leer wenn nicht gesetzt |
| `Vstel` | String 4 | Versandstelle LIKP |

Die Edm-Typen stammen aus dem MPC-Quelltext (`$metadata` ist im Gateway Client nicht lesbar). `Edm.Decimal` kommt in JSON als
**String mit 6 Nachkommastellen** ("33228.000000"), auch `Wert`, das auf 2 Stellen gerundet ist. Gemessene Zeile (Fall 0):
`{"Tknum":"2652","Vbeln":"80432113","Posnr":"000010","Kunag":"304884","Vgbel":"409507","Vgpos":"000010","Matnr":"42670",
"Lfimg":"10.000000","Vrkme":"ST","Netwr":"1088.010000","Kwmeng":"10.000000","Waerk":"CHF","Wert":"1088.010000",
"WertChf":"1088.010000","Kurs":"1.000000","Fksta":"A","Uecha":"000000","Pstyv":"TAN","Sttrg":"0","Stdis":"","Dtdis":"","Vstel":"1100"}`.
IC-Filter im Board: `Kunag` ist "24687" bzw. "301497" (ohne Nullen). Lieferungen zaehlen: verschiedene `Vbeln`.

## 8. Rueckbau

Auftrag nie freigeben und die Methoden mit den Vorher-Staenden (`*_2026-12-02_verrechnung_vorher.abap`) im selben Auftrag
zurueckschreiben (SE24, `SapGuiKlassenMethodeQuelltext.vbs`), aktivieren, `abap-read` mit `diff` 0; Struktur `ZSTR_SHOP_VERR`
in SE11 loeschen (erst nach dem MPC-Rueckbau, sonst bricht `bind_structure`), danach Caches T76 wie Abschnitt 4.

## 9. Offen, was Ingo tun muss

1. Mit Fabio klaeren, ob „disponiert“ wirklich STTRG 1 heisst (Domaenentext „Disposition beendet“) und woher sein Kontrollwert
   stammt; T76 Status 0 nur CHF ergibt 374'262.79 CHF in 54 Lieferungen (Abschnitt 5). Dazu die Entscheide in Abschnitt 2
   bestaetigen (Testfilter, VGTYP-C-Regel). Gebaut wurde direkt nach dem Briefing, ohne eigene Planfreigabe (Abschnitt 7 der
   SAP-Arbeitsweise); der Auftrag ist deshalb bewusst nicht freigegeben.
2. `T76K912974` freigeben und nach P76 importieren; danach in P76 `/IWBEP/CACHE_CLEANUP`, dann `/IWFND/CACHE_CLEANUP`
   (`ZPOWERBI_EINKAUF_MDL`), bei 404 die ganze Runde wiederholen.
3. Abnahme P76: `ShopVerrSet` ohne Filter gegen Fabios Stand (02.12. 11:00: rund 374'000 CHF, 55 Lieferungen); Summe `WertChf`
   ohne Kunag 24687/301497, Lieferungen ueber `Vbeln`. Dabei pruefen: Chargensplit-Hauptposition LFIMG 0 auch in P76, Einheiten
   LIPS/VBAP gleich, keine Waehrung mit ≠ 2 Dezimalen.
4. Board-Seite gegen Abschnitt 7 (Hauptsitzung).

## 10. Fallen dieses Laufs (Kandidaten fuer `docs/rag/LEARNINGS.md`)

- T76 hat fuer die Shopfloor-Verrechnung keine passenden Daten (kein Transport mit STTRG 1); ohne optionalen Statusfilter waere das
  Set in T76 nur leer testbar gewesen.
- Wieder (Welle 2, 26.11.): nach einer MPC-Aenderung lieferte das neue Set nach der ersten Cache-Runde 404, erst die zweite ganze
  Runde `/IWBEP` dann `/IWFND` half.
- `table-read SNAP` (ST22-Dumps) bricht ueber RFC ohne Meldung ab; Dumps in der eigenen Sitzung ueber ST22 „Heute“ und `grid` lesen.
- `CONVERT_TO_LOCAL_CURRENCY` (SAPLSCUN ohne Festpunktarithmetik, `TRDIR-FIXPT` leer) setzt `exchange_rate = 100000` vor dem
  Ausstieg bei gleicher Waehrung; deshalb fuer CHF nicht aufrufen und Betraege als P DECIMALS 2 uebergeben.
