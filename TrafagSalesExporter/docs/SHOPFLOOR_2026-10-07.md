# Operations (Shopfloor), Grundstand 2026-10-07, nachgefuehrt bis 2026-12-04 14:04 (Handbuch Kapitel 10 mit 5878d86e deployed); davor 2026-12-04 13:46 (Abschnitt 36: Abwesenheiten aus den Listen PPA (Schalter aus, Leserecht ICT offen), Forecast Leistung gepflegt und FTE aus Tageswerten, deployed 13:40 9b6f6526); davor 2026-12-04 11:20 (Abschnitt 35.1: nur Excel-Felder, Zusatzfelder per Auswahl, offene IH heute faellig, deployed 11:18 18a538e7); davor 2026-12-04 11:04 (Abschnitt 35: B4 Operations1 offene IH und Wartungen, B5 Verrechnung ein, Handwerte ueberschreiben, deployed 11:01 aa222b46); davor 2026-12-03 15:31 (Abschnitt 34: Mails Fabio 03.12., Rueckstands-Schnappschuss (nur zaehlen, Schalter ein), ZD05 neu bis bewertet, Freitag Gaeste zuerst, deployed 15:27 79cb7f71; Plan Disponent wartet auf Freigabe); davor 2026-12-03 08:24 (Abschnitt 33 Nachtrag 4: `48510441` deployed, `SapKdTerminEnabled` und `SapNennerEnabled` ein); davor 2026-12-03 08:13 (Abschnitt 33 Nachtrag 3: P76 liefert ShopVerrSet, B1 wirksam, 978 in P76); davor 2026-12-02 15:50 (Abschnitt 33 Nachtrag 2: `T76K912974` in P76, Caches offen, B2 SAP `T76K912978` in T76); davor 2026-12-02 14:32 (Abschnitt 33 Nachtrag: B1 ueberfaellige Auftraege deployed `8d9e0d75`, B2 Board-Teil `48510441`); davor 2026-12-02 14:22 (Abschnitt 33: Fabio Punkte 7 und 8 vorbereitet, Schalter aus, deployed `b367914c`, SAP `T76K912974` nicht freigegeben); davor 2026-12-02 09:50 (Abschnitt 32: Mail Fabio 02.12., ZD05 abgenommen, Mailversand bestaetigt, Wuensche 1–6 deployed `f308280e`); davor 2026-12-01 09:04 (Abschnitt 31: Antworten Fabio 01.12., TRCZ = CZ deployed `450c532b`, ZD05 1:1 wartet auf Ingo); davor 2026-11-30 14:50 (Abschnitt 30: Punkt 13 Radar je Stichtag deployed, `d79eac7a`); davor 2026-11-30 14:39 (Abschnitt 30: Mailversand vorbereitet, `3120c8ea`, Modus aus); davor 2026-11-30 14:12 (Abschnitt 30: Punkte 14 bis 20 aus der Mail Fabio 27.11. deployed, `2016d4a0`, `3e899154`, `c15ce9d4`); davor 2026-11-30 14:00 (Abschnitt 30: 14, 15, 16, 19, 20 deployed, 17 und 18 in Arbeit); davor 2026-11-27 16:00 (Abschnitt 29: ZD05 Disponenten 001–006 und FA als Zugang produktiv, deployed `76615393`); davor 2026-11-27 (Abschnitt 8: `ShopZd05Set` ist nicht die Logik von ZD05, Befund `saptasks/shopfloor_sap/ZD05_ANALYSE_2026-11-27.md`); davor bis 2026-11-26 (Abschnitt 28.10: Mail Fabio 26.11., TV MTS entfernt, Meeting-Modus nur Abweichungen, Mailversand mit Schalter aus, Welle 2 und Punkt 9 in T76 in Arbeit); davor bis 2026-11-25 12:30 (Abschnitt 28.9: Antwort Fabio 25.11. mit Entscheiden E1 bis E3 und Freigabe Meeting-Modus; davor 06:50, Abschnitt 28: Paket Fabio 24.11., Welle 1 deployed `d8e74d2`: Kommunikation Einkauf und Offene K-Auf entfernt, Materialverfuegbarkeit je KW, Radar Verzug Einkauf/GFS); davor bis 2026-11-20 12:55 (27.6: Patch 10 Forecast Suche/Filter deployed `e3248a4`); davor bis 2026-11-19 10:12 (Abschnitt 27: Paket Fabio 19.11., deployed `591c96c`; 27.5 Fabios Antwort und Entscheide); davor bis 2026-11-17 abends (Abschnitt 26: Entscheide Fabio 17.11., AE TX = SAP, Rueckstandslisten Excel gegen Board gemessen, Plan Paket B/C; Abschnitt 25: Ergaenzung Fabio 17.11., Schnittstellen-Seite, TX-Mengen aus dem MES, Rueckstandslisten geprueft; Abschnitt 24: CO-PA und Arbeitsplatzfilter M* ein; Abschnitt 23: Layoutfilter eingeschaltet; Abschnitt 22: Paket Fabio 13.11.)

*Titel am 2026-11-12 (Doku-Pruefung) ergaenzt; bis dahin „Operations (Shopfloor), Stand 2026-10-07“. Die Stand-Zeilen unten
stehen nicht in zeitlicher Folge; die juengste ist die vom 2026-11-17.*

Stand 2026-11-17 abends (Abschnitt 26): Fabios Entscheide vom 17.11. aufgenommen (Offen nach Abschlussstatus fuer Liste und PPD, Excel bis Go-live 01.01.2027 fuehrend, Schichtmodell, Arbeitskalender, FPY TX nach Michaels Auswahl); AE TX 12.11. stimmt mit SAP; aktuelles Excel hat 68 Eintraege mehr als das Board und 160 Eintraege mit Abschlussdatum ohne abgeschlossenen Status; Bau erst nach dem ZC22-Abgleich 18.11. *Damit ist der Stand 25 unten in den Punkten Dispo-Entscheide und Feiertage ueberholt.*

Stand 2026-11-17 nachmittags (Abschnitt 25): Schnittstellen-Seite auf dem echten Stand je Feld, Bestellnummer Einkauf Handeingabe, TX-Mengen aus dem MES (Prozedur in `TMS_MES`), Rueckstandslisten ausgewertet (alle 596 Eintraege noch Excel-Import, 123 offene mit Abschlussdatum), deployed 14:36 (`32bf356`). Davor Stand 2026-11-17 (Abschnitt 24): **CO-PA schreibt** (`SapCoPaEnabled`, Verkauf AE/Umsatz IST nach HZDAT, 02. bis 16.11. nachgeladen,
gleich Fabios Kontrollwerten ausser AE vom 12.11.) und **der Arbeitsplatzfilter `M*` ist ein** (ganzes ZC22-Layout `/ P00 TX`),
deployed 12:25 (`3298c93`), seit 12:43 im gemeinsamen Stand `2e62163`. Erster Stichtag mit dem ganzen Layout ist der 18.11.
Phase C wartet auf Fabios Antworten (Liste am Ende von Abschnitt 24). *Ueberholt damit in der Zeile darunter: „Aus bleiben
der Arbeitsplatzfilter `M*` … und `SapCoPaEnabled`“.*

Das PPA-Shopfloor (Ersatz fuer das Excel "PPA-Shop-Floor-File-2026") laeuft jetzt im Cockpit als oberster Reiter
"Operations (Shopfloor)" (Route `/operations`). Das Python-Backend wurde in C# nachgebaut, die Oberflaeche
(HTML/JS/CSS) ist unveraendert uebernommen. Auf dem Server wird kein Python benoetigt.

Stand 2026-11-16 (Abschnitt 23): `T76K912906` ist in P76. **Statusfilter wie ZC22-Layout (`Zc22StatusAusschluss`) und
Materialfilter wie ZC27-Layout (`RmMaterialAusschluss`) sind eingeschaltet**, deployed 17:06 (`7cc1a62`); Abnahme in P76 ohne
Abweichung, Logistik 02. bis 12.11. nachgeladen (Fabios 18 Kontrollwerte stehen gespeichert). Aus bleiben der Arbeitsplatzfilter
`M*` (DW liegt deshalb 540 Stk. ueber der Liste der Teamleiter) und `SapCoPaEnabled`. Erster Stichtag mit Statusfilter ist der
17.11. Davor Stand 2026-11-13 mittags (Abschnitt 22): Paket Fabio 13.11. Phase A deployed (`d754a76`), Layoutfilter gebaut und mit
Schalter aus deployed (`9100537`). *Ueberholt damit in den Zeilen darunter: „ohne Materialfilter“ (seit 13.11. 12:22 Material 1 bis
99999 fuer TR5 und DW) und „CO-PA weiter aus“ gilt nur noch fuer das Schreiben, die Vorschau rechnet mit HZDAT.*

Stand 2026-11-13 (Mail Fabio 13.11., Abschnitt 21): Vorrat, offene KW, SEH-Tagesziel, TX `plan5` und PPD-Verzug sind
**Stichtagswerte**, es gilt der erste erfolgreiche SAP-Lauf des Tages; Morgenwerte 10. bis 12.11. aus dem Verlauf zurueckgeholt;
**PPD-Verzug eingeschaltet, ohne Materialfilter**; Cache-Busting in `index.html`. Deployed 07:56 (`0e94279`). *Ueberholt damit in der
Zeile darunter: „`SapVerzugEnabled` steht auf aus“ (CO-PA weiter aus).*

Stand 2026-11-10 (Zeile eingefuegt bei der Doku-Pruefung am 2026-11-12): Paket Fabio vom 07.11. eingespielt (Patch 06 und 07,
Abschnitt 18); Auftragsvorrat aus SAP wie ZC22 seit 09.11. 15:11 eingeschaltet (`Shopfloor:SapVorratEnabled`, Abschnitt 19);
DW lieferbereit aus DLQ72, Patch 07 auch im Backend, TX `plan5`, Verzug-Materialfilter schaltbar und CO-PA (`ShopfloorSapCoPa`)
gebaut, die Schalter `SapVerzugEnabled` und `SapCoPaEnabled` stehen auf aus (Abschnitt 20). Stand 2026-11-02: PPD-Verzug aus
ZC22 gebaut, Schalter aus (Abschnitt 17).

Stand 2026-10-08: **produktiv seit 06:39** (`59d0531`), angesehen. Zugriff nur fuer `koi` (Ingo), bis die Leitung Produktion/Operations
freigibt (Abschnitt 3). SAP-Abgleich gebaut, aber ausgeschaltet bis der Transport `T76K912718` in P76 ist (Abschnitt 8).
*Ueberholt:* „nicht committet, Zugriff fuer niemanden" war der Stand des Worktrees.
*Ueberholt am 2026-10-29:* „Zugriff nur fuer `koi`" und „SAP-Abgleich ausgeschaltet": seit 2026-10-16 `OpenForAll = true` (Abschnitt 3),
`SapSyncEnabled = true` seit 2026-10-09 (Abschnitt 8), Abgleichzeiten 04:00 und 12:45 (`appsettings.json`, Abschnitt 14).

Stand 2026-11-02: Fabios Paket vom 2026-11-01 eingespielt (Patch 04 Terminverschiebungen aus den Rückstandslisten, standardmässig aus; Patch 05;
Verkauf Transmitter = TR5 + TX, erwarteter Umsatz aus Fiori statt ZC23), J4 Verkauf aus `C_SALESANALYTICSQRY_1_CDS` gebaut, KEA0 gelesen
(Ergebnisbereich 1000, `CE11000`, Produktsparte `WWPSP`). Abschnitt 16.
Stand 2026-10-15: Fabios Patches ZD05 „Zu besprechen“ und Verkauf Go-for-it uebernommen; die Schnittstelle nimmt seit `f4e3f1b` auch das Push-Format seiner Beispiele an (Abschnitt 13).
Stand 2026-10-14: Feld-Mapping aus `docs/Shopfloor_SAP_Feldmapping_2026-10-14.xlsx` uebernommen (`b613f7c`): Abteilungen ueber den
Disponenten, Quelle SAP statt MES ausser FPY, Mapping je Feld auf der Seite „Schnittstelle SAP / MES“. Einzelheiten Abschnitt 12.
*Erledigt 2026-10-14 10:04:* produktiv. Abgleich 10:05: 3'926 Auftraege im Forecast, **294 ohne Abteilung** (vorher 1'912), CZ 1'045,
SEH 656, DW 888, TX 542, TR5 501. Seit 2026-10-14 heisst der Reiter Operations > Shopfloor (Gruppe Operations mit KPI,
`docs/OPERATIONS_KPI_2026-10-14.md`).

## 1. Was uebernommen wurde

| Original (PPA-Shopfloor vom 2026-10-05) | Jetzt im Cockpit |
| --- | --- |
| `public/index.html`, `app.js`, `style.css`, `logo.png` | `wwwroot/shopfloor/` (4 kleine Anpassungen in `app.js`, siehe 5) |
| `server.py` (Listen, Tageswerte, Verlauf, Uebersicht, CSV, Schnittstelle) | `Services/Shopfloor/ShopfloorStore.cs`, Endpunkte in `ShopfloorEndpoints.cs` |
| `zd05.py` (Einkauf Fehlteile, Uebernahme Bemerkung/Liefertermin/Code, Kennzahl) | `ShopfloorZd05.cs` |
| `forecast.py` (Planauftraege, Planwerte, Einstellungen) | `ShopfloorForecast.cs` |
| `notify.py` (Verzeichnis, Empfaenger-Aufloesung, Postausgang, Mailtext) | `ShopfloorMail.cs` (ohne Versand, siehe 7) |
| `modules_config.py` (Module, Felder, Listen, Ablauf) | `Services/Shopfloor/shopfloor_config.json` |
| `data/shopfloor.db` | Startstand `Services/Shopfloor/seed/shopfloor.seed.db` |

Excel und CSV (ZD05-Drag-and-drop, ABC/XYZ, Planauftraege) liest weiterhin der Browser (`app.js`, XLSX ohne Bibliothek).
Der Server bekommt nur fertige Zeilen als JSON. Deshalb braucht es keinen Excel-Import in C#.

## 2. Endpunkte (alle unter `/shopfloor/api`, gleiche JSON-Formen wie `server.py`)

Lesen: `GET config`, `records?module=`, `daily?module=a,b&from=&to=`, `agenda?day=`, `history?module=&ref=`,
`export.csv?module=`, `zd05?day=`, `zd05/history`, `people`, `mail`, `mail/preview?id=`, `forecast?monday=`,
`integration/schema`. Neu: `whoami` (Windows-Konto fuer die Oberflaeche).

Schreiben: `POST records` (mit `id` = aendern, ohne = neu, vergibt die Nummer), `DELETE records/{id}` (setzt `deleted=1`),
`POST daily`, `POST zd05/import|row|week|abc`, `POST forecast/import|plan|settings`, `POST people`,
`POST mail/test|send|retry`, `POST integration/push` (Bearer-Token).

Fehler kommen wie im Original als `{"error": "..."}` mit 400 (fachlich), 401 (Token), 403 (Zugriff) oder 500.

## 3. Zugriffsregel (Freigabe durch die Leitung Produktion)

*Geaendert 2026-10-08 (Entscheid Ingo): Der Reiter ist fuer alle sichtbar, der Zugang laeuft ueber ein eigenes Login analog Finance/HR.*
Benutzer `Shopfloor:LoginUsername` (`operations`), Passwort nur als SHA-256-Hash in `Shopfloor:LoginPasswordHash` (wie HR KPI, Passwort kennt Ingo). *Ergänzt 2026-10-15:* Das Passwort setzt der Admin unter Admin Bereich > Passwörter; der Hash liegt dann in der Cockpit-DB (Tabelle `AccessPasswords`, Bereich `operations`) und hat Vorrang vor `appsettings.json`. Das Anmelde-Cookie trägt einen Fingerabdruck des Hashes, ein neues Passwort beendet also alle bestehenden Anmeldungen.
Nach der Anmeldung (`wwwroot/shopfloor/login.html`, `POST /shopfloor/api/login`) setzt der Server ein HttpOnly-Cookie `TrafagShopfloor`
(Data Protection, SameSite Strict, Pfad `/BiDashboard/shopfloor`, `LoginHours` 12 h). Ohne Zugriff leiten Seiten auf `login.html` um, die API
antwortet 403. Windows-Konten in `AllowedUsers` (`koi`) brauchen kein Login. Abmelden: `POST api/logout`. Code `Services/Shopfloor/ShopfloorLogin.cs`.
Die Regel unten (Freigabe Leitung Produktion vor Sichtbarkeit) ist damit fuer diesen Reiter durch Ingo entschieden; die Daten bleiben hinter dem Login.


Regel: Neue Reiter sind erst nach Freigabe durch die Leitung Produktion/Operations sichtbar. Deshalb ist der Standard
**gesperrt fuer alle**.

| Schluessel (appsettings, Abschnitt `Shopfloor`) | Standard | Bedeutung |
| --- | --- | --- |
| `AllowedUsers` | leer | Windows-Konten mit Zugriff. Eintrag `koi` passt auf jede Domaene, `TRAFAG\koi` nur auf diese. Gross/Klein egal. |
| `OpenForAll` | `false` | `true` = alle angemeldeten Benutzer. Erst nach der Freigabe setzen. *Seit 2026-10-15 (`8bfe424`, Wunsch Fabio):* Admin Bereich > Passwörter, Schalter „Operations: Login nötig“; der Wert liegt in der Cockpit-DB (Tabelle `AccessSettings`, Schlüssel `operations.login_required`) und hat Vorrang vor diesem Eintrag. Aus = alle Windows-Benutzer sehen und bearbeiten den Shopfloor. Freigabe der Produktionsleitung dafuer laut Ingo am 2026-10-15 erteilt; produktiv seit 12:15. *Seit 2026-10-16 07:48 (`70a02b1`, Auftrag Ingo):* `OpenForAll` = `true` in `appsettings.json`, Operations ohne Login fuer alle Windows-Benutzer (Admin-Schalter nicht gesetzt, er haette Vorrang). |
| `ApiToken` | leer | Bearer-Token fuer `POST integration/push`. Leer = Schnittstelle gesperrt (immer 401). |
| `DatabasePath` | leer | Leer = `<ContentRoot>\shopfloor\shopfloor.db`. Relative Pfade gelten ab ContentRoot. |
| `BackupDirectory` | leer | Leer = `backups` neben der Datenbank. |
| `BackupKeepDays` | 60 | Aufbewahrung der Tagessicherungen. |
| `BaseUrl` | leer | Adresse der Oberflaeche fuer Links in Mails, z. B. `https://<server>/BiDashboard/shopfloor/index.html`. |

Wo die Sperre greift:

1. `UseShopfloorAccess()` (Middleware vor `UseStaticFiles`) liefert fuer **alle** Pfade unter `/shopfloor` (Dateien und API)
   `403`, solange das Konto nicht freigegeben ist. Sie authentifiziert selbst, weil `UseAuthentication` erst danach laeuft.
2. Jeder API-Endpunkt prueft nochmals im Endpoint-Filter (`Guard`).
3. Die Seite `/operations` zeigt statt des Iframes den Hinweis "Kein Zugriff ... Freigabe ... steht noch aus".
4. Der Menueeintrag selbst bleibt fuer alle sichtbar (das Menue kennt nur Richtlinien, keine Benutzerlisten). Wer noch
   keinen Zugriff hat, sieht beim Anklicken den Hinweis. Soll der Eintrag ganz verschwinden, muss die Menueanzeige um
   eine Pruefung auf `IShopfloorAccess` erweitert werden (nicht gemacht).

Ausnahme Schnittstelle: `POST /shopfloor/api/integration/push` braucht **keinen** freigegebenen Windows-Benutzer, sondern
das Bearer-Token (`Authorization: Bearer <ApiToken>`). Sonst koennte weder SAP noch das MES liefern. Ein falsches oder
fehlendes Token ergibt 401. Dafuer traegt die Gruppe `/shopfloor/api/integration` `AllowAnonymous()`, sonst wuerde die
`FallbackPolicy` des Cockpits ("angemeldet") den Aufruf vor der Token-Pruefung abweisen (im Endpunkt-Test mit denselben
Bausteinen wie `Program.cs` nachgestellt: Push ohne Login mit Token ergibt 200, die uebrige API ohne Login 403).
**Offen, nur auf dem Server pruefbar:** Das Cockpit laeuft mit Windows-Authentifizierung. IIS beantwortet einen Aufruf ohne
Windows-Login selbst mit 401, bevor die Anwendung ihn sieht. Damit SAP/MES per Token pushen koennen, muss IIS fuer genau
diesen Pfad (`BiDashboard/shopfloor/api/integration/push`) anonyme Authentifizierung zulassen (`<location>`-Regel) oder der
Aufrufer ein Windows-Konto mitsenden. Das ist erst fuer den zweiten Schritt (SAP) noetig. Dessen OData-Sets rufen `ApplyPush`
intern auf und brauchen den HTTP-Weg nicht.

Schutz vor Fremdaufrufen: Alle schreibenden Aufrufe (ausser Push) verlangen den Header `X-User`. Die Oberflaeche sendet ihn
immer. Eine fremde Webseite kann ihn ohne Vorabfrage (CORS) nicht setzen, damit kann sie nicht mit dem Windows-Login des
Benutzers schreiben.

Entwicklung: Mit `Security:DevelopmentBypass` heisst das Konto `DEV\TrafagDeveloper`. Zum Ausprobieren
`Shopfloor:AllowedUsers = ["TrafagDeveloper"]` setzen.

### Bearbeiter-Kennung

Das Original fragte beim ersten Start ein Kuerzel ab und schickte es als `X-User`. Jetzt gilt das **Windows-Konto ohne
Domaene, klein geschrieben** (`TRAFAG\Koi` ergibt `koi`) als Bearbeiter. Der Server ignoriert den Wert aus `X-User`. Die
Oberflaeche holt das Kuerzel beim Start von `api/whoami` und fragt nicht mehr danach. Die Schnittstelle schreibt als
`SAP-Schnittstelle`, `MES-Schnittstelle` usw. Alte Eintraege behalten ihr bisheriges Kuerzel. Fuer die Mail-Regel "wer selbst
aendert, bekommt keine Mail" muss im Personenverzeichnis das Kuerzel dem Windows-Konto entsprechen.

## 4. Datenbank und Sicherung

- Dieselben Tabellen wie im Original (`records`, `daily`, `history`, `zd05_rows`, `zd05_days`, `abc_xyz`, `zd05_week`,
  `fc_orders`, `fc_plan`, `fc_settings`, `fc_imports`, `people`, `mail_outbox`, `mail_state`). Die gelieferte `shopfloor.db`
  funktioniert unveraendert.
