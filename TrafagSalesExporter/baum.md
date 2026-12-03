# Dokumentationsbaum — Vollstaendigkeitsindex

Stand: 2026-12-03 14:08 (.claude/skills und Tools/Ablauf nachgetragen); davor 2026-11-30 14:39 (`saptasks/tmvfu_werk1200/BESKZ_BEFUND_2026-11-30.md` nachgetragen); davor 2026-11-30 (`Tools/ShopfloorPruefung/` nachgetragen); davor 2026-11-27 16:15 (zd05_neu-Zeile: in P76); davor 2026-11-27 13:30 (`DPC_EXT_GET_ENTITYSET_2026-11-27_zd05_neu.abap` nachgetragen); davor 2026-11-27 (`docs/shopfloor_paket_2026-11-27/PLAN.md` nachgetragen); davor 2026-11-26 abends (`saptasks/tmvfu_werk1200/NOTES.md` nachgetragen); davor 2026-11-26 (`Tools/Qdrant/suche_server.py` und `Tools/Qdrant/Start-Suche.ps1` nachgetragen, Suche im Browser); davor 2026-11-19 (`Modules/Lieferantenbewertung/` nachgetragen); davor 2026-11-18 abends (`zlo03/BEFUND_SPRACHE_MATERIALANTEIL_2026-11-18.md`, `docs/FINANCE_PLAN_MAPPING_ISSUE_TOPIC_2026-11-18.md` nachgetragen); davor 2026-11-18 (`zlo03/PLAN_ZLO03_PCBA_2026-11-18.md` nachgetragen); davor 2026-11-18 (`PLAN_PAKET1_2026-11-18.md` nachgetragen); davor 2026-11-17 abends (`2026-11-17_entscheide/` nachgetragen); davor 2026-11-17 (`docs/shopfloor_paket_2026-11-17/` nachgetragen); davor 2026-11-13 (`docs/shopfloor_paket_2026-11-13/` nachgetragen); davor 2026-11-12 (Doku-Pruefung: zehn fehlende Markdown-Dateien und der Ordner `docs/shopfloor_paket_2026-11-07/` nachgetragen, naemlich `.claude/agents/`, Spanien-Plan, `saptasks/copa_verkauf/`, `saptasks/zc12/`, Lieferantenbewertung SAP-Quellen und ZLO03 FIX 26/27; `Wochen_Todo.tsv` und Issue-Log als eigene Zeilen; drei Pfade unter `saptasks/qm_meldungen/` und `saptasks/ic_preisfindung/` ausgeschrieben; Zeile fuer `docs/MD_KONSISTENZPRUEFUNG_2026-11-12.md`); davor 2026-11-11 (`saptasks/ic_preisfindung/` nachgetragen, fehlte); davor 2026-11-06 (ZZPRDAT: `saptasks/zzprdat/anzeige_2026-11-05/NOTES.md` nachgetragen, Ordner `transport_2026-11-06/`); davor 2026-11-05 (Monthly Review Phase 1 gebaut, Beschreibung nachgefuehrt); davor 2026-11-03 (PM-14-Listen, saptasks/rexx_schnittstelle), 2026-10-27 (Loesungslandkarte nachgetragen), 2026-10-22 (Aufraeumen: 17 fehlende Dateien nachgetragen, Ast „Projekt und Koordination“ nach
Themen aufgeteilt, Archivabschnitt auf `docs/archiv/` umgestellt; Nachtrag: `whisper/` jetzt versioniert)

**Diese Datei ist zur Pruefung da, nicht zum Lesen einer Aufgabe.** Fuer eine konkrete
Aufgabe gilt `router.md` -> Unterrouter -> Detaildatei. Hier steht jede Markdown-Datei des
Repositorys genau einmal, damit nichts unauffindbar wird. Nicht-Markdown-Dateien (ABAP, Word,
SVG, Pakete) stehen nur dort, wo sie zum Verstaendnis eines Themas gehoeren.

Nicht enthalten: `whisper/python/Lib/site-packages/**` (33 Vendor-Lizenz- und
Vorlagendateien fremder Pakete). Diese sind Fremdcode und kein Projektwissen.

Pruefung der Vollstaendigkeit (Bash im Projektordner): jede Datei aus `git ls-files '*.md'` muss
hier mit Pfad vorkommen, und jeder hier genannte `.md`-Pfad muss existieren oder ausdruecklich
als „nur in Git“ oder „nicht versioniert“ markiert sein.

## Einstieg

| Datei | Rolle |
| --- | --- |
| `router.md` | einziger globaler Einstieg, Vorrangregeln und Themenaeste |
| `baum.md` | diese Datei, Vollstaendigkeitsindex |
| `AGENTS.md` | Einstieg fuer Codex, verweist auf `router.md` |
| `CLAUDE.md` | Einstieg fuer Claude Code, verweist auf `router.md`; einzige Fassung der Koordinations- und Abschlussregel mit Begruendung |
| `persona.md` | Arbeitsregeln, Tests, fachliche Grenzen |
| `docs/rag/init.md` | Ladereihenfolge fuer eine neue Sitzung und Kurzform der Abschlussregel (versioniert) |
| `lastchange.md` | Aenderungsstand seit Oktober 2026, juengster Abschnitt oben; aelteres in `docs/archiv/` |
| `docs/rag/LEARNINGS.md` | **Gemachte Fehler mit Regel, eine Zeile je Fehler. Pflichtlektuere, verlinkt aus `router.md` (Einstieg und Regel 9) und `CLAUDE.md` 3** |
| `.claude/agents/sap-t76.md`, `.claude/agents/einkauf.md`, `.claude/agents/finance-verkauf.md`, `.claude/agents/hr.md` | feste Agenten-Definitionen (seit 2026-11-05): Pflichtlektuere, Kernwissen und Grundregeln je Themenast, verlinkt aus `router.md` Absatz Agenten; bei Regelaenderung in den RAG-Dateien im selben Commit nachfuehren |
| `.claude/skills/<name>/SKILL.md` (elf Skills: `koordination`, `aufgabe-abschliessen`, `wochen-todo`, `arbeitszweig-worktree`, `ui-aenderung`, `paket-pruefen`, `sap-gui-sitzung` mit `werkzeuge.md`, `sap-lesen`, `sap-transportauftrag`, `gateway-set-aendern`, `sap-plan-zwei-phasen` mit `vorlage-plan.md` und `vorlage-briefing.md`) | Claude-Code-Skills (seit 2026-12-03): wiederkehrende Ablaeufe, bei Bedarf geladen; Pflichten bleiben in `CLAUDE.md` |
| `Tools/Ablauf/README.md` (mit `Program.cs`, `Ablauf.csproj`) | Hilfswerkzeug der Skills (seit 2026-12-03): Koordination, Kopfstand, `lastchange.md`, Wochen_Todo mit Uhrzeit aus der Uhr; Selbsttest |

## Unterrouter

| Datei | Ast |
| --- | --- |
| `docs/router/finance.md` | Finance |
| `docs/router/standortdaten.md` | Standortdaten und Exporte |
| `docs/router/einkauf.md` | Einkauf und Logistik |
| `docs/router/hr.md` | HR |
| `docs/router/plattform.md` | Plattform, Deployment, Werkzeuge |
| `docs/router/sap.md` | SAP und ABAP |
| `docs/router/projekt.md` | Projekt und Koordination |

## Finance

