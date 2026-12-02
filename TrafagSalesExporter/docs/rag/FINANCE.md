# RAG Finance

Stand: 2026-12-02 (Mapping DE/UK 664 und Belegbruecken 83 importiert, TRES-Alias im Import deployed `9cc0bd12`, Export 01.12. nachgemessen, Entscheid 1 = 0,86 Mio. CHF); davor 2026-11-24 12:45 (Supplier Origin behoben `6503c1d` deployed 12:35; DE-Vorpruefung Faktor 8: 568 sicher; Import-Datei DE/UK 664 Zeilen bereit, nicht importiert); davor 2026-11-24 nachmittags (offene Punkte per P76/B1 geklaert, Code 9 berichtigt, Supplier-Origin-Fehler gefunden, PDF nachgefuehrt); davor 2026-11-24 (PDF fuer Andreas: Lieferantenzuordnung, Mapping und Issue Topic seit 13.11., Stand je Land, sechs offene Fragen; `docs/finance_andreas/`, nur aus der Doku, keine neue Messung, Zahlen Exporte 18./20.11.); davor 2026-11-20 13:25 (Stufe 2 deployed 13:23 `26d23a9`: Mapping auf Artikelnummer TR IT, Topic 3 bei TR IT/TR IN, Spalte Supplier Origin; Export 20.11. geprueft, Entscheid 1 = 0,84 Mio. CHF; Plan `docs/FINANCE_PLAN_MAPPING_STUFE2_2026-11-20.md`); davor 2026-11-19 14:24 (Mapping: Regeltreffer wirken erst bestaetigt, neue Regel DE Typencode/Sachnummer, `854e4c6`, nicht deployed); davor 2026-11-19 14:15 (Status offen und TRCH/TRAT ausgenommen deployed 19.11. 14:10 als `47e3e98`); davor 2026-11-19 13:50 (Finance Issue Topic, Mapping, Indien-Regel, use 0 deployed `b2a0152`); davor 2026-11-19 14:01 (TRCH/TRAT aus dem Mapping ausgenommen, `5fece84`); davor 2026-11-19 13:57 (Mapping: Status offen fuer alle Artikel mit Mapping-Bedarf, Befund TRAT); davor 2026-11-19 13:29 (use 0 rechnet mit Kosten 0, Materialtext aus MAKTSet); davor 2026-11-19 13:16 (Issue Topic, Mapping-Tabelle und Indien-Schluesselregel gebaut im Zweig `finance-mapping-1911`, nicht deployed, *ueberholt: deployed 19.11. 14:10 als `47e3e98`*); davor 2026-11-18 18:05 (Plan Mapping/Issue Topic nach der Besprechung mit Andreas, nichts gebaut); davor 2026-11-18 10:48 (Ampel Lieferant/Herstellkosten aus Sales_All 18.11.); davor 2026-11-16 (Sales_All mit Blatt `Lieferantenzuordnung`, `2da2682`); davor 2026-11-13 (Lieferantenzuordnung nachgemessen, Sales_All mit Supplier Type / Delivering Entity, `df48301`); davor 2026-11-12 (Doku-Pruefung: Kursprofil Budgetkurs, Spanien-Ausnahme der Jahresabgrenzung, Journal-Faelligkeitsdatum, Italien-Doppelzeilen, Indien-Quelle, offene Fachpunkte `ISS-007.4`, `ISS-032` und Spanien-Lieferant `ISS-003.3` ergaenzt); davor 2026-10-29 nur Deploystand der Journal-Ausgleichsfelder und A1 (`ISS-018.1`) als erledigt markiert; 2026-10-22 nur Archivverweise `docs/archiv/`; fachlich 2026-09-29 (Tab-Abgleich und Italien-Doppelzeilen ISS-021, Konsistenzbefunde ISS-018, TR IT Moving Average und Referenzkost nachgefuehrt; Management-Cockpit-Tempo vom 2026-09-28; uebriger Kurzstand vom 2026-09-10)

Live-Abgleich vom Juli fuer UK-2025, Supplier-Felder und
`GroupStandardCosts`: `docs/AKTUELLER_LIVEDATEN_STAND_2026-07-31.md`.
Das ist eine **historische Messreferenz vom Juli 2026**, kein Vorrang fuer heute: sie
kennt zum Beispiel nur Schweizer Konzernkosten. Vorrang hat nach `router.md` Regel 1 immer der
juengste direkt gepruefte Beleg zum jeweiligen Thema.

**Umsetzung 2026-11-19 (Zweig `finance-mapping-1911`, `75b320d`/`12efb44`, NICHT deployed, Merge nach dem Einkauf-Deploy; *ueberholt: deployed 19.11. 13:41 als `b2a0152`, Nachtrag Status offen und TRCH/TRAT deployed 19.11. 14:10 als `47e3e98`*):** Spalte „Issue Topic“ (Matrix Ingo 1 bis 7 woertlich; vorlaeufig 8 Indien LRD, 9 unklar, 10 intern ohne Kostenquelle, 7 auch extern ohne lokale Kosten) und „Mapping“ am Ende von Sales/Finance Details, Gruppierung im Blatt Lieferantenzuordnung. Rechnet nur `GroupMarginCalculator`; Kosten, Cost Source und Margin Status unveraendert. „use 0“ = mit Kosten 0 rechnen (Entscheid Ingo 19.11.): „Standardpreis fehlt“ ist nicht mehr offen, Marge = Umsatz. Indien-Schluesselregel (AP1) aendert Kosten bewusst (IT rund 401, UK 70, US 2 Zeilen). Mapping-Tabelle `MaterialMappings`, Seite `/finance-cockpit/mapping`, `Mapping_*.xlsx` neben Sales_All; Text wirkt nur bestaetigt, Regel sofort. Materialtext Trafag AG kommt im Vorschlagslauf aus `MAKTSet` (Deutsch), ohne SAP-Aenderung; live erst nach dem Deploy geprueft. Seit `06dd7f0` (2026-11-19 13:57, nicht deployed): Status „offen“ fuer jeden Artikel mit Mapping-Bedarf ohne Vorschlag (Excel und Seite); TRCH und TRAT sind seit dem Entscheid Ingo 2026-11-19 ganz aus dem Mapping ausgenommen (keine Vorschlaege, offenen Zeilen oder Regeltreffer, Zeilen wirken nie; `5fece84`, nicht deployed); Issue Topic bleibt. Detail Plan-Datei Abschnitt 0.

**Mapping-Regeln seit 2026-11-19 14:24 (`854e4c6`, nicht deployed):** Auch Regeltreffer wirken erst bestaetigt (Fehltreffer hinter „ersetzt“); Nummern hinter ersetzt/alt/Kunden-Artikelnummer zaehlen nicht; neue Regel TRDE Typencode/Sachnummer (Nummer nach dem letzten Schraegstrich, im Werkstamm 1100). Die I-Praefix-Regel TRIT wirkt weiter sofort.

