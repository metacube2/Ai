# Unterrouter Plattform

Zurueck: `router.md`. Stand: 2026-11-12 (Doku-Pruefung: Deploy-Verweise auf `CLAUDE.md` Abschnitt 5, Operations ohne Login, SapProbe-Start, Tempo, Groesse der Datenbank, fehlende Tabelleneintraege; am selben Tag Abschnitt „Standort Bubikon: WLAN `trafag-802.1x-tel` und MES-Netzausfaelle“, offen); davor 2026-10-27 (Architektur mit Gesamtlandkarte); davor 2026-10-14.

Architektur, Deployment, Admin, Requirements, Werkzeuge, Serveranalyse, Outlook-Grenzen,
Arbeitsplatzleistung und WLAN-Aussetzer, Tempo der Webapp.

## Dateien

| Bedarf | Datei |
| --- | --- |
| **Datenverantwortung (Dataowner)**: Seite `/datenverantwortung`, Datentopf, Verantwortlich, Stellvertretung, Key User, Status; Bearbeiten mit Admin-Login; Startbelegung aus der Abschlussrunde 03.11. | `docs/SITZUNG_ABSCHLUSSRUNDE_DASHBOARD_2026-11-03.md` Abschnitt 6, `Services/DataOwnerRules.cs` |
| **Deploy-Ablauf (gueltig): nur mit dem Werkzeug `DeployHeadless`, Vorschritte, Monitor-Fenster, Wochensicherung; aktuell verifizierter Produktivstand** | `CLAUDE.md` Abschnitt 5, `docs/rag/DEPLOYMENT.md` (oben „Deploy-Ablauf seit 2026-10-13“, darunter der Kurzstand) |
| Server und Pfade, Aufbau der Deploy-Konsole, die vier Fallen im Publish, Sicherungsmessungen (Hintergrund; der Ablauf dort ist ueberholt und seit 2026-11-12 so markiert; bis dahin hiess diese Zeile „Verfahren, Deploy-Konsole, die vier Fallen“) | `docs/DEPLOYMENT.md` |
| **Tempo der Webapp: sofort sichtbare Oberflaeche, Messung aller Seiten, `/einkauf` 100 s, Management-Cockpit 41 s (Wechselkurse je Zeile per SQL)** *(Das ist die Ausgangsmessung vom 2026-09-28; laut Abschnitt 0 der Datei seit demselben Tag 13:32 produktiv verbessert: Server-Einkaufsberechnung 104,7 s auf 24,4 s, Cockpit lokal 41 s auf 3,3 s. Seit 09.10. wieder rund 100 bis 150 s, und der Einkauf-Delta war ein verkappter Full Load von 90 Minuten; Befund und Umbau 2026-11-23 in Abschnitt 11.)* | `docs/PLATTFORM_TEMPO_2026-09-28.md` |
| **NuGet-Sicherheitsbefund und Updatepfad** | `docs/NUGET_SICHERHEIT_2026-09-01.md` |
| Architektur, Kurzstand; seit 2026-10-27 mit Gesamtlandkarte aller gebauten Loesungen (Quelle, Anbindung, Daten, Modul, Nutzung) | `docs/rag/ARCHITECTURE.md`, interaktiv `docs/LOESUNGSLANDKARTE_2026-10-27.html` |
| Admin-Bereich, Kurzstand | `docs/rag/ADMIN.md` |
| Admin-Bereich und Startseite | `docs/ADMIN_BEREICH_STARTSEITE_2026-05-21.md` |
| Zusammenfuehrung der Admin-Menues | `docs/ADMIN_MENUE_ZUSAMMENFUEHRUNG_2026-08-11.md` |
| Gesamtfunktionalitaet, reverse-engineered | `docs/REQUIREMENTS.md` |
| Datenquellen und Firewall-Ziele des Servers `tragvapp401` (Stand 2026-09-10, aus der produktiven Konfiguration gelesen, ohne Zugangsdaten) | `docs/DATENQUELLEN_FIREWALL_TRAGVAPP401_2026-09-10.md` |
| Diagramme und technische Einordnung | `docs/PROGRAMM_DIAGRAMME.md` |
| Projektstand, Kurzstand | `docs/rag/PROJECT.md` |
| Pausenspiel (Nebenfeature, Reiter ausgeblendet) | `docs/PAUSENSPIEL.md` |
| **Weltlage** (seit 2026-10-06 unter Finance Cockpit, hinter Finance-Passwort): Radar je Abteilung, Länder, Rohstoffe und Währungen, Ereignisse; externe Quellen ohne Anmeldung (GDELT, FRED, Eurostat, IMF, EZB), Firewall-Zustand je Quelle, Rechenregeln | `docs/WELTLAGE_2026-10-05.md` |
| **Reiter Benutzerhandbuch**: betriebswirtschaftliches Handbuch aller Module (Wozu, Lesart, Rechnung, Einsatz je Rolle), Word im Trafag-CI, Quelle `wwwroot/handbuch/kapitel`, Generator, Neuerzeugung | `docs/handbuch/README.md`, Schreibvorgabe fuer Kapitel `docs/handbuch/VORGABE.md` |
| **Reiter Netzwerk**: Netzkarte, Verfuegbarkeit, Netz oder Daten, Sicherheit, Active Directory, AD-Infrastruktur, Gruppenrichtlinien, DNS, Verlauf, Migration, Bericht, Arbeitsplaetze; Schutzregeln fuer Pruefungen und AD | `docs/NETZWERK_2026-10-02.md` |
| **SoSafe Analytics** (Netzwerk > SoSafe Analytics, `/sosafe`, seit 2026-12-01): Phishing-Simulation auswerten, Vorgesetzte, Mails (Microsoft Graph mit Zertifikat, `Services/Mail/GraphMail.cs`, Werte nur auf dem Server; seit 02.12. Versand echt ueber Outbox, Klick-Stufen ab Stichtag 02.12.2026, fruehere Klicks, vorerst ohne HR-Kopie; Reiter als Unterpunkte `/sosafe/{reiter}`), Statistik; Modul `Modules/SoSafe/`, eigenes Login; Anleitung Wochenversand als PDF in Ingos Downloads | `docs/SOSAFE_ANALYTICS_2026-12-01.md` |
| **Reiter Operations (Shopfloor)**: PPA-Shopfloor im Cockpit (Route `/operations`, seit 2026-10-14 Unterreiter Operations > Shopfloor), C#-Port des Python-Backends, ~~Zugriff nur fuer freigegebene Windows-Konten (`Shopfloor:AllowedUsers`/`OpenForAll`)~~ *(ueberholt am 2026-10-16: fuer alle Windows-Benutzer ohne Login offen, `Shopfloor:OpenForAll = true`; der Admin-Schalter „Operations: Login nötig“ haette Vorrang, dann gilt wieder Login `operations` oder ein Konto in `Shopfloor:AllowedUsers`; Abschnitt 3 der Datei)*, Datenbank `shopfloor\shopfloor.db`, Push-Schnittstelle mit Token, Feld-Mapping SAP/MES | `docs/SHOPFLOOR_2026-10-07.md` |
| **Nutzung des Dashboards**: Befund geringe Nutzung (2026-10-14), Ursachen, Massnahmen, anonyme Nutzungsmessung (Admin > Nutzung) | `docs/NUTZUNG_2026-10-14.md` |
| **Operations > KPI**: Liefertreue OTD / OTIF / OTP der Trafag AG (Spezifikation Fabio 2026-10-14), Abruf aus den CDS-Services, Ausschlusstabelle, Abnahmewerte; Rubrik Kunden (2026-11-02, Abschnitt 5) | `docs/OPERATIONS_KPI_2026-10-14.md` |
| **Reiter Trafag Projekte**: Projektmanagement wie Jira/Trello/Planner (Route `/projekte`); seit 2026-10-29 auch Smartsheet-Ansicht (Raster & Gantt mit Abhaengigkeiten), Risiken mit Franken, Projektstrukturplan fuer SAP, Decision Log, Vorlagen Produktentwicklung/IT-Projekt, Uebernahme der Vorhaben; ersetzt seit 2026-10-09 die Poor Man's Project Management Suite; seit 2026-10-13 private Projekte (nur Team, auch keine Admins), Rolle Leser und Abgleich der Wochen_Todo per TSV-Upload; Board, Backlog und Sprints, Liste, Zeitachse, Kalender, Diagramme, Meine Aufgaben; alle sehen, Mitglieder bearbeiten | `docs/TRAFAG_PROJEKTE_2026-10-09.md` |
| **Reiter Trafag Reddit**: internes Forum (Route `/forum`) fuer alles ohne Platz in SharePoint, Communities, Abstimmen, Fragen mit akzeptierter Antwort, Tags, Reputation, Windows-Name als Autor, fuer alle sichtbar | `docs/TRAFAG_REDDIT_2026-10-09.md` |
| ccusage installieren und nutzen | `docs/CCUSAGE_INSTALL_ANLEITUNG.md` |
| Berndeutsch (Sprache `gsw`) in der Oberflaeche: Schreibweise und Glossar | `docs/UI_BERNDEUTSCH_GLOSSAR.md` |
| Doku-Suche Qdrant (MCP-Werkzeug `qdrant-find`): Aufbau, taeglicher Gebrauch, Reindex | `Tools/Qdrant/README.md` |
| Inventar-Scan Bericht-Excel und Power-BI-Dateien (PM-14) | `Tools/Inventar/README.md` |
| Whisper-Transkription (lokales Werkzeug im Ordner `whisper/`, nicht Teil der App) | `whisper/README.md`, `whisper/HANDOFF.md` |