| Datei | Rolle |
| --- | --- |
| `docs/rag/FINANCE.md` | Kurzstand, Einstieg |
| `docs/rag/FINANCE_FORMELN.md` | Zeilenmechanik, Umrechnung, Marge |
| `docs/AKTUELLER_LIVEDATEN_STAND_2026-07-31.md` | Live-Zahlen vom Juli 2026, historische Messreferenz |
| `docs/FINANCE_ENTSCHEIDE.md` | Fachentscheide Net Sales Actuals |
| `docs/FINANCE_BERECHNUNGSFORMELN_LAENDER_2026-05-19.md` | Detailregeln je Land |
| `docs/FINANCE_DASHBOARD_PROZESSABLAUF_2026-06-30.md` | Prozess, Audit-CSV, Sales_All, Pruefbuch |
| `docs/FINANCE_DATENFLUSS_ANDREAS_2026-06-08.md` | technischer Datenfluss |
| `docs/FINANCE_KURS_WORKFLOW_2026-06-09.md` | Waehrung und Kurse |
| `docs/FINANCE_GRUPPENMARGE_2026-06-16.md` | Gruppenmarge, Fachlogik |
| `docs/FINANCE_STANDARDKOSTEN.md` | **zusammengefuehrt**: Kostenbasis, Konzernkosten, SAP-Report |
| `docs/FINANCE_IT_BEWERTUNGSMETHODE_PAOLA_2026-09-04.md` | Antwort Italien zur Bewertungsmethode; seit 2026-09-29 korrigiert: nur mit Bestand null umstellbar |
| `docs/FINANCE_REVIEW_2026-09-29.md` | Konsistenz- und Logikpruefung Finance-Dashboard, Befunde A1-A6, B1-B5, gegengeprueft |
| `docs/FINANCE_TAB_ABGLEICH_2026-09-29.md` | Tabs der Management Analyse gegen Sales_All (alle gleich), Befund Italien-Doppelzeilen ISS-021 |
| `docs/FINANCE_IT_REFERENZKOSTEN_2026-09-09.md` | Andreas' Referenzkost je Artikel: Stand, Messpaket, Abgrenzung, Antwortvorschlaege |
| `docs/FINANCE_STANDARDKOSTEN_SCHNITT_ANDREAS_2026-09-09.md` | Entscheid Andreas 2026-09-09: Schnitt nach der ersten internen Lieferstufe, akzeptierte Abweichung, Journal-Minimalladung |
| `docs/FINANCE_SUPPLIER.md` | **zusammengefuehrt**: Klassifikation, Laenderstatus, Fallback |
| `docs/FINANCE_PLAN_MAPPING_ISSUE_TOPIC_2026-11-18.md` | Plan Artikel-Mapping, Kostenkette, Attribut „Issue Topic“ in Sales_All (Besprechung Andreas 18.11.), nichts gebaut |
| `docs/FINANCE_JOURNAL.md` | **zusammengefuehrt**: Hauptbuch-Import, `FinanzJournalSet` |
| `docs/FINANCE_VBRP_WAVWR_SPEZ_2026-07-16.md` | SAP-Spezifikation WAVWR |
| `docs/FINANCE_DASHBOARD_NACHWEIS_2026-06-17.md` | Nachweis-Excel |
| `docs/FINANCE_SCHULUNG_FINANZ_2026-06-11.md` | Schulung |
| `docs/FINANCE_BUDGET_CHF_FRAGEN_FINANZCHEF_2026-06-15.md` | Budget-CHF-Fragenkatalog |
| `docs/FINANCE_ANZEIGE_PRUEFUNG_2026-08-06.md` | stimmt eine Anzeige? |
| `docs/FINANCE_INDIKATOREN_PRUEFUNG_2026-08-07.md` | welche Indikatoren echt rechnen |
| `docs/FINANCE_UK2025_WERTFEHLER_2026-08-10.md` | UK 2025, Stueckpreis statt Zeilenwert |
| `docs/FINANCE_OFFENE_PUNKTE_2026-08-12.md` | Begruendung und Fallen zum Issue-Log |
| `docs/MARKTSEGMENTE_RAILWAY_2026-08-13.md` | Marktsegmente und Marktumfrage |
| `docs/CONTROLLING_2026-10-05.md` | Unterreiter Controlling: Herkunft (Eigeninitiative), Rechnung Brücke und Hochrechnung, offene Fragen |
| `docs/VERKAUF_2026-10-02.md` | Reiter Verkauf: Entscheide (Quelle, Regeln, Kundenschlüssel), acht Unterreiter plus Interaktiv mit neun animierten Ansichten, Grenzen, Abgleich |
| `docs/monthly_review/MONTHLY_REVIEW_2026-11-04.md` | Verkauf Monthly Review Gesellschaften: Auftrag, Entscheide, Phasen, Befund T&P-Dateien; Umsetzung Phase 1 und Q-Faelle aus SAP (2026-11-05) |
| `docs/monthly_review/MASKE_SPEZIFIKATION_2026-11-04.md` | Spezifikation des Entwurfs `maske.html` (Datenmodell, Ansichten, Berechnungen, Fehler) |
| `docs/daten/` | Arbeits- und Weitergabedateien, am 2026-11-05 aus der Repo-Wurzel verschoben: `Bahnmarkt_Datenaufbereitung_2026-09-08.xlsx`, `Bahnmarkt_Rohail_2026-09-09.xlsx` (Bahnmarkt DE), `IC_Abgrenzung_Laender_Andreas_2026-06-02.xlsx` (IC-Abgrenzung je Land) |
| `docs/abap/report.abap`, `docs/abap/sap_purchasing_analyse_report.abap`, `docs/abap/sap_purchasing_ekpo_eket_test_report.abap` | fruehe ABAP-Analysereports Einkauf, am 2026-11-05 aus der Repo-Wurzel verschoben |
| `docs/monthly_review/maske_entwurf_2026-11-04.html` | Ingos Entwurf der Monthly Review (Kopie aus der Repo-Wurzel) |
| `docs/FRAGEBOGEN_RAILWAY_EXPORT_PATRIK_2026-09-01.md` | Fragebogen zum Railway-Export |
| `docs/KONZEPT_RAILWAY_EXPORT_2026-09-01.md` | Konzept Railway-Export per Mausklick |
| `docs/BAHNMARKT_DE_ANBINDUNG_2026-09-08.md` | Bahnmarkt DE: Branchenfund und fehlender Adressschluessel |
| `docs/TEAMS_ROHAIL_BAHNMARKT_2026-09-08.md` | Nachrichtenentwurf an Rohail, zwei Teile |
| `docs/TEAMS_ANDREAS_ZAHLUNGSDATEN_2026-09-08.md` | Nachrichtenentwurf an Andreas, Faelligkeit gegen Ausgleich gegen Zahlung |
| `docs/FINANCE_JOURNAL_KONSOLIDIERUNG_ANDREAS_2026-09-08.md` | Journal fuer die Konsolidierung, Zielbild Andreas |
| `docs/FINANCE_FACHPRUEFUNG_2026-09-07.md` | Fachpruefung und Umsetzungspakete vom 07.09.2026 |
| `docs/FINANCE_LIEFERANT_STANDARDKOSTEN_WORKFLOW_2026-09-02.svg` | Diagramm fuer Andreas: Grundregel, vier Belegstufen statt Sonderfaelle, 17 Beispielzeilen mit markiertem Entscheidungsfeld, Kostenquellen, fuenf Schalter, Statuskette. Erzeugt aus `.tmp_tools/BuildSupplierWorkflowSvg` |
| `wwwroot/handbuch/kapitel/01_finance.md` | Benutzerhandbuch Kapitel Finance (Quelle fuer Reiter und Word, siehe Abschnitt Benutzerhandbuch) |
| `wwwroot/handbuch/kapitel/03_verkauf.md` | Benutzerhandbuch Kapitel Verkauf |

## Standortdaten und Exporte

| Datei | Rolle |
| --- | --- |
| `docs/rag/MANUAL_IMPORT.md` | Kurzstand, Dedupe, Betriebsfallen |
| `docs/FINANCE_FELDLUECKEN.md` | **zusammengefuehrt**: was fehlt, wer es besitzt |
| `docs/STANDORT_ES_SAGE.md` | **zusammengefuehrt**: Spanien |
| `docs/FINANCE_ES_BUCHUNGSDATUM_2026-08-03.md` | Spanien, Buchungsdatum im Detail |
| `docs/PLAN_ES_SUPPLIER_WARENEINGANG_2026-11-12.md` | Spanien: Plan und Umsetzung Supplier aus dem letzten Sage-Wareneingang (ISS-003.3, Entscheid Andreas 12.11.), Lesereihenfolge und Erbregel, Gang 1 und 2 mit Santi; umgesetzt in `c9208b5`, am 12.11. noch nicht deployed |
| `docs/STANDORT_DE_ALPHAPLAN.md` | **zusammengefuehrt**: Deutschland |
| `docs/FINANCE_TRIN_EIGENFERTIGUNG_2026-08-05.md` | Indien, Sales Type |
| `docs/FINANCE_IT_VORGEHEN_2026-05-18.md` | Italien |
| `docs/FINANCE_UK_QUELLE_KORREKTUR_2026-05-18.md` | UK |
| `docs/QUELLSYSTEME_SAP_B1.md` | **zusammengefuehrt**: B1 ueber HANA und SAP OData |
| `docs/MANUAL_IMPORT_DELTA_STAND_2026-05-21.md` | Manual-Import-Details, historisch |
| `docs/ANSPRECHPARTNER.md` | Empfaenger je Standort |
| `AlphaplanExportPackage/scripte/ANLEITUNG_KORREKTUR_2026-06-24.md` | Einrichtung DE-Server |
| `AlphaplanExportPackage/CLAUDE_ODATA_DASHBOARD_KONTEXT.md` | Kontextnotiz Alphaplan/OData |

## Einkauf und Logistik

