# Unterrouter SAP

Zurueck: `router.md`. Stand: 2026-12-03 14:13 (P76-Regel: Freigabe je Schritt, Entscheid Ingo 03.12., alte Fassung in der Systemtabelle als ueberholt markiert); davor 2026-11-25 14:50 (ZLO03-Job FIX 30 bis 34: `T76K912950` in P76 seit 13:49, RC 0); davor 2026-11-25 (Zeile Z-Objekte aufraeumen, Report `Z_KOI_ZOBJ_NUTZUNG`, `T76K912944`); davor 2026-11-18 (IC-Zeile: Tests Fabio T161V/T441V und Analyse ZBA1 nachgetragen); davor 2026-11-12 (ZC12 Plan Wert 0/Laufzeit, SAP-Quellen Lieferantenbewertung, IC V1 von Fabio getestet; Doku-Pruefung: RFC ohne Passworteingabe, Importstaende ZREICHW/ZLO03, ZZPRDAT-Stand, fehlende Notizen verlinkt, P76-Server, Alter der T76-Kopie); davor 2026-11-11 (IC-Preisfindung nachgetragen, V1 ZICAA1 in T76); davor 2026-11-03 (ZC22 Banf-Abruf statt Kundenauftrag; ZREICHW schnelle Fassung uebernommen); davor 2026-11-02 (CO-PA/KEA0 fuer den Shopfloor), 2026-10-22 (ZLO03 FIX 20).

ABAP, ZLO03, ZZPRDAT, PPWR, Produktsparten, SAP-Kalkulation, OData/Gateway.

## Zuerst lesen, bevor irgendetwas in SAP angefasst wird

> **`saptasks/SAP_ARBEITSWEISE_UND_WERKZEUGE.md`**

Diese eine Datei beantwortet die Frage, mit der sonst jede SAP-Aufgabe von vorn
anfaengt. Die Kurzfassung, damit klar ist, was drinsteht:

* **Ein Agent kann SAP vollstaendig fernsteuern**, ohne einen einzigen Klick:
  Quelltext lesen und schreiben, Klassen und Funktionsbausteine aktivieren,
  DDIC-Objekte anlegen, Reports ausfuehren und ihre Listen auslesen, OData
  pruefen. Voraussetzung ist ein Befehl, den **Ingo** einmal ausfuehrt
  (`Set-SapScriptingWarnings.ps1 -Aus`).
* **Drei Zugangswege** mit unterschiedlichen Kosten: ABAP-Report (erste Wahl
  fuer alles Lesende), GUI-Scripting (fuer Schreiboperationen), SapProbe ueber
  RFC (~~braucht das Passwort~~ *ueberholt, berichtigt 2026-11-12: T76 laeuft ohne
  Passworteingabe ueber die DPAPI-Ablage, `.tmp_sap_probe/RunSapProbe.ps1`; fuer P76 gibt
  es keine Ablage, und es wird nie ein Passwort erfragt, `.claude/agents/sap-t76.md`*).
  Dazu als vierter der Screenshot von Ingo.
* **Der ABAP-Editor ist ueber die Oberflaeche nicht auslesbar, ueber RFC schon.**
  Schreiben ueber die GUI, gegenlesen ueber `abap-read`.
* **OData laesst sich ohne Anmeldung pruefen**, ueber `/IWFND/GW_CLIENT` in der
  bestehenden Sitzung. Von aussen kommt `401`, weitere Anmeldeversuche sind
  wegen des Sperrrisikos zu unterlassen.
* Dazu der vollstaendige **Skriptbestand** unter `.tmp_sap_probe/` und fertige
  Befehlsfolgen zum Kopieren.

Wer sie ueberspringt, sucht die Antworten erneut. Am 2026-09-10 hat allein die
Frage, warum `Sessions=0` gemeldet wird, zwei Stunden gekostet; die Ursache
stand nicht am Arbeitsplatz, sondern in einem Serverparameter.

## Dateien

