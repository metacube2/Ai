# TMVFU Werk 1200: Vorschlag Verfuegbarkeitspruefung Z2 auf 02 (Anfrage Fabio, 26.11.2026)

Stand: 2026-11-30 nachmittags (Abschnitt 8: neue Mail Fabio 30.11. mit Punkt Beschaffungsart X, Befund `BESKZ_BEFUND_2026-11-30.md`, nur T76/100 gelesen); davor 2026-11-27 12:45 (Abschnitt 7: in T76/100 umgestellt und getestet, `T76K912962` nicht freigegeben); davor 2026-11-27 mittags (Abschnitt 6: Antwort Fabio, Testlauf abgebrochen ohne Aenderung); davor 2026-11-26 (Phase 1, nur gelesen in T76/100, Agent sap-t76, von der Hauptsitzung an den Rohdaten nachgeprueft; **nichts
geaendert, kein Auftrag**). Entscheid Ingo 26.11.: **erst Fabio fragen**, geaendert wird erst nach seiner Antwort. Rueckfrage an Fabio
als Text im Chat (von Ingo zu senden).

## 1. Anfrage Fabio (Mail 26.11.2026 15:28)

1. TMVFU Werk 1200 bei FERT, HALB, HAWA, LEER, VERP von Z2 auf 02 stellen (T76, Transport nach P76); in P76 (Fabio gelesen 26.11.)
   steht 1200 fuenfmal Z2, 1100 „ueberall 02“.
2. Dispositionsgruppe 0002 als Vorschlag je Materialart fuer Werk 1200?
3. Vorschlagswert je Werk fuer Einkaeufergruppe 120 und QM-Steuerschluessel Z003, oder nur Vorlagematerial/Erweiterung?
Die 12 Materialien mit Z2 in Werk 1200 (P76) bereinigt Fabio selbst.

## 2. Befunde T76/100 (belegt)

- **TMVFU**: MANDT, MTART, WERKS (Schluessel), MTVFP; transparent, mandantenabhaengig (CLIDEP X), Customizing (CONTFLAG C), Text
  „Verfuegbarkeitspruefung: Umfang (Vorschlagswerte)“. Pflege View `V_TMVFU`, Transaktion **OVZ3** (auch OVAV), IMG
  `SIMG_CFMENUOLSDOVZ3`. Transport: Customizing-Auftrag, `R3TR VDAT V_TMVFU`, E071K `TABU TMVFU` mit Schluessel Mandant+MTART+WERKS.

  | MTART | 0001 | 1000 | 1100 | 1200 |
  |---|---|---|---|---|
  | FERT | 02 | 02 | **Y2** | Z2 |
  | HALB | – | – | **Y2** | Z2 |
  | HAWA | 02 | 02 | 02 | Z2 |
  | LEER | 02 | 02 | 02 | Z2 |
  | VERP | 02 | 02 | 02 | Z2 |

- **Z2 ist bewusst eingefuehrt:** Auftrag `T76K910618` (Aufgabe `T76K910619`), Customizing, freigegeben, Ziel P76, 21.03.2025,
  Text „Anpassungen Verfuegbarkeitpruefung fuer Lagerartikel - AT“, Mandant 090: legt Pruefgruppe Z2 an (TMVF, TMVFT, T441V) und
  setzt die fuenf TMVFU-Schluessel `090FERT1200` bis `090VERP1200` auf Z2.
- **Werk 1100 ist in T76 nicht ueberall 02:** FERT/HALB = Y2 („Einzelbedarf Dispo“) aus dem **offenen** Auftrag `T76K912186`
  (Aufgabe `T76K912187`, Status D, Ziel P76, 11.06.2026, „PP: ATP-Pruefung - 20.05.2026“), der auch T441V-Regeln der Gruppe 02
  (`09002PP`, `09002ZP`) aendert. Geht er nach P76, gilt dort „02 wie 1100“ vermutlich nicht mehr (090 per RFC nicht lesbar).
- **Unterschied 02/Z2 (T441V):** 02 hat 22 Pruefregeln, Z2 9 (es fehlen u. a. PP, PS, IC, ZP, BB, DE); bei Regel A z. B. FERTP X
  „Alle“ gegen F „Nur freigegebene“, PLAFP A „Nur fixierte“ gegen leer.
- **Mengen:** T76/100 Werk 1200: 2'496 von 2'580 MARC-Zeilen Z2, 73 mit 02, 11 leer. Fabio nennt fuer P76 12 (P76 nicht gelesen).
- **Mandant:** Customizing fuer P76 wird in **T76/090** gepflegt (E070C der TMVFU-Auftraege), 090 = Customizing-Mandant (T000
  CCCATEGORY C), 100 = Test. Unsere Regel „schreiben nur in T76/100“ reicht fuer einen P76-Transport nicht.