| Datei | Rolle |
| --- | --- |
| `docs/rag/PURCHASING.md` | Kurzstand |
| `docs/PURCHASING_DASHBOARD_2026-06-05.md` | Hauptdoku, Formeln, Cache |
| `docs/EINKAUF_ANFORDERUNGEN_HISTORIE.md` | **zusammengefuehrt**: umgesetzt, offen, zurueckgestellt |
| `docs/EINKAUF_INDIKATOREN_PRUEFUNG_2026-08-07.md` | welche Indikatoren echt rechnen |
| `docs/EINKAUF_LAGERWERT_2026-08-18.md` | Lagerwert Einkaufsteile (Wunsch Armin), MB5L, MBEW/MBEWH, Disponenten 001-006 (seit 2026-11-02) |
| `docs/PURCHASING_PRODUKTGRUPPEN_ABCXYZ_2026-08-06.md` | Produktgruppen, ZC23, ABC/XYZ |
| `docs/PURCHASING_PRODUCT_GROUP_SAP_DIRECT_2026-08-11.md` | Produktgruppen aus SAP OData |
| `docs/EINKAUF_LOGISTIK_SUPPLY_CHAIN_REITER_2026-08-06.md` | Supply-Chain-Reiter |
| `docs/LOGISTIK_STUECKLISTEN_DASHBOARD_2026-08-01.md` | Stuecklisten-Dashboard |
| `docs/LOGISTIK_STUECKLISTE_VERWENDUNG_RISIKO_2026-10-01.md` | Verwendung & Risiko: Messung der Datenlage, Regeln, Ausbau mit voller Stueckliste |
| `docs/LOGISTIK_LIVE_2026-10-01.md` | Logistik live: Entscheide, Messungen, SAP-Sets, Cockpit, 3D-Lagerplatzansicht, offene Schritte |
| `docs/EINKAUF_LOKALISIERUNG_PROJEKTSUITE_2026-08-01.md` | Sprachen, Projektsuite (Projektsuite seit 2026-10-09 ueberholt) |
| `docs/EINKAUF_SITZUNG_2026-10-22.md` | Ergebnisse Einkaufssitzung 22.10.: Dashboard-Zwischenstand, Feedbackliste, Lieferantenbewertung, Handbestellwesen |
| `saptasks/einkauf_lieferantenbewertung/SAP_QUELLEN_2026-11-12.md` | Lieferantenbewertung (Wochen_Todo 122): SAP-Quellen je Baustein, aus T76 nur gelesen (klassische Lieferantenbeurteilung, Liefertreue, Q2, Fiori), Systemstand T76 (S/4HANA 2023), offene Punkte |
| `saptasks/einkauf_lieferantenbewertung/PLAN_PAKET1_2026-11-18.md` | Lieferantenbewertung (Wochen_Todo 122): Plan Paket 1 (A/B/C je Lieferant aus dem Cache, Q2-Set in T76, Liefertreue nach 01.12.), nur lesend erarbeitet, Entscheide D1-D14 |
| `docs/UEBERGABE_2026-11-27.md` | Uebergabe Chat-Neustart 27.11.: Reihenfolge offener Arbeiten (Shopfloor Welle 2 einschalten, Fabio 12/13, TMVFU, Z-Objekte, Agenten-Monitor), Fallen (Git Bash, Produktivzweig, oeffentliches Repo) |
| `saptasks/tmvfu_werk1200/BESKZ_BEFUND_2026-11-30.md` | Mail Fabio 30.11.: Beschaffungsart X beim Erweitern auf 1200 kommt aus der Materialart (T134 BSEXT/BSINT), Vorlage greift nur mit Vorlagewerk, kein Vorschlag je Werk; nur T76/100 gelesen |
| `saptasks/tmvfu_werk1200/NOTES.md` | Anfrage Fabio 26.11.: TMVFU Werk 1200 Z2 -> 02, Befunde T76 (Z2 bewusst 2025, 1100 Y2 im offenen Projekt, Mandant 090), OMIG/TMW00, EKGRP/SSQSS ohne Standard-Vorschlag, Plan A/B; 27.11. in T76/100 umgestellt und getestet (`T76K912962` lokal), NGRP ohne Eintrag |
| `saptasks/operations_kpi_rolle_2026-11-26/` | P76-Lesebelege 26.11. (AGR_USERS, UST04, AGR_1016, AGR_1251, UST10S, UST12): Rolle `ZF_BR_SALES_MANAGER` fuer `POWERBI` bis 31.12.9999, traegt die Liefertreue-Query (OPERATIONS_KPI 4) |
| `docs/SOSAFE_ANALYTICS_2026-12-01.md` | SoSafe Analytics: Phishing-Simulation (SoSafe-Export), Fehlklicks je Vorgesetztem, Mail an Vorgesetzte, Statistik; Entscheide Ingo 01.12., Einrichtung, Datenschutz; Graph-Versand, Klick-Stufen, HR vorerst aus |
| `Modules/SoSafe/` | Modul SoSafe Analytics (seit 2026-12-01): Modelle, DbContext `sosafe/sosafe.db`, CSV-Import, Auswertung, Statistik/SVG, AD-Vorgesetzter, Versand SMTP oder Microsoft Graph (seit 01.12. Graph), Klick-Stufen, Seite `/sosafe` |
| `Services/Mail/GraphMail.cs` | Mailversand ueber Microsoft Graph mit Zertifikat (Client-Credentials, sendMail), gemeinsam fuer SoSafe und Shopfloor, Abschnitt `GraphMail` (seit 2026-12-01) |
| `docs/HANDBESTELLWESEN_KONZEPT_2026-10-22.md` | Handbestellwesen: Abloesung PHP-Anwendung durch Dashboard-Modul, Befund, Zielbild, GUI wie PHP, Phasen, offene Punkte |
| `Modules/Handbestellwesen/` | Modul Handbestellwesen (Modelle, DbContext, Service, Import, naechtlicher AD-Abgleich, Registrierung, Seiten `/handbestellwesen` klassisch und `/bestellwesen` neu) |
| `Modules/Lieferantenbewertung/` | Modul Lieferantenbewertung Paket 2 (seit 2026-11-19): Modelle, DbContext `lbdaten/lieferantenbewertung.db`, Service mit Schreibrecht, Registrierung, Panel auf `/einkauf/lieferantenbewertung` (Themenfelder, Zertifikate, Massnahmen, Reviews/Audits, Dokumente) |
| `wwwroot/css/handbestellwesen.css` | Optik Handbestellwesen wie die PHP-Anwendung |
| `wwwroot/js/bombrain.js` | Stuecklisten-Netz „Gehirn“ (three.js), Einkauf > Spend-Aufriss; Daten `Services/Logistics/BomBrainGraph.cs`, Komponente `Components/Pages/PurchasingBomBrain.razor` |
| `wwwroot/handbuch/kapitel/02_einkauf.md` | Benutzerhandbuch Kapitel Einkauf |
| `wwwroot/handbuch/kapitel/04_logistik.md` | Benutzerhandbuch Kapitel Logistik |

## HR

| Datei | Rolle |
| --- | --- |
| `docs/rag/HR_KPI.md` | Kurzstand, Zugang |
| `docs/HR_KPI.md` | **zusammengefuehrt**: Fachlogik, Formeln, Grenzen |
| `docs/HR_KPI_PRUEFUNG_SWISS_BEST_PRACTICES.md` | Fachpruefung |
| `wwwroot/handbuch/kapitel/05_hr.md` | Benutzerhandbuch Kapitel HR |

## Plattform