## Live-Werkzeuge

### SAP ERP: SapProbe

Ort `.tmp_sap_probe/`, Start ueber `.tmp_sap_probe/RunSapProbe.ps1 <befehl>` (ohne Passwortabfrage, wenn eine Ablage
existiert; die Ablage gibt es nur fuer T76). *Bis 2026-11-12 stand hier `.tmp_sap_probe/RunSapProbeInteractive.ps1 <befehl>`; das ist laut
`saptasks/SAP_ARBEITSWEISE_UND_WERKZEUGE.md` die aeltere Fassung mit Fenster und Passworteingabe.*
Default `travt762.sap.trafag.com`, SID `T76`, Client 100 — Produktion `travp762` nur
bewusst per `--ashost`. Passwort interaktiv oder ueber `SAP_NCO_PASSWORD`, **nie** in Doku
oder Git.

| Befehl | Zweck |
| --- | --- |
| `system-info` | Verbindung und System pruefen |
| `table-read` | Tabelleninhalte lesen |
| `table-fields`, `field-exists` | DDIC-Felder und Datenelemente pruefen |
| `function-info`, `function-search`, `rfc-call` | RFC-Bausteine untersuchen und aufrufen |
| `abap-read`, `abap-check` | ABAP lesen und im System syntaxpruefen |
| `abap-write`, `abap-activate` | schreiben und aktivieren, nur mit `--confirm-write` |