- **Sperren:** keine TLOCK; einziger offener Auftrag mit TMVFU ist `T76K912186/187` (nur 1100-Schluessel).

## 3. Antworten zu Punkt 2 und 3

- **Dispositionsgruppe:** Tabelle `TMW00` „Dispo-Vorschlagswerte pro Materialart“ (MANDT+MTART+WERKS, Feld DISGR), View `V_TMW00`,
  Transaktion **OMIG** („Dispositionsgruppe pro Materialart festlegen“). In T76/100 leer. Gruppe 0002 existiert fuer Werk 1200 (T438M).
  Ob OMIG beim Erweitern wirklich vorschlaegt: **nicht belegt**, in T76 zu testen; welche Materialarten, sagt Fabio.
- **Einkaeufergruppe 120 / QM-Steuerschluessel Z003:** kein Standard-Vorschlag je Werk gefunden (DDIC-Suche EKGRP bzw. SSQSS mit WERKS,
  Customizing-Tabellen). Wege: Vorlagematerial, oder Eigenentwicklung ueber BAdI `BADI_MATERIAL_REF` (Methode `CREATE_MATERIAL`,
  `E_MARCU`; in T76 keine Implementierung; ob beim Erweitern aufgerufen: Vermutung). Exit `EXIT_SAPLMGMU_001` (Projekt ZLO00001,
  `ZXMG0U02`) hat nur Importparameter, kann keine Werte setzen.

## 4. Plan Punkt 1 (bereit, nicht freigegeben)