| Datei | Rolle |
| --- | --- |
| `docs/rag/DEPLOYMENT.md` | Deploy-Ablauf seit 2026-10-13, Fallen, Kurzstand der Deploys seit 2026-10-13; aeltere Deploys in `docs/archiv/` |
| `docs/DEPLOYMENT.md` | **zusammengefuehrt**: Verfahren, Konsole, Fallen (Sicherungsregel seit 2026-10-13 ueberholt, dort markiert) |
| `docs/NUGET_SICHERHEIT_2026-09-01.md` | aktueller NuGet-Audit, Sicherheitsbefund und Updatepfad |
| `docs/PLATTFORM_TEMPO_2026-09-28.md` | Tempo der Webapp: sofort sichtbare Oberflaeche, Messung aller Seiten, Cockpit-Wechselkurse, SQLite-Cache |
| `docs/DATENQUELLEN_FIREWALL_TRAGVAPP401_2026-09-10.md` | Datenquellen und Firewall-Ziele des Servers `tragvapp401` |
| `docs/rag/ARCHITECTURE.md` | Architektur, Kurzstand, Gesamtlandkarte aller Loesungen (seit 2026-10-27) |
| `docs/rag/ADMIN.md` | Admin, Kurzstand |
| `docs/ADMIN_BEREICH_STARTSEITE_2026-05-21.md` | Admin und Startseite |
| `docs/ADMIN_MENUE_ZUSAMMENFUEHRUNG_2026-08-11.md` | Menuestruktur |
| `docs/REQUIREMENTS.md` | Gesamtfunktionalitaet, reverse-engineered |
| `docs/PROGRAMM_DIAGRAMME.md` | Diagramme |
| `docs/PAUSENSPIEL.md` | **zusammengefuehrt**: Nebenfeature |
| `docs/CCUSAGE_INSTALL_ANLEITUNG.md` | Werkzeuganleitung |
| `docs/NUTZUNG_2026-10-14.md` | Geringe Nutzung des Dashboards: Befund, Ursachen, Massnahmen, anonyme Nutzungsmessung und naechste Schritte |
| `docs/UI_BERNDEUTSCH_GLOSSAR.md` | Stil und Glossar fuer den Berndeutsch-Katalog |
| `docs/NETZWERK_2026-10-02.md` | Reiter Netzwerk mit zwoelf Unterreitern (inkl. AD, Gruppenrichtlinien, DNS, Verlauf, Migration, Bericht): Entscheide, Schutzregeln, Messungen, Befunde |
| `docs/WELTLAGE_2026-10-05.md` | Reiter Weltlage: Auftrag, Quellen und Firewall, Verknüpfung je Abteilung, Rechenregeln, Seiten, Grenzen |
| `docs/TRAFAG_PROJEKTE_2026-10-09.md` | Reiter Trafag Projekte: Projektmanagement wie Jira/Trello/Planner, Rechte, Technik, Tabellen, Statusfarben, Deploy, offene Punkte |
| `docs/TRAFAG_REDDIT_2026-10-09.md` | Reiter Trafag Reddit: Forum mit Abstimmung (Reddit + StackOverflow), Funktionen, Technik, Tabellen, Identitaet, Deploy, offene Punkte |
| `docs/SHOPFLOOR_2026-10-07.md` | Reiter Operations (Shopfloor): PPA-Shopfloor als C#-Port im Cockpit, Endpunkte, Zugriffsregel (Freigabe Leitung Produktion), Datenbank und Sicherung, Schnittstelle, Feld-Mapping (Abschnitt 12), offene Schritte |
| `docs/OPERATIONS_KPI_2026-10-14.md` | Operations > KPI: Liefertreue OTD / OTIF / OTP (Spezifikation Fabio), Port der Referenzlogik, Abruf aus den CDS-Services, Abnahme, offene Punkte |
| `docs/operations_kpi/` | Fabios Paket vom 2026-10-14: Spezifikation (docx), Referenz (JS-Abzug, Python-Aufbau, Vorlage, Beispielseite, Abnahmedaten mit Kundendaten), PDF- und Excel-Beispiel |
| `docs/shopfloor_paket_2026-10-14/` | Fabios Paket vom 2026-10-14: Schnittstelle Shopfloor-SAP (Excel, Feldliste, Push-Beispiele mit abweichendem Format) und Frontend-Patches mit `apply_patch.js` |
| `docs/shopfloor_paket_2026-10-16/` | Fabios Deploy-Paket vom 2026-10-16: Schnittstellen-Excel (Jobs J1 bis J11, Deploy-Checkliste), Patch 03 Wuensche D. Tobler, Config-Patch 04 mit `apply_config.js` |
| `saptasks/zc23_materialanteil/BAUPLAN_PHASE2_MATERIALANTEIL_2026-11-02.md` | Bauplan Materialanteil je Produktgruppe nach Materialgruppe (Spend-Aufriss Phase 2): Rechnung, vorhandene Bausteine (`Zc23Set`, ZLO03), SAP- und Dashboard-Schritte, offene Fragen |
| `zlo03/PLAN_ZLO03_PCBA_2026-11-18.md` | Plan neues Programm `Z_ZLO03_PCBA` / Transaktion `ZLO03P` mit PCBA-Stuecklisten (Verwendung 9), Wunsch Projektmanagement 18.11., T76 nur gelesen, Entscheide E1-E9 offen |
| `zlo03/PLAN_ZLO03_FREMDBESCHAFFUNG_2026-11-23.md` | Plan FIX 29: Schalter in `Z_ZLO03_TURBO2`, damit Stuecklisten fremdbeschaffter Teile (BESKZ F) im Materialanteil nicht aufgeloest werden; Belege aus T76, Entscheide E1 bis E5; nichts geaendert |
| `zlo03/BEFUND_MKMNG_ABRUFE_2026-11-25.md` | Befund: ZLO03 „offene MK“ zu hoch (B64344 8'456 statt 2'125), `Z_LO03_MD04_BATCH` zieht Abrufe gleicher Menge nur einmal ab (`EKAB` mit `FOR ALL ENTRIES` ohne Abrufbeleg); Fix-Vorschlag, wartet auf Freigabe |
| `zlo03/Z_LO03_MD04_BATCH_T76_2026-11-25.abap` | Quelltext des Jobs `Z_LO03_MD04_BATCH` (fuellt `ZMD04_CALC`), aus T76/100 gelesen am 2026-11-25, unveraendert |
| `zlo03/FIX30_31_MKMNG_ABRUFE_2026-11-25.md` | FIX 30 bis 34 im Job `Z_LO03_MD04_BATCH`: Abrufe einzeln zaehlen, Schalter `P_KTABG` fuer abgelaufene Kontrakte mit Restmenge (Vorschlag an), dazu Einteilungen (`MDBS`), Belegzeilen (`MSEG`) und Auftragspositionen (`AFPO`) einzeln; Test T76, Auftrag `T76K912950` nicht freigegeben, offene Punkte |
| `zlo03/Z_LO03_MD04_BATCH_FIX31_2026-11-25.abap` | Quelltext des Jobs mit FIX 30 und FIX 31 (Zwischenstand 2026-11-25 12:05) |
| `zlo03/Z_LO03_MD04_BATCH_FIX34_2026-11-25.abap` | Aktueller Quelltext des Jobs mit FIX 30 bis 34, zeichengleich mit T76/100 (zurueckgelesen 2026-11-25 13:10) |
| `zlo03/fix30_31_belege/` | Testlisten des Jobs vorher, nachher, nachher mit Schalter und die geaenderten Materialien (T76, 2026-11-25); Unterordner `p76_2026-11-26/` mit SM37 und SE16-Auszuegen (ZMD04_CALC, EKKO/EKPO/EKAB, MDBS, MBEW, MSEG/MKPF/MVER) der P76-Nachpruefung vom 26.11. |
| `zlo03/BEFUND_SPRACHE_MATERIALANTEIL_2026-11-18.md` | Befund Materialanteil: ZLO03-Anfrage englisch, Einkaufsteile ohne englischen Kurztext fehlten (Meldung Armin 10.08.00); Korrektur im Dashboard `1417a3a`, Vorschlag fuer die ZLO03 |
| `zlo03/FIX25_APP_EXPORT_2026-11-02.md`, `zlo03/Z_ZLO03_TURBO2_FIX25_2026-11-02.abap`, `docs/abap/ZZLO_TOPDOWN_ADD.abap` | ZLO03 FIX 25 und `ZloTopDownSet` fuer den Materialanteil je Produktgruppe (T76 aktiv, `T76K912785`, laut Ingo am 2026-11-02 nach P76 importiert) |
| `docs/EINKAUF_PRUEFUNG_2026-11-05.md` | Funktionspruefung aller Einkauf-Ansichten im Produktivdashboard (05.11.), Fehlerliste F1-F10 |
| `zlo03/BEFUND_EINHEIT_WAFER_2026-11-05.md` | Befund Materialanteil Wafer: `STKO-BMENG` in `Z_ZLO03_TURBO2` ignoriert, Vorschlag FIX 26 (T76 nur gelesen) |
| `saptasks/qm_meldungen/NOTES.md` (Ordner `saptasks/qm_meldungen/`) | `QmMeldungSet` (offene Q1-Meldungen) fuer den Monthly Review: NOTES, Quelltexte vorher/nachher, RFC-Nachbau (T76, `T76K912837`, seit 2026-11-09 in P76) |
| `saptasks/ic_preisfindung/NOTES.md`, `saptasks/ic_preisfindung/PLAN_V1_CUSTOMIZING_2026-11-11.md` (Ordner `saptasks/ic_preisfindung/`) | IC-Preisfindung 1100 → 1200 fuer Fabio: NOTES (Preisliste/Kurs IV, Staffelbasis VOFM 601, V1 Abschnitt 9), `staffelbasis_601.abap`, Plan und Ausfuehrung V1 (`T76K912884`), Tabellenstaende `v1_vorher_2026-11-11/`, `v1_nachher_2026-11-11/` |
| `docs/einkauf_lieferantenbewertung/` | Entwurf Lieferantendashboard V6 vom Einkauf (Demo-HTML, fiktive Daten, 02.11.), beschrieben in `docs/EINKAUF_SITZUNG_2026-10-22.md` Abschnitt 5 |
| `docs/shopfloor_paket_2026-11-01/` | Fabios Paket vom 2026-11-01: Patch 04 (PPD Terminverschiebungen aus den Rueckstandslisten, Schalter `tv_from_rs`), Patch 05 und Config Verkauf (Fiori statt ZC23, Transmitter = TR5 + TX), Schnittstellen-Excel mit J4 |
| `docs/shopfloor_paket_2026-11-13/` | Fabios Paket vom 2026-11-13 (`pakete.zip`, Excel der Teamleiter abloesen): Feedback mit Kontrollwerten je Punkt, Feldliste aller 106 SAP/MES-Felder, ZC22-Abzug 13.11., CE11000-Kontrollwerte November, Patch 08 (CZ aus PPA-Grafik/Forecast), Config-Skripte Module entfernen und Tagesumsatz; eingespielt 13.11., Stand `docs/SHOPFLOOR_2026-10-07.md` Abschnitt 22 |
| `docs/shopfloor_paket_2026-11-27/PLAN.md` | Bauplan zu Fabios Paket 27.11.: Punkt 12 (ZD05-Set ohne Bestell-Pruefung, Fertigungsauftrag als Zugang, Disponenten 001–006) und Punkte 14–20 mit Belegen aus `a2f7c97`, drei Wellen, offene Fragen |
| `docs/shopfloor_paket_2026-11-17/` | Fabios Ergaenzungspaket vom 2026-11-17 (Antworten Anh Nhi und Michael Scalet, Live-Pruefung, Michaels `ProdMengePerDisponent.xlsm` und Screenshots, offene Punkte); dazu unter `auswertung_ingo/` das ausgelesene VBA-Modul (GetData = Prozedur in `TMS_MES`) und die Liste auffaelliger Rueckstandslisten-Eintraege fuer die Dispo; beschrieben in `docs/SHOPFLOOR_2026-10-07.md` Abschnitt 25; unter `2026-11-17_entscheide/` Fabios Entscheide vom 17.11. abends (md, Mailtext, zwei Summen-CSV; Excel, Belege und SAP-Bilder bewusst nicht im Repo) |
| `docs/shopfloor_paket_2026-11-07/` | Fabios Paket vom 2026-11-07: Schnittstellen-Excel und „Was fehlt“, Patch 06 (RS offen nach Abschlussdatum) und 07 (SAP-Werte gesperrt), Config Logistik DW Soll und SEH Tagesmenge; Patch 06 und 07 eingespielt am 09.11., Stand der zwei Config-Wuensche in `docs/SHOPFLOOR_2026-10-07.md` Abschnitt 18 |
| `docs/Shopfloor_SAP_Feldmapping_2026-10-14.xlsx` | Feld-Mapping der 134 Shopfloor-Schnittstellenfelder (SAP/MES, Vorschlag, Selektion, Status) und Disponenten je Abteilung; Quelle fuer `shopfloor_config.json` |
| `.tmp_sap_probe/ddic_lzcode/README.md` | Notiz im SapProbe-Arbeitsordner |

### Benutzerhandbuch