Grenzen: DDIC-Strukturen bleiben manuell in SE11, globale Klassen in SE24/ADT,
Gateway-Modell und EntitySets in SEGW. SapProbe verifiziert SAP-Fakten, ersetzt diese
Oberflaechen aber nicht.

*(Ueberholt, markiert 2026-11-12: Diese Grenzen gelten nur fuer SapProbe selbst. Ueber die ferngesteuerte SAP-GUI-Sitzung
(GUI-Scripting, Skripte in `.tmp_sap_probe/`) laeuft die SAP-Arbeit laut `saptasks/SAP_ARBEITSWEISE_UND_WERKZEUGE.md`
Abschnitt 0 „ohne einen einzigen Klick“, auch Anlegen und Aktivieren. Fuehrend fuer alle SAP-Werkzeuge und ihre Grenzen ist
diese Datei, Einstieg `docs/router/sap.md`; Passwort- und Schreibregeln stehen dort.)*

### Outlook: was ueber COM geht und was nicht

Am 2026-09-04 an Ingos Arbeitsplatz gemessen. `New-Object -ComObject Outlook.Application`
verbindet sich, und ein Entwurf laesst sich anlegen:

| Vorgang | Ergebnis |
| --- | --- |
| `CreateItem(0)`, `Save()` in `GetDefaultFolder(16)` | funktioniert, der Entwurf erscheint in „Entwuerfe" |
| `.Subject` setzen | funktioniert, Umlaute inbegriffen |
| `.Attachments.Add(<Pfad>)` | funktioniert |
| `.Body` oder `.HTMLBody` **setzen** | **wird stillschweigend verworfen**, die Rueckmessung liefert 0 Zeichen — ohne Fehler und ohne Dialog |
| `.PropertyAccessor` | ist `null`, nicht nutzbar |
| `.GetInspector.WordEditor` | kennt `Content.Text` nicht |
| `Session.OpenSharedItem(<eml>)` | blockiert ohne Rueckmeldung, laeuft in die Zeitgrenze |

Vermutlich eine DLP- oder Sicherheitsrichtlinie, die den Nachrichtentext schuetzt. **Der
brauchbare Weg** ist deshalb: Entwurf mit Betreff und Anhang per COM anlegen, den Text als
HTML-Datei danebenlegen und beim Versand einmal hineinkopieren. So entstanden
`docs/ZZPRDAT_Mail_Abnahme_2026-09-04.html` und der zugehoerige Entwurf. Wer das nicht
weiss, baut den Text dreimal ueber COM und wundert sich, dass der Entwurf leer bleibt.

### SAP B1/HANA: HanaQ

Lokaler Helfer `.tmp_tools/HanaQ/`, braucht den SAP-HANA-.NET-Client. Aufruf
`HanaQ.exe <TSC> <sqlFile> [dbPath]`. Verbindung, Schema und Credentials werden aus
`Sites`, `SourceSystemDefinitions` und `HanaServers` der lokalen SQLite-Kopie aufgeloest —
**keine Passwoerter in SQL-Dateien**. Guardrail: nur `SELECT`/`WITH`, Platzhalter `{schema}`.

Zwei Messfallen:

- Prozentangaben immer auf die fachliche Grundgesamtheit filtern, etwa aktive Lagerartikel
  statt aller `OITM`-Zeilen.
- `LIKE 'U_%'` matcht wegen des Platzhalter-Unterstrichs auch `UserSign`. Fuer UDF-Spalten
  `LIKE 'U\_%' ESCAPE '\'` schreiben. Schemavergleiche in `SYS.TABLE_COLUMNS`
  case-insensitiv, weil Schemanamen je Standort unterschiedlich geschrieben sind
  (`TRAFAG_LIVE` gegen `it01_p`).

### Standorte, die nur der Server erreicht: Serveranalyse

Zweck: lesende Abfragen gegen Systeme, die der Entwicklungsrechner nicht erreicht, etwa
Indiens HANA `20.197.20.60:30015`.

**Ausgefuehrt wird von der laufenden Anwendung**, nicht von einem Werkzeug auf dem Server:
`Services/ServerAnalysisBackgroundService.cs` prueft alle 20 Sekunden, ob im
Anwendungsordner `_analysis/run.trigger` liegt, arbeitet dann `_analysis/sql/*.sql` ab und
schreibt nach `_analysis/results`.

Grund fuer diesen Umweg: Auf `tragvapp401` sind `Invoke-Command`, `schtasks` und `C$`
gesperrt und es gibt keinen RDP-Zugang; der Share ist aber beschreibbar. Mit dem
Aliasnamen `trch-webapp-bidashboard` scheitert schon Kerberos.

Fernbedienung: `docs/analyse/Run-ServerAnalysis.ps1 -Action Run | Fetch | Clean`.
Abfragen in `docs/analyse/sql/`, Belege in `docs/analyse/ergebnisse/`.