- **Startstand:** `Services/Shopfloor/seed/shopfloor.seed.db` (Stand Excel 2026-10-05, 2083 Eintraege, 2609 Tageswerte,
  191 ZD05-Tage) wird mit dem Deploy mitgeliefert, aber **nur kopiert, wenn die Betriebsdatenbank fehlt**. Spaetere Deploys
  ueberschreiben nie die Betriebsdatenbank, weil diese in `shopfloor\shopfloor.db` (nicht im Publish-Inhalt) liegt.
  Geprueft am Deploy-Werkzeug (`Tools/DeployConsole/DeployRunner.cs`): Es ruft `dotnet publish -o <Zielordner>` direkt auf den
  Server und lehnt Profile und `deleteexistingfiles` ab. Es loescht also nichts im Zielordner, so wie auch
  `trafag_exporter.db` den Deploy ueberlebt. Ein Probe-Publish bestaetigt: `Services/Shopfloor/shopfloor_config.json`,
  `Services/Shopfloor/seed/shopfloor.seed.db` und `wwwroot/shopfloor/*` liegen im Publish-Ergebnis, ein Ordner `shopfloor\`
  nicht. Wer den Zielordner anders deployt (Spiegeln mit Loeschen), muss `Shopfloor:DatabasePath` auf einen Pfad ausserhalb
  setzen, z. B. `D:\Data\Shopfloor\shopfloor.db`. Das Backup-Verfahren des Deploys (`DatabaseBackup`) sichert nur
  `trafag_exporter.db`, nicht die Shopfloor-Datenbank. Dafuer sorgt die Tagessicherung (siehe unten).
- Die Datenbank wird erst beim ersten Zugriff angelegt, nicht beim Start der Anwendung.
- **Sicherung:** `ShopfloorBackupService` prueft stuendlich und legt `shopfloor-JJJJ-MM-TT.db` im Sicherungsordner ab
  (SQLite-Backup, im Betrieb sicher), aeltere als `BackupKeepDays` (60) werden geloescht. Solange weder `AllowedUsers`
  noch `OpenForAll` gesetzt sind, laeuft keine Sicherung und es entsteht keine Datenbank.
- Schreibzugriffe laufen nacheinander in einer Transaktion (`BEGIN IMMEDIATE`), Lesezugriffe parallel (WAL).

## 5. Aenderungen an der Oberflaeche (`wwwroot/shopfloor/app.js`, `index.html`)

Minimal und im Kopf von `app.js` dokumentiert:

1. Alle API-Pfade relativ (`api/...` statt `/api/...`, 35 Stellen), `index.html` laedt `style.css` und `app.js` relativ. So
   loest alles unter `/BiDashboard/shopfloor/` auf.
2. Beim Start `GET api/whoami` setzt das Kuerzel; der Klick auf das Kuerzel oeffnet die Abfrage nur noch, falls das
   nicht gelang.
3. `X-User` wird immer gesendet (`-` wenn leer), weil der Server ihn als Pflichtheader prueft.
4. Der Link in der "In Outlook oeffnen"-Mail zeigt auf diese Seite (`origin + pathname`), nicht auf die Wurzel des Servers.

### 5.1 Cockpit-Design und Grafiken (Stand 2026-10-08, ersetzt das Trafag-Eigendesign aus dem Originalpaket)

Nur Frontend, keine Aenderung an C# oder an den JSON-Formen der API.

**Design.** `style.css` ist neu geschrieben: Schrift Open Sans (wie `App.razor`), Karten wie `MudPaper Outlined` (Linie, 4 bzw.
6 px Radius, kein Schatten), KPI-Kacheln wie `ll-kpi`, dichte Tabellen, Schaltflaechen und Felder mit Linie, Primaerfarbe aus
dem Cockpit. Alle Farben sind CSS-Variablen auf `:root`; Statusfarben und Hover werden per `color-mix` daraus abgeleitet.
Die festen Farbwerte in den SVG-Diagrammen von `app.js` wurden durch Klassen (`gx-*`) und Variablen ersetzt.

**Theme-Sync (`themeSync` am Anfang von `app.js`).** Die Seite laeuft im iframe derselben Herkunft und liest
`window.parent.document.documentElement`: `data-theme` (hell/dunkel) und `data-skin` (ci/classic), ersatzweise
`localStorage` `trafag-theme` / `trafag-skin`, Standard dunkel + ci. Zusaetzlich werden die echten, berechneten
`--mud-palette-*` Werte des Cockpits (background, surface, text-primary, text-secondary, lines-default, primary; damit auch der
Dimmer-Stand) auf `<html>` der Shopfloor-Seite kopiert. Aenderungen erkennt ein `MutationObserver` auf `<html>` und `<head>`
des Cockpits (MudBlazor schreibt sein Theme in ein `<style>`), dazu ein Poll alle 1,5 s. Ohne Cockpit (Direktaufruf) gelten die
Rueckfallwerte in `style.css` nach `data-theme`.

**Eingebettet.** `<html>` bekommt die Klasse `embedded`, wenn `window.parent !== window`. Dann entfaellt der Trafag-Logoblock
(das Cockpit zeigt das Logo in der Kopfleiste), die Modulnavigation bleibt. `Shopfloor.razor`: iframe `display:block`,
`height:calc(100vh - 80px)` (Kopfleiste 64 px + unteres Padding 16 px), transparenter Grund, kein Rand: keine doppelten Scrollbalken,
keine dunkle Luecke am unteren Rand.

**Grafiken** (Inline-SVG/CSS, offline, folgen dem Theme; Bausteine `gxRing`, `gxSpark`, `gxMiniBars`, `gxStack` in `app.js`):

| Ansicht | Grafik |
| --- | --- |
| Startseite, Kachel Pflichtpunkte | Fortschrittsring und je Pflichtpunkt ein Chip erfasst/offen |
| Startseite, Kachel Pendenzen | Statusband im Termin / ueberfaellig |
| Startseite, Kachel Rueckstaende | Mini-Balken SEH, TR5, TX, DW (rot = ueberfaellig Anteil) |
| Startseite, Kachel ueberfaellig | Mini-Balken der vier Module mit den meisten Ueberfaelligen |
| Startseite, Seitenleiste | Sparkline Bewertungskennzahl ZD05 (30 Importtage, Ziel gestrichelt), eigener Abruf `api/zd05/history`, optional |
| Tageswerte-Seiten (kind daily) | bis zu vier Verlaufs-Kacheln (Sparkline ueber die letzten 20 Erfassungen, Delta zum Vorwert), eigener Abruf `api/daily` der letzten 45 Tage |
| Listen mit Status | Statusband offen im Termin / ueberfaellig / erledigt ueber alle Eintraege des Moduls |
| ZD05 Einkauf | Sparkline in der Kennzahl-Kachel, Ring Positionen im Horizont, Mini-Balken Code 2 nach A/B/C, Statusband neu/unveraendert/erledigt; Verlaufsdiagramm mit beschrifteter Ziellinie 1.20 |
| Forecast | Balken Auslastung der Woche je Abteilung mit 100-%-Marke (zusaetzlich zur bestehenden Heatmap und zum Menge-gegen-Kapazitaet-Diagramm je Abteilung) |
| PPA-Grafik | Kacheln mit aktuellem Auftragsvorrat und Sparkline je Abteilung; Diagramme auf die gemeinsame Farbpalette (`--c1` ... `--c5`) umgestellt |

Nicht umgesetzt: ein Verlauf der Ueberfaelligen (die API liefert keine Historie dazu; Ersatz ist die ZD05-Kennzahl-Sparkline).
Geprueft wurde mit dem Demo-Backend des Originalpakets in Edge (hell und dunkel, alle 26 Routen ohne JS-Fehler); die echte Cockpit-Einbettung
(Aufruf `/operations`) ist noch nicht im laufenden System gesehen worden. *(ueberholt: seit 2026-10-08 produktiv und angesehen, siehe Kopf)*

## 6. Konfiguration (Module, Felder, Listen) und Neuerzeugung

`Services/Shopfloor/shopfloor_config.json` wurde einmal aus `modules_config.py` erzeugt und enthaelt genau das, was
`server.py` unter `/api/config` auslieferte (Module, Auswahllisten, Agenda, Teilnehmer, geschlossene Status,
`forecast_prefix`, `notify_rules`). Die Datei wird unveraendert ausgeliefert und vom Server fuer Nummernkreise, Status,
Faelligkeit, CSV und Schnittstelle gelesen. Sie wird ab jetzt **direkt gepflegt**. Nach einer Aenderung die Anwendung neu
starten. Bestehende Daten bleiben erhalten.

Neu erzeugen aus der Python-Vorlage (nur noetig, wenn `modules_config.py` des Originalpakets neu geliefert wird):

```
python Services/Shopfloor/GenerateConfig.py <Ordner mit modules_config.py, forecast.py, notify.py> Services/Shopfloor/shopfloor_config.json
```

## 7. Nicht umgesetzt

- **Mailversand ueber Microsoft Graph oder SMTP.** Der Modus bleibt "aus" (`/api/mail` meldet `modus: aus, bereit: false`).
  Zustaendigkeits-Mails werden wie im Original in den Postausgang gelegt (Status "wartend" bzw. "keine Adresse") und lassen
  sich ueber "In Outlook oeffnen" (mailto) oder "Ansehen" (Vorschau) nutzen. Die Tagesuebersicht (`digest`) und die
  Versandschleife fehlen. **TODO:** Graph (App-Registrierung mit `Mail.Send`, Application Access Policy auf ein Postfach)
  oder SMTP-Relay als `IHostedService`, Einstellungen unter `Shopfloor:Mail`. *(Ueberholt: Versandschleife seit 26.11., Graph seit 01.12.
  13:12 `923bf4dd`, Nachtrag am Dateiende.)*
- **MES-Anbindung** und der MCP-Server (`connectors/mcp_shopfloor.py`, `sap_mes_sync.py`) aus dem Originalpaket. Die
  Schnittstelle `POST integration/push` ist aber vollstaendig vorhanden.
- Der Demo-Modus (`window.SF_DEMO`) ist in `app.js` noch enthalten, wird aber nie aktiviert.
- Menueeintrag fuer Nicht-Freigegebene ausblenden (siehe 3).

## 8. Zweiter Schritt: SAP-Befuellung

*Umgesetzt 2026-10-07:* `Services/Shopfloor/ShopfloorSapSync.cs` (Hintergrunddienst). Werktags zu `Shopfloor:SapSyncTimes` (05:45, 12:45) holt er
`ShopZd05Set` je Disponent aus `Shopfloor:Zd05Dispo` (001, 003; Werk `SapPlant` 1100) und `ShopAufSet` ab heute fuer `ForecastDays` (28) Tage und schreibt
beides ueber `ApplyPush(..., "SAP")`: ZD05 ersetzt den Tagesstand (Bemerkung/Liefertermin/Code uebernommen), die Auftraege ersetzen den Forecast-Bestand.
Damit entfallen der taegliche ZD05-Excel-Export und der COOIS-Export. Verbindung wie Logistik live/Einkauf (Site Einkauf, ZPOWERBI_EINKAUF_SRV).
Endpunkte: `GET sap/status`, `POST sap/sync` (Abgleich sofort). Schalter `Shopfloor:SapSyncEnabled` steht auf **false**, bis T76K912718 in P76 importiert ist.
*Ueberholt: `SapSyncEnabled = true` seit 2026-10-09 (Nachtrag unten); Zeiten seit 2026-10-16 04:00 und 12:45 statt 05:45 (Abschnitt 14).*

**SAP-Seite (T76, Transport `T76K912718`):** Strukturen `ZSTR_SHOP_ZD05`, `ZSTR_SHOP_AUF`; `ZCL_ZPOWERBI_EINKAUF_MPC_EXT` DEFINE und
`ZCL_ZPOWERBI_EINKAUF_DPC_EXT` GET_ENTITYSET, Quelltext `docs/abap/ZSHOP_ADD.abap`. `ShopZd05Set` ist die Logik von ZD05 (`ZMM_CHECK_UMTERMINIERUNG`)
*(ueberholt 2026-11-27: das Set verlangt zusaetzlich einen Bestell-Zugang nach der Unterdeckung, der Report wegen einer toten Pruefung nicht; Positionen mit nur Fertigungsauftrag/Planauftrag/Banf fehlen deshalb im Board, `saptasks/shopfloor_sap/ZD05_ANALYSE_2026-11-27.md`)*
ohne ALV, Pflichtfilter Werks und Dispo; `ShopAufSet` = offene Planauftraege (BESKZ <> F, Eckend PEDTR) und Fertigungsauftraege (offene Menge, GLTRP),
Pflichtfilter Werks und Datum, 60 Tage. Gemessen T76: ShopAufSet 200, 300 KB, 3 s; ShopZd05Set Dispo 003 18 s, 001 14 s. Nach dem Import in P76:
`/IWFND/CACHE_CLEANUP` fuer `ZPOWERBI_EINKAUF_MDL` UND `/IWBEP/CACHE_CLEANUP` (sonst 404, siehe LEARNINGS 2026-10-07).
*Nachtrag 2026-10-08:* T76K912718 enthaelt jetzt auch den Code der Einkauf-Sets EinkKontraktSet/EinkMatLzSet; deren Strukturen liegen in T76K912724. **Import: zuerst T76K912724, dann T76K912718.**

*Nachtrag 2026-10-09:* Beide Auftraege von Ingo nach P76 importiert, Caches geleert. `Shopfloor:SapSyncEnabled` steht seit dem Deploy 11:32 (`2aea0ba`) auf **true**. Nach jedem App-Neustart holt der Dienst den juengsten faelligen Termin des Tages nach. Erster Lauf 11:33: `ShopZd05Set` 58 Positionen (29 fuer den Tag uebernommen), `ShopAufSet` 6'449 Auftraege, davon 3'858 im Forecast-Fenster 09.10. bis 06.11.; je Abteilung TX 539, DW 875, TR5 492, SEH 40, **ohne Abteilung („?“) 1'912**. Die Disponenten dieser Auftraege kommen in der Zuordnung `ShopfloorForecast.DefaultPrefix` nicht vor; haeufigste in der Woche ab 12.10.: 025 (91), SE1 (74), 024 (67), PKA (43), SL1 (42), SE2 (38), 019, 022, 018, SL3. Welche davon zu welcher Abteilung gehoeren, muss die Produktion festlegen (nicht geraten).
*Ueberholt 2026-10-14:* Die Zuordnung ist mit dem Feldmapping-Excel festgelegt (Disponentenliste von Fabio, 13.10.), siehe Abschnitt 12.

*Vorbereitung (Stand vor dem Umsetzen):*

Die automatische Befuellung aus SAP kommt ueber neue OData-Sets `ShopZd05Set` (Report ZD05, Fehlteile) und `ShopAufSet`
(Plan-/Fertigungsauftraege). Sie rufen die Logik der Schnittstelle **ohne HTTP** auf:

```csharp
store.ApplyPush(new ShopfloorPush { Items = items }, "SAP");
```

`ShopfloorStore.ApplyPush(ShopfloorPush push, string source)` ist dieselbe Methode, die der Endpunkt `integration/push` nutzt.
Items wie im Body: `{ "module": "zd05", "day": "...", "rows": [...] }` (ersetzt den Tagesstand, Bemerkung, Liefertermin und
Code werden vom Vortag uebernommen), `{ "module": "planauftraege", "rows": [...] }`, Tageswerte mit `fields`, Listen mit
`match`/`create`. Geschrieben wird als `SAP-Schnittstelle`, die Felder erhalten den blauen SAP-Punkt. Der Store kommt
aus `ShopfloorStoreProvider.Store` (Singleton, per DI).

## 9. Abweichungen vom Python-Original

- Bearbeiter = Windows-Konto statt frei gewaehltem Kuerzel (siehe 3).
- Pflichtheader `X-User` fuer Aenderungen, Zugriffssperre, Token-Ausnahme fuer die Schnittstelle (neu).
- Ohne `settings.ini`: Token, Pfade und Sicherung stehen in `appsettings.json`. Kein Token wird mehr automatisch erzeugt.
- Mailversand und Tagesuebersicht fehlen (siehe 7).
- Unbekannte Routen unter `/shopfloor/api` liefern 404 ohne Text, nicht den SPA-Fallback der Startseite.
- Fehlertexte bei ungueltigen Zahlen (`/api/zd05/week`) sind eigene deutsche Texte statt Python-Meldungen.
- Zahlen im JSON koennen als Ganzzahl statt `x.0` erscheinen (kein Unterschied fuer die Oberflaeche).

## 10. Tests

`TrafagSalesExporter.Tests`: `ShopfloorZd05Tests` (Uebernahme Bemerkung/Liefertermin/Code, neu/erledigt, Kennzahl),
`ShopfloorForecastTests` (Abteilungszuordnung, Import-Ersatz im Datumsbereich, Planwerte), `ShopfloorStoreTests`
(Rundlauf Eintraege und Tageswerte, Push mit match/create, CSV, Mail-Postausgang, Startdatenbank, Sicherung),
`ShopfloorAccessTests` (freigegeben/nicht freigegeben, mit und ohne Domaene), `ShopfloorEndpointTests` (echter Kestrel-Host:
403, Pflichtheader, Token, Schreiben mit Windows-Konto).

Hinweis aus dem Aufbau: Lambdas fuer `MapPost` mit `async` muessen `async Task<IResult> (...)` heissen, sonst liefert die Pipeline
mit Endpoint-Filter einen leeren 200er (gemessen, vom Endpunkt-Test gefunden).

## 11. Einbau in `Program.cs` (*erledigt 2026-10-07*)

```csharp
using TrafagSalesExporter.Services.Shopfloor;                      // bei den usings
builder.Services.AddShopfloor(builder.Configuration);              // nach AddAuthorization(...)
app.UseShopfloorAccess();                                          // direkt VOR app.UseStaticFiles();
app.MapShopfloor();                                                // vor app.MapRazorComponents<...>()
```

## 12. Feld-Mapping SAP/MES (Stand Excel 2026-10-14, `b613f7c`)

Quelle: `docs/Shopfloor_SAP_Feldmapping_2026-10-14.xlsx` (Kopie aus Ingos Downloads vom 2026-10-14 07:16). Blatt „Feld-Mapping“
mit 134 Schnittstellenfeldern, Blatt „Disponenten“ mit der SAP-Liste „Disponent fuer Auftrag“ (Screenshots Fabio, 13.10.).

**Festgelegt im Excel und uebernommen:**

1. **Abteilung ueber den Disponenten (Werk 1100):** SEH = S* (SB1-5, SE1-4, SK1-3, SL1-5, SPB), TR5 = EK*, TX = EL*, DW = D*,
   CZ = 017 bis 028 (exakte Codes, damit 010, 012, 013, 015, 016 nicht mitlaufen), MTS ohne Disponent. Steht in
   `forecast_prefix` von `shopfloor_config.json` (massgebend, `ShopfloorStore` liest es) und gleich in `ShopfloorForecast.DefaultPrefix`.
   *Geaendert:* 012 (PPD / Sensoren OEM) zaehlte bisher zu SEH (aus `forecast.py`), im Excel steht es auf „pruefen (SEH?)“ und ist jetzt
   ohne Abteilung. Ohne Abteilung bleiben ausserdem 001-005, 010, 012, 013, 015, 016, 030, 031, 099, A99, N15, PKA, TL1, TPT.
   Die gespeicherten Forecast-Auftraege bekommen die neue Abteilung erst beim naechsten SAP-Abgleich (05:45, 12:45 oder `POST sap/sync`; seit 2026-10-16 04:00 statt 05:45).
2. **Quelle:** aus dem MES kommen nur die fuenf FPY-Werte (`seh/tr5/tx/dw/cz.fpy`), alle anderen 129 Felder aus SAP. 26 Felder
   (Produzierte Mengen, CZ-Mengen, MTF-Verfuegbarkeit, Sensorbestaende) standen vorher auf `mes`.
3. **Mapping je Feld:** jedes Feld in `shopfloor_config.json` hat ein Objekt `sap` mit `vorschlag_tabelle`, `vorschlag_feld`,
   `vorschlag_odata` (Spalten G-I, Vorschlag nach SAP-Standard, **nicht geprueft**), `tabelle`, `feld` (Spalten J/K, Ingo), `selektion`,
   `status`, `bemerkung`. `GET integration/schema` liefert es mit, die Seite „Schnittstelle SAP / MES“ zeigt es (Vorschlaege kursiv).
   Uebernahme per Skript aus dem Excel (Zeilen ab 4, Schluessel Spalte D `modul.feld`, leere Werte weggelassen). Wenn Ingo die gelben
   Spalten J-N fuellt, das Excel neu ablegen und dieselbe Uebernahme wiederholen; die Konfiguration nicht von Hand auseinanderlaufen lassen.

**Offen (aus dem Excel):**

- Uebergabe taeglich 04:00 an `integration/push`: im Excel festgelegt, gebaut ist der Abruf durch die App (`ShopfloorSapSync`
  05:45 und 12:45 ueber OData). Ein echter Push aus SAP braucht Token und eine IIS-Ausnahme (Abschnitt 3). Entscheid Ingo offen:
  Abruf um 04:00 oder Push aus SAP. *(Entschieden 2026-10-16: Abruf durch die App um 04:00 und 12:45, Abschnitt 14 und 15)*
- Alle 134 Felder haben Status „offen“, die Spalten J-N sind leer. Fachlich ungeklaert: VkNr, Typencode, Z-Tabelle hinter ZC23 (*ueberholt 2026-11-02: umsatz_plan kommt aus Fiori statt ZC23, Abschnitt 16*),
  Aufteilung Disponent 024 (Stecker/Kabel/Print), CZ-Mengen ohne eigenen Disponenten (Ministaten, Navistaten, DTP 8180), DL790/DLQ72,
  Schichtzuordnung TX ueber die Rueckmeldezeit, Anlagenverfuegbarkeit MTF.
- Disponenten auf „pruefen“: EL1, EL4, EL5, EL6, EL8 (TX), DL6, DS1, DS2, DSN, DW1 (DW), SPB (SEH), sowie 010, 012, 013, PKA, TL1, TPT.

## 13. Paket Fabio vom 2026-10-14: Patches und Schnittstelle (Stand 2026-10-15)

Abgelegt unter `docs/shopfloor_paket_2026-10-14/` (Original aus Ingos Downloads, zwei identische ZIP-Kopien).

**Patches (nur Oberflaeche, in `wwwroot/shopfloor/app.js` und `style.css` uebernommen):** angewendet mit Fabios
`apply_patch.js` gegen die Repo-Fassung (gleich der produktiven), zuerst `--check`, jede Stelle genau einmal gefunden, Syntax ok;
die `.bak`-Dateien des Skripts wurden nicht ins Repo uebernommen.

1. **ZD05 „Zu besprechen“:** neuer Filter mit Anzahl. Zu besprechen ist eine Position, die neu seit dem letzten Import ist, noch
   keinen Code hat oder deren Liefertermin ueberschritten ist. Solche Zeilen haben einen orangen Rand und Markierungen
   („LT ueberfaellig“, „ohne Code“). Im laufenden Shop-Floor ist der Filter automatisch aktiv. Startseite Punkt ZD05 zeigt
   zusaetzlich „x ohne Code“.
2. **Verkauf Go-for-it:** Kacheln oben im Verkauf: Go-for-it-Ziel des Monats (einmal pro Monat im Feld „Ziel festlegen“), Umsatz
   IST in % vom Ziel, fehlender Betrag (mit geplantem Umsatz ZC23; *seit Patch 05 vom 2026-11-02 erwarteter Umsatz aus Fiori, Abschnitt 16*), Auftragseingang mit Book to Bill. Konvention: der Eintrag vom
   Tag D ist der Stand bis D-1, der Monatserste gehoert zum Vormonat; das Ziel steht im bestehenden Tageswert `goforit` (am 2. des
   Monats bzw. auf dem Tag, der es schon traegt). Kein Backend, keine neue Tabelle.

**Schnittstelle (`1_Schnittstelle`):** `Shopfloor_SAP_Schnittstelle.xlsx` und `feldliste.json` mit allen 134 Feldern, Jobs 04:00,
Verkauf ueber CO-PA (wie KE30 Z0001-000006, Nettoerloes, Satzart A bzw. F, Buchungskreis 1100; Sparte 0003 = DW, 0005 = Transmitter),
Logistik aus ZC27 (Vortag, Gutmenge je Arbeitsplatz, MLE08 + MLE09 summiert), MES nur FPY, CZ vorerst zurueckgestellt.
Noch nicht in `shopfloor_config.json` uebernommen (dort steht das Mapping aus dem Excel vom 2026-10-14, Abschnitt 12).
*Teilweise ueberholt 2026-10-16:* Fabios Config-Patch 04 aus dem Paket vom 2026-10-16 ist uebernommen (Abschnitt 14);
die Feldliste selbst ist weiter nicht 1:1 eingespielt.

**Abweichung der Beispiele vom echten Push-Format (wichtig fuer den SAP-Job):** Fabios `beispiele/*.json` haben die Form
`{"module", "day", "source", "values"}`. Die Schnittstelle des Cockpits (`ShopfloorStore.ApplyPush`) erwartet
`{"source": "SAP", "items": [{"module": "verkauf", "day": "2026-10-01", "fields": {...}}]}`: Huelle `items`, Schluessel **`fields`**
statt `values`. Adresse ist `POST /BiDashboard/shopfloor/api/integration/push` mit `Authorization: Bearer <Shopfloor:ApiToken>`,
nicht `/api/integration/push`. `connectors/README.md` gibt es im C#-Port nicht. Fabio informieren, bevor der Job gebaut wird.
*Ueberholt 2026-10-15 (`f4e3f1b`, Entscheid Ingo „ohne Fabio korrigieren“):* Die Schnittstelle nimmt Fabios Format jetzt zusaetzlich an:
ein einzelnes Item ohne `items`-Huelle, `values` gleichwertig zu `fields`, und sie ist auch unter `/BiDashboard/api/integration/push`
erreichbar. Token-Pruefung auf beiden Adressen unveraendert (`Authorization: Bearer <Shopfloor:ApiToken>`). Fabio braucht nur noch
Server-Adresse und Token. Alle Feldnamen seiner zwei Beispiele sind in der Konfiguration bekannt (geprueft 2026-10-15). Test
`Push_Im_Format_Aus_Fabios_Paket_Ueber_Beide_Adressen`.

## 14. Paket Fabio vom 2026-10-16: Patch 03 und Config-Patch 04 (Stand 2026-10-16)

Abgelegt unter `docs/shopfloor_paket_2026-10-16/` (aus `Shopfloor_Deploy_2026-10-16.zip`). Commit `b2103a4`.
**Produktiv seit 2026-10-16 07:06**, in Ingos Chrome geprueft: Lieferzeiten-Seite, Ampel-Karte, Forecast DS (DS1/DS2) getrennt,
DW1 ohne Abteilung. Speichertest mit Freigabe Ingo produktiv: Ampel SEH Orange am 16.10. gesetzt (blieb nach Neuladen, oranger Punkt
auf der Startseite) und per API mit `null` wieder entfernt (Zeile leer, Startseite wieder „noch nicht erfasst“, Verlauf zeigt beides).
*Ueberholt:* „in der Oberflaeche nicht loeschbar“. Seit `e6c007f` (produktiv 07:37) entfernt ein zweiter Klick auf die heute
gesetzte Farbe den heutigen Status (Hinweis im Tooltip); eine Farbe aus einem Vortag wird mit dem Klick fuer heute bestaetigt. Produktiv
geprueft: Rot gesetzt, nochmals geklickt, Zeile leer, Startseite „noch nicht erfasst“. DS zeigt „Leistung fehlt“,
bis die Leistung (Stk/FTE) im Forecast erfasst ist.

**Eingespielt mit Fabios Skripten, je zuerst `--check`:**

1. `3_Config/apply_config.js` auf `Services/Shopfloor/shopfloor_config.json`: PPD ohne `verzug_mts` (Summe `verzug_total` ohne
   MTS), Verlaufskacheln (`trend`) fuer SEH/TR5/TX/DW (Produktion, Vorrat 1 Mte, Vorrat total, offen KW, Leistung; SEH auch FPY)
   und PPD (Verzug und Terminverschiebungen total/SEH/TR5/TX/DW), Liste `ampel` (gruen/orange/rot), Felder `ampel`, `ampel_pct`,
   `ampel_text` in zehn Bereichen, `lz_grund` in SEH/TR5/TX/DW, Forecast-Praefixe DW und neu DS.
2. `2_Patch/apply_patch.js` auf `wwwroot/shopfloor`: 01 und 02 uebersprungen (schon drin), 03 „Wuensche D. Tobler“ angewendet
   (Verlaufskacheln, Ampel pro Bereich auf Abteilungsseite und Startseite, Menuepunkt „Lieferzeiten“, Forecast-Zeile DS).
   Die `.bak`-Dateien der Skripte sind nicht im Repo.

**Zwei Korrekturen, weil das Paket fuer Fabios Python-Fassung geschrieben ist:**

- Der C#-Port liest die Quelle eines Felds aus `src`, nicht aus `planned_source` (das gibt es nur in der Ausgabe von
  `/api/integration/schema`). Der Patch setzte bei `seh.fpy` nur `planned_source = sap`; jetzt `src = sap`, SAP-Hinweis auf
  `C_MFGORDERITEMSCRAPAMTQRY_CDS` (Job J11). Damit 129 Felder SAP und 4 MES (nur noch FPY TR5/TX/DW/CZ).
- Fabios DW-Liste endet mit dem Praefix `DW`; damit waere DW1 (Ruestpapiere) weiter bei DW gelandet, obwohl er nach dem Deploy
  pruefen will, dass DW1 nicht mehr zugeordnet ist (seine Checkliste nennt genau diese Abhilfe). `DW` ist aus der Liste entfernt;
  DW1 und DL6 erscheinen unter „nicht zugeordnet“, DW2 bleibt DW. `ShopfloorForecast.DefaultPrefix` und `Depts` sind
  nachgezogen (DS als Abteilung).

**Tests:** `ShopfloorForecastTests` (Zuordnung DS1/DS2/DSN = DS, DW1/DL6 = ?, DW2/DB1/D10 = DW; 129 SAP / 4 MES) und neu
`Ampel_Und_Lieferzeit_Grund_Werden_Gespeichert`. Release-Worktree `1240/1240`.

**Nicht Teil dieses Einspielens (Fabios Schritte 2 bis 8a):** Die Jobs J2 bis J11 (Verkauf CO-PA, Logistik nach ZC27, Tagesmengen,
Auftragsvorrat, FPY SEH) sind weder im Paket (kein Programm, nur Excel mit Quelle und Selektion) noch im Cockpit gebaut. Deshalb
ist auch kein Erstlauf moeglich. ZD05 (J1) laeuft im Cockpit selbst (`Shopfloor:SapSyncTimes`, Werktage). *Ueberholt:* „05:45 und
12:45, Umstellung auf 04:00 offen“. Entscheid Ingo 2026-10-16: **04:00 und 12:45** (der Mittagslauf bleibt). Offen von Fabio: Lieferzeit-Ziele (Daniel Tobler), Kuerzel
Ergebnisbereich CE1xxxx. *Ueberholt 2026-11-02:* Ergebnisbereich 1000 / `CE11000` (Abschnitt 16; im Repo schon seit Juni aus dem Produktsparten-Mapping bekannt).

**Fabios Pakete ohne Nacharbeit (2026-10-16, `e6c007f`):** `ShopfloorConfig` uebernimmt ein `planned_source` am Feld nach `src` und
entfernt es (auch in `/api/config`); ohne `planned_source` wird die Datei unveraendert ausgeliefert. Test
`Planned_Source_Aus_Fabios_Paketen_Gilt_Als_Quelle`. In der abgelegten Kopie `3_Config/config_patch.js` ist die DW-Liste ohne `DW`
und FPY setzt zusaetzlich `src`; Fabio sollte diese Fassung in seine Vorlage uebernehmen. Weiter offen: Jobs J2 bis J11, Lieferzeit-Ziele.

## 15. Mengen aus SAP: Logistik (J5), Tagesmengen (J8), FPY SEH (J11) (Stand 2026-10-16)

Auftrag: Fabios Mail vom 16.10. (von Ingo weitergeleitet). Klarstellung Fabio: das Cockpit holt per OData selbst, die Jobs
J1 bis J11 sind eine Liste von Datenabfragen, keine SAP-Jobs.

- **SAP:** neue Sets `ShopRmSet` (Logik von ZC27 `ZPP_RM_MENGEN`, in T76 gelesen) und `ShopProdSet` (Fertigungsauftraege
  je Istendtermin). In T76 aktiv und gegen ZC27 gleich (MLE01 197, MLE08/09 306/1'044, Variante `/PPA EXX72` 836).
  Transport `T76K912740` (Strukturen) und `T76K912738` (Klassen, dort noch vom ZC23-Ausbau gesperrt); Ingo transportiert.
  Einzelheiten `saptasks/shopfloor_sap/NOTES.md`.
- **Cockpit** (`2bc54bd`, produktiv 09:00): `ShopfloorSapMengen` im SAP-Abgleich (04:00, 12:45). Eintrag vom Tag D = Stand bis
  D-1, Montag Freitag bis Sonntag. Logistik MLE01/MLE02/MLM01/MLE04 je eigener ZC27-Lauf, MLE08+MLE09 zusammen; `tr5.prod` mit
  der EXX72-Gruppe (11 Arbeitsplaetze, Typencode 8*); `seh.prod` = WE-Menge S* am Vortag; `seh.fpy` = WE / Gesamt der KW des
  Vortags. Manuell erfasste Werte werden nicht ueberschrieben. Schalter `Shopfloor:SapMengenEnabled` **aus**, bis die
  Vorschau `GET shopfloor/api/sap/mengen?tag=2026-10-14` in P76 Fabios Kontrollwerte trifft (MLE01 673, MLE02 526, MLE04 542,
  MLM01 193, MLE08+09 1'065). Heute liefert sie 502 „Set noch nicht transportiert“.
- **Weitere Punkte aus der Mail:** Ampel, Ampel-Text, Erfuellung und Lieferzeit-Grund produktiv gespeichert und wieder entfernt
  (geprueft 16.10.). Versionsnummer in `index.html` ist nicht noetig: `/shopfloor/*` geht seit 2026-10-08 mit `no-cache` und
  ETag raus, der Browser holt neue Dateien ohne Strg+F5. Ein geleerter Tagessatz wird seit `180f9ef` geloescht statt leer
  zu bleiben. ZD05 bleibt auf 04:00 und 12:45 (Entscheid Ingo, obwohl Fabio 05:45 reichen wuerde).
- **Nicht gebaut:** J2/J3 Verkauf (Ergebnisbereich, Wertfelder, Merkmal Produktsparte fehlen; Fabio hat keine Berechtigung fuer
  KEA0, Ingo schaut nach), J6 Auftragsvorrat (ZC22), Historie nachladen (erst nach der Pruefung, nur leere Tage).
  *Teilweise ueberholt am 2026-11-02:* KEA0 ist gelesen (Abschnitt 16); J2/J3 bleiben ungebaut.

*Nachtrag 2026-10-16 09:51:* **produktiv.** Transporte in P76, Vorschau gleich Fabios Kontrollwerten (Logistik 13.10. alle fuenf Felder,
FPY SEH KW38 bis KW41), `Shopfloor:SapMengenEnabled = true` (`9d6b5d2`), Erstlauf fuer den 16.10. geschrieben. Falle P76: zwei
Anwendungsserver, der Gateway-Cache musste auf `travp762` geleert werden (Einzelheiten `saptasks/shopfloor_sap/NOTES.md` Abschnitt 7).
Die Aussage „Schalter aus“ oben ist damit ueberholt.

*Nachtrag 2026-10-19 10:04:* **Produktionstag statt Abfragetag** (Feedback Logistik ueber Fabio). Eintrag vom Tag D = ERSDA bzw.
Istendtermin D; die Aussage „Eintrag vom Tag D = Stand bis D-1, Montag Freitag bis Sonntag“ oben ist ueberholt. Der Abgleich
schreibt heute und die drei Tage davor; ein Bereich ohne Rueckmeldung bleibt leer statt 0. Neu `dw.prod` aus DL790. 15. bis
19.10. umgebucht. TX aus ZC22 noch nicht gebaut. Einzelheiten `saptasks/shopfloor_sap/NOTES.md` Abschnitt 8.

## 16. Paket Fabio vom 2026-11-01: Patch 04/05, Verkauf ueber Fiori (J4), KEA0 (Stand 2026-11-02)

Auftrag Ingo 02.11. („mach 1-3“), Mail Fabio mit `sf.zip`. Paket abgelegt unter `docs/shopfloor_paket_2026-11-01/` (Freigabe Ingo,
das Excel enthaelt Kontrollwerte in CHF). Commit `82f4f52`, produktiv 2026-11-02 08:21.

**1. Patches und Config, eingespielt mit Fabios Skripten, je zuerst `--check`:**

- `2_Patch/apply_patch.js` auf `wwwroot/shopfloor`: 01 bis 03 uebersprungen, **04** (PPD: TV SEH/TR5/TX/DW = Summe `menge_rs` der offenen
  Positionen von `rs_seh/tr5/tx/dw`, beim Oeffnen von PPD nur fuer heute gespeichert, Felder dann schreibgeschuetzt mit Marke „RS“) und
  **05** (Go-for-it-Kachel „erwartet (Fiori)“ statt „geplant (ZC23)“) angewendet. Patch 04 ist **aus**, bis beim Modul `ppd`
  `"tv_from_rs": true` steht (`3_Config/tv_aus_rs_schalten.js`). Fabio: erst einschalten, wenn die Dispo die Rueckstandslisten im
  Dashboard pflegt (zuletzt geaendert 05.10.).
- `3_Config/config_verkauf_fiori.js` auf `shopfloor_config.json`: `ae_tr5` und `u_tr5` entfernt (nie befuellt, Transmitter = TR5 + TX,
  Produktsparte 0005), `ae_rest`/`u_rest` ohne sie, `umsatz_plan` heisst „Erwarteter Umsatz Monat (Fiori Umsatz prüfen)“ (Schluessel
  bleibt, Verlauf bleibt). Das vom Skript gesetzte `planned_source` ist wieder entfernt (das Feld hatte schon `src: sap`); das SAP-Mapping
  von `umsatz_plan` und `gutschriften` zeigt jetzt auf J4. Damit 127 SAP- und 4 MES-Felder (Test angepasst).
- `.bak`-Dateien der Skripte nicht im Repo. Gegen die Feldnamen des Ports geprueft (LEARNINGS 2026-10-16): Patch 04 nutzt `loadRecords`,
  `todayIso`, `S.daily`, `menge_rs`, `status_field`, `tv_*`; alles vorhanden, jede Ersetzungsstelle genau einmal.

**2. J4 Verkauf aus Fiori «Umsatz prüfen»** (`Services/Shopfloor/ShopfloorSapVerkauf.cs`, im SAP-Abgleich 04:00/12:45):

- `C_SALESANALYTICSQRY_1_CDS`, Set `C_SALESANALYTICSQRY_1(P_DisplayCurrency='CHF',P_ExchangeRateType='M')/Results`, nur die vier
  Kennzahlen im `$select` (die Query verdichtet auf eine Zeile), Filter `SalesOrganization eq '1100' and BillingDocDateYearMonth eq 'JJJJMM'`.
  Gateway-Wurzel und Mandant wie Operations KPI (`KpiGatewayRoot`, `KpiSapClient`), Benutzer der Einkauf-Verbindung.
- `umsatz_plan` = `SlsVolumeNetAmtInDspCrcy` + `OpnOutbDelivsForInvcNetAmtInDC` + `OpenSalesOrdersNetAmountInDC`,
  `gutschriften` = `CustCrdtMemoNetAmtInDspCrcy`. Monat = Monat des Vortags (am 1. der Vormonat; *(Ueberholt 2026-11-13 mittags, Abschnitt 22: Monat des letzten Arbeitstags)*), geschrieben auf den Abfragetag
  (Konvention Verkauf: Eintrag D = Stand bis D-1). Manuell erfasste Werte bleiben (`ShopfloorSapMengen.BuildItems`).
- Vorschau `GET shopfloor/api/sap/verkauf?tag=JJJJ-MM-TT`, schreiben `POST` (mit `X-User`). Schalter `Shopfloor:SapVerkaufEnabled`
  stand mit `82f4f52` auf false, bis die Vorschau fuer den 01.11. Fabios Kontrollwerte traf: 10/2026 **8'827'624** bzw. **110'412** CHF.
- *Erledigt 2026-11-02 08:36:* `82f4f52` produktiv seit 08:21 (bitgleich, ohne Alarm). Vorschau 01.11. (Monat 10/2026):
  **8'827'624.28** erwarteter Umsatz (Umsatz 8'695'910.24 + offene Lieferungen 131'008.06 + offene Auftraege 705.98) und
  **110'412.21** Gutschriften, **gleich Fabios Kontrollwerten**. Heute (Monat 11/2026) per `POST` geschrieben: 6'489'963.37 und
  3'632.05, Quelle SAP, zurueckgelesen. Danach `SapVerkaufEnabled = true` im Repo; der automatische Abgleich 04:00/12:45 schreibt
  erst nach dem naechsten Deploy (Stand siehe `docs/rag/DEPLOYMENT.md`). *Erledigt 2026-11-02 10:12:* nach dem Deploy `a445f30` (10:09)
  schrieb der Abgleich den Verkauf selbst (`umsatz_plan` 6'508'620.84 CHF, Quelle SAP-Schnittstelle).
- Tests `ShopfloorSapVerkaufTests` (Monat des Vortags, URL, Summe, ohne Zeile nichts, manueller Wert bleibt).

**3. KEA0 (fuer J2/J3 AE und Umsatz IST aus CO-PA), gelesen in T76 per SapProbe am 2026-11-02:**

| Punkt | Wert |
| --- | --- |
| Ergebnisbereich | **1000** (`TKA01`: Kostenrechnungskreis 1000 „Trafag Group“) |
| Tabelle Einzelposten | **`CE11000`** (kalkulatorische Ergebnisrechnung) |
| Merkmal Produktsparte | **`WWPSP`** (`RKEG_WWPSP`); nicht `SPART` (SD-Sparte, in den Stichproben `01`) |
| Satzart | `VRGAR` (A = Auftragseingang, F = Faktura); Periode `GJAHR`/`PERDE` |
| Wertfelder Nettoerloes | `VV100` Bruttoerloes, `VV110` Frachterloes, `VV200` Wiederverkaufsrabatt, `VV210` Mengenrabatt, `VV220` Sonstige Erloesminderung, `VV250` Waehrungsausgleich, `VV230` Verkaufsprovisionen, Skonto: `VV240` „Skonto kalk.“ oder `VV245` „Skonto echt FI“ |
| Weitere Merkmale | `WWPFA` Produktfamilie, `WWTYP` Typencode, `PAPH1` Produkthierarchie, `VKORG`, `BUKRS`, `KNDNR`, `ARTNR`, `PALEDGER` Waehrungstyp |

*Nachtrag 2026-11-02 (Abgleich mit Repo und Fabios Paketen):* `CE11000` und `WWPSP` waren nicht neu, sie stehen seit Juni 2026 im
Produktsparten-Mapping (`docs/PRODUCT_SPARTEN_MAPPING_2026-05-27.md`, `docs/abap/README_PRODSPARTE.md`); die Werte 0003 = DW und
0005 = Transmitter hat Fabio am 16.10. geliefert. Waehrung: Fabio legt im Excel „Buchungskreiswaehrung CHF“ fest, und `CE11000` hat fuer
Buchungskreis 1100, Satzart F nur `PALEDGER = 01` (T76, Abfrage `PALEDGER <> '01'` ohne Treffer); keine Frage noetig.
Offen fuer J2/J3 nur noch, welches Skonto-Feld der KE30-Bericht Z0001-000006 abzieht (`VV240` oder `VV245`): **selbst entscheiden**, indem
beide Varianten in P76 gegen Fabios Kontrollwerte Sep 2026 gerechnet werden (IST 7'878'114.69, AE 6'531'197.94), keine Frage an Fabio.
Ebenso aus seinem Paket vom 16.10. (LIESMICH): nach dem ersten Lauf die Historie Verkauf ab 01.01.2026 nachladen, nur leere Tage. T76 hat nur Daten bis etwa April 2026, die
Kontrollwerte Sep/Okt lassen sich erst in P76 nachrechnen. Lesen von `CE11000` braucht ein eigenes Set oder einen Report (zu gross fuer
`RFC_READ_TABLE` ohne Verdichtung).

**Fragen an Fabio aus Punkt 5 der Mail (PPD-Verzug aus ZC22, nicht gebaut):** nur eine: `verzug_dw` mit Disponent `DW*` weicht von der
Abteilung DW = `D*` ab (DW1 Ruestpapiere waere dabei, DB1/D10 nicht); in Repo, Paketen und Sitzungsprotokollen gibt es dazu keine fruehere
Antwort (geprueft 2026-11-02). Selbst zu tun: Bedeutung der ZC22-Schalter „mit Vorgangsdaten“ und „mit Planauftraegen“ im Quelltext lesen.
Von Fabio bereits angekuendigt, nicht fragen: Selektion `verzug_seh` folgt, Untergrenze 01.01.2026 bis zur Klaerung. Mail-Entwurf an Fabio
in Ingos Downloads (`Mail_Fabio_Shopfloor_Paket_2026-11-01_Fragen.eml`). Dazu: Fabios Excel nennt
fuer J5/J8 noch „Vortag, Montag Fr+Sa+So“, bei uns gilt seit 2026-10-19 der Produktionstag (Abschnitt 15).
*Erledigt 2026-11-02 nachmittags:* Ingo hat die Mail geschickt, Fabio hat geantwortet (Definition PPD, A. Tran): DW = `D*` ohne
DW1/DL6, also wie die Abteilung; dazu Untergrenze und Vorzeichen. Der PPD-Verzug ist gebaut, siehe Abschnitt 17. Der Mail-Entwurf ist
damit erledigt.

## 17. PPD-Verzug aus ZC22 (Mail Fabio 2026-11-02, Stand 2026-11-02)

Auftrag Ingo („shopfloormail vorher“, vor der KPI-Kundensicht). Fabios Definition (Mail 02.11., Feldliste `ppd.verzug_*` im Excel
`1.xlsx`, Blatt Feld-Mapping): ZC22 (`ZM_OFFENE_FAUF`), Werk 1100, mit Planauftraegen und Vorgangsdaten, ohne erledigte, Summe offene
Menge, Abfragetag; Disponenten SEH `S*`, TR5 `EK*`, TX `EL*`, DW `D*` ohne DW1/DL6 (inkl. DS1/DS2/DSN); Material 1 bis 99999. *(Ueberholt 2026-11-13 mittags, Abschnitt 22: DW `D*` ohne Ausnahmen, Material 1-99999 nur TR5 und DW, Eckendtermin ab 01.01.2026.)*
**Mail und Excel weichen an zwei Stellen ab, die Mail gilt (neuer, ausdruecklich):** Eckendtermin *ohne* Untergrenze bis Vortag (das Excel
nennt noch 01.01.2026, wie Anh Nhi; damit fiele ab Januar 2027 der Verzug aus 2026 weg) und **positive** Werte wie bisher im Dashboard
(das Excel sagt „als negative Zahl gefuehrt“).

**Was ZC22 tatsaechlich rechnet (Quelltext `docs/abap/ZM_OFFENE_FAUF.abap` gelesen):** Die Spalte heisst „Positionsmenge“ und ist
`AFPO-PSMNG` (Gesamtmenge, nicht Gesamt minus geliefert) bzw. bei Planauftraegen `PLAF-GSMNG`. „Ohne erledigte“ = `ELIKZ` und `DNREL`
leer (erste Position je Auftrag). „Mit Planauftraegen“ = `PLAF` mit `UMSKZ = X` und `BESKZ <> F`. „Mit Vorgangsdaten“ fuellt nur
Vorgang und Arbeitsplatz und aendert die Summe nicht. Das bisherige `ShopAufSet` (Forecast) rechnet anders (PSMNG minus WEMNG, ohne
UMSKZ, nur 60 Tage) und taugt deshalb nicht als Quelle.

**SAP (T76, eigener Auftrag `T76K912797`, Aufgabe `T76K912798`, nur `ZCL_ZPOWERBI_EINKAUF_DPC_EXT` GET_ENTITYSET):** neuer Modus im
bestehenden `ShopAufSet` mit Filter `Typ eq 'VZ'`: offene Fertigungsauftraege und Planauftraege wie ZC22, Eckendtermin vor dem
Stichtag ohne Untergrenze, Zeilen mit Typ `VF`/`VP`, Menge = Positionsmenge. Kein neues Property, also keine Aenderung an der
MPC-Klasse (die liegt im offenen Auftrag `T76K912793` der Sitzung Zeichnungsaenderung) und kein Cache-Leeren. Quelltext
`docs/abap/ZSHOP_VERZUG_ADD.abap`, vorher/neu unter `saptasks/shopfloor_sap/DPC_EXT_GET_ENTITYSET_2026-11-02_verzug_*.abap`;
aktiviert ohne Fehlerdialog, rueckgelesen identisch. Schutz: Stichtag hoechstens 7 Tage zurueck, mehr als 100'000 Zeilen = Fehler.

**Abgleich in T76 am 2026-11-02** (lokaler Testreport, `SUBMIT ZM_OFFENE_FAUF` mit Fabios Selektion gegen den neuen Modus, je
Auftrag verglichen):

| Abteilung | ZC22 Auftraege / Menge | ShopAufSet VZ |
| --- | --- | --- |
| DW | 1'570 / 49'526 | gleich |
| TR5 | 786 / 41'127 | gleich |
| TX | 1'349 / 73'895 | gleich |
| SEH | 0 / 0 | gleich |

Unterschiede je Auftrag: 0. Laufzeit ZC22 rund 6 Minuten, der neue Modus 0,1 s. Gateway-Client T76: Modus VZ 200, bisheriger
Forecast-Aufruf weiterhin 200, Stichtag 01.01.2026 400 (Schutz).

**Offen, Rueckfrage an Fabio:** SEH ergibt mit „Material 1-99999“ immer 0. Alle offenen SEH-Auftraege in T76 haben alphanumerische
Materialnummern (B62622, C11095, B55118 ...), der Bereich 1 bis 99999 trifft nur numerische Fertigprodukte. Soll fuer SEH der
Materialfilter wegfallen? Bis zur Antwort rechnet das Cockpit wie das Excel. *(Beantwortet 2026-11-13: Fabio nennt nach Klaerung mit Sergio/Anh Nhi keinen Materialfilter mehr, Verzug laeuft ohne, Abschnitt 21.)*

**Cockpit (`27badb2`):** `Services/Shopfloor/ShopfloorSapVerzug.cs` (Abteilung je Disponent, Material 1-99999, Summe positiv,
Fehler statt Zahl, wenn das System den Modus nicht kennt), Aufruf im SAP-Abgleich 04:00/12:45 ueber `ShopfloorSapSync`, geschrieben
auf den Abfragetag ueber `ApplyPush` (manuell erfasste Werte bleiben), Endpunkte `GET/POST shopfloor/api/sap/verzug?tag=`, Schalter
`Shopfloor:SapVerzugEnabled` (Vorgabe aus), Config `ppd.verzug_*` mit Quelle und Selektion, Tests `ShopfloorSapVerzugTests`.
Suite 1345/1345 im Release-Worktree. *Nachtrag:* Code mit dem Deploy 2026-11-02 13:57 (`187f8a0`) produktiv, Schalter weiter aus.

**Reihenfolge bis produktiv:** (1) Ingo gibt `T76K912797` frei und importiert nach P76 (*erledigt 02.11.*); (2) Deploy (*erledigt 13:57*); (3) Vorschau
`GET shopfloor/api/sap/verzug` in P76 gegen ZC22 (Fabio/Anh Nhi); (4) `SapVerzugEnabled = true`. Vor dem Import liefert die Vorschau
die Meldung „Transport T76K912797 fehlt“, keine falsche Zahl.

*Nachtrag 2026-11-02 abends:* Ingo hat `T76K912797` und `T76K912793` (Zeivr, Sitzung 6d) nach P76 importiert. Vorschau
`GET shopfloor/api/sap/verzug?tag=2026-11-02` aus P76: 188 Zeilen, TR5 507 (13 Auftraege), TX 64 (4), DW 60 (12), SEH 0. Gateway-Caches
in P76 auf Auftrag Ingo geleert (eigene Sitzung, `trasp76s`, SM51 zeigt weiter nur diese Instanz). Gateway Client P76: `$metadata` 200
(382'030), `ShopAufSet` Typ VZ 200, `MARA001Set?$select=Matnr,Zeivr` 200, alte Abfrage `Matnr,Mstae,Matkl` 200. **Offen:** Abgleich der
Vorschau gegen ZC22 in P76 (Fabio/Anh Nhi oder auf Auftrag), danach `SapVerzugEnabled = true`.

## 18. Paket Fabio vom 2026-11-07 (SAMSTAG.zip): Patch 06/07, zwei Config-Wuensche (Stand 2026-11-09)

*Erledigt 2026-11-09 07:23:* Paket unter `docs/shopfloor_paket_2026-11-07/`. Mit Fabios `apply_patch.js` (zuerst `--check`) in `wwwroot/shopfloor/` eingespielt, 01 bis 05 korrekt uebersprungen:

- **Patch 06:** Terminverschiebungen aus den Rueckstandslisten zaehlen als offen, wenn „Datum Abschluss“ leer ist (wie der Excel-Filter „Offen“), der Status wird nicht mehr ausgewertet. Wirkt erst mit eingeschaltetem Patch 04 (`tv_from_rs`).
- **Patch 07:** Werte mit SAP/MES-Kennzeichen (`meta`) sind im Tagesraster schreibgeschuetzt (Schloss, Tooltip). Abschaltbar ohne Code mit `"lock_ext": false` in `shopfloor_config.json`.

Commit `fd345e7`, Release-Worktree 1460/1460, deployed 07:23 bitgleich ohne Alarm; auf dem Server `app.js`/`style.css` mit beiden Markern geprueft.

**Bewusst noch nicht eingespielt:** `config_logistik_dw_soll.js` (Logistik „DW SOLL Verpacken“ = `dw.lieferbereit` DLQ72 statt DL790) und `config_seh_tagesmenge_sap.js` (SEH „Offene Tagesmenge“ `planned_source` = sap). Beide Quellfelder stehen in Fabios Liste `Shopfloor_Was_fehlt_2026-11-07.xlsx` auf „definiert, fehlt, Ingo einbauen“; unser SAP-Abruf fuellt `dw.lieferbereit` nicht (kein Treffer im Code). Mit der DW-Config waere der Logistik-Sollwert heute leer. Reihenfolge: erst SAP-Abruf bauen (DLQ72 nach ZC27-Logik, Produktionstag; SEH Tagesziel aus ZC22 Bucket „Tag“, Kontrolle Fabio Mo 09.11.: 2814), dann die beiden Configs.

**Offen aus Patch 07 (Backend, Fabios Hinweis):** POST `api/daily` soll Aenderungen an Feldern mit `meta.src` SAP/MES abweisen oder ignorieren, und der naechste SAP-Lauf soll manuell ueberschriebene SAP-Felder wieder mit SAP-Wert und `meta` setzen (Beispiel SEH prod 02.11., SAP-Kennzeichen fehlt seither). Die Oberflaeche allein schuetzt nicht vor direkten API-Aufrufen.

## 19. Mail Fabio 09.11.: Verzug in P76 abgeglichen, Auftragsvorrat (Typ VR) gebaut (Stand 2026-11-09)

Fabio (Mail 09.11.) fragt nach Terminen fuer a) ZC22-Vorrat, offene KW, Offene Tagesmenge SEH (danach TR5, DW, TX) und b) PPD-Verzug.
Auftrag Ingo („1. ja 2. ja“): a) bauen, b) ZC22 in P76 lesend laufen lassen.

**b) PPD-Verzug, P76 09.11.:** ZC22 in einer eigenen P76-Sitzung (`.tmp_sap_probe/P76Zc22Lesen.vbs`, nur lesen, danach geschlossen;
die Listenzeilen gibt SAP GUI Scripting in P76 nicht heraus, deshalb Liste per `%PC` unkonvertiert in den Scratchpad gesichert).
Disponent D bis SZZ, Eckendtermin bis 08.11., Material 1-99999, mit Planauftraegen:

| Abteilung | ZC22 P76 ohne Layoutfilter | Vorschau `GET sap/verzug?tag=2026-11-09` |
| --- | --- | --- |
| DW | 9 / 185 | 9 / 185 |
| TR5 | 11 / 465 | 11 / 465 |
| TX | 11 / 310 | 11 / 310 |
| SEH | 0 | 0 |

Exakt gleich. **Zwei Befunde fuer Fabio, vor dem Einschalten (`SapVerzugEnabled` bleibt aus):**
1. Das ZC22-Standardlayout in P76 (globales Layout `/ P00 TX`, siehe `docs/abap/README_ZM_OFFENE_FAUF_BEDARFSVERURSACHER.md`) filtert auf
   **Arbeitsplatz und Systemstatus**; mit Filter zeigt ZC22 TR5 7 / 226 und TX 1 / 50. Die Definition der Produktionsplanung nennt kein
   Layout; das Cockpit rechnet ohne.
2. **Material 1-99999** (Definition PPD, A. Tran, fuer alle vier Abteilungen) laesst SEH immer bei 0: alle SEH-Materialien sind
   alphanumerisch (B…, C…), auch in P76 (*berichtigt: die Aussage im Chat vom 09.11., SEH habe in P76 numerische Materialien, war falsch*).
   Die Rueckfrage aus Abschnitt 17 ist damit weiter offen. *(Beantwortet 2026-11-13, Abschnitt 21: ohne Material- und ohne Layoutfilter.)*

**a) Auftragsvorrat (Typ VR):** Der Verzug-Modus erlaubt hoechstens einen Tag Vorschau; deshalb im selben Block von `ShopAufSet` ein Typ
`VR`: dieselbe Abfrage (offene Fertigungsauftraege und Planauftraege wie ZC22), aber Eckendtermin-Grenze `99991231`. T76, **neuer Auftrag
`T76K912860`** (Aufgabe `T76K912861`, nur `METH ZCL_ZPOWERBI_EINKAUF_DPC_EXT GET_ENTITYSET`), erst nach Freigabe von `T76K912837`
(QmMeldungSet sperrte die Methode, Entscheid Ingo). Quelltext vorher/neu `saptasks/shopfloor_sap/DPC_EXT_GET_ENTITYSET_2026-11-09_vorrat_*.abap`
(3 Stellen, 8 Zeilen), aktiviert, rueckgelesen.
- **Abgleich T76** (Testreport `saptasks/shopfloor_sap/Z_KOI_SHOP_VR_TEST.abap`, voruebergehend im `$TMP`-Report `Z_KOI_ZLO_FIX26_TEST`;
  ZC22 per `SUBMIT` mit `cl_salv_bs_runtime_info`): SEH (S00 bis SZZ) **1'877 Auftraege / 179'981 Stk., je Auftrag gleich ZC22**, 0
  Abweichungen; VR liefert fuer Werk 1100 insgesamt 10'938 Zeilen.
- **Kein Materialfilter:** Fabios Schnittstelle (`1.xlsx`, `Shopfloor_SAP_Schnittstelle_2026-11-02.xlsx`) definiert den Vorrat ohne;
  seine Kontrolle SEH 159'661 (07.11.) passt nur so (P76 09.11. ohne Filter 157'502, mit Filter 0). Die Zeile „Material 1-99999“ in
  `Shopfloor_Was_fehlt_2026-11-07.xlsx` gilt als uebernommen aus dem Verzug.
- **Cockpit (`01fceec`, produktiv 14:12, Schalter `Shopfloor:SapVorratEnabled` aus):** `Services/Shopfloor/ShopfloorSapVorrat.cs`.
  Buckets ab dem Abfragetag D, kumuliert und inkl. Ueberfaelliger: `vorrat_total`; `vorrat_1m` bis Monatsende; `vorrat_2m` bis Ende
  Folgemonat; `vorrat_3m` bis Ende uebernaechster Monat; `offen_kw` bis Sonntag der KW; nur SEH `ziel` bis D. Module seh, tr5, tx, dw. *(Ueberholt 2026-11-13 mittags, Abschnitt 22: rollend D + 1/2/3 Monate bzw. DW D + 4/8/12 Wochen; TR5 und DW Material 1-99999.)*
  Schreiben ueber `ApplyPush` (manuelle Werte bleiben), Aufruf im SAP-Abgleich 04:00/12:45, Vorschau `GET/POST shopfloor/api/sap/vorrat?tag=`,
  Tests `ShopfloorSapVorratTests` (1465/1465). Vor dem Import liefert die Vorschau 502 „Transport T76K912860 fehlt“.
- **Nicht gebaut:** TX `plan5` („Eckendtermin naechste 5 AT“, Grenze nicht eindeutig), Layoutfilter (siehe b).

**Reihenfolge bis produktiv:** (1) Ingo gibt `T76K912860` frei und importiert; (2) Gateway-Caches P76 nur falls noetig (keine neue
Property); (3) Vorschau `GET sap/vorrat` gegen ZC22 P76 (SEH heute 157'502); (4) `SapVorratEnabled = true`, danach Fabios
`config_seh_tagesmenge_sap.js`.

*Nachtrag 2026-11-09 abends:* Ingo hat `T76K912860` nach P76 importiert. Vorschau `GET sap/vorrat?tag=2026-11-09` gegen ZC22 P76 (eigene
Sitzung, ohne Layoutfilter, `%PC`): **SEH 1'914 Auftraege, total 157'556, 3 Mte 70'175, 2 Mte 47'960, 1 Mte 31'191, KW 8'840, Tag 144;
DW 1'976, 117'271 / 85'101 / 58'570 / 38'008 / 15'189 — je Bucket gleich.** Erster Abruf hatte SEH einen Auftrag (60 Stk.) mehr, der
zwischen den Abfragen erledigt wurde. TR5 62'958, TX 50'325 (gleiche Logik). SEH-Tageswert 144 statt Fabios 2'814 (Stand Samstag fuer
Montag; die Montagsauftraege sind inzwischen gemeldet). Einschalten (`SapVorratEnabled`, SEH-Config) wartet auf Ingos OK.

*Nachtrag 2026-11-09 15:15, eingeschaltet (Auftrag Ingo „aktiviere was geht und schalte frei“):* `Shopfloor:SapVorratEnabled = true` (`88e19f6`), Fabios `config_seh_tagesmenge_sap.js` eingespielt (`--check`, dann ohne; `seh.ziel` `planned_source: sap`, dazu Quellenbeschreibung `sap` am Feld, `4585392`; Test SAP-Felder 127 -> 128), deployed 15:11 (`4585392`, 1465/1465, bitgleich). Heute geschrieben per `POST sap/vorrat?tag=2026-11-09` (Header `X-User: claude`): SEH 157'571 / 3M 70'130 / 2M 47'615 / 1M 31'072 / KW 8'840 / Tag 144; TR5 63'921; TX 50'342; DW 117'271; keine manuellen Werte uebersprungen. Ab morgen schreibt der Abgleich 04:00 und 12:45. Verzug (`SapVerzugEnabled`) bleibt aus bis Fabios Antwort. *(Ueberholt 2026-11-13, Abschnitt 21: „schreibt 04:00 und 12:45“ ueberschrieb die Stichtagswerte tagsueber; seither gilt der erste Lauf des Tages. Verzug seit 13.11. ein.)* `T76K912858` (ZC22 Systemstatus) ebenfalls in P76 (ohne Schalter).

## 20. Tag 10.11.: DLQ72, Backend-Schutz, plan5, CE11000-Skonto (Auftrag Ingo „2-6 umsetzen durch dich“, Stand 2026-11-10)

*Erledigt 2026-11-10 08:16 (`e6f6f70`, 1475/1475, deployed, bitgleich):*
- **c) DW lieferbereit DLQ72:** `ShopfloorSapMengen.RmGroups` um `("dw", "lieferbereit", ["DLQ72"])`, ZC27-Logik wie DL790. P76 Gateway
  `ShopRmSet` DLQ72 200. Fabios `config_logistik_dw_soll.js` eingespielt (`logistik.dw_soll = ref('dw','lieferbereit')`, Label „DW SOLL
  Verpacken (lieferbereit DLQ72)“). Historie 01.10. bis 10.11. per `POST sap/mengen?tag=` nachgeladen (34 Tage, alle 33 DW-Tage mit Wert;
  Beispiele 09.11. prod 823 / lieferbereit 1'014, 05.11. 745 / 659).
- **Patch 07 im Backend:** `POST api/daily` (`ShopfloorStore.PostDaily`) laesst Felder mit `meta.src` SAP/MES unveraendert und meldet sie
  unter `gesperrt` (abschaltbar mit `"lock_ext": false`, `ShopfloorConfig.LockExternal`). Der SAP-Abgleich (`BuildItems`, alle vier Wege)
  stellt ein von Hand ueberschriebenes Feld mit `src = sap` in der Konfiguration wieder her (SAP-Wert und Kennzeichen); echte Handfelder
  bleiben. *Ueberholt fuer SAP-Felder: „manuell erfasste Werte werden nicht ueberschrieben“ (Abschnitte 15, 17, 19).*
- **TX plan5:** im Vorrat (`ShopfloorSapVorrat.Plan5Module`), **Annahme**: Eckendtermin vom Tag nach D bis zum 5. Arbeitstag (Mo-Fr, ohne
  Feiertage), ohne Ueberfaellige; heute 5'937. Von Fabio zu bestaetigen. *(Ueberholt 2026-11-13 mittags, Abschnitt 22: Fabio: kumuliert mit Ueberfaelligen und heutigen Auftraegen.)*
- **d) CE11000, Skonto-Frage geloest (P76 lesend, SE16 mit Spaltenauswahl, 71'544 Zeilen Periode 009.2026):** Buchungskreis 1100,
  `PALEDGER 01`: `VV100 + VV110 - VV200 - VV210 - VV220 - VV250 - VV230 - VV240` ergibt **F 7'878'114.69 und A 6'531'197.94, genau Fabios
  Kontrollwerte**; ohne `VV240` 303.20 bzw. 196.47 zu hoch, `VV245` ist 0. Buchungskreis 1200 hat eigene Zeilen (F 334'938, A 368'478),
  nicht in Fabios Wert. Bau offen: ein Set mit Monatssummen je Satzart und `WWPSP` (0003 DW, 0005 Transmitter) in T76, da `CE11000` fuer
  `RFC_READ_TABLE` zu gross ist.
- **b) Verzug:** unveraendert aus (Fabios Antwort zu Material 1-99999 und Layoutfilter offen). *(Ueberholt 2026-11-13: eingeschaltet ohne Filter, Abschnitt 21.)*

*Nachtrag 2026-11-10 08:46 (`436e8ad`, deployed, 1483/1483):*
- **b) Verzug-Schalter (Wunsch Ingo bis Fabios Entscheid):** `Shopfloor:VerzugMaterialFilter` (Text, kommagetrennt, Vorgabe
  `SEH,TR5,TX,DW` wie PPD; leer = ohne Materialfilter; Text, weil der Konfigurations-Binder eine leere Liste nicht als Ueberschreibung
  liest) und `Shopfloor:SapVerzugEnabled` (aus) stehen in `appsettings.json`; die Vorschau zeigt den aktiven Filter. Ein- und Umschalten
  = Wert aendern und deployen. *(Stand seit 2026-11-13: Filter leer, Schalter ein, Abschnitt 21.)*
- **d) CO-PA gebaut:** SAP `CoPaSumSet` in T76 (`T76K912866`, `saptasks/copa_verkauf/NOTES.md`), Cockpit `ShopfloorSapCoPa`
  (ae_aktuell/ae_tx 0005/ae_dw 0003 aus Satzart A, umsatz_ist/u_tx/u_dw aus F; Monat des Vortags wie Verkauf J4), Schalter
  `Shopfloor:SapCoPaEnabled` aus, Vorschau `GET/POST sap/copa?tag=`. P76 liefert bis zum Import 502 „404, Set nicht transportiert“.
  **Ingo:** `T76K912866` freigeben und importieren, danach P76-Caches, Vorschau fuer `tag=2026-10-01` gegen Fabios September, Schalter ein.
- T76 aufgeraeumt: `Z_KOI_ZLO_FIX26_TEST`, `Z_KOI_VC_TXT_KOPIE`, `Z_KOI_VC_TXT_TESTID`, `Z_KOI_ZLO03_ALT`, `Z_KOI_ZLO_APP_TEST` geloescht.
- Q-Faelle im Browser bestaetigt: MOFN offen 191, MRST zurueckgestellt 131, MIAR in Arbeit 23; Produktlinie bei 312 von 345.

## 21. Mail Fabio 13.11.: Stichtagswerte, Morgenwerte nachgeladen, Verzug ein, Cache-Busting (Stand 2026-11-13)

Fabio (Mail 13.11.): Vorrat, offene KW, Tagesmenge, Planmenge TX und DLQ72 sind drin und plausibel. Zwei Punkte: (1) Vorrat
total/3/2/1 Mte, offene KW, Offene Tagesmenge SEH und Planmenge 5 AT TX nur aus dem Lauf 04:00, danach nicht mehr ueberschreiben;
die Laeufe 12:45 usw. ueberschrieben sie, «Offene Tagesmenge» zeigte am Nachmittag den Rest statt des Tagesziels, die Tagesleistung
SEH stand bei 214 bis 2'335 %. Produzierte Mengen, Logistik und Verkauf duerfen tagsueber weiterlaufen. Morgenwerte 09. bis 12.11.
nachladen, falls moeglich. (2) PPD-Verzug geklaert (Sergio/Anh Nhi): ZC22, Eckendtermin bis Vortag ohne Untergrenze, Disponenten
S*/EK*/EL*/D* (D* wie beim Vorrat DW), mit Planauftraegen, ohne erledigte, Summe offene Menge, positiv. Plan im Chat, Entscheide Ingo
(13.11. 07:50): faellt 04:00 aus, gilt der erste erfolgreiche Lauf des Tages; Verzug ohne Materialfilter und ebenfalls Stichtagswert;
eigener Zweig ohne den Spanien-Commit `c9208b5`; umsetzen bis Deploy.