- **Variante A (Bestand):** Pflege in T76/**090** ueber OVZ3 in eigenem Customizing-Auftrag, Ziel P76; braucht ausdrueckliche
  Freigabe Ingo fuer 090 und eine von Ingo angemeldete 090-Sitzung (oder Ingo/Verantwortlicher pflegt selbst, Agent liest nach).
- **Variante B (Test):** dieselben fuenf Werte in T76/100 in lokalem Auftrag „NICHT FREIGEBEN“; Test Fabio: Material nur in 1100,
  MM01 auf 1200 erweitern ohne Vorlage, Vorschlag 02 in Dispo 3 erwartet.
- Werte: FERT/HALB/HAWA/LEER/VERP 1200: Z2 -> 02; uebrige 13 Zeilen unveraendert (auch 1100 = Y2). Auftragstext „TMVFU Werk 1200
  Pruefgruppe Z2 auf 02 (Fabio)“. Ruecklesen: 18 Zeilen, nur diese fuenf anders; E071 `R3TR VDAT V_TMVFU`; E071K genau fuenf
  Schluessel. Rueckbau: Werte in OVZ3 zuruecksetzen.
- **Risiken:** fachliche Umkehr einer bewussten AT-Einstellung; Wechselwirkung mit `T76K912186`; bei B laufen 090/P76 auseinander;
  Wirkung nur auf neu erweiterte Materialien (Vermutung), bestehende MARC-Saetze unveraendert.

## 5. Offen

1. Antwort Fabio: Umkehr mit AT/Auftraggeber abgestimmt? Kennt er `T76K912186`? 12 gegen 2'496? Materialarten fuer 0002?
2. Danach Entscheid Ingo Variante A/B und OMIG-Test.

Rohdaten (nicht im Repo): Scratchpad der Sitzung 26.11. (`tmvfu_all.csv`, `e071k_*.csv`, `t441v_02_z2.csv`, `marc_1200.csv`).

## 6. Antwort Fabio 27.11. und erster Testlauf (abgebrochen)

**Antwort Fabio (von Ingo in den Chat kopiert, 27.11.):**
1. Umsetzen. In P76 stehen 2'607 von 2'620 Materialien in Werk 1200 schon auf 02 (MARC), 12 noch Z2 (bereinigt Fabio). Umstellung mit
   AT/Harald abgestimmt (bei 02 zaehlt der Sicherheitsbestand mit). Das ATP-Projekt kennt er; vor dem Transport nach P76 klaert er mit
   trimaster, was die Aenderungen an Gruppe 02 (`T76K912186`) fuer 1200 bedeuten. Frage: 10 der 12 Z2-Materialien sind NGRP, gibt es
   fuer NGRP einen eigenen Vorschlagswert?
2. OMIG nur fuer FERT und HAWA in T76 testen (HALB nicht). Frage: Wird das Feld im Materialstamm vorbelegt, oder gilt der Wert nur,
   wenn das Feld leer bleibt?
3. Vorlagematerial reicht, keine Eigenentwicklung.

**Testlauf 27.11. ~11:55–12:02 (Agent sap-t76, T76/100): abgebrochen, nichts geaendert.** Ein Netzabbruch (WSAECONNRESET) trennte die
GUI-Verbindungen T76 und P76; RFC lief weiter. Nachweis per RFC 12:02: TMVFU 18 Zeilen zeichengleich, kein E070-Auftrag von KOI am
27.11., MARC F89025 nur in 1100.

Vorarbeit, belegt (Rohdaten im Scratchpad der Sitzung, `tmvfu1200\`):
- TMVFU vorher wie Abschnitt 2; TMW00 in T76/100 leer.
- **NGRP:** keine TMVFU-Zeile in T76/100, in keinem Werk; damit kein Vorschlagswert (T134: NGRP, Referenzmaterialart FERT). P76 nicht
  gelesen. Antwort an Fabio: eine Zeile NGRP/1200 = 02 koennte in denselben Auftrag.
- Offene Aufgabe `T76K912187` (zu `T76K912186`) hat **fuenf** TMVFU-Schluessel `090FERT1100` bis `090VERP1100` (Mandant 090, kein
  Konflikt mit 100). Abschnitt 2 „FERT/HALB = Y2“ betrifft die Werte; gesperrt sind alle fuenf 1100-Schluessel in 090.
- T000: Mandant 100 CCCATEGORY T, Auftragspflicht (CCCORACTIV 1); 090 C/1. Dispogruppe `1200/0002` existiert (T438M). Disponent in
  1200 nur `001` (T024D).
- Testmaterialien (in 1100, nicht in 1200): HAWA `F89025` (1100 MTVFP 02), FERT `000000000000053531` (1100 MTVFP KP, damit eine 02
  eindeutig aus TMVFU kommt).
- MM01 ohne Vorlage, VOR der Aenderung: Dispo 1 Dispositionsgruppe leer (TMW00 leer, erwartet). Dispo 3 nicht mehr erreicht.

**Naechster Lauf** (nach Neuanmeldung Ingo): Customizing-Schritt TMVFU 1200 -> 02 und TMW00 FERT/HAWA 1200 = 0002 in einem Auftrag
„NICHT FREIGEBEN“ (Zielsystem P76 im Dialog vorbelegt, Feld leeren braucht ein kleines T76-Skript), dann MM01-Probe beider Materialien
(Bild vor Eingabe, danach MARC), NGRP in P76 nur per Anzeige.

## 7. Umgestellt und getestet in T76/100 (27.11. 12:30–12:40, Agent sap-t76, Hauptsitzung per RFC nachgeprueft)

- **Auftrag `T76K912962`** (Customizing W, Status D, **ohne Zielsystem**, lokal, Aufgabe `T76K912963`), Text „TMVFU/TMW00 Werk 1200
  Test Fabio NICHT FREIGEBEN“. E071 `R3TR VDAT V_TMVFU` und `V_TMW00`; E071K genau 7 Schluessel: TMVFU `100FERT1200` bis
  `100VERP1200`, TMW00 `100FERT1200`, `100HAWA1200`. **Nie freigeben** (Test; P76 geht ueber 090, Variante A).
- **TMVFU** 1200 FERT/HALB/HAWA/LEER/VERP: Z2 -> 02; uebrige 13 Zeilen unveraendert (1100 FERT/HALB weiter Y2).
- **TMW00** (OMIG): FERT/1200 und HAWA/1200 = 0002, HALB nicht. **0002 heisst in Werk 1200 „Kundeneinzelfertigung“**, auch fuer HAWA.
- **MM01 Erweitern auf 1200 ohne Vorlage** (Disponent 001, einziger in 1200):

  | Material | 1100 | Dispo 1 Dispogruppe im Bild | Dispo 3 Verfuegbarkeitspruefung im Bild | MARC 1200 nach Sichern |
  |---|---|---|---|---|
  | `000000000000053531` FERT | DISGR 0022, MTVFP KP | 0002 | 02 | 0002 / 02 |
  | `F89025` HAWA | DISGR 0011, MTVFP 02 | 0002 (vor der Aenderung leer) | 02 | 0002 / 02 |

  **Antwort auf Fabios Frage: Die Werte werden im Bild vorbelegt** (nicht erst beim Sichern gesetzt). Beweis ist das FERT (in 1100 KP,
  nichts kopiert). Vermutung, nicht getestet: im Bild ueberschreibbar, wirkt nur beim Anlegen/Erweitern, bestehende MARC-Saetze bleiben.
- **Testsaetze in T76/100 bleiben stehen:** beide mit BESKZ **X** und PLIFZ **0** (1100: FERT E, HAWA F/30), SBDKZ leer (1100: 2).
  Entscheid Ingo: so lassen, mit MM02 korrigieren oder Loeschvormerkung (MM06).
- **NGRP:** keine TMVFU-Zeile, weder T76/100 (RFC) noch **P76** (SM30 `V_TMVFU` nur angezeigt, 18 von 18 Zeilen). In P76 steht 1200
  fuenfmal Z2, 1100 durchgehend 02 (T76: Y2 aus `T76K912186`). Ob MM01 bei NGRP ueber die Referenzmaterialart FERT (T134) sucht, ist
  nicht getestet (moegliche Probe: MM01 mit NGRP-Material ohne Sichern).
- **Rueckbau T76/100:** SM30 `V_TMVFU` 1200 wieder Z2, `V_TMW00` FERT/HAWA 1200 loeschen, jeweils in `T76K912962`; per RFC gegen
  `tmvfu_vorher.csv` (Scratchpad) zuruecklesen.
- **Fuer P76 (Variante A):** Pflege in T76/090 durch Ingo (OVZ3 und OMIG) in eigenem Auftrag Ziel P76, erst nach Fabios Klaerung mit
  trimaster zu `T76K912186`.

## 8. Mail Fabio 30.11.2026: Beschaffungsart X beim Erweitern (Befund `BESKZ_BEFUND_2026-11-30.md`)

Fabio wiederholt Punkte 1, 3 (Dispogruppe 0002) und 4 (EKGRP 120, QM Z003) vom 26.11. und meldet neu: Beim Erweitern auf 1200 kommt
BESKZ **X** statt F, auch mit Vorlage (P76: 67718, Vorlage 65329 mit F/02 in 1200, gemeldet von Sarah). Ohne F legt der taegliche Lauf
keinen Infosatz 70953 an. Frage, ob eine kleine Erweiterung F und 02 fuer 1200 setzen kann. Agent sap-t76 30.11., **nur T76/100 gelesen**
(MM01 zweimal bis Dispo 3 ohne Sichern, MARC danach unveraendert), Hauptsitzung T134 an den Rohdaten nachgeprueft.

- **Belegt:** Der BESKZ-Vorschlag kommt aus der Materialart (T134 `BSEXT`/`BSINT`, OMS2), nicht aus dem Werk: FERT 1/2, HALB 1/2,
  HAWA 2/2, LEER 2/1, VERP 2/1 ergeben X, NGRP 0/0 keinen. Die Vorlage geht vor (T130F `KZREF` X fuer BESKZ, MTVFP, DISGR, EKGRP, SSQSS,
  PLIFZ, SOBSL; `LMREFU01` uebernimmt sie), **aber nur mit eingetragenem Vorlagewerk** und gleicher Materialart: Lauf mit Vorlagewerk
  E/KP/0022 aus der Vorlage, ohne Vorlagewerk X/02/0002 aus Materialart, TMVFU und TMW00.
- **Kein Vorschlag je Werk** im Standard. F ueber die Materialart (BSINT 0) gilt fuer alle Werke und sperrt dann auch E in 1100 (E142),
  fuer FERT/HALB ungeeignet. Wege: Vorlage mit Vorlagewerk, Dispositionsprofil MMD1 (ohne Werk, ungetestet), BAdI `BADI_MATERIAL_REF`
  (keine Implementierung in T76, Aufruf nach der Vorlage belegt; ob beim Erweitern: Vermutung).
- **Vermutung fuer 67718:** Vorlagewerk im Dialog „Organisationsebenen“ leer. In T76 hat 65329 in 1200 BESKZ leer, MTVFP Z2 (Kopie
  aelter als Fabios Pflege, Vermutung); 67718 fehlt in T76.
- **Rueckfragen an Fabio:** Mussten Dispomerkmal, Disponent und Losgroesse von Hand eingetragen werden? Stand unter „Kopieren von“
  Werk 1200? Materialart von 67718? 1200 in einem Schritt oder zuerst andere Sichten angelegt?
- P76 nicht gelesen (Freigabe Ingo offen).

## 9. Antwort Fabio 01.12.2026 (Mail an Ingo, in den Chat kopiert)

- **67718:** Sarah hat nicht aus der Vorlage kopiert; die Erklaerung aus Abschnitt 8 stimmt, im System ist nichts zu aendern.
- **Dispositionsgruppe 0002** („Kundeneinzelfertigung“) gilt in Werk 1200 bewusst auch fuer HAWA.
- **TMVFU auf 02:** laut trimaster nicht relevant; deren Transport darf nicht live und soll keinen Einfluss haben. **Fabio gibt die
  Pflege fuer P76 frei.** Pflege macht Ingo in P76 (Claude schreibt nicht in P76): FERT, HALB, HAWA, LEER, VERP Werk 1200 Z2 -> 02 wie
  in T76 getestet (Abschnitt 7). Der lokale T76-Auftrag `T76K912962` bleibt unfreigegeben.
- **Einkaeufergruppe 120 / QM Z003:** in Ordnung (kein Vorschlag je Werk, nur ueber Vorlagematerial).