Regeln fuer SQL-Dateien: Dateiname beginnt mit dem TSC (`TRIN__01_...`), Statementtrenner
ist eine Zeile ab `;;`, nur `SELECT`/`WITH` (`Services/ReadOnlySqlGuard.cs`), Platzhalter
`{schema}`, maximal 500 Zeilen je Statement. **Zwei Bindestriche als Zeichenkettenliteral
sind nicht moeglich** — sie gelten als Kommentar und der Guardrail lehnt ab.

### Grosse Auswertungen: die Produktivdatenbank vorher lokal kopieren

Die produktive SQLite liegt auf der Freigabe `BiDashboard$` des Servers
`trch-webapp-bidashboard.trafagch.local`, Datei `trafag_exporter.db`, und ist rund
360 MB gross *(Stand 2026-09-08; am 2026-10-14 war die Sicherung rund 615 MB gross, `docs/rag/DEPLOYMENT.md`)*. Jeder Blockzugriff laeuft ueber SMB, und SQLite liest bei einem
`GROUP BY` ueber eine grosse Tabelle sehr viele einzelne Bloecke. Das schlaegt brutal
durch.

Am 2026-09-08 an `Finance_All` gemessen, `FinancialJournalEntries` mit 469'629 Zeilen:

| Lauf | direkt ueber die Freigabe | mit lokaler Kopie |
|---|---:|---:|
| gekuerzt, 30 Tage im Detailblatt | **10 min 21 s** | **49 s** |
| vollstaendig | ueber 10 min | **4 min 10 s** |

Die gekuerzte Fassung schrieb nur ein Zwanzigstel der Detailzeilen und war trotzdem
genauso langsam. Damit ist belegt: **nicht das Schreiben der Excel bremst, sondern das
Lesen ueber das Netz.** Die Summenblaetter gehen ueber die ganze Tabelle, und genau die
kosten die Zeit.

Die Kopie selbst dauert unter einer Minute und amortisiert sich ab dem ersten
Tabellenscan. `Tools/FinanceAll/finance_all_xlsx.py` hat dafuer den Schalter `--lokal`;
wer ein eigenes Auswertungsskript baut, macht es genauso.

Zwei Punkte dazu:

* **Nur lesend, und die Kopie danach wegwerfen.** Das Skript legt sie unter `%TEMP%` an
  und raeumt sie am Ende weg. Eine liegengebliebene Kopie ist ein veralteter
  Produktivstand, auf den irgendwann jemand hereinfaellt.
* **Fuer kleine Abfragen lohnt es nicht.** `SqlQ` gegen die Freigabe ist fuer ein paar
  tausend Zeilen voellig in Ordnung. Die Kopie lohnt ab dem Punkt, wo ein voller
  Tabellenscan oder mehrere Aggregationen im Spiel sind.

## Arbeitsplatz Ingo: wenn die Anzeige zaeh wird

Gemessen am 2026-09-11 auf `NB61258` (Lenovo 20Y1, Ryzen 7 PRO 4750U, 37,7 GB RAM,
Samsung 970 PRO NVMe). Ingo meldete, die Anzeige sei traege und Programme reagierten
verzoegert, "wie wenn eine alte HDD drin waere". Die Vermutung lag damit auf Datentraeger
oder Arbeitsspeicher. **Beides war es nicht**, und genau deshalb steht die Messung hier:
Wer beim naechsten Mal wieder bei CPU und SSD anfaengt, verliert dieselbe Stunde.

Was die Messung ergab:

| Geprueft | Ergebnis |
|---|---|
| CPU unter Dauerlast, zwoelf Laeufe | 0,55 s je Lauf, 2 % Abweichung, also kein Throttling |
| Arbeitsspeicher | 24,8 GB frei, Auslagerungsdatei mit 0 MB unbenutzt |
| NVMe sequenziell | 833 MB/s schreiben, 1667 MB/s lesen |
| NVMe viele kleine Dateien | 0,6 ms je Datei im Temp-Ordner |
| Gesamtauslastung | CPU im Mittel 15 %, kein auffaelliger Prozess |
| **Externer Monitor** | **2310 x 990 bei 60 Hz** |

Der externe Philips 345E2 lief auf **2310 x 990**. Diese Aufloesung steht **nicht** in der
EDID-Liste des Monitors; dort ist **3440 x 1440** die hoechste, und der Treiber bietet sie
mit **75 Hz** an. 2310 x 990 kam also aus dem AMD-Treiber als benutzerdefinierter,
skalierter Modus. Damit skalierte die Grafikeinheit jedes einzelne Bild auf die native
Panelgroesse hoch, und das bei 60 statt 75 Hz.

Das erklaert den Befund vollstaendig: Die Vega-Grafik sitzt in der CPU und teilt sich den
Arbeitsspeicher, also schlaegt jede zusaetzliche Skalierung auf den Bildaufbau **aller**
Fenster durch. Im Taskmanager sieht das harmlos aus, weil es Latenz im Compositor ist und
keine Rechenlast. Wer nur auf die CPU-Anzeige schaut, sucht an der falschen Stelle.

Der Datentraeger-Leerlauf ("Festplatte ausschalten nach") sieht mit 30 Sekunden zwar
aggressiv aus, ist aber **keine Erklaerung**: Der Wert steht im ausbalancierten Plan
genauso, gilt fuer NVMe ohnehin nicht, und die gemessene Zugriffszeit widerlegt ihn.