| Datei | Rolle |
| --- | --- |
| `docs/handbuch/README.md` | Benutzerhandbuch: Ablage, Word-Generator, Neuerzeugung, bei der Erarbeitung aufgefallene Widersprueche |
| `docs/handbuch/VORGABE.md` | Schreibvorgabe fuer Handbuchkapitel (Aufbau je Seite, Format fuer den Word-Generator) |
| `wwwroot/handbuch/kapitel/00_einleitung.md` | Kapitel Einleitung und Wegweiser; die Fachkapitel 01 bis 05 stehen oben bei ihrem Themenast |
| `wwwroot/handbuch/kapitel/06_weltlage.md` | Kapitel Weltlage |
| `wwwroot/handbuch/kapitel/07_netzwerk.md` | Kapitel Netzwerk |
| `wwwroot/handbuch/kapitel/08_projekte.md` | Kapitel Trafag Projekte |
| `wwwroot/handbuch/kapitel/09_trafag_reddit.md` | Kapitel Trafag Reddit |
| `wwwroot/handbuch/kapitel/10_operations.md` | Kapitel Operations (Geschaeftsprozess, Shopfloor-Seiten, KPI, Glossar) |
| `wwwroot/handbuch/bilder/` | Bilder des Handbuchs (SVG fuer den Reiter, PNG fuer Word) |
| `Tools/ShopfloorPruefung/` | Shopfloor-Board ohne Browser pruefen: `sfver.js` (Cache-Version in index.html), `sfharness.js` (app.js in Node mit Produktivdaten, nur GET), `LIESMICH.md` |
| `Tools/HandbuchGrafik/` | Prozessgrafik Operations fuer das Handbuch (`operations_prozess.py` -> SVG, `render_png.ps1` -> PNG fuer Word) |

## SAP und ABAP