| Thema | Datei |
| --- | --- |
| **Wie man SAP ueberhaupt bedient: Zugangswege, Grenzen, Aktivierungsfallen, Gateway/OData, Skriptbestand** | `saptasks/SAP_ARBEITSWEISE_UND_WERKZEUGE.md` |
| **Berechtigungsfall untersuchen (Rollen, SU53, AGR_TCODES/AGR_1251/AGR_1252), lesend in P76 per GUI; Fall Rahmenvertrag 46010612 Wolfurt: `M_RAHM_EKO` fehlt EKORG 1200** | `saptasks/BERECHTIGUNG_RAHMENVERTRAG_AT_2026-10-13.md` |
| **ZLO03 / Stuecklistenanalyse-Webservice** (`ZM_LZCODE20_OPT`) | `docs/abap/README_LZCODE_WEBSERVICE.md` |
| Produktsparten-Provider | `docs/abap/README_PRODSPARTE.md` |
| Produktgruppen als SAP OData (SEGW-Anleitung, Methodenruempfe) | `docs/abap/README_PRODUCT_GROUP_SAP_ODATA.md` |
| Analysereport Standardpreis und Journal (CH/AT) | `docs/abap/README_FIN_ANALYSE_STPRS_JOURNAL.md` |
| **Journal-EntitySet CH/AT: Messung, Fuellgrade und Bauplan** (seit 30.09. teilt es den Transport `T76K912530` mit `HrKpiSet`) | `docs/abap/README_FIN_JOURNAL_ENTITYSET.md` |
| **HR-EntitySet `HrKpiSet`: Bauplan, Stand T76, offene Schritte** | `docs/HR_KPI.md` Abschnitt 8.6 |
| **HR-EntitySet `HrAbsenzSet` (Abwesenheiten je Fall, Transport `T76K912644`)** | `docs/HR_KPI.md` Abschnitt 8.7 |
| **Logistik-Live-Sets `LogTaSet`, `LogLiefSet`, `LogRueckSet` (Transport `T76K912650`); offen: Einwand Serverlast durch Polling (Marco, 12.10.)** | `docs/LOGISTIK_LIVE_2026-10-01.md` |
| **ZC23 Materialanteil und Arbeit CZ: Formeln fuer Anwender (Word)**, erzeugt mit `.tmp_tools/BuildZc23Formeln` | `docs/ZC23_Materialanteil_Formeln_2026-10-15.docx` |
| **Fiori-App ZC23: offene Kundenauftraege live mit Selektion (Zc23Set, P_APP, ZSTR_ZC23_APP), Trafag-Logo, Kacheln; T76 `T76K912738`** | `saptasks/fiori_zc23/NOTES.md` |
| **Fiori-App (SAPUI5): erste Test-App `ZFI_ERSTE_APP`, wo und wie sie laeuft, Voraussetzungen T76, drei Upload-Wege, Harness fuer Erfassungs-Apps** | `saptasks/fiori_erste_app/NOTES.md` |
| **ZC23 Spalten Materialanteil und Arbeit CZ: Analyse ZM03 (`ZLO_CALC_CZ_PREISE`), gebaut, Transport `T76K912736` (in P76 seit 16.10.), Formeln, Pruefung; Word-Doku Beschleunigung** | `saptasks/zc23_materialanteil/NOTES.md`, `saptasks/zc23_materialanteil/ZC23_Materialanteil_Beschleunigung_2026-10-19.docx` |
| **`ZM_OFFENE_KDAUF` beschleunigen: `_OPT` (etwa 1/35 bis 1/50 der Laufzeit, identisch), Parallelbaustein `Z_KDAUF_PAR_RECHNEN`, Korrekturschalter, Vergleich `_CMP`, in T76 eingesetzt, Transport `T76K912728` (in P76 seit 16.10.)** | `saptasks/zm_offene_kdauf/NOTES.md` |
| **`ZM_OFFENE_FAUF`: Bedarfsverursacher (MD_PEGGING_NODIALOG) standardmaessig sichtbar, mit Werk (`ZZPEG_WERKS`), Layout `/ P00 TX`, Transport `T76K912714`** | `docs/abap/README_ZM_OFFENE_FAUF_BEDARFSVERURSACHER.md` |
| **Operations (Shopfloor): `ShopZd05Set` (ZD05) und `ShopAufSet` (Plan-/Fertigungsauftraege), Transport `T76K912718`, seit 2026-10-09 in P76; ZD05 ohne Bestell-Pruefung, FA als Zugang seit 2026-11-27 (`T76K912964`)** | `docs/SHOPFLOOR_2026-10-07.md` Abschnitt 8, Code `docs/abap/ZSHOP_ADD.abap`; Stand 27.11. `saptasks/shopfloor_sap/NOTES.md` 12, `DPC_EXT_GET_ENTITYSET_2026-11-27_zd05_neu.abap`, Abschnitt 29 |
| **ZC22 (`ZM_OFFENE_FAUF`): Banf-Abruf/Bestellabruf (U2/U1) statt Kundenauftrag als Bedarfsverursacher bei Umlagerung (Wunsch Anh Nhi 03.11.), `T76K912825` in P76 seit 03.11., Layout `/ P00 TX` in P76 angepasst, geprueft (46690: U1 45152789/10)** | `docs/abap/README_ZM_OFFENE_FAUF_BEDARFSVERURSACHER.md` (Abschnitt 2026-11-03) |
| **IC-Preisfindung 1100 → 1200 (Fabio): Preisliste/Kurs in der IV-Faktura, Staffelbasis Bestellmenge (VOFM 601, in P76 noch nicht eingebunden), V1-Customizing ZICAA1 (Z999/Z000/Z001/Z002, Ausschluss ZPR0) in T76 `T76K912884` (von Fabio am 12.11. getestet und fachlich freigegeben, Import P76 wartet auf Z999-Preise), Plan mit Rueckleseproben; **Tests Fabio 18.11. in T76/100** (T161V NB/1100 „ATP Best. MRP“ leer, Pruefumfang 02/AE „Mit Bestellungen“ A, beide lokal und offen bis zum Rueckbau), **Analyse ZBA1 / Bedingung 902** | `saptasks/ic_preisfindung/NOTES.md` (10 bis 12), `saptasks/ic_preisfindung/PLAN_V1_CUSTOMIZING_2026-11-11.md`, `PLAN_T161V_ATPCONFMRP_2026-11-18.md`, `PLAN_T441V_MIT_BESTELLUNGEN_2026-11-18.md`, `ANALYSE_ZBA1_BEDINGUNG_2026-11-18.md` |
| **ZC12 (`ZM_ABGLEICH_KTSCH`, PM-02): Wert 0 bei gesetztem Haken, Popup-Werte linksbuendig, Laufzeit; Plan mit Entscheiden, Einspieldatei, T76-Abzug; wartet auf Ingos Ja zur Ausfuehrung in T76 (Stand 12.11.)** | `saptasks/zc12/PLAN_ZC12_NULLWERT_PERFORMANCE_2026-11-12.md` |
| **Lieferantenbewertung: SAP-Quellen (`/ITS/`-ABC ist Material-ABC, ME6x/ELBK, Liefertreue EKET/EKBE, Q2, Fiori-Customizing; T76 ist S/4HANA 2023)**, nur gelesen | `saptasks/einkauf_lieferantenbewertung/SAP_QUELLEN_2026-11-12.md` |
| **Shopfloor PPD-Verzug wie ZC22: `ShopAufSet` mit Filter `Typ eq 'VZ'` (nur DPC), Auftrag `T76K912797` (T76 aktiv 2026-11-02, P76 importiert 2026-11-02, Schalter noch aus; *ueberholt: seit 2026-11-13 ein, ohne Materialfilter, Abschnitt 21*)** | `docs/SHOPFLOOR_2026-10-07.md` Abschnitt 17, `docs/abap/ZSHOP_VERZUG_ADD.abap` |
| **Operations (Shopfloor): `ShopRmSet` (ZC27 `ZPP_RM_MENGEN`) und `ShopProdSet` (Istendtermin), Logistik/Tagesmengen/FPY SEH; Transport `T76K912740` + `T76K912738` (in P76 seit 16.10.)** | `saptasks/shopfloor_sap/NOTES.md`, Code `docs/abap/ZSHOP_RM_ADD.abap` |
| **Einkauf: `EinkKontraktSet` (Mengenkontrakte wie ME3L, EKAB) und `EinkMatLzSet` (LZ-/Sortiments-Code), Strukturen in `T76K912724`, Klassen in `T76K912718`, beide seit 2026-10-09 in P76** | `docs/abap/ZEINK_KONTRAKT_ADD.abap`, `docs/rag/PURCHASING.md` |
| **Zeichnungsaenderung (Simon Klaey, MS-Liste): Benennung, Index `ZEIVR`, Status ueber `MARA001Set`/`MAKTSet`, naechtliche Liste im SharePoint statt Direktzugriff auf `P76.MARA`; Entscheid 02.11.; `Zeivr` in `MPC_EXT DEFINE`, Auftrag `T76K912793` (T76 und P76 2026-11-02), Zusatz `docs/abap/ZMARA_ZEIVR_ADD.abap`** | `saptasks/zeichnungsaenderung/NOTES.md` |
| **ZREICHW Reichweitenanalyse (`Z_KOI_REICHW_TURBO`): Ankreuzfeld „Nur Spoolauftrag“ statt Sofortdruck, Auftrag `T76K912799` (T76 aktiv 2026-11-02, ~~P76 offen~~ *ueberholt: laut Ingo am 2026-11-03 in P76 importiert, siehe Ende dieser Zelle und Wochen_Todo 132*); Befunde zur Optimierung (Laufzeit, Anfangsbestand, Umlagerungen, Rahmenvertraege, XYZ); schnelle Fassung am 2026-11-03 ins Original uebernommen (gleicher Auftrag, Werk 1100 155 s auf 2,3 s, zellgleich, Kopien geloescht, Abschnitt 6); am 2026-11-03 in P76 importiert und gelesen (Werk 1100 in rund 5 s), laut Ingo erledigt** | `saptasks/zreichw/NOTES.md` |
| **Konditionsart ZRL2 (Mengenrabatt Lieferant) AT, Transport und Mandantenfalle** | `docs/SAP_ZRL2_MENGENRABATT_AT_2026-09-30.md` |
| **CO-PA (KEA0): Ergebnisbereich 1000, Tabelle `CE11000`, Produktsparte `WWPSP`, Wertfelder des Nettoerloeses; Verkauf Shopfloor J4 ueber Fiori `C_SALESANALYTICSQRY_1_CDS`** (KEA0 gelesen 2026-11-02; `CE11000`/`WWPSP` schon seit Juni im Produktsparten-Mapping) | `docs/SHOPFLOOR_2026-10-07.md` Abschnitt 16 |
| **Einkauf Materialanteil je Produktgruppe (Phase 2): `ZloTopDownSet` (ZLO03 FIX 25, `P_APP`), Struktur `ZSTR_ZLO_TOPDOWN`, Auftrag `T76K912785` (T76 aktiv 2026-11-02; laut Ingo am 2026-11-02 nach P76 importiert, Kopf der FIX-25-Datei)** | `zlo03/FIX25_APP_EXPORT_2026-11-02.md`, `docs/abap/ZZLO_TOPDOWN_ADD.abap` |
| **ZLO03 FIX 29 (Plan 2026-11-23): Stuecklisten fremdbeschaffter Teile nicht aufloesen, Schalter `p_nofrm`** (Befund Ingo: Rohmaterial unter Drehteilen zaehlt im Materialanteil doppelt) | `zlo03/PLAN_ZLO03_FREMDBESCHAFFUNG_2026-11-23.md` |
| **ZLO03 „offene MK“ zu hoch (Befund 2026-11-25, Meldung Armin B64344)**: Job `Z_LO03_MD04_BATCH` zieht Abrufe gleicher Menge nur einmal ab; **FIX 30 bis 34 (offene MK, Schalter abgelaufene Kontrakte, offene Bestellmenge, Verbrauch), `T76K912950` seit 25.11. 13:49 in P76 (RC 0); wirksam ab Joblauf `ZLO03_PRECALC` 26.11. 06:00** | `zlo03/FIX30_31_MKMNG_ABRUFE_2026-11-25.md`, `zlo03/BEFUND_MKMNG_ABRUFE_2026-11-25.md` |
| Produktsparten-Mapping fuer den Group Sales Report | `docs/PRODUCT_SPARTEN_MAPPING_2026-05-27.md` |
| Produktmapping, Kurzstand | `docs/rag/PRODUCT_MAPPING.md` |
| Uebergabe Produktsparten-Zuordnung | `spartenlogic/UEBERGABE_PRODUKTSPARTEN_ZUORDNUNG.md` |
| **PPWR und Stoffcompliance, aktueller Stand und Mandant 100** | `docs/PPWR_MANDANT_100_ANALYSE_2026-08-18.md` |
| PPWR, fachlicher Katalog und Anlageprotokoll (Erfolgsmeldung strittig, siehe Zeile darueber) | `docs/PPWR_SAP_KLASSIFIZIERUNG_ANLAGEPROTOKOLL_2026-08-13.md` |
| Wie SAP Ruestzeit von Bearbeitungszeit unterscheidet | `docs/SAP_KALKULATION_RUESTZEIT_BEARBEITUNGSZEIT_ANDREAS_2026-07-30.md` |
| **ZZPRDAT: Transportauftrag `T76K912490`, Objektliste, Nachtest und was vor der Freigabe offen ist; ~~Abnahmetest vom 12.10. um zwei Wochen verschoben~~ *ueberholt (Stand Mitte Oktober):* Abnahmesitzung am 05./06.11., seit 2026-11-06 sind die Reiter-Anzeige (`ZXCO1U11`) und Georgs XCO1-Objekte im selben Auftrag gebuendelt, nicht freigegeben (Kopf des Transportplans, `projektmanagement/Status_kurz.tsv` vom 2026-11-06)** | `saptasks/ZZPRDAT_TRANSPORTPLAN.md`, Anzeige im Reiter: `saptasks/zzprdat/anzeige_2026-11-05/NOTES.md` |
| **ZZPRDAT: Loesungsdokument fuer den Fachbereich**, seit 2026-09-07 mit Kapitel „So testen Sie es selbst" (drei Testfaelle, Fehlerbilder) | `docs/ZZPRDAT_Loesung_2026-09-03.docx` |
| ZZPRDAT: Anschreiben zur Abnahme (Vorlage fuer den Outlook-Entwurf) | `docs/ZZPRDAT_Mail_Abnahme_2026-09-04.html` |
| ZZPRDAT-Arbeitsstand und vollstaendiger Analyseverlauf | `saptasks/zzprdat-kontext.md` |
| ZLO03: Bedeutung „Exklusiv“ (Top-Down relativ zur Selektion), TSTC ZLO03 -> `Z_ZLO03_TURBO2` | `zlo03/EXKLUSIV_LOGIK_2026-10-08.md` |
| ZLO03: Ergebnisse je nach Tageszeit verschieden (Meldung Ann-Katrin, ungeloest) | `zlo03/TAGESZEIT_ABHAENGIGKEIT_2026-10-13.md` |
| GIB Dispo-Cockpit, Modul DCP (SAP-Add-on, Rollout P76 geplant Anfang November 2026): was es macht, Ueberschneidung mit dem Cockpit, offene Fragen | `docs/GIB_DispoCockpit_DCP_Zusammenfassung_2026-10-19.docx` |
| GIB in T76: Namensraeume, DCP-Transaktionen und -Rollen; Testuser `UBIG` (T76/200, nur `/GIB/DCP_SUPERVISOR`) | `saptasks/gib_dcp/NOTES.md` |
| SAP PS (Projektsystem): Einfuehrung, Demo-Projekt `DEMO-PS` in T76, Zeit auf Projekt (KB21N/CATS), Transaktionen, Befunde (PS fuer Trafag nicht eingerichtet), Fazit fuer den Chef | `docs/SAP_PS_EINFUEHRUNG_DEMO_2026-10-20.md` |
| SAP PS und Projektmanagement-Werkzeug: Sitzung 29.10. (zwei Ebenen PPP/PS, Schnittstelle Projektstrukturplan, offene Fragen, NTT-Data-Offerte durch Lucas, Testprojekte 133.2 und 103.46, Philips Vorlage Produktentwicklung) | `docs/SITZUNG_SAP_PS_PROJEKTMANAGEMENT_2026-10-29.md` |
| ZLO03: offene MK Top-Down 0 / Bottom-Up 3100 (B63485), Textpositionen, **FIX 12 in `Z_ZLO03_TURBO2`** (T76, `T76K912742`; laut Ingo in P76 importiert, Importliste P76 vom 10.11., Wochen_Todo 9) | `zlo03/MK_B63485_FIX12_2026-10-16.md` |
| ZLO03 FIX 19: Spalten RoHS, REACH, SVHC, PFAS-Gehalt aus Klasse `Z_PACK_REGULATION` (Florian), Befund je Merkmal T76/P76, RoHS-Merkmal `ROHS` seit 21.10. (Nachtrag 22.10.); im selben Auftrag `T76K912742` wie FIX 12 (Importstand siehe Zeile darueber) | `zlo03/FIX19_STOFFCOMPLIANCE_SPALTEN_2026-10-20.md` |
| ZLO03 „defekte Excel“: Excel blockiert Tab-Text unter `.xls` (Gruppenrichtlinie `ExtensionHardening = 2`); FIX 20 Download als `.txt` und Oeffnen mit Excel, Sofortloesung Umbenennen | `zlo03/FIX20_DOWNLOAD_TXT_2026-10-22.md` |
| ZLO03-Systemabgleich und Codefixes | `zlo03/BEFUND_SYSTEMABGLEICH_2026-08-03.md`, `zlo03/ZM_LZCODE20_OPT_fixes.md` |
| **ZLO03 Arbeitskontext und Fix-Tabelle (bis FIX 28), Pflichtlektuere vor ZLO03-Arbeit** (nachgetragen 2026-11-12; FIX 28 am 2026-11-12 13:45) | `zlo03/CLAUDE.md` |
| ZLO03 FIX 22 (Disponent und Warengruppe im Top-Down), FIX 23 (Stuecklisten-Einheit ueber MARM), FIX 24 (Stueckkosten ungerundet, Textpositionen), FIX 26 (Basismenge `STKO-BMENG`), FIX 27 (alte und neue Menge im Excel), FIX 28 (Selbst-Stuecklisten nicht doppelt, `zlo03/FIX28_SELBSTSTUECKLISTE_2026-11-12.md`), Befund Wafer je Chip; Importstaende je Datei und in Wochen_Todo 124, 128, 129, 152 (nachgetragen 2026-11-12) | `zlo03/FIX22_DISPO_MATKL_2026-10-29.md`, `zlo03/FIX23_EINHEIT_STUECKLISTE_2026-10-29.md`, `zlo03/FIX24_RUNDUNG_TEXTPOS_DETAILS_2026-10-29.md`, `zlo03/FIX26_BASISMENGE_2026-11-05.md`, `zlo03/FIX27_ALTE_UND_NEUE_MENGE_2026-11-09.md`, `zlo03/BEFUND_EINHEIT_WAFER_2026-11-05.md` |
| **`QmMeldungSet` (offene Q1-Meldungen fuer den Monthly Review), Auftrag `T76K912837`, laut Nachtrag vom 2026-11-09 15:13 in P76 importiert** (nachgetragen 2026-11-12) | `saptasks/qm_meldungen/NOTES.md` |
| **`CoPaSumSet` (Verkauf AE / Umsatz IST aus CO-PA `CE11000` fuer das Shopfloor-Cockpit), Auftrag `T76K912866`, T76 aktiv, nicht freigegeben (Stand der Notiz 2026-11-10)** (nachgetragen 2026-11-12; *`T76K912866` seit 12.11. in P76; seit 13.11. Filter `Hzdat` in `T76K912906`, offen*) | `saptasks/copa_verkauf/NOTES.md` |
| **Shopfloor Layoutfilter (P76-Befund 13.11.): ZC22-Layout `/ P00 TX` und ZC27-Layout `/NIN`; `ShopRmSet` Filter `Matex`, `ShopAufSet` `Sttxt`/`Arbpl`/`Vornr`/`Avo`; Auftrag `T76K912906` (mit CoPaSumSet Hzdat; *seit 2026-11-16 in P76, Status- und Materialfilter im Cockpit eingeschaltet, Abnahme `P76_ABNAHME_2026-11-16.md`, `docs/SHOPFLOOR_2026-10-07.md` 23; ueberholt: „T76 aktiv, offen“*)** | `saptasks/shopfloor_sap/P76_BEFUND_2026-11-13.md`, `P76_ABNAHME_2026-11-16.md`, `PLAN_LAYOUTFILTER_2026-11-13.md`, `NOTES.md` 10 |
| Rexx-Schnittstelle nach SAP: Befund (T76 gelesen), Idee Tagesjob, Entscheid Rexx Hub; fuehrender Ast ist HR (nachgetragen 2026-11-12) | `saptasks/rexx_schnittstelle/NOTES.md`, Einordnung in `docs/router/hr.md` |
| **Z-Objekte aufraeumen: lesender Report `Z_KOI_ZOBJ_NUTZUNG`** (Einstufung genutzt/indirekt/tot/unklar aus TADIR, ST03N `SWNC_COLLECTOR_GET_AGGREGATES`, CROSS/WBCROSSGT/D010INC, TNAPR, TSTC/AGR_TCODES, TBTCO/TBTCP; SCMON/SUSG in T76 leer), Paket ZPP, ~~**Auftrag `T76K912944`, T76 aktiv, nicht freigegeben** (Stand 2026-11-25)~~ *Stand 2026-11-26: seit 25.11. in P76, erster Lauf P76 26.11. (3'379 Objekte), SCMON und SUSG in P76 seit 26.11. aktiv (bis 30.11.2027), Nachkontrollen Wochen_Todo 175–178* | `saptasks/zobj_aufraeumen/NOTES.md` (Abschnitte 7 bis 9), Quelltext `Z_KOI_ZOBJ_NUTZUNG.abap` |
| **TMVFU Werk 1200: Vorschlag Verfuegbarkeitspruefung Z2/02** (Anfrage Fabio 26.11.; Z2 bewusst eingefuehrt mit `T76K910618`, 1100 im offenen `T76K912186` auf Y2; Customizing fuer P76 in T76/090; OMIG/`TMW00` fuer Dispositionsgruppe) | `saptasks/tmvfu_werk1200/NOTES.md` (Stand 2026-11-26: nur gelesen, wartet auf Fabio) |

## Systeme

| System | Rolle |
| --- | --- |
| `travt762` | Test, SID `T76`, Client 100 — Default fuer SapProbe (ohne Passworteingabe ueber die DPAPI-Ablage, `RunSapProbe.ps1`) |
| `trasp76s`, `travp762` | **Produktion**, SID `P76` — ~~nur bewusst ansteuern~~ *berichtigt 2026-11-12 (bisher stand hier nur `travp762`):* die P76-GUI haengt an `trasp76s` (`SapGuiVerbindungen.vbs`, SAP-Arbeitsweise Abschnitt 6); SapProbe gegen `travp762` bekam am 2026-10-16 „DEALLOCATED“ (`docs/rag/LEARNINGS.md` 2026-10-16). ~~Geltende Regel aus `.claude/agents/sap-t76.md`: P76 nie schreiben, nie Caches leeren, nie Transporte freigeben oder importieren; lesen nur, wenn der Auftrag es ausdruecklich erlaubt~~ *(ueberholt 2026-12-03)*. **Geltende Regel (Entscheid Ingo 2026-12-03, `.claude/agents/sap-t76.md` Abschnitt Grenzen): P76 nur mit Ingos ausdruecklicher Freigabe fuer den einzelnen, genau benannten Schritt, Lesen wie Schreiben, immer in eigener Sitzung an Ingos angemeldeter GUI (`P76Lesen.vbs` / `SapGuiP76Hilfe.vbs`); Transporte gibt nur Ingo frei und importiert sie**; fuer P76 wird kein Passwort gespeichert |

## Fallen in diesem Ast

- **Der CH/AT-Exportreport heisst im System `Z_TRAFAG_DACH_EXPORT`.** Die lokale Datei
  `docs/abap/Z_TRAFAG_SCHWEIZ_EXPORT.abap` und der `REPORT`-Kopf tragen noch den alten
  Namen, der in **keinem** System existiert. Beim Suchen nicht darauf verlassen.
  Betriebsregeln und die Warnung zur Service-URL: `docs/FINANCE_STANDARDKOSTEN.md`
  Abschnitt 8.
- **Keine Tabellen- oder Feldnamen erfinden.** Erst am System pruefen. Dieser Fehlertyp hat
  bei UK-2025 und beim IT-Superlativ zugeschlagen.
- **Numerische Materialnummern:** `ALPHA` war der falsche Konvertierungsbaustein, richtig
  ist Rohwert plus `MATN1`. Siehe `docs/abap/README_LZCODE_WEBSERVICE.md`.
- **Fuer alles Lesende zuerst einen ABAP-Report schreiben, den Ingo ausfuehrt.** Das ist
  mit Abstand der schnellste Weg. GUI-Fernsteuerung nur fuer Schreiboperationen.
  Ganzer Katalog inklusive Aktivierungsfallen:
  `saptasks/SAP_ARBEITSWEISE_UND_WERKZEUGE.md`.
- **Korrigiert am 2026-09-11: ABAP aus Klassen IST lesbar.** Frueher stand hier, der
  ABAP-Editor lasse sich nicht auslesen. Das gilt nur fuer das **GUI-Steuerelement**.
  Ueber RFC geht es sehr wohl, auch fuer Klassen
  (`abap-read ZCL_...==CM001`, Deklarationen `==CU`/`==CO`/`==CI`). Damit ist
  Gegenlesen nach jeder Aenderung moeglich — schreiben ueber die GUI, pruefen ueber RFC.
  Die alte Formulierung hat am 2026-09-10 dazu gefuehrt, dass eine Klassenaenderung
  ungeprueft blieb.
- **Gateway/OData, drei Fallen, die je eine Stunde gekostet haben:**
  `bind_structure( )` legt **keine** Properties an, jede Property will einzeln
  ueber `create_property( )` angelegt sein; `sy-langu` ist in einem OData-Aufruf
  nicht zwangslaeufig Deutsch, sprachabhaengige Texte brauchen einen Rueckfall;
  und **zwei Bedingungen auf demselben Feld** liefert das Gateway gar nicht erst
  als Filteroption aus, der Filter faellt dann lautlos komplett weg. Alle drei
  mit Messung in `saptasks/SAP_ARBEITSWEISE_UND_WERKZEUGE.md` und
  `docs/abap/README_FIN_JOURNAL_ENTITYSET.md`.
- **`JEST`/`I0002` ist kein Freigabenachweis.** Bei abgeschlossenen Auftraegen ist der
  Status inaktiv gesetzt. Verlaesslich ist `AFKO-FTRMI`.
- **`T76` ist ~~eine rund sechs Monate alte Kopie~~ eine Kopie der Produktion mit Daten
  bis etwa April 2026.** *(Die relative Angabe stammt vom 2026-09-11 und ist am 2026-11-12
  durch den Datenstand ersetzt; `saptasks/rexx_schnittstelle/NOTES.md` Kopf.)* Im Jahr 2026 stehen dort nur die
  Perioden 01 bis 04. Wer gegen einen spaeteren Monat misst, misst einen leeren
  Zeitraum und haelt das Ergebnis fuer einen Erfolg.
- Werkzeuge und ihre Grenzen: `docs/router/plattform.md`, Abschnitt Live-Werkzeuge.

## Querverweise in Nachbaraeste

- Was die App aus den SAP-Daten macht: `docs/router/finance.md`
- Produktgruppen im Einkauf: `docs/router/einkauf.md`