**Plan 2026-11-18 (Besprechung Ingo/Andreas 14:37, nichts gebaut):** `docs/FINANCE_PLAN_MAPPING_ISSUE_TOPIC_2026-11-18.md`. Kernpunkte: Die besprochene Kostenkette
(letzter Lieferant, ein Schritt, ohne Lieferant Werkstamm Trafag AG, sonst lokale Kosten) ist der produktive Stand; neu waeren
die Spalte „Issue Topic“ in Sales_All (warum die Kette nicht bis zu den Konzernkosten kam) und eine Mapping-Tabelle lokale
Artikelnummer auf Gruppennummer, die nur `GroupMaterialNumber` fuellt. Zugesagt an Andreas: zwei Excel (Sales_All mit Issue
Topic, Mapping als Tabelle). Elf Entscheide offen (E1 bis E11), darunter E2: ist „Entscheid 1“ damit fuer den Werkstamm
entschieden (schriftliche Bestaetigung fehlt).

Formeln/Mechanik: `docs/rag/FINANCE_FORMELN.md`. Historische Messungen und
ersetzte Zwischenstaende stehen in den Detaildokumenten und in
`docs/archiv/` (aelter als 2026-07-30 nur noch in Git, `docs/archiv/README.md`).

## Kurzstand

- **2026-12-02 (Nachfrage Andreas im Teams 10:04):** Mapping produktiv bestaetigt (Pruefer `koi`): DE/UK 664 Zeilen (10:17),
  Belegbruecken TRDE 1, TRUK/TRUS 3 auf TR IT, TRES 79 auf TR IT (10:26). Der TRES-Import war vorher ganz abgelehnt worden
  (`Sites` fuehrt `TRSE`); Alias im Import, **deployed 10:23 `9cc0bd12`**. TR-IT-Zuordnungen wirken nur bei Zeilen mit Lieferant
  TR IT, Spanien also erst mit Santis Lieferanten. Export 01.12.: Supplier Origin zeigt Wareneingang (FR 2'362, US 1'154,
  IT 540) und IT-Liste (40); Entscheid 1 = 6'040 Zeilen, 0,86 Mio. CHF *(ueberholt durch den Export 02.12. 10:32 mit Mapping:
  **7'753 Zeilen, 2,20 Mio. CHF**, DE 1,35, ES 0,57, US 0,29; Gruppenmarge TRDE 2,55 -> 3,85 Mio. CHF, TRUK +0,13)*. Neue Spalten
  ueberall gefuellt bzw. nur fachlich leer. Mail an Andreas als .eml in Downloads (Versand Ingo). Detail `docs/FINANCE_SUPPLIER.md` 15.