Ein zweiter Befund betraf den Energieplan. Aktiv war ein selbst angelegter
"Benutzerdefinierter Energiesparplan 1" mit **minimalem Prozessorzustand 100 %** statt der
ueblichen 5 %. Das haelt den 15-Watt-Chip dauerhaft auf vollem Takt, kostet Waerme und
Luefter und nimmt thermische Reserve weg. Ursache der Traegheit war es an diesem Tag nicht,
eine Fehleinstellung aber schon.

**Behoben am 2026-09-11:** Ingo hat die Aufloesung auf 3440 x 1440 gesetzt und auf den von
der IT bereitgestellten Plan **"TRAFAG AG"** umgeschaltet, womit der minimale
Prozessorzustand wieder bei 5 % liegt. Beides nachgemessen und bestaetigt, die Anzeige
laeuft seitdem fluessig. **Offen geblieben ist die Bildwiederholrate**, sie steht weiterhin
auf 60 Hz, obwohl der Monitor 75 Hz anbietet.

### Die native Aufloesung macht die Schrift klein, und die DPI-Falle dahinter

Nach der Umstellung war die Schrift auf dem 34-Zoll-Panel kaum noch lesbar. Das ist die
erwartbare Folge, denn 3440 x 1440 auf 34 Zoll sind rund 110 Bildpunkte je Zoll, und
Windows empfiehlt dort **100 %**. Erhoeht man die Skalierung, bleibt das Bild scharf und
alles wird trotzdem groesser; eine niedrigere Aufloesung waere der falsche Weg zurueck.

Die Falle: Skalierung ist **pro Bildschirm** eingestellt, und in der Windows-Anzeigeseite
wirkt der Schieber immer nur auf den gerade ausgewaehlten Bildschirm. Ingo hatte die
Skalierung bereits erhoeht, sie landete aber auf dem internen Notebookdisplay, das damit
auf 175 % stand, waehrend der Philips unveraendert auf 100 % blieb. Gemessen sah das so
aus:

| Bildschirm | empfohlen | war eingestellt | maximal |
|---|---|---|---|
| `\.\DISPLAY1`, internes Panel | 150 % | 175 % | 175 % |
| `\.\DISPLAY2`, Philips 345E2 | 100 % | **100 %** | 225 % |

Gesetzt wurde der Philips danach auf **150 %**. Der logische Arbeitsbereich betraegt damit
2293 x 960 und ist immer noch breiter als ein gewoehnlicher Full-HD-Bildschirm.

Ausgelesen und gesetzt wird das ohne Klick ueber `QueryDisplayConfig` und
`DisplayConfigGetDeviceInfo` beziehungsweise `DisplayConfigSetDeviceInfo` aus `user32.dll`,
mit den undokumentierten Informationstypen **-3 zum Lesen und -4 zum Schreiben**. Der Wert
ist **relativ zur Empfehlung**, nicht absolut: Die Stufenliste lautet
100/125/150/175/200/225/250/300/350/400/450/500, und `min` gibt an, wie viele Stufen die
Empfehlung ueber dem Minimum liegt. Aus `-min` ergibt sich der Index der Empfehlung, aus
`-min + cur` der aktuelle Wert. Die Aenderung wirkt sofort, ohne Abmeldung und ohne
Neustart.

Zwei Stolpersteine, die dabei Zeit gekostet haben:

* Der Aufruf braucht die **Source**-Kennung aus `path.sourceInfo`, nicht die Target-Kennung.
* In PowerShell liefert der Zugriff auf ein verschachteltes Strukturfeld eine **Kopie**.
  `$s.header.type = 1` veraendert deshalb nichts, der Aufruf scheitert mit `rc=31`. Der
  Kopf muss als Ganzes zugewiesen werden, am einfachsten schon im C#-Teil.

### Was bei der Messung sonst noch auffiel

* Schreiben im Repository-Ordner kostet 1,3 ms je Datei gegenueber 0,6 ms im Temp-Ordner,
  also etwa das Doppelte. Das ist der Sophos-Echtzeitscanner und erklaert, warum sich
  Builds und Git zaeh anfuehlen, obwohl der Datentraeger schnell ist. Aenderbar ist das
  nur ueber eine Ausnahmeregel der IT, nicht vom Arbeitsplatz aus.
* Alle Werte ausser Monitor und Energieplan sind vier Minuten nach einem Neustart
  entstanden, also noch im Startbetrieb. Fuer eine Aussage ueber den Dauerbetrieb muesste
  nach einer Stunde normaler Arbeit nachgemessen werden.

## Arbeitsplatz Ingo: wiederkehrende WLAN-Aussetzer

Gemessen am 2026-09-11, gleicher Rechner wie im Abschnitt davor. Ingo meldete, das Internet
stocke immer wieder und sei am Vortag ebenfalls kurz weggebrochen.

**Die Momentaufnahme war einwandfrei und damit wertlos.** 80 Pings ohne einen einzigen
Verlust, 4 bis 5 ms zum Gateway wie ins Internet, DNS-Aufloesung unter 40 ms, HTTPS-Aufbau
zu `api.anthropic.com` zwischen 4 und 37 ms, sieben saubere Hops zu `1.1.1.1`. Bei einem
Fehler, der nur gelegentlich auftritt, beweist eine Messung von zwei Minuten nichts. Wer
hier weitermisst, verbrennt Zeit.

**Der richtige Griff ist das Ereignisprotokoll**, weil es die Vergangenheit schon
aufgezeichnet hat:

```powershell
Get-WinEvent -FilterHashtable @{ LogName='Microsoft-Windows-WLAN-AutoConfig/Operational'; StartTime=(Get-Date).AddDays(-3) }
```

Darin standen fuer drei Tage: sechs Trennungen (`8003`), vier gescheiterte
Verbindungsversuche (`8002`), acht erfolgreiche Verbindungen (`8001`) und zwoelf
Verbindungsversuche (`8000`). Die belegten Einzelfaelle:

| Zeitpunkt | Ereignis |
|---|---|
| 2026-09-10 17:59:57 | `11006` Fehler der Drahtlossicherheit, mit Trennung `8003` um 17:59:40 |
| 2026-09-11 06:45:07 | vier gescheiterte Versuche auf `Turbo`, `Turbo56G` und `trafag-802.1x` |
| 2026-09-11 10:19:24 und 10:21:53 | zwei Neuverbindungen `8001` innerhalb von zweieinhalb Minuten, zeitgleich zu Ingos Meldung "internet hat kurz gedroppt" |

Dazu kommt ein durchgehendes Muster: rund alle 26 bis 29 Minuten ein Paar
Sicherheits-Neuverhandlungen (`11004` angehalten, `11010` gestartet, `11005` erfolgreich)
im Abstand von exakt drei Minuten, in drei Tagen sechzigmal. Das ist die periodische
Schluesselerneuerung des Zugangspunkts.

Die Konfiguration, die das beguenstigt:

* **`Turbo` und `Turbo56G` sind zwei getrennte Profile**, also 2,4 GHz und 5 GHz als eigene
  Netze. Verbunden war `Turbo`. Die Adaptereinstellung **"Bevorzugtes Band"
  (`RoamingPreferredBandType`) steht auf "Keine Einstellung"**, Windows darf also frei
  wechseln, und jeder Wechsel ist ein kurzer Abriss.
* Das per Gruppenrichtlinie verteilte Firmenprofil **`trafag-802.1x`** liegt
  schreibgeschuetzt mit auf dem Geraet und wird zu Hause regelmaessig erfolglos mitprobiert.
* Treiber Intel Wi-Fi 6 AX200, Version `23.110.0.5` vom 2025-01-02, also nicht mehr aktuell.

Ausgeschlossen wurde der Energiesparmodus des Adapters: Er steht im Netzbetrieb auf
Hoechstleistung, und `Get-NetAdapterPowerManagement` zeigt keinen aktiven Ruhezustand.

**Nicht umgesetzt, weil die Rechte fehlen.** `TRAFAGCH\koi` ist kein lokaler Administrator.
Sowohl `Set-NetAdapterAdvancedProperty` fuer das bevorzugte Band als auch
`netsh wlan set profileparameter` fuer ein Alle-Benutzer-Profil brauchen erhoehte Rechte,
und `trafag-802.1x` ist als Gruppenrichtlinienprofil ohnehin schreibgeschuetzt. Der
Vorschlag geht damit an die IT: bevorzugtes Band auf 5 GHz festlegen, `trafag-802.1x`
ausserhalb des Standorts nicht automatisch verbinden lassen, und den Intel-Treiber
aktualisieren.

Eine Falle beim Nachmessen: **`netsh wlan show interfaces` verweigert die Auskunft**, wenn
die Standortdienste aus sind, mit dem irrefuehrenden Zusatz, es brauche erhoehte Rechte.
`Get-NetAdapter`, `Get-NetAdapterAdvancedProperty` und das Ereignisprotokoll liefern
dieselben Angaben ohne diese Huerde.

### Nachtrag 2026-10-16: iPhone-Hotspot trennt alle zwei Minuten

Ingo war unterwegs und mit dem Laptop am iPhone-Hotspot `Metacube` (Adresse
`172.20.10.x`, das Netz eines iPhone-Hotspots). Er meldete, das Internet breche immer
wieder ab. Das Ereignisprotokoll zeigte ein **exaktes Muster**: Jede Verbindung (`8001`)
endete **zwei Minuten spaeter** mit einer Trennung (`8003`), Ursache „Das Netzwerk wurde
vom Benutzer getrennt“, davor jeweils `11004` „Funksicherheit angehalten“. Zwischen 12:30
und 12:48 waren es sieben Abbrueche in Folge. Dazwischen lief das Internet normal, 10 von 10
Pings mit rund 32 ms.

Ausgeschlossen wurde:

* **Treiber und Funk:** kein Treiberfehler, und vor wie nach der Loesung dieselbe
  Verbindung (802.11ax, WPA2-Personal, AES, 229 Mbps).
* **Firmenrichtlinie:** Die Zulassungsliste enthaelt nur `trafag-802.1x`, die
  Blockierungsliste ist leer, `fBlockNonDomain = 0`.
* **Andere Programme:** kein Prozess und keine geplante Aufgabe, die zum Takt passt.
* **iPhone-Einstellungen allein:** Ingo hat unter anderem „Kompatibilitaet maximieren“ und
  den Stromsparmodus ausgeschaltet. Danach gab es um 12:45 und 12:48 weiter Abbrueche.