**Befund vorher (Verlauf `history` produktiv gelesen):** nicht nur 12:45 schrieb neu. Nach jedem Neustart holt `ShopfloorSapSync` den
letzten Slot sofort nach (`_lastRunSlot` startet leer), deshalb gab es zusaetzliche Laeufe nach Deploys oder Neustarts: 10.11. 08:17,
08:46, 11:28; 11.11. 16:28; 12.11. 11:34; 13.11. 07:57. Beispiel SEH-Tagesziel 11.11.: 04:01 2'655, 12:46 1'718, 16:28 408.
**Am 13.11. lief 04:00 nicht**, der erste Lauf war 06:16 (die App lief um 04:00 offenbar nicht; Ursache nicht untersucht, offen).

**Umsetzung (`0e94279`, Zweig `shopfloor-stichtag-1311` ab `e956183`, in den Arbeitszweig gemergt `e7b70f6`):**
- `ShopfloorSapMengen.Freeze` und `ShopfloorStichtag.Write`: Vorrat (`vorrat_total`, `vorrat_3m`, `vorrat_2m`, `vorrat_1m`,
  `offen_kw`, SEH `ziel`, TX `plan5`) und Verzug (`ppd.verzug_*`) werden nur geschrieben, solange das Feld fuer den Tag noch keinen
  SAP-Wert hat. Spaetere Laeufe melden die Felder unter `eingefroren`. Massgebend ist der gespeicherte Stand, nicht die Uhrzeit;
  damit greift die Regel auch nach Neustarts und beim Knopf. `POST sap/vorrat?ersetzen=1` bzw. `sap/verzug?ersetzen=1` schreibt
  bewusst neu. Mengen (prod, FPY, Logistik), Verkauf und CO-PA laufen unveraendert tagsueber nach.
- `GET/POST shopfloor/api/sap/morgenwerte?von=&bis=` (`ShopfloorStichtag.RestoreMorning`, `ShopfloorStore.FirstSapValues`): je Tag,
  Modul und Feld der erste SAP-Wert aus `history`; schreibt nur Felder zurueck, deren aktueller Wert aus SAP stammt. Neu rechnen
  geht nicht, weil ShopAufSet nur die heute offenen Auftraege kennt.
- `Shopfloor:SapVerzugEnabled = true`, `VerzugMaterialFilter = ""` (auch Vorgabe in `ShopfloorOptions`). Disponenten unveraendert
  (`ShopfloorSapVerzug.Abteilung`, die auch der Vorrat nutzt), kein Layoutfilter. Der Test
  `Verzug_Rechnet_Ohne_Materialfilter_Und_Ist_Eingeschaltet` liest beide Werte aus `appsettings.json`; wer sie umstellt, passt den Test an. *(Ueberholt 2026-11-13 mittags, Abschnitt 22: `MaterialFilter = "TR5,DW"` fuer Vorrat und Verzug, `VerzugAb = 2026-01-01`; Test heisst jetzt `Vorrat_Und_Verzug_Mit_Materialfilter_TR5_DW_Und_Untergrenze_2026`.)*
- Cache-Busting: `wwwroot/shopfloor/index.html` laedt `style.css?v=…` und `app.js?v=…`; `v` = erste 8 Zeichen SHA256 von `app.js` +
  `style.css` ohne CR. Der Test `IndexHtml_Laedt_AppJs_Und_StyleCss_Mit_Aktueller_Version` faellt, sobald eine der Dateien sich
  aendert, bis `index.html` den neuen Wert traegt (er steht in der Fehlermeldung). Fabios `apply_patch.js` fasst `index.html` nicht an.
- Tests `ShopfloorStichtagTests` (8), Shopfloor 137/137, Release-Worktree 1555/1555. Deploy 07:56 (`0e94279`, bitgleich, Alarm nur
  `-wal`/`-shm` der Haupt-DB, wieder da). Protokoll `.tmp_deploy_2026-11-13_shopfloor_stichtag.log`.

**Nach dem Deploy produktiv geprueft:**
- Neustart-Lauf 07:57: alle 22 Vorratsfelder `eingefroren` (Stand 06:16 bleibt), Verzug erstmals geschrieben: SEH 89 (4 Auftraege),
  TR5 559 (16), TX 567 (16), **DW 9'575 (84)**. DW lag am 09.11. mit Materialfilter bei 185; der Sprung kommt vermutlich vom
  weggefallenen Filter (Annahme, nicht geprueft). Gegen ZC22 P76 ohne Filter noch nicht abgeglichen, Kontrolle durch Fabio. Gespeichert
  mit SAP-Kennzeichen (07:57) und damit fuer heute eingefroren; stimmt er nicht, nach der Korrektur `POST sap/verzug?ersetzen=1`.