- **2026-11-24 12:45:** (a) **Supplier Origin behoben:** `SupplierSource` als letzte Spalte in der Audit-CSV (`ExportAuditCsvService`, Code `6503c1d`, Zweig `supplier-origin-2411` ab `95c5ad5`), Tests 1'842/1'842, **deployed 12:35** ohne Wochensicherung; sichtbar ab dem naechsten Exportlauf je Land (alte CSV lesen sich leer = „Source field“). (b) **DE-Vorpruefung mit Faktor 0,3 bis 8** (Entscheid Ingo): 568 sicher (1'673 Zeilen, 4,83 Mio. EUR), 73 pruefen, 91 wohl falsch; Excel in Downloads ueberschrieben. (c) **Import-Datei** `Downloads\Mapping_Import_DE_UK_sicher_2026-11-24.xlsx`: 664 Zeilen (TRDE 568, TRUK 96), Status „bestaetigt“, Gegenprobe gegen die Importregeln 0 Fehler; **nicht importiert** *(ueberholt: importiert 02.12. 10:17)*. Ein Import mit diesem Status bestaetigt sofort und traegt den Importierenden als Pruefer ein; Wirkung ab dem naechsten Export. Rueckgaengig: Status „abgelehnt“. PDF Andreas nachgefuehrt.
- **Befunde 24.11. (P76 und B1 nur gelesen, Export 23.11., `saptasks/finance_offene_punkte/NOTES.md`):** (1) Code 9 „unklar“ = Zeile ohne Artikel und ohne Lieferant (`GroupMarginSupplierClassifier`), nicht „widersprechende Felder“; die 131 Zeilen (FR 12, US 77, IT 6, IN 36) sind Dienstleistungsbelege (US-Zollzuschlag, Fracht, Gewaehrleistungsgutschriften, IT-Personalverleih); ohne sie 16 statt 11 von 18 Gruppen mit Marge. (2) **Supplier Origin zeigt „Last goods receipt“/„IT override list“ nie**: der Export nimmt je Land die Audit-CSV (`CentralSalesDataProvider`, neuer als DB), die `SupplierSource` nicht fuehrt (`ExportAuditCsvService`); Zuordnung stimmt, nur die Herkunftsangabe fehlt; Korrektur wartet auf Go Ingo. (3) Italien: alle 510 Zeilen der 162 Artikel haben jetzt Lieferant aus Wareneingang, Rest 6 Hausnummern 0 EUR. (4) H7: PEINH wird richtig angewendet (alle 74'169 Zeilen); 245 Zeilen EN10204-Pruefzeugnisse mit STPRS 0,01, Frage an Andreas. (5) UK Code 2: 99 Artikel per MARA-ZZTYP eindeutig (549 Zeilen, 427'670 GBP). (6) DE-Vorschlaege gegen P76: 186 sicher (3,57 Mio. EUR), 455 pruefen, 91 wohl falsch; `Downloads\Mapping_DE_Vorpruefung_P76_2026-11-24.xlsx`. (7) Indien Code 8: 5 Artikel (nicht 6), Kandidaten C16421/C14917/F90162. Entscheid 1 am 23.11.: 5'933 Zeilen, 0,845 Mio. CHF. PDF Andreas nachgefuehrt (6 Seiten).
- **AMPEL LIEFERANT UND HERSTELLKOSTEN 2026-11-18 10:48** (Sales_All 18.11., erster Export nach dem Deploy `8d15d48`): Lieferant
  gefuellt FR 2'437 von 2'846, US 1'129 von 1'790, IT 20'214 von 20'220, IN 1'380 von 8'453; DE und ES 0 (Rohail, Santi).
  Herstellkosten: CH/AT/US gruen, DE rot (99,7 % lokal), ES/FR/IT/UK/IN gelb; UK 1'586 interne Zeilen ohne Konzernkosten.
  Entscheide 1 und 2 bei Andreas (Termin 18.11. 13:00); Entscheid 1 betrifft nach dem Deploy noch ES 5'163, US 495, DE 139 Zeilen
  und rund 0,85 Mio. CHF Gruppenmarge (vorher 2,5 Mio.; am Export 20.11. nachgemessen: 5888 Zeilen, 0,84 Mio. CHF; die 2,5 Mio. galten vor dem Lieferanten aus dem Wareneingang). UK-Ursache: keine Schweizer Sachnummer, 295 UK-eigene Artikel. Detail: `docs/FINANCE_SUPPLIER.md` 12/12a, `docs/FINANCE_STANDARDKOSTEN.md` 13/13a.
- **LIEFERANTENZUORDNUNG, MAIL ANDREAS 2026-11-13:** Nachmessung ab 2025 (Stand 12.11.): Lieferantenfelder CH/AT/DE/ES 0 %,
  FR 4,5 %, IN 11,4 % (Sales Type auf 7'892 von 8'380 Zeilen), IT 97,6 % der Zeilen und 92,9 % des Umsatzes, UK 100 %, US 0,3 %.
  **Italien hat wieder 499 Zeilen (1,07 Mio. EUR) ohne Lieferant**, 162 Artikel, 86 % davon bei den sechs bis 29.09.
  ausgeschlossenen Kunden (`ISS-003.6`). UK: TR09 mit zwei Namen ist eine einzelne Zeile, ohne Wirkung (`ISS-003.7`).
  TR DE: seit 09/2026 751 Zeilen nur mit `ALPHAPLAN-ID` (`ISS-016` wieder offen). Produktiv eingestellt ist
  `SupplierFallbackMode = ChPlantMaster` (bewusst Standard seit 27.08.; Andreas' Variante „kein Lieferant = lokale Standardkosten“
  ist als Schalter waehlbar, sein Entscheid dazu steht aus).
  **Sales_All zeigt seit dem Deploy 13.11. 10:31 (`df48301`) die wirksame Zuordnung:** Blatt Sales Spalten 55 bis 57
  (`Supplier Type`, `Delivering Entity`, `Cost Source`), Finance Details 43 und 44. *(Ueberholt: der erste Export ist am 13.11.
  12:12 geprueft, alles richtig.)* **Seit 16.11. (`2da2682`) dazu das Blatt `Lieferantenzuordnung`:** wirksame Zuordnung je
  Gesellschaft (Supplier Type, Delivering Entity, Cost Source) mit Zeilenzahl, Anteil und Net Sales Actual gesamt und je Monat,
  weil Andreas nach den rohen Lieferantenfeldern pivotiert und CH dort leer ist (CH wirksam 100 % Intern / TR AG).
  Vier Mailentwuerfe in Ingos Downloads. Detail: `docs/FINANCE_SUPPLIER.md` Abschnitt 9.
- **TEMPO MANAGEMENT-COCKPIT 2026-09-28:** Das Oeffnen dauerte lokal 41 s, auf dem Server Minuten.
  Ursache laut Profil: `CurrencyExchangeRateService.ResolveRate` fragte je Aufruf die DB ab, fuer
  jede der rund 110'000 Verkaufszeilen mehrfach (92 % der Finanzauswertung), dazu wurden die
  Audit-CSVs bei jedem Oeffnen neu eingelesen. Jetzt Kurse im Speicher (Schreiber melden
  Aenderungen ueber `NotifyRatesChanged`) und Datensaetze gecacht, solange sich die Quelle nicht
  aendert: lokal 3,7 s. Commit `5a26596`. Details `docs/PLATTFORM_TEMPO_2026-09-28.md` Abschnitt 6.
- MARKTSEGMENTE, AUTOMATIK GEMESSEN 2026-09-10: Die Segmentzuweisung laeuft **fuer Deutschland
  bereits automatisch**, fuer die anderen acht Standorte nicht, und der Unterschied liegt am
  Quellsystem, nicht am Programm. Von 196 Zuordnungen sind 25 bestaetigt, davon **24 aus TRDE**
  mit Quelle `Alphaplan Kundenstamm / Branche`; die uebrigen 171 sind weiter
  Namensabgleich-Vorschlaege aus der Marktumfrage. Fuellgrad `CustomerIndustry`: TRDE 7'433 von
  7'622 Zeilen und 543 Kunden, TRFR 221/20, TRIN 21/6, TRIT 10/2, TRSE/TRUK/TRUS/ZSCHWEIZ **0**.
  ZSCHWEIZ ist mit 52'276 Zeilen der groesste Standort und hat kein Branchenfeld.
  **Fund:** die 543 deutschen Kunden verteilen sich auf 38 Branchenwerte und decken
  6'887'039 von 7'033'623 EUR DE-Umsatz ab (97,9 Prozent); genutzt werden bisher nur die 24 mit
  `00 Bahn`. In `CustomerMarketSegments` existiert ueberhaupt nur ein Segmentwert, `Railway`.
  **Naechster Schritt ist kein Code, sondern ein fachlicher Entscheid** Branche auf Segment,
  rund 38 Zeilen, beim Vertrieb beziehungsweise Andreas. Damit ist auch die Vorfrage aus
  ISS-014 beantwortet: das Segment haengt am KUNDEN, Schluessel ist Kundennummer plus
  gepflegte Branche. Vollstaendige Liste und zwei Datenmaengel im Kundenstamm (Nummer `52`
  doppelt belegt, zwei Werte mit Komma am Ende) in
  `docs/MARKTSEGMENTE_RAILWAY_2026-08-13.md` Abschnitt 18.
- BAHNMARKT DE, SCHLUESSEL GELOEST 2026-09-09 12:51: Rohail Munir hat
  `Rechnungen_20260909.xlsx` geliefert, 60'539 Rechnungen mit `Rech.-Nr.` und der
  **fachlichen** `Adressnr._R`. Die interne `RechnungsAdressenID` wird als Bruecke nicht
  mehr gebraucht. Geprueft: deckt 7'531 der 7'615 DE-Zeilen, stimmt in 4'455 Faellen mit
  dem bisherigen Belegnachweis ueberein, unabhaengig gegen `docs/2025_DataExport_DE.xlsx`
  mit 99,66 Prozent bestaetigt, alle 358 neuen Nummern im Kundenstamm auffindbar.
  `Bahnmarkt_DE_Kundenzuordnung_2026-09-09.xlsx` ist darauf neu gebaut: 7'592 von 7'622
  Zeilen zugeordnet, 30 offen, 24 Bahnkunden, 657 Bahnzeilen. Deutscher Bahnumsatz
  erstmals belegbar: 2025 rund 578'636 EUR, 2026 bis 09.09. rund 432'237 EUR.
  **Produktiv nachgezogen am 2026-09-09 um 14:37**: 3'043 Zeilen in einer Transaktion,
  fachliche Nummern von 4'549 auf 7'592, Segmente von 19 auf 24, `quick_check` `ok`,
  Zeilenzahl und `SalesPriceValue` mit `7'033'623.00` unveraendert. CSV und Sales-Excel im
  Serverordner `output` und auf SharePoint ersetzt und zurueckgelesen; in der CSV null
  Zellen ausserhalb der vier Kundenspalten, in der Excel null fremde Zellen und null
  Formeln veraendert. Vier Routen HTTPS `200`. Sicherung
  `trafag_exporter.db.before-de-customer-backfill-20260909-143601.bak`.
  **Offen bleiben 30 Gutschriftenzeilen** ohne fachliche Nummer, weil Rohails Datei keine
  Gutschriften enthaelt, sowie die 40 Zeilen der drei Doppelnummern Sonepar, EMS und
  Magnetic Sense, die der Nachzug bewusst nicht angefasst hat. Rohails Branchenspalte ist
  unbrauchbar; die Branche kommt aus dem Kundenstamm. Detail:
  `docs/BAHNMARKT_DE_ANBINDUNG_2026-09-08.md` Abschnitt 9.
- BAHNMARKT DE, ERSTER NACHZUG 2026-09-09 07:20, **durch den Nachzug um 14:37 ueberholt**:
  Von 7'615 deutschen Verkaufszeilen wurden
  4'549 ueber die Kombination aus Rechnungsnummer und interner Alphaplan-Adress-ID
  einer fachlichen Kundennummer, Name, Land und Branche zugeordnet. 19 DE-Kunden mit
  einer reinen Bahnbranche sind als `Railway` bestaetigt; bestaetigte Gegenentscheide
  bleiben erhalten. Mischbranchen werden nicht automatisch bestaetigt. 3'066 Zeilen
  bleiben als `ALPHAPLAN-ID:<ID>` sichtbar offen: 2'427 historisch ableitbare Kandidaten,
  624 ohne Kandidat und 15 Konfliktzeilen. Finanzwerte, Mengen und Lieferantenschluessel
  sind unveraendert. Dashboard-CSV und Sales-Excel sind auf Server und SharePoint
  verifiziert. Weitergabedateien: `docs/daten/Bahnmarkt_Rohail_2026-09-09.xlsx` und
  `Bahnmarkt_DE_Kundenzuordnung_2026-09-09.xlsx`. Detail und Grenzen:
  `docs/BAHNMARKT_DE_ANBINDUNG_2026-09-08.md`, Abschnitt 8.
- JOURNAL-FELDER, 2026-09-08: `JDT1.DueDate` live in FR/IT/US/IN vollstaendig belegt
  (469'661 Zeilen ab 2025), durch Modell/Schema/Reader/Finance_All implementiert und
  **am 2026-09-08 um 14:02 produktiv deployed** (Commit `646a998`, 675/675 Tests gruen).
  Gefuellt ist das Feld erst nach einem erneuten Ladelauf je Gesellschaft; der
  SAP-Gateway-Leser fuer CH/AT ist nicht mit angepasst. *(Ueberholt, nachgefuehrt 2026-11-12: Die vier
  B1-Gesellschaften sind nach dem Deploy neu geladen; fuer CH/AT liest der Leser des neuen `FinanzJournalSet` das
  Nettofaelligkeitsdatum `Faedt`. Offen ist der Journal-Ladelauf CH/AT, `ISS-006`;
  `docs/FINANCE_JOURNAL_KONSOLIDIERUNG_ANDREAS_2026-09-08.md` Abschnitt 2.)* `ProfitCode` und `OcrCode2-5` sind in allen
  vier Quellen leer, Dimension 2-5 inaktiv. Konzernkonto wartet auf Andreas' Mapping.
  Neues Exportblatt `Feldstatus` weist die tatsaechliche Belegung aus. Detail:
  `docs/FINANCE_JOURNAL.md`.
- AUSGLEICHSFELDER, 2026-09-09 (ISS-006.1): fuenf Felder je Buchungszeile eingebaut und in
  `Finance_All` ausgewiesen — `ClearingDate` (`JDT1.MthDate`), `ReconciliationDate`
  (juengstes `OITR.ReconDate`), `ClearingReference`, `ClearingCount` und
  `IsClearingCancelled`. Live gemessen ab 2025: FR 5'680 von 20'198, IT 64'677 von
  162'833, US 9'902 von 21'816 Zeilen mit Ausgleichsdatum. Indien ist ungemessen: der
  Standort war am 2026-09-09 auch mit VPN weder per Ping noch per TCP erreichbar, waehrend
  FR/IT/US ueber dieselbe Verbindung antworteten.
  **Zwei Fallen, die die Umsetzung bestimmt haben:** `JDT1.IntrnMatch` ist in FR/IT/US
  durchgehend `0`/`-1` und als Bruecke unbrauchbar, verknuepft wird ueber
  `ITR1.TransId`/`TransRowId`; und eine Zeile kann mehrfach ausgeglichen sein (FR 56,
  IT 559, US 324, bis zu neun Vorgaenge), weshalb vor dem Join aggregiert wird — ein
  direkter `JOIN` haette den Journalsaldo verfaelscht. Dritter Befund: `ReconNum` wird
  nicht in Datumsreihenfolge vergeben, die hoechste Nummer gehoert bei FR 374 von 1'412
  mehrfach ausgeglichenen Zeilen nicht zum juengsten Ausgleich; die Unterabfrage laeuft
  deshalb zweistufig. Die zweistufige Fassung ist live gegengezaehlt: `basis = produktiv`
  bei FR 20'198, IT 162'843, US 21'816, abgeleitete Zahlen unveraendert. Werkzeug
  `.tmp_tools/JournalClearingProbe0909`; nach jeder Aenderung an der Ausgleichs-Query
  erneut laufen lassen, weil die Unit-Tests nur Teilzeichen pruefen und einen
  HANA-Syntaxfehler nicht fangen — genau der ist beim ersten Versuch aufgetreten.
  Bewusst **nicht** eingebaut: ein
  abgeleitetes `date paid` und die Zahlungsbelege `ORCT`/`OVPM`; welche der vier
  Bedeutungen fuehrend wird, entscheidet Andreas. Gefuellt sind die Spalten erst nach
  einem erneuten Ladelauf je Gesellschaft. **Nicht deployed.** *(Ueberholt am 2026-10-29: produktiv
  seit 2026-09-10 08:53, `9ffe7af`/`8905e5d`/`8208c62`, siehe `docs/archiv/DEPLOYMENT_KURZSTAND_ARCHIV_bis_2026-10-12.md`.)* Detail:
  `docs/FINANCE_JOURNAL.md`, Abschnitt „Ausgleichsfelder".
- ES BUCHUNGSDATUM, STAND 2026-09-02: das Feld ist eingebaut, live geprueft und die
  Fachfrage ist entschieden. Die spanische Export-SQL selektiert
  `FacturasTB.FechaAsiento` als `PostingDate` und `FacturasTB.Asiento` als
  `PostingDocument`, per `OUTER APPLY` mit `TOP 1` statt `JOIN` (70 von 3'642
  Rechnungsschluesseln haben mehrere Buchungszeilen, ein `JOIN` haette den
  spanischen Umsatz vervielfacht). Der Schluessel
  `CodigoEmpresa`/`Ejercicio`/`Serie`/`Factura` ist am 2026-08-17 auf dem spanischen
  Server live bestaetigt, 53 von 53 Treffern auf einem gebuchten Fenster.
  **Fachentscheid Andreas vom 2026-08-26: mit Buchungsdatum ist das RECHNUNGSDATUM
  gemeint.** Umgesetzt als Regel `UseInvoiceDate` mit `ScopeKey = ES`, produktiv
  deployed am 2026-08-26 15:26 (Commit `91830c2`). Die Umstellung war
  wirkungsneutral: ueber `100'558` Zeilen wechselt keine einzige das Jahr.
  Fuellgrad selbst gemessen am 2026-09-02 gegen `Sales_All_2026-09-01.xlsx`:
  `PostingDate` `1'523/7'071` (21,5 %), `InvoiceDate` `6'838/7'071` (96,7 %).
  ~~OFFEN ist nur noch, dass Santi Gomez die 7-Tage- gegen die 35-Tage-Version des
  Exportskripts tauscht~~ (ueberholt: am 2026-09-02 entschieden, die 7-Tage-Version bleibt;
  seit Mitte Juli kommen aber gar keine neuen Spanien-Zeilen an, `ISS-020`); die absolute Zahl `1'523` steht seit dem 2026-08-26
  unveraendert, es kommen also derzeit keine neuen Buchungsdaten nach. *(Ueberholt am 2026-10-29: `ISS-020` ist seit dem
  2026-09-29 erledigt, Spanien liefert wieder, Zeilen bis 28.09. im Sales_All; Wochen_Todo 49, Issue-Log.)* Details:
  `docs/FINANCE_ES_BUCHUNGSDATUM_2026-08-03.md` Abschnitte 8 bis 12.
- UK 2025 ABGENOMMEN 2026-08-11: `3'529'861.80 GBP` = 99.7 % des Finance-Solls
  `3'538'972`, Marge +33.8 % statt −502.7 %, `1'867` Zeilen. Der bis dahin
  gefuehrte Wert `394'439` war ein Stueckpreis-statt-Zeilenwert-Fehler aus dem
  Backfill vom 2026-07-28. Nachweis:
  `docs/FINANCE_UK2025_WERTFEHLER_2026-08-10.md` Abschnitt „Abnahme 2026-08-11".
- LIVE-PRUEFUNG 2026-07-31: TRUK enthaelt 1'867 Zeilen fuer 2025 und 1'090
  fuer 2026; UK ist in allen drei Supplier-Feldern vollstaendig. Insgesamt
  sind 77'466 von 95'396 Verkaufszeilen in allen drei Supplier-Feldern leer.
  `GroupStandardCosts` enthaelt 63'506 Werte fuer Bewertungskreis 1100/CHF.
  Details: `docs/AKTUELLER_LIVEDATEN_STAND_2026-07-31.md`.
- B1-Upgrade: Go-live ueber alle Tochtergesellschaften ist fuer 2026-08-03
  angekuendigt. Danach Importlaeufe FR/IT/US/IN, `StandardCost`-Fuellgrad und
  `EvalSystem` erneut pruefen; Details in
  `docs/FINANCE_STANDARDKOSTEN.md`.
- Konzernkosten stehen fuer genau drei Gesellschaften: TR AG aus MBEW-STPRS (Kreis
  1100, CHF), TR IT und TR IN aus dem je Material juengsten positiven B1-Belegwert
  `INV1/RIN1.StockPrice` (EUR bzw. INR). Produktiv seit 2026-08-25 15:21 und um 16:15
  nachgemessen: 6'119 Zeilen ueber 1'242 Materialien fuer TR IN, 112 Zeilen ueber 40
  Materialien fuer TR IT; 6'231 Zeilen sind von `Interner Standardpreis` gewechselt.
  A2/A3-Kostenbasis faellt um rund 26 %, Indiens eigene Kostenbasis steigt 2025 um
  10.5 %. Die zuvor `32` maskierten Fremdwaehrungszeilen werden seit dem Deploy vom
  27.08.2026 mit Tageskurs umgerechnet. Detail: `docs/FINANCE_STANDARDKOSTEN.md`.
- TR IT: Fuer den ersten Schritt ist `INV1.StockPrice` als Kostenbasis
  freigegeben. **Moving Average (`ISS-007.1`): Stand 2026-09-29 laut Paolas SAP-Beratern
  am bestehenden Artikel umstellbar, aber nur mit Bestand null, abgeschlossenen Belegen,
  Betriebsunterbruch und Inventur.** Die fruehere Aussage vom 2026-09-04 (unabhaengig vom
  Bestand nicht aenderbar, nur Neucodierung ueber 31'600 Artikel) ist ueberholt. Andreas hat
  die Umstellung am 2026-09-09 zurueckgestellt, erneute Betrachtung 2027. **Kein
  Reporting-Blocker**, weil `INV1.StockPrice` auf Belegebene davon unabhaengig ist.
  **Referenzkost (`ISS-007.2`)** aus `OITM.StockValue / OITM.OnHand` ist am 2026-09-09
  gemessen und abgestimmt; Italien baut sie laut Mail vom 2026-09-29 mit seinen Beratern
  nach; Ingos Rueckmeldung an Paola ist am 2026-09-29 versendet, offen ist ihre Antwort zum
  bilanziellen Bestandswert. Details:
  `docs/FINANCE_IT_BEWERTUNGSMETHODE_PAOLA_2026-09-04.md`,
  `docs/FINANCE_IT_REFERENZKOSTEN_2026-09-09.md`.
- **Kostenkaskade entschieden am 2026-09-09:** externer Lieferant heisst lokaler
  Standardpreis, interner Lieferant heisst Kosten der **ersten** liefernden
  Konzerngesellschaft und dann Schnitt, ohne Kettenaufloesung. Intern sind nur TR AG,
  TR IN und TR IT. Das ist der heutige Standard im Code, also kein Umbau. Damit ist die
  Frage nach dem Schweizer `STPRS` unabhaengig von der liefernden Gesellschaft mit nein
  beantwortet. Akzeptierte Ungenauigkeit: Thermostate Italien aus Indien laufen ueber
  Preisliste minus 30 Prozent, rund 200-300k Gruppenumsatz, von Andreas bewusst in Kauf
  genommen. Eine zweite Stufe ist zurueckgestellt, nicht verworfen. Details:
  `docs/FINANCE_STANDARDKOSTEN_SCHNITT_ANDREAS_2026-09-09.md`.
- **Entscheid vom 2026-09-09:** Andreas gibt der Umstellung auf Moving Average keine
  Prioritaet, erneute Betrachtung im naechsten Jahr; Rueckmeldung an Paola am 2026-09-29 versendet.
  Stattdessen fragt er nach einer Referenzkost je Artikel aus Bestandswert geteilt durch
  Bestandsmenge. Der Teil "letzter Wert fuer Artikel ohne Bestand" ist mit
  `INV1.StockPrice` bereits produktiv; die Bestandskennzahl ist neu, der Artikelstamm als
  Quelle gemessen ausgeschlossen. **Am 09.09. gemessen und beantwortet: ja, beide Werte
  liegen auf Artikelebene vor.** `OITM.StockValue` und `OITM.OnHand` sind gepflegt (1'077
  Artikel, 987'909.28 EUR, 62'601 Stueck) und stimmen auf den Cent mit dem kumulierten
  Bestandsjournal, 0 Mengenabweichungen bei 9'323 Artikeln. `OITW.StockValue` ist dagegen
  durchgaengig null und `OBTN.CostTotal` ist NICHT der offene Bestandswert. Der Haken ist die
  Abdeckung: nur 568 von 2'216 der 2026 verkauften Materialien tragen Bestand, also 28.9 %
  des Umsatzes, und wo beide Werte existieren ist der Median des Verhaeltnisses zum Belegwert
  genau 1.00. Empfehlung deshalb: Belegwert bleibt fuehrend, Bestandskennzahl als monatliche
  Plausibilisierung. Sie traegt bei Trafag-Sachnummern die
  Intercompany-Ladung und gehoert deshalb an die Stelle der lokalen Standardkosten, nicht
  an die der Konzern-Herstellkosten. Details:
  `docs/FINANCE_IT_REFERENZKOSTEN_2026-09-09.md`.
- **Produktiv seit 2026-08-31 09:47:** Finance kann fuer
  IT/IN zwischen juengstem positivem B1-`StockPrice` (Default) und Durchschnitt aller positiven
  Werte des naechsten Standortimports waehlen. Fuer CHF kann zwischen Tageskurs (Default) und
  Jahresendkurs je Finance-Jahr umgeschaltet werden. Das CHF-Profil gilt einheitlich fuer
  Cockpit, Finance-Pivot, Pruefbuch, Nachweis-Excel und `Sales_All`. Produktiv nachgemessen:
  beide Spalten stehen auf dem bisherigen Verhalten, `LatestPositive` und `CurrentDailyRate`.
  *(Ueberholt 2026-10-07 fuer das CHF-Profil: Standard ist seither `BudgetRate`, also der Budgetkurs je
  Finance-Jahr; Tageskurs und Jahresendkurs sind die Alternativen. Entscheid Ingo vom 2026-10-07,
  `docs/rag/FINANCE_FORMELN.md` Abschnitt 3, `ISS-018.1`.)*
  Release-Tests `644/644` gruen. Die Hilfetexte in den Einstellungen nennen seit diesem Deploy
  auch die Abhaengigkeiten, also Vorrangkette, Wirkzeitpunkt und Grenzen. Detail:
  `docs/FINANCE_STANDARDKOSTEN.md`, Abschnitt 7c.
- Fuehrende fachliche Sicht ist `Finance Summary`; `Management Analyse` bleibt
  Diagnose-/Plausibilitaetssicht.

## Wichtige Regeln

- Hauswaehrung des Landessystems ist fuehrend.
- Wertbasis ist Nettofakturawert pro Position.
- Jahresabgrenzung ueber `PostingDate`, Fallback `InvoiceDate`, danach `ExtractionDate`.
  Ausnahme Spanien: Rechnungsdatum zuerst (Regel `UseInvoiceDate` mit `ScopeKey = ES`, Fachentscheid
  Andreas vom 2026-08-26, `ISS-004.2`; ergaenzt 2026-11-12).
- Gutschriften/Storno laufen als negative Beleg-/Positionszeilen.
- Budget-CHF ist Kontroll-/Reporting-Kandidat, nicht Standardabgleich.
- Gruppenmarge ist bis zur Fachfreigabe nur Pruefsicht, nicht fuehrender Finance-Abschlusswert.
- `DocumentRate` aus dem ERP ist ein gespeichertes Quellfeld; die App-Kurstabelle wird nur bei Anzeige-Waehrung, expliziter `ConvertCurrency`-Transformation oder Budget-CHF-Kandidat verwendet.
- Schalter fuer Finance/Revision: `Einstellungen > Export Einstellungen > Audit-CSV / nachvollziehbarer Datenfluss`.
- Supplier-Fallback ohne Sales Type oder expliziten Supplier: produktiver Default ist
  `MARC/Werk 1100 -> Intern / TR_AG / Schweizer STPRS`. Alternativ kann Finance seit dem
  Deploy vom 27.08.2026 16:12 die alte `MBEW/GroupStandardCosts-1100`-Regel oder direkt
  lokale Standardkosten ohne Lieferantenangabe waehlen. Davon getrennt ist die Kostenquelle
  bei internem Lieferanten steuerbar: Kosten der liefernden Gesellschaft (Default) oder
  Schweizer STPRS bei MARC 1100. Details: `docs/FINANCE_STANDARDKOSTEN.md`, 7a/7b.

## Offene Fachpunkte

- **Konsolidiert am 2026-09-29:** Offene Punkte, die bisher nur in MD-Dateien standen, sind jetzt `ISS-022` bis
  `ISS-028`: Proforma F5/F8 im CH-Umsatz (2025 1,91 Mio., 2026 5,97 Mio. CHF), Sollwerte 2026 und CH fehlen,
  Toleranz waehrungsblind, Gutschriftenerkennung, OK-Text in der Excel-Formel, Sichtpruefung. Neu gemessen:
  `ISS-029` Deutschland endet am 23.09., `ISS-030` Indien 17 Mehrfachpositionen (gleiche Ursache wie ISS-021, behoben). `ISS-026`/`ISS-027` behoben (15:58).
  `ISS-029`: Alphaplan liefert seit 24.09. fast leere Deltas, Frage an DE. `ISS-001` geschlossen.
- **Italien-Ist: Doppelzeilen und provisorischer Kundenausschluss hoben sich auf (`ISS-021`, erledigt, nachgewiesen 2026-09-30: Italien 2025 7'697'203.62 EUR, 0,36 % ueber Rhino).** Die
  gemeinsame B1-Abfrage ~~verknuepft~~ verknuepfte bis zur Korrektur `4a1baa0` (2026-09-29) jede Rechnungsadresse des
  Artikel-Lieferanten ~~(`HanaQueryService.cs` Zeile 560/622)~~ *(berichtigt 2026-11-12: der Fehler ist behoben, die
  Zeilenangabe galt fuer den Stand davor)*; Trafag AG hat im IT-Mandanten CH und DE. TRIT 2025 +3,79 Mio.
  EUR, 2026 +3,01 Mio. EUR; ohne Doppelzeilen 2025 5,86 Mio. EUR. Der Rhino-Soll 7'669'840 passte bisher
  nur mit 1,81 Mio. Doppelzeilen. Alle Tabs der Management Analyse stimmen sonst je Land mit
  `Sales_All` ueberein. `docs/FINANCE_TAB_ABGLEICH_2026-09-29.md`.
- **Konsistenzbefunde vom 2026-09-29 (`ISS-018`), gegen den Code bestaetigt, nicht repariert.**
  A3, A4 behoben und A5 ausgewiesen seit 2026-09-29 10:22 (`91fd9dc`). Offen und sichtbar: der
  CHF-Schalter aendert die Gruppenmarge, das Pruefbuch nicht (A1, Kursfrage an Andreas)
  *(ueberholt am 2026-10-29: A1 erledigt und produktiv seit 2026-10-07 10:06, `ISS-018.1`)*; die
  Cockpit-Exporte bleiben gekappt, vollstaendig ist allein das Nachweis-Excel. Fachlich offen fuer Andreas: Gutschriften mit Menge 0 (B1),
  kostenlose Ware (B2), interner Lieferant ohne Konzernkosten meldet „OK" (B3.1). Details:
  `docs/FINANCE_REVIEW_2026-09-29.md`.
- `date paid` (ISS-006.1): die Ausgleichsfelder sind seit dem 2026-09-09 eingebaut, die
  Bedeutungsfrage ist offen. Andreas muss entscheiden, was fuehrend wird:
  Zahlungsbuchungsdatum, Ueberweisungsdatum, Datum des letzten Ausgleichs oder erst der
  vollstaendige Ausgleich. Erst danach eine einzelne fuehrende Kennzahl ableiten; bis
  dahin zeigt `Finance_All` die Quelllage. Offen bleiben zusaetzlich der Deploy *(ueberholt: produktiv seit
  2026-09-10 08:53)* samt Ladelauf je Gesellschaft und die Messung fuer Indien, das am 2026-09-09 nicht
  erreichbar war.
- Supplier-Mapping: 77'466 von 95'396 Live-Zeilen haben alle drei
  Supplier-Felder leer *(Messung vom 2026-07-31; neuere Messungen im Issue-Log unter `ISS-003`)*. Die Rohdatenluecke bleibt offen, die Ursache je Quelle ist
  weiterhin zu klaeren. Seit dem Deploy vom 2026-08-12 maskiert die Gruppenmarge
  aber nur noch die Zeilen ohne belastbare Pruefgrundlage: der CH-Werkstamm
  entscheidet intern gegen `Lokal`, und `Lieferant unklar` bleibt nur bei fehlendem
  Materialschluessel, fehlender TSC oder leerem MARC-Cache.
- B1-Upgrade ab 2026-08-03 nachpruefen: Import FR/IT/US/IN, Kostenfuellgrad
  und Bewertungsmethoden.
- TR IT: Bewertungsmethode ist seit 2026-09-09 entschieden und zurueckgestellt, Andreas
  priorisiert sie nicht und will das Gesamtbild im naechsten Jahr erneut betrachten; die
  Intercompany-Bewertung mit Lucas Castro ruht mit dem Projekt. Offen ist die Rueckmeldung
  an Paola *(ueberholt: am 2026-09-29 versendet, siehe oben)* und, als neuer Punkt `ISS-007.2`, die Messung der Referenzkost je Artikel aus
  Bestandswert geteilt durch Bestandsmenge; die Messung liegt vor, offen ist nur der
  Fachentscheid und eine Rueckfrage an Italien. Der freigegebene Belegebenen-Weg ueber
  `INV1.StockPrice` bleibt davon unabhaengig. **Paola hat am 10.09. geantwortet:** ihr Befund
  stammt von ihren SAP-Beratern, ein Workaround ueber Lucas Castro oder ANG ist nicht
  ausgeschlossen, und die Referenzkost will sie wegen Arbeitslast spaeter pruefen. Diese
  Pruefung ist erledigt und sollte ihr abgenommen werden.
- Budget-CHF: Finance muss Kurse/Freigabe, Pflegeprozess, Spaltenumfang,
  Fehlkursverhalten, Rundung und Anzeigeort entscheiden.
- CH/AT-Journal: SAP-EntitySet `FinanzJournalSet` ist seit dem 2026-09-11 auf
  **`T76/100` gebaut und geprueft** (beide Redefinitionen aktiv, `$metadata` und
  Datenabruf `HTTP 200`, Werte gegengelesen). **Produktiv fehlt es weiterhin:**
  Transport `T76K912530` ist nicht freigegeben, und die App liest `travp762`. *(Ueberholt am 2026-10-29:
  `T76K912530` ist seit dem 2026-10-01 in P76, `FinanzJournalSet` mit Filter dort HTTP 200; offen bleibt der produktive
  Journal-Ladelauf CH/AT, `ISS-006`, `docs/abap/README_FIN_JOURNAL_ENTITYSET.md`.)*
  Der Leser laedt seit derselben Aenderung je Buchungsperiode (`Gjahr` plus
  `Monat`) mit `$top=20000`; ein Jahreslauf dauert damit rund zwei Minuten
  statt der gemessenen 80. Spezifikation: `docs/FINANCE_JOURNAL.md`,
  Bau und Messungen: `docs/abap/README_FIN_JOURNAL_ENTITYSET.md`.
- **Ergaenzt am 2026-11-12 aus dem Issue-Log (Doku-Pruefung), drei Punkte, die hier fehlten:**
  - `ISS-007.4` (offen, gemessen 2026-10-07): TR IT verkauft Ware von TR IN in 414 von 420 Zeilen mit Italiens
    Einkaufspreis statt mit den Konzernkosten TR IN, weil die Trafag-Sachnummer in 0 von 420 Zeilen steht; nur 5 Zeilen
    finden Konzernkosten TR IN. Naechster Schritt laut Issue-Log: im B1-Artikelstamm TR IT ein Feld mit der
    Trafag-Sachnummer suchen. Detail: `docs/rag/FINANCE_FORMELN.md` Abschnitt „Eine Stufe“.
  - `ISS-032` (offen, belegt 2026-11-10): Der Gruppenumsatz ohne IC ist ueber 12 Monate zu hoch, 116.19 Mio. CHF statt
    rund 100 Mio. CHF. Davon sind 12.82 Mio. CHF doppelt gezaehlt (Rechnung der TRCH an den Endkunden einer Tochter,
    Regulierer ist die Tochter, die den Endkunden nochmals verrechnet), 1.56 Mio. CHF sind Konzernumsatz ohne
    Dashboard-Daten (Trafag Japan, Poltraf) und 1.74 Mio. CHF GFS Germany. Das gilt gleich fuer Finance „Ist ohne IC“,
    weil dieselben Regeln gelten. Vorgeschlagene Loesung: `VBRK-KUNRG` (Regulierer) ins `FinanzdataSchweizOeSet` und
    die IC-Regel zusaetzlich auf den Regulierer; der Entscheid von Ingo und Andreas ist offen. Detail:
    `docs/VERKAUF_2026-10-02.md`, Abschnitt „Sankey, Sparte und Bereinigung Gruppenzahlen“ mit Nachtrag 2026-11-10.
  - `ISS-003.3`, Spanien-Lieferant (umgesetzt, nicht deployed): Als Supplier gilt der Lieferant des letzten
    Wareneingangs desselben Artikels am oder vor dem Lieferdatum (Andreas am 2026-11-12 mit dem letzten Wareneingang einverstanden; „am oder vor dem
    Lieferdatum“ ist Entscheid E1 von Ingo). Umgesetzt in
    `c9208b5`, nicht deployed und noch nicht bei Santi eingespielt. Der deutsche Teil von `ISS-003.3` bleibt offen
    (Schemaauszug). Detail: `docs/STANDORT_ES_SAGE.md` Abschnitt 2.

## Management-Analyse-Reiter

- `Finance Summary`: KPI-Karten und Summen wie im zentralen Excel.
- `Laender`: Ist, IC/2nd-party, Ist ohne IC, Soll, Differenz, Status, Quelle und TSC je Land/Waehrung.
- `Datenstatus`: Standortbestand, letzte Speicherung, letzter Export, Manual-Import-Hinweise.
- `Abweichungen`: Soll/Ist-Abweichungen sortiert nach Betrag.
- `Gutschriften`: technische Kandidaten ueber negative Werte und erkennbare Belegtypen/-nummern.
- `Datenqualitaet`: fehlende Materialnummern, ProductGroup, Waehrung, Kunde, Datum, Nullwerte und ausgeschlossene Zeilen.
- `Spartenanalyse > Finanzanalyse`: Umsatzabdeckung und Umsatz nach Produktsparte/Familie/PAPH1 auf Basis der TR-AG-Referenz.
- `Spartenanalyse > Zentrale Zuordnung`: Materialnummern aller Laender gegen TR-AG-Stamm pruefen.
- `Gruppenmarge`: Pruefsicht fuer Umsatz, bekannte Kostenbasis, offene Kostenbasis und belastbare Marge je Land/Sparte/Detail.
- `Finance Pruefbuch`: zeilenbasierte Excel-Pruefsicht fuer Originalwaehrung, CHF-Umrechnung, Lieferant, Standardkosten, Kostenbasis und Gruppenmargenstatus.
- `Rohdaten Diagnose`: direkte Plausibilitaets-/Rohdatensicht auf die zentrale Auswertungsquelle.
- `Daten-Heartbeat`: Datenkontinuitaet je TSC/Land mit Tageszeilen. Tage ohne Buchungen bleiben neutral, solange der Standort frisch aktualisiert wurde; fehlende Freshness wird als Warn angezeigt; ein altes Update (>2 Kalendertage) markiert Tage nach dem letzten Datentag als rote Gap-Segmente. Seit 2026-07-13 zusaetzlich: (1) zweiter Streifen `Exportlauf` aus `ExportLogs` je TSC/Tag (gruen = OK-Lauf, rot = nur Fehler-Laeufe, orange = kein Lauf nach erstem Log im Fenster, hellgrau = vor erstem Log/unbekannt) — trennt "Update lief nicht" sauber von "keine Buchungen an dem Tag"; Kopfzeile zeigt `Letzter Export OK` und einen Warn-Chip mit Anzahl Tage ohne Lauf/Fehler. (2) Schalter `7-Tage-Summe`: Linie/Flaeche zeigen die rollierende 7-Tage-Zeilensumme statt Tageswerte, damit Batch-Fakturierer (IT, US, FR) nicht staendig optisch einbrechen. Excel-Export enthaelt `RollingRowCount7`, `ExportRun`, `LastSuccessfulExportUtc`, `ExportMissedCount`, `ExportErrorCount`. Kernlogik: `ManagementCockpitService.ApplyHeartbeatExportRuns` (pure/statisch, mit Unit-Tests) und Rolling-Summe in `BuildDataHeartbeatDays`.

## Audit-CSV / Auswertungsquelle

- `Audit-CSV je Standort schreiben`: schreibt beim Laenderexport eine verarbeitete CSV nach Mapping und Transformation.
- `Zentrale Auswertung aus Audit-CSV`: zentrale Auswertungen lesen je TSC die neueste `Sales_ProcessedMergeInput_*.csv`; wenn keine Standort-CSV gefunden werden, wird die neueste zentrale `Finance_Dashboard_Audit_All_*.csv` als Fallback verwendet.
- Der Pfad ist der `Lokaler Standardpfad Standort-Dateien`; ein separater sichtbarer Audit-Pfad wird nicht verwendet.
- Standard ohne CSV-Schalter: zentrale Auswertungen lesen `CentralSalesRecords`.
- Wenn der CSV-Schalter aktiv ist und weder Standort-CSV noch zentrale `Finance_Dashboard_Audit_All_*.csv` vorhanden sind, ist die zentrale Auswertung nicht ausfuehrbar.

## Experten / 3D Datenanalyse

- Unter `Experten` gibt es den Punkt `3D Datenanalyse`.
- Zweck: Verlauf und Kennzahlen im Raum betrachten, nicht Ersatz fuer den offiziellen Soll/Ist-Wert.
- Funktionen:
  - drehbare 3D-Ansicht mit Maus.
  - Achsenbeschriftung fuer Zeit/Wert/Indikator.
  - Auswahl sinnvoller Finance-Indikatoren.
  - Diagrammarten wie Balken/Linien/weitere Analyseformen.
  - Sparten-Kreis je Land fuer Produktsparte-Anteile pro Land.
  - einstellbare Labelgroesse.
  - Schieberegler fuer Szenarien, u. a. Wechselkursveraenderungen.
  - Realtime-Neuberechnung bei Szenarioaenderungen.
- Bekannter Hinweis: Wenn Interaktion/Zoom in Firefox fehlerhaft ist, mit Chrome pruefen.

## Spartenanalyse Kurzlogik

- Statuswerte:
  - `Zugeordnet`: Material im TR-AG-Stamm gefunden und Sparte verwertbar.
  - `Übrige`: Material im TR-AG-Stamm gefunden, `ProductDivisionCode = 0008`; gueltige Sammel-Sparte, kein Fehler.
  - `Nicht zugeordnet`: TR-AG-Referenz vorhanden, aber `UNASS`/leer.
  - `Nicht im TR-AG-Stamm`: lokale Materialnummer hat keinen TR-AG-Treffer.
  - `Material fehlt`: Finance-Zeile ohne Materialnummer.
- Gruppierung:
  - `PAPH1 Detail`: feinste Hierarchie-Sicht.
  - `Produktfamilie`: Managementsicht fuer Familien wie Gas Density Monitor.
  - `Produktsparte`: oberste Verdichtung.
- `Top 10 anzeigen` filtert nur die Tabelle, nicht die Summary-Berechnung.
- Laender werden mit Flagge angezeigt.
- Icons sind rein visuell und werden aus Textmustern abgeleitet.

## Land-Kurzindex

| Land | Kurzregel |
| --- | --- |
| CH/AT | SAP OData `ZSCHWEIZ`, Trennung ueber Buchungskreis/Reporting-Land |
| DE | Alphaplan CSV-Paar `invoice_headers.csv`/`invoice_lines.csv`, Full + `delta`, `NettoPreisGesamt`, CreditNote/GS negativ, EUR |
| ES | Sage CSV, `ImporteNeto`, REC/Credit negativ; Referenz 2025 korrigiert auf `3'082'320.18 EUR` |
| IT | Hauswaehrung, `Trafag Italia` ausgeschlossen, Duplikatlogik fuer leeres Supplier country |
| UK | Sage/Manual Excel, GBP, `[Sales Price/Value] * [Quantity]`, Credit Notes negativ |
| IN | ~~SAGE/HANA `TRIN`~~ SAP B1 auf HANA, TSC `TRIN` (berichtigt 2026-11-12: `SAGE` ist nur das historische Etikett des Quellsystems, `docs/QUELLSYSTEME_SAP_B1.md`), Schema `TRAFAG_LIVE`, INR als Hauswaehrung |

## Rohquellen Nur Bei Bedarf

- Entscheide: `docs/FINANCE_ENTSCHEIDE.md`
- Finance-Schulung: `docs/FINANCE_SCHULUNG_FINANZ_2026-06-11.md`
- Formeln je Land: `docs/FINANCE_BERECHNUNGSFORMELN_LAENDER_2026-05-19.md`
- Isolierter Kurs-Workflow: `docs/FINANCE_KURS_WORKFLOW_2026-06-09.md`
- IT Detail: `docs/FINANCE_IT_VORGEHEN_2026-05-18.md`
- UK Korrektur: `docs/FINANCE_UK_QUELLE_KORREKTUR_2026-05-18.md`
- ES Detail: `docs/STANDORT_ES_SAGE.md`
- alter Finance-Handoff: `HISTORY_CANONICAL.md.raw`, nur noch in Git (`docs/archiv/README.md`)