**Geloest hat es ein neuer Hotspot-Name.** Ingo hat den Hotspot in `Metacubez` umbenannt.
Windows hat dafuer ein frisches Profil angelegt, und seit 12:49 lief die Verbindung ohne
Abbruch, nachgeprueft bis 12:58. Die wahrscheinliche Ursache ist ein fehlerhaftes altes
Profil: Es war als „Manuelle Verbindung“ gespeichert, und Windows fuehrte das Netz doppelt
als `Metacube 2`. Das genaue Detail ist ohne Adminrechte nicht auslesbar. Dass der Neustart
des Hotspots mitgeholfen hat, laesst sich nicht ausschliessen.

Was daraus folgt:

* Das **Trafag-VPN fiel hier nur als Folge** der WLAN-Abbrueche (RasMan `20268` kurz nach
  `8003`). Das ist ein anderer Fall als der Fehler 829 im Heimnetz.
* Kehrt das Muster zurueck, zuerst das Hotspot-Profil loeschen (*Bekannte Netzwerke
  verwalten*) und neu verbinden. Das alte Profil `Metacube` sollte geloescht werden.
* Falls das nicht reicht, waeren die naechsten Schritte: WLAN-Energiesparen auf Akku auf
  Hoechstleistung (Energieplan „TRAFAG AG“, auf Akku stand „Mittel“), im Treiber
  „MIMO-Energiesparmodus“ auf „Keine SMPS“ und „Roaming-Dynamik“ auf „1. Am niedrigsten“,
  als letzter Versuch „Wireless-Modus 802.11n/ac/ax“ auf „3. 802.11ac“. Die
  Treibereinstellungen brauchen Adminrechte, also die IT (siehe oben).
* Pruefweg: `WLAN-AutoConfig/Operational` mit `8001`/`8003` und die Abstaende
  vergleichen, dazu `NetworkProfile/Operational` mit `10000`/`10001` fuer den Profilnamen.

## Standort Bubikon: WLAN `trafag-802.1x-tel` und MES-Netzausfaelle (Stand 2026-11-12, offen)

Ingo meldete am 12.11. vormittags: Das WLAN mit „…tel“ am Schluss laesst **keine Personen** mehr verbinden, nicht nur ihn.
Gemeint ist das Telefon-WLAN **`trafag-802.1x-tel`**; zur selben Familie gehoert **`trch8608tel`**. Zustaendig fuer
Netz und WLAN sind Alex Donato (Trafag IT), UPGREAT (Support) und Entec (Gianni Albizzati, System Engineer). Ingo ist
SAP-Spezialist und hat keine Adminrechte; Claude kann nur lesen.

### Vorgeschichte aus dem Mailverlauf „Ausfall Netzwerk MES“ (weitergeleitet von Ramon Castillo an Marco Di Menco)

| Zeit | Ereignis |
| --- | --- |
| 10.11. | erster Total-Ausfall des Netzes in der MES-Fertigung (laut Michael Scalet „wie gestern“) |
| 11.11. 10:32 | erneuter Total-Ausfall, „alle AP sind betroffen“ (Michael Scalet, Teamleiter Transmitter Fertigung, an TSW-Support und UPGREAT) |
| 11.11. 11:14 | Alex bittet Entec, die Infrastruktur anzusehen; Monitoring zeigte alles i. O. |
| 11.11. 12:24 | **Entec-Befund:** seit 06.11. 15:56 viele MAC-Flaps im **VLAN 16** (WLAN), Beispiel `%SW_MATM-4-MACFLAP_NOTIF: Host 4ceb.d65a.b3cc in vlan 16 is flapping between port Gi2/0/35 and port Gi2/0/30` (Switch 172.16.4.250). Vermutung Entec: ein Geraet im WLAN verursacht Probleme. **Massnahme Entec: Client Isolation auf `trafag-802.1x-tel` und `trch8608tel` eingeschaltet**; danach keine Flaps mehr gesehen |
| 12.11. vormittags | Ingo: niemand kommt mehr ins `trafag-802.1x-tel` |

### Befunde Claude (12.11., nur gelesen)

* **Das springende Geraet ist ein Espressif-Chip (ESP32/ESP8266).** OUI `4C:EB:D6` ist laut maclookup.app auf Espressif Inc.
  registriert (Drittquelle, gegen das IEEE-Register nicht gegengeprueft). Also ein IoT-Kleingeraet (Sensor, Datenlogger,
  smarte Steckdose, Testaufbau, Gadget), kein Laptop und kein Handy.
* **Hypothese (nicht gemessen):** Die Client Isolation vom 11.11. 12:24 sperrt je nach WLAN-System auch Gateway oder DHCP,
  wenn diese nicht freigegeben sind; die Telefone verbinden sich dann mit dem Funk, bekommen aber keine Adresse oder kein Netz.
  Zeitlich passt das. Unterscheidung am Handy: „Verbunden, kein Internet“ / „Keine IP-Adresse“ = Isolation/DHCP;
  „Authentifizierung fehlgeschlagen“ / Zertifikatsfrage = Anmeldeserver. Ingos Handytest steht aus.
* **`trafag-802.1x` (Laptops) laeuft.** Ingos Laptop NB61258: 12.11. 07:50 verbunden, 802.1X erfolgreich als
  `host/NB61258.TRAFAGCH.local` (EAP-Typ 13, also EAP-TLS mit Maschinenzertifikat, WPA2-Enterprise); um 10:28 im WLAN,
  `DomainAuthenticated`, Internet, IP 172.16.10.154, Gateway 172.16.8.240, DNS 172.16.4.200/10.120.1.10/10.120.1.11.