| Datei | Rolle |
| --- | --- |
| `saptasks/SAP_ARBEITSWEISE_UND_WERKZEUGE.md` | **SAP effizient bedienen: Zugangswege, Skriptbestand, Aktivierungsfallen, Gateway/OData. Pflichtlektuere vor jeder SAP-Aktion, verlinkt aus `router.md` Regel 5 und `docs/rag/init.md`** |
| `saptasks/BERECHTIGUNG_RAHMENVERTRAG_AT_2026-10-13.md` | SAP-Berechtigungsfall Wolfurt (Rahmenvertrag 46010612): Ursache lesend in P76, Strategie fuer Berechtigungsfaelle, Lesewerkzeug P76 |
| `docs/abap/README_LZCODE_WEBSERVICE.md` | ZLO03-Webservice |
| `docs/abap/README_PRODSPARTE.md` | Produktsparten-Provider |
| `docs/abap/README_PRODUCT_GROUP_SAP_ODATA.md` | Produktgruppen per OData, SEGW |
| `docs/abap/README_FIN_ANALYSE_STPRS_JOURNAL.md` | Analysereport STPRS und Journal |
| `docs/abap/README_FIN_JOURNAL_ENTITYSET.md` | Journal-EntitySet CH/AT: Messung auf T76, Fuellgrade, Bauplan |
| `docs/abap/README_ZM_OFFENE_FAUF_BEDARFSVERURSACHER.md` | Report ZM_OFFENE_FAUF: Bedarfsverursacher-Felder, Transport T76K912714, Test, Offenes |
| `docs/abap/ZM_OFFENE_FAUF.abap`, `docs/abap/ZM_OFFENE_FAUF_vorher_2026-10-07.abap`, `docs/abap/ZM_OFFENE_FAUF_vorher_2026-11-03.abap` | Quelltext neu und vorher (Rueckbau; Stand vor dem Umlagerungsbedarf vom 03.11.) |
| `docs/abap/ZFIN_JOURNAL_PRUEFUNG.abap` | Pruefreport dazu, rein lesend |
| `docs/abap/Z_HR_KPI_CONS.abap` | HR-Report von Hand (Ausgangsstand 30.09., aus T76 gelesen) |
| `docs/abap/ZPOWERBI_EINKAUF_MPC_EXT_DEFINE.abap` | Gesamtquelle `DEFINE`: FinanzJournal und HrKpi, aktiv T76 |
| `docs/abap/ZPOWERBI_EINKAUF_DPC_EXT_GET_ENTITYSET.abap` | Gesamtquelle `GET_ENTITYSET`: FinanzJournal und HrKpi, aktiv T76 |
| `docs/abap/ZHR_KPI_MPC_DEFINE_ADD.abap`, `docs/abap/ZHR_KPI_DPC_GET_ENTITYSET_ADD.abap` | nur der HR-Einschub, zum Lesen |
| `docs/abap/ZEINK_KONTRAKT_ADD.abap` | ABAP EinkKontraktSet und EinkMatLzSet (Einkauf, Armin 2026-10-08), T76K912724 + T76K912718 |
| `docs/abap/ZSHOP_ADD.abap` | ABAP ShopZd05Set (ZD05) und ShopAufSet fuer Operations (Shopfloor), Transport T76K912718 |
| `docs/abap/ZSHOP_VERZUG_ADD.abap`, `saptasks/shopfloor_sap/DPC_EXT_GET_ENTITYSET_2026-11-02_verzug_vorher.abap`, `..._neu.abap` | PPD-Verzug wie ZC22 im ShopAufSet (Typ VZ), Auftrag T76K912797 |
| `docs/abap/ZSHOP_RM_ADD.abap` | ABAP ShopRmSet (ZC27-Logik) und ShopProdSet (Istendtermin, Gesamt-/WE-Menge) fuer Operations (Shopfloor), T76K912740 + T76K912738 |
| `docs/SAP_ZRL2_MENGENRABATT_AT_2026-09-30.md` | Konditionsart ZRL2 EkOrg 1200, Transport `T76K912628`, in P76 seit 30.09. |
| `docs/PRODUCT_SPARTEN_MAPPING_2026-05-27.md` | Produktsparten-Mapping |
| `docs/rag/PRODUCT_MAPPING.md` | Produktmapping, Kurzstand |
| `docs/PPWR_MANDANT_100_ANALYSE_2026-08-18.md` | PPWR, aktueller Stand und Mandant 100 |
| `docs/PPWR_SAP_KLASSIFIZIERUNG_ANLAGEPROTOKOLL_2026-08-13.md` | PPWR und Stoffcompliance, fachlicher Katalog |
| `docs/SAP_KALKULATION_RUESTZEIT_BEARBEITUNGSZEIT_ANDREAS_2026-07-30.md` | Ruest- gegen Bearbeitungszeit |
| `spartenlogic/UEBERGABE_PRODUKTSPARTEN_ZUORDNUNG.md` | Uebergabe Spartenzuordnung |
| `saptasks/zzprdat-kontext.md` | ZZPRDAT-Arbeitsstand und Analyseverlauf |
| `saptasks/ZZPRDAT_TRANSPORTPLAN.md` | ZZPRDAT: Transportauftrag T76K912490, Objektliste (seit 2026-11-06 mit den XCO1-Exit-Objekten in Aufgabe T76K912852), Nachtest |
| `saptasks/zzprdat/anzeige_2026-11-05/NOTES.md` | ZZPRDAT: Anzeige des Produktionsdatums im Reiter „TRAFAG Daten“ (`ZXCO1U11`), Entsperren von Georgs Auftrag, Test CO03; im Ordner Quelltexte vorher/nachher und Sperrlisten |
| `saptasks/zzprdat/transport_2026-11-06/` | ZZPRDAT: E070/E071/TLOCK vor und nach dem Buendeln in T76K912490 (keine Markdown-Datei; Beschreibung im Transportplan Abschnitt 1) |
| `saptasks/ZZPRDAT_T76_PROTOTYP_2026-09-03.md` | ZZPRDAT-Prototyp in $TMP (ueberholt) |
| `docs/ZC23_Materialanteil_Formeln_2026-10-15.docx` | ZC23 Materialanteil und Arbeit CZ: Formeln, Beispiel B87813, Bedienung, Grenzen, Pruefung (Word, Generator `.tmp_tools/BuildZc23Formeln`) |
| `saptasks/fiori_zc23/NOTES.md` | Fiori-App ZC23: Stand, Selektion, Transport; im Ordner Generator `erzeugen.py`, `methoden_bauen.py`, MPC/DPC vorher/neu, Struktur-Feldliste, App `webapp/` |
| `saptasks/zeichnungsaenderung/NOTES.md` | Zeichnungsaenderung fuer die MS-Liste der Entwicklung: Befund Simons Excel (Direktzugriff `P76.MARA`/`MAKT`), vorhandene Sets, Entscheid naechtliche SharePoint-Liste, offene Punkte, SAP-Umsetzung `Zeivr` |
| `saptasks/zreichw/NOTES.md` | ZREICHW Reichweitenanalyse: Befund Druck/Spool, Ankreuzfeld „Nur Spoolauftrag“ (`T76K912799`), Test T76, Befunde zur Optimierung; im Ordner Quelltext vorher/neu von `Z_KOI_REICHW_TURBO`, optimierte Kopie `Z_KOI_REICHW_OPT.abap`, Vergleichsreport `Z_KOI_REICHW_VGL.abap` und die am 2026-11-03 uebernommene Fassung `Z_KOI_REICHW_TURBO_schnell_2026-11-03.abap`; Abschnitt 5 Uebergabe, Abschnitt 6 Uebernahme |
| `saptasks/zreichw/werkzeuge/` | SAP-GUI-Hilfsskripte der ZREICHW-Arbeit (SE38 aendern/ersetzen/pruefen/aktivieren, lokale Kopien loeschen, ZREICHW- und Vergleichslauf, SP02) und das Erzeugungsskript der optimierten Kopie |
| `saptasks/rexx_schnittstelle/NOTES.md` | Rexx-Schnittstelle nach SAP (EXPRIS, Paket `Z_HR_PA_REXX`): Objekte, Aenderer, was der Absenz-Import uebernimmt, Folgen fuers HR-Cockpit, Idee eigenes Programm mit Z-Tabelle als Tagesjob, Mails, naechste Schritte |
| `saptasks/rexx_schnittstelle/quelltexte_T76_2026-11-03/` | Quelltexte der EXPRIS-Programme und vier Methoden von `ZCL_HR_PA_INTERFACE_REXX_READ`, aus T76 gelesen |
| `saptasks/gib_dcp/NOTES.md` | GIB Dispo-Cockpit in T76: Bestand Rollen/Transaktionen, Testuser UBIG |
| `saptasks/shopfloor_sap/PLAN_LAYOUTFILTER_2026-11-13.md`, `docs/abap/ZSHOP_LAYOUTFILTER_ADD.abap` | Plan und Zusatz Layoutfilter im SAP: `ShopRmSet` Filter `Matex` (ZC27 `/NIN`), `ShopAufSet` `Sttxt`/`Arbpl`/`Vornr`/`Avo` (ZC22 `/ P00 TX`), ausgefuehrt in `T76K912906` (Ergebnis `NOTES.md` 10); im Ordner vorher/neu-Staende `*_2026-11-13_layout.abap`, Quelltexte `ZPP_RM_MENGEN_T76_2026-11-13.abap` und `Z_MD04_NEXT_OPERATION_T76_2026-11-13.abap`, Messreports `Z_KOI_SHOP_STAT_TEST.abap`, `Z_KOI_SHOP_LAYOUT_TEST.abap` (in T76 geloescht) |
| `saptasks/shopfloor_sap/P76_BEFUND_2026-11-13.md` | P76 nur gelesen (13.11.): ZC22-Standardlayout `/ P00 TX` filtert Status `FREI DRUC RÜCK VOKL*` und Arbeitsplatz M*, ZC27-Standardlayout `/NIN` filtert Material E*/D*/F*/C*; Gegenueberstellung Set/ZC22/Fabio, Nachweis MLE02 644 |
| `saptasks/shopfloor_sap/RUECKSTAND_TERMINE_T76_2026-11-17.md` | T76 nur gelesen (17.11.): woher VF- und WE-Termin der Rueckstandslisten kommen (`/GIB/DC_DATE_AV`/`_GR`, ZC22 `VBBE-MBDAT`/`AFKO-GLTRP`, WEBAZ), Verknuepfung, VkNr = Material, kein passendes OData-Set; offene Fragen an Anh Nhi |
| `saptasks/shopfloor_sap/P76_ABNAHME_2026-11-16.md` | P76 nur gelesen (16.11., nach Import `T76K912906`): Cockpit-Vorschau mit Statusfilter gegen ZC22 im selben Moment, Verzug und Vorrat je Abteilung ohne Abweichung; DW gegen ZC22 ohne Layout gleich, mit Layout 540 Stk. hoeher (Arbeitsplatz M*); Wirkung des M*-Filters; Nachtrag Pruefung nach dem Deploy |
| `saptasks/shopfloor_sap/ZD05_ANALYSE_2026-11-27.md`, `ZMM_CHECK_UMTERMINIERUNG_T76_2026-11-27.abap` | Fabio Punkt 12 (27.11., P76/T76 nur gelesen): warum ZD05-Positionen im Board fehlen (`ShopZd05Set` verlangt Bestell-Zugang nach der Unterdeckung, Report ZD05 wegen toter Pruefung nicht), Zaehlung je Disponent, MD04 je Material; Report-Quelltext aus T76 |
| `saptasks/shopfloor_sap/DPC_EXT_GET_ENTITYSET_2026-11-27_zd05_neu.abap` | ShopZd05Set nach Entscheid Fabio/Marco 27.11.: ohne Bestell-Pruefung, offener Fertigungsauftrag als Zugang, T76K912964, seit 27.11. 14:47 in P76 (NOTES 12) |
| `saptasks/shopfloor_sap/NOTES.md` | Shopfloor-Mengen aus SAP; im Ordner `methoden_bauen.py`, MPC/DPC vorher/neu, Feldlisten `ZSTR_SHOP_RM`/`ZSTR_SHOP_PROD` |
| `saptasks/copa_verkauf/NOTES.md` | `CoPaSumSet`: Verkauf AE und Umsatz IST aus CO-PA (`CE11000`) fuer das Shopfloor-Cockpit, T76 aktiv, Auftrag `T76K912866`, nicht freigegeben (Stand 2026-11-10); im Ordner MPC/DPC vorher/neu, `ZCOPA_SUM_ADD.abap`, Feldliste `ZSTR_COPA_SUM`, `methoden_bauen.py` |
| `saptasks/zc12/PLAN_ZC12_NULLWERT_PERFORMANCE_2026-11-12.md` | ZC12 (`ZM_ABGLEICH_KTSCH`, PM-02): Plan Wert 0 bei gesetztem Haken, Popup-Ausrichtung, Laufzeit; wartet auf Ingos Ja zur Ausfuehrung in T76 (Stand 2026-11-12); im Ordner T76-Abzug, Entwurf und Einspieldatei vom 12.11., `ZM_ABGLEICH_KTSCH_vorher.abap`/`_nachher.abap` und `Z_KOI_SRC_DUMP.abap` |
| `saptasks/fiori_erste_app/NOTES.md` | Erste Fiori-App: Harness, Voraussetzungen, Upload-Wege, Link; Quelle `webapp/` |
| `saptasks/zc23_materialanteil/NOTES.md` | ZC23 Materialanteil: Analyse und Vorschlag; im Ordner Quelltext von ZM03 `ZLO_CALC_CZ_PREISE.abap` (gelesen aus T76) |
| `saptasks/zc23_materialanteil/ZC23_Materialanteil_Beschleunigung_2026-10-19.docx` | Word-Doku: wie der Materialanteil von 47,7 s auf 13,5 s beschleunigt wurde; Generator `word_beschleunigung.js` |
| `saptasks/zm_offene_kdauf/NOTES.md` | ZM_OFFENE_KDAUF beschleunigen: Stand, Ergebnisse und Offenes; im Ordner Original, REF, OPT (zum Zurueckkopieren), CMP, Funktionsgruppe ZKDAUF_PAR (`Z_KDAUF_PAR_RECHNEN.abap`, `LZKDAUF_PARTOP.abap`), Nummerntest `Z_KDAUF_NR_TEST.abap`, Original-Quellen `Z_BASISPREISLISTE.abap`/`LZZLO1*.abap`, Bausteine `teile/`, `bauen.js`, `einspielen.sh`, Laufprotokolle `lauf*.txt`, Tabellenabzug `zpowerbi_opt.csv` |
| `docs/ZZPRDAT_Loesung_2026-09-03.docx` | ZZPRDAT-Loesungsdokument fuer den Fachbereich |
| `docs/ZZPRDAT_Mail_Abnahme_2026-09-04.html` | Anschreiben zur Abnahme, Vorlage fuer den Outlook-Entwurf |
| `docs/GIB_DispoCockpit_DCP_Zusammenfassung_2026-10-19.docx` | Word: GIB Dispo-Cockpit, Modul DCP (Planning), was es macht, Rollout P76, Bezug zum Cockpit (aus oeffentlichen Quellen) |
| `docs/SAP_PS_EINFUEHRUNG_DEMO_2026-10-20.md` | SAP PS: Einfuehrung, Demo in T76 (Projekt, Teilprojekte, Zeitbuchung, CJI3), Befunde, Transaktionen, Fazit |
| `docs/CRM_DYNAMICS365_2026-11-03.md` | CRM Dynamics 365 Sales: Herkunft der Power-BI-Scorecard Opportunity Pipeline, Felder (`ava_sapid`), Zahlen, Idee lesende Anbindung ans Dashboard |
| `docs/SITZUNG_ABSCHLUSSRUNDE_DASHBOARD_2026-11-03.md` | Protokoll Abschlussrunde Dashboard/Data Lake 03.11.: Rueckmeldungen je Bereich, Datenverantwortliche, Auftraege |
| `docs/SITZUNG_SAP_PS_PROJEKTMANAGEMENT_2026-10-29.md` | Sitzung 29.10.: SAP PS und Projektmanagement-Werkzeug (Project Power Pack), Ebenen, offene Fragen, Vereinbarungen, Folgen PM-10/PM-13 |
| `docs/img/ps_demo_2026-10-20/` | 20 Screenshots der PS-Demo in T76 (CJ20N, CJ01, CJ02, CAT2, KB21N, OKKP, ME21N, CJI3; 19-22 Rolle je Zeitbuchung: KL01, KP26, KB21N, CJI3) |

### ZLO03

