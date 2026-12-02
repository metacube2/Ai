# SoSafe Analytics: Auswertung der Phishing-Simulation

Stand: 2026-12-02 11:31 (Anleitung Alex neu mit Musterfaellen und Bearbeiten; 5 Musterfaelle liegen in der Outbox); davor 2026-12-02 11:23 (Outbox-Eintraege bearbeiten, deployed 11:21 `851bab6c`); davor 2026-12-02 11:12 (Musterfaelle in der Outbox, deployed 11:10 `7dc2a549`); davor 2026-12-02 10:38 (produktiv hinter dem Passwort geprueft, Testmails KW 48 an Ingo, Anleitung fuer Alex als PDF auf Ingos Desktop); davor 2026-12-02 10:20 (Versand nach Kaderinformation Oscar, deployed 10:15 `c4b2d55b`, Stichtag bleibt 02.12.); davor 2026-12-02 09:24 (Bezeichnungen korrigiert, deployed 09:21 `070b4cd5`, Server-Modus heisst jetzt „echt“); davor 2026-12-02 09:09 (**Versand echt**: Modus smtp ueber Graph, Klick-Stufen ab Stichtag 02.12.2026, nur Serverkonfiguration); davor 2026-12-02 08:45 (deployed 08:40 `cd3066e2`: Reiter als Unterpunkte im linken Menue); davor 2026-12-02 07:27 (deployed 07:25 `b419b83c`: Outbox; davor 15:34 `369a7013`: Versandplan nach Grafik IT-Leitung, Mailtext nach IT-Leitung; Modus test; offen: Stichtag, hr@); davor (deployed 14:28 `11530e83`: Ansprechpartner im Mailtext, *ueberholt 15:16: Satz entfernt*); davor (deployed 13:59 `457cc533`: Graph-Versand, Klick-Stufen, fruehere Klicks in der Mail, vorerst ohne Mail an HR; Testmails von Ingo abgenommen „passt tiptop“; offen: Stichtag, dann Modus echt, Anrede); davor 14:01 (deployed 13:59 `457cc533`, Stichtag fehlt, Modus test); davor (Klick-Stufen deployed 13:33 `d0bccb10`, Stichtag und HR-Adresse fehlen noch; *ueberholt: HR-Adresse vorerst nicht noetig*); davor (Graph-Versand deployed 13:12, `923bf4dd`; Modus test, Weg graph; Testmail 13:22 angekommen, Versand Ende zu Ende belegt; echt = Modus smtp, Entscheid Ingo). Davor 10:16 deployed `d2b72110`;
*ueberholt:* „10:13 gebaut, nicht deployed, Passwort und Mailpasswort fehlen“ (Seitenpasswort gesetzt, Mailpasswort entfaellt mit Graph).

## 1. Zweck und Auftrag

Auftrag Ingo 2026-12-01: den SoSafe-Export „Simulation Report“ auswerten, wer wann falsch geklickt hat, und den Vorgesetzten
melden, wer aus ihrem Team geklickt hat. Danach folgt eine Ermahnung und eine Schulung. Zuerst einmal fuer die letzten sechs
Monate, danach woechentlich fuer die letzte Woche, mit Historie Woche fuer Woche zurueck. Neue, passwortgeschuetzte Seite
„SoSafe Analytics“ im Dashboard.

## 2. Entscheide Ingo (01.12.)

| Frage | Entscheid |
| --- | --- |
| Umfang | Alle Laender. Wer keinen Vorgesetzten hat, steht in der Liste „ohne Vorgesetzten“ und kann von Hand zugeordnet werden |
| Link-Scanner | Klicks ohne „Geöffnet“ oder unter 60 s nach dem Versand gelten als **fraglich**: sichtbar, markiert, zaehlen erst nach Bestaetigung auf der Seite |
| Mailversand | Automatisch per SMTP, Absender **ict@trafag.com** (Exchange Online, Port 587), nur per Knopf auf der Seite. *Ueberholt 01.12. 11:02: Weg Microsoft Graph mit Zertifikat statt SMTP, Abschnitt „Graph-Versand deployed“* |
| Datenimport | CSV-Upload auf der Seite |
| Vorgesetzter (Nachtrag 1) | Reihenfolge: (1) von Hand je Person, (2) **Gruppenregel** je Nutzergruppe (gilt fuer alle der Gruppe, auch wenn das AD einen manager kennt), (3) AD-Attribut `manager`, sonst Liste „ohne Vorgesetzten“. Werte der Gruppenregeln nur in der DB, eingetragen auf der Seite (nie im Code) |
| Statistik (Nachtrag 2) | Statistikteil oben auf der Seite mit Grafiken |
| Login (Nachtrag 3) | Benutzer „Sosafe“ (`SoSafe:LoginUsername`), Passwort setzt Ingo unter Admin Bereich > Passwoerter; ohne Passwort bleibt die Seite gesperrt |

## 3. Aufbau