- Morgenwerte per `POST sap/morgenwerte?von=2026-11-09&bis=2026-11-13` (Header `X-User: claude`): 66 Felder zurueckgesetzt, danach 0
  offen. 09.11. bleibt mit dem Wert von 15:12 (erster Wert ueberhaupt, Einschalttag; kein Morgenwert vorhanden). 10.11. aus 04:02,
  ausser TX `plan5` (gab es erst ab 08:17, Wert 5'937). 11.11. aus 04:01, 12.11. aus 04:02. 13.11. war schon der Wert von 06:16.
  Die zurueckgesetzten Zellen tragen im Tooltip den Zeitpunkt des Zuruecksetzens (13.11. 07:58), nicht 04:0x; die Herkunft steht im
  Verlauf (`history`).
- **09.11. bleibt falsch:** ziel 144 (Rest um 15:12) / prod 3'363 = 2'335 %, Fabios Hoechstwert. Entscheid Ingo offen: so lassen,
  `ziel` leeren oder Fabios Kontrollwert 2'814 (Abschnitt 19, Stand Samstag fuer Montag) eintragen.
- Tagesleistung SEH danach: 10.11. ziel 2'217 / prod 2'258 = 102 %; 11.11. 2'655 / 2'547 = 96 %; **12.11. 1'687 / 3'572 = 212 %**
  (auch mit dem echten Morgenwert; prod lag ueber dem Tagesziel, Frage an Fabio).
- `index.html` auf dem Server mit `?v=32b837e9`, `app.js?v=32b837e9` 200.
- SAP-Badge `config_seh_tagesmenge_sap.js`: war seit 09.11. eingespielt (`seh.ziel` mit Quelle `sap`: `api/config` liefert `src: sap`,
  `api/integration/schema` `planned_source: sap`, `meta.ziel` mit `src: SAP`). Im Browser nicht angesehen (Chrome-Erweiterung nicht
  verbunden); Fabio fragen, wo ihm das Badge fehlt.

**Offen:** CO-PA (Verkauf AE/Umsatz IST, `CE11000`): `T76K912866` laut Ingo in P76; fehlen Gateway-Caches P76 (Freigabe Ingo), Vorschau
gegen Fabios September, `SapCoPaEnabled`. Warum 04:00 am 13.11. nicht lief (vermutlich App-Pool ohne Dauerbetrieb, ISS-017, nicht
untersucht). Entscheid Ingo zum 09.11. (siehe oben). Fabio: DW-Verzug 9'575 und SEH 12.11. 212 % pruefen, plan5-Annahme bestaetigen.
Antwort an Fabio noch nicht gesendet.

## 22. Paket Fabio 13.11. (`pakete.zip`): Excel der Teamleiter abloesen, Phase A deployed (Stand 2026-11-13)

*Nachtrag 2026-11-16: Import nach P76 und Einschalten stehen in Abschnitt 23. Ueberholt sind in diesem Abschnitt „Schalter aus“
fuer Status- und Materialfilter, „offen, nicht freigegeben“ fuer `T76K912906`, die Liste „Reihenfolge bis produktiv“ (erledigt bis
auf `SapCoPaEnabled` und `Zc22ArbplAusschluss`; die Caches in P76 wurden nicht geleert) und die Vermutung, der hoehere DW-Vorrat
komme von DL6/DW1.*

Fabio (per Teams, seine Mails gehen nicht mehr hinaus): Das Shopfloor-Excel soll abgeloest werden; dafuer muessen die SAP-Felder
dieselben Werte zeigen wie das Excel der Teamleiter. Er hat alle 106 SAP/MES-Felder gegen P76 und das Excel abgeglichen: 10 stimmen,
28 geliefert aber falsch, 48 fehlen mit fertiger Definition, 20 fehlen mit offener Quelle (klaert er mit den Teamleitern). Paket
unter `docs/shopfloor_paket_2026-11-13/` (Freigabe Ingo): `Feedback_Ingo_2026-11-13.md` (Befund je Punkt mit Kontrollwerten),
`Shopfloor_SAP_Felder_Status_2026-11-13.xlsx` (alle Felder), ZC22-Abzug 13.11. 09:05 (Eckendtermin bis 20.11.), CE11000-Kontrollwerte
November je Stichtag, Patch 08 und zwei Config-Skripte. Plan im Chat, Entscheide Ingo 13.11. ~11:55: Phase A (Cockpit) **und** B (SAP)
umsetzen, P76 nur lesend fuer ZC22-Layout und ZC27-Quelltext, Verzug ab 01.01.2026, Paket ins Repo.

**Phase A, deployed 12:22 (`d754a76`, eigener Zweig `shopfloor-paket-1311` ab `df48301` ohne Spanien, gemergt `7a8b97d`):**
- **Vorrat rollend (Punkt 1):** `ShopfloorSapVorrat.Grenzen(day, wochen)`: SEH, TR5, TX Eckendtermin bis D + 1 / 2 / 3 Kalendermonate
  (`AddMonths`, 31.01. + 1 = 28.02.), DW (`WochenModule`) bis D + 28 / 56 / 84 Tage, kumuliert mit Ueberfaelligen. Die Spezifikation
  vom 07.11. (Monatsende) war laut Fabio falsch. Die Feldnamen `vorrat_1m` usw. bleiben, auch fuer DW.
- **Materialfilter (Punkte 2, 3, 6):** neu `Shopfloor:MaterialFilter = "TR5,DW"` fuer Vorrat **und** Verzug (ersetzt
  `VerzugMaterialFilter`); nur Materialnummern 1 bis 99999. SEH und TX ohne Filter. Bei TR5 faellt damit auch EKB weg (nur
  alphanumerische Materialien).
- **DW (Punkt 3):** `ShopfloorSapVerzug.Abteilungen` DW = `D*` ohne Ausnahmen. Der Entscheid „D* ohne DW1/DL6, inklusive DS1/DS2/DSN“
  ist ersetzt; DS1 und DW1 fallen ueber den Materialfilter weg.
- **plan5 (Punkt 5):** kumuliert bis zum 5. Arbeitstag nach D, mit ueberfaelligen und heutigen Auftraegen (die Annahme vom 10.11.
  ohne Ueberfaellige ist ueberholt).
- **Verzug (Punkt 6):** `Shopfloor:VerzugAb = "2026-01-01"` (Eckendtermin ab 01.01.2026 bis Vortag); Vorschau zeigt `ab`,
  `vor_untergrenze`, `materialfilter`. **Ab Januar 2027 mit Fabio neu klaeren**, sonst faellt der Verzug aus 2026 weg.
- **Monat des letzten Arbeitstags (Punkt 9):** `ShopfloorSapVerkauf.LetzterArbeitstag` (Mo bis Fr ohne 01.01. und 02.01., **Annahme**,
  mit Fabio zu bestaetigen) fuer J4 (Fiori) und CO-PA. Vorschau `sap/verkauf?tag=2026-11-02` zeigt jetzt Oktober (`202610`).
- **CO-PA HZDAT vorbereitet (Punkt 8):** `ShopfloorSapCoPa.Filter(..., hzdat)` haengt `and Hzdat le 'JJJJMMTT'` (Vortag) an, Schalter
  `Shopfloor:SapCoPaHzdat` aus, bis `CoPaSumSet` die Eigenschaft kennt (Phase B). `SapCoPaEnabled` bleibt aus.
- **Patch 08 und Configs:** Fabios `apply_patch.js` (08: PPA-Grafik und Forecast ohne CZ), `config_module_entfernen.js` (Module `cz`,
  `mtf`, `sensoren` samt Agenda F1, F2, IN1; erfasste Werte bleiben in der DB) und `config_verkauf_tagesumsatz.js` (Tagesumsatz am
  Monatswechsel = Umsatz IST, wenn der Wert unter die Haelfte faellt), je zuerst `--check`. Danach 103 SAP- und 3 MES-Felder, zusammen
  Fabios 106. `index.html` `?v=a337e9cd`. Das Backend belieferte die drei Module nie; der Forecast-Dienst ordnet CZ-Auftraege weiter zu,
  die Oberflaeche zeigt sie nicht mehr. Handbuch Kapitel 10 nachgefuehrt.
- Tests: Shopfloor 147/147, Release-Worktree 1569/1569; Deploy bitgleich, ohne Alarm. Protokoll
  `.tmp_deploy_2026-11-13_shopfloor_paket_fabio.log`.

**Vorschau nach dem Deploy (nur GET, 12:25) gegen Fabios Werte (P76 13.11. ~09:00):**

| Feld | Fabio ZC22 | Vorschau neu | Bemerkung |
| --- | ---: | ---: | --- |
| SEH 1 / 2 / 3 Mte | 38'557 / 51'955 / 80'507 | 38'087 / 51'671 / 80'020 | passt (drei Stunden spaeter) |
| TR5 total / 1 Mte / KW | 61'857 / 15'477 / 864 | 62'326 / 15'506 / 902 | passt |
| DW total / 1 Mte (4 Wo) / KW | 49'092 / 16'730 / 726 | 50'491 / 16'528 / 626 | nahe; total 1'400 hoeher, offen |
| TX total / KW / plan5 | 48'898 / 846 / 7'083 | 49'407 / 1'297 / 7'360 | **weiter rund 450 bis 500 zu hoch** |
| Verzug SEH / TR5 / TX / DW | 33 / 304 / 144 / 441 | 57 / 543 / 567 / 555 | DW = Fabios Abzug (555); Rest offen |

Die Werte vom 13.11. bleiben eingefroren (Stand 06:16); die neuen Regeln schreiben ab dem ersten Lauf des naechsten Arbeitstags.
`POST sap/vorrat?ersetzen=1` heute bewusst nicht, weil es auch das SEH-Tagesziel mit dem Nachmittagsrest ueberschriebe. 09. bis 13.11.
lassen sich nicht neu rechnen (ShopAufSet kennt nur die heute offenen Auftraege).

**Befunde aus dem Nachrechnen des Pakets:**
- **Verzug-Luecke = ZC22-Layoutfilter** (*Vermutung bestaetigt durch den P76-Befund, siehe unten*). TR5 Dashboard 559 (alle Materialien) gegen Fabios Abzug 320, Luecke 239, genau wie
  am 09.11. die Luecke durch den Filter des Standardlayouts `/ P00 TX` auf Arbeitsplatz und Systemstatus (465 gegen 226, Abschnitt 19).
  In Fabios Abzug ist der aelteste TX-Auftrag vom 10.11., das Dashboard zaehlt 16 ueberfaellige TX-Auftraege. Der Entscheid vom
  13.11. morgens „ohne Layoutfilter“ waere dann der Grund der Abweichung. Pruefung in P76 laeuft (Phase B).
- **DW-Verzug:** Fabios eigener Abzug ergibt fuer D*, Material 1-99999, bis Vortag 555 (DEF 243, D30 180, DS2 120, D31 7, D20 5), die
  Vorschau ebenfalls 555; die 441 in seinem Text passen nicht zu seinem Abzug (Frage an Fabio). TR5 305, TX 144, SEH 33 stimmen mit
  seinem Text ueberein.
- **Transmitter-Sparte:** Mail 0005, Feldliste „0005 (+0006)“; entscheidet die CO-PA-Vorschau gegen die Kontrollwerte.

**Phase B (SAP): P76-Befund 13.11. 12:27 bis 12:57 (nur gelesen, `saptasks/shopfloor_sap/P76_BEFUND_2026-11-13.md`):**
- **ZC22:** Varianten koennen kein Layout mitgeben; es gilt das globale Standardlayout `/ P00 TX` mit zwei Filtern: Systemstatus
  `E CP 'FREI DRUC RÜCK VOKL*'` (alle Vorgaenge rueckgemeldet, Wareneingang fehlt) und Arbeitsplatz des naechsten Vorgangs
  (`Z_MD04_NEXT_OPERATION`) `I NP 'M*'`, Letzteres nur mit „Mit Vorgangsdaten“ (alle 18 `/PPA`-Varianten haben es). Set VZ/VR = ZC22
  ohne Filter je Auftrag. **Der Statusteil allein ergibt Fabios Verzug exakt** (TR5 304 mit Untergrenze 2026, TX 144, SEH 33), und bei SEH
  liegen Fabios „stimmt“-Werte (Vorrat total 156'679 gegen 156'723, KW 1'863 gegen 1'907) um genau die 44 Stk. der zwei ausgeblendeten
  RÜCK-Auftraege daneben. TX KW-Luecke 889 = 611 Filter + 438 und −160 Zeitversatz. Der M*-Teil ist nicht sicher belegt (Fabios
  Abzug 09:05 enthielt solche Auftraege noch). `/PPA SEH ALLE` nimmt Disponent 012 dazu, `/PPA ELX` hat die Untergrenze 01.10.2026
  (nicht nachgebildet). DW nicht gemessen.
- **ZC27:** Quelltext P76 = T76, unser `ShopRmSet` rechnet dieselbe Vorgangsregel (hoechster Vorgang an den gewaehlten Arbeitsplaetzen).
  Fabios Excel-Werte entstehen durch das ZC27-Standardlayout `/NIN`: Material `E CP` `E*`, `D*`, `F*`, `C*`. Nachweis MLE02 05.11.:
  ZC27 mit `/NIN` 644, ohne Filter 1'059 = Set; ebenso MLE01 03.11. (712/760), MLE04 03.11. (353/744), DLQ72 05.11. (547/659). **Fabios
  Vorschlag „letzter Vorgang des ganzen Auftrags“ waere falsch** (letzter Vorgang ist 9990 an MLEAUTO, Werte fielen auf null; erklaert
  auch seine Beobachtung mit dem Intervall MLE01 bis MLM01).
- **Entscheide Ingo 13.11. nachmittags:** ZC27-Materialfilter wie `/NIN` bauen (Set-Filter optional, Cockpit-Schalter); ZC22-Statusfilter
  fuer alle Abteilungen nachbilden (vor dem Einschalten DW im selben Moment gegen ZC22 pruefen); M*-Teil bauen, Schalter aus, Fabio
  fragt die Teamleiter, ob sie mit Vorgangsdaten fahren. Bedingung: Der Import aendert keine Zahl, eingeschaltet wird im Cockpit.
- **T76 fertig, Auftrag `T76K912906` (Aufgabe `T76K912907`, offen, nicht freigegeben, fuenf Objekte):**
  - `CoPaSumSet` + Filter `Hzdat` (`ZSTR_COPA_SUM-HZDAT`, Vorgabe `saptasks/copa_verkauf/ZCOPA_SUM_HZDAT_2026-11-13.abap`): ohne
    Filter Summen gleich vorher; mit `Hzdat le` per RFC gegen CE11000 gleich (15 Gruppen, drei Stichtage, 0 Abweichungen).
  - `ShopRmSet` + Filter `Matex` (Musterliste, Material wie ZC27 = erste AFPO-Position): DLQ72 14.04.2026 ohne 494/28, mit
    `E*,D*,F*,C*` 394/21 = ZC27 mit `/NIN`; MLE04 und MLE01 unveraendert.
  - `ShopAufSet` VR/VZ + `Sttxt` (immer, ZC22-Logik `status_lang`, Sprache fest D, weil das Gateway zwischen en und de wechselt),
    `Arbpl`/`Vornr` nur mit `Avo eq 'X'` (`Z_MD04_NEXT_OPERATION`, Echo `Avo = X`). Ohne `Avo` Grunddaten unveraendert (VR 10'955 Zeilen,
    MD5 vorher = nachher). Gegen ZC22 mit Vorgangsdaten fuer alle 2'197 Fertigungsauftraege 0 Abweichungen bei Status, Arbeitsplatz,
    Vorgang. Laufzeit T76: ohne `Avo` 0,2 bis 0,3 s, mit `Avo` rund 8 ms je Fertigungsauftrag (alle Seiten 25 s gegen 7 s).
  - Plan `saptasks/shopfloor_sap/PLAN_LAYOUTFILTER_2026-11-13.md`, Ergebnis `saptasks/shopfloor_sap/NOTES.md` 10, Zusatz
    `docs/abap/ZSHOP_LAYOUTFILTER_ADD.abap`.
- **Cockpit (deployed 14:33, `9100537`, Schalter aus):** `ShopfloorLayoutFilter`; `Shopfloor:Zc22StatusAusschluss`,
  `Zc22ArbplAusschluss` (fordert `Avo` an, prueft das Echo), `RmMaterialAusschluss`; Vorschau-Parameter `zc22status`, `zc22arbpl`,
  `matex` (nur GET). Fehlen die SAP-Felder, Fehler statt Zahl.
- **Reihenfolge bis produktiv:** (1) Ingo gibt `T76K912906` frei und importiert nach P76; (2) P76-Caches `/IWBEP` (alle), dann
  `/IWFND` (`ZPOWERBI_EINKAUF_MDL`); (3) Vorschau mit Probeparametern gegen ZC22/ZC27 in P76 (auch DW im selben Moment) und eine
  Laufzeitmessung `Typ eq 'VR' and Avo eq 'X'`; CO-PA-Vorschau mit `SapCoPaHzdat` gegen Fabios Kontrollwerte November (Sparte 0005
  oder 0005+0006 klaeren); (4) Schalter `Zc22StatusAusschluss = "FREI DRUC RÜCK VOKL*"`, `RmMaterialAusschluss = "E*,D*,F*,C*"`,
  `SapCoPaHzdat`/`SapCoPaEnabled` setzen und deployen; `Zc22ArbplAusschluss` erst nach Fabios Antwort; (5) Logistik-Historie mit
  `POST sap/mengen?tag=` nachladen.
- **Abnahme Logistik vor dem Einschalten:** `GET sap/mengen?tag=` fuer 02. bis 12.11. ohne und mit `matex=E*,D*,F*,C*`: Fabios 18
  Kontrollwerte (Feedback Punkt 6) muessen mit Filter stimmen, und MLE08+09, MLM01 und `tr5.prod` duerfen sich nicht bewegen (der
  Materialausschluss gilt fuer jede ShopRmSet-Gruppe). DW: der Vorrat lag in der Vorschau 12:25 rund 1'400 ueber Fabios ZC22 (DL6 und
  DW1 mit numerischem Material zaehlen jetzt mit); vor dem Einschalten im selben Moment gegen ZC22 D* mit Layout pruefen.
- **Oberflaeche nach Patch 08 (15:13):** im Chrome nicht ansehbar (Arbeits-Chrome meldete zweimal `ERR_NAME_NOT_RESOLVED` fuer den Servernamen, curl vom selben Rechner ging). Ersatzweise per HTTP geprueft: `index.html` laedt `app.js?v=a337e9cd`, die ausgelieferte `app.js` traegt den Marker „Patch 08 (2026-11-13)“ und parst fehlerfrei (Node `new Function`), `api/config` hat 23 Module (ohne `cz`, `mtf`, `sensoren`, `czch` bleibt) und 23 Agenda-Eintraege, alle mit vorhandenem Modul, Tagesumsatz mit neuer Formel. Die Seiten PPA-Grafik und Forecast im Browser sind damit **nicht** gesehen (Sichtpruefung Ingo oder Fabio).
- **Montag 04:00 stimmt noch nicht ueberall mit dem Excel** *(Nachtrag 16.11.: so eingetroffen; Filter seit 17:06 ein, erster
  Stichtag mit Statusfilter ist der 17.11., Abschnitt 23)*: richtig sind dann die rollenden Fenster, TR5/DW-Material und der DW-Verzug;
  TX, Verzug TR5/TX/SEH, die Logistik und CO-PA erst nach Import und Einschalten. Der am 02.11. gespeicherte Verkaufswert (November statt
  Oktober) bleibt, die neue Monatsregel gilt ab jetzt (Neuschreiben nur auf Wunsch Ingo/Fabio).
- Nebenwirkungen des Lesens: SE16 hat fuer KOI bei AFVC „Felder fuer Selektion: AUFPL“ gespeichert; ueber die Freigabe hinaus nur
  Anzeige (Liste im Befund, Abschnitt 6).

**Nicht gebaut (Phase C):** die 40 Listenfelder (Rueckstandslisten, TVAV, Angebote, Punkt 10; Fabios Tabellenvorschlaege ausser
`MARA-ZZTYP` ungeprueft), FPY TR5/TX aus dem MES (Punkt 11, DB-User Marco). Fabios Fragen an die Teamleiter (`Mails_2026-11-13.md`,
Mail 2) laufen bei ihm.

## 23. Layoutfilter eingeschaltet: Statusfilter ZC22 und Materialfilter ZC27 produktiv, Logistik 02. bis 12.11. nachgeladen (Stand 2026-11-16)

Anlass: Fabio per Teams am 16.11. („arbeitet Claudia weiter am Shopfloor? Ich glaube es ist nichts geaendert seit Freitag“). Ingo hat
`T76K912906` freigegeben und nach P76 importiert (Meldung 16.11. ~16:10, „du kannst dein Teil machen“, P76 fuer das Lesewerkzeug
offen). Die P76-Caches hat Ingo **nicht** geleert.

**Vor dem Einschalten (alles nur gelesen):**
- **Erster Aufruf nach dem Import:** `GET sap/verzug` mit `zc22status=…` antwortete 16:12:49 mit 502 („ShopAufSet liefert die
  Statuszeile (Sttxt) … noch nicht“); ab 16:13:33 lieferten alle Aufrufe die neuen Felder (46 eigene, 40 des Agenten). Ursache nicht
  untersucht. **Vermutung:** der erste Aufruf traf im Gateway noch den alten Stand. Fuer den Betrieb heisst das: fehlen die Felder,
  schreibt das Cockpit nichts und meldet den Fehler in `sap/status` (Fehler statt Zahl, Abschnitt 22).
- **Logistik (ZC27, Materialfilter):** `GET sap/mengen?tag=` fuer 02. bis 12.11. ohne und mit `matex=E*,D*,F*,C*`: mit Filter stimmen
  **18 von 18** Kontrollwerten Fabios (Feedback Punkt 6). Der Filter bewegt nur `logistik.tr5_mle01`, `logistik.tr5_mle02`,
  `logistik.dw_mle04`, `dw.prod` und `dw.lieferbereit`; `tx_mle08`, `tx_mlm01`, `tr5.prod`, `seh.prod`, `seh.fpy` bewegen sich nicht.
- **ZC22 (Statusfilter), Abnahme in P76 16:24 bis 16:40** (Agent `sap-t76`, eigene GUI-Sitzung, fuenf ZC22-Laeufe nur gelesen, Sitzung
  geschlossen; `saptasks/shopfloor_sap/P76_ABNAHME_2026-11-16.md`): Vorschau mit `zc22status=FREI DRUC RÜCK VOKL*` gegen ZC22 im
  selben Moment, **90 Wertepaare ohne Abweichung**. Verzug mit Filter SEH 20 (ausgeblendet 1 Auftrag / 24 Stk.), TR5 287 (4 / 239),
  TX 342 (8 / 148), DW 240 (0 / 0); Vorrat ausgeblendet SEH 4 / 214, TR5 4 / 239, TX 13 / 285, DW 0 / 0. Belegt ist die Gleichheit
  von Anzahl und Stueck je Abteilung und Feld, nicht je Auftrag (die Vorschau liefert Summen).
- **DW:** gegen ZC22 `D*` **ohne** Layout exakt gleich (1'582 Auftraege; total 49'196, 4 Wochen 15'828, laufende KW 2'598). Gegen
  ZC22 **mit** Layout `/ P00 TX` liegt das Cockpit 36 Auftraege / 540 Stk. hoeher (laufende KW 522): alles Arbeitsplatz `M*` an MLE04.
  Der Statusfilter aendert bei DW nichts. Die Vermutung vom 13.11. (DL6/DW1 mit numerischem Material) trifft nicht zu.
- **Arbeitsplatzfilter `M*` (nur gemessen, bleibt aus):** er wuerde zusaetzlich ausblenden im Vorrat TR5 19 / 588, TX 2 / 105,
  DW 36 / 540, im Verzug TR5 1 / 2, TX 1 / 5, DW 5 / 10 (Auftraege / Stk.), SEH nichts.

**Eingeschaltet, deployed 17:06 (`7cc1a62`, Zweig `shopfloor-einschalten-1611` ab `2da2682`, gemergt `69ed8a0`).** Geaendert sind nur
`appsettings.json` und der Test der Schalterstellung (`ShopfloorLayoutFilterTests`):

| Schalter | Wert | Stand |
| --- | --- | --- |
| `Shopfloor:Zc22StatusAusschluss` | `FREI DRUC RÜCK VOKL*` | **ein** (Verzug und Vorrat, alle Abteilungen) |
| `Shopfloor:RmMaterialAusschluss` | `E*,D*,F*,C*` | **ein** (jede `ShopRmSet`-Gruppe) |
| `Shopfloor:SapCoPaHzdat` | `true` | ein, wirkt vorerst nur in der Vorschau `sap/copa` |
| `Shopfloor:SapCoPaEnabled` | `false` | bleibt aus *(ueberholt 17.11. 12:25: `true`, Abschnitt 24)* |
| `Shopfloor:Zc22ArbplAusschluss` | leer | bleibt aus, wartet auf Fabio *(ueberholt 17.11. 12:25: `M*`, Entscheid Ingo, Abschnitt 24)* |

Tests: Shopfloor 164/164, Release-Worktree 1595/1595. Deploy bitgleich, ohne Alarm, 6 Dateien geaendert. Die Wochensicherung war
faellig und lief wegen 249 MB im `-wal` seitenweise (818 s, dazu 68 s Uebertragung), deshalb Start 16:51 und DLL erst 17:06:28.
Protokoll `.tmp_deploy_2026-11-16_shopfloor_filter_ein.log`.

**Nach dem Deploy:**
- **Startlauf 17:07** (`sap/status` ok): Verzug und Vorrat mit `layoutfilter.status_ausschluss = FREI DRUC RÜCK VOKL*`; ausgeblendet
  genau wie in der Abnahme (Verzug SEH 1 / 24, TR5 4 / 239, TX 8 / 148, DW 0 / 0; Vorrat SEH 4 / 214, TR5 4 / 239, TX 13 / 285,
  DW 0 / 0), DW-Vorrat 49'196 / 15'828 / 2'598 wie ZC22 in der Abnahme. Damit ist auch der **konfigurierte Schalter** gegen die
  Zahlen der Abnahme gehalten (die Abnahme lief mit dem Probeparameter). Verzug 17:07: SEH 20, TR5 263, TX 342, DW 240 (bei TR5 ein
  Auftrag mit 24 Stk. weniger als in der Abnahme, 8 statt 9 Auftraege; sonst gleich). Die Mengen
  13. bis 16.11. hat der Startlauf mit Materialfilter geschrieben.
- **Stichtagswerte 16.11. bleiben eingefroren** (erster erfolgreicher Lauf 06:21, noch ohne Statusfilter: Verzug SEH 85, TR5 533,
  TX 733, DW 531). Kein `ersetzen`: es speicherte Abendwerte als Morgenwerte und ueberschriebe das SEH-Tagesziel. **Der erste
  Stichtag mit Statusfilter ist der 17.11.**