| Datei | Rolle |
| --- | --- |
| `zlo03/CLAUDE.md` | bereichsspezifische Arbeitsregeln ZLO03 |
| `zlo03/BEFUND_SYSTEMABGLEICH_2026-08-03.md` | ZLO03-Systemabgleich (Stand 2026-10-22 nicht versioniert, nur im Arbeitsbaum) |
| `zlo03/ZM_LZCODE20_OPT_fixes.md` | ZLO03-Codefixes (Stand 2026-10-22 nicht versioniert, nur im Arbeitsbaum) |
| `zlo03/EXKLUSIV_LOGIK_2026-10-08.md` | ZLO03: Bedeutung von „Exklusiv“, Fall B63491 |
| `zlo03/TAGESZEIT_ABHAENGIGKEIT_2026-10-13.md` | ZLO03: Ergebnisse je nach Tageszeit, Jobliste, Kandidaten |
| `zlo03/MK_B63485_FIX12_2026-10-16.md` | ZLO03: MK-Abweichung B63485, Beleg P76, FIX 12 in `Z_ZLO03_TURBO2` |
| `zlo03/FIX19_STOFFCOMPLIANCE_SPALTEN_2026-10-20.md` | ZLO03 FIX 19: Stoff-Compliance-Spalten (RoHS seit 22.10.), Befund je Merkmal (P76 `Z_PACK_REGULATION`), Test T76 |
| `zlo03/FIX20_DOWNLOAD_TXT_2026-10-22.md` | ZLO03 FIX 20: Excel blockiert Text-.xls (ExtensionHardening), Download als .txt, Test T76; Abschnitt 6 FIX 21 (.xlsx) |
| `zlo03/FIX22_DISPO_MATKL_2026-10-29.md` | ZLO03 FIX 22: Top-Down mit Disponent (MARC-DISPO) und Warengruppe (MARA-MATKL), Wunsch Armin, Test T76 |
| `zlo03/FIX23_EINHEIT_STUECKLISTE_2026-10-29.md` | ZLO03 FIX 23: Top-Down Mengen und Stueckkosten in der Stuecklisten-Einheit ueber MARM (Fall H05039 KAR/ST, Meldung Armin), Test T76 |
| `zlo03/FIX24_RUNDUNG_TEXTPOS_DETAILS_2026-10-29.md` | ZLO03 FIX 24: Stueckkosten ungerundet, `p_days` ausgeblendet, Textpositionen nicht im Bedarf, Bottom-Up-Details in Stuecklisten-Einheit, fuenf Testlaeufe T76 |
| `zlo03/FIX26_BASISMENGE_2026-11-05.md` | ZLO03 FIX 26: Positionsmenge durch die Basismenge der Stueckliste (`STKO-BMENG`), Wafer je Chip; Auftrag `T76K912839`, laut Nachtrag am 2026-11-09 von Ingo nach P76 importiert (HW_ZUKAUFSORT 1.27 Mio. statt 957 Mio.) |
| `zlo03/FIX27_ALTE_UND_NEUE_MENGE_2026-11-09.md` | ZLO03 FIX 27: Excel zeigt die alte Menge je Basismenge und zusaetzlich die Menge je 1 Stueck; im selben Auftrag `T76K912839`, in P76 seit 2026-11-09, die Excel-Spalten dort noch nicht geprueft |
| `zlo03/FIX28_SELBSTSTUECKLISTE_2026-11-12.md` | ZLO03 FIX 28: Selbst-Stuecklisten nicht doppelt zaehlen (Meldung Armin 12.11., D13006 = 2; Ursache FIX 2 vom 10.03.2026); Auftrag `T76K912902`, seit 2026-11-12 13:54 in P76 |
| `zlo03/Z_ZLO03_TURBO2_FIX19_2026-10-20.abap` | Quelltext `Z_ZLO03_TURBO2` mit FIX 12 und FIX 19, Stand 20.10. (abgeloest) |
| `zlo03/Z_ZLO03_TURBO2_FIX19_ROHS_2026-10-22.abap` | Quelltext `Z_ZLO03_TURBO2` mit FIX 12 und FIX 19 inkl. Spalte RoHS (abgeloest durch FIX 20) |
| `zlo03/Z_ZLO03_TURBO2_FIX20_2026-10-22.abap` | Quelltext `Z_ZLO03_TURBO2` mit FIX 12, FIX 19 inkl. RoHS und FIX 20 (T76 aktiv seit 22.10.) |
| `zlo03/Z_ZLO03_TURBO2_FIX21_XLSX_2026-10-22.abap` | Quelltext `Z_ZLO03_TURBO2` mit FIX 21 (echtes .xlsx), T76 aktiv seit 22.10., Auftrag T76K912752 |
| `zlo03/Z_ZLO03_TURBO2_FIX22_DISPO_MATKL_2026-10-29.abap` | Quelltext `Z_ZLO03_TURBO2` mit FIX 22 (Top-Down Disponent und Warengruppe), T76 aktiv seit 29.10., Auftrag T76K912777 |
| `zlo03/Z_ZLO03_TURBO2_FIX23_EINHEIT_2026-10-29.abap` | Quelltext `Z_ZLO03_TURBO2` mit FIX 23 (Stuecklisten-Einheit), T76 aktiv seit 29.10., Auftrag T76K912781 |
| `zlo03/Z_ZLO03_TURBO2_FIX24_2026-10-29.abap` | Quelltext `Z_ZLO03_TURBO2` mit FIX 24, T76 aktiv seit 29.10., Auftrag T76K912785 |
| `zlo03/Z_ZLO03_TURBO2_vor_FIX12_2026-10-16.abap`, `zlo03/Z_ZLO03_TURBO2_FIX12_2026-10-16.abap` | Quelltext `Z_ZLO03_TURBO2` vor und nach FIX 12 (T76/P76-Stand 2026-10-16) |
| `zlo03/Z_KOI_VC_TXT_KOPIE.abap`, `zlo03/Z_KOI_VC_TXT_TESTID.abap` | lokale T76-Testreports: Testdaten `ZPOWERBI_VC_TXT` und Testzeile fuer FIX 12 |

## Projekt und Koordination

| Datei | Rolle |
| --- | --- |
| `docs/AGENT_COORDINATION.md` | **vor jeder Arbeit lesen**, Reservierungen und Kurzindex der letzten sieben Tage |
| `docs/AGENT_COORDINATION_HISTORIE.md` | abgeschlossene Koordinationseintraege: Volltext bis 2026-09-29, danach verschobene Kurzindex-Zeilen; Nachschlagewerk |
| `docs/rag/PROJECT.md` | Projektstand, Kurzstand |
| `projektmanagement/PROJEKTSTATUS.md` | Ingos Arbeitspakete `PM-01` ff. |
| `projektmanagement/Wochen_Todo.tsv`, `projektmanagement/Wochen_Todo.xlsx`, `projektmanagement/wochen_todo_xlsx.py` | Aufgabenliste mit Status je Aufgabe (Quelle), erzeugte Excel mit HERMES-Uebersicht, Erzeuger-Skript (auch fuer `Status_kurz.xlsx`); Pflichtnachfuehrung nach `CLAUDE.md` 3 Punkt 3. Seit 2026-11-26 sechs Statuswerte (Offen, In Arbeit, Wartet auf andere, Wartet auf Entscheid, Zurückgestellt, Erledigt), offene und in den letzten 14 Tagen erledigte Zeilen |
| `projektmanagement/Wochen_Todo_Archiv.tsv` | Archiv der Wochen_Todo seit 2026-11-26: erledigte Zeilen, die aelter als 14 Tage sind, gleiche Spalten und Nummern; Nachschlagewerk, wird nicht ins Excel geschrieben |
| `docs/Issue_Log_Konsolidiert_2026-08-12.tsv` | Statusquelle fuer Finance- und Datenpunkte (`ISS-…`), `router.md` Regel 2 |
| `projektmanagement/Status_kurz.tsv`, `projektmanagement/Status_kurz.xlsx` | Status kurz fuer den Chef (Quelle und erzeugte A4-Seite), seit 2026-10-01 |
| `projektmanagement/Vorhaben_HERMES.tsv` | Vorhaben nach HERMES (Stufe, Rollen, Entscheidungspunkte, Ampel), Quelle des Blatts „HERMES Übersicht“ in `Wochen_Todo.xlsx` |
| `projektmanagement/PM-14_Datenqualitaet_Tasks.tsv` | PM-14: 30 Befunde zur Datenqualitaet, wer bereinigt was (Bereich, System, Zustaendigkeit, Status, Fundstelle) |
| `projektmanagement/PM-14_Inventar_Abloesung.tsv` | PM-14: Inventar Power BI, Smartsheet, Excel- und Handablaeufe (abgeloest/parallel/abzuloesen), Stundenspalten zum Schaetzen |
| `Tools/Inventar/Scan-BerichtDateien.ps1`, `Tools/Inventar/README.md` | PM-14: Bericht-Excel und Power-BI-Dateien auf Laufwerken finden, nur Metadaten (Verbindungen, Power-Query-Quellen, Verknuepfungen, Makros) |
| `projektmanagement/PM-14_TrafagProjekte_Import.tsv` | PM-14 als Aufgabenliste im Wochen_Todo-Format (Nr 9101 ff.) fuer den Abgleich im Projekt PM14 in Trafag Projekte |
| `projektmanagement/PM-14_Datenqualitaet_Abloesung.xlsx`, `pm14_listen_xlsx.py` | Excel aus den zwei PM-14-Listen mit Blatt Uebersicht; Erzeuger-Skript (uv-Python mit openpyxl) |
| `docs/INGO_TODOS_180_TAGE_2026-06-18.md` | 180-Tage-Roadmap |
| `docs/UEBERGABE_2026-09-08.md` | Uebergabestand vom 2026-09-09 mit offenen Punkten und Reihenfolge (nicht mehr der aktuelle Einstieg) |
| `docs/ARBEITSSTAND_2026-10-14_15.md` | Zusammenfassung aller Arbeiten vom 14. und 15.10.2026 mit Stand je Punkt, offenen Fragen an Fabio und offenen Punkten bei Ingo |
| `docs/THEMENLANDKARTE_2026-10-15.svg` | Themenlandkarte: Datenquellen, neun Themenbereiche mit Abhaengigkeiten und offenen Blockern, Ansprechpartner, gemeinsame Grundlagen; Generator `projektmanagement/themenlandkarte.py` |
| `docs/LOESUNGSLANDKARTE_2026-10-27.html` | Loesungslandkarte (interaktiv, im Browser oeffnen): alle gebauten Loesungen von der Quelle bis zur Nutzung, SAP-Eigenentwicklungen und Werkzeuge, Zusammenhaenge per Klick; Textfassung in `docs/rag/ARCHITECTURE.md` Abschnitt Gesamtlandkarte |
| `docs/HR_EINKAUF_REVIEW_2026-09-29.md` | HR- und Einkaufscockpit Konsistenzreview vom 29.09. (Codex) mit lokalem Reparaturstand |
| `docs/MD_KONSISTENZPRUEFUNG_2026-09-29.md` | Markdown-Konsistenzpruefung vom 29.09. (Codex), Befunde am selben Tag behoben; Nachpruefungen vom 29.10. und 12.11. in der Datei (am 12.11. waren die Befunde 13 und 15 erneut eingetreten) |
| `docs/MD_KONSISTENZPRUEFUNG_2026-11-12.md` | Doku-Pruefung aller Markdown-Dateien vom 2026-11-12: Vorgehen, Zahl der Befunde, offene Entscheide |
| `docs/CODE_REVIEW_2026-11-12.md` | Code-Review des Anwendungscodes vom 2026-11-12: 13 Befunde nach Schwere (4 hoch, bestaetigt), Finance_All getrennt, nicht Angesehenes; nichts geaendert |
| `docs/CODE_REVIEW_2026-11-20.md` | Code-Review 2 vom 2026-11-20 auf Stand `ad4f437`: Stand der 13 Befunde vom 12.11. (1 erledigt, 10 bestaetigt offen, 2 nicht erneut geprueft), 5 neue hohe Befunde (Secrets-Export, Shopfloor-XSS, HR-Sets ohne Berechtigungspruefung, FinanzJournalSet ohne Pflichtfilter, P76-Werkzeug) und 3 erweiterte, Messwerte Clean Code und Tests, Doings und Entscheide; am Code nichts geaendert |
| `docs/UEBERGABE_2026-11-23.md` | Uebergabe 23.11.2026 nach Chatende: Code-Review 2, Einkauf-Tempo (deployed `155276e`, nicht im Hauptzweig), ZLO03 FIX 29 (in P76), offene Punkte und erste Schritte |