Plugin-Modul wie Handbestellwesen: `Modules/SoSafe/`, eine Zeile in `Program.cs` (`AddSoSafe`), Schalter `SoSafe:Enabled`,
eigene SQLite-DB `sosafe\sosafe.db` neben der App (WAL, Tagessicherung in `sosafe\backup\`, 60 Tage). Menue: Netzwerk >
SoSafe Analytics (`/sosafe`). Seitentexte nur deutsch (wie Handbestellwesen).

| Datei | Inhalt |
| --- | --- |
| `SoSafeModels.cs` | Optionen (`SoSafe`, inkl. Login und `Mail`), Tabellen `Zustellung`, `Import`, `Person`, `Gruppenregel`, `MailProtokoll` |
| `SoSafeCsv.cs` | Leser fuer den Export (Semikolon, UTF-8 mit/ohne BOM, Spalten ueber den Namen, Felder in Anfuehrungszeichen) |
| `SoSafeService.cs` | Import (Schluessel Kampagnen-ID + Template ID + Mail + Gesendet, wiederholter Import aktualisiert), Bestaetigung, Override, Gruppenregeln, AD-Abgleich, Versand |
| `SoSafeAuswertung.cs` | Regeln: fraglich, Vorgesetzter, Fenster (6 Monate bis gestern, Kalenderwoche Mo–So), Bericht je Vorgesetztem, Gruppenuebersicht; Mailtext DE/EN |
| `SoSafeStatistik.cs`, `SoSafeSvg.cs` | Kennzahlen und SVG-Grafiken (ohne Bibliothek, wie die uebrigen Dashboard-Grafiken), Stil `wwwroot/css/sosafe.css` |
| `SoSafeAd.cs` | AD-Suche je Mail (mail, proxyAddresses, userPrincipalName), `manager` aufloesen, deaktivierte Konten markieren |
| `SoSafeMail.cs` | Mailoptionen, Versand (einmal je Vorgesetzter und Zeitraum, Testmodus) |
| `SoSafePage.razor` | Seite mit Login, Statistik, Reitern Erstbericht, Wochen, Fraglich, Ohne Vorgesetzten, Gruppen und Regeln, Import, Versand |

## 4. Regeln

- **Fehlklick** = „Geklickt“ gesetzt. **Fraglich** = kein „Geöffnet“ oder Klick weniger als `SoSafe:FraglichSekunden` (60) nach dem
  Versand. Fraglich zaehlt nicht (Mail, Kennzahlen), bis jemand auf der Seite bestaetigt (Benutzer und Zeit gespeichert, zuruecknehmbar).
- **Berichte** nach Klickdatum: Erstbericht heute minus `SoSafe:ErstberichtMonate` (6) bis gestern; Woche = Kalenderwoche Mo–So,
  Vorgabe letzte abgeschlossene Woche, Knoepfe zurueck/vor. Wiederholungstaeter = mehr als ein zaehlender Fehlklick im Zeitraum.
- **Statistik** nach Versandwoche (Kohorte): Zustellungen = Mail Status „Ausgeliefert“; Klickrate = zaehlende Fehlklicks /
  Zustellungen; Wochengrafiken bis zur letzten abgeschlossenen Woche; Top-10-Vorlagen nur ab 20 Zustellungen. Keine Namen in Grafiken.
- **Mail**: je Vorgesetztem mit mindestens einem zaehlenden Fehlklick; deutsch fuer CH, AT, DE, TRDE, MSATRDE, sonst englisch
  (gemischte Teams beide Sprachen); Text: wer, Datum, Betreff der Simulation, Hinweis Ermahnung und danach Schulung, Absender Trafag ICT.
  Echt (Modus `smtp`) hoechstens einmal je Vorgesetzter und Zeitraum; „erneut senden“ bewusst per Haken. Testmails blockieren nicht.

## 5. Einrichtung nach dem Deploy

1. **Passwort der Seite**: Admin Bereich > Passwoerter, Bereich „SoSafe Analytics“ (Benutzer Sosafe). Nur Hash in der Cockpit-DB.
2. **Gruppenregeln** auf der Seite (Reiter Gruppen und Regeln) eintragen; die Werte nennt Ingo, sie stehen bewusst nicht im Repo.
3. **CSV hochladen** (Reiter Import); danach liest die Seite das AD fuer neue Personen.
4. *(Ueberholt 01.12. 13:12: kein Passwort mehr, Versand ueber Graph, siehe Abschnitt „Graph-Versand deployed“.)* **Mail**: Passwort des Kontos ict@trafag.com nur als Umgebungsvariable `SoSafe__Mail__Passwort` im App-Pool (nie in appsettings
   oder im Repo). Zuerst `SoSafe:Mail:Modus` = `test` mit `TestEmpfaenger` = Ingos Adresse, Testversand pruefen, dann `smtp`.
   Ob ict@trafag.com SMTP AUTH (Exchange Online) erlaubt, klaert die ICT (wie beim Shopfloor-Postfach).

## 6. Datenschutz

Der SoSafe-Export enthaelt Namen und Mailadressen. Er liegt nur in der DB auf dem Server (`sosafe\`), nie im Repository
(oeffentlich). Tests nutzen erfundene Daten. Der lokale Probelauf am 01.12. lief in einer Wegwerf-DB im Scratchpad.

## 7. Probelauf mit dem Export vom 01.12. (nur Summen)

Export 13'517 Zeilen: 13'303 importiert, 214 ohne Mailadresse uebersprungen (nicht zuordenbar), zweiter Import 0 neu / 13'303
aktualisiert. AD (lokal gelesen): 211 Personen mit Klick, 179 gefunden, 152 mit Vorgesetztem. Alle Daten: 467 Klicks, davon 392
zaehlend und 75 fraglich; **59 Personen ohne Vorgesetzten** (ohne Gruppenregeln). Erstbericht 01.06. bis 30.11.2026: 159 Personen,
236 zaehlende Fehlklicks, 49 fraglich, 42 Vorgesetzte, davon 39 mit Mail, 42 Personen ohne Vorgesetzten. Statistik gleicher Zeitraum:
8'317 Zustellungen, Klickrate 2,8 %, 140 Personen mit Fehlklick, 63 Wiederholungstaeter. Grafiken als Screenshot geprueft
(Beschriftungen ohne Ueberlappung, nach zwei Korrekturen: letzte Wochenbeschriftung, halbe Karten fuer Balken zu klein).

## 8. Offen

- Deploy (Hauptsitzung), Passwort Seite, Gruppenregeln eintragen, ersten Export hochladen.
- ~~Mailkonto ict@trafag.com: Passwort im App-Pool, SMTP AUTH~~ (ueberholt: Graph mit Zertifikat, 13:12); offen nur die Testmail an Ingo.
- Ein woechentlicher Erinnerungslauf ist nicht gebaut (Versand nur per Knopf, Entscheid Ingo).

## Deploy 10:17

Deployed 2026-12-01 10:16 (`d2b72110`, Zweig `sosafe-0112` ab `450c532b`). Tests 1'972/1'972 im Release-Worktree, „Kein Einkauf-Lauf“,
keine Sicherung, Commit-Zeile `d2b72110`, bitgleich; Alarm nur `-wal`/`-shm` der Haupt-DB (wieder da). `/sosafe` antwortet 200, `sosafe/sosafe.db`
auf dem Share angelegt. Review der Hauptsitzung: kein Name, keine Mailadresse (ausser ict@trafag.com) und kein Passwort im Diff; Regeln
fraglich/Reihenfolge Vorgesetzter/einmal je Zeitraum/Modus test im Code nachgelesen. Offen: Passwort setzen (Ingo), CSV hochladen,
Gruppenregeln eintragen (Werte im Chat 01.12., nicht im Repo), SMTP-Konto ICT, Modus test, Vorgesetzter AT.

## Gruppenregeln eingetragen und Import geprueft (10:29)

- Ingo hat die CSV hochgeladen (13303 Zeilen neu, 214 uebersprungen = Zeilen ohne Benutzer-E-Mail: 207 CH, 7 MSATRDE; darunter 4 Klicks, nicht zuordenbar) und sich im Arbeits-Chrome angemeldet.
- Claude hat 10:27–10:29 im Arbeits-Chrome die zehn Gruppenregeln nach Ingos Angaben (Chat 01.12.) eingetragen: GFS, IN, CZ an den COO; MSATRDE, TRDE, US, UK, FR, IT, ES an den CSO (Namen/Adressen nur in `sosafe.db`). Ohne Vorgesetzten danach 7 Personen (4 CH ohne `manager` im AD, 3 AT ohne Regel), im 6-Monats-Fenster 3.
- Unabhaengige Nachrechnung aus der CSV (Python, 01.06.–30.11.2026) stimmt mit der Seite ueberein: 8317 ausgelieferte Zustellungen, 234 bestaetigte Fehlklicks, 49 fraglich, Klickrate 2.81 %, 140 Personen, 63 Wiederholer (Verteilung 77/44/10/7/2), Klickrate CH 3.6 %, IT 0.3 %; gesamt 467 Klicks, 75 fraglich, 211 Personen; keine doppelten Schluessel. Einzige Abweichung: Die Gruppentabelle ordnet eine Person einer Gruppe zu (CH mit Klick 135 statt 134, Gruppe NON erscheint nicht), weil Personen in mehreren Nutzergruppen vorkommen.
- Offen: Vorgesetzter AT (Ingo), 4 CH-Personen ohne `manager` im AD (von Hand oder AD pflegen), SMTP-Konto ict@trafag.com.

## Mailversand eingerichtet (10:38)

- Auf dem Share neu `appsettings.Production.json` (nicht im Repo, 10:36): nur `SoSafe:Mail:Modus` = `test` und `SoSafe:Mail:TestEmpfaenger` = Ingos Adresse. Die App liest SoSafe-Optionen per `IOptionsMonitor`, ein Neustart ist nicht noetig. Das Deploy-Werkzeug kopiert nur und loescht nichts ausser `app_offline.htm.disabled` (DeployRunner Z. 266), die Datei bleibt bei Deploys erhalten.
- *(Ueberholt 13:12: kein Passwort, Weg graph.)* Fehlt fuer den Testversand nur noch das Passwort des Kontos ict@trafag.com (SMTP AUTH bei Exchange Online, Klaerung ICT) als `SoSafe__Mail__Passwort` im App-Pool; setzt Ingo, nie im Repo/Chat. Danach Testversand im Reiter Versand (alles an Ingo), dann `Modus` = `smtp` in derselben Datei.
- Import-Dubletten: Schluessel Kampagnen-ID + Template-ID + Mail + Versandzeit; derselbe Datensatz wird bei jedem neuen Export aktualisiert (z. B. spaete Klicks), nicht verdoppelt; Bestaetigungen fraglicher Klicks bleiben erhalten (`SoSafeService.Uebernimm` ueberschreibt sie nicht).

## Entscheid Versandweg: Microsoft Graph mit Zertifikat (11:02)

- Alex (ICT): Passwort muss verschluesselt gespeichert werden; `appsettings.Production.json` und App-Pool-Umgebungsvariable waeren Klartext. **Entscheid Ingo: Weg B**, Versand ueber Microsoft Graph mit App-Registrierung und Zertifikat (kein Passwort), Exchange RBAC for Applications (Rolle „Application Mail.Send“, Management Scope nur ict@trafag.com und shopfloor_CH@trafag.com). Kein Passwort eintragen.
- Anleitung fuer die ICT als PDF mit Skizzen (Entra Admin Center fuer Ingos Konto gesperrt, deshalb keine Original-Screenshots): `DownloadsAnleitung_Graph_Mailversand_Dashboard.pdf` (Quelle im Scratchpad, nicht im Repo).
- **Frist:** Microsoft schaltet SMTP AUTH Basic Ende Dezember 2026 fuer bestehende Mandanten standardmaessig ab (Exchange Team Blog 27.01.2026, wieder einschaltbar, endgueltiges Ende 2027). Betrifft auch den Shopfloor-Versand (shopfloor_CH, SMTP mit Passwort, noch nicht eingeschaltet).
- *(Erledigt 13:12, `923bf4dd`, naechster Abschnitt.)* Offen im Code: Graph-Versand (Client-Zertifikat aus LocalMachineMy per Fingerabdruck, `POST /users/{absender}/sendMail`) fuer SoSafe und Shopfloor, Einstellungen Mandanten-ID, Anwendungs-ID, Fingerabdruck; baut Claude, sobald Alex die Werte liefert.

## Graph-Versand deployed (13:14)

- **Einrichtung ICT (Alex, 01.12. mittags):** Zertifikat „CN=BiDashboard Mailversand“ auf dem Webserver (DNS-Name `trch-webapp-bidashboard`
  zeigt auf den Host `tragvapp401`) in `LocalMachine\My`, privater Schluessel nicht exportierbar, gueltig bis 01.12.2028; Leserecht fuer
  `IIS AppPool\CSI_BIDashboard` (App-Pool der Site CSI_BIDashboard, ApplicationPoolIdentity). App-Registrierung in Entra mit hochgeladenem
  `.cer`, kein geheimer Schluessel (Leserecht fuer das Pool-Konto *nicht belegt, belegt 13:20 durch „Anmeldung pruefen“, naechster Punkt*); Exchange RBAC for Applications: Bereich „BiDashboard Absender“ = ict@ und shopfloor_CH@, Rolle
  „Application Mail.Send“; `Test-ServicePrincipalAuthorization` laut Alex fuer beide True, Gegenprobe False.
- **Stolpersteine unterwegs:** Ingos Konto hat auf `tragvapp401` keine Adminrechte (WinRM und `C$`: Zugriff verweigert), deshalb fuehrte
  Alex das Skript aus (`Downloads\BiDashboard_Mailversand_Zertifikat.ps1`, nicht im Repo). Zuerst war das Computerkonto `TRAGVAPP401$`
  statt des Pool-Kontos berechtigt; `New-ServicePrincipal` scheiterte mit der Objekt-ID der App-Registrierung (noetig ist die der
  Unternehmensanwendung). Der Dienstprinzipal ist korrigiert (Pruefung Alex True/False); ob das Leserecht inzwischen beim Pool-Konto
  liegt, ist nicht belegt (letzter Beleg: Bildschirmfoto mit dem Computerkonto).
- **Code (`923bf4dd`):** neu `Services/Mail/GraphMail.cs`: Token per Client-Credentials mit signierter Client-Assertion (RS256, x5t und
  x5t#S256), `POST /v1.0/users/{absender}/sendMail`, Token-Cache je Mandant/Anwendung/Zertifikat, bei 401 einmal neues Token. Fehler
  nennen den Schritt: Zertifikat, Schluessel (Leserecht), Anmeldung (AADSTS-Text), Graph (bei 403 Hinweis Exchange-Freigabe, bis 2 h
  Verzoegerung), Netz (Firewall/Proxy, optional `GraphMail:Proxy`). Gemeinsamer Abschnitt `GraphMail` (TenantId, ClientId, Zertifikat,
  Speicher, Proxy), per PostConfigure in `SoSafe:Mail:Graph` und `Shopfloor:Mail:Graph`. SoSafe: `SoSafe:Mail:Weg` = `smtp`|`graph`
  (gilt fuer test und echt), Reiter Versand zeigt Weg und Knopf **„Anmeldung pruefen (ohne Mail)“**. Shopfloor: `Shopfloor:Mail:Modus`
  neu auch `graph`, bleibt `aus`. Tests 1'985/1'985 (13 neue in `GraphMailTests`, nur erfundene IDs und ein im Test erzeugtes Zertifikat).
- **Server:** `appsettings.Production.json` (nur auf dem Share) um `GraphMail` mit den Werten von Alex und `SoSafe:Mail:Weg` = `graph`
  ergaenzt; Sicherung der Vorfassung im Scratchpad. Ausgehend sind `login.microsoftonline.com` und `graph.microsoft.com` schon fuer den
  SharePoint-Zugriff freigegeben (`docs/DATENQUELLEN_FIREWALL_TRAGVAPP401_2026-09-10.md`). Die Werte stehen bewusst nicht im Repo (oeffentlich). Das Deploy-Werkzeug laesst
  die Datei stehen (kein DeleteExistingFiles), nach dem Deploy geprueft.
- **Deploy 13:12** mit dem Werkzeug, Commit-Zeile `923bf4dd`, bitgleich, Release-Tests 1'985/1'985; Alarm nur `-wal`/`-shm` (Haupt-DB
  wieder da, Handbestellwesen/Shopfloor legen sie beim naechsten Zugriff an). Serverprotokoll nach dem Start ohne Fehler.
- **Produktiv geprueft 13:20 (Claude im Arbeits-Chrome, Seite von Ingo entsperrt):** Reiter Versand zeigt Modus test, Weg „Microsoft Graph
  (Zertifikat …F75E9E)“, Absender ict@, Testempfaenger Ingo; „Anmeldung pruefen (ohne Mail)“ meldet „Anmeldung bei Entra erfolgreich“.
  Damit belegt: Zertifikat gefunden, Schluessel fuer den App-Pool lesbar, Netz und App-Registrierung in Ordnung.
- **Testmail 13:22 (Freigabe Ingo „ja testmail“):** Reiter Wochen, KW 48, 2 Mails (Modus test, beide an Ingo) -> „2 Mails versendet (Test),
  0 Fehler“; beide um 13:21 in Ingos Posteingang, Absender ICT@trafag.com (Anzeigename „ICT“ aus dem Postfach, Graph uebernimmt
  `AbsenderName` nicht). **Exchange-Freigabe belegt, Graph-Versand funktioniert Ende zu Ende.** Auffaellig: Anrede „Guten Tag Nachname,
  Vorname“ (AD-Anzeigename), Entscheid Ingo offen.
- **Naechste Schritte Ingo:** ~~Reiter Versand: Weg pruefen, Anmeldung pruefen~~ (erledigt), dann
  Testversand (Modus test, alles an Ingo). Erst danach `SoSafe:Mail:Modus` = `smtp` (echt). Shopfloor: `Shopfloor:Mail:Modus` = `graph`
  und `SendenAb` setzen, sobald Fabio das Einschalten freigibt.
- **Erneuerung:** Zertifikat laeuft am 01.12.2028 ab (Anleitung Abschnitt 9); Fehlertext nennt das Ablaufdatum.

## Klick-Stufen nach den Regeln der IT-Sicherheit (13:35)

- **Quelle:** Entwurf der Mitarbeiterinformation der IT-Leitung vom 30.11. (Pruefung bis 01.12. 12 Uhr, noch nicht verschickt) mit Kommentar der ICT
  (Begriffe „E-Mail Phishing Simulation“ fuer die simulierten Mails, „SoSafe E-Learning“ fuer die Schulung). Regeln: wer in den letzten
  6 Monaten geklickt hat, kommt zum Refresher; ab Stichtag 1x E-Learning, 2x Gespraech Teamleiter + Gespraechsnotiz an HR, 3x zusaetzlich
  Bereichsleiter + „gelbe Karte“, 4x Pruefung disziplinarischer Massnahmen + „rote Karte“.
- **Entscheide Ingo 01.12.:** jetzt bauen, Versand bleibt Modus test bis die Information verschickt ist; Stufe zaehlt nur Klicks **ab dem
  Stichtag der Ankuendigung**; ab 2 Klicks normale Mail an den Vorgesetzten **mit HR in Kopie**, ab 3 im Hinweis fuer HR „Achtung gelbe
  Karte fuer diesen MA“, ab 4 dasselbe mit „rote Karte“. Bereichsleiter bekommt keine Kopie (steht nur in der Regel im Text).
- **Umsetzung (`d0bccb10`, deployed 13:33):** `SoSafe:Mail:RegelnAb` (JJJJ-MM-TT, leer = noch nicht in Kraft: alle Klicks fuehren zum
  Refresher-E-Learning, keine Stufe, keine HR-Kopie) und `SoSafe:Mail:HrKopie` (Adressen mit ; getrennt). Stufe je Person = zaehlende
  Klicks (fraglich nur wenn bestaetigt) ab Stichtag bis Ende des Berichtszeitraums, ueber alle Daten. Mail je Person mit „Massnahme: …“,
  Regelblock, ab Stufe 2 Abschnitt „Hinweis fuer HR (in Kopie)“; Betreff „E-Mail Phishing Simulation: Klicks in Ihrem Team“ (englisch
  entsprechend). HR-Kopie nie im Modus test (dort Zeile „[TEST] Kopie ginge an: …“); im Modus echt fehlt der Versand, solange ein
  Stichtag gesetzt, aber keine HR-Adresse eingetragen ist. Reiter Versand zeigt Stufen-Stand und HR-Kopie. Tests 1988/1988.
- **Ueberholt:** der bisherige Satz „erhalten eine Ermahnung und danach eine Schulung“ (Abschnitt 2/Mailtext).
- **Produktiv geprueft 13:37 (Chrome, nur Mail-Vorschau, nichts versendet):** Stichtag voruebergehend 01.06.2026 in
  `appsettings.Production.json`, Erstbericht: Vorschauen zeigen je Person die richtige Massnahme fuer 1, 2, 3 und 4 Klicks (gelbe/rote
  Karte), Regelblock, „Hinweis fuer HR (in Kopie)“ nur ab 2 Klicks, gemischtes Team mit englischem Teil (Action, Note for HR, red card);
  Reiter Versand zeigte „Klick-Stufen: in Kraft seit 01.06.2026; HR-Kopie: keine Adresse“. Danach Stichtag wieder entfernt (leer).
- **Testmails je Stufe 13:39 (Wunsch Ingo, Modus test, alle an Ingo):** Teststichtag nochmals 01.06., Reiter Wochen KW 48 (2 Mails: 2. und
  4. Klick/rote Karte) und KW 46 (4 Mails: 1. Klick ohne HR, 2. Klick, 3. Klick/gelbe Karte, englische Mail mit 2. Klick), je „0 Fehler“,
  alle sechs 13:38/13:39 in Ingos Posteingang; Zeile „[TEST] Kopie an HR noetig, aber keine HR-Adresse eingetragen“ erscheint ab 2 Klicks.
  Stichtag danach wieder entfernt.
- **Offen Ingo:** Stichtag (Versanddatum der Information) ~~und HR-Adresse~~ nennen (*HR ueberholt, naechster Abschnitt*), dann trage ich ihn in
  `appsettings.Production.json` ein; danach Testmail, dann echt (Modus smtp, Weg bleibt graph). Anrede „Guten Tag Nachname, Vorname“ offen.

## Vorerst ohne Mail an HR, fruehere Klicks in der Mail, Anleitung (14:01)

- **AD geprueft (nur gelesen, 01.12.):** keine eigene HR-Adresse (kein hr@/personal@, kein Verteiler, keine Gruppe mit Mail; Abteilung/Funktion
  „HR“/„Personal“ im AD nicht gepflegt). HR-Ansprechpartnerinnen sind nur aus Ingos Mailverkehr bekannt (HR-Cockpit), nicht aus dem AD.
- **Heikler Punkt:** HR-Personen nehmen selbst an der Simulation teil; im Test (Stichtag 01.06.) stand eine HR-Mitarbeiterin mit 2 Klicks im Team
  ihrer Vorgesetzten, die ebenfalls HR ist. Direkte HR-Adressen haetten ihr den HR-Hinweis ueber sich selbst geschickt (Interessenkonflikt),
  der Vorgesetzten die Mail doppelt. Gefunden durch Zufall beim Stufentest, kein systematischer Abgleich aller HR-Personen.
- **Entscheid Ingo 01.12.:** „ohne Mail an HR, wir wuerden das spaeter miteinbauen, aber notieren“. Umgesetzt `e882fe17` (deployed 13:55):
  HR-Kopie und „Hinweis fuer HR“ nur mit eingetragener `SoSafe:Mail:HrKopie`; fehlende HR-Adresse blockiert den Versand nicht; Reiter
  Versand zeigt „HR-Kopie ab 2 Klicks: aus“. Der Regelblock nennt weiter „Gespraechsnotiz an HR“ (die schickt der Teamleiter).
- **Fuer spaeter (offen):** (1) HR-Sammelpostfach bei der ICT bestellen (empfohlen, ueberlebt Personalwechsel, HR regelt den Zugriff);
  (2) Regel „keine HR-Kopie an Betroffene“: HR-Adresse auslassen, wenn sie selbst unter den Klickenden steht, und keine doppelte Mail,
  wenn eine HR-Person die Vorgesetzte ist; (3) Umgang mit HR-eigenen Faellen von HR/IT-Leitung entscheiden lassen; (4) vorher alle
  HR-Personen systematisch gegen die Klicks abgleichen.
- **Fruehere Klicks (Wunsch Ingo nach Testmail):** Mail zeigt je Person unter den Klicks des Zeitraums „fruehere Klicks seit <Stichtag>
  (zaehlen fuer die Massnahme)“, englisch „earlier clicks since … (counted for the action)“; nur zaehlende Klicks ab Stichtag vor dem
  Zeitraum, ohne Stichtag keine. `457cc533`, deployed 13:59 (bitgleich, Alarme nur Checkpoints/-wal/-shm). Tests 1988/1988.
- **Anleitung Wochenversand:** `DownloadsAnleitung_SoSafe_Wochenversand.pdf` (*14:07 neu mit echten Screenshots der Seite, 5 Seiten, Namen geschwaerzt bzw. weggeschnitten, Sendeknopf nur bis zur Bestaetigung geklickt und abgebrochen; davor 4 Seiten Skizzen*; Quelle im Scratchpad):
  einmalig Modus echt und Stichtag, dann je Woche entsperren, Import, Fraglich/Ohne Vorgesetzten, Reiter Wochen, Senden mit Bestaetigung,
  Kontrolle im Reiter Versand, Fehlerbilder.

- **Test fruehere Klicks 14:11 (Wunsch Ingo):** Teststichtag nochmals 01.06., Reiter Wochen KW 48 (2) und KW 46 (4), Modus test, je „0 Fehler“,
  alle sechs 14:10/14:11 bei Ingo. Vorschau KW 48 zeigt z. B. „fruehere Klicks seit 01.06.2026 (zaehlen fuer die Massnahme)“ mit drei
  frueheren Klicks und Massnahme 4. Klick/rote Karte; ohne HR-Adresse keine HR-Zeilen mehr. Stichtag danach wieder entfernt.
- **Abnahme Ingo 14:24:** „passt tiptop“ zu den Testmails mit frueheren Klicks. Naechste Schritte: Stichtag nennen (Versand der Information
  der IT-Sicherheit), dann trage ich `SoSafe:Mail:RegelnAb` ein und stelle `Modus` auf `smtp` (echt, Weg graph); Entscheid Anrede offen;
  HR-Kopie spaeter (Abschnitt „Vorerst ohne Mail an HR“).
- **Ansprechpartner 14:29 (Wunsch Ingo):** Mailtext „Bei Fragen wenden Sie sich an <Ansprechpartner>“ (englisch „please contact …“) statt
  „an die ICT“; Wert `SoSafe:Mail:Ansprechpartner` nur in `appsettings.Production.json` auf dem Server (Person aus der Geschaeftsleitung,
  Name bewusst nicht im Repo), leer = „die ICT“. `11530e83`, deployed 14:28, bitgleich, Tests 1'988/1'988.

## Mailtext und Versandplan nach Vorgaben der IT-Leitung (15:35)

- **Mailtext (`832bba3c`, deployed 15:16):** Begruendung oben (warum die Simulation, deutsch/englisch), Regeln im Wortlaut der IT-Leitung
  („1x Klicken: Verpflichtendes Phishing Training“, „2x: Gespraech mit Teamleiter (Gespraechsnotizen an HR)“, „3x: … Teamleiter und
  Bereichsleiter …: gelbe Karte“, „4x: Weitere disziplinarische Massnahmen falls noetig: rote Karte“). Satz „Bei Fragen wenden Sie sich an …“
  und die Einstellung `Ansprechpartner` entfernt (*ueberholt: Ansprechpartner 14:28*).
- **Grafik „Naechste Schritte (Mgr Meeting 17.11.2026)“, Entscheide Ingo 01.12.:** 1 Klick: Mail an die Person selbst (Auftrag Training),
  ohne Vorgesetzte. Schweiz (Nutzergruppe CH): 2 Klicks an den Teamleiter (Vorgesetzter AD/von Hand), ab 3 Klicks an den Bereichsleiter
  = Vorgesetzter des Teamleiters im AD (ohne Teamleiter; fehlt er im AD, geht die Mail an den Teamleiter mit Hinweis). Tochtergesellschaften
  ab 2 Klicks an den Laenderverantwortlichen (Gruppenregeln: GFS, Indien, Tschechien → Florian Waechter; MS/MSA, Sales DE, Japan, USA,
  ES, IT, PL, FR, UK → Heiko Ulmer). HR „kontrolliert“ = ab 2 Klicks in Kopie (Schweiz und Tochtergesellschaften), sobald `HrKopie`
  eingetragen ist; hr@trafag.com gibt es im AD noch nicht (ICT anlegen). AD-Pruefung 01.12.: 42 von 49 Teamleitern haben einen manager.
- **Umsetzung (`369a7013`, deployed 15:34):** neu `Modules/SoSafe/SoSafeVersandPlan.cs` (Rollen Mitarbeitende/Teamleiter/Bereichsleiter/
  Laenderverantwortlicher, Hinweise fuer deaktivierte Konten, fehlende Vorgesetzte, fehlende Bereichsleiter), Personenmail
  `SoSafeMailText.FuerPerson`, Vorgesetztenmail je Rolle (Betreff „Klicks in Ihrem Team/Bereich/Verantwortungsbereich“, Bereichsleiter
  sieht den Teamleiter je Person, Auftrag je Rolle), Bereichsleiter-Abfrage im AD mit 1 h Zwischenspeicher (`SoSafeService.Bereichsleiter`).
  Seite: Knopf „Mails senden“, Abschnitt „Versandplan“ mit Empfaenger, Rolle, Personen, Status und Vorschau; Mails an Mitarbeitende
  aufklappbar. Protokoll: Name mit Rolle. Ohne Stichtag gehen alle Mails als Refresher an die Personen selbst. Tests 1'991/1'991.
- **Anleitung PDF** nennt noch den Knopf „Mails an Vorgesetzte senden“ und den alten Ablauf; nachzufuehren.
- **Testmails Versandplan 15:40:** Teststichtag 01.06., Reiter Wochen KW 48 (Teamleiter, Bereichsleiter) und KW 46 (Person, Teamleiter,
  Bereichsleiter, Laenderverantwortlicher englisch), Modus test, „0 Fehler“, alle sechs 15:39/15:40 bei Ingo; Rollen in der Zeile „ginge an“.
  Stichtag danach entfernt. AD-Abdeckung (Personen mit Klick): Schweiz 135, Teamleiter 131, Bereichsleiter 124; uebrige Laender 76/21/10
  (fuer sie gilt die Laenderliste).

## Outbox (02.12. 07:27)

- **Wunsch Ingo 02.12.:** Versand nicht mehr direkt, sondern ueber eine Outbox: Text, Empfaenger, Cc und Bcc sichtbar (so wohin die Mail
  wirklich ginge), Auswahl per Checkbox, „Markierte versenden“; spaeter zusaetzlich ein Knopf „automatisch versenden“ (noch nicht gebaut).
- **Umsetzung (`b419b83c`, deployed 07:25, bitgleich, Tests 1'992/1'992):** neu `Modules/SoSafe/SoSafeOutbox.cs` und Tabelle `Outbox`
  in `sosafe.db` (beim Start per `CREATE TABLE IF NOT EXISTS` auch in der bestehenden DB angelegt, auf dem Server nachgeprueft). Reiter
  Erstbericht/Wochen: Knopf **„In Outbox legen (n)“** (statt „Mails senden“); legt den Versandplan als Entwuerfe ab, ersetzt offene
  Eintraege desselben Zeitraums und Empfaengers, ueberspringt schon echt Gesendetes (ausser „erneut senden“). Neuer Reiter **Outbox (n)**:
  Zeitraum, Rolle, An, Cc (HR ab 2 Klicks, sobald eingetragen), Bcc (`SoSafe:Mail:BccKopie`, neu, leer), Betreff, Status, Text aufklappbar;
  „Alle offenen markieren“, „Markierte versenden (n)“ mit zweitem Klick zur Bestaetigung, „Markierte verwerfen“, „auch gesendete anzeigen“.
  Status entwurf → test (Modus test: nur an den Testempfaenger, Kopf mit An/Cc/Bcc) → gesendet (echt, einmal je Empfaenger und
  Zeitraum) bzw. fehler/verworfen. Jede Sendung steht weiter im Reiter Versand (Protokoll).
- **Anleitung PDF** (Downloads) beschreibt noch den direkten Versand; nachzufuehren.

## Reiter als Unterpunkte im linken Menue (02.12. 08:45)

- **Wunsch Ingo 02.12.:** die Reiter (Erstbericht, Wochen, Fraglich, Ohne Vorgesetzten, Gruppen und Regeln, Import, Outbox, Versand)
  links im Menue als Unterpunkte, weil man sonst ueber Kacheln und Grafiken lange zum Reiter scrollen muss.
- **Umsetzung (`cd3066e2`, deployed 08:40, bitgleich, Tests 1'994/1'994):** Menueeintrag `network-sosafe` (unter Netzwerk) ist jetzt eine
  Gruppe mit neun Unterpunkten: Uebersicht (`/sosafe`, wie bisher mit Kacheln, Grafiken und Reitern) und je Reiter `/sosafe/{reiter}`
  (`erstbericht`, `wochen`, `fraglich`, `ohne-vorgesetzten`, `gruppen`, `import`, `outbox`, `versand`; Liste `SoSafeSeite.Reiter`). Eine
  Reiter-Adresse zeigt den Reiter direkt oben, ohne Kacheln und Grafiken; ein Klick auf einen anderen Reiter nimmt die Adresse mit, damit
  das Menue den richtigen Unterpunkt markiert. Der bestehende Link-Eintrag in der Produktiv-DB wird beim Start einmalig zur Gruppe
  umgestellt (Sichtbarkeit bleibt). Zaehler wie „Fraglich (75)“ stehen nur auf den Reitern, nicht im Menue.
- **Produktiv geprueft 08:44:** Menue zeigt unter Netzwerk > SoSafe Analytics die neun Unterpunkte mit richtigen Adressen. Die
  Reiteransicht hinter dem Passwort ist noch nicht im Browser angesehen (Seite nach dem Neustart gesperrt, entsperrt nur Ingo).

## Versand echt, Stichtag 02.12.2026 (02.12. 09:09)

- **Entscheid Ingo 02.12.** (Begruendung Ingo: mit der Outbox ist alles soweit scharf, Falsches wird vor dem Senden verworfen; Rueckfrage
  mit Auswahl beantwortet): Versand auf echt, Klick-Stufen ab dem Tag der Kaderinfo von Oscar, **02.12.2026**.
- **Server** `appsettings.Production.json`, Abschnitt `SoSafe:Mail`: `Modus` test → **smtp** (Weg bleibt graph, Absender ict@; *seit 09:22 heisst der Wert „echt“, siehe unten*),
  `RegelnAb` = **2026-12-02**; `TestEmpfaenger` bleibt eingetragen (zurueck auf test genuegt `Modus`). Sicherung der Datei vorher im
  Scratchpad. Kein Deploy; die App liest die Datei bei Aenderung neu ein. HR-Kopie bleibt aus (`HrKopie` leer, Entscheid 01.12.).
- **Wirkung:** „Markierte versenden“ in der Outbox geht jetzt an die echten Empfaenger (An/Cc/Bcc wie angezeigt), einmal je Empfaenger
  und Zeitraum. Gesendetes laesst sich nicht zurueckholen, nur vorher verwerfen. Gezaehlt wird ab dem 02.12.: alle Klicks davor sind
  Refresher an die Person und erscheinen unter „fruehere Klicks“; Teamleiter-, Bereichsleiter- und Laendermails entstehen erst mit
  Klicks ab dem 02.12. (fruehestens Wochenbericht KW 49).
- **Achtung Outbox:** Entwuerfe, die vor 09:09 abgelegt wurden, tragen den Text ohne Stichtag und Status test zaehlt als offen. Vor dem
  ersten echten Versand offene Eintraege verwerfen und den Bericht neu „In Outbox legen“.
- **Noch offen:** Reiteransicht und Modusanzeige im Browser ansehen (Seite gesperrt, Ingo entsperrt); HR → P&C im Text (Laura); hr@;
  Anleitung PDF auf Outbox nachfuehren; Rechtsfrage DE/AT/IT (Empfehlung an Oscar/HR).

## Bezeichnungen korrigiert (02.12. 09:24)

- **Auftrag Ingo 02.12.** („prüfe alle Bezeichnungen“, danach „korrigieren alles“), ausgeloest durch die Frage, warum „smtp“ steht,
  obwohl ueber Graph versendet wird.
- **Umsetzung (`070b4cd5`, deployed 09:21, bitgleich, Tests 1'995/1'995):** (1) Modus heisst **echt** (`SoSafe:Mail:Modus` = echt,
  der alte Wert smtp gilt weiter; Anzeige `ModusText` aus/test/echt); Server um 09:22 auf „echt“ umgestellt. (2/3) Hinweis im Reiter
  Versand: versendet wird im Reiter Outbox, echt hoechstens einmal je **Empfaenger** und Zeitraum. (4) Protokoll-Spalten „Empfaenger
  (Rolle)“, „gesendet an“, „Fehlklicks“. (5) Outbox-Status lesbar: Entwurf, im Test gesendet (offen), gesendet, Fehler (offen),
  verworfen. (6) Zeitraum lesbar: „KW 48/2026 (23.11. bis 29.11.2026)“ bzw. „Erstbericht … bis …“ statt Schluessel. (7) Kachel
  „Wiederholer (mehr als 1 Fehlklick)“ statt „Wiederholungstaeter“. (8) Wochen-Tabelle erklaert Klickwoche gegen Versandwoche der
  Grafiken; Spalte „Klicks inkl. fraglich“. (9) Zaehlungen heissen „Fehlklick(s)“; die Regeln behalten „Klick“ wie im Wortlaut der
  IT-Leitung; Spalte „Einzelne Klicks (Datum, Simulation)“. (10) Knopf „Graph-Anmeldung prüfen (ohne Mail)“. (11) Rolle
  „Länderverantwortlicher“ (bestehende Outbox-/Protokollzeilen behalten den alten Text). Dazu echte Umlaute in allen sichtbaren Texten
  und Meldungen der Seite. Die Mailtexte selbst sind unveraendert (offen nur HR → P&C).

## Versand nach der Kaderinformation von Oscar (02.12. 10:20)

- **Anlass:** Kaderinformation „IT-Sicherheit: Gemeinsam besser gegen Cyberangriffe geschützt“ (Oscar Schwark, CIO, 02.12. 09:52, an das
  Kader; von Alex an Ingo mit der Frage, ob der Prozess der Kommunikation entspricht). Abgleich (Chat 02.12.): drei Abweichungen (wer die
  Mails bekommt, ab wann Klicks zaehlen, Log fuer P&C), dazu fruehere Klicks nur im ersten Mail und „P&C“ statt „HR“.
- **Entscheide Ingo 02.12.:** „passe das an wie im Mail beschrieben“; Stichtag **bleibt 02.12.2026** (Rueckfrage beantwortet: keine
  rueckwirkenden Karten fuer Klicks vor der Ankuendigung; das „seit 01.06.2026“ in Oscars Beispiel stammt aus unserer Testmail).
- **Umsetzung (`c4b2d55b`, deployed 10:15, bitgleich, Tests 2'002/2'002):**
  - Schweiz: jede Woche **eine Mail je Teamleiter mit allen seinen Mitarbeitenden mit Klick** (jede Stufe), **Bereichsleiter**
    (Vorgesetzter des Teamleiters im AD) **in Kopie**; fehlt er, ohne Kopie mit Hinweis. *Ueberholt:* Abschnitt 15:35 vom 01.12. „2 Klicks an
    den Teamleiter, ab 3 an den Bereichsleiter ohne Teamleiter“.
  - 1. Klick (und Refresher) weiter zusaetzlich an die Person selbst (Auftrag Phishing Training).
  - Tochtergesellschaften unveraendert (ab 2 Klicks an die Laenderverantwortlichen); die Kaderinformation gilt fuer Bubikon.
  - **P&C-Log:** eine Mail mit allen Personen, Gruppe, Vorgesetztem, Klicks und Massnahme, deutsch, an `SoSafe:Mail:PncLog` (erste Adresse An,
    weitere Cc). **Adresse noch leer**, der Versandplan zeigt dann den Hinweis „P&C-Log nicht geplant“. Damit kommt die am 01.12.
    zurueckgestellte Frage (Mail an HR, Datenschutz, Sammelpostfach) wieder auf den Tisch: Adresse von P&C/Laura bzw. Alex noetig.
  - **Fruehere Klicks nur im ersten echten Mail je Empfaenger** (gesendete Mails im Protokoll; Testmails zaehlen nicht). Klicks ab
    Stichtag vor dem Zeitraum „zaehlen fuer die Massnahme“, Klicks **vor dem Stichtag** „nur zur Information“. Die Massnahme mit
    Klicknummer steht in jedem Mail.
  - **„HR“ → „P&C“** in allen Texten (Regeln, Massnahme, Auftrag, Hinweis, Protokoll „Cc P&C“). Teamleiter-Auftrag: Massnahme je Person
    umsetzen, ab 2. Klick Gespraech mit Notiz an P&C, ab 3. zusammen mit dem Bereichsleiter.
  - **Outbox:** „In Outbox legen“ verwirft offene Eintraege desselben Zeitraums, deren Empfaenger nicht mehr im Plan steht (z. B. alte
    Bereichsleiter-Mails). Neu **„Markierte als Test senden“** an eine Adresse der eigenen Domaene (@trafag.com), unabhaengig vom Modus,
    Status bleibt, Protokoll „test“ (zaehlt nicht als gesendet) — fuer Alex zum Selbsttesten waehrend der Modus echt ist.
  - Versandplan auf der Seite mit Spalte „Kopie“.
- **Sprache (Hinweis Oscar 02.12.: ausserhalb Bubikon und Deutschland englisch):** gilt bereits: deutsch fuer CH, MSATRDE (MS/MSA),
  DE-GFS, TRDE (Sales DE) und **AT**; alle anderen englisch. Offen: Oesterreich (6 Personen) nach Oscars Wortlaut englisch? Entscheid Ingo.
- *Nachtrag 10:38, produktiv geprueft (Ingo hat entsperrt, Tab nicht neu geladen):* Reiter Versand zeigt „Modus: echt, Weg: Microsoft
  Graph“, Klick-Stufen seit 02.12.2026, Hinweis P&C-Log. KW 48: Versandplan 4 Mails (2 Mitarbeitende, 2 Teamleiter, je Bereichsleiter in
  Kopie aus dem AD, plausibel); „In Outbox legen“: 2 neu, 2 offene ersetzt. **Testversand** der 4 Entwuerfe an Ingo ueber „Markierte als
  Test senden“: 4 gesendet, 0 Fehler, Status blieb Entwurf, Protokoll „Test“. Teamleiter-Text geprueft (Kopie-Zeile, fruehere Klicks vor
  dem Stichtag „nur zur Information“, P&C, Massnahme). Echt wurde nichts versendet; die 4 Entwuerfe KW 48 liegen offen in der Outbox.
  Nebenbefund: SoSafe-Vorlagen enthalten teils Platzhalter im Betreff (z. B. „$NICKNAME$ geteiltes Dokument“), kommt so aus dem Export.
- **Anleitung fuer Alex** (Auftrag Ingo „Doku fuer Alex, wie er Mails in die Outbox legt und selber testen kann, als PDF auf meinen
  Desktop“): `Anleitung_SoSafe_Outbox_Alex.pdf` auf Ingos Desktop (OneDrive), 5 Seiten mit fuenf Screenshots (echte Namen, deshalb
  nicht im Repo; Hinweis „nur intern“ im PDF, ohne Passwort). Inhalt: Zugang, wer bekommt welche Mail, Woche in die Outbox, Selbsttest,
  Mailtext, echt versenden (zweiter Klick), Reiter Versand, Server-Schluessel. Die alte `Anleitung_SoSafe_Wochenversand.pdf` (direkter
  Versand) ist damit *ueberholt*.
- **Noch offen:** P&C-Adresse; AT-Sprache; Rechtsfrage DE/AT/IT.

## Musterfaelle in der Outbox (02.12. 11:12)

- **Wunsch Ingo 02.12.:** „Mails fuer verschiedene Faelle in die Box legen, 1 Falschklick, 2 und mehr, dann habe ich alle Faelle und sehe,
  wer was bekommt“. Echte Faelle ab 2 Klicks gibt es mit Stichtag 02.12. noch nicht.
- **Umsetzung (`7dc2a549`, deployed 11:10, bitgleich, Tests 2'004/2'004):** Knopf **„Musterfälle in Outbox legen“** im Reiter Outbox
  (`Modules/SoSafe/SoSafeMuster.cs`). Erfundene Personen und Adressen `@muster.invalid`, Zeitraum „Musterfälle (erfunden, nur Test)“
  (erste volle Woche nach dem Stichtag): Schweiz Anna (1. Klick, mit einem Klick vor dem Stichtag), Beat (2.), Carla (3., gelbe Karte),
  Daniel (4., rote Karte) unter „Muster Teamleiter“ mit „Muster Bereichsleiter“ in Kopie; USA Emma (1. Klick, Mail an die Person, englisch)
  und Frank (2. Klick, an „Muster Länderverantwortlicher“, englisch); P&C-Log an `p-und-c@muster.invalid` (nie an die echte P&C-Adresse).
  Ergibt 5 Mails: Anna, Emma, Teamleiter, Laenderverantwortlicher, P&C. Erneutes Ablegen ersetzt die offenen Musterfaelle.
  **Echter Versand wird abgewiesen** (Fehler „Musterfall (erfunden): nur mit Markierte als Test senden“), Testversand an die eigene
  Adresse geht.

## Outbox-Eintraege bearbeiten (02.12. 11:23)

- **Wunsch Ingo 02.12.:** in der Outbox eine Mail anwaehlen und Empfaenger, Cc usw. anpassen („Default ueberschreiben“), praktisch fuer
  Tests und wenn etwas falsch laeuft („Edit-Button“).
- **Umsetzung (`851bab6c`, deployed 11:21, bitgleich, Tests 2'005/2'005):** Knopf **„Bearbeiten“** je offenem Eintrag (Entwurf, im Test
  gesendet, Fehler): Name, An (genau eine Adresse), Cc und Bcc (mit ; getrennt), Betreff, Text. Jede Adresse wird geprueft, nur
  `@trafag.com` (Absender-Domaene), bei Musterfaellen auch `@muster.invalid`. **Absender bleibt ict@** (Exchange erlaubt der App nur dieses
  Postfach). Status zeigt „angepasst <Benutzer> <Zeit>“ (neue Spalte `Angepasst`, beim Start per ALTER TABLE nachgezogen, auf dem Server
  geprueft). Echter und Testversand nehmen die angepassten Werte. **Erneutes „In Outbox legen“ derselben Woche setzt angepasste Eintraege
  auf den Versandplan zurueck** (bzw. verwirft sie, wenn die geaenderte Adresse nicht im Plan steht). Gesendete Eintraege sind nicht mehr
  anpassbar.
- *Nachtrag 11:31 (Auftrag Ingo „neues PDF fuer Desktop, Seite entsperrt“):* Musterfaelle produktiv abgelegt (5 Entwuerfe, Zeitraum
  Musterfaelle), Bearbeiten-Formular am Musterfall geoeffnet und ohne Speichern abgebrochen. `Anleitung_SoSafe_Outbox_Alex.pdf` auf Ingos
  Desktop **ersetzt** (11:30, 7 Seiten, Stand `851bab6c`): neu Abschnitt 6 Musterfaelle (Tabelle, Screenshot, Ausschnitt gelbe/rote Karte)
  und 7 Eintrag bearbeiten; die Fassung von 10:36 ist ueberholt. In der Outbox liegen jetzt 4 Entwuerfe KW 48 und 5 Musterfaelle.