- **Logistik-Historie nachgeladen** (`POST sap/mengen?tag=` um 22:07 fuer 02., 03., 04., 05., 06., 09., 10., 11., 12.11. und um
  22:26 fuer Samstag, 07.11.; je `ok`, `geschrieben`, kein manueller Wert uebersprungen). Gespeichert = Vorschau mit Filter; **Fabios 18 Kontrollwerte stehen
  gespeichert**. Bewegt haben sich 20 Werte: `dw.lieferbereit` (8 Tage), `logistik.tr5_mle02` (4), `logistik.dw_mle04` (3),
  `dw.prod` (3, darunter Samstag 07.11. von 22 auf 0), `logistik.tr5_mle01` (1) und `logistik.tx_mle08` am 03.11. von 832 auf 831 (nicht vom Filter; die Vorschau ohne
  Filter zeigte schon 831). Sonst nichts, auch kein Vorrat-, Verzug- oder Verkauf-Feld. Den 13.11. hatte schon der Startlauf neu
  geschrieben (`dw.lieferbereit` 1'165 auf 1'024, `dw.prod` 1'028 auf 882, `logistik.dw_mle04` 932 auf 923). Der Stand vor dem
  Einschalten liegt als Sicherung im Scratchpad der Sitzung (`sf1611/mengen/daily_*.json`), nicht im Repo.
  **Der Samstag 07.11. fehlte zuerst:** nachgeladen waren nur die Arbeitstage; er fiel erst in der Gegenpruefung auf. Am Sonntag
  08.11. gibt es keine Rueckmeldungen und keinen gespeicherten Wert.
- **Vor dem 02.11. nicht nachgeladen:** Logistik- und DW-Mengen im Oktober stehen weiter ohne Materialfilter (Entscheid offen).
- **CO-PA-Vorschau mit HZDAT** (`GET sap/copa?tag=`, 22:07, schreibt nichts) gegen Fabios Kontrollwerte
  (`docs/shopfloor_paket_2026-11-13/2026-11-12_verkauf/Kontrollwerte_Verkauf_CE11000_2026-11.csv`), je sechs Werte (Auftragseingang
  und Umsatz, je gesamt, Transmitter, DW):

  | Stand bis HZDAT | Ergebnis |
  | --- | --- |
  | 09.11., 10.11., 11.11. | alle 18 Werte auf den Rappen gleich |
  | 12.11. | Umsatz dreimal gleich, Auftragseingang DW gleich; **Auftragseingang gesamt 3'376'806.32 gegen 3'372'899.64 (+3'906.68), Transmitter 1'151'205.88 gegen 1'147'421.02 (+3'784.86)** |

  Transmitter rechnet das Cockpit als Sparte 0005 allein (`ShopfloorSapCoPa.SparteTransmitter`). Das trifft Fabios Werte an diesen
  Stichtagen. Ob die Sparte 0006 im November ueberhaupt Werte traegt, ist nicht geprueft (die Vorschau liefert nur Summen); die Frage
  „0005 oder 0005 + 0006“ aus Abschnitt 22 ist nur so weit beantwortet. Die Differenz am 12.11. ist nicht untersucht; **Vermutung:**
  Fabios Datei liegt im Paketordner `2026-11-12_verkauf`, ist also am 12.11. gezogen, und die Zeile „Stand bis 12.11.“ enthaelt den
  Auftragseingang jenes Tages nur bis zum Abzug. `SapCoPaEnabled` bleibt aus bis zum Entscheid.
- **Oberflaeche (Arbeits-Chrome, 22:09 bis 22:20):** Cockpit laedt; Logistik und DW zeigen an den nachgeladenen Tagen
  „SAP-Schnittstelle 22:07“. Abgelesen: Logistik 05.11. TR5 MLE02 644 und DLQ72 547; Logistik 09.11. MLE02 290, MLE04 1'154, DLQ72 854;
  DW 10.11. DL790 813 und DLQ72 795, alles wie Fabios Kontrollwerte. Ein Tag laesst sich direkt oeffnen:
  `shopfloor/index.html#/m/<modul>?day=JJJJ-MM-TT`.
- **Zeitlicher Ablauf:** Der Deploy endete 17:06, die Pruefung danach begann erst 22:06. Die Meldung vom Deploy-Ende kam in der
  Sitzung erst 22:05 an; **warum, ist nicht untersucht** (das Ereignisprotokoll zeigt den Standby des Laptops erst ab 19:25, die
  Zeit davor ist nicht erklaert; das VPN trennte 22:04:46 und stand 22:06:34 wieder). Von 17:07 bis 22:07 (Samstag 07.11. bis
  22:26) standen deshalb die Tage 02. bis 12.11. noch ohne Materialfilter in der Datenbank.

**Offen:** *(Stand 17.11. 12:30, Abschnitt 24: Punkt 1 erledigt, Lauf 04:00 hat stattgefunden; Punkte 2 und 3 durch Entscheid Ingo
erledigt, `M*` und CO-PA ein; offen bleibt aus 3 die Differenz vom 12.11.)*
1. **17.11. morgens:** ersten Stichtagslauf mit Statusfilter pruefen (`sap/status` ok, `layoutfilter` gesetzt, Werte geschrieben),
   auch wegen des 502 beim ersten Aufruf nach dem Import.
2. **Arbeitsplatzfilter `M*`** (`Zc22ArbplAusschluss`): Frage an Fabio, ob die Teamleiter ZC22 „Mit Vorgangsdaten“ fahren. Solange er
   aus ist, liegt der Vorrat DW 540 Stk. (TR5 588, TX 105) ueber der Liste der Teamleiter.
3. **CO-PA schreiben** (`SapCoPaEnabled`): Entscheid Ingo/Fabio; vorher die Differenz im Auftragseingang vom 12.11. klaeren.
4. **Logistik-Historie vor dem 02.11.** nachladen oder stehen lassen. Bis dahin mischen die 8-Wochen-Grafik und der Verlauf auf den
   Seiten Logistik und DW den gefilterten November mit dem ungefilterten Oktober. Beim Nachladen die Samstage mitnehmen (Tage aus
   `/daily` lesen).
5. Die ZC22-Variante `/PPA DW/S ALLE` begrenzt den Eckendtermin auf 01.11.2025 bis 31.12.2026; am 16.11. lagen 908 Auftraege /
   29'509 Stk. danach (Abnahme Abschnitt 6.3, Frage an Fabio, mit welcher Selektion die Teamleiter fahren). `VerzugAb` ab Januar 2027
   neu klaeren (Abschnitt 22).
6. Phase C unveraendert (Abschnitt 22).

## 24. CO-PA schreiben und Arbeitsplatzfilter `M*` eingeschaltet, CO-PA 02. bis 16.11. nachgeladen (Stand 2026-11-17)

Anlass: Fabio per Teams, die Zahlen vom Freitag seien noch nicht drin. Entscheid Ingo 17.11. mittags: „8. ein, 3, 4 so dass es
passt schalten“ (Punkt 8 = Verkauf AE/Umsatz IST aus CO-PA, Punkte 3/4 = Vorrat DW und TX wie die Liste der Teamleiter, also das
ganze ZC22-Layout `/ P00 TX` mit Arbeitsplatzteil `M*`). Damit sind „wartet auf Fabio“ (Abschnitt 23, Offen 2) und „vorher die
Differenz vom 12.11. klaeren“ (Offen 3) durch den Entscheid ersetzt; die Differenz selbst bleibt offen (unten).

**Erster Stichtagslauf 17.11. (Abschnitt 23, Offen 1):** Der Lauf 04:00 hat stattgefunden (Werte mit SAP-Kennzeichen 04:01:35, z. B.
Verzug SEH 80, TR5 563, TX 545, DW 336; TX-Vorrat 52'214), also anders als am 13. und 16.11. puenktlich. Dass der Statusfilter um
04:01 griff, ist aus den gespeicherten Werten nicht einzeln belegt; der Schalter stand seit 17:06 des Vortags und griff im Lauf 17:07.

**Vorschau produktiv vor dem Umschalten (nur GET, 17.11. ~12:00, Status `FREI DRUC RÜCK VOKL*` gesetzt):**

| Feld | ohne `M*` | mit `M*` | Differenz |
| --- | ---: | ---: | ---: |
| Vorrat total TR5 / TX / DW | 60'437 / 54'428 / 48'984 | 60'191 / 53'971 / 48'530 | −246 / −457 / −454 |
| offene KW TR5 / TX / DW | 1'758 / 4'022 / 2'224 | 1'647 / 3'565 / 1'780 | −111 / −457 / −444 |
| TX plan5 | 5'477 | 5'020 | −457 |
| Verzug SEH / TR5 / TX / DW | 60 / 388 / 381 / 333 | 60 / 307 / 376 / 312 | 0 / −81 / −5 / −21 |
| SEH (alle Felder) | gleich | gleich | 0 |

Laufzeit mit `Avo`: Vorrat 24.4 s, Verzug 1.9 s (ohne `Avo` 2.1 s / 0.4 s); Zeitlimit des Clients 5 Minuten. TX liegt mit `M*` heute
457 Stk. tiefer, das trifft Fabios Befund „TX rund 450 bis 500 zu hoch“ (Abschnitt 22, Punkt 4). Am 16.11. waren es bei TX nur 105
Stk. (der Wert haengt davon ab, welche Auftraege gerade an einem `M*`-Arbeitsplatz stehen). Grundlage, dass Status oder `M*` genau
die ZC22-Ausblendung ergibt: P76-Abnahme 16.11. Abschnitt 8 (alle Abteilungen, 0 / 0 Abweichung). Die Vorschau mit `zc22arbpl=M*`
ist nicht im selben Moment gegen ZC22 gehalten worden (kein P76-Lauf heute).

**CO-PA-Vorschau 17.11.** (`GET sap/copa`, Stand bis 16.11.): AE 4'072'454.89, TX 1'375'254.74, DW 1'711'890.38, Umsatz IST
3'514'314.84, TX 1'136'200.25, DW 1'761'925.58.

**Umgesetzt (`3298c93`, Zweig `shopfloor-copa-arbpl-1711` ab `6a7de50` ohne Spanien, gemergt `684ae25`):** `appsettings.json`
`Shopfloor:SapCoPaEnabled = true`, `Shopfloor:Zc22ArbplAusschluss = "M*"`; Test `Schalter_Status_Arbeitsplatz_Material_Und_CoPa_Ein`
(vorher `Schalter_Seit_Dem_Import_In_P76_Status_Und_Material_Ein_Arbeitsplatz_Aus`); Kommentare in `ShopfloorOptions`. Shopfloor
164/164, Release-Worktree 1607/1607. **Deploy 12:25** (bitgleich, ohne Alarm, 6 Dateien geaendert, keine Wochensicherung faellig),
Protokoll `.tmp_deploy_2026-11-17_shopfloor_copa_arbpl.log`. Einkauf-Delta vorher geprueft (letzter Lauf 16.11. 14:34 erfolgreich,
keiner aktiv). Der Protokollabsatz des Runners traegt noch den Titel des Deploys vom 12.11.; massgebend ist die Commit-Zeile `3298c93`.

**Nach dem Deploy:**
- Startlauf 12:26 (`sap/status` ok): `copa` geschrieben (Werte wie Vorschau, nichts manuell uebersprungen); Verzug und Vorrat mit
  `layoutfilter` Status **und** `arbeitsplatz_ausschluss: M*`, alle 22 Vorrats- und 4 Verzugsfelder `eingefroren`. **Die
  Stichtagswerte vom 17.11. bleiben deshalb ohne `M*` (Stand 04:01); der erste Stichtag mit dem ganzen Layout ist der 18.11.** Kein
  `?ersetzen=1`, weil es auch das SEH-Tagesziel mit dem Rest des Mittags ueberschriebe.
- **CO-PA nachgeladen (Ja Ingo 17.11.):** `POST sap/copa?tag=` 12:28 fuer die gespeicherten Tage 02., 03., 04., 05., 06., 09., 10.,
  11., 12., 13. und 16.11.; je `ok`, `geschrieben`, nichts uebersprungen. Gegen Fabios Kontrollwerte (Eintrag Tag D = Stand bis D−1):
  03. bis 12.11. (Stand bis 02. bis 11.11., der 09.11. = Stand bis 07.11.) **alle sechs Werte auf den Rappen gleich**; 13.11. (Stand bis
  12.11.) Umsatz dreimal und AE DW gleich, **AE gesamt +3'906.68 und AE Transmitter +3'784.86** (bekannt aus Abschnitt 23, Ursache
  weiter nicht untersucht). Der 02.11. traegt nach der Monatsregel den Oktober (AE 7'363'938.76, Umsatz IST 8'585'235.01).
- Oberflaeche (Arbeits-Chrome, `#/m/verkauf?day=2026-11-13`): KW 46 zeigt AE und Umsatz je Tag mit „SAP-Schnittstelle“, Kacheln
  Umsatz IST November 3'239'687 (49.8 % vom Ziel), AE 3'376'806, Book to Bill 1.04.

**Offen:**
1. 18.11. morgens: Stichtagslauf mit dem ganzen Layout pruefen (`layoutfilter.arbeitsplatz_ausschluss`, Laufzeit, Werte geschrieben).
2. Differenz AE 12.11. (+3'906.68) mit Fabio klaeren (Vermutung weiter: seine Datei am 12.11. waehrend des Tages gezogen).
3. Logistik-Historie vor dem 02.11., Selektion `/PPA DW/S ALLE`, `VerzugAb` ab 2027, Phase C: unveraendert wie Abschnitt 23.
4. Handbuch Kapitel 10 (Verkauf) ist im Repo nachgefuehrt, live erst mit dem naechsten Deploy.

*Nachtrag 2026-11-17 12:50, Ruecksetzer:* Der Handbestellwesen-Deploy 12:36 (`44a3ed1`, Zweig ohne `3298c93`) nahm beide Schalter
zurueck; die Sitzung 6d hat `3298c93` gemergt und 12:43 `2e62163` deployed (im Arbeitszweig `fd49894`, Einzelheiten in
`docs/rag/DEPLOYMENT.md`). Geprueft 12:50 im Arbeits-Chrome: Lauf 12:43 mit `arbeitsplatz_ausschluss: M*` (Verzug und Vorrat),
`copa` geschrieben; Verkauf 12., 13., 16. und 17.11. unveraendert (AE 17.11. 4'072'454.89, Stand 12:26). Nachzuladen ist nichts; die
Stichtagswerte vom 17.11. waren schon seit 04:01 eingefroren. Das Handbuch-Kapitel ist auch in `2e62163` noch nicht enthalten.

*Nachtrag 2026-11-17 nachmittags, Phase C: was Fabio liefern muss* *(teilweise ueberholt durch Abschnitt 25: Anh Nhi, Michael und der Einkauf haben geantwortet; offen bleiben MES-DB-User, Sanel, Offene K-Auf, Handfelder)* (Frage Ingo; Grundlage `docs/shopfloor_paket_2026-11-13/2026-11-13_abgleich/Mails_2026-11-13.md` Mail 2 und Feedback „Nicht geprueft“; ob Fabio die Mail
gesendet hat und ob Antworten da sind, ist nicht dokumentiert; seine Frist an die Empfaenger war Freitag, 20.11.2026). Gebaut wird
erst, wenn die Quellen geklaert sind:
1. **40 Listenfelder (Rueckstandslisten, TVAV, Angebote):** Fabios Tabellen-/Feldvorschlaege sind ausser `MARA-ZZTYP` nicht in SAP
   geprueft. Noetig: von Anh Nhi (PPD) Bedeutung und SAP-Ort von „VkNr“, Feld und Regel fuer Wunschtermin bzw. Aufnahme in die
   Rueckstandsliste, ob „Datum WE geplant“ der Eckendtermin des FA ist; vom Einkauf Bedeutung und Schluessel von „WE aktuell gem. SAP“
   und ob die Bestellnummer Handfeld bleibt.
2. **FPY TR5 und TX aus dem MES:** eigener, nur lesender DB-User von Marco Di Menco; Fabio fragt nach dem Termin, die Abfrage folgt danach.
3. **20 Felder mit offener Quelle:** Michael (TX) Transaktion/Arbeitsplatz der Tagesmenge TX und ob Schicht 1/2 Handfelder bleiben
   (Tagesplanungstool); Sanel (DW) Report und Auswahl fuer FPY DW; Sacha (Logistik) ob „Offene K-Auf“ noch gebraucht wird.
4. **Umstellung bei den Teamleitern (keine Schnittstelle):** Mitarbeiter je Schicht, frei, krank, Lieferzeiten, Tagesziel TR5 bleiben
   Handfelder und muessen im Dashboard statt im Excel gepflegt werden.

Ausserhalb von Phase C offen bei Fabio: AE-Differenz Stand 12.11. (+3'906.68), Selektion `/PPA DW/S ALLE` (Eckendtermin bis
31.12.2026), Feiertagsannahme Monatswechsel (nur 01./02.01.), plan5 bestaetigen. Bei uns offen: 18.11. ersten Stichtag mit ganzem
Layout pruefen, Logistik-Historie vor 02.11. (Entscheid Ingo).

## 25. Ergaenzung Fabio 17.11.: Schnittstellen-Seite nachgefuehrt, TX-Mengen aus dem MES, Rueckstandslisten geprueft (Stand 2026-11-17)

Anlass: Mail Fabio 17.11. mit Paket `Shopfloor_Ergaenzung_2026-11-17.zip` (abgelegt unter `docs/shopfloor_paket_2026-11-17/`, Original
noch nicht von ihm versendet laut Kopf seines Dokuments, Ingo hat es trotzdem bekommen): Antworten von Anh Nhi (Termine) und Michael
Scalet (TX-Mengen, Schichten, FPY TX), Live-Pruefung des Boards, vier Bitten (Rueckstandslisten, TX-Mengen, FPY TX, Online-Doku).
Auftrag Ingo „mach mal alles“: die vier Punkte, soweit ohne Fabios Entscheide moeglich. *Damit ueberholt im Nachtrag „Phase C“ am
Ende von Abschnitt 24: Anh Nhi hat Wunschtermin und „Datum WE geplant“ fachlich beantwortet, Michael die Quelle der TX-Mengen und
die Schichtregeln, der Einkauf (ueber Fabio 13./16.11.) „WE aktuell gem. SAP“ und die Bestellnummer. Offen bleiben dort der
MES-DB-User (Marco Di Menco), Sanel (FPY DW), Sacha bzw. die Logistik (Offene K-Auf) und die Handfelder. Ueberholt 2026-11-25: „Offene K-Auf“, Bestellnummer und „WE aktuell gem. SAP“ entfallen (Abschnitt 28).*

**Umgesetzt und deployed 14:36 (`32bf356`, Zweig `shopfloor-ergaenzung-1711` ab Produktivstand `2e62163`, ohne Spanien):**
- **Seite „Schnittstelle SAP / MES“** (`shopfloor_config.json`, Bloecke `sap`; Kopftext in `app.js` `viewSchema`): Jedes der 105
  Felder traegt den echten Stand. 44 „geliefert seit …, fachliche Abnahme offen“ (Vorrat, offene KW, SEH-Tagesziel, plan5, Verzug,
  Produktion TR5/SEH/DW, DW lieferbereit, Logistik, FPY SEH, Verkauf Fiori und CO-PA), 56 „definiert, nicht gebaut“ (Listenfelder,
  FPY TR5, TX-Tagesmenge, WE aktuell), 3 „in Ueberpruefung“ (FPY TX, Schicht 1/2 TX), 2 „offen“ (FPY DW, Offene K-Auf). Quelle, Feld und
  Selektion der gelieferten Felder nach dem Code und `sap/status` (Arbeitsplaetze, Layout- und Materialfilter, Fenster). Ungepruefte
  SAP-Felder bleiben kursiv (`vorschlag_*`), auch fuer VF- und WE-Termin. Der Kopftext zaehlt die vier Stufen statt „definiert“,
  nennt den Abruf ueber das Gateway (Stichtag 04:00) statt „Push vorgesehen“ und „Stand 17.11.2026“ statt „Feldmapping 14.10.“.
  *Die Seite zeigt damit nicht mehr den Stand von Abschnitt 12 (Feldmapping-Excel 14.10.).* Vorher standen 95 von 105 Feldern auf „offen“,
  darunter die meisten der 44 gelieferten (LEARNINGS 17.11.).
- **Bestellnummer im Kommunikationstool Einkauf** ist Handeingabe (kein `src`, Fabio 13.11.). *(Ueberholt 2026-11-25: Modul Kommunikationstool Einkauf entfernt, Abschnitt 28.)*
- **TX Tagesmenge, Schicht 1 und 2** haben die Quelle MES statt SAP. Michaels `ProdMengePerDisponent.xlsm` (nur gelesen, Makros nicht
  ausgefuehrt, Modul unter `docs/shopfloor_paket_2026-11-17/auswertung_ingo/ProdMengePerDisponent_Modul1.bas`): Die Schaltflaeche
  „GetData“ ruft das Makro `ProdMenge`, das per ADODB/SQLOLEDB mit Windows-Anmeldung (kein Passwort in der Datei) auf
  `trch-app-mes.sqldb.trafagch.local`, Datenbank `TMS_MES`, die Prozedur `dbo.getProdQtyPerDayOfMonthPerDisponent` mit `@Month`,
  `@Year`, `@ShopfloorID` (Station, z. B. EL106) aufruft. Sie liefert Tag, VORNR, Dispo und 24 Stundenspalten; Tagessumme und Anteile
  rechnet Excel. Vorgang 0600 und die Disponenten (EL1 bis EL8, ELP, TL1 in den gespeicherten Daten) legt die Prozedur fest, nicht das
  Makro; ihr Text ist nicht bekannt. Nachbau braucht den MES-DB-User und das Recht auf die Prozedur (oder ihren Quelltext).
- **Rueckstandslisten:** Beschriftung „Wunschtermin“ heisst jetzt „Bestaetigter Liefertermin (VF)“ (Vorschlag Fabio, Schluessel
  `wunschtermin` unveraendert; betrifft nur Anzeige und CSV-Kopf).
- Handbuch Kapitel 10 (Schnittstelle) nachgefuehrt; dabei die noch nicht deployten Staende von Kapitel 10 (CO-PA, `b9017bb`) und
  Kapitel 01 (Export-Download) mitgenommen. Test `Konfiguration_Liefert_Nur_FPY_Aus_Dem_MES_Und_Alles_Andere_Aus_SAP`: 99 SAP + 6 MES,
  jeder Status beginnt mit einer der vier Stufen. Shopfloor/Handbuch 168/168, Release-Worktree 1610/1610.
- **Deploy 14:36** mit dem Werkzeug, bitgleich, Commit-Zeile `32bf356`; Alarm nur „geschuetzte Datei trafag_exporter.db veraendert“
  (Checkpoint). Das Einkauf-Delta lief (WAL 250 MB, 14:29) und wurde auf Ingos Anweisung („stope einkaufsdelta mach weiter“) vom
  Neustart abgebrochen; Nachholen faellig. Nach dem Deploy: `sap/status` 14:37 ok, Verzug und Vorrat mit Status- und `M*`-Filter,
  22 Vorratswerte eingefroren (Stichtag 04:01 bleibt), CO-PA geschrieben; Seite im Arbeits-Chrome gesehen (105 Felder, 44/56/3/2).

**Rueckstandslisten produktiv gelesen (nur GET `api/records`, nichts geaendert):** Alle 596 Eintraege (SEH 4, TR5 204, TX 296, DW 92)
stammen unveraendert aus dem Excel-Import vom 05.10.2026; seither hat niemand einen Eintrag im Cockpit bearbeitet. Offen gezaehlt
werden 176 (SEH 1, TR5 36, TX 86, DW 53). **123 der offenen haben ein Abschlussdatum**, ihr Status (meist „FehlMat“, „in Arbeit“) wurde
aber nie auf erledigt gesetzt. Die Listenansicht zaehlt nach dem Status (`isClosed`: beginnt mit „erl“ oder `closed_status`), die PPD-Terminverschiebungen aus den Rueckstandslisten (Patch 06, Abschnitt 18) dagegen nach leerem Abschlussdatum; fuer diese 123 Eintraege widersprechen sich die beiden Zaehlweisen. Weitere
Befunde: Text statt Datum (z. B. RS-SEH-26-004 „ERLEDIGT“ im Abschluss), mehrere Daten in einer Zelle, RS-DW-26-689 ist ein
Hinweistext von 2022, Status „storniert“, „Abgesagt“, „aktuell gesperrt, muss aussortiert werden“ zaehlen als offen. Liste fuer die
Dispo (139 Zeilen mit Befund, Spalte fuer den Entscheid): `docs/shopfloor_paket_2026-11-17/auswertung_ingo/Rueckstandslisten_Auffaellige_Eintraege_2026-11-17.xlsx`
(auch in Ingos Downloads). Nichts geloescht oder geaendert; Bereinigung erst nach Entscheid der Dispo.

**Nicht gebaut, und warum:** Listenanbindung SAP (VF- und WE-Termin: T76-Befund unten, Rueckfrage an Anh Nhi noetig), TX-Mengen und FPY TR5/TX (MES-DB-User),
Schichten (Entscheide Fabio: Schichtmodell je Tag, Datum der Nachtschicht, Rundung), FPY-TX-Abgrenzung (Aggregation von „Avg Asictx“
gegen Pass/Anzahl erst mit Zugriff auf die Reportdefinition).

**T76 nur gelesen (Agent sap-t76, 17.11. 14:52, `saptasks/shopfloor_sap/RUECKSTAND_TERMINE_T76_2026-11-17.md`; nichts in SAP geaendert,
P76 nicht gelesen, ZC22 nicht gestartet, weil die Form `KAPA_BEDARFE` in `ZCKAPA` schreiben kann):**
- **„VF-Termin“ und „WE-Termin“ gibt es in ZC22 nicht.** Die Kurztexte stehen nur im Zusatzpaket GIB: `/GIB/DC_DATE_AV`
  „Verfuegbarkeits-Termin laut MD04/MD05“ (VF-Termin) und `/GIB/DC_DATE_GR` „Wareneingangs-Termin laut MD04/MD05“ (WE-Termin). VF heisst
  also **Verfuegbarkeit**, nicht Liefertermin. *Die am 17.11. deployte Beschriftung „Bestaetigter Liefertermin (VF)“ (Vorschlag Fabio)
  passt damit vermutlich nicht; Entscheid Ingo/Fabio, bis dahin unveraendert.* Ob die Dispo GIB benutzt und wie GIB fuellt, ist offen.
- ZC22 „Wunschtermin“/„Termin bestaetigt“ kommen meist aus `VBBE-MBDAT` (739 von 741 offenen FA mit Kundenauftrag), sonst `VBEP-EDATU`;
  es zaehlt der letzte Satz ohne `ORDER BY`, `BMENG` wird nicht geprueft. Der Config-Vorschlag „VBEP-EDATU 1. Einteilung“ trifft meist die
  unbestaetigte Wunscheinteilung.
- ZC22 „Eckendtermin“ = `AFKO-GLTRP` bzw. `PLAF-PEDTR`. MD04 fuehrt den Zugang auf Eckendtermin + WE-Bearbeitungszeit (FA 1241683:
  24.04. + WEBAZ 2 = 28.04.). Vermutung: GIB-WE-Termin = Eckendtermin, GIB-VF-Termin = Eckendtermin + WEBAZ.
- Verknuepfung nur ueber `KDAUF/KDPOS` (nie Einteilung); 1'338 von 2'079 offenen FA haben keinen Kundenauftrag. Material = `AFPO-MATNR`
  bzw. `PLAF-MATNR`; VkNr ist eine Materialnummer (`ZSTR_ZLO_TOPDOWN-VKNR` mit Datenelement MATNR).
- Kein vorhandenes OData-Set liefert `VBBE-MBDAT`, Planauftraege mit Kundenauftrag oder Termine mit WEBAZ; dafuer waere ein Set-Ausbau
  in T76 noetig (Plan zuerst).
- **Offen:** Anh Nhi (ueber Fabio) mit Bildschirmfoto einer Rueckstandszeile fragen, welches Feld sie meint (GIB `/GIB/DCO`, MD04 oder
  Kundenauftrag; fuer 409313/10 drei Kandidaten: `MBDAT` 22.04./06.05., `EDATU` 24.04./08.05., Eckende + WEBAZ 28.04.); ob „Datum WE
  geplant“ den FA der Zeile oder das Fehlteil meint; welcher Auftrag gilt bei mehreren FA/Planauftraegen je Position; P76-Bestaetigung
  (Freigabe Ingo).

*Nachtrag 17.11. ~15:15:* Antwort an Fabio 17.11. gesendet (laut Ingo; Text im Chat von Claude entworfen), mit der Dispo-Liste im Anhang: Stand je Punkt; gefragt AE 12.11., Feiertage, Regel offen nach Status oder Abschlussdatum, Entscheid der Dispo je Zeile, Bildschirmfoto Anh Nhi zum VF-Termin und Bedeutung „Datum WE geplant“, Schichtmodell/Nachtschicht/Rundung TX, Termin MES-DB-User; angeboten Vergleich mit ZC22 am 18.11.
## 26. Entscheide Fabio 17.11. (`Shopfloor_Entscheide_2026-11-17.zip`): Messungen und Plan (Stand 2026-11-17 abends)

Anlass: Mail Fabio 17.11. ~16:30 mit Paket `Shopfloor_Entscheide_2026-11-17.zip` (Antwort auf Ingos Mail 17.11. 15:17). Abgelegt
unter `docs/shopfloor_paket_2026-11-17/2026-11-17_entscheide/` (Entscheide als md, Mailtext, zwei Summen-CSV). **Nicht im Repo**,
weil mit Kunden- oder Auftragsdaten: `PPA-Shop-Floor-File-2026_Version 1.04 (2).xlsx`, `CE11000_AE_1211_Pruefung_1711.txt`,
`AE_Differenz_Belege_12-11.csv`, die SAP-Bilder zu 58613 und `KE30_17-11_November.png`; sie liegen im Original-Zip in Ingos Downloads.
Auftrag Ingo „alles machen was im Text und Paket steht“; Plan am 17.11. ~16:45 freigegeben: **Paket A** sofort (Doku, Messungen,
P76 nur lesend), **Paket B** (Bau, Deploy) erst nach dem ZC22-Abgleich vom 18.11. frueh, **Paket C** wartet auf den MES-User.
*Damit ueberholt in Abschnitt 25:* die Fragen an Fabio zu AE 12.11., Feiertagen, Regel offen, Nachtschicht und Rundung (beantwortet),
die Bitte um Dispo-Entscheide zu den 139 Eintraegen (Fabio: jetzt nicht, Abgleich Ende Jahr und vor Go-live) und die Annahme
„nur 01./02.01. sind Feiertage“ (nicht freigegeben).

### 26.1 Entscheide Fabio (verbindlich laut Paket)

| Thema | Entscheid |
| --- | --- |
| Offen / abgeschlossen | Einheitlich ueber den **Abschlussstatus**, fuer Rueckstandsliste **und** PPD: erledigte und stornierte Eintraege zaehlen nicht offen. Widersprueche zwischen Status und Abschlussdatum bleiben gekennzeichnet, bis sie bereinigt sind; nicht automatisch aufloesen. |
| Rueckstandslisten | Fabios aktuelle Excel-Datei (`PPA-Shop-Floor-File-2026`, Version 1.04) bleibt bis zum Go-live **01.01.2027** fuehrend und darf periodisch eingelesen werden; Haeufigkeit offen. Dispo-Abgleich Ende Jahr und vor Go-live, zuerst gegen das aktuelle Excel. Die Kopfwerte im Excel sind gefilterte Zwischensummen (SUBTOTAL). |
| TX-Schichtmodell | Monatlich waehlbar, wochen- oder tageweise von Hand anpassbar (Vorschlag Paket: Tag vor Woche vor Monat, fruehere Einstellungen bleiben). Nachtschicht 23:00-06:00 zaehlt zum Starttag und ist erst am Folgetag 06:00 vollstaendig. Halbe Stueck aus der Aufteilung 14-15 Uhr **nicht runden** (12.11.: 549,5 + 755,5 = 1'305). |
| Arbeitskalender | Echter Trafag-Arbeitskalender mit Feiertagen und Betriebsschliessungen; die Annahme nur 01./02.01. ist nicht freigegeben. |
| FPY TX | Michaels Reportauswahl EAP1_1 bis EAP3_3 ohne EAP1_9 und EAP2_6, Referenzwert „Avg Asictx“; Nachbau der Reportberechnung ist unsere Aufgabe, kein weiterer Entscheid Fabio. MES-Zugang (Marco Di Menco): kein Termin. |
| VF-/WE-Termin | Fabios SAP-Beispiel Material 58613, Auftrag 419371/10: Excel-Wunschtermin = MD04-Bedarfstermin 27.11., bestaetigte 50 Stk. mit Bereitstellung 04.12. und Lieferung 08.12.; zwei Planauftraege mit Auftragsendtermin 25.11./30.11. gegen MD04-Listendatum 27.11./02.12. Die Termine nicht gleichsetzen, bei mehreren Plan-/Fertigungsauftraegen alle mit Menge und Termin behalten. Wir melden das Mapping zurueck; Beschriftung „Bestaetigter Liefertermin (VF)“ nicht abschliessend. **Entscheid Ingo 17.11.: Beschriftung zurueck auf „Wunschtermin“** (mit Paket B). |
| ZC22-Abgleich | 18.11. frueh mit vollstaendigem Layout `/ P00 TX`; wir liefern die Cockpit-Werte mit Stichtag und Selektion. |

### 26.2 AE TX Stichtag 12.11.: Board = SAP

Produktiv gelesen (`/shopfloor/api/daily?module=verkauf`, 17.11. 16:40): Board-Tag 13.11. (Konvention: Eintrag vom Tag D = Stand
HZDAT bis D-1) zeigt `ae_aktuell` 3'376'806.32, `ae_tx` **1'151'205.88**, `ae_dw` 1'381'146.94, geschrieben am 17.11. 12:28 (CO-PA
nachgeladen). Das sind genau Fabios SAP-Werte aus CE11000; die alte Kontroll-CSV (1'147'421.02) war ein frueherer Stand. Nichts zu
korrigieren. Board-Tag 12.11. (= HZDAT bis 11.11.) stimmt ebenfalls mit der alten CSV (3'077'914.12 / 954'314.90 / 1'308'719.11).

### 26.3 Rueckstandslisten: aktuelles Excel gegen das Board (nur gemessen)

Board produktiv gelesen (`/shopfloor/api/records?module=rs_*`, 17.11. ~16:55), Excel = Fabios Version 1.04, nur Zeilen mit Eintrag
(Datum des Eintrags, VkNr oder Menge; das Excel hat vorbelegte leere Nummern bis -999 bzw. -1989). Status „erledigt“ in allen
Schreibweisen, „storniert“, „Abgesagt“ zaehlen als abgeschlossen. Skript `scratchpad/rs_vergleich.py` (nicht im Repo).

| Liste | Eintraege Excel | Board | neu nur im Excel | nur im Board | Status geaendert | Abschlussdatum geaendert |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| SEH | 4 | 4 | 0 | 0 | 0 | 0 |
| TR5 | 225 | 204 | 21 | 0 | 0 | 2 |
| TX | 327 | 296 | 31 | 0 | 46 | 47 |
| DW | 108 | 92 | 16 | 0 | 2 | 6 |

Offen (Positionen / Stk. Menge im Rueckstand), Regel nach Abschlussdatum (heute in PPD, Patch 06) gegen Regel nach Status (Entscheid Fabio):

| Liste | Excel nach Datum | Excel nach Status | Board nach Datum | Board nach Status |
| --- | ---: | ---: | ---: | ---: |
| SEH | 0 / 0 | 1 / 300 | 0 / 0 | 1 / 300 |
| TR5 | 21 / 3'906 | 55 / 5'052 | 2 / 300 | 34 / 1'146 |
| TX | 22 / 1'143 | 85 / 2'268 | 47 / 2'956 | 86 / 3'713 |
| DW | 9 / 112 | 71 / 1'048 | 8 / 84 | 53 / 823 |
| **Total** | **52 / 5'161** | **212 / 8'668** | 57 / 3'340 | 174 / 5'982 |

Befunde: (1) Die Kopfwerte „Offen“ im Excel (TR5 3'906, TX 1'143, DW 112) sind genau die Summe nach Abschlussdatum. (2) **160
Excel-Eintraege haben ein Abschlussdatum, aber keinen abgeschlossenen Status** (FehlMat 81, in Arbeit 52, Eingeplant 20, leer 5,
In Prod 1, „aktuell gesperrt“ 1). Mit der Statusregel zaehlen sie offen: PPD stiege nach heutigem Excel von 5'161 auf 8'668 Stk. Das
ist vor dem Umschalten mit Fabio zu klaeren (Status nachfuehren oder Widerspruch kennzeichnen und trotzdem offen zaehlen). (3) Seit
dem 05.10. wurde im Excel weitergearbeitet: 68 neue Eintraege, bei TX 46 Statusaenderungen. Das Board ist entsprechend veraltet.

### 26.4 Arbeitskalender

Fabios Blatt „Kalender“ enthaelt nur die Tage des Jahres (KW, Wochentag, Datum, „x“ fuer Leerfelder), **keine** Feiertage oder
Betriebsschliessungen. Als Quelle bleibt der SAP-Fabrikkalender von Werk 1100 (Ergebnis unten, 17.11. in P76 gelesen). Heute rechnen
`ShopfloorSapVerkauf.LetzterArbeitstag` (Mo-Fr ohne 01./02.01.) und `ShopfloorSapVorrat.Plan5Ende` (Mo-Fr ohne Feiertage);
`KpiLiefertreue` (Mo-Fr, so abgenommen) bleibt unveraendert.

**Fabrikkalender, P76 gelesen 17.11. 16:47-16:57** (SAP-Agent, eigene Zusatzsitzung an Ingos GUI, nur SE16/MD04 anzeigen,
Freigabe Ingo 17.11.): `T001W-FABKL` Werk 1100 = `CH`; `TFACD` CH: Mo-Fr Arbeitstage, Feiertagskalender `CH` (1996-2040);
`TFACS` 2026: 248 Arbeitstage, 2027: 254. Mo-Fr ohne Arbeitstag 2026: 01.01., 02.01., 03.04., 06.04., 01.05., 14.05., 25.05.,
24.12., 25.12., **28.-30.12. (Sonderregel `TFAIN`, kein Feiertag, vermutlich Betriebsschliessung)**, 31.12.; 2027: 01.01., 26.03.,
29.03., 06.05., 17.05., 24.12., 31.12. Kein Wochenendtag ist Arbeitstag. **T76 weicht im Dezember 2026 ab** (Testregeln 10./11.12.
und 16.12., 245 Arbeitstage); massgebend ist P76. Vorschlag: Kalender `CH` aus P76 als fuehrende Quelle (Fabios Blatt hat keine
Feiertage); Bestaetigung Fabio/Ingo steht aus.

### 26.6 VF-/WE-Termin: Fabios Beispiel 58613 / 419371/10 in P76 gelesen

Gleiche Lesung wie 26.4 (Bericht im Scratchpad, ohne Kundennamen). Alle sieben Bildschirmwerte Fabios bestaetigt:

| Fabios Wert | P76-Feld | Wert |
| --- | --- | --- |
| MD04-Bedarfstermin / -menge | `VBBE-MBDAT` / `OMENG` der unbestaetigten Einteilung 1 (MD04 `MDPS-DAT00`) | 27.11.2026 / 50 |
| Einteilung 1: best. Menge / Bereitstellung / Lieferung | `VBEP-BMENG` / `MBDAT` / `EDATU` | 0 / 27.11. / 01.12.2026 |
| Einteilung 2: best. Menge / Bereitstellung / Lieferung | `VBEP-BMENG` / `MBDAT` / `EDATU` | 50 / 04.12. / 08.12.2026 |
| Planauftrag 2526829: Endtermin / Eckstart / WEBAZ / Menge | `PLAF-PEDTR` / `PSTTR` / `WEBAZ` / `GSMNG` | 25.11. / 18.11. / 2 / 45 |
| Planauftrag 2534647: Endtermin / Eckstart / WEBAZ / Menge | `PLAF-PEDTR` / `PSTTR` / `WEBAZ` / `GSMNG` | 30.11. / 23.11. / 2 / 5 |
| MD04-Listendatum der Planauftraege | `MDEZ-DAT00` = `PEDTR` + `WEBAZ` (Verfuegbarkeit) | 27.11. / 02.12.2026 |

Planauftraege haengen nur ueber `PLAF-KDAUF`/`KDPOS` am Kundenauftrag; keinen offenen Fertigungsauftrag (MD04; `AFPO` nicht gelesen).
Nach der ZC22-Regel aus dem T76-Quelltext nachgerechnet (Liste nicht abgelesen): Wunschtermin 27.11., Termin bestaetigt 04.12., beides
Bereitstellungsdaten (`MBDAT`); der bestaetigte Liefertermin ist `VBEP-EDATU` 08.12. **Excel-Eckendtermin 27.11. = MD04-Verfuegbarkeit
des ersten Planauftrags (`PEDTR` 25.11. + 2), nicht `PEDTR`.** Belegt ist `PEDTR` + 2 Tage; dass `WEBAZ` in Arbeitstagen des
Kalenders CH zaehlt, zeigt das Beispiel nicht (kein Wochenende dazwischen). GIB nicht gelesen.

**Mapping-Vorschlag an Fabio** (nicht gleichsetzen, je Termin eine eigene Spalte): Wunschtermin = `VBBE-MBDAT` der ersten offenen
Einteilung (wie ZC22 und Excel); bestaetigte Bereitstellung = `VBEP-MBDAT` der Einteilung mit `BMENG` > 0, bestaetigter Liefertermin
= deren `VBEP-EDATU`; je Plan- bzw. Fertigungsauftrag eine Zeile mit Menge, Endtermin (`PLAF-PEDTR` bzw. `AFKO-GLTRP`) und
Verfuegbarkeit (Endtermin + `WEBAZ`, = MD04 und Excel-Eckendtermin). „VF-Termin“ (Anh Nhi: letzter bestaetigter Liefertermin) waere
danach `VBEP-EDATU`; das widerspricht dem Excel-Wert und muss Fabio mit Anh Nhi entscheiden.

### 26.5 Plan Paket B (nach dem ZC22-Abgleich 18.11.) und Paket C

Paket B, eigener Worktree ab dem Produktivstand `32bf356`: Offen-Regel nach Abschlussstatus fuer Liste und PPD (`app.js`
`syncTvFromRs`), „storniert“/„Abgesagt“ in die abgeschlossenen Status, Widersprueche kennzeichnen; Import der Rueckstandslisten aus
Fabios Excel als Knopf mit Vorschau der Aenderungen und Sicherung vorher, nichts loeschen; Arbeitskalender nach Entscheid der Quelle in
`LetzterArbeitstag` und `Plan5Ende`; Beschriftung zurueck auf „Wunschtermin“; Bemerkungen „Offen (Fabio)“ der TX-Schichtfelder in
`shopfloor_config.json` auf die Entscheide nachfuehren. Vor dem Deploy das abgebrochene Einkauf-Delta nachholen. Paket C (wartet auf
MES-User): TX-Mengen mit Schichtmodell, FPY TR5/TX, Nachbau „Avg Asictx“.

### 26.7 Stichtag 18.11. (erster mit ganzem Layout): Cockpit-Werte fuer Fabios ZC22-Abgleich

Lauf 18.11. 04:01 ok (`sap/status`), Werte im Board vom SAP-Lauf 04:01/04:02 (produktiv gelesen 07:35). Selektion: ShopAufSet Typ VR
(ZC22-Logik), Layoutfilter Status `FREI DRUC RÜCK VOKL*` ausgeschlossen und Arbeitsplatz `M*` ausgeschlossen (wie `/ P00 TX`),
Material 1-99999 fuer TR5 und DW, DW ueber `D*`; Fenster ab 18.11. kumuliert inkl. Ueberfaellige: SEH/TR5/TX bis 18.12. / 18.01. /
18.02., DW bis 16.12. / 13.01. / 10.02. (4/8/12 Wochen), offene KW bis 22.11., SEH-Tagesziel bis 18.11., TX plan5 bis 25.11.
(5 Arbeitstage Mo-Fr); Verzug Eckendtermin 01.01.2026 bis 17.11.2026.

| Abteilung | Vorrat total | 3 Monate | 2 Monate | 1 Monat | offene KW | weiteres | Verzug (Stk.) |
| --- | ---: | ---: | ---: | ---: | ---: | --- | ---: |
| SEH | 160'672 | 85'868 | 56'409 | 41'804 | 6'451 | Tagesziel 2'082 | 155 |
| TR5 | 59'992 | 32'916 | 24'264 | 17'177 | 1'400 | | 339 |
| TX | 52'869 | 35'769 | 26'530 | 20'201 | 2'306 | plan5 5'488 | 65 |
| DW | 48'224 | 33'537 (12 W.) | 23'778 (8 W.) | 15'794 (4 W.) | 1'535 | | 264 |

Eine Vorschau um 07:40 (nur gelesen) lag schon leicht anders (z. B. TX Verzug 35, SEH Vorrat 159'118), weil SAP weiterlaeuft;
fuer den Abgleich ZC22 und Cockpit im selben Moment ziehen oder ZC22 gegen den Stand 04:00 halten.

## 27. Paket Fabio 19.11. (`Shopfloor_Paket_Ingo_2026-11-19.zip`): Messungen und Plan (Stand 2026-11-19 08:45, Nachtrag 27.5 10:12)

Anlass: Mail Fabio 19.11. 08:17 (an Ingo) mit Paket: Entscheide 17.11., Abgleich Board/Excel 16./17.11., SAP-Beispiel 58613, neuer
Wunsch „Naechster Vorgang“ im Forecast der Dichtesensoren (Sergio) mit Frontend-Patch 09. Fabio will **je Punkt eine Rueckmeldung**
(erledigt nach Paketuebernahme, noch abweichend mit Ursache, noch nicht umgesetzt). Abgelegt unter `docs/shopfloor_paket_2026-11-19/`
(md, Mailtext, Patch 09, Kontrollsummen, Board-Bilder). **Nicht im Repo** (Kunden- oder Belegdaten, Original in Ingos Downloads):
`PPA-Shop-Floor-File-2026_Version 1.04 (2).xlsx`, `CE11000_AE_1211_Pruefung_1711.txt`, `AE_Differenz_Belege_12-11.csv`,
`Rueckstandslisten_Auffaellige_Eintraege_2026-11-17.xlsx`, SAP-Bilder 58613, KE30, MD04-Bilder Sergio. Auftrag Ingo „kannst du das paket
abarbeiten“: Schritt 1 nur lesen und messen, Bau erst nach Go. Das Paket fasst die Teile vom 17.11. (Abschnitt 26) und den
Board/Excel-Abgleich vom 18.11. zusammen; die Entscheide sind dieselben wie in 26.1.

### 27.1 Versionsstand

Produktiv seit 18.11. 17:57 `1417a3a`. **Shopfloor-Stand unveraendert seit dem Deploy 17.11. 14:36 (`32bf356`)**; danach kein
Shopfloor-Code mehr. Die produktive `wwwroot/shopfloor/app.js` ist bitgleich mit dem Repo (SHA256 `32d9567c…`) und enthaelt Patch 08.
Fabios Board-Werte vom 16./17.11. sind damit kein Vorstand eines noch fehlenden Pakets: Seit dem 17.11. ist nichts Neues fuer den
Shopfloor eingespielt. Paket B (Abschnitt 26.5) ist nicht gebaut.

### 27.2 Board-Werte produktiv gelesen (19.11. 08:35, nur GET `api/daily`, `api/sap/status`)

Fabios Board-Zahlen vom 17.11. stimmen genau mit dem gespeicherten Board ueberein (z. B. TX Vorrat 52'214, offene KW 4'675, Verkauf
AE 4'072'454.89). Die Vorratswerte des Tags D sind der SAP-Stichtag D 04:01; die Excel-Werte tragen die Teamleiter tagsueber ein.

| Abteilung | Vorrat 17.11. / 18.11. / 19.11. | offene KW 17. / 18. / 19.11. | Verzug PPD 17. / 18. / 19.11. |
| --- | --- | --- | --- |
| SEH | 157'889 / 160'672 / 159'666 | 8'257 / 6'451 / 4'656 | 80 / 155 / 662 |
| TR5 | 60'986 / 59'992 / 60'381 | 2'468 / 1'400 / 666 | 563 / 339 / 20 |
| TX | 52'214 / 52'869 / 51'306 | 4'675 / 2'306 / 1'205 | 545 / 65 / 91 |
| DW | 49'101 / 48'224 / 47'949 | 2'511 / 1'535 / 1'230 | 336 / 264 / 667 |

Auffaellig: (1) Die PPD-Zeile vom 17.11. wurde um 16:36 vom Benutzer `fpa` gespeichert (nicht vom SAP-Lauf); die Verzugswerte des
17.11. sind damit Handwerte oder von Hand bestaetigt. (2) Der Verzug springt am 18./19.11. stark (SEH 155 -> 662, TR5 339 -> 20,
DW 264 -> 667); Ursache nicht geprueft. (3) Die Verkaufszeile vom 17.11. wurde am 18.11. 08:13 von `fpa` gespeichert.

### 27.3 Befunde je Punkt (Ursache, soweit ohne P76 belegbar)

| Punkt Fabio | Befund | Stand |
| --- | --- | --- |
| Vorrat TX +765 in allen Fenstern | gleiche Differenz in total, 3, 2 und 1 Monat: die Mehrmenge liegt in Auftraegen mit Eckendtermin bis 1 Monat (inkl. ueberfaellig). Board = Stichtag 04:01, Excel = Ablesung der Teamleiter; ein Auftragsvergleich ist nicht moeglich, weil das Board nur Summen speichert, keine Auftragsliste | abweichend, Ursache offen |
| Offene KW TX/DW | gleiche Lage wie Vorrat | abweichend, Ursache offen |
| Tagesziele TR5/TX/DW | `ziel` ist bei TR5, TX und DW ein **Handfeld** ohne Quelle (nur Excel-Import 05.10.); die Abweichung `abw` verlangt nur `prod` (`need: ["prod"]`), ein fehlendes Ziel zaehlt als 0 (TR5 17.11.: 814 statt 14) | noch nicht umgesetzt; Fix klein |
| SEH Produktion 16.11. 2'699 statt 3'024 | Board = WE-Menge der Fertigungsauftraege mit Istendtermin 16.11. (`ShopProdSet`, 56 Auftraege, Stichtag 16.11. 17:07); Excel-Quelle nicht bekannt | abweichend, Ursache offen (P76) |
| PPD-Verzug | Board SAP-Lauf (ShopAufSet Typ VZ); 17.11. von Hand gespeichert (siehe oben) | abweichend, Ursache offen |
| Terminverschiebungen leer | `tv_*` stehen in keiner PPD-Zeile; sie kaemen aus den Rueckstandslisten (Patch 06), die seit dem Import vom 05.10. nicht nachgefuehrt sind | noch nicht umgesetzt (Paket B: Offen-Regel und Excel-Import) |
| Rueckstandslisten | Excel bleibt bis 01.01.2027 fuehrend, periodischer Import erlaubt (26.1, 26.3) | noch nicht umgesetzt (Paket B) |
| Termine VF/WE 58613 | in P76 am 17.11. gelesen, Mapping-Vorschlag in 26.6 | Rueckmeldung an Fabio faellig |
| TX-Mengen, Schichtmodell | braucht MES-DB-User (Marco), Regeln in 26.1 | noch nicht umgesetzt (Paket C) |
| Arbeitskalender | Kalender CH aus P76 gelesen (26.4), noch nicht eingebaut | noch nicht umgesetzt (Paket B) |
| FPY TX/TR5 | MES-DB-User fehlt | noch nicht umgesetzt (Paket C) |
| Verkauf 17.11. | Board AE 4'072'454.89 gegen Excel 4'081'847.40 (-9'392.51), Umsatz 3'514'314.84 gegen 3'524'723.04 (-10'408.20). Board-Tag 17.11. = HZDAT bis 16.11., gelesen 17.11. 04:01; vermutlich wie am 12.11. Belege mit HZDAT bis 16.11., die erst nach 04:01 gebucht wurden (nicht belegt, braucht CE11000 aus P76) | abweichend, Ursache vermutet |
| Naechster Vorgang (neu) | Patch 09 gegen eine Kopie der produktiven `app.js` geprueft: Stelle genau 1x, Syntax ok, ohne Feld unveraendert. Backend: `OrderRows` (`ShopfloorSapSync.cs`) und `OrderFields` (`ShopfloorForecast.cs`) reichen kein Zusatzfeld durch; `ShopAufSet` liefert den Wert nicht. SAP-Seite (`ZXM61U01`) in T76 in Abklaerung | noch nicht umgesetzt |

### 27.4 Gebaut und deployed 2026-11-19 09:03 (`591c96c`, Zweig `shopfloor-paket-1911`, Funktionscommit `d8217cb`)

Auftrag Ingo: Tagesziel-Fix, Paket B Rueckstandslisten, Auftragsliste je Stichtag, Naechster Vorgang; P76 nur lesen. Release-Worktree
**1'652 von 1'652** Tests gruen, Deploy mit dem Werkzeug, `app.js` produktiv bitgleich, Patch 09 drin, keine Sicherung (Wochensicherung
16.11.), kein Einkauf-Delta (Lauf 18.11. 19:29 fertig). Alarme nur `-wal`/`-shm` (alle wieder da).

- **Tagesziel:** `abw` braucht `prod` **und** `ziel` (SEH, TR5, TX, DW); ohne Ziel bleibt die Abweichung leer statt der ganzen Tagesmenge.
- **Offen-Regel nach Status** in Liste und PPD (`IsClosed`, `syncTvFromRs`): erledigt, storniert, abgesagt = geschlossen; Abschlussdatum bei offenem
  Status = offen mit Warnzeichen (155 Widersprueche nach Fabios Excel), nichts wird automatisch aufgeloest. Terminverschiebungen kommen aus den Listen.
- **Excel-Import** (`ShopfloorExcelImport`, `POST api/import/excel?apply=0|1`, Knopf „Excel einlesen“): Vorschau, Sicherung der Datenbank vorher,
  nichts loeschen, leere Zelle leert nichts. Mit Fabios Datei gegen den Seed (nur Test): TR5 +21/2 geaendert, TX +31/48 (43 Status), DW +16/8, SEH 0; Tagesziele
  TR5 31, TX 31, DW 35 Tage. **In Produktion noch nicht ausgefuehrt** (Datei in Ingos Downloads, erst Vorschau).
- **Kalender CH** 2026/2027 nach P76 (248/254 Arbeitstage) in `Plan5Ende` und `LetzterArbeitstag`; Beschriftung wieder „Wunschtermin“.
- **Auftragsliste je Stichtag** (`vorrat_auftraege`, 60 Tage, erster Lauf des Tages): `GET api/sap/vorrat/auftraege(.csv?tag=)`; **heute leer**, weil der
  04:01-Lauf vor dem Deploy lief; erster Stand am 20.11. 04:01.
- **Naechster Vorgang, Variante 0 ohne SAP-Aenderung:** Der Abgleich liest Typ VR mit `Avo eq 'X'`; `naechster_vorgang` = „VORNR / ARBPL“ nur fuer Fertigungsauftraege;
  Patch 09 in `app.js`. **Befund T76** (`saptasks/shopfloor_sap/NAECHSTER_VORGANG_ZXM61U01_2026-11-19.md`): `ZXM61U01` ist der Exit des Planungslaufs;
  die MD04 fuellt die Spalte ueber BAdI `ZZ_MD_ADD_COL_EZPS` -> `Z_MD04_NEXT_OPERATION` (erster nicht fertig rueckgemeldete Vorgang, Steuerschluessel PP00 ausgenommen).
- **P76 nur gelesen** (`saptasks/shopfloor_sap/P76_URSACHEN_2026-11-19.md`, ueber die Dashboard-Vorschauen, keine P76-Sitzung): Verkauf 17.11. = Board stimmt mit SAP (HZDAT bis 16.11.,
  Board-Zeile aus dem Startlauf 17.11. 12:26); Excel +9'392 AE / +10'408 Umsatz, vermutlich KE30 im Lauf des 17.11. gezogen (nicht belegt); SEH-Produktion 16.11. bleibt 2'699
  (WE-Menge, 56 Auftraege), die 3'024 sind nicht erklaert; Verzugssprung 18./19.11. echt (SEH/DW Auftraege ueber die Stichtagsgrenze, TR5 5 Auftraege/275 Stk. jetzt im Layoutfilter).

**Nach dem Deploy zu pruefen / offen:** Excel-Import erst als Vorschau mit Fabios Datei, dann uebernehmen; 20.11. 04:01 Auftragsliste als CSV und Forecast DS mit Naechster Vorgang
gegen MD04; Tagesziele TR5/TX/DW kommen erst mit dem Import; Bereinigung der 155 Widersprueche (Fabio); Importhaeufigkeit offen; Quelle der Tagesziele (Excel-Import) ist Annahme, nicht bestaetigt.

*Nachtrag 19.11. 10:12 zur Liste oben: Importhaeufigkeit, Quelle der Tagesziele und Bereinigung der 155 Widersprueche sind seit
Fabios Antwort entschieden (27.5); „vermutlich KE30 … (nicht belegt)“ ist durch Fabio in P76 belegt.*

### 27.5 Rueckmeldung an Fabio und Fabios Antwort (Stand 2026-11-19 10:12)

Einzelheiten: `docs/shopfloor_paket_2026-11-19/Antwort_Fabio_2026-11-19.md`. Nur Doku, nichts gebaut.

- **Rueckmeldung Ingo:** 19.11. 09:09 als Antwort-Entwurf in Outlook Web angelegt (Punkte 1 bis 7 je Paketpunkt, dazu T76 Pruefumfang
  02/AE und ZBA1/902); gesendet hat Ingo selbst.
- **Fabios Antwort** (Entwurf mit zwei Platzhaltern, Paket `2026-11-19_antwort_ingo`, Downloads 10:05):
  - **Verkauf 17.11. erklaert:** Sein KE30-Abzug lief am 17.11. 07:35:54 bis 07:47:09 und enthielt AE 9'392.51 und Umsatz 10'408.20 vom 17.11.; Board richtig, „bis Vortag“ bleibt.
  - **Naechster Vorgang:** In P76 bestaetigt, BAdI `ZZ_MD_ADD_COL_EZPS` aktiv, `ZXM61U01` = M61X0001 im Projekt `ZPP00006`. Abnahme gegen MD04 am 20.11.
  - **Entscheid Tagesziele:** TR5 800, DW 800, TX 1'300 bis Go-live aus dem Excel-Import, danach im Board gepflegt.
  - **Entscheid Excel einlesen:** erste Vorschau Fabio zeigen; danach liest Ingo **woechentlich** ein, nach Fabios Freigabe der Vorschau.
  - **Entscheid 155 Widersprueche:** bereinigen die Teamleiter im Excel; **Ingo schickt Fabio die Liste je Abteilung** (offen).
  - Auftragsliste: Fabio prueft TX +765 und Verzug 18./19.11. selbst gegen ZC22 /P00 TX (ab 20.11.).
  - VF/WE: Mapping gut, Datum fuer „Bestaetigter Liefertermin (VF)“ klaert Fabio mit Anh Nhi; bis dahin „Wunschtermin“.
  - **Offen bei Fabio:** Quelle SEH 3'024 (Teamleiter SEH); Rueckbau T76 02/AE und T161V NB/1100 jetzt oder spaeter.

### 27.6 Patch 10 Forecast (Suche/Filter) deployed 2026-11-20 12:51 (`e3248a4`)

Mail Fabio 20.11. mit `Shopfloor_Patch10_Forecast_2026-11-20.zip` (nur `app.js`, kein CSS, kein Backend), Auftrag Ingo „ja, mit Deploy“.
Forecast: Auftragsliste der gewaehlten Abteilung immer aufgeklappt, „Nicht zugeordnete Auftraege“ zugeklappt; beide Listen mit Suchfeld
(Auftrag, Material, Kurztext, Disponent, Arbeitsplatz, Naechster Vorgang) und Filtern Tag/Disponent/Arbeitsplatz/Naechster Vorgang, Anzeige
„x von y Auftraegen · Summe Stk.“, Knopf „Filter zuruecksetzen“; Filter bleiben nach dem Speichern einer Planzahl erhalten.
- Fabios `apply_patch.js` zuerst `--check` gegen eine Kopie, dann auf `wwwroot/shopfloor`: alle 5 Stellen genau 1x, `node --check` ok,
  `.bak` entfernt. Cache-Version `index.html` `f974bfb4` -> `6ad4413a`.
- Release-Worktree auf `e3248a4`: **1'759/1'759** Tests gruen. Einkauf-Delta lief nicht (`-wal` 460 KB), Wochensicherung 16.11. aktuell,
  Monitor offen. Deploy 12:51 mit dem Werkzeug, Commit `e3248a4`, ohne Alarm; produktive `app.js` bitgleich mit dem Repo.
- *Ueberholt 13:10:* **Im Board gesehen** (Windows-Chrome, Ingos Anmeldung): `app.js?v=6ad4413a`, keine Skriptfehler, TX (215) offen, Nicht zugeordnete (147) zu; Suche 1278981 -> „1 von 215 · 20 Stk.“, Disponent EL1 -> 37 von 215 / 1791 Stk., Zuruecksetzen -> 215; nichts gespeichert. Urspruenglich: Oberflaeche nicht gesehen (Anmeldung). Fabio schaut es
  im Board an. Zum FPY kommt von Fabio eine eigene Nachricht (SAP-Rueckmeldungen kennen nur Endausschuss, Quote >99 % statt ~87 %).
- **Hinweis Finance Stufe 2** (Zweig `finance-mapping-2011`, wartet auf Deploy): vor deren Deploy `e3248a4` mergen, sonst faellt Patch 10
  produktiv wieder heraus. *(Erledigt: Finance Stufe 2 deployed 20.11. 13:23 mit `e3248a4`; am 25.11. geprueft, dass die Deploys bis
  `8b79cb7` den Patch enthalten.)*

## 28. Paket Fabio 24.11. (`Shopfloor_Paket_Ingo_2026-11-24.zip`): Welle 1 deployed (Stand 2026-11-25 06:50)

Einzelheiten, Messwerte und Antwortentwurf: `docs/shopfloor_paket_2026-11-24/Antwort_Fabio_2026-11-25.md`. Auftrag Ingo 25.11.
(„bittte paket bearbeiten“, „mach alles was noetig ist“, SAP T76 und P76 offen).

- **Patch 10 im Paket = produktiv seit 20.11.** (alle fuenf Stellen genau einmal in der produktiven `app.js`), nichts zu tun.
- **Gebaut und deployed 2026-11-25 06:45** (Funktionscommit `d8e74d2`, Zweig `shopfloor-paket-2411` ab Produktivstand `8b79cb7`):
  Modul „Kommunikationstool Einkauf ↔ Produktion“ entfernt (Konfiguration, Agenda 10.1, Mailregel, Knopf auf der ZD05-Seite), Feld
  Logistik „Offene K-Auf“ entfernt (97 statt 99 SAP-Felder auf der Schnittstellen-Seite), A/B/C-Aufteilung bei Code 2 entfernt (Spalte
  Klasse und ABC-Liste bleiben). Gespeicherte Daten bleiben in `shopfloor.db`.
- **Materialverfuegbarkeit je KW** (ZD05-Seite, „Kennzahlen pro KW“): Zaehler = hoechster Tageswert Code 2 im Horizont Mo bis Sa
  (aus `zd05_days.kpi.code2`, Tage mit Excel-Kennzahl ohne `code2` zaehlen nicht), Nenner = Eingabefeld „Materialien bezogen (201/261)“
  (`zd05_week.nenner`), Materialverfuegbarkeit = 1 − Zaehler ÷ Nenner in %, Zeile „Durchschnitt YTD“. Ohne Nenner bleibt der alte
  Handwert `mat_verf`. **Horizont** (`ShopfloorZd05.AddWorkdays`) jetzt nach Fabrikkalender CH statt Mo bis Fr.
- **Radar Verzug Einkauf und GFS (YTD)** (`ShopfloorRadar`, `GET api/radar?day=`, ZD05-Seite unten): Prod. Menge YTD = Summe
  `daily.prod` 01.01. bis Vortag (Marcos Werte 29.10. = Excel-Zeile 28.10.), Verzug = Summe `menge_rs` der RS-Zeilen mit Eintrag im Jahr
  bis Stichtag und „Einkauf“ bzw. „GFS DE“ in `verursacher`, beide Ursachen im Total einmal.
- Tests: Release-Worktree **1'876/1'876**; Deploy mit dem Werkzeug, Commit-Zeile `d8e74d2`, bitgleich, Alarm nur `-wal`/`-shm`
  (wieder da) und Checkpoint der Haupt-DB (Groesse gleich). Im Arbeits-Chrome gesehen: `app.js?v=5524f3d9`, kein Knopf Kommunikation,
  KW-Tabelle mit den neuen Spalten, Radar SEH 669'248 / 0 / 1'300 / 0,19 %, TR5 176'379 / 534 / 166 / 0,40 %, TX 285'469 / 3'653 / 974 /
  1,62 %, DW 163'401 / 1'909 / 0 / 1,17 %, Total 0,66 %. Nichts gespeichert.
- **Grenzen, Fabio mitzuteilen:** RS-Listen im Board noch vom Import 05.10. (Radar erst nach dem naechsten Excel-Import aktuell);
  TX-Tagesmengen fehlen seit Oktober (MES), TX Prod. YTD deshalb rund 6,5 % zu tief; Code 2 im Board KW 47 hoechstens 1 statt Marcos 4
  (Codes im Board nicht gepflegt); Positionen ohne Unterdeckungsdatum zaehlen als im Horizont (Bestaetigung Fabio).
- **P76-Pruefungen Punkt 8 erledigt (25.11. 07:08 bis 07:21, sap-t76, nur gelesen):** TX Board-Vorschau = ZC22 `/P00 TX` im selben Moment
  (1'292 / 53'461, alle Fenster); gegen den Stichtag 04:02 nur Zeitversatz (22 neue Planauftraege 456 Stk., 2527510 59 -> 56). Ohne
  „Mit Vorgangsdaten“ greift `M*` in ZC22 nicht (TX +26 Auftraege / +1'049 Stk.). Naechster Vorgang 1279556 bis 1279559 Board = ZC22 =
  MD04 (0001 / DSP00), 1278404 seit 24.11. endgeliefert. `saptasks/shopfloor_sap/P76_PRUEFUNG_PAKET2411_2026-11-25.md`. Plan Welle 2:
  `saptasks/shopfloor_sap/PLAN_WELLE2_2026-11-25.md` (wartet auf Freigabe Ingo und Fabios Entscheide E1 bis E3). *Ueberholt damit im
  folgenden Punkt: „P76-Pruefungen Punkt 8“ als offen.*
- **Offen (Welle 2):** Nenner aus SAP (MATDOC 201/261, Werk 1100, Mo bis Sa, verschiedene MATNR; Fabio in P76: KW 47 = 1'525) und
  VF/WE-Spalten (Punkt 7) in einem T76-Plan und einem Transport; P76-Pruefungen Punkt 8 (aktueller Stichtag gegen ZC22 `/P00 TX`,
  Naechster Vorgang gegen MD04; TX +765 vom 17.11. auftragsgenau nicht mehr pruefbar, Auftragsliste erst ab 20.11.); Meeting-Modus nur
  Vorschlag (Punkt 6).

### 28.9 Antwort Fabio 25.11. 11:54 (nur aufgenommen, nichts gebaut)

Mail „AW: Shopfloor: Patch 10 Forecast, FPY, Rueckmeldungen Teamleiter und Einkauf“, Antwort auf Ingos Mail von 08:07.

| Punkt | Antwort Fabio | Folge |
| --- | --- | --- |
| 4 Horizont | heute + 3 Arbeitstage nach Fabrikkalender CH bestaetigt; Position ohne Unterdeckungsdatum zaehlt als im Horizont: bestaetigt | nichts zu tun |
| 4 Zaehler | Fabio klaert mit Marco Widmer, dass der Einkauf die Codes ab sofort im Board setzt | wartet auf Fabio |
| 5 GFS TR5/TX | Fabio schaut die Abweichung mit Marco an, zuerst RS-TR5-26-206 | wartet auf Fabio |
| 5 Rueckstandslisten | **Platzhalter nicht ausgefuellt** („[Ich schicke dir den aktuellen Excel-Export bis … / Bitte importiere die aktuelle Version aus …]“) | Rueckfrage noetig |
| 5 TX-Tagesmengen | kommen mit dem MES-Zugang, Fabio fragt bei Marco Di Menco nach | wartet |
| 6 Meeting-Modus | **freigegeben wie vorgeschlagen:** gelb ab 10 % unter Tagesziel, rot ab 20 % darunter, Hinweis ab 20 % darueber; drei Arbeitstage in Folge unter Ziel hervorheben; Code 2 und Rueckstaende immer sichtbar und zuerst; Schwellen in der Konfiguration | bauen (noch nicht begonnen) |
| 6 SEH | **Platzhalter nicht ausgefuellt** („[vorerst ausnehmen / festes Tagesziel von … Stk.]“) | Rueckfrage noetig; bis dahin SEH ausnehmen waere die vorsichtige Wahl |
| 7 E1 | letzte bestaetigte Einteilung | `saptasks/shopfloor_sap/PLAN_WELLE2_2026-11-25.md` 10 |
| 7 E2 | nur Eigenfertigung, ohne Beschaffungsart F | ebenda |
| 7 E3 | SAP-Nenner ist Standard, von Hand ueberschreibbar, Kennzeichen im Board | ebenda; Board braucht ein Kennzeichen je Woche |
| 8 Pruefungen | fuer Fabio geklaert (Zeitversatz); Hinweis ZC22 „Mit Vorgangsdaten“ gibt er an die Disponenten | erledigt |

Offen bei Ingo: Freigabe Plan Welle 2 samt E4 (Nachtrag 1b), Rueckfrage an Fabio zu den zwei Platzhaltern. *Ueberholt am
2026-11-26: Fabio hat beide Platzhalter in der Mail vom 26.11. 10:29 ausgefuellt, Ingo hat Welle 2 freigegeben (E4: Nachtrag 1b als
erster Schritt), siehe 28.10.*

### 28.10 Mail Fabio 26.11. 10:29: Punkte 9 bis 11, Nachtraege 5 und 6; Board-Teil deployed (Stand 2026-11-26)

Mail „AW: Shopfloor: Patch 10 Forecast, FPY, Rueckmeldungen Teamleiter und Einkauf“. Fabio nennt Anhaenge (P76-Protokoll und
Rohdaten zu Punkt 9, `Verzeichnis_Vorschlag.csv`); in der Mail ist nur ein Bild angehaengt, die Dateien fehlen. Entscheide Ingo
26.11. (Fragekatalog): SAP direkt in T76 bauen; Mailversand bauen mit Schalter aus; Ereignisse je Liste einstellbar, Werte legt
Fabio fest; Board-Teil nach gruenen Tests deployen.

| Punkt | Inhalt Fabio | Umsetzung |
| --- | --- | --- |
| 5 Nachtrag | Rueckstandslisten aus `PPA-Shop-Floor-File-2026_Version 1.04.xlsx` (OneDrive Daniel Tobler) importieren | **offen:** die Datei muss als xlsx vorliegen (Import ueber „Excel einlesen“ mit Vorschau, Server sichert vorher); ueber die M365-Werkzeuge kommt nur Text. Download im Arbeits-Chrome (Wahl Ingo 26.11.) scheiterte: „keine Zugangsberechtigung“ fuer Ingos Konto auf Daniels OneDrive; Fabio um Freigabe oder Datei gebeten (Antwortentwurf). Fabios Kopie vom 17.11. 15:42 (`Version 1.04 (2).xlsx` im Zip vom 19.11. in Downloads) ist nie eingelesen worden; Entscheid Ingo 26.11.: nicht als Zwischenstand einlesen, auf die aktuelle Datei warten. *Erledigt 2026-11-26 13:05:* Fabio schickte die Datei (Downloads, 11.9 MB, Zugriff gegeben); Vorschau per `POST api/import/excel?apply=0` (Chrome-Upload geht nur bis 10 MB), nach OK Ingo uebernommen: TR5 +27/2 geaendert, TX +35/48 (43 Status), DW +20/8, SEH unveraendert, nichts geloescht; Tagesziele +102 Tage (TR5 bis 26.11., TX bis 27.11., DW bis 04.12.); 161 Widersprueche; Sicherung vorher `shopfloor\backups\shopfloor-vor-excel-import-20261126-130513.db`. Danach Radar Stand 13:05 (TR5 0,40 % -> 2,69 %, TX 1,57 %, DW 1,16 %, Total 0,96 %) und Meeting-Modus TR5/DW wieder bewertet (beide im Ziel) |
| 6 Nachtrag | SEH vorerst ausnehmen | `meeting_modus.ausnehmen = ["seh"]` |
| 6 | Meeting-Modus nur Abweichungen (25.11. freigegeben) | **gebaut** (unten) |
| 9 | TVAV/Angebote: SAP-Felder nach Kundenauftrag/Position (VBAP-MATNR, MARA-ZZTYP, VBAP-KWMENG, letzte bestaetigte VBEP-EDATU; bei SOBKZ E alle FA/PA, mehrere je Feld, bei jedem Lauf neu) | SAP-Teil zusammen mit Welle 2 in **einem** T76-Auftrag (Agent sap-t76, Set `ShopKdTerminSet` mit Basis VBAP, `Beskz`/`Elikz`/`Dnrel` als Felder statt hart gefiltert); Board-Seite folgt nach dem P76-Import. *Erledigt 2026-11-26 ~12:00:* gebaut und getestet in T76/100, Auftrag **`T76K912954`** (Aufgabe `T76K912955`, Status D, nicht freigegeben) mit `ZSTR_SHOP_MATBEZ`, `ZSTR_SHOP_KDTERM`, MPC `DEFINE` (+219 Zeilen), DPC `GET_ENTITYSET` (+331), keine Zeile geaendert; von der Hauptsitzung per RFC nachgeprueft (Quelltext T76 = Ablage, nur Zugaenge, E071 vier Objekte). Nenner KW 11 = 1'559 wie erwartet, 409313 und vier weitere Auftraege wie erwartet, 20 Positionen gegen Offline-Rechnung 0 Abweichungen. Schnittstelle und eigene Entscheide des Agenten: `saptasks/shopfloor_sap/PLAN_WELLE2_2026-11-25.md` 11.8/11.9 |
| 10 | „TV MTS“ und „Verzug MTS“ entfernen | `tv_mts` entfernt, `tv_total` ohne MTS; `verzug_mts` war schon seit Fabios Config-Patch 04 vom 16.10. weg (Abschnitt 14, `apply_config.js`). Gespeicherte Werte bleiben in `shopfloor.db` |
| 11 | Mailversand einrichten, Absender z. B. shopfloor@trafag.com; Fragen: Ereignisse, Listen | **gebaut, Schalter aus**; Mail an ICT (Absender, Versandweg, Verteiler, Menge) von Ingo; Ereignisse legt Fabio fest |

**Gebaut** (Funktionscommit `6ef88af`, Zweig `shopfloor-paket-2611` ab Produktivstand `c297e69`, Worktree `C:\TMP\Ai_sf2611`):

- **Meeting-Modus** (`ShopfloorMeeting.cs`, `GET api/meeting?day=`): bewertet `prod` gegen `ziel` des letzten Tages **vor** dem Stichtag mit
  beiden Werten (Stand Vortag wie der Radar, der laufende Tag ist morgens unvollstaendig). gelb ab −10 %, rot ab −20 %, Hinweis ab +20 %
  (Grenzen zaehlen mit, auf 0,1 % gerundet); Serie = Tage mit Werten in Folge unter Ziel (Wochenende ohne Werte wird uebersprungen),
  hervorgehoben ab 3. Fehlt Menge oder Ziel oder ist der letzte Wert aelter als 4 Kalendertage, gibt es **keine** Bewertung (TX ohne
  MES-Mengen ist damit nie dauerhaft rot). Alles in `shopfloor_config.json` `meeting_modus` (Schwellen, `abteilungen`, `ausnehmen`,
  `zuerst`). Im Board: Pills im Ablauf auf der Startseite; waehrend des Meetings Kasten auf der Abteilungsseite, Tagesmenge am
  Bewertungstag farbig, Gruppe „Tagesleistung“ im Ziel grau und eingeklappt (Klick klappt auf); Ablauf mit ZD05 und den vier
  Rueckstandslisten zuerst (`zuerst`, leer = alte Reihenfolge).
- **Mailversand** (`ShopfloorMailSender.cs`, appsettings `Shopfloor:Mail`): SMTP, **Modus „aus“**. Versendet erst, wenn `Modus = smtp`,
  `Host`, `Absender` und `SendenAb` gesetzt sind. Nur Mails ab `SendenAb`; aeltere „wartend“-Mails (Protokoll seit Oktober) werden beim
  ersten Lauf auf „nicht gesendet“ gesetzt und **nie nachversandt**. Versand ausserhalb der DB-Schreibsperre, `MaxVersuche` 3, „Erneut“
  setzt die Zeit neu. Passwort nie ins Repository (Umgebungsvariable `Shopfloor__Mail__Passwort`). Seite „Personen & Mail“ nennt, was
  fehlt. `Shopfloor:BaseUrl` ist leer; fuer den „Oeffnen“-Knopf in den Mails beim Einschalten setzen. Microsoft Graph ist nicht gebaut *(ueberholt 01.12. 13:12: gebaut, Modus `graph`, Nachtrag am Dateiende)*.
- **Ereignisse je Liste** (`notify_rules.<liste>.ereignisse`): `neu`, `zust`, `done`, `status` (Statuswechsel, nicht abgeschlossen),
  `termin` (Termin geaendert); ohne Eintrag wie bisher `neu`, `zust`, `done`.
- Tests neu: `ShopfloorPaket2611Tests` (Grenzen, Vortag, Serie, SEH, alte Werte, Konfiguration, TV MTS), `ShopfloorMailVersandTests`
  (aus, kein Nachversand, Fehler/Wiederholung, Erneut, Status ohne Passwort, Ereignisse); Suite **1'909/1'909** im Worktree und im
  Release-Worktree.
- **Deployed 2026-11-26 10:59** mit dem Werkzeug (Commit-Zeile `6ef88af`, bitgleich, Alarm nur `-wal`/`-shm` und Checkpoint). Im
  Arbeits-Chrome gesehen: Ablauf mit ZD05 und Rueckstandslisten zuerst; Moderationsmodus (nur im Browser gestartet und beendet) auf TX
  mit Kasten „Tagesleistung 25.11.: 1'267 von 1'200 Stk. (+5,6 %) · im Ziel“ und eingeklappter Gruppe; `api/mail` Modus „aus“, eine
  wartende Mail (Fabios Testmail 26.11. 09:27, bleibt beim Einschalten Protokoll). Nichts gespeichert.
- **Welle 2 / Punkt 9 im Board** (Funktionscommit `a2f7c97`, gleicher Zweig, Entscheid Ingo „jetzt bauen, Schalter aus“; Agent-Entscheide
  „letzte Einteilung = spaetestes EDATU“ und „Bmeng = Summe, BmengLetzte dazu“ von Ingo bestaetigt): `ShopfloorSapKdTermin`;
  **TVAV/Angebote** schlagen im Formular nach Kundenauftrag und Position nach (`GET api/sap/kdtermin`, Zustaende aus / SAP-Fehler / nicht
  gefunden getrennt, nur „nicht gefunden“ zeigt einen Hinweis). TVAV: VkNr, Typencode, Auftragsmenge, bestaetigter Termin, SOBKZ; bei SOBKZ E
  Fertigungs- und Planauftraege (mehrere, kommagetrennt) und im SAP-Lauf jedes Mal neu, sonst Handeingabe. **Angebote**: VkNr, Typencode und
  Menge sind dort Handfelder des Verkaufs und werden nur gefuellt, wenn sie leer sind (Frage an Fabio); neue Felder termin_sap, fa, pl_auf,
  sobkz. **Rueckstandslisten**: neue Felder ohne Excel-Spalte (Gruppe „Termine SAP (VF/WE)“: Wunschtermin, bestaetigte Bereitstellung,
  bestaetigter Liefertermin, Plan-/Fertigungsauftraege mit Endtermin und Verfuegbarkeit), damit der Excel-Import sie nicht ueberschreibt.
  Abgleich im SAP-Lauf ueber den Push-Weg (Quelle SAP, keine Mail), nur offene Eintraege und nur Aenderungen; eine Position ohne Treffer im
  Werksmodus bleibt unangetastet. **Nenner**: `nenner_sap` je abgeschlossener KW des Jahres (die letzte immer neu), Handwert geht vor und
  ist mit „Hand“ gekennzeichnet, ein Handwert gleich dem SAP-Wert faellt weg; Vorschau `GET api/sap/nenner?tag=`. Planauftraege mit BESKZ
  aus `Shopfloor:PaBeskzAusschluss` (Standard F, E2) fallen weg. Schalter `SapKdTerminEnabled`, `SapNennerEnabled` **aus** bis
  `T76K912954` in P76 ist. Tests 1'925/1'925 (Worktree und Release-Worktree).
- **Stand 2026-11-26 13:35 (nach dem P76-Import):**
  - **`T76K912954` in P76 importiert** (Ingo, ~13:20). Die Vorschau `GET api/sap/nenner?tag=2026-11-16` (KW 47) lieferte danach **404**
    (`ShopMatBezugSet` nicht gefunden): Gateway-Caches in P76 noch nicht geleert. Naechster Schritt Ingo: `/IWBEP/CACHE_CLEANUP`, dann
    `/IWFND/CACHE_CLEANUP` (`ZPOWERBI_EINKAUF_MDL`), bei 404 die Runde wiederholen. Danach Vorschau KW 47 (Erwartung 1'525), dann
    `SapKdTerminEnabled`/`SapNennerEnabled` einschalten (Deploy) und Abnahme 419371/10 bzw. 419908/10 gegen MD04.
  - **Zugriff Daniels OneDrive:** Fabio hat nur die **Datei** geteilt (13:02), nicht den Ordner; die OneDrive-Wurzel zeigt unter „Geteilt“
    nur diese Datei. Fuers Einlesen reicht das. Die Datei wurde nach dem Import von 13:05 erneut geaendert (Susanne Krieg, ~13:20); ein
    weiterer Import geht wie gehabt (Vorschau, dann OK).
  - *Nachtrag 13:45: Fabio hat die Anhaenge nachgeliefert, `Downloads\Shopfloor_Paket_Ingo_2026-11-26 (1).zip` (13:24; LIESMICH, Mailtext,
    `Verzeichnis_Vorschlag.csv` mit 16 Eintraegen, davon 4 belegt / 5 Vorschlag / 4 „offen – Fabio“, `tvav_sap\Pruefung_TVAV_Angebote_SAP_2026-11-25.md`
    und SE16N-Rohexporte VBAK/VBAP/VBEP/AFPO/PLAF/AUFK/MARA/MARC). Nicht im Repo (Kunden- und Personendaten). Seine belegte Feldzuordnung
    (VBAP-MATNR, MARA-ZZTYP, VBAP-KWMENG + VRKME, VBEP-EDATU mit BMENG > 0, AFPO bzw. PLAF ueber KDAUF/KDPOS, VBAP-SOBKZ = E) deckt sich mit
    `ShopKdTerminSet`. Er fand in VBEP 419700–420100 keine Position mit mehr als einer bestaetigten Einteilung; FA-Status (JEST) hat er nicht
    geprueft. **Erwartung fuer die P76-Abnahme (Stand P76 25.11.):** 419908/10: MATNR 50436, KWMENG 90 ST, SOBKZ E, EDATU 06.01.2027 (MBDAT
    04.01.2027), BMENG 90, FA 1281397 (30, Ende 04.12.2026), PA 2539374 (30, Ende 10.12.2026) und 2539375 (30, Ende 16.12.2026); 419908/20:
    MATNR 48804, 10 ST, PA 2539372 (10, Ende 04.12.2026), kein FA. Bis zur Abnahme koennen PA zu FA umgesetzt sein, dann gegen MD04 desselben
    Moments vergleichen.* Damit ueberholt:
  - **Fabios Anhaenge** (P76-Protokoll mit Rohdaten zu Punkt 9, `Verzeichnis_Vorschlag.csv`) sind **nie angekommen**: Mails von Fabio seit
    25.11. ohne Anhang (letzter Anhang Paket 24.11. 17:18), Volltextsuche „Verzeichnis_Vorschlag“/„419908“ nur im Mailtext, Teams seit
    25.11. ohne Anhang, Downloads und Zip-Pakete ohne Treffer. Nicht blockierend: Abnahme Punkt 9 macht die Hauptsitzung selbst gegen MD04,
    die Adressen traegt Fabio selbst ein.
  - **Mailversand / ICT:** laut Teams-Chat Ingo–Fabio hat Fabio die Absenderadresse schon bei Alex (ICT) angefragt. Offen bleibt der
    Versandweg (SMTP-Relay oder Exchange Online), den Ingo bei Bedarf mit dem ICT-Mailtext im Chat klaert.
  - Ampel im Chat (3 rot: FPY/MES-Zugang, TX-Tagesmengen, Anhaenge; 5 gelb: Punkte 7, 9, 4, GFS-Abweichung, 11; 6 gruen).
- **Befund 26.11. (produktiv, `api/meeting`):** TR5 und DW haben seit dem 21.11. kein Tagesziel im Board (letzter Tag mit Menge und
  Ziel 20.11.), deshalb dort keine Bewertung. Die Ziele kamen bisher aus dem Excel-Import; laut Fabio (17.11.) gelten sie bis zum
  Go-live aus dem Excel. Abhilfe: Import V1.04 oder Ziel im Board eintragen. Ob das Board ein fehlendes Ziel vom letzten erfassten Tag
  uebernehmen soll, ist eine Frage an Fabio (heute nicht gebaut, damit kein Wert ohne Beleg rot wird). *Ueberholt 2026-11-26 13:05: mit dem
  Import V1.04 haben TR5 und DW wieder Tagesziele (bis 26.11. bzw. 04.12.), der Meeting-Modus bewertet beide; die Frage stellt sich erst wieder,
  wenn das Excel nach dem Go-live nicht mehr eingelesen wird.*

## 29. ZD05 Punkt 12: Disponenten 001–006, Fertigungsauftrag als Zugang (deployed 2026-11-27 15:47, `76615393`)

Entscheid Fabio/Marco 27.11. (Paket `Shopfloor_Paket_Ingo_2026-11-27.zip`, Plan `docs/shopfloor_paket_2026-11-27/PLAN.md` Punkt 12).
- **SAP:** `ShopZd05Set` ohne Bestell-Pruefung, offener Fertigungsauftrag als Zugang, `T76K912964`, von Ingo freigegeben 14:38 und in
  P76 importiert 14:47 (RC 0; `saptasks/shopfloor_sap/NOTES.md` 12).
- **Board (Zweig `shopfloor-paket-2611`, `76615393` ab Produktivstand `a2f7c97`):** `Shopfloor:Zd05Dispo` 001–006 (appsettings und
  Codevorgabe). `ShopfloorSapSync.ReadZd05Async` liest je Disponent, ueberspringt leere und doppelte (die Konfigurationsbindung kann
  Listen an die Codevorgabe anhaengen), sammelt Fehler je Disponent. Bei einem Fehler wird ZD05 **gar nicht** geschrieben (der Import
  ersetzt den Tag und wuerde fehlende Positionen als erledigt zaehlen), der Rest des Abgleichs (Forecast, Mengen, Verkauf, Verzug, CO-PA,
  Vorrat) laeuft weiter; `api/sap/status` zeigt dann `zd05_fehler`. Vorher brach ein Fehler den ganzen Lauf ab.
- Tests: drei neue in `ShopfloorSapSyncTests` (Fehler je Disponent, Abbruch bleibt Abbruch, Disponenten in Optionen und appsettings),
  Suite 1'928/1'928 im Worktree und im Release-Worktree.
- Deploy 15:47 mit dem Werkzeug: „Kein Einkauf-Lauf“, keine Sicherung (App-Sicherung 25.11.), „Commit 76615393“, bitgleich, zehn Routen
  200; Alarm nur `-wal`/`-shm` und Checkpoint der Haupt-DB (Groesse gleich), beide 15:47:39 wieder da. Server-`appsettings.json` hat
  001–006, keine `appsettings.Production.json`.
- Wirknachweis produktiv: Startlauf nach dem Deploy 15:48 (Nachholung des 12:45-Slots), `api/sap/status` ok, keine `zd05_fehler`, 25 ZD05-Positionen (26.11.: 25), 5 neu, 5 erledigt. Von Marcos neun fehlenden Positionen (Punkt 12) jetzt da: H90313 (Disponent 004), B66364, D64231, D65038, QE11155. Weiter nicht da: E11229 (002), B66360 und C24254 (Eigenfertigung; in T76 durch die FA-Regel draussen, in P76 nicht einzeln geprueft), C37815 (Uhrzeit). Neu erledigt: E11155 (laut Fabio richtig), C17525, C33181, C35538, E17029 (Ursache nicht geprueft, moeglich FA-Regel). Gateway-Zaehlung je Disponent nicht moeglich (Chrome erreicht travp762:8000 seit dem VPN-Abbruch nicht).
- Folgen: mehr Disponenten und FA-Regel aendern die ZD05-Reihe ab 27.11. (Bruch fuer die Code-2-Reihe, Punkt 19). Laufzeit je Abgleich
  laenger (sechs statt zwei Aufrufe). Mail an Fabio/Marco zu Punkt 12 steht im Chat, nicht gesendet.

## 30. Mail Fabio 27.11. 11:36, Punkte 14 bis 20 (Stand 2026-11-30 14:12, alle deployed)

Anlass: Teams Fabio 30.11. mittags: „Die Pakete vom Freitag sind nicht drauf“. Richtig: Am 27.11. war nur Punkt 12 gebaut, 14 bis 20 standen
nur im Plan `docs/shopfloor_paket_2026-11-27/PLAN.md`. Fabio schickte die Mail 30.11. 13:18 erneut mit einem groesseren Anhang (8'444 statt
4'653 Bytes), der ueber die Mail-Schnittstelle nicht herunterladbar ist; **Stand 14:00 nicht gelesen**, gebaut wurde nach dem Mailtext. Auftrag
Ingo 30.11. „ja mache alles“. Zweig `shopfloor-paket-2611` (Worktree `C:/TMP/Ai_sf2611`), Tests `ShopfloorPaket2711Tests`.

- **Punkt 16 Ablauf (deployed 13:35, `2016d4a0`):** `meeting_modus.zuerst` leer (Schluessel bleibt, sonst Server-Standard). Agenda-Punkte mit
  `"ablauf": false` (Highlights, Zustaendigkeiten, EA, alle Unterseiten 3.1–7.5) bleiben in Navigation und Startseite (heller), werden mit
  „Shop-Floor starten“ uebersprungen. Ablauf: Pendenzen, SEH, TR5, TX, DW, PPD, Logistik, Unterhalt, Einkauf ZD05, Verkauf.
- **Punkt 20 Radar (deployed 13:35):** neuer Konfigurationsblock `ziele` (`radar_verzug_pct` 0,6, `materialverfuegbarkeit_pct` 99,6),
  `ShopfloorZiele.cs`. `api/radar` liefert `ziel_pct` und je Zeile `im_ziel` (unter 0,6 gruen, ab 0,6 rot, ohne Produktion leer). Ueberschrift
  „Ziel < 0,6 %“, Zelle % eingefaerbt.
- **Punkt 14 Go-for-it (deployed 13:35):** Der Monatswert bleibt EIN Eintrag (juengster Tag mit `goforit` im Berichtsmonat; nicht auf alle
  Tage kopiert). Die Tabelle «Kennzahlen» zeigt ihn an jedem Tag, auch Wochenende und kuenftige Tage; eine Eingabe in einem Tag oder oben
  ueberschreibt den Monatswert. Berichtsmonat wie seit 14.10.: Tag D gehoert zum Monat von D-1 (der 1. zum Vormonat). Produktiv stehen
  Go-for-it-Werte schon auf vielen Tagen (von Hand, `fpa`), es gilt der juengste. **Status Bereich:** auf allen acht Tagesseiten gleich
  (Test); neu wird die Tabelle nach dem Speichern oben sofort nachgefuehrt und die Statuskarte nach einer Aenderung in der Tabelle.
- **Punkt 19 Materialverfuegbarkeit (deployed 13:46, `3e899154`):** `api/zd05/history` liefert `mv_ziel`, je KW `mv_im_ziel` (berechnet,
  sonst frueherer Handwert), `mv_ytd.im_ziel` und `mv_kachel`: laufende KW nur mit SAP-Nenner der laufenden KW, sonst Vorwoche mit
  Kennzeichnung (heute immer Vorwoche, `SapNennerEnabled` aus, SAP-Nenner nur fuer abgeschlossene KW). Gruen ab 99,6 % einschliesslich.
  ZD05-Seite: Kachel mit Wert, Vorwoche, YTD und Verlauf (12 KW, Ziellinie), Grafik „Materialverfuegbarkeit pro KW“ statt Kennzahl pro Tag,
  Farben in „Kennzahlen pro KW“ und YTD. Startseite: Pill und Seitenkarte Materialverfuegbarkeit. Die Bewertungskennzahl wird weiter
  gerechnet und gespeichert, aber nirgends im Board angezeigt. Produktiv 30.11.: KW 48 99,62 % (Vorwoche, gruen), YTD 99,68 % gruen.
- **Punkt 15 Aenderungen (deployed 13:46):** `GET api/history/all` (`ShopfloorAenderungen.cs`, Zeitraum Vorgabe seit gestern, Seite,
  Benutzer, Quelle, `limit` bis 500, `offset`; Index `history(ts)`). Seite `#/aenderungen` (Menue links, Knopf auf jeder Tagesseite), eine
  Zeile je Feld mit Link, geloeschte Eintraege rot. Neu im Verlauf: KW-Werte der ZD05 (`zd05_week`). Nicht im Verlauf: ZD05-Import und ABC.
- Tests 1'937 (A) und 1'947 (B) im Release-Worktree. Seiten mit dem ausgelieferten `app.js` und Produktivdaten in Node durchgespielt
  (nur GET), ohne Fehler; **im Browser noch nicht angesehen**.
- *Ueberholt 14:12:* „Offen: 17 und 18 (Welle C)“.
- **Punkt 17 Freitag: Gaeste (deployed 14:09, `c15ce9d4`):** neues Listenmodul `gaeste` (Felder gast, info, datum, eintrag; `lists.gaeste`
  GFS, TRCZ, IT, Masterdata) mit eigener Seite `#/m/gaeste`: je Gast eine feste Zeile, gespeichert beim Verlassen des Feldes, Datum und
  „Eintrag durch“ werden gesetzt, wenn leer oder aelter; Info wird ueberschrieben, der Verlauf behaelt sie. Knopf „Pendenz anlegen“ mit
  Abteilung = Gast. Agenda „12. Freitag: Gaeste“ mit `friday: true` am Schluss nach dem Verkauf. `lists.abteilung` um GFS, TRCZ und
  Masterdata ergaenzt (IT war da). **Offen bei Fabio:** ob TRCZ dasselbe ist wie das bestehende „CZ“.
- **Punkt 18 Pendenz aus Status (deployed 14:09):** Pendenzen: „Massnahme“ heisst „Sofortmassnahme (kurzfristig)“ (Schluessel und
  Excel-Spalte I bleiben), neu `massnahme_lang` „Nachhaltige Loesung (langfristig)“ und `status_ref` (Seite, aus deren Status die Pendenz
  entstand). Verantwortlicher und Zieltermin mit `required_new`: Pflicht nur beim Anlegen im Board (Import, Push und alte Eintraege
  bleiben moeglich). Konfiguration `status_pendenz`: Ausloeser orange/rot, Zuordnung Seite -> Abteilungswerte (seh: SEH, Sensoren; tx:
  TX, TX-Linie; tr5, dw, ppd, logistik, unterhalt, verkauf je ihr Name; zd05: Einkauf). Ampel orange/rot gespeichert (Karte oder Tabelle,
  heute) -> gibt es keine offene Pendenz mit `status_ref` dieser Seite, oeffnet sich „Pendenz anlegen“ mit der Bemerkung als Beschreibung;
  sonst Hinweis „verknuepft“. **Gleiches Thema = offene Pendenz aus dem Status derselben Seite** (Vorgabe, Fabio hatte das offen gelassen).
  Unter dem Status jeder Tagesseite der Kasten „Offene Pendenzen <Abteilung>“ (immer, nicht nur im Meeting), rot bei ueberschrittenem
  Zieltermin oder offener nachhaltiger Loesung. Produktiv 30.11.: DW und TX je eine offene Pendenz (SFP-26-054/055), beide rot.
- **Mail bei ueberschrittenem Zieltermin:** `notify_rules.pendenzen.ereignisse` neu mit `ueberfaellig`; `ShopfloorMail.Ueberfaellig`
  laeuft stuendlich im `ShopfloorMailSender` (auch bei Versand aus), legt je offenem Eintrag und Zieltermin genau eine Mail an die
  Zustaendigen in den Postausgang (`mail_state`); beim ersten Lauf werden schon ueberfaellige nur gemerkt. Versand erst mit Punkt 11
  (SMTP), und wegen `SendenAb` nie nachtraeglich. Zuweisung und Erledigung waren schon eingestellt.
- Kleinkorrekturen: Neuzeichnen nach asynchronem Laden nur auf der eigenen Seite (`onModule`, `onList`), Kachel im Vorwochen-Modus
  ohne doppelten Wert. Handbuch Kapitel 10 nachgefuehrt (Ablauf, Gaeste, Aenderungen, Status/Pendenz, Materialverfuegbarkeit, Radar,
  Go-for-it, Glossar) und Prozessgrafik, mit diesem Deploy live.
- Tests 1'952/1'952 im Release-Worktree. Deploy 14:09 „Commit c15ce9d4“, bitgleich, zehn Routen 200, Alarm nur `-wal`/`-shm` (auch
  `shopfloor.db`), alle wieder da. Seiten mit dem ausgelieferten `app.js` und Produktivdaten in Node durchgespielt
  (`Tools/ShopfloorPruefung/`), ohne Fehler; **im Browser noch nicht angesehen**.
- **Offen:** Mail an Fabio (Text im Chat), Antwort Fabio zu TRCZ/CZ. *(Anhang und Browser erledigt 14:21, siehe unten.)*
- *Nachtrag 30.11. 14:21:* **Anhang der Mail 30.11. 13:18 im Arbeits-Chrome aus Outlook geladen: bytegleich mit dem Paket vom 27.11.**
  (SHA256 gleich, 4'653 Bytes; die 8'444 Bytes in Outlook sind die kodierte Groesse). Gebaut wurde also genau nach Fabios Paket; die
  Aussage oben „groesserer Anhang, nicht gelesen“ ist damit ueberholt. **Board im Arbeits-Chrome angesehen** (Startseite, ZD05 mit
  Kachel, Grafik, KW-Tabelle und Radar, Verkauf mit Go-for-it an allen Tagen, TX mit Kasten offene Pendenzen, Gaeste, Aenderungen):
  alles wie gebaut; nichts gespeichert, keine Ampel geklickt. Fabio testet schon (Status TX 14:13).
- *Nachtrag 30.11. 14:17:* Zieltermin-Mail zaehlte nur erledigt/verfallen/bestellt als abgeschlossen; korrigiert auf alle `closed_status` (storniert, abgesagt), Commit `7e259970` im Zweig, **nicht deployed** (Versand ist aus), geht mit dem naechsten Deploy. Ersten Lauf produktiv geprueft: keine Mail mit Grund `ueberfaellig` im Postausgang.
- **Mailversand Punkt 11 vorbereitet (deployed 14:38, `3120c8ea`, enthaelt `7e259970`):** Mail Alex (ICT) 30.11.: `shopfloor@trafag.com`
  war schon von magnetic-sense belegt, neu **`shopfloor_CH@trafag.com`**, Exchange Online `smtp.office365.com:587` mit Konto und
  Anmeldung, Verteiler und Menge kein Problem. `appsettings.json` `Shopfloor:Mail`: Host, Port 587, Ssl true (STARTTLS), Benutzer und
  Absender `shopfloor_CH@trafag.com`; `Shopfloor:BaseUrl` = `https://trch-webapp-bidashboard.trafagch.local/BiDashboard/shopfloor/` (Knopf
  „Im Shop-Floor oeffnen“ in der Mail, vorher leer). **Modus bleibt „aus“**, `SendenAb` leer; `api/mail` zeigt danach nur noch „Modus“
  und „SendenAb“ als fehlend. Tests 1'952, bitgleich, Alarm nur `-wal`/`-shm` (wieder da). **Naechste Schritte:** Passwort setzt Ingo
  auf dem Server (Umgebungsvariable `Shopfloor__Mail__Passwort` im App-Pool oder `appsettings.Production.json` auf dem Share; nie ins
  Repository, nicht in `web.config`, das der Publish ueberschreibt); dann Modus „smtp“ und `SendenAb` = Einschaltzeit, Testmail ueber
  „Personen & Mail“, danach Fabio. **Risiko:** Der Versand nutzt `System.Net.Mail` mit Benutzer/Passwort (Basic Auth); ist SMTP AUTH
  mit Basic Auth im Tenant abgeschaltet, scheitert die Testmail (z. B. 535 5.7.139), dann braeuchte es Microsoft Graph mit
  App-Registrierung (eigener Umbau). *(Ueberholt 01.12.: Graph mit Zertifikat gebaut und deployed `923bf4dd`, kein Passwort noetig;
  Einschalten mit Modus `graph`, Nachtrag am Dateiende.)*
- **Punkt 13 Radar je Stichtag festhalten (Mail Fabio 27.11. 08:22, deployed 14:47, `d79eac7a`):** Tabelle `radar_stichtag` in
  `shopfloor.db` (ganzer Radar je Stichtag, Zeitpunkt, Benutzer, Art). Am Monatsletzten ab 18 Uhr haelt der Hintergrund (alle 15 Min.
  im `ShopfloorMailSender`) den Stand automatisch fest; fehlt der Vormonat (Server aus), wird er nachgeholt (Art „nachgeholt“), aber
  erst wenn die Reihe schon vor dem Vormonat begonnen hat (der Test fand den Fehler, sonst waere der 31.10. mit heutigen Zahlen
  „nachgeholt“ worden). Knopf „Stand heute festhalten“ ersetzt den Stand von heute, die Automatik ueberschreibt nie. `api/radar` liefert
  `verlauf`; unter dem Radar die Tabelle „Radar je Stichtag (festgehalten)“ mit Live-Zeile und Zielfarben. Tests 1'955, bitgleich,
  Alarm nur `-wal`/`-shm` (wieder da). Verlauf beim Deploy leer; **erster Stand heute 30.11. ab 18 Uhr** (nachpruefen).
- *Berichtigt 14:50:* Uhrzeiten in diesem Abschnitt und in DEPLOYMENT, Koordination, lastchange, Wochen_Todo waren geschaetzt (14:25,
  14:30, 14:45, 14:47, 15:00); jetzt nach Commit- und Deploy-Protokoll (14:21, 14:12, 14:17, 14:38, 14:39).

## 31. Mail Fabio 01.12. (Antworten auf Ingos Fragen vom 30.11.; Stand 2026-12-01 09:04)

Mail von Ingo in den Chat kopiert. Auftrag Ingo 01.12. „mache die tasks die du ohne mein input erledigen kannst“.

- **Frage 1 TRCZ = CZ** (TR steht fuer Trafag): zusammengelegt auf „CZ“ (die Forecast-Daten fuehren CZ). `lists.gaeste` = GFS, CZ, IT,
  Masterdata; „TRCZ“ aus `lists.abteilung` entfernt. Produktiv keine Daten mit TRCZ (Gaeste leer, Pendenzen ohne TRCZ, 09:00 per API).
  Zweig `shopfloor-0112` ab `8334c631`, Commit `450c532b`, Tests 1'955/1'955 (Worktree und Release), **deployed 09:03**, bitgleich,
  Alarm nur `-wal`/`-shm` und Checkpoint (alle wieder da), Cache-Version `66857011` ausgeliefert, `api/config` zeigt die neue Liste.
- **Frage 2 Punkt 18:** Fabio bestaetigt die fuenf Vorgaben aus Abschnitt 30. Nichts zu tun.
- **Frage 3 ZD05:** Fabios Vergleich Board (Import 01.12. 04:01, 25 Positionen) gegen Marcos Liste (27): Codes stimmen; C17525, C33181,
  C35538, E17029, C37815 zu Recht erledigt; C14362 nur noch im Board (Marco hat es heute entfernt). **Es fehlen weiterhin B66360,
  C24254, E11229**; laut Fabio (P76) bei keinem eine offene Bestellung, bei allen offene Fertigungsauftraege. **Ursache bestaetigt**:
  Seit 27.11. zaehlt `ShopZd05Set` einen offenen Fertigungsauftrag als Zugang (`T76K912964`, Wunsch Fabio 27.11.), der Report
  `ZMM_CHECK_UMTERMINIERUNG` zaehlt weder Fertigungs- noch Planauftraege noch Banfen (`saptasks/shopfloor_sap/ZD05_ANALYSE_2026-11-27.md`).
  **Neuer Entscheid Fabio:** Board zeigt die ZD05 1:1 (ersetzt „Fertigungsauftrag als Zugang“ vom 27.11.), Unterdeckung genau wie der
  Report, moeglichst mit derselben Logik; Disponenten 001–006 bleiben; Import kurz vor 06:50 (Marco zieht die ZD05 um etwa 06:50); bauen
  in T76, Fabio vergleicht danach, Ziel null Abweichungen. **Offen bei Ingo:** Weg (a) Set Regel fuer Regel an den Report angleichen
  (Empfehlung, Marcos Report bleibt unberuehrt) oder (b) Report-Logik in einen gemeinsamen Baustein; und eigene ZD05-Zeit 06:45 statt
  den ganzen Abgleich zu verschieben (Vorrat, Tagesziel, Verzug sind Stichtagswerte aus dem Lauf 04:00). Vorbereitung T76 nur lesend:
  `saptasks/shopfloor_sap/T76_LESEN_2026-12-01_KNMT_ZD05.md` (Agent sap-t76, T76 nur per RFC gelesen, 09:19): Report und Set in T76 zeilengleich mit den
  Ablagen; **einzige Auswahl-Abweichung ist der Fertigungsauftrag als Zugang** (Set Z. 545–566, Report zaehlt nur Bestellungen); dazu
  `UP TO 4000 ROWS` beim MARC-Lesen (kann in P76 Positionen abschneiden), Rundung Anteil Plan (DEC 8,0 im Report), MAKT in Anmeldesprache.
  Weg (a) = 32 Zeilen raus plus Zeilengrenze weg; Rueckbau = Ablage `..._2026-11-27_zd05_neu.abap`. In T76 hat C24254 nach Report eine
  Unterdeckung, die das Set wegen zweier Fertigungsauftraege nicht sieht (belegt); B66360/E11229 in T76 nicht nachstellbar (aeltere Kopie).
  Codes/Bemerkungen werden nur vom letzten Vortag uebernommen (`ShopfloorZd05.cs`), Kommentar dort sagt „pro Material“.
- **Radar je Stichtag (Abschnitt 30, Punkt 13):** erster automatischer Stand am 30.11. um 18:03:20 festgehalten (Art „monatsende“,
  Benutzer Shop-Floor, Total 0,95 %), per `api/radar` am 01.12. 09:00 geprueft. Nachpruefung damit erledigt.
- Fragen 4–7 (Werk 1200): `saptasks/tmvfu_werk1200/NOTES.md` Abschnitt 9; Fragen 8–13 (Infosatz-Job): `saptasks/infosatz_70953_job/PLAN_2026-11-30.md` Kopf.

- *Nachtrag 01.12. 11:02 (Mailversand Punkt 11):* Microsoft schaltet SMTP AUTH Basic Ende Dezember 2026 standardmaessig ab; der vorbereitete SMTP-Versand mit Passwort fuer shopfloor_CH@trafag.com soll deshalb auf Microsoft Graph mit Zertifikat umgestellt werden (gemeinsame App mit SoSafe, `docs/SOSAFE_ANALYTICS_2026-12-01.md`). Passwort nicht mehr setzen.

- *Nachtrag 01.12. 13:14 (Mailversand Punkt 11):* Graph-Versand gebaut und deployed (`923bf4dd`, 13:12): `Shopfloor:Mail:Modus` = `graph`
  schickt ueber Microsoft Graph mit Zertifikat statt SMTP mit Passwort (gemeinsamer Abschnitt `GraphMail`, Werte nur auf dem Server).
  Exchange-Freigabe fuer shopfloor_CH@trafag.com laut ICT aktiv. **Modus bleibt `aus`**; zum Einschalten `Modus` = `graph` und
  `SendenAb` setzen (Freigabe Fabio/Ingo). Die Saetze „Microsoft Graph ist nicht gebaut“ (Abschnitt 28) und die SMTP-Passwort-Variante
  sind damit ueberholt. Details `docs/SOSAFE_ANALYTICS_2026-12-01.md` Abschnitt „Graph-Versand deployed“.

- *Nachtrag 01.12. 14:55 (Mailversand Punkt 11, Auftrag Ingo „mailversand testen an mich, testmodus einbauen, im echtmodus soll fabio
  freigeben muessen“):* `c8135677`, deployed 14:53 (bitgleich, Tests 1'989/1'989). `Shopfloor:Mail:Modus` = `test`: alle Mails nur an
  `TestEmpfaenger`, Betreff „[TEST] …“, oben „[TEST] Diese Mail ginge an: …“, Status `test`, hoechstens `TestMaxProTag` (20) je Tag, Weg
  `Weg` (Standard graph). Echt (`graph`/`smtp`) nur mit `FreigabeEcht` (Freigabe Fabio, z. B. „Fabio JJJJ-MM-TT“), sonst meldet
  „Personen & Mail“ „Freigabe Fabio … fehlt“ und es geht nichts hinaus. Server seit 14:54: Modus test, Testempfaenger Ingo, `SendenAb`
  2026-11-26 09:00 (einzige Mail im Postausgang: Fabios Probemail vom 26.11., geht als Test an Ingo). **Zum Einschalten:** Freigabe Fabio
  eintragen, `Modus` = `graph`, `SendenAb` = Einschaltzeit (aeltere wartende Mails verfallen).
- *Nachtrag 01.12. 14:55:* **Testmail aus shopfloor_CH@ ueber Graph angekommen** (14:55, „[TEST] [Shop-Floor] Testmail“ an Ingo, Fabios Probemail
  vom 26.11.; Serverprotokoll „Shopfloor-Mail: 1 gesendet, 0 Fehler“, Postausgang Status `test`). Damit Graph-Weg und Exchange-Freigabe fuer
  shopfloor_CH belegt. Weitere Testmails entstehen bei neuen Ereignissen im Board (hoechstens 20 je Tag an Ingo). Offen: Freigabe Fabio.

- *Nachtrag 01.12. 15:35 (Antwort Fabio Punkt 3, Entscheid Ingo „Weg a, Importzeit 06:45“):* Board liest ZD05 seit `16e8a672` (deployed
  15:27) nur noch um **06:45** (`Shopfloor:Zd05SyncTimes`); die Laeufe 04:00/12:45 lesen alles andere, der Knopf weiter alles. ShopZd05Set
  wird in T76 wie der Report umgebaut (Fertigungsauftrag nicht als Zugang, ohne `UP TO 4000 ROWS`), Agent sap-t76 laeuft; danach Bescheid
  an Fabio zum Vergleich mit Marcos Liste. Infosatz-Job 70953: Plan von Ingo freigegeben, Bau in T76 laeuft (Agent sap-t76).
- *Nachtrag 01.12. 15:46 (ZD05 Weg a, Agent sap-t76, nur T76):* **ShopZd05Set rechnet in T76 wie ZD05**, Transport **`T76K912969`**
  (Aufgabe `T76K912970`, nur DPC-Methode GET_ENTITYSET, nicht freigegeben): Fertigungsauftrag als Zugang entfernt, `UP TO 4000 ROWS`
  gestrichen, Rechenfelder mit den Typen der Report-Tabelle (Rundung wie Report). Test Disponenten 001–006 und A99: **0 Abweichungen**
  (vorher 001: 4 Materialien fehlten; 003: C24254 fehlte, B66360 anderes Datum). Gateway-Aufruf 003: 65 Saetze gleich dem Report, 15 s.
  Notiz `saptasks/shopfloor_sap/ZD05_WIE_REPORT_2026-12-01.md`, Ablagen vorher/nachher, Pruefreport `Z_KOI_ZD05_VGL` ($TMP). **Offen Ingo:**
  Transport freigeben und nach P76 importieren, Kurztextsprache (Board ruft ZD05 ohne sap-language; Vorschlag `sap-language=DE` im Board),
  Pruefreport behalten oder loeschen; danach Bescheid an Fabio.
- *Nachtrag 02.12. 06:44:* **`T76K912969` laut Ingo nach P76 importiert** (vor 06:43; von Claude in P76 nicht nachgeprueft, keine Lesefreigabe).
  Der erste ZD05-Import nach neuer Logik ist der Lauf heute 06:45. Nebenbefund: nach einem App-Start holt der ZD05-Zeitplan den letzten
  verpassten 06:45-Termin sofort nach (01.12. nach dem Deploy: 24 Positionen), wie der normale Abgleich.
- *Nachtrag 02.12. 06:47:* **Erster ZD05-Import mit neuer Logik 06:45: 28 Positionen** (01.12.: 24), 0 Disponenten mit Fehler (Serverprotokoll).
  In den Board-Daten vom 02.12. stehen **B66360, C24254 und E11229** (Kopie von `shopfloor.db` nur gelesen). Naechster Schritt: Mail an Fabio,
  Vergleich mit Marcos Liste vom 02.12.
- *Nachtrag 02.12. 06:50:* **Mailversand echt eingeschaltet** (Ingo: „von Fabio ok“): `appsettings.Production.json` `Shopfloor:Mail` Modus
  `graph`, `FreigabeEcht` „Fabio, OK an Ingo 2026-12-02“, `SendenAb` 2026-12-02 06:50 (aeltere wartende Mails verfallen). Status-Endpunkt
  `/shopfloor/api/mail`: bereit, nichts fehlt, 0 wartend, Absender shopfloor_CH@ ueber Graph. Vorfassung im Scratchpad gesichert.
  Zurueck: Modus `test` oder `aus`.
- *Nachtrag 02.12. 06:59:* ZD05 wird mit `sap-language=DE` abgerufen (Materialtexte deutsch wie Marcos ZD05, Entscheid Ingo), `beb6ba35`, deployed
  06:59 (bitgleich); wirkt ab dem naechsten ZD05-Import. Infosatz-Job in T76 fertig (Abschnitt Infosatz im PLAN/BAU), TMVFU P76 pflegt Ingo.

## 32. Mail Fabio 02.12. (Antwort auf Ingos Mail vom 02.12.; Stand 2026-12-02 09:50)

- **ZD05 abgenommen:** Fabio hat den Import vom 02.12. mit Marcos Liste verglichen: alle 28 Materialien, Unterdeckungsdaten und Mengen
  gleich. Damit ist Abschnitt 31 (ZD05 1:1, Weg a, `T76K912969`) erledigt. Pruefreport `Z_KOI_ZD05_VGL` in T76: Agent sap-t76 prueft/loescht.
- **Mailversand bestaetigt:** Test-Pendenz SFP-26-061, Mail von shopfloor_CH@ um 08:33 bei Fabio, Inhalt und Link richtig (Pendenz loescht Fabio).
- **Neue Wuensche 1–6, umgesetzt (`f308280e`, deployed 09:46, bitgleich, Tests 2'000/2'000; Auftrag Ingo „mach was Fabio noch gesagt hat“):**
  1. Forecast-Auftragsliste: Suche mit mehreren Begriffen, getrennt durch Leerzeichen, Komma, Semikolon oder Zeilenumbruch (Einfuegen
     aus Excel wandelt Zeilenumbrueche in Leerzeichen), Treffer sobald einer passt (ODER). Produktiv geprueft: zwei Materialien → 13 Auftraege.
  2. Schalter „Abgeschlossene ausblenden“ (beim Oeffnen an): abgeschlossen = Fertigungsauftrag (Typ FE) ohne naechsten Vorgang. Dafuer
     speichert der SAP-Abruf neu den Typ (PA/FE, `typ` in `fc_orders`). **Der Schalter erscheint erst nach dem naechsten SAP-Abruf (12:45)**,
     vorher kennt das Board den Typ nicht; Excel-Importe ohne Typ blenden nichts aus.
  3. Auftragsliste je Abteilung (und „Nicht zugeordnete“) ueber **alle Termine des letzten Abrufs** nach Termin statt nur der Woche
     (`GET api/forecast/orders`, Datumsbereich des letzten Imports; Datum jetzt mit Jahr). Produktiv: 2'762 Auftraege 02.12.–23.12., TX 387.
     Die Wochentabelle (Auslastung) bleibt wochenweise.
  4. Rueckstandslisten SEH, TR5, TX, DW: **erledigt und ausgeblendet, sobald „Datum Abschluss“ gefuellt ist**; Status zaehlt dort nicht mehr
     (Modulschalter `erledigt_nach_abschluss`; Board-Zaehler, Filter offen/erledigt, Terminverschiebungen TV, Ueberfaellig, Statuszahlen
     im Server, Kundentermin-Abgleich). *Ueberholt fuer diese vier Listen:* Entscheid Fabio 17.11. „nur nach Status“ und die ⚠-Widerspruch-
     Markierung (gilt weiter fuer die uebrigen Listen). Das Abschlussdatum wird weiter automatisch gesetzt, wenn der Status auf erledigt wechselt.
     Produktiv: Rueckstand TX 331 Eintraege, 6 offen.
  5. Seite „7.4 CZ ↔ CH Anfragen / Materialbestellungen“ aus Navigation und Ablauf entfernt (Agenda-Eintrag geloescht); Modul `czch` und
     seine Eintraege bleiben in der Datenbank (Mailregel `czch` bleibt, wirkt nur bei Aenderungen, die ohne Seite nicht mehr entstehen).
  6. Freitag: Gaeste: neue feste Zeilen „Qualitätssicherung (Wareneingangsprüfung)“, „Facility Management“, „Prozesstechnik“; Pendenz aus
     der QS-Zeile bekommt die Abteilung „Q / MQS“ (`gaeste_abteilung`, kein zweiter Abteilungseintrag); Facility Management und
     Prozesstechnik neu in der Liste „Betroffene Abteilung“.
- *Ueberholt 02.12. 14:22 (Abschnitt 33: vorbereitet, Schalter aus):* **In Vorbereitung (Fabio, Punkt 7/8), nicht gebaut:** 7a Stoerungen aus der SharePoint-Liste „Stoerungen“ (Site Betriebsunterhalt,
  /Lists/Strungserfassung; Datum UTC, 23:00Z = Folgetag CH): braucht zuerst Leserecht fuer unsere App (Sites.Selected auf diese Site, ICT);
  ~1 Tag. 7b Wartungen/offene Instandhaltungen aus Operations1 (REST, Orders mit Status not-started, in-progress, paused, problem; ohne
  Tasks): Token des technischen Benutzers gibt Samuel an Ingo, Ablage nur auf dem Server; ~1 Tag. 8 Verkauf „Verrechnung bis morgen“
  (VTTK disponiert, STTRG 1, STDIS X, ueber VTTP Lieferungen, LIPS-FKSTA ≠ C, Wert VBAP-NETWR/KWMENG × LFIMG in CHF zum Tageskurs, ohne IC CZ
  24687/301497; Fabio P76 02.12. 11:00 rund 374'000 CHF in 55 Lieferungen): Schaetzung ~1 Tag, Vergleich nur in P76 moeglich.
- **Infosatz-Job 70953:** Antworten Fabio (Toleranzen aus allen KNMT VKORG 1100, UEBTK nicht, 168 Altfaelle als Rueckstand, Staffel
  C16421 = Handtest FPA in T76) gehen in den Nachtrag der Bau-Notiz `saptasks/infosatz_70953_job/BAU_T76_2026-12-01.md` (Agent sap-t76 laeuft).
- **Termin:** Fabio heute Nachmittag (nicht 13:30) oder Donnerstag 03.12. Nachmittag; Vorschlag an Ingo: heute 14:00.

## 33. Fabio Punkte 7 und 8 vorbereitet (Stand 2026-12-02 14:22, deployed 14:20 `b367914c`, alle Schalter aus)

Auftrag Ingo 02.12. 13:45 („bereite alles vor“). Fabios Sammelmail 02.12. nachmittags (B4 = Punkt 7, B5 = Punkt 8) wiederholt dieselben
Definitionen; neu daraus nur: MA-Schichten, frei und krank bleiben Handeingabe (so gebaut).

**Punkt 8 Verkauf „Verrechnung bis morgen“**
- SAP (Agent sap-t76, T76/100): neues Set `ShopVerrSet` in `ZPOWERBI_EINKAUF_SRV`, Struktur `ZSTR_SHOP_VERR` (22 Felder), Auftrag
  **`T76K912974` nicht freigegeben** *(ueberholt 02.12. 15:50: R 14:43, in P76 importiert, siehe Nachtrag 2)* (nur MPC_EXT DEFINE, DPC_EXT GET_ENTITYSET, Struktur; Diffs nur Zugaenge, fuenf bestehende Sets
  vorher/nachher bytegleich). Eine Zeile je Lieferposition: Transporte VTTK-STTRG 1 und STDIS X, VTTP, LIPS-FKSTA ungleich C, Wert
  VBAP-NETWR / KWMENG x LIPS-LFIMG (nur VGTYP C, NLC-Umlagerungen Wert 0), CHF mit Kurstyp M zum Abrufdatum (CHF ohne Umrechnung, Kurs 1).
  Optionaler `$filter` auf `Sttrg`/`Stdis` (Agent-Entscheid, das Board ruft ohne Filter). Bauprotokoll
  `saptasks/shopfloor_sap/VERRECHNUNG_T76_2026-12-02.md`, Quelltexte vorher/neu daneben.
- **Befund T76:** kein einziger Transport mit STTRG 1 (2026: 1'304 auf 7/X, 39 auf 0/leer, 33 auf 5/X, 1 auf 6/X; von Claude per
  `table-read` nachgezaehlt). Fabios Definition liefert in T76 also 0 Zeilen. Mit `Sttrg eq '0'`: 122 Zeilen, 70 Lieferungen,
  571'172.52 CHF (CHF 374'262.79, EUR 63'997.73, USD 132'912.00). **Auffaellig:** nur die CHF-Zeilen von Status 0 ergeben 374'262.79 CHF in
  54 Lieferungen, fast genau Fabios P76-Kontrolle (rund 374'000 CHF, 55 Lieferungen). **Mit Fabio klaeren:** meint „disponiert“ STTRG 1
  (Domaenentext „Disposition beendet“) oder 0, und enthaelt seine Zahl Fremdwaehrungen?
- Nachgerechnet (Claude, `table-read` T76): Lieferung 0080432019/10 LFIMG 300, VBAP 393539/70 NETWR 103'837.50 USD, KWMENG 750 ->
  41'535.00 USD x 0.80 = 33'228.00 CHF = Set-Zeile. Chargensplit in T76: Hauptposition LFIMG 0, Wert in den Unterpositionen.
- Board: `ShopfloorSapVerrechnung` (Summe WertChf, ohne Auftraggeber `Shopfloor:VerrechnungOhneKunden` = 24687,301497, Hauptposition mit
  Chargen-Unterpositionen nicht doppelt, FKSTA C uebersprungen), Feld `verkauf.verrechnung_morgen` „Verrechnung bis morgen“ (CHF, src sap,
  kein Ziel, keine Ampel), im SAP-Lauf auf den Abfragetag (spaeterer Lauf ersetzt). Vorschau `GET shopfloor/api/sap/verrechnung` mit Liste je
  Lieferung, `POST` schreibt. Schalter `Shopfloor:SapVerrechnungEnabled` aus. Produktiv geprueft: Zeile steht leer mit SAP-Kennzeichen,
  Vorschau meldet erwartungsgemaess 404 mit Hinweis auf `T76K912974`.
- **Ingo:** `T76K912974` freigeben, nach P76 importieren, in P76 `/IWBEP/CACHE_CLEANUP` und `/IWFND/CACHE_CLEANUP` (bei 404 zweite Runde),
  Vorschau mit Fabios Stand vergleichen, dann Schalter ein.

**Punkt 7a Stoerungen (SharePoint)**
- `ShopfloorUnterhaltSync` liest die Liste ueber Microsoft Graph mit der App-Registrierung des Mailversands (`GraphMailClient.Lesen`, nur
  Erweiterung): Site nach `Shopfloor:Unterhalt:Stoerungen:SiteUrl` (leer, Wert auf dem Server), Liste `Strungserfassung` (Name oder
  Anzeigename), alle Eintraege mit `fields`. Datum UTC -> Schweizer Tag ueber Zeitzone Europe/Zurich (Winter 23:00Z, Sommer 22:00Z = Folgetag),
  je Arbeitstag `unterhalt.stoerungen` (Anzahl) und `stoer_dauer` (Summe Dauer h), Tage ohne Stoerung 0, Wochenende nur mit Stoerung.
  Die letzten 14 Tage werden je Lauf neu geschrieben (nachgetragene Stoerungen). Handwerte bleiben (`BuildItems` mit Quelle SharePoint).
- Spaltennamen einstellbar (`FeldDatum` Datum, `FeldDauer` Dauer, Anlagennummer, Abteilung, Kategorie); die Vorschau
  `GET shopfloor/api/unterhalt/stoerungen` zeigt die internen Spaltennamen der Liste, falls sie nicht passen.
- **Wartet auf ICT:** Sites.Selected fuer die App und Recht read auf der Site Betriebsunterhalt (Mailentwurf an Alex liegt bei Ingo).
- **Fragen an Fabio (Vorgabe gebaut):** Zaehlt jede Stoerung am Tag ihres Datums (so gebaut)? Filtern Abteilung oder Kategorie
  (`NurAbteilungen`/`NurKategorien`, leer = alle)?

**Punkt 7b offene Instandhaltungen (Operations1)**
- `GET {BaseUrl}/{OrdersPfad}` mit Bearer-Token (`Shopfloor:Unterhalt:Operations1:Token`, nur auf dem Server, nie ausgegeben), Liste direkt
  oder unter data/items/results/orders (`ListenFeld`), naechste Seite ueber next/links.next/nextPageUrl, Status aus `StatusFeld`
  (auch verschachtelt). Offen = not-started, in-progress, paused, problem -> `unterhalt.ih_offen` des Tages. Vorschau
  `GET shopfloor/api/unterhalt/operations1` mit Zaehlung je Status und den Feldnamen des ersten Eintrags (ohne Werte).
- **Die API-Doku developer.operations1.com ist passwortgeschuetzt** (02.12. gelesen: nur Passwortseite). Pfad `orders`, Feld `status` und
  das Blaettern sind deshalb Annahmen; mit dem Token zuerst die Vorschau aufrufen und einstellen.
- **Nicht gebaut:** „Wartungen“ (vorbeugende Instandhaltungen `vih_anz`/`vih_h`), Fabio hat dafuer keine Regel genannt. Frage an Fabio.
- **Wartet auf:** Token von Samuel an Ingo.

Zeiten `Shopfloor:Unterhalt:Zeiten` 06:50, 12:50 (Mo bis Fr), Status `GET shopfloor/api/unterhalt/status`. Beide `Enabled` aus.
Tests 2'017/2'017 (neu `ShopfloorFabio0212Punkt78Tests`, SAP-Feldzahl 119 -> 120). Funktionscommits `75854086`, `b367914c`.

*Ueberholt 2026-12-02 14:32 (Nachtrag unten):* **Neu aus Fabios Sammelmail 02.12. (nicht gebaut, wartet auf Ingo):** B1 Forecast auch offene Auftraege mit Termin vor heute;
B2 Rueckstandslisten zusaetzlich VkNr, Typencode, Kundenname, Bestellmenge, Eckendtermin (Erweiterung `ShopKdTerminSet`), automatisches
Anlegen erst nach Fabios P76-Test; B3 TVAV/Angebote = schon gebaut in `T76K912954`, fehlt Import P76 und `SapKdTerminEnabled`.

*Nachtrag 2026-12-02 14:32 (Auftrag Ingo „ja angehen“):*
- **B1 deployed 14:30 `8d9e0d75`:** Der SAP-Lauf liest `ShopAufSet` zusaetzlich mit `Datum` = heute - 60 (das Set lehnt aeltere Daten ab)
  und nimmt daraus die offenen Auftraege mit Termin vor heute (FA ohne Endlieferung mit Restmenge, PA); `Shopfloor:ForecastRueckTage` 60,
  0 = wie bisher. Die Auftragsliste und der Filter „Tag“ zeigen sie nach dem naechsten SAP-Lauf (04:00 bzw. 12:45). Aelter als 60 Tage
  ueberfaellig fehlt weiterhin (Grenze im Set, fuer eine Aenderung waere ein Transport noetig). Auch die Wochentabelle vergangener Tage zeigt
  jetzt die heute noch offenen statt der frueher importierten Auftraege.
- **B2 Board-Teil `48510441` (nicht deployed, wirkt erst mit `SapKdTerminEnabled`):** Rueckstandslisten (alle `rs_`) fuellen nach
  Kundenauftrag/Position VkNr (VBAP-MATNR), Typencode (ZZTYP), Kundenbestellmenge (KWMENG), Eckendtermin (spaetester Endtermin der
  Fertigungsauftraege, nur Kundeneinzelfertigung; Frage an Fabio, ob so gemeint) und Kundenname, **nur wenn das Feld leer ist**, beim
  Nachschlagen im Formular und bei jedem Lauf. Kundenname braucht die Eigenschaft `Name1` (KNA1-NAME1 des Auftraggebers) im
  `ShopKdTerminSet`: SAP-Erweiterung in T76 steht aus (neuer Transport nach Freigabe von `T76K912974`).
- **Berichtigung Transportstand:** `T76K912954` ist laut E070 in T76 seit 26.11. 13:13 **freigegeben** (R), nicht „nicht freigegeben“ wie
  in Abschnitt 28.10/31 und `saptasks/shopfloor_sap/NOTES.md`. Ob er in P76 importiert ist, ist nicht geprueft (Fabio schreibt, er fehle
  dort). `T76K912969` R seit 02.12. 06:42, `T76K912974` D. Reihenfolge fuer P76: 954 vor 974, weil 974 die ganzen Methoden DEFINE und
  GET_ENTITYSET mitnimmt und diese die Strukturen `ZSTR_SHOP_KDTERM`/`ZSTR_SHOP_MATBEZ` aus 954 brauchen.

*Nachtrag 2 2026-12-02 15:50:*
- **Transporte:** `T76K912954` (Welle 2: TVAV/Angebote/Rueckstand-Termine, Nenner) R seit 26.11. 13:13, laut Ingo 02.12. in P76; `T76K912969` (ZD05 wie Report) R 02.12. 06:42, laut Ingo in P76; `T76K912974` (Verrechnung bis morgen) R 02.12. 14:43, von Ingo am 02.12. nachmittags nach P76 importiert; `T76K912978` (Kundenname in ShopKdTerminSet) D, nicht freigegeben.
- **P76 nach dem Import von 974:** Die Board-Vorschau `GET api/sap/verrechnung` meldet weiter 404 fuer `ShopVerrSet` (Gateway-Caches in P76
  noch nicht geleert). Auftrag Ingo „leere du den Cache“: Claude konnte in P76 **keine eigene Sitzung oeffnen** (`SapGuiP76Hilfe.vbs neu`
  zweimal: Verbindung hat nur `ses[0]` im SESSION_MANAGER, `CreateSession` ohne Wirkung); `ses[0]` ist Ingos Sitzung und wurde nicht
  benutzt. Ingo leert die Caches selbst (`/IWBEP/CACHE_CLEANUP` alle Modelle, dann `/IWFND/CACHE_CLEANUP` `ZPOWERBI_EINKAUF_MDL`, zwei Runden),
  am besten nach dem Import von 978 in einem Gang.
- **B2 SAP-Teil (Agent sap-t76):** `T76K912978` „Shopfloor B2: Kundenname in ShopKdTerminSet (Gateway)“, Objekte `LIMU TABD ZSTR_SHOP_KDTERM`
  (+ `KUNNR`, `NAME1`), `LIMU METH` MPC_EXT DEFINE (+ `Kunnr` Edm.String 10, `Name1` Edm.String 35) und DPC_EXT GET_ENTITYSET (KD-Zeilen:
  VBAK-KUNNR = Auftraggeber, KNA1-NAME1, ein gesammelter SELECT). Diffs nur Zugaenge, uebrige Sets bytegleich, eine Cache-Runde genuegte
  (neue Eigenschaften an bestehendem Set). Claude per `table-read` nachgeprueft: E071 genau diese drei Objekte, VBAK 409313 KUNNR wie im Set.
  Bauprotokoll `saptasks/shopfloor_sap/KUNDE_KDTERM_T76_2026-12-02.md`. Der Board-Teil `48510441` liest `Name1` schon.
- **Naechste Schritte Ingo:** 978 freigeben und importieren, Caches in P76 (zwei Runden). Danach prueft Claude im Board nur lesend
  `api/sap/verrechnung` (gegen Fabios rund 374'000 CHF / 55 Lieferungen) und das Nachschlagen nach Kundenauftrag/Position; erst dann
  Vorschlag, `SapVerrechnungEnabled` und `SapKdTerminEnabled` (Entscheid Ingo 26.11.: „Folgearbeit nach dem P76-Import“) einzuschalten
  und `48510441` zu deployen.
- **Offene Fragen:** an Ingo, ob „Kundenname“ der Auftraggeber (so gebaut) oder der Warenempfaenger ist; an Fabio (Mailentwurf im Chat
  02.12., von Ingo zu senden): STTRG 1 oder 0 und Fremdwaehrungen, Eckendtermin = spaetester FA-Endtermin, Stoerungen je Tag/Filter,
  Regel fuer „Wartungen“, Operations1-Doku, MES-Zugang. Ampel aller Fabio-Punkte im Chat 02.12. 14:3x.

*Nachtrag 3 2026-12-03 08:13:*
- `T76K912978` laut Ingo nach P76 importiert; das Gateway kennt das Set inzwischen (wer die Caches geleert hat, ist nicht belegt; die Vorschau `api/sap/verrechnung` lieferte vorher 404, jetzt 200).
- **Verrechnung bis morgen in P76** (Board-Vorschau, nur lesend, 03.12. um 08:13): **240'442.04 CHF in 60 Lieferungen**, 89 Positionen, keine
  IC-Zeile, kein Chargensplit, kein fehlender Kurs. In P76 gibt es also Transporte mit STTRG 1; Fabios Definition liefert Daten. Fabios
  Kontrolle (rund 374'000 CHF / 55 Lieferungen) war vom 02.12. 11:00 und ist mit diesem Stand nicht vergleichbar; Fabio soll seine
  Rechnung zum selben Zeitpunkt wie die Vorschau machen. Schalter `SapVerrechnungEnabled` weiter aus.
- **B1 wirksam** seit dem Lauf 03.12. 04:00: `api/forecast/orders` von 07.10. bis 23.12., 2'809 Auftraege, davon 284 mit Termin vor heute
  (277 FA, 7 PA; 27 FA ohne naechsten Vorgang, die „Abgeschlossene ausblenden“ wegnimmt).
- Kundenname (978) und das Nachschlagen nach Kundenauftrag/Position sind erst mit `SapKdTerminEnabled` pruefbar (Endpunkt meldet „aus“).

*Nachtrag 4 2026-12-03 08:24 (Auftrag Ingo „deployen, was deployt werden muss, und Schalter umlegen, wenn wir nichts von Fabio brauchen“):*
- **Deploy 03.12. 08:21 `48510441`** (B2 Board-Teil), Parallelsitzung vorgewarnt, Tests 2'020/2'020 im Release-Worktree, bitgleich.
- **Server `appsettings.Production.json`, Abschnitt Shopfloor:** `SapKdTerminEnabled` true (Fabio verlangt in der Sammelmail B2/B3 das
  Einschalten) und `SapNennerEnabled` true (Vorschau `api/sap/nenner?tag=2026-11-16` = **1'525** = Fabios Abnahmewert KW 47). Sicherung
  `appsettings.Production.json.vor-schalter-20261203-082243.bak` daneben. Nachschlagen in P76 geprueft (nur lesend,
  `api/sap/kdtermin?module=rs_tx&vbeln=419371&posnr=10`): VkNr, Typencode, Bestellmenge, Kunde (aus `T76K912978`), Eckendtermin,
  Wunsch-/Bereitstellungs-/Liefertermin, Auftraege; Kundeneinzelfertigung. Der erste Abgleich ueber alle Listen laeuft mit dem SAP-Lauf 12:45.
- **Mails:** Shopfloor-Mailversand ist auf dem Server echt (`Modus` graph, `SendenAb` 02.12. 06:50, Freigabe Fabio). Der SAP-Abgleich schreibt
  ueber `ApplyPush`/`SaveRecord` ohne `ShopfloorMail.OnRecordSaved`; er loest also keine Mails aus (geprueft im Code).
- **Bleiben aus (brauchen Fabio oder Zugang):** `SapVerrechnungEnabled` (Abgleich mit Fabio zum selben Zeitpunkt), `Unterhalt:Stoerungen`
  (ICT-Leserecht), `Unterhalt:Operations1` (Token, API-Doku).

## 34. Mails Fabio 03.12.: Rueckstands-Schnappschuss, ZD05 „neu“, Freitag Gaeste (deployed 2026-12-03 15:27 `79cb7f71`)

**Mail 13:29 (Punkt 3 „Rueckstaende automatisch anlegen“):** Fabio hat in P76 VBAP, VBEP und MARC gelesen (4'068 offene,
lieferrelevante Positionen Werk 1100, Linie ueber den Disponenten). „Ueberfaellig nach bestaetigtem Termin“ trifft nur 1 Position
(mit Teilmengen 19), weil die Verfuegbarkeitspruefung die Bestaetigung laufend nach hinten schiebt; „bestaetigt spaeter als
gewuenscht“ trifft 1'097 und ist zu breit. Im Board waren 34 Rueckstaende offen (TR5 24, TX 6, DW 4). **Entscheid: keine
Rueckstaende automatisch anlegen** (*ueberholt fuer Abschnitt 33 Nachtrag 2026-12-02 14:32 B2 „automatisches Anlegen erst nach
Fabios P76-Test“: der Test ist gemacht, angelegt wird nicht*).

**Mail 14:45 (Antworten auf Ingos vier Fragen, Anhang `Entscheide_Rueckstand_Schnappschuss_2026-12-03.txt`):**
1. Je Position ein Wert: spaetestes VBEP-EDATU mit BMENG > 0, dazu die Summe BMENG (mehrere bestaetigte Termine: 37 von 3'714).
2. Verschiebungen vor dem Starttag werden nicht nachgeholt; die Handeintraege bleiben.
3. Jede Verschiebung speichern, auch um einen Tag, mit Differenz in Tagen; Schwelle erst nach der Zaehlphase.
4. Nur TR5 (EK*), TX (EL*), DW (D*); SEH bleibt draussen.
Dazu zwei Wuensche: ZD05 „neu“ (Marco Widmer sah nur C17525 statt 7, weil der Import 02.12. 16:43 die 7 schon in den Tagesstand
geschrieben hatte) und Freitag Gaeste als erste Seite.

**Umgesetzt (Auftrag Ingo „leg los, wenn handfeld bewertet ist es bewertet, 3. ja einverstanden“), Zweig
`shopfloor-schnappschuss-0312` auf `48510441`, Commits `42dae5cc`, `79cb7f71`, Tests 2'030/2'030:**
- **Schnappschuss** (`ShopfloorRueckstandSnap`, Tabellen `rs_snap`, `rs_snap_ereignis` in `shopfloor.db`): laeuft im Lauf der
  Kundenauftragstermine (Werksabruf `ShopKdTerminSet`, 04:00 und 12:45). Neue Position merkt den aktuellen bestaetigten Termin
  als ersten; unbestaetigte merken ihn bei der ersten Bestaetigung (ohne Ereignis). Jede Abweichung wird Ereignis `spaeter`,
  `frueher`, `menge` (gleicher Termin, andere Menge) oder `unbestaetigt`, mit Differenz zum letzten und zum ersten Termin.
  „Verschoben“ = aktueller bestaetigter Termin spaeter als der gemerkte. Fehlende Positionen gelten als weg, ausser SAP liefert
  weniger als die Haelfte der bisher offenen (Schutz). Legt nichts an, loest keine Mail aus. Schalter
  `Shopfloor:SapRueckstandSnapEnabled` (wirkt nur mit `SapKdTerminEnabled`), **auf dem Server ein seit 03.12. 15:28**
  (Sicherung `appsettings.Production.json.vor-schalter-20261203-152800.bak`). Vorschau `GET shopfloor/api/sap/rueckstand-snap`
  (je Linie offen, bestaetigt, verschoben, Ereignisse; Liste der verschobenen TR5/TX/DW; `?alle=1` alle Linien) und
  `.../rueckstand-snap/ereignisse`. **Erster Schnappschuss = Starttag mit dem Lauf 04.12. 04:00.**
- **Linie:** Disponent aus dem Set (Eigenschaft `Dispo`, sobald SAP sie liefert), sonst Uebergang ueber den Disponenten der
  juengsten Vorrats-Auftragsliste (nur Materialien mit offenem FA/PA). Ereignisse lesen die Linie beim Auswerten aus der
  Position, werden also nachtraeglich zugeordnet. Bis zum Import des Disponenten sind die Zahlen je Linie unvollstaendig; mit
  Fabio vorerst nur die Gesamtzahl der bestaetigten Positionen gegen seine 3'714 vergleichen (Entscheid Ingo, Frage 3).
- **Plan SAP-Teil** `saptasks/shopfloor_sap/PLAN_DISPO_KDTERM_2026-12-03.md` (MARC-DISPO in `ZSTR_SHOP_KDTERM`, MPC_EXT DEFINE,
  DPC_EXT GET_ENTITYSET; Ist-Stand T76 = Dateien `_kunde_neu` vom 02.12., keine offenen Auftraege). **Wartet auf Freigabe Ingo**,
  dann Agent sap-t76, dann Freigabe/Import P76 durch Ingo. Das Board liest `Dispo` ohne neuen Deploy.
- **Werksabruf 12:45 (vor dem Deploy, produktiv gelesen):** `ok`, 9'354 Zeilen, 4'422 Positionen (Fabio: 4'068 offen und
  lieferrelevant; unser Abruf nimmt Positionen mit offenem Bedarf aus VBBE).
- **ZD05 „neu“** (`ShopfloorZd05.ImportRows`): neu = am Vortag nicht auf der Liste, **oder** am Vortag neu und noch nicht
  bewertet (kein Handfeld Bemerkung, Liefertermin, Code gefuellt; Entscheid Ingo). Import meldet `neu` (alle markierten) und
  `neu_erstmals`. Wirkt ab dem naechsten Import (04.12. 06:45). **Die 7 Materialien vom 02.12. kommen nicht von selbst zurueck:**
  im Tagesstand 03.12. traegt nur C17525 das Kennzeichen, und morgen wird damit verglichen. Zurueck kaemen sie nur mit einem
  erneuten ZD05-Import des 03.12. (vergleicht dann mit dem 02.12.); das ist ein Schreibschritt auf Produktiv und wartet auf Ingo.
- **Freitag Gaeste zuerst:** Ablauf „Shop-Floor starten“, Liste auf der Startseite und (am echten Freitag) Navigation stellen
  freitags die Freitagsseiten an den Anfang (`agendaItems`, `buildNav`). Produktiv geprueft: Ablauf Freitag gaeste, pendenzen,
  seh; uebrige Tage pendenzen, seh. Cache-Version `77c5b45d`.
- **Handbuch** Kapitel 10 (Ablauf, ZD05 neu, Gaeste) nachgefuehrt in `31b07616`, **nicht deployed**, geht mit dem naechsten Deploy.

## 35. B4 Unterhalt aus Operations1, B5 Verrechnung ein (deployed 2026-12-04 11:01 `aa222b46`)

Auftrag Ingo 04.12.: Token eingetragen (08:28), Regeln Fabio „Wartungen (VIH) aus Operations1“ („bitte bauen fabio sagt bauen“),
Stoerungen-Regel „freigabe erfolgt“, archivierte Auftraege separat, B5 nach Vergleich 10:27 „passt“, und „das was manuell drin
ist kann überschrieben werden“.

- **Operations1 (Zweig `shopfloor-schnappschuss-0312`, Commits `aaea5d82`, `75adc1d6`, `aa222b46`):** Blaettern mit
  `pageSize` 200 und `pageIndex` ab 0, Status als wiederholter Parameter `states` (geprueft), Statusfeld `state`. Bricht die
  Seitenfolge an `MaxSeiten` ab oder wiederholt sich die erste Id, wird nichts geschrieben.
- **Offene Instandhaltungen:** `ih_offen` zaehlt offene Auftraege ohne archivierte; archivierte offene stehen separat in
  `ih_offen_arch` (Entscheid: nicht zaehlen, separat zeigen). *(Ueberholt 11:19, siehe Nachtrag unten: 1'016 und 16 waren alle
  offenen; Fabios Excel hat 2 bis 7.)* Die API liefert nur den aktuellen Stand; fruehere Tage lassen sich nicht nachbilden.
- **Wartungen (`vih_anz`) nach Regel Fabio:** Reports mit `state` done und Order, ohne Dummy (Erfasser oder Bearbeiter enthaelt
  „dummy“), Tag = Schweizer Tag von `updatedAt`, Sprache cs separat in `vih_anz_cz`, Arbeitstage ohne Treffer mit 0. Geschrieben
  werden die letzten 14 Tage. Kontrolle November: 63 Reports ueber alle Zustaende (= Fabios Kontrollwert), davon 60 done mit
  Order. `cycleTime` ist in Sekunden und unzuverlaessig (Median 91 s, Maximum 13,9 Mio. s), deshalb bleibt **Aufwand vorb.
  Instandhaltung manuell**. Vergleich November mit Samuels Power BI macht Fabio.
- **Vorschauen** (lesend): `shopfloor/api/unterhalt/operations1/reports?monat=JJJJ-MM` (Zaehlungen ohne Namen),
  `shopfloor/api/unterhalt/wartungen` (GET). POST-Ausloeser verlangen die Dashboard-Anmeldung; gelaufen ist alles ueber die
  Zeitplaene bzw. den Neustart nach dem Deploy.
- **Handwerte ueberschreiben:** Schalter `HandwerteUeberschreiben` (Freigabe Ingo 04.12.) gilt fuer Operations1 und Wartungen,
  nicht fuer Stoerungen. Ohne ihn uebersprang der erste Lauf `ih_offen` wegen eines Handwerts 3.
- **B5 Verrechnung:** Vorschau 10:27 9'299.42 CHF in 9 Lieferungen, Fabio bestaetigt; `SapVerrechnungEnabled` ein, geschrieben
  beim Neustartlauf 10:55.
- **Stoerungen aus SharePoint:** Regel freigegeben; Abruf wartet weiter auf das Leserecht der ICT.
- **Server-Schalter und Sicherungen:** siehe Kurzstand `docs/rag/DEPLOYMENT.md` vom 04.12.
- **Achtung Neustart:** Jeder Neustart der App loest sofort den SAP-Lauf (Slot 04:00) und die Unterhalt-Abrufe (Slot 06:50) aus,
  weil die letzten Slots bei `MinValue` beginnen.
- Noch offen: B2 Disponent (Plan SAP wartet auf Freigabe Ingo, Abgleich mit Fabios 3'714), 7a ICT, FPY DW und TX-Mengen bei Marco
  (Ticket 79153).

### 35.1 Nachtrag: nur Excel-Felder, offene Instandhaltungen = heute faellig (deployed 11:10 `d3884693`, 11:18 `18a538e7`)

Wunsch Fabio 04.12. (von Ingo weitergegeben): „bitte nur die Felder anzeigen und füllen nach Vorgaben … Die neuen Felder kannst
du drin lassen, aber müssen mit einer Auswahl ausgeschaltet werden können.“

- **Zusatzfelder:** Felder mit `"zusatz": true` in `shopfloor_config.json` (`ih_offen_arch`, `vih_anz_cz`) sind ausgeblendet; die
  Auswahl „Zusatzfelder“ im Werkzeugbalken blendet sie je Seite ein (localStorage `sf-zusatz-<modul>`). Produktiv gesehen
  (`app.js?v=f4c2c8de`): Unterhalt zeigt die Excel-Felder in Excel-Reihenfolge plus die Ampelfelder.
- **Offene Instandhaltungen:** Aufteilung der 1'016 offenen (1'027 not-started, 5 in-progress) nach `dueDate`: 968 vor heute
  (alter, nie abgeschlossener Bestand), 2 heute, 46 spaeter. **Entscheid Ingo 04.12.: „Heute fällig“.** Server-Schalter
  `FaelligFeld` dueDate und `FaelligModus` heute (Sicherung `.vor-schalter-20261204-111633.bak`); Lauf 11:19 schrieb `ih_offen` 2,
  `ih_offen_arch` 0. Der Abruf meldet die Aufteilung unter `faellig`.
- **Hinweis Fabio, Push:** Auf Fabios Laptop gibt es nur das GitHub-Konto `fabiopalmatr`; das Repository `metacube2/Ai` erlaubt
  ihm kein Schreiben (403). Loesung liegt bei Ingo (Mitarbeiter einladen oder Patch-Weg wie bisher).
- **Handbuch** Kapitel 10, Abschnitt Unterhalt (Felder wie Excel, Zusatzfelder, Herkunft aus Operations1) nachgefuehrt in `74ac7d0b`
  auf `shopfloor-schnappschuss-0312`, **nicht deployed**, geht mit dem naechsten Deploy. *(Deployed 13:40 mit `9b6f6526`.)*

## 36. Abwesenheiten aus den Abwesenheitslisten PPA, Forecast Leistung und FTE (deployed 2026-12-04 13:40 `9b6f6526`, Schalter aus)

Zwei Regeln von Fabio, von Ingo am 04.12. weitergegeben: „Abwesenheiten automatisch (MA Schicht 1 und 2, frei / Ferien,
krank)“ und „Forecast, Leistung pro Linie“ (geplante FTE aus denselben Listen, Leistung vom Teamleiter gepflegt).

- **Quelle:** `\\trafagch.local\public\Abwesenheitslisten\PPA\2026`, je Linie eine Datei mit festem Namen (TX-Linie, DW_Dichtewächter,
  SEH, TR5; „TX-Linie Kopie“ und `~$`-Dateien werden nie gelesen). Blatt „Januar - Dezember 26“, Datum je Spalte aus Monat in
  Zeile 1 (Formel mit Zahl) und Tag in Zeile 4, nur Arbeitstage laut `ShopfloorKalender`. Personenzeilen ab Zeile 10 mit Namen in
  Spalte A bis zur Legende „Abwesenheitsbezeichnung“; Summenzeilen ohne Namen und Zeilen mit #REF! zaehlen nicht.
- **Zuordnung** (`ShopfloorAbwesenheit.Buche`, Gross/Klein egal): leer, s1, HG/HV/HN = Schicht 1; s2 = Schicht 2; **s3 = Schicht 3
  Nacht** (in der TX-Liste 255-mal, nicht in der Legende; das Board hat bei TX und DW das Feld `ma3`, daher so zugeordnet);
  1, 1p, Ko, M, A, S = frei; 0.5 und Kv/Kn = halb frei, halb Schicht 1; Kr = krank; NA und ts zaehlen nicht; SEH/TR5/DW/TX
  (auch Log, lg1/lg2, Unt) = ausgeliehen: Kommentar in `bemerkungen` der eigenen Linie („2 MA in DW“) und als FTE im neuen
  Zusatzfeld `ma_ein` („MA aus anderer Linie ausgeliehen“) der Ziellinie. Alles andere zaehlt als unbekannt und steht in der
  Vorschau (TX: `i` 3, `u` 6; DW: `0` 11).
- **Schreiben** (`ShopfloorAbwesenheitSync`, Zeiten 06:40 und 12:40, Quelle „Abwesenheitsliste“): einmal im Jahr das ganze Jahr
  vorbefuellen (solange am letzten Arbeitstag des Jahres kein eigener Wert steht), danach die letzten 7 Tage, heute und die
  Zukunft. Handeingaben im Board bleiben immer stehen (kein Ueberschreib-Callback). `Module` begrenzt die Linien.
- **Vorschau** `GET shopfloor/api/abwesenheit?ab=JJJJ-MM-TT`: Konto, Lesbarkeit, je Datei Personenzahl, #REF-Zeilen, unbekannte
  Codes und Tagessummen; keine Namen. Status `GET shopfloor/api/abwesenheit/status`, Schreiben `POST shopfloor/api/abwesenheit`.
- **Produktiv 13:43:** Die App laeuft als `IIS APPPOOL\CSI_BIDashboard`; im Netz meldet sich damit das Computerkonto des Servers
  (`TRAGVAPP401$`). Zugriff auf die Freigabe verweigert. **Die ICT muss dem Computerkonto `TRAFAGCH\TRAGVAPP401$` Leserecht auf
  `\\trafagch.local\public\Abwesenheitslisten\PPA` geben** (mit Unterordnern, damit 2027 ohne neuen Antrag geht), oder einem eigenen
  Dienstkonto, das dann als Identitaet des App-Pools eingetragen wird.
- **Pruefung mit den echten Listen (lokal, nur Summen):** TX 24 Personen, SEH 23, TR5 15. DW 50 Personen ohne s1/s2, fast alle in
  Schicht 1 (z. B. 45 / 0 / 0), das Board hatte am 20.11. von Hand 12 / 9 / 2 und DS/DSM separat: Die DW-Liste fuehrt die Schichten
  offenbar im Blatt „Schichtplan“ und enthaelt DS/DSM mit. **DW wird deshalb beim Einschalten zurueckgehalten** (`Module`
  tx,seh,tr5), bis Fabio die DW-Zuordnung klaert. Handwerte zum Vergleich gibt es im Board kaum (nur Anfang Oktober), ein Abgleich
  mit frueheren Handeingaben ist daher nicht moeglich. Personen, die ausgetreten sind, aber noch in der Liste stehen, zaehlen an
  leeren Tagen als anwesend.
- **Forecast:** geplante FTE je Tag zuerst aus dem Tageswert des Boards (Liste oder Handeingabe), sonst wie bisher Ø der letzten
  4 gleichen Wochentage; neue Zeile „Aus anderer Linie ausgeliehen“; Handeingabe im Forecast gewinnt. Leistung nur noch der
  gepflegte Wert (`fc_settings`), sonst „Leistung fehlt“; die Historie (Median Produktion je FTE) ist nur Vorschlag mit Knopf
  „als Startwert übernehmen“. Jede Aenderung der Leistung steht im Aenderungsprotokoll (`history`, `forecast`,
  `<Linie>/einstellungen`), unter dem Feld „zuletzt geändert von … am …“.
- **Woher 465 / 76 / 16:** Keine Linie hatte eine gespeicherte Leistung (`fc_settings` nur DS leer). Die Werte waren der Median aus
  Produktion geteilt durch FTE der Tage mit beiden Werten; bei SEH aus **einem einzigen Tag**. Seit 13:40 zeigt der Forecast bei
  allen Linien „Leistung fehlt“, bis der Teamleiter den Startwert uebernimmt oder korrigiert.
- **Personendaten:** Bei der Strukturpruefung sind lokal Namen in die Werkzeugausgabe gelangt (nicht weitergegeben, Kopien
  geloescht, siehe LEARNINGS 04.12.).
- **Handbuch** Kapitel 10 (Forecast-Leistung, FTE aus Tageswerten, Personal aus den Abwesenheitslisten) in `358c3c17` und `5878d86e` auf
  `shopfloor-schnappschuss-0312`. *Erledigt 2026-12-04 14:01:* mit `5878d86e` deployed, produktiv im Handbuch gesehen.