## Archiv — kein Sollstand

Diese Dateien beantworten **keine** Statusfrage. Sie belegen, was zu einem Zeitpunkt galt.

| Datei | Rolle |
| --- | --- |
| `docs/archiv/README.md` | Uebersicht der Archive und der nur noch in Git vorhandenen Dateien |
| `docs/archiv/LASTCHANGE_ARCHIV_2026-08-01_bis_2026-09-30.md` | Abschnitte aus `lastchange.md` 2026-07-30 bis 2026-09-30, verschoben 2026-10-22 |
| `docs/archiv/DEPLOYMENT_KURZSTAND_ARCHIV_bis_2026-10-12.md` | Kurzstand-Eintraege aus `docs/rag/DEPLOYMENT.md` 2026-08-03 bis 2026-10-09, verschoben 2026-10-22 |

**Nur noch in Git** (geloescht am 2026-09-01 in `835b317`, vermutlich versehentlich; Entscheid Ingo
2026-10-22: nicht wiederherstellen; Abruf `git show 835b317^:TrafagSalesExporter/docs/raw_md_archive/<Datei>`):
`LASTCHANGE_ARCHIV_bis_2026-07-12.md`, `LASTCHANGE_ARCHIV_2026-07-13_bis_2026-07-30.md`,
`RAG_ROUTER_ARCHIV_2026-07-31.md`, `RAG_KURZDATEIEN_ARCHIV_ueberholte_eintraege.md`,
`HISTORY_CANONICAL.md.raw`, `original_history_raws.zip`. Inhalt je Datei in `docs/archiv/README.md`.

## Ausserhalb der Fachdokumentation

| Datei | Warum hier |
| --- | --- |
| `whisper/README.md`, `whisper/ANLEITUNG.md`, `whisper/HANDOFF.md` | Transkriptionswerkzeug (Whisper Studio), kein Projektwissen; Quellen und Doku seit 2026-10-22 versioniert, Laufzeitdaten (`python/`, `cache/`, `llm/`, `input/`, `output/`) nicht. Technischer Stand in `HANDOFF.md` |
| `Tools/BahnmarktDeWorkbook/README.md`, `Tools/BahnWorkbookDb4/README.md`, `Tools/DeCustomerBackfill/README.md`, `Tools/DeCustomerMapping/README.md`, `Tools/Qdrant/README.md` | Bedienungsanleitungen der Werkzeuge, kein Fachstand |
| `Tools/Qdrant/suche_server.py`, `Tools/Qdrant/Start-Suche.ps1` | Doku-Suche im Browser ueber den Qdrant-Index (seit 2026-11-26, <http://127.0.0.1:6340/>), beschrieben in `Tools/Qdrant/README.md` Abschnitt 8 |
| `whisper/python/Lib/site-packages/**` | Fremdcode, 33 Lizenz- und Vorlagendateien |

## Am 2026-08-17 zusammengefuehrt und geloescht

41 Dateien sind in 11 neue Dateien aufgegangen. Ihr Inhalt ist vollstaendig erhalten, ihre
Historie ueber `git log --follow` weiter erreichbar.

| Neue Datei | Ersetzt |
| --- | --- |
| `docs/FINANCE_STANDARDKOSTEN.md` | `FINANCE_STANDARDKOSTEN_2026-07-14`, `..._ARBEITSNOTIZ_2026-07-17`, `..._SITZUNG_ANDREAS_2026-07-27`, `FINANCE_ANDREAS_BESCHLUSS_LOKALE_STANDARDKOSTEN_2026-08-11`, `FINANCE_CHAT_2026_LUECKE_ROOTCAUSE_2026-07-28` |
| `docs/FINANCE_SUPPLIER.md` | `FINANCE_SUPPLIER_LUECKE_ANALYSE_2026-07-28`, `FINANCE_SUPPLIER_HANDOFF_2026-08-11`, `FINANCE_SUPPLIER_FALLBACK_UMSCHALTER_2026-08-11`, `SUPPLIER_LAENDERSTATUS_CH_AT_PRUEFUNG_2026-08-11` |
| `docs/FINANCE_JOURNAL.md` | `FINANCE_B1_JOURNAL_IMPORT_2026-07-14`, `FINANCE_JOURNAL_SAP_ODATA_SPEZ_2026-07-14` |
| `docs/QUELLSYSTEME_SAP_B1.md` | `FINANCE_SAP_B1_KONNEKTOREN_ANDREAS_2026-07-01` |
| `docs/FINANCE_FELDLUECKEN.md` | `FINANCE_FELDLUECKEN_MAILS_2026-07-31`, `FINANCE_FELDLUECKEN_STANDORTE_2026-07-30`, `FINANCE_DATENLUECKEN_ANDREAS_2026-07-28` |
| `docs/STANDORT_ES_SAGE.md` | `SAGE_SPAIN_EXPORT_2026-05-05` (Wurzel), `SAGE_SPAIN_RCLONE_UPLOAD_GUIDE_2026-06-03`, ES-Teil aus `FINANCE_BACKFILL_UK_ES_2026-07-28` |
| `docs/STANDORT_DE_ALPHAPLAN.md` | `ALPHAPLAN_DISCOVERY_EXPORTER_GUIDE_2026-06-08`, `ALPHAPLAN_SQL_RCLONE_KONZEPT_DE_2026-06-08` |
| `docs/EINKAUF_ANFORDERUNGEN_HISTORIE.md` | `PURCHASING_DASHBOARD_KORREKTUREN_2026-07-06`, `..._VORBEREITUNG_INGO_2026-07-09`, `..._UMSETZUNGSPLAN_MARCO_2026-07-09`, `..._REVIEW_MARCO_2026-07-10`, `..._WUENSCHE_EINKAUF_2026-07-23`, `..._WUENSCHE_EINKAUF_2026-07-30` |
| `docs/HR_KPI.md` | `HR_KPI_NACHDOKU_2026-05-13`, `HR_KPI_KORREKTUREN_2026-07-06`, `HR_KPI_FEIERTAGE_FILTERTEST_2026-08-06` |
| `docs/DEPLOYMENT.md` | `DEPLOYMENT_IIS_HANDOFF_2026-05-19`, `DEPLOY_KONSOLE_2026-08-07`, `DEPLOY_GESAMTSTAND_2026-08-11`, `LOCAL_DEV_SERVER_UEBERGANG_2026-05-21` |
| `docs/PAUSENSPIEL.md` | `PAUSENSPIEL_DROHNEN_KONZEPT_2026-08-07`, `PAUSENSPIEL_STUFE1_2026-08-07` |
| `router.md`, `docs/router/*`, `baum.md` | `RAG_ROUTER.md`, `RAG_DETAIL_INDEX.md`, `MD_DOKUMENTENSTATUS_2026-05-20.md` |

Ersatzlos entfernt, weil der Inhalt in einer aktuellen Datei aufgegangen ist:
`FINANCE_IMPORTPRUEFUNG_2026-07-29` (Betriebsfallen nach `docs/rag/MANUAL_IMPORT.md`),
`FINANCE_ISSUE_LOG_ANDREAS_2026-07-28` (fuehrend ist die TSV),
`FINANCE_BACKFILL_UK_ES_2026-07-28` (UK-Teil ueberholt),
`CODEX_ANWEISUNG_FINANCE_DATEN_HEARTBEAT_2026-07-13` (umgesetzt).