* **Zertifikate und Sperrlisten in Ordnung:** Maschinenzertifikat gueltig bis 01.07.2027, Aussteller „TrafagCH
  Zertifizierungsstelle“ auf `tragvapp401`; Basissperrliste gueltig bis 16.11.2026 06:06, Deltasperrliste bis 13.11.2026 06:06
  (`certutil -verify -urlfetch`). Abgelaufene Sperrlisten (klassische Ursache „ploetzlich kommt niemand mehr rein“) sind
  damit ausgeschlossen. Nebenbefund: der CDP der alten CA `trafag3` (LDAP und `http://trafag3.trafagch.local/...`) ist nicht
  mehr erreichbar; die Kettenpruefung geht trotzdem durch.
* **Anmeldeserver (NPS/RADIUS):** einziges Mitglied der AD-Gruppe „RAS- und IAS-Server“ ist **`TRAGVDC400`**. Dessen
  Ablehnungsgruende (Ereignisprotokoll/NPS-Log) kann nur die IT lesen.
* **DHCP-Server laut AD** (`CN=NetServices`): `tragvdc400`, `tragvdc401`, `trczvdc400`. Leases (IP des ESP-Geraets, ob die
  Handys Adressen bekommen) nicht lesbar: kein DHCP-Modul und keine Rechte auf Ingos Laptop.
* **Weitere CAs im AD:** „trafagch.local Root CA 01“ auf `RB05SRV005`, „trafagch.local TrueSSO CA 01“ auf `RB05SRV020`.
* Die Dashboard-Seite **Netzwerk / Arbeitsplaetze** zeigt nur Browser-Abbrueche je /24 (7 Tage: 172.16.9.0/24 0,21 je
  Sitzung, 10.120.16.0/24 0,05, 172.16.10.0/24 0,00; Spitze um 13 Uhr). Sie kennt weder SSIDs noch Anmeldefehler und hilft fuer
  diesen Fall kaum. Das AD kennt keine WLAN-Einstellungen.

### Vorgeschlagen, nicht gesendet (Stand 12.11.)

Nachricht Ingo an Alex: Seit 11.11. mittags kommt niemand mehr ins `trafag-802.1x-tel`; zeitlich passend zur Client
Isolation; bitte mit Gianni pruefen, ob Gateway und DHCP trotz Isolation erreichbar sind, oder Isolation testweise aus.
Fuer die eigentliche Ursache das Geraet `4c:eb:d6:5a:b3:cc` (Espressif/IoT) im WLAN-Controller suchen (AP,
Signalstaerke) und abhaengen; dann kann die Isolation wieder raus.

### Pruefwege fuer die naechste Sitzung

* Handytest Ingo im `trafag-802.1x-tel`, Meldung notieren (siehe Unterscheidung oben).
* Laptop: `Get-WinEvent -FilterHashtable @{LogName='Microsoft-Windows-WLAN-AutoConfig/Operational'; StartTime=(Get-Date).AddDays(-2)}`
  (8001/8002/8003, 11004-11010, 12011-12013); `Get-NetConnectionProfile`; `netsh wlan show profiles`
  (`show networks` braucht die Standortdienste).
* Sperrlisten: Maschinenzertifikat exportieren und `certutil -verify -urlfetch <datei>`.
* AD lesend ueber `[adsisearcher]` (RSAT fehlt): Gruppe „RAS- und IAS-Server“, `CN=Enrollment Services`, `CN=NetServices`.
* Was nur die IT kann: WLAN-Controller (Client Isolation, Gateway-Freigabe, Client-Suche nach MAC), NPS-Log auf
  `TRAGVDC400`, DHCP-Leases.

## Fallen in diesem Ast

Die vier Deploy-Fallen stehen ausfuehrlich in `docs/DEPLOYMENT.md` Abschnitt 4, die Profil-Falle (dritter Punkt unten) in
Abschnitt 2. *(Berichtigt 2026-11-12: bis dahin hiess es hier nur „Abschnitt 4“, und die Falle 4.3 fehlte in der Liste.)*
Alle fuenf Punkte erklaeren nur, was beim Publish im Werkzeug schiefgehen kann; der Deploy-Ablauf selbst steht in `CLAUDE.md`
Abschnitt 5 (nur mit `.tmp_tools/DeployHeadless`, nie selbst `dotnet publish`). Kurz:

- Ein erfolgreicher Publish kann die Haupt-DLL wegen **PreserveNewest** still
  ueberspringen. Weicht der SHA256 ab, ist das kein Nicht-Determinismus, sondern ein nicht
  erfolgter Kopiervorgang.
- Ein SHA-Vergleich allein beweist die Wirkung nicht — Tokens brauchen eine
  Vorher-Messung.
- `/p:PublishProfile=FolderProfile` setzt `DeleteExistingFiles=true` und wuerde die
  Produktivdatenbank im Zielordner treffen.
- Die XLSX im Publish-Ordner sind Build-Ausgabe und werden bei jedem Deploy ueberschrieben.
- Eine liegengebliebene `app_offline.htm.disabled` blockiert das Umbenennen (4.3, Fall 2026-08-07); das Werkzeug protokolliert
  und entfernt sie selbst (`Tools/DeployConsole/DeployRunner.cs`, sein einziger Loeschvorgang).

## Querverweise in Nachbaraeste

- ABAP und SAP-Objekte: `docs/router/sap.md`
- Agentenkoordination vor einem Deploy: `docs/router/projekt.md`
