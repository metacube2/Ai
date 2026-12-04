# SAP: Arbeitsweise und Werkzeuge

Stand: 2026-12-04 08:09 (Abschnitt 7: Neuauflage des SAP-Werkzeug-Pakets fuer Fabio (Desktop, Skripte mit Id-Pruefung, drei Skills, P76 Freigabe je Schritt, 72 Learnings)); davor 2026-12-03 14:08 (zitierte P76-Fassung nie schreiben als ueberholt markiert, Entscheid Freigabe je Schritt); davor 2026-11-19 (Fabios Paket `sap-werkzeug.zip` verglichen: vier korrigierte GUI-Skripte und drei P76-Exporthilfen uebernommen, Abschnitt 6 und 7; Token-Regel in Abschnitt 6 „Auswerten“); davor 2026-11-12 (Doku-Pruefung: ueberholte Stellen im Grundtext markiert, vor allem Passworteingabe, Sitzungsindex 0, Reihenfolge der Gateway-Caches, Quelltext lesen; neuer Unterabschnitt „Gateway-Caches“ in Abschnitt 3, nur aus vorhandenen Quellen zusammengetragen. Der Grundtext stammt vom 2026-09-03 und ist nicht durchgehend nachgezogen; wo er einem juengeren datierten Nachtrag, `docs/rag/LEARNINGS.md` oder `.claude/agents/sap-t76.md` widerspricht, steht das an der Stelle als Vermerk); davor 2026-09-03, Abschnitt 7 ergaenzt 2026-11-11 („Erst Plan, dann genau den Plan ausfuehren“), Nachträge bis 2026-11-06 am Ende (zuletzt SE09: Auftraege verschmelzen, Objekte von Hand aufnehmen, `SapGuiT76Hilfe.vbs`), Abschnitt 3 berichtigt 2026-11-02 (Aktivieren trotz Syntaxfehler), dazu eingeschobene Nachträge bis 2026-10-16 in den Abschnitten 0, 3 und 6

Diese Datei beantwortet eine einzige Frage: **Wie kommt eine neue Sitzung schnell zu
belastbaren SAP-Ergebnissen, ohne dieselben Sackgassen noch einmal zu durchlaufen?**
Sie ist bewusst aufgabenunabhaengig. Der fachliche Stand des ZZPRDAT-Auftrags steht in
`saptasks/zzprdat-kontext.md`.

Alles hier bezieht sich auf **T76, Mandant 100** (`travt762`). P76 ist Produktion und wird
nur nach ausdruecklicher Freigabe angefasst.

## 0. Start einer neuen Sitzung: ein Befehl, dann laeuft alles

**Voraussetzung ist einzig, dass SAP GUI mit einer angemeldeten T76/100-Sitzung offen ist.**
Danach genuegt ein Befehl, den **Ingo selbst ausfuehren muss**, weil er eine
Sicherheitsabfrage abschaltet und deshalb nicht von einem Agenten kommen darf. Aus der
Repository-Wurzel:

```
powershell -ExecutionPolicy Bypass -File .tmp_sap_probe\Set-SapScriptingWarnings.ps1 -Aus
```

Das Skript zeigt vorher und nachher die drei Werte, man sieht also sofort, ob es gewirkt
hat. Der Zielzustand ist `UserScripting 1`, `WarnOnAttach 0`, `WarnOnConnection 0`.

**Ab diesem Moment laeuft die gesamte SAP-Arbeit ohne einen einzigen Klick:** Anlegen und
Freigeben von Fertigungsauftraegen, Aendern von ABAP-Quelltext, Aktivieren von Klassen und
BAdI-Implementierungen, Ausfuehren von Reports und das Auslesen ihrer Listen. Der Agent
steuert die bereits angemeldeten Sitzungen fern.

Am Ende der Arbeit zuruecksetzen:

```
powershell -ExecutionPolicy Bypass -File .tmp_sap_probe\Set-SapScriptingWarnings.ps1 -Ein
```

Drei Stolpersteine, die sonst Zeit kosten:

* **Der Aufruf braucht das richtige Verzeichnis.** Aus `C:\Users\koi` heraus gibt es
  `.tmp_sap_probe` nicht, und PowerShell meldet nur, die Datei existiere nicht. Der Befehl
  hat dann nichts getan.
* **Wirken die Warnungen weiter, SAP Logon samt allen Sitzungen neu starten.** SAP GUI liest
  die Einstellung beim Verbindungsaufbau.
* **Das SAP-Passwort wird fuer diesen Weg nicht gebraucht.** Es gehoert zu SapProbe, das
  eine eigene RFC-Verbindung an der GUI vorbei aufbaut. Fuer alles, was ueber die
  Oberflaeche geht, ist es ueberfluessig. Wer die Struktur eines Objekts braucht, das die
  GUI nicht herausgibt, kommt oft auch mit `ASSIGN COMPONENT` zur Laufzeit ans Ziel; siehe
  Abschnitt 13.

### Welche Verbindung, welche Sitzung (seit 2026-10-15)

Sind P76 und T76 zugleich offen, ist die Reihenfolge der Verbindungen zufaellig; am 2026-10-15 war P76 die erste.
Viele Skripte nahmen fest `app.Children(0)` und brachen nur dank der Pruefung „Sitzung ist nicht T76“ ab. Neun
Skripte suchen die T76-Verbindung jetzt selbst (`SapGuiSe11Aendern`, `SapGuiStrukturFelder`, `SapGuiWaehrungsref`,
`SapGuiAktivierenNeuerAuftrag`, `SapGuiInaktiveLokalAktivieren`, `SapGuiKlasseAendernMitAuftrag`, `SapGuiAuftragDialog`,
`SapGuiAuftragNeu`, `SapGuiSetReportSourceAuftrag`); der Sitzungsindex zaehlt dann innerhalb der T76-Verbindung. Die
uebrigen Skripte vor Gebrauch genauso umstellen. **Nie in eine Sitzung schreiben, in der Ingo gerade arbeitet**: erst die
Sitzungen auflisten (Transaktion je Sitzung), dann mit `CreateSession` eine eigene oeffnen.

*(Ergaenzt 2026-11-12, Doku-Pruefung, nur aus vorhandenen Quellen:* Geltende Regel aus `.claude/agents/sap-t76.md`: „immer in
einer **eigenen** Sitzung arbeiten, Ingos Sitzungen (`ses[0]`) nie benutzen, eigene Sitzung am Ende schliessen.“
`docs/rag/LEARNINGS.md` 2026-10-22: „Sitzung nur ueber `.Id` plus `SystemName`/`Client` waehlen, nie ueber den Index in
`Children`“. Dafuer gibt es seit dem 2026-11-06 `SapGuiT76Hilfe.vbs` (Abschnitt 6, Tabelle „Entwicklungsobjekte aendern und
aktivieren“): `neu` oeffnet eine eigene Sitzung und merkt sich deren Id, jeder weitere Befehl bricht ab, wenn die Sitzung nicht
diese Id hat. Dazu LEARNINGS 2026-11-11: „bei `neu` vorher/nachher `info` lesen, nur weiter, wenn genau eine neue Sitzung
dazukam (`neu` nimmt sonst still die letzte)“. Aeltere Stellen dieser Datei, die mit Sitzungsindex 0 oder `app.Children(0)`
arbeiten, sind an Ort und Stelle als nicht mehr gueltig markiert.*)*

### Wenn `Sessions=0` gemeldet wird: erst den Server pruefen, nicht den Arbeitsplatz

**Am 2026-09-10 zwei Stunden gekostet, deshalb hier ganz vorn.** `SapGuiInspect.vbs` meldete
`Connections=1 ... Sessions=0` — ohne jede Fehlermeldung. Das sieht aus wie ein
Arbeitsplatzproblem und ist keins: die drei Registrywerte standen richtig, Ingo hat sich
zweimal neu angemeldet, ohne Wirkung.

**Ursache war der serverseitige Profilparameter `sapgui/user_scripting`.** Er stand auf
`FALSE`, und dann gibt SAP die Sitzungen nicht an die Scripting-Schnittstelle heraus,
obwohl die Verbindung sichtbar bleibt.

Die Diagnose dauert einen Aufruf:

```powershell
cscript.exe //nologo '.tmp_sap_probe\SapGuiProbeSession.vbs'
```

Die Sonde fragt `DisabledByServer` an der Verbindung ab. Steht dort `Wahr`, ist es
zweifelsfrei der Server; alles Weitere am Arbeitsplatz ist verlorene Zeit. Gegenprobe ueber
RFC, ganz ohne GUI:

```powershell
powershell -ExecutionPolicy Bypass -File .tmp_sap_probe\RunSapProbe.ps1 `
  rfc-call TH_GET_PARAMETER --param "PARAMETER_NAME=sapgui/user_scripting" --quiet
  # Datei als XSTRING (seit 2026-10-15), nur mit --confirm-write oder --dry-run:
  # rfc-call /UI5/REPO_LOAD_FROM_ZIP --set "IV_ZIP_ARCHIVE=@datei:<zip>" ... (saptasks/fiori_erste_app/NOTES.md)
```

**Behebung:** `RZ11`, Parameter `sapgui/user_scripting`, `Wert aendern` auf `TRUE`. Der
Parameter ist dynamisch, wirkt also sofort — aber **nur fuer neu aufgebaute Verbindungen**.
Eine offene Verbindung traegt weiter `DisabledByServer=Wahr`, weil SAP GUI den Wert beim
Verbindungsaufbau liest. Die Verbindung muss geschlossen und neu angemeldet werden; eine
neue Sitzung mit `/o` genuegt nicht.

**Warum es wiederkommt.** RZ11 zeigte am 2026-09-10 alle drei Stufen auf `FALSE`:
Kernel-Default, Default-Profil und Instanz-Profil, resultierende Quelle `Kernel-Default`.
Der Parameter steht also in **keiner** Profildatei. Eine Aenderung ueber RZ11 gilt bis zum
naechsten Neustart der Instanz und faellt dann still auf `FALSE` zurueck. Genau das ist
zwischen dem 2026-09-04 und dem 2026-09-10 passiert, ohne dass am Arbeitsplatz etwas
geaendert wurde. Fuer dauerhaftes Arbeiten gehoert `sapgui/user_scripting = TRUE` ueber
`RZ10` ins Instanzprofil; das ist eine bewusste Sicherheitsentscheidung und Basis-Arbeit.

**Merksatz:** die Registry am Arbeitsplatz und der Profilparameter am Server sind zwei
getrennte Schalter. Beide muessen an sein. Die Registry meldet sich mit einer Warnung oder
`Erlaubnis verweigert`, der Server meldet sich mit **Schweigen**.

### Wenn jeder Skriptaufruf haengt: es ist die Scripting-Engine, nicht der Server

Anderes Fehlerbild als `Sessions=0`, andere Ursache. Am 2026-09-11 blieb
**jeder** Aufruf stehen, auch `SapGuiInspect.vbs`, und musste nach 40 Sekunden
abgebrochen werden. Diagnose ohne Raten, in dieser Reihenfolge:

| Frage | Befehl | Befund damals |
| --- | --- | --- |
| Lebt der Server? | `RunSapProbe.ps1 table-read T001 ...` | RFC antwortet sofort |
| Arbeitet er an etwas? | `RunSapProbe.ps1 rfc-call TH_WPINFO` | alle Dialogprozesse `wartet` |
| Ist die Registry richtig? | `Get-ItemProperty 'HKCU:\Software\SAP\SAPGUI Front\SAP Frontend Server\Security'` | `UserScripting=1`, Warnungen aus |
| Gibt es das COM-Objekt? | `[Runtime.InteropServices.Marshal]::BindToMoniker("SAPGUI")` | vorhanden, bindet sofort |
| Haengt ein alter Skriptprozess? | `Get-Process cscript,wscript` | einer vom Vortag, 15:55 |
| Laeuft `saplogon` noch vom Vortag? | `Get-Process saplogon \| Select StartTime` | ja, seit 24 Stunden |

Das Ergebnis ist eindeutig: Server und Konfiguration sind in Ordnung, die
Scripting-Engine im `saplogon`-Prozess ist festgefahren. **Nur ein Neustart der
Anwendung hilft.** Die Verbindung zu trennen und neu aufzubauen reicht **nicht**
— das war der Irrtum, der eine Runde gekostet hat; `saplogon` lief dabei
unveraendert weiter, erkennbar an unveraendertem `StartTime`.

Zwei Nebenbefunde dazu:

* Ein haengengebliebener `cscript` blockiert nachfolgende Aufrufe. Vor dem
  Anwendungsneustart lohnt `Get-Process cscript` und das Beenden der Leichen.
* Weil `GetObject("SAPGUI")` in so einem Zustand blockiert statt zu scheitern,
  gehoert jeder Diagnoseaufruf in ein Zeitlimit:
  `Start-Process cscript.exe ... -PassThru` und dann `WaitForExit(40000)`.
  Sonst haengt die Sitzung des Agenten mit.

### Was ohne GUI-Scripting trotzdem geht

Der RFC-Weg ueber SapProbe ist davon voellig unberuehrt und braucht nur die
Passwortablage. Am 2026-09-10 liess sich damit die komplette Vorpruefung fuer das
CH/AT-Journal erledigen: `field-exists` fuer 25 DDIC-Felder, `table-read` mit `--fields`,
`--where` und `--rowcount` fuer Buchungskreise und Stichproben, `abap-read` fuer den
Quelltext von `Z_TRAFAG_DACH_EXPORT` und `rfc-call` fuer Profilparameter und Serverliste.

**Falle dabei:** `table-read` ohne `--fields` und `--where` liefert eine **abgeschnittene**
Liste ohne Hinweis darauf. `T001` sah so aus, als gaebe es nur zehn Buchungskreise und
keinen oesterreichischen; mit `--where "BUKRS IN ('1100','1200')"` stand `1200` sofort da.
Immer filtern, nie aus einer ungefilterten Liste auf Nichtexistenz schliessen.

**Zweite Falle:** `abap-write` scheitert an `RPY_PROGRAM_INSERT` mit `PERMISSION_ERROR`.
Der RFC-Benutzer darf keine Programme anlegen. Reports anlegen geht nur ueber die GUI.

## 1. Die drei Zugangswege und wann welcher taugt

Es gibt drei Wege ins System. Sie unterscheiden sich vor allem darin, was sie **kosten**,
nicht darin, was sie koennen.

| Weg | Kann | Kostet | Wann nehmen |
|---|---|---|---|
| **ABAP-Report, den Ingo ausfuehrt** | Lesen und Rechnen ueber beliebige Tabellen, sauber formatierte Beweisausgabe | einmal Code schreiben, dann ein Klick | **Erste Wahl fuer jede Auswertung.** |
| **SAP-GUI-Scripting** (`.tmp_sap_probe/*.vbs`) | Navigieren, Felder fuellen, Knoepfe druecken, Objekte anlegen und aktivieren | kein Passwort, aber viele Rundreisen und einige harte Grenzen | Fuer **Schreiboperationen** in SE19/SE24/SE37. |
| **SapProbe ueber RFC** (`.tmp_sap_probe/bin/.../SapProbe.exe`) | Tabellen lesen, Funktionsbausteine, ABAP lesen und syntaxpruefen | ~~**jedes Mal eine Passworteingabe durch Ingo**~~ *(Ueberholt, markiert 2026-11-12: fuer T76 laeuft `RunSapProbe.ps1` ohne Eingabe ueber die DPAPI-Ablage, Abschnitt 0 „braucht nur die Passwortablage“ und Abschnitt 9. Geltende Regel aus `.claude/agents/sap-t76.md`: „Nie ein Passwort eingeben, erfragen oder in eine Datei schreiben. Ingo musste fuer die Agentenarbeit noch nie eins eingeben.“ Keine Ablage vorhanden: anhalten und melden, nicht fragen.)* | Nur wenn kein Report moeglich ist. |

Dazu kommt ein vierter, der in der Praxis der schnellste ueberhaupt ist:

> **Ingo einen Screenshot schicken lassen.** Er kann Snips einfuegen, und das Modell kann
> Bilder lesen. Fuer alles, was am Bildschirm steht und ueber die Scripting-Schnittstelle
> nicht herauskommt, ist das die guenstigste Loesung. Am 2026-09-03 hat genau das die
> Signatur von `AT_RELEASE` und die Fehlerliste der Syntaxpruefung geliefert, nachdem
> mehrere Skriptversuche daran gescheitert waren.

**Merksatz aus dem Lauf vom 2026-09-03:** Je weiter die Arbeit fortschritt, desto besser
wurde das Verhaeltnis von Aufwand zu Ergebnis, weil der Schwerpunkt von GUI-Fernsteuerung
zu *Report schreiben, Ingo fuehrt aus, Ausgabe auswerten* wanderte. Diese Reihenfolge
gleich zu Beginn zu waehlen spart die meiste Zeit.

## 2. Harte Grenzen des GUI-Scriptings

Diese Punkte sind gemessen, nicht vermutet. Sie kosten sonst jedes Mal mehrere Versuche.

* **Seit 2026-09-30 doch lesbar, ueber die Zwischenablage:** `SapGuiReportInClipboard.vbs <SitzungsIndex>`
  markiert im angezeigten SE38-Editor alles (`SelectAll`) und waehlt `Hilfsmittel > Block/Ablage >
  Kopieren in Clipboard` (`wnd[0]/mbar/menu[3]/menu[8]/menu[3]`); danach liefert PowerShell
  `Get-Clipboard -Raw` den vollstaendigen Quelltext (belegt mit `Z_HR_KPI_CONS`, 637 Zeilen). Der Rest
  dieses Punkts gilt fuer das direkte Auslesen des Controls weiter.
* **Der ABAP-Editor laesst sich nicht direkt auslesen.** `shell.Text` liefert nur den Namen des
  Steuerelements (`SAPGUI.AbapEditor.1`). `GetUnprotectedTextPart`,
  `NumberOfUnprotectedTextParts` und `SelectedText` gibt es auf diesem Control nicht.
  Schreiben geht, Lesen nicht. Wer den Quelltext sehen muss, laesst sich einen Screenshot
  geben. *(Der letzte Satz ist ueberholt, markiert 2026-11-12: Den Quelltext liefert `abap-read` ueber RFC, auch fuer
  Klassen (Abschnitt „ABAP aus Klassen IST lesbar“, 2026-09-11). Ueber die GUI gibt es die Zwischenablage (Punkt darueber,
  seit 2026-09-30) und `SapGuiQuelltextLesen.vbs` (Abschnitt 6); beide nur in einer eigenen Sitzung, weil sie einen
  beliebigen Sitzungsindex annehmen (Abschnitt 7, Absatz „Paket fuer Fabio“ nennt `SapGuiQuelltextLesen.vbs` unter den
  ungeschuetzten Skripten; `SapGuiReportInClipboard.vbs` nimmt zudem fest die erste Verbindung, `app.Children(0)`, Zeile 9
  des Skripts).)*
* **`SelectAll` plus `ReplaceSelection` ersetzt den *gesamten* Puffer**, einschliesslich
  der Rahmenzeilen. Der einzufuegende Text muss deshalb `METHOD ... ENDMETHOD`
  beziehungsweise `FUNCTION ... ENDFUNCTION` **enthalten**. Fehlen sie, meldet SAP vier
  Fehler der Art „Zwischen CLASS ... IMPLEMENTATION und ENDCLASS duerfen nur Methoden
  definiert werden" — eine Meldung, die man leicht falsch als Feldproblem deutet.
* **`DoubleClickCurrentCell` gibt es auf `GuiTableControl` hier nicht.** Stattdessen die
  Zelle fokussieren und `SendVKey 2` senden.
* **Statusmeldungen sind unzuverlaessig.** Nach einer Syntaxpruefung im Class Builder
  bleiben `sbar.MessageType` und `sbar/pane[0]` leer, obwohl eine Fehlerliste am Bildschirm
  steht. Verlass ist nur auf **Zustandsfelder**, etwa `RSEXSCRN-ACTIVE` in SE19 oder
  `DY0200_STATUS` im Class Builder.
* **Scripting muss lokal eingeschaltet sein.** Wie, steht in Abschnitt 0. Bleiben
  `WarnOnAttach` und `WarnOnConnection` auf `1`, wird der erste Zugriff nach einer Pause
  mit „Erlaubnis verweigert: 'a.GetScriptingEngine'" abgewiesen; ein Wiederholen desselben
  Aufrufs genuegt dann. Genau das macht unbeaufsichtigtes Arbeiten unmoeglich und ist der
  Grund fuer den Freischaltbefehl.
* **Eine geschlossene Sitzung macht gehaltene Referenzen ungueltig.** Nach `/i` meldet der
  naechste Zugriff „Das aufgerufene Objekt wurde von den Clients getrennt". Der Aufruf muss
  dann einfach wiederholt werden, dann wird die COM-Verbindung neu aufgebaut.
* **Nach dem Aktivieren einer Klasse brechen laufende Sitzungen ab.** Wer eine Transaktion
  offen hat, die die alte Fassung geladen hat, bekommt beim naechsten Schritt
  `LOAD_PROGRAM_CLASS_MISMATCH`. Die Sitzung mit `/i` schliessen und neu oeffnen; nur ein
  frischer interner Modus laedt die neue Version.

## 3. Fallen beim Aktivieren

### Aktivieren aus SE38: der Dialog „Fehler beim Aktivieren" kommt auch bei WARNUNGEN

Am 2026-09-10 gemessen. Der Dialog heisst „Fehler beim Aktivieren", enthaelt aber einen
HTML-Bereich und drei Knoepfe `Aktivieren`, `Bearbeiten`, `Abbrechen`. Er erscheint
**auch dann, wenn es nur Warnungen sind**. Der HTML-Inhalt ist ueber die
Scripting-Schnittstelle nicht lesbar.

*(Der folgende Absatz ist ueberholt seit 2026-11-02 und steht nur noch als Historie da; es gilt der Absatz danach: im Dialog
`Abbrechen` druecken, nicht `Aktivieren`.)*

Erkennen, was wirklich vorliegt: `Aktivieren` druecken und danach den Programmstatus
messen. Steht `wnd[0]/usr/txtSTATUS_TEXT` auf `aktiv`, waren es Warnungen. Bei echten
Syntaxfehlern aktiviert SAP nicht.

*Widerlegt am 2026-11-02 (ZLO03 FIX 25):* SAP **hat** einen Report mit echtem Syntaxfehler aktiviert, nachdem in diesem Dialog
`Aktivieren` gedrueckt wurde (`PARAMETERS ... AS CHECKBOX ... NO-DISPLAY`); der Aufruf brach danach mit `SYNTAX_ERROR` ab (ST22).
Deshalb: im Dialog `Abbrechen` (`wnd[2]/usr/btnBUTTON_3`), Syntaxpruefung lesen, Fehler beheben und neu einspielen. Ein Durchlauf
ohne diesen Dialog ist das Zeichen fuer fehlerfreien Quelltext. Nach jeder Aktivierung den neuen Weg einmal ausfuehren und ST22 pruefen.

**Der Knopf heisst in SE38 `tbar[1]/btn[27]`, nicht `btn[21]`.** `btn[21]` gibt es dort
nicht; der Aufruf scheitert mit „The control could not be found by id".

### `abap-check --source-file` ist unbrauchbar, `abap-check` ohne Datei prueft die AKTIVE Version

Zwei Fallen an derselben Stelle, beide am 2026-09-10 gemessen:

* **Ohne `--source-file`** prueft der Befehl die **aktive** Version aus dem Repository.
  Solange die aktive Version ein leerer Rumpf ist und der neue Quelltext nur inaktiv
  vorliegt, meldet er `Syntax status OK`, obwohl der Quelltext Fehler hat. Das hat eine
  Stunde gekostet.
* **Mit `--source-file`** meldet er `ERROR subrc 4` ohne jede Detailangabe, und zwar
  **auch fuer einen trivialen, fehlerfreien Dreizeiler**. Der Befund ist damit wertlos.
  Kontrollprobe immer mit einem minimalen Report machen, bevor man auf eine Fehlermeldung
  hin den eigenen Quelltext umbaut.

**Der zuverlaessige Weg zur Fehlermeldung:** Report ausfuehren, `ST22` oeffnen, `Heute`
druecken, das ALV-Grid mit `SapGuiGridLesen.vbs` auslesen, den eigenen Dump ueber
`UNAME` und Uhrzeit finden, Zeile markieren und mit `SendVKey 2` oeffnen. Der Langtext
nennt Include, **Zeilennummer** und Fehlertext im Klartext. So wurden am 2026-09-10 zwei
Fehler gefunden, die vorher nicht sichtbar waren:

| Fehler | Ursache |
| --- | --- |
| `"TIT01" was already declared.` | `SELECTION-SCREEN ... WITH FRAME TITLE tit01` deklariert die Titelvariable **selbst**. Eine eigene `DATA`-Deklaration dafuer kollidiert. Titel stattdessen in `INITIALIZATION` fuellen. |
| Syntaxfehler in `WRITE` | `WRITE: / 'Text', lv_a + lv_b.` — **`WRITE` vertraegt keinen Rechenausdruck.** Vorher in eine Variable summieren. |

Beide Fehler brechen erst zur **Laufzeit** ab, beim Aufbau des Selektionsbildes durch
`SAPLALDB`, nicht beim Aktivieren. Ein Report kann also aktiv sein und trotzdem beim
ersten Start dumpen.

### SE11: DDIC-Struktur per Scripting anlegen

Am 2026-09-10 fuer `ZSTR_FIN_JOURNAL` gemacht. Ablauf, der funktioniert:

1. `/nSE11`, Radiobutton `RSRD1-DDTYPE` waehlen, Namen in `RSRD1-DDTYPE_VAL`, **F5**.
2. Im Dialog „Typ ... anlegen" `radD_100-STRU` waehlen, `tbar[0]/btn[0]`.
3. **Kurzbeschreibung `DD02D-DDTEXT` zuerst setzen**, sonst bricht das Sichern ab.
4. Felder eintragen: `SapGuiStrukturFelder.vbs <SitzungsIndex> <Datei>`, Datei je Zeile
   `FELDNAME;KOMPONENTENTYP`. **Danach immer ueber DD03L zaehlen.** Bis 2026-09-30 blaetterte das
   Skript um „Position + sichtbare Zeilen" und schrieb dann ab Zeile 0; SAP laesst aber nicht so
   weit blaettern, und bei `ZSTR_HR_KPI` wurde die neunte Zeile (`TEILK`) still von der zehnten
   ueberschrieben, die Struktur war trotzdem aktiv. Jetzt rechnet es die Zeile aus der tatsaechlichen
   Scrollposition. Beim erneuten Aufruf auf eine bestehende Struktur ueberschreibt es die Zeilen der
   Reihe nach, das taugt also auch zum Reparieren.
5. Aktivieren mit `tbar[1]/btn[27]`, Paket zuordnen, Auftrag bestaetigen.

**Vorher jedes Datenelement pruefen**, nicht raten:

```powershell
powershell -ExecutionPolicy Bypass -File .tmp_sap_probe\RunSapProbe.ps1 `
  table-read DD04L --fields ROLLNAME --where "ROLLNAME = 'NETDT'" --rowcount 2 --quiet
```

Am 2026-09-10 gab es `FAEDE` nicht; die Suche ueber `DD04T` mit
`ROLLNAME LIKE 'FAED%'` lieferte nur FI-CA-Elemente. Richtig fuer das klassische
Nettofaelligkeitsdatum ist **`NETDT`**.

#### Waehrungsfelder brauchen eine Referenz, sonst scheitert die Aktivierung

Fehlermeldung im Aktivierungsprotokoll:

```
ZSTR_FIN_JOURNAL-DMBTR (Bitte Referenz-Tabelle UND Referenz-Feld angeben)
```

Jedes `CURR`-Feld braucht auf dem Reiter **`tabpREFF`** („Waehrungs-/Mengenfelder")
Referenztabelle und Referenzfeld auf ein `CUKY`-Feld. Bei einer Struktur zeigt die
Referenz auf die **Struktur selbst**, etwa `DMBTR -> ZSTR_FIN_JOURNAL-HWAER` und
`WRBTR -> ZSTR_FIN_JOURNAL-WAERS`. Dafuer gibt es `SapGuiWaehrungsref.vbs`.

**Die Element-Ids dort raten nicht.** Gemessen am 2026-09-10:

| | |
| --- | --- |
| Subscreen | `ssubTS_SCREEN:SAPLSD41:2103`, nicht `2303` |
| Reitername | `tabpREFF`, nicht `tabpENTR` |
| Referenztabelle | `txtDD03P_D-REFTABLE[4,r]` |
| Referenzfeld | `txtDD03P_D-REFFIELD[5,r]` |

Immer erst `SapGuiDumpSession.vbs` auf den Reiter und die Spaltenindizes ablesen.

#### Das Aktivierungsprotokoll ist lesbar, anders als der Editor

Bei SE11 erscheint nach einem Fehler ein Dialog „Bei der Aktivierung sind Fehler
aufgetreten -> siehe Protokoll". Der Knopf `wnd[1]/tbar[0]/btn[0]` oeffnet es, und
`Get-SapList.ps1` liest es im Klartext. **Das ist der Unterschied zu SE38**, wo der
Fehler nur ueber den ST22-Kurzdump herauskommt.

#### VBScript liest Dateien mit LF nicht

`Split(txt.ReadAll, vbCrLf)` liefert bei einer Datei mit reinen LF-Zeilenenden **ein
einziges Element**, und die Schleife schreibt still nichts. Erst
`Replace(inhalt, vbCrLf, vbLf)` und dann auf `vbLf` splitten. Im Repository erzeugte
Hilfsdateien haben oft LF.

### SEGW per Scripting: der Projektbaum ist ein `SAP.TableTreeControl`

Am 2026-09-10 erschlossen. SEGW hat keine flachen Dynpro-Elemente, sondern eine
verschachtelte Splitter-Oberflaeche. Ein `SapGuiDumpSession.vbs` zeigt fast nur
`GuiContainerShell` und `GuiSplitterShell`; die Nutzlast steckt in zwei Shells:

| Shell | Bedeutung |
| --- | --- |
| `SAP.TableTreeControl.1` | der Projektbaum |
| `SAP.Toolbar.1` | die Werkzeugleiste darueber |

Die Baum-Id auf T76 lautet:

```
wnd[0]/usr/shellcont/shell/shellcont[0]/shellcont/shell/shellcont[1]/shell
```

Sie ist lang und positionsabhaengig, also **nicht** hart verdrahten, sondern aus dem
Dump ueber den Text `SAP.TableTreeControl.1` holen.

**`SapGuiBaumLesen.vbs` kann diesen Typ nicht** und stirbt mit „Bad index type for
collection access". Dafuer gibt es `SapGuiTableTree.vbs`, das ueber
`GetAllNodeKeys`, `GetNodeTextByKey` und `ExpandNode` arbeitet.

**Die Knotenschluessel sind rechtsbuendig aufgefuellte Zeichenketten**, nicht Zahlen:
der Projektknoten heisst `"          1"` mit fuehrenden Leerzeichen. Beim Aufklappen
exakt so uebergeben, sonst passiert nichts.

Aufgeklappt zeigt das Projekt vier Aeste: `Data Model`, `Serviceimplementierung`,
`Laufzeitartefakte`, `Serviceverwaltung`.

### Class Builder SE24 per Scripting: was geht und wo es hakt

Am 2026-09-10 erschlossen und am 2026-09-11 **zu Ende gebracht**: beide
Redefinitionen fuer das Journal-EntitySet sind so gesetzt, geschrieben und
aktiviert worden, ohne dass jemand von Hand klicken musste.

#### Klasse oeffnen

```
/nSE24, Feld ctxtSEOCLASS-CLSNAME setzen, dann F6 (Aendern), nicht Enter.
```

Reiter der Klassenpflege: `tabsCTS/tabpTAB_CLSD` Eigenschaften, `tabpTAB_IREL`
Interfaces, `tabpTAB_ATT` Attribute, **`tabpTAB_MTD` Methoden**, `tabpTAB_EVT`
Ereignisse, `tabpTAB_TYP` Typen, `tabpTAB_ALI` Aliasse.

Die Methodentabelle liegt unter
`tabpTAB_MTD/ssubCSS:SAPLSEOD:0253/tblSAPLSEODMC`, Spalte 0 ist
`txtDY_0253-CPDNAME`.

#### Der Redefinieren-Knopf heisst `btnPUSH_REDEFINE`

Er steht **nicht** in einer Werkzeugleiste, sondern als Druckknopf im Subscreen
der Methoden:

```
tabpTAB_MTD/ssubCSS:SAPLSEOD:0253/btnPUSH_REDEFINE
```

Daneben liegen `PUSH_PARAMETERS`, `PUSH_EXCEPTIONS`, `PUSH_EDITOR` (Quelltext),
`PUSH_DETAIL`, `PUSH_NEWLINE`, `PUSH_DELLINE`, `PUSH_SORT`, `PUSH_FIND`,
`PUSH_NEXT` und `PUSH_UNDO_REDEFINITION`. In den Menues gibt es **kein**
Redefinieren; `Springen > menu[7]/menu[1]` heisst zwar „Redefinitionen", ist
aber nur eine Anzeige.

#### Die eigentliche Falle: man traegt den Namen gar nicht ein

Der naheliegende Weg ist, den Methodennamen in eine freie Zeile zu schreiben und
dann `PUSH_REDEFINE` zu druecken. Das ist falsch, und SAP meldet dann:

```
Es wird bereits ein(e) Komponente DEFINE von Klasse /IWBEP/CL_MGW_ABS_MODEL geerbt
```

Diese Meldung liest sich wie „geht nicht", heisst aber woertlich, was sie sagt:
die Komponente ist bereits geerbt, also steht sie **schon in der Tabelle**. Der
richtige Weg ist deshalb:

> Die geerbte Zeile in der Methodentabelle suchen, den Cursor mit `SetFocus` auf
> ihr Namensfeld setzen und `PUSH_REDEFINE` druecken. Nichts eintippen.

Am 2026-09-10 hat das zwei Anlaeufe gekostet, weil die Fehlermeldung als
Bedienfehler beim Tippen gedeutet wurde statt als Hinweis auf die vorhandene
Zeile. Die Folgemeldung „The method got an invalid argument" kam nur daher, dass
danach in eine Zeile geschrieben wurde, die gar keine Eingabezeile ist.

Zwei Dinge, an denen die Suche scheitert, wenn man sie nicht bedenkt:

* **Die Tabelle ist laenger als das Fenster.** Im `MPC_EXT` stehen 36 Methoden
  bei 25 sichtbaren Zeilen, im `DPC_EXT` sind es **398**. Die gesuchte Zeile lag
  dort auf Position 47, also erst auf der zweiten Seite. Wer nur die sichtbare
  Seite absucht, findet sie nicht und legt dann faelschlich eine neue Methode an.
* **Interfacemethoden heissen mit vollem Namen**, hier
  `/IWBEP/IF_MGW_APPL_SRV_RUNTIME~GET_ENTITYSET`. Unter `GET_ENTITYSET` allein
  findet man nichts.

Skript dafuer: `SapGuiRedefinierenZeile.vbs` (Sitzungsindex, Methodenname). Es
blaettert durch die ganze Tabelle, raeumt Reste eines frueheren Fehlversuchs aus
freien Zeilen und drueckt den Knopf im selben COM-Prozess.

#### Nach dem Redefinieren steht man schon im Methodeneditor

Der Class Builder fragt zuerst „Aenderungen sichern?" und danach nach dem
Transportauftrag, und springt anschliessend **von selbst** in den Editor der
neuen Methode. Die Methodentabelle ist dann nicht mehr am Bildschirm.

Ein Skript, das jetzt erst die Tabelle sucht, bricht mit „Methodentabelle nicht
gefunden" ab, obwohl alles in Ordnung ist. Deshalb zwei getrennte Skripte:

| Lage | Skript |
| --- | --- |
| Klasse offen, Reiter Methoden, Editor noch zu | `SapGuiKlassenMethodeQuelltext.vbs <Sitzung> <Methode> <Datei>` |
| Editor bereits offen (direkt nach dem Redefinieren) | `SapGuiMethodeneditorSchreiben.vbs <Sitzung> <Methode> <Datei>` |

Beide ersetzen den Puffer per `SelectAll` plus `ReplaceSelection`, pruefen vorher
`txtDY0200_CPDNAME` gegen den erwarteten Methodennamen und sichern mit
`tbar[0]/btn[11]`.

#### Aktivieren: der Dialog kommt auf dem falschen Reiter hoch

Aktiviert wird die **ganze** Klasse ueber das SE24-Einstiegsbild: Klassenname
eintragen, `tbar[1]/btn[27]` (`Strg+F3`). Dann erscheint „Inaktive Objekte von
KOI" — und zwar auf dem Reiter **„Lokale Objekte"**, wo die Tabelle leer ist.
Die eigenen Objekte liegen unter „Transportierbare Objekte"
(`tabsACT_TAB_STRIP/tabpTRANSPORT`, Subscreen `0201`).

`SapGuiWorklistSelect.vbs` stellt den Reiter sogar wieder auf „Lokal" zurueck und
meldet dann `ZEILEN_GESAMT=0`. Das ist **kein** Beleg dafuer, dass nichts zu
aktivieren waere. Neues Skript: `SapGuiInaktiveMarkieren.vbs <Sitzung>
<pruefen|aktivieren> <Name> [...]`. Es setzt den Reiter selbst, drueckt zuerst
„Alles entmarkieren" (`tbar[0]/btn[21]`), blaettert durch die ganze Liste und
markiert nur ueber Namensabgleich. Leerzeilen kommen dabei als **Reihe von
Unterstrichen** zurueck, nicht als Leerstring; ungefiltert werden sie als fremde
Objekte gezaehlt. Der Modus `pruefen` zeigt die Auswahl, ohne zu aktivieren.

Bei einer Aktivierung aus dem Einstiegsbild heraus enthaelt der Arbeitsvorrat nur
die Objekte **dieser** Klasse. Fuer zwei Klassen also zweimal einsteigen.

#### Aus der Bash-Shell heraus werden Transaktionscodes verstuemmelt

Wird ein Skript aus der Git-Bash gestartet, wandelt MSYS jedes Argument, das wie
ein Unix-Pfad aussieht, in einen Windows-Pfad um. Aus `/nSE24` wird dabei
`C:/Program Files/Git/nSE24`, und SAP meldet:

```
Der Funktionscode C:/P ist nicht unterstuetzt
```

Das sieht nach einem SAP-Problem aus und ist keines. Auch Element-Ids wie
`/app/con[0]/...` und OData-Pfade sind betroffen. Abhilfe am Anfang jedes
Bash-Aufrufs:

```bash
export MSYS_NO_PATHCONV=1 MSYS2_ARG_CONV_EXCL='*'
```

Bei OData-URIs zusaetzlich `$` maskieren (`\$filter`, `\$top`), sonst ersetzt die
Shell sie durch leere Variablen. Aus PowerShell heraus tritt beides nicht auf.

#### OData pruefen, ohne sich anzumelden: `/IWFND/GW_CLIENT`

OData von aussen scheitert an der Anmeldung. Basic-Auth liefert `401`
(2026-08-18, mit von Ingo uebergebenem Passwort), und
`Invoke-WebRequest -UseDefaultCredentials` ebenfalls `401` (2026-09-11). Weitere
Anmeldeversuche sind wegen des Sperrrisikos zu unterlassen.

**`/IWFND/GW_CLIENT` laeuft innerhalb der bestehenden SAP-Sitzung** und braucht
deshalb gar keine zweite Anmeldung. Damit ist jede Gegenprobe an einem Service
ohne Passwort moeglich:

```
Request-URI: wnd[0]/usr/cntlURI_AREA/shellcont/shell   (GuiShell, SubType TextEdit)
             .Text = "/sap/opu/odata/sap/<SRV>/<Set>?$top=1&$format=json"
             SelectAll/ReplaceSelection gibt es hier NICHT, direkt .Text setzen
Ausfuehren:  F8 oder tbar[1]/btn[8]
Statuscode:  cntlGUI_AREA/shellcont/shell/shellcont[1]/shell  (GridView)
             Zeile mit NAME = "~status_code", dazu "~status_reason", "content-length"
```

**Was nicht geht:** der Antwortrumpf. Er steht in einem `AbapEditor`- und einem
`HTMLControl`-Bereich, und beide geben ueber `.Text` nur ihren Steuerelementnamen
zurueck. Der Menuepunkt „SAP Gateway Client > Auf PC herunterladen" hilft nicht,
er sichert den **Testfall** (Request), nicht die Antwort. Fuer den Inhalt bleibt
der Screenshot oder der Browser mit angemeldeter Sitzung.

Statuscode und `content-length` reichen aber fuer die wichtigsten Aussagen: ob
das Set existiert, ob es Daten liefert und ob die uebrigen Sets nach einer
Aenderung am generischen Dispatcher noch laufen.

##### Das Skript dazu, mit den Stellen, an denen es zweimal schiefging

```vbs
' Request-URI ist ein GuiShell mit SubType "TextEdit".
' SelectAll/ReplaceSelection gibt es hier NICHT, das wirft
' "Das Objekt unterstuetzt diese Eigenschaft oder Methode nicht".
Set ed = s.FindById("wnd[0]/usr/cntlURI_AREA/shellcont/shell")
ed.Text = uri
s.FindById("wnd[0]").SendVKey 8          ' blockiert bis zur Antwort
Set g = s.FindById("wnd[0]/usr/cntlGUI_AREA/shellcont/shell/shellcont[1]/shell")
For r = 0 To g.RowCount - 1
  If g.GetCellValue(r, "NAME") = "~status_code" Then ...
Next
```

`shellcont[0]` ist der **Request**-Kopf und bleibt leer, `shellcont[1]` der
**Antwort**-Kopf. Wer den falschen nimmt, liest `ZEILEN=0` und haelt das fuer
einen Fehlschlag.

Weil `SendVKey 8` bis zur Antwort blockiert, laesst sich die Laufzeit direkt
messen: `Timer` davor und danach. Das ist die einzige Zeitmessung, die ohne
Zugriff auf den Antwortrumpf auskommt, und sie war die Grundlage aller
Laufzeitzahlen in `docs/abap/README_FIN_JOURNAL_ENTITYSET.md`.

#### Ein Filter je Feld: zwei Bedingungen auf demselben Feld verschwinden

**Die teuerste Erkenntnis vom 2026-09-11.** Das Gateway uebergibt dem Data
Provider in `it_filter_select_options` **gar nichts**, wenn zwei Bedingungen auf
**demselben** Feld stehen. Der Filter faellt dann komplett weg, und der Data
Provider liest den gesamten Bestand.

| Filter | Dauer | Ergebnis |
| --- | ---: | --- |
| `Bukrs eq '1200' and Budat ge 2026-06-01` | 2 s | `HTTP 200`, korrekt gefiltert |
| dieselbe Anfrage plus `Budat lt 2026-07-01` | 241 s | Sitzung abgerissen |
| ohne `Bukrs`, beide Datumsgrenzen | 97 s | `HTTP 500` |
| `Gjahr eq '2026' and Monat eq '03'` | 3,2 s | `HTTP 200`, korrekt gefiltert |

Zwei Bedingungen auf **verschiedenen** Feldern gehen dagegen problemlos durch.

**Regel: ein Zeitraum wird nie ueber zwei Datumsgrenzen abgegrenzt, sondern ueber
zwei verschiedene Felder** — beim Journal `Gjahr` und `Monat`.

Ein Irrweg, der hier dokumentiert bleibt, damit ihn niemand wiederholt: es sieht
zunaechst so aus, als kaemen die beiden Optionen an und wuerden in ABAP nur
ODER-verknuepft, denn ein Bereich ist ODER-verknuepft, und „ab A ODER vor B" ist
alles. Die naheliegende Abhilfe, im Data Provider Unter- und Obergrenze zu einem
`BT`-Bereich zusammenzufassen, **wirkt nicht** — es kommt ja nichts an. Der Code
dafuer steht trotzdem in `ZFIN_JOURNAL_DPC_GET_ENTITYSET.abap`, weil er bei `EQ`,
`BT` und einer einzelnen Grenze richtig ist.

#### Die Seitengroesse ist der Hebel, nicht der Filter

Ein selbstgebauter Data Provider liest je Anfrage den **gesamten** gefilterten
Bestand und wirft alles ausser der angeforderten Seite weg. Damit kosten die
Zeilen einer Seite fast nichts, und nur die **Anzahl** der Seiten kostet.
Gemessen an derselben Periode:

| `$top` | Dauer | Antwort |
| ---: | ---: | ---: |
| 1'000 | 3,2 s | 753 KB |
| 5'000 | 5,6 s | 3,7 MB |
| 20'000 | 3,0 s | 14,3 MB |

Fuer den Journalimport hat das aus 80 Minuten je Jahr unter zwei Minuten
gemacht — ohne eine Zeile ABAP. **Wer an einem solchen Service die Laufzeit
verbessern will, dreht zuerst an `$top`, nicht am Filter.**

#### Eine zu lange Anfrage reisst die GUI-Sitzung ab

Der 241-Sekunden-Versuch endete mit
„Das aufgerufene Objekt wurde von den Clients getrennt", danach meldete
`SapGuiInspect.vbs` `Connections=0`. Ingo musste sich neu anmelden.

Deshalb: eine Anfrage, deren Laufzeit unbekannt ist, **zuerst stark eingegrenzt**
absetzen (`$top=2` plus enger Filter) und erst dann aufdrehen. Und niemals eine
Messreihe ohne Obergrenze starten, wenn noch ungesicherte Arbeit im GUI offen
ist.

#### Gegen welche Daten man in T76 ueberhaupt misst

`T76/100` ist eine rund sechs Monate alte Kopie. Im Geschaeftsjahr `2026` gibt es
dort **nur die Perioden 01 bis 04**: `22'688`, `29'428`, `33'877` und `14'006`
Belegkoepfe ohne `CO`, danach nichts mehr ausser rund 100 Belegen im Juni.
*(Stand der Aussage 2026-09-11; „rund sechs Monate“ ist eine relative Angabe von damals. Die Kopie reicht bis etwa April
2026, `saptasks/rexx_schnittstelle/NOTES.md` Kopf. Vermerk 2026-11-12.)*

Am 2026-09-11 wurde die erste Laufzeitmessung gegen Juni gefahren und ergab 2,2
Sekunden. Das sah nach einem grossen Erfolg aus und war ein leerer Monat.
**Vor jeder Mengen- oder Laufzeitmessung erst nachsehen, wo ueberhaupt Daten
liegen**, zum Beispiel so:

```powershell
powershell -ExecutionPolicy Bypass -File .tmp_sap_probe\RunSapProbe.ps1 `
  table-read BKPF --fields MONAT --where "GJAHR = '2026' AND BLART <> 'CO'" `
  --rowcount 99999 --format csv --quiet
```

*(Vorsicht, Vermerk 2026-11-12: Am 2026-11-06 meldete `table-read` mit `<>` im Filter faelschlich `TABLE_WITHOUT_DATA`
(`KOFRS <> '0000000'`, obwohl sechs Saetze existieren; mit `>` kamen sie; `saptasks/ic_preisfindung/NOTES.md` 8.7).
`docs/rag/LEARNINGS.md` 2026-11-06: „in `--where` kein `<>`, sondern `>`/`NE` testen und Leerergebnisse gegenpruefen“. Die
Periodenzahlen oben stammen vom 2026-09-11 und wurden mit genau diesem Befehl gewonnen; ob `NE` hier dasselbe liefert, ist
nicht gemessen. Ein leeres Ergebnis dieses Befehls deshalb nie als „keine Daten“ lesen.)*

#### Gateway-Caches: zuerst `/IWBEP`, dann `/IWFND`

*(Unterabschnitt angelegt am 2026-11-12 bei der Doku-Pruefung. Er traegt nur zusammen, was schon belegt ist; keine neue
Messung, keine neue Regel.)*

Geltende Regel, woertlich aus `.claude/agents/sap-t76.md`: „Gateway-Aenderungen: MPC nur ueber `MPC_EXT->DEFINE`, danach in
T76 zuerst `/IWBEP`, dann `/IWFND` Cache leeren, dann `$metadata` und das Set pruefen.“ Fuer P76 steht dort: „nie schreiben,
nie Caches leeren, nie Transporte freigeben oder importieren — das macht Ingo.“ *(Ueberholt 2026-12-03: Entscheid Ingo „Freigabe je Schritt“; P76 nur mit ausdruecklicher Freigabe fuer den einzelnen Schritt, Lesen wie Schreiben, Transporte nur Ingo. Gueltige Fassung in `.claude/agents/sap-t76.md` Abschnitt Grenzen.)*

Die beiden Faelle dahinter, woertlich aus `docs/rag/LEARNINGS.md`:

* 2026-10-07: „neue Sets nach MPC-Aenderung trotz `/IWFND/CACHE_CLEANUP` mit 404; erst `/IWBEP/CACHE_CLEANUP`
  (Backend-Modellcache) gab sie frei“. Regel damals: „Nach Modellaenderung beide Caches leeren; in T76 darf das Backend
  „alle Modelle" bereinigen“.
* 2026-11-02: „P76 nach Import `T76K912793`: Caches in der Reihenfolge `/IWFND` dann `/IWBEP` geleert, danach `MARA001Set` mit `Zeivr` weiter 404; erst ein
  zweites `/IWFND/CACHE_CLEANUP` gab es frei“. Regel seither: „Nach einer Modellaenderung zuerst `/IWBEP/CACHE_CLEANUP`, dann
  `/IWFND/CACHE_CLEANUP`, danach im Gateway Client das neue Feld pruefen, nicht nur `$metadata` 200“.

Bedienung laut Nachtrag 2026-10-07 am Ende dieser Datei: `/IWFND/CACHE_CLEANUP` mit dem Modell `ZPOWERBI_EINKAUF_MDL`;
`/IWBEP/CACHE_CLEANUP` hat nur die Option „Cache f. alle Modelle" (`chkALLMODEL`, F8). Jener Nachtrag nennt noch die
aeltere Reihenfolge (`/IWFND`, dann `/IWBEP`), Abschnitt 7 Schritt 7 nannte nur `/IWFND`; beides ist seit dem 2026-11-02
ueberholt und dort so markiert.

#### Gateway-Fehler stehen in `/IWFND/ERROR_LOG`

Ein `HTTP 500` sagt fuer sich nichts. Der Klartext steht in
`/IWFND/ERROR_LOG`, im unteren Grid
(`cntlGUI_AREA/shellcont/shell/shellcont[1]/shell`) unter `..ERROR_INFO`. Am
2026-09-11 stand dort in einem Satz, was eine lange Fehlersuche gewesen waere:
„Eigenschaft (externer Name) 'Bukrs' fuer Entitaet 'FinanzJournal' nicht
gefunden."

#### Gateway-Modell im Code: die generierte Schwestermethode ist die Vorlage

`bind_structure( )` **legt keine Properties an.** Es verknuepft nur bereits
vorhandene Properties mit den Feldern einer ABAP-Struktur. Wer sich darauf
verlaesst und danach `get_property( )` ruft, bekommt `HTTP 500`.

Richtig ist, jede Property einzeln anzulegen und erst danach zu binden:

```abap
lo_property = lo_entity_type->create_property(
                iv_property_name  = 'Bukrs'
                iv_abap_fieldname = 'BUKRS' ).
lo_property->set_is_key( ).
lo_property->set_type_edm_string( ).
lo_property->set_maxlength( iv_max_length = 4 ).
...
lo_entity_type->bind_structure( iv_structure_name   = 'ZSTR_FIN_JOURNAL'
                                iv_bind_conversions = 'X' ).
```

**Die Vorlage nicht erinnern, sondern lesen.** Die generierte `*_MPC`-Klasse
desselben Service enthaelt je Entity eine Methode `DEFINE_<NAME>`, und die zeigt
die im System gueltige Schreibweise. Ueber RFC:

```powershell
powershell -ExecutionPolicy Bypass -File .tmp_sap_probe\RunSapProbe.ps1 `
  abap-read ZCL_ZPOWERBI_EINKAUF_MPC======CM01M --quiet   # DEFINE_FINANZDATASCHWEIZOE
```

Dort steht auch die Umrechnung der DDIC-Typen, die man sonst raten wuerde:

| DDIC | OData |
| --- | --- |
| `CHAR`, `NUMC`, `CUKY` | `set_type_edm_string( )` + `set_maxlength( Laenge )` |
| `DATS` | `set_type_edm_datetime( )` + `set_precison( 7 )` |
| `CURR` | `set_type_edm_decimal( )` + `set_precison( 3 )` + `set_maxlength( Laenge + 1 )` |

Das „+1" und die feste 3 bei `CURR` sind eine Eigenheit von SEGW, belegt an
`NETWR_DC` (`CURR 15,2` -> `3/16`) und `WAVWR_DC` (`CURR 13,2` -> `3/14`).
`QUAN` bekommt dagegen kein „+1". Die Methode heisst wirklich `set_precison`,
mit fehlendem `i`.

#### `set_sortable`, `set_filterable` und `set_pageable` sind reine Metadaten

In `ZPOWERBI_EINKAUF_SRV` steht auf `EKKOSet` das Feld `Ebeln` auf
`set_sortable( abap_false )` **und** `set_filterable( abap_false )`, das Set
selbst auf `set_pageable( abap_false )`. Der produktive Einkaufslader fragt es
trotzdem mit `$orderby=Ebeln`, `$filter` und `$top`/`$skip` ab, seit Monaten
ohne Fehler.

**Das Gateway weist solche Anfragen also nicht ab.** Es reicht die Option nur
nicht an den Data Provider durch. Daher kommt der seit 2026-08-18 notierte
Satz, `MARA001Set` und `mbewSet` wuerden `$top`, `$skip` und `$orderby`
„ignorieren": sie bekommen die Optionen gar nicht erst zu sehen.

Zwei praktische Folgerungen:

* Ein fehlendes Kennzeichen bricht **nichts**, es macht die Option nur wirkungslos.
  Wer also fuerchtet, ein `$orderby` laufe auf `400`, kann sich das sparen.
* Wer Paging oder Filter wirklich braucht, muss beides tun: das Kennzeichen
  setzen **und** `is_paging` beziehungsweise `it_filter_select_options` im Data
  Provider auswerten. Nur das Kennzeichen zu setzen bringt nichts, und nur
  auszuwerten auch nicht, weil dann nichts ankommt.

#### `sy-langu` ist im Gateway kein verlaesslicher Wert

Ein Data Provider, der sprachabhaengige Texte mit `WHERE spras = sy-langu`
liest, bekommt bei einem OData-Aufruf nicht unbedingt Deutsch. Am 2026-09-11
lieferte `FinanzJournalSet` deshalb durchgehend einen **leeren Kontotext**,
obwohl in `SKAT` zu jedem bebuchten Konto ein Satz steht — nur eben
ausschliesslich auf `D`.

Das Tueckische daran: es gibt keinen Fehler. Die Selektion findet nichts, das
Feld bleibt leer, und im Dashboard faellt erst Wochen spaeter eine leere Spalte
auf. Deshalb immer mit Rueckfall lesen:

```abap
SELECT ktopl saknr spras txt50 FROM skat
  INTO CORRESPONDING FIELDS OF TABLE lt_txt
  FOR ALL ENTRIES IN lt_t001
  WHERE ktopl = lt_t001-ktopl
    AND ( spras = lv_spras OR spras = 'D' ).
```

und beim `READ TABLE` die Anmeldesprache bevorzugen, `D` als Rueckfall. `SPRAS`
gehoert dafuer in den Schluessel der internen Tabelle.

#### Ohne Antwortrumpf trotzdem messen: die Laenge zaehlt

Der Gateway Client gibt den Antwortrumpf nicht ans Scripting heraus, wohl aber
`content-length`. *(Ueberholt am 2026-11-26, Shopfloor Welle 2 in T76: der Antwortrumpf ist lesbar ueber `GetLineText` auf
`cntlGUI_AREA/.../shellcont[3]/shell`; Werkzeug `.tmp_sap_probe/SapGuiT76GatewayGet.vbs`, nur GET, prueft die Id der eigenen
Sitzung, Tabelle der Skripte unten. Der Rest dieses Abschnitts bleibt als Notbehelf.)* Das reicht weiter, als man denkt. Nach der Korrektur oben
lieferte dieselbe Anfrage `1'448` statt `1'415` Byte, also genau `33` mehr —
exakt die Laenge der beiden zuvor fehlenden Kontotexte (`20` + `13` Byte in
UTF-8). Damit war der Fix belegt, ohne eine Zeile der Antwort zu sehen.

Dasselbe Mittel findet das Ende eines Bestandes: `content-length` faellt bei
einer leeren JSON-Antwort auf genau `20` Byte (`{"d":{"results":[]}}`). Mit ein
paar `$skip`-Sprungen ist die Zeilenzahl damit eingegabelt.

#### Wichtig: ABAP aus Klassen IST lesbar, nur nicht ueber den Editor

Die Aussage „der ABAP-Editor laesst sich nicht auslesen" gilt fuer das
**GUI-Steuerelement**. Ueber RFC geht es sehr wohl, auch fuer Klassen:

```powershell
# Klassenpool: Name auf 30 Zeichen mit = auffuellen, dann CP
powershell -ExecutionPolicy Bypass -File .tmp_sap_probe\RunSapProbe.ps1 `
  abap-read ZCL_ZPOWERBI_EINKAUF_DPC_EXT==CP --quiet

# Methodenimplementierungen: dasselbe Schema mit CM001, CM002, CM00A ...
# Deklarationen: CU (public), CO (protected), CI (private)
powershell -ExecutionPolicy Bypass -File .tmp_sap_probe\RunSapProbe.ps1 `
  abap-read ZCL_ZPOWERBI_EINKAUF_DPC_EXT==CM002 --quiet
```

So wurde am 2026-09-10 die Signatur von
`/IWBEP/IF_MGW_APPL_SRV_RUNTIME~GET_ENTITYSET` aus dem Include
`/IWBEP/IF_MGW_APPL_SRV_RUNTIMEiu` gelesen statt geraten, und es liessen sich
bestehende Implementierungen wie `MARA001SET_GET_ENTITYSET` als Vorlage ansehen.

**Damit ist Gegenlesen moeglich**, was bei Klassenaenderungen der entscheidende
Unterschied ist: schreiben ueber die GUI, pruefen ueber RFC.

### Navigieren ueber den Sitzungsindex, nicht ueber den Transaktionscode

`SapGuiCommand.vbs` sucht die Sitzung **ueber den Transaktionscode**, den man
mitgibt. Das bricht, sobald man nicht mehr weiss, wo man gerade steht:

```
Keine Sitzung mit Transaktion /IWFND/ERROR_LOG
```

Am 2026-09-11 hat das eine ganze Schleife lahmgelegt, weil die Sitzung
inzwischen auf `/IWFND/GW_CLIENT` stand. In einem Ablauf, der mehrfach die
Transaktion wechselt, ist der Code als Adresse untauglich. Dann lieber direkt
ueber den Index in das Befehlsfeld schreiben:

*(Nicht mehr gueltig, markiert 2026-11-12: Das Muster unten nimmt fest die erste Verbindung (`app.Children(0)`) und einen
freien Sitzungsindex; Index 0 ist Ingos Sitzung, und die erste Verbindung kann P76 sein (Abschnitt 0, 2026-10-15).
`docs/rag/LEARNINGS.md` 2026-10-22: „Sitzung nur ueber `.Id` plus `SystemName`/`Client` waehlen, nie ueber den Index in
`Children`“; 2026-11-09: „besser Skripte mit fester Id (`app.FindById("/app/con[0]/ses[n]")`)“. `.claude/agents/sap-t76.md`:
„Ingos Sitzungen (`ses[0]`) nie benutzen“. Der Block bleibt nur als Historie stehen; siehe `SapGuiT76Hilfe.vbs` in Abschnitt 6
und den Vermerk in Abschnitt 0.)*

```vbs
Set s = app.Children(0).Children(CLng(sesIdx))
s.FindById("wnd[0]/tbar[0]/okcd").Text = "/nSE24"
s.FindById("wnd[0]").SendVKey 0
```

`SapGuiInspect.vbs` nennt den Index. Die neueren Skripte
(`SapGuiRedefinierenZeile.vbs`, `SapGuiInaktiveMarkieren.vbs`,
`SapGuiGatewayClient.vbs`) nehmen deshalb alle den **Index** als erstes
Argument.

### Mehrere Sitzungen mit demselben Transaktionscode

Die Skripte suchen die Sitzung ueber den Transaktionscode. Wird `/nSE38` in eine zweite
Sitzung geschickt, tragen **beide** denselben Code, und Klicks landen in der falschen.
Am 2026-09-10 passiert, nachdem ST22 in `ses[1]` geoeffnet und spaeter mit `/nSE38`
umgeparkt worden war: die Aktivierung meldete beharrlich „Kein Dialog offen", waehrend
der Dialog in `ses[0]` stand.

`SapGuiAktivieren.vbs` nimmt deshalb den **Sitzungsindex** als erstes Argument statt des
Transaktionscodes. Bei Zweifeln vorher `SapGuiInspect.vbs` laufen lassen und den Index
ablesen.

### `RFC_READ_TABLE` schneidet still ab und scheitert an breiten Tabellen

`table-read` ohne `--fields` und `--where` liefert eine **abgeschnittene** Liste ohne
Hinweis. `T001` sah so aus, als gaebe es nur zehn Buchungskreise und keinen
oesterreichischen; mit `--where "BUKRS IN ('1100','1200')"` stand `1200` sofort da.
Nie aus einer ungefilterten Liste auf Nichtexistenz schliessen.

Bei sehr breiten Tabellen wie `BKPF` und `BSEG` scheitert der Aufruf ganz, weil
`RFC_READ_TABLE` eine Zeilenbreite von 512 Byte nicht ueberschreiten darf. Mit
`--fields` auf die gebrauchten Spalten begrenzen, dann geht es.

### `table-read` druckt nur 100 Zeilen, auch wenn es mehr gelesen hat

`--rowcount 99999` bestimmt, wie viele Zeilen **gelesen** werden. In der
Tabellenausgabe erscheinen trotzdem nur die ersten **100**, ohne Hinweis darauf.
Am 2026-09-11 sah eine Periode dadurch nach genau `100` Belegen aus, was
zufaellig plausibel wirkte und falsch war.

**Zum Zaehlen immer `--format csv`**, dann kommen alle gelesenen Zeilen:

```powershell
... table-read BKPF --fields BUKRS,BELNR --where "GJAHR = '2026' AND BLART <> 'CO'" `
    --rowcount 99999 --format csv --quiet | Select-String -Pattern '^1[12]00,' | Measure-Object
```

*(Vorsicht, Vermerk 2026-11-12: `<>` im Filter hat am 2026-11-06 faelschlich `TABLE_WITHOUT_DATA` geliefert; siehe den Vermerk
im Abschnitt „Gegen welche Daten man in T76 ueberhaupt misst“ und `docs/rag/LEARNINGS.md` 2026-11-06.)*

Eine Zahl knapp unter dem `--rowcount` (im Beispiel `99'978` bei `99'999`) heisst
umgekehrt: **das Limit hat gegriffen**, der wahre Bestand ist groesser.

### `abap-write` legt nur an, es ersetzt nicht

`RPY_PROGRAM_INSERT` meldet `ALREADY_EXISTS`, sobald das Programm existiert, und beim
allerersten Versuch `PERMISSION_ERROR`. Quelltext bestehender Programme wird ueber
`SapGuiSetReportSource.vbs` gesetzt, neue Programme werden in SE38 mit `F5` angelegt.

### Beim Anlegen schlaegt SAP den zuletzt benutzten Transportauftrag vor

*Nachtrag 2026-10-01:* Einen neuen Auftrag legt man im Dialog „Abfrage transportierbarer Workbench-Auftrag“ mit `wnd[1]/tbar[0]/btn[8]` an; es folgt „Auftrag anlegen“ mit Kurzbeschreibung `wnd[2]/usr/txtKO013-AS4TEXT`, Ziel P76 ist vorbelegt, `wnd[2]/tbar[0]/btn[0]` sichert und traegt die neue Nummer in `KO008-TRKORR` ein (so entstand `T76K912644`). `SapProbe.exe` direkt aufgerufen braucht das Passwort in **`SAP_NCO_PASSWORD`** (nicht `SAP_PASSWORD`); ueber `RunSapProbe.ps1` gesetzt, das dort aber jeden Fehler als leere `NativeCommandError` zeigt.

Der Dialog „Abfrage transportierbarer Workbench-Auftrag" war am 2026-09-10 mit
`T76K912490` vorbelegt — dem **ZZPRDAT-Auftrag, der auf die fachliche Abnahme wartet**.
Ein neues Objekt waere still dort hineingelaufen und haette den abzunehmenden Umfang
veraendert. **Immer pruefen, was im Feld `KO008-TRKORR` steht**, und mit
`tbar[0]/btn[8]` („Auftrag anlegen", F8) einen eigenen anlegen.

* **Der Dialog „Inaktive Objekte von KOI" enthaelt fremde Objekte.** Am 2026-09-03 lagen
  dort neben den eigenen auch `Z_KOI_AI_PUR`, `Z_TEST3_KD`, `Z_VCSTUFEN`,
  `ZMM_REPLACE_UL_TEXTS`, `ZM_LZCODE10_OPT4`, `ZTEST5`, `Z_IKO_TEST_UL` und weitere
  unfertige Objekte desselben Benutzers. Sie mitzuaktivieren wuerde fremde,
  unfertige Arbeit scharf schalten.
  **Regel: immer ueber Namensabgleich markieren, nie ueber Zeilennummern, und die
  Markierung anschliessend zurueckmessen.** Die eigenen Zeilen liegen direkt neben
  fremden; jede Listenaenderung verschiebt die Indizes.
  Skripte dafuer: `SapGuiWorklistSelect.vbs` (Modus `waehle` und `liste`).
* **Aus dem Methodeneditor aktiviert man nur die Methode.** Die uebrigen
  Interface-Methoden bleiben inaktiv, und SAP warnt elfmal „Es fehlt die Implementierung
  der Methode ...". Die Klasse als Ganzes aktiviert man ueber das **SE24-Einstiegsbild**:
  Klassenname eintragen, `Strg+F3`. Erst dann ist die Klasse vollstaendig.
  Das ist kein Schoenheitsfehler: SAP ruft `AT_SAVE`, `IN_UPDATE` und `BEFORE_UPDATE` bei
  jedem Sichern eines Fertigungsauftrags auf.
* **Eine BAdI-Implementierung aktiviert man in SE19 zweimal.** Der erste Druck auf
  `Strg+F3` meldet nur „Implementierungsklasse ... enthaelt Warnungen" und aktiviert
  **nicht**; das Kennzeichen `RSEXSCRN-ACTIVE` bleibt auf `inaktiv`. Der zweite Druck
  meldet „wurde aktiviert". Immer `RSEXSCRN-ACTIVE` zurueckmessen.
* **Rueckfall:** `Strg+F4` in SE19 deaktiviert eine BAdI-Implementierung sofort.
* **Funktionsbaustein vor Aufrufer aktivieren.** Solange der gerufene Baustein inaktiv ist
  (heute `Z_ZZPRDAT_SET`), meldet die Syntaxpruefung des Aufrufers, er existiere nicht. Das
  verdeckt die eigentlich interessanten Fehler.
* **Eine neue klassische BAdI-Implementierung ist erst gesichert, wenn eine Methode
  angefasst wurde.** SE19 legt die Implementierungsklasse nicht beim Sichern des Kopfes an,
  sondern beim ersten Oeffnen einer Methode auf dem Reiter „Interface". Wer vorher das Paket
  zuordnet, bekommt „Objekttyp ZCL_IM__… ist nicht vorhanden", und ein Sprung auf das
  Einstiegsbild verwirft die halbfertige Implementierung wieder — am 2026-09-04 passiert.
  Reihenfolge: anlegen, Kurztext, Reiter „Interface", Methode mit `F2` oeffnen, die
  Rueckfrage „Sichern" mit Ja beantworten.
* **SAP migriert dabei auf eine Erweiterungsimplementierung.** Es erscheint „Implementierung
  … wird migriert" und danach „Erweiterungsimplementierung auswaehlen oder neu anlegen".
  `wnd[1]/tbar[0]/btn[8]` legt eine neue an; sie braucht einen eigenen Namen, ein eigenes
  Paket und landet als `ENHO` im selben Transport.
* **Die halbfertige Implementierung vertraegt keine Navigation.** `SapGuiSetBadiMethodSource.vbs`
  springt zu Beginn auf `/nSE19` zurueck und ist deshalb erst brauchbar, wenn die
  Implementierung existiert. Fuer den Zustand davor gibt es
  `SapGuiBadiMethodeHier.vbs`, das ohne Navigation auf dem aktuellen Bild arbeitet.

## 4. Fachliche Fallen in den Auftragsdaten

* **`JEST`/`I0002` allein ist kein Freigabenachweis.** Bei abgeschlossenen Auftraegen ist
  `I0002` inaktiv gesetzt. Auftrag `1194970` war am 03.07.2025 nachweislich freigegeben,
  wurde von einem reinen JEST-Check aber als „nie freigegeben" gemeldet.
  **Verlaesslich ist `AFKO-FTRMI`, das Ist-Freigabedatum.** Am besten beides pruefen.
* **Auftragsart `PP21` traegt den Kurztext „Simulationsauftrag", ist aber der reale
  Fertigungsauftragstyp.** Von 34 produktiv erzeugten Auftraegen aus Marcos Liste sind
  24 `PP21` und 10 `PP22`. Der Kurztext darf nicht zum Ausweichen auf einen anderen Typ
  verleiten.
* **Werk ist `1100` (Trafag AG).** Referenzstammdaten aus Auftrag `1194970`:
  Material `36385`, Werk `1100`, Auftragsart `PP21`, Menge `1 ST`, Produktionsversion
  `1001`, Lagerort `0001`.

## 5. PowerShell-Fallen auf diesem Rechner

* **`natives.exe 2>&1 | ...` bricht ab.** Windows PowerShell 5.1 verpackt jede
  stderr-Zeile eines nativen Programms in einen Fehlerdatensatz (`NativeCommandError`) und
  setzt `$?` auf `False`, auch bei Exitcode 0. `uv` und `dotnet` schreiben Fortschritt auf
  stderr. Also **nicht umleiten**.
* **`Tee-Object` kennt kein `-LiteralPath`,** nur `-FilePath`.
* **`$pid` ist reserviert** und laesst sich nicht zuweisen. In P/Invoke-Aufrufen
  wie `GetWindowThreadProcessId($h, [ref]$pid)` gibt das eine Ausnahme je
  Fenster. Eine andere Variable nehmen, etwa `$procId`.
* **Ein laufender lokaler Dev-Server sperrt `bin\Debug`.** Am 2026-09-11 lief
  einer seit dem 20.08. auf `http://localhost:55416` und liess `dotnet test`
  mit `MSB3027` scheitern („Die Datei wird durch .NET Host (…) gesperrt").
  Fremde Prozesse werden **nicht** beendet; stattdessen in ein eigenes
  Ausgabeverzeichnis bauen:

  ```powershell
  dotnet test TrafagSalesExporter.Tests\TrafagSalesExporter.Tests.csproj `
    -p:BaseOutputPath=<Scratchpad>\build\
  ```

  **Nachtrag dazu:** zwei UI-Tests suchen `Components\` und `Program.cs`
  relativ zur Assembly und scheitern dann mit „Component directory not found"
  beziehungsweise `FileNotFoundException`. Das ist **keine** Regression, sondern
  eine Folge des verschobenen Ausgabepfads. Abhilfe ohne Codeaenderung: im
  Elternverzeichnis des Buildordners eine Verzweigung und eine harte
  Verknuepfung anlegen.

  ```powershell
  New-Item -ItemType Junction  -Path <Scratchpad>\..\Components -Target <Repo>\Components
  New-Item -ItemType HardLink  -Path <Scratchpad>\..\Program.cs -Target <Repo>\Program.cs
  ```

  Erst danach ist ein „700/700 gruen" wirklich aussagekraeftig. Vorher waren es
  698, und die zwei Fehler kamen allein vom Werkzeug.
* **Fenster fuer Passworteingaben** muessen mit `Start-Process powershell.exe -File ...`
  geoeffnet werden. Wird die Ausgabe des Werkzeugs in eine Pipeline geleitet, verschluckt
  sie den Passwort-Prompt und das Fenster wirkt leer.
  *(Ueberholt am 2026-11-05, markiert 2026-11-12: Es werden keine Fenster fuer Passworteingaben mehr geoeffnet.
  `docs/rag/LEARNINGS.md` 2026-11-05: „Ingo gibt nie ein SAP-Passwort ein“ und „P76 nur ueber die angemeldete GUI lesen
  (`P76Lesen.vbs`, SE16 in eigener Sitzung), T76-RFC nur mit der DPAPI-Ablage; nie ein Passwort erfragen“.)*

## 6. Skriptbestand unter `.tmp_sap_probe/`

Der Ordner ist versioniert. Eine `.gitignore` darin haelt Buildausgaben, Protokolle,
Bildschirmabzuege und die Steuerelementbaeume draussen; der Quellcode ist im Repository.

### Grundwerkzeuge, immer zuerst

| Skript | Zweck |
|---|---|
| `SapGuiInspect.vbs` | listet alle offenen Sitzungen mit System, Mandant, Transaktion |
| `SapGuiDumpSession.vbs <TX> <Datei>` | schreibt den Steuerelementbaum einer Sitzung in eine Datei. **Das Arbeitspferd**, weil daraus alle Element-Ids stammen |
| `SapGuiInspectMainToolbar.vbs <TX>` | listet die Knoepfe der Anwendungsleiste mit Tooltip |
| `SapGuiInspectDialogButtons.vbs` | dasselbe fuer die Schaltflaechen eines Modaldialogs |
| `SapGuiInspectTopWindows.vbs` | zeigt, welche Fenster einer Sitzung offen sind |
| `SapGuiFensterDump.vbs <Sitzung> [Fenster] [Tiefe]` | rekursiver Dump **eines** Fensters mit Id, Typ, Text und Tooltip. Seit 2026-09-11 die erste Wahl bei einer unbekannten Maske, weil er auch `wnd[1]` und `wnd[2]` erfasst und den `SubType` eines `GuiShell` zeigt — genau der entscheidet, ob `.Text` schreibbar ist |

### Bedienen

| Skript | Zweck |
|---|---|
| `SapGuiPressButton.vbs <TX> <ElementId>` | Knopf druecken, meldet Fenster, Statustyp, Meldung und offenen Dialog |
| `SapGuiSelectElement.vbs <TX> <Id> [...]` | Reiter, Radiobutton oder Ankreuzfeld waehlen |
| `SapGuiReadFields.vbs <TX> <Id> [...]` | Werte einzelner Elemente lesen. Noetig fuer Ankreuzfelder, deren Zustand der Baum nicht zeigt |
| `SapGuiSendVKey.vbs <TX> <VKey> [Fenster]` | Funktionstaste senden. 0=Enter, 3=F3, 7=F7, 8=F8, 11=Sichern, 12=Abbrechen, 26=Strg+F2 |
| `SapGuiCommand.vbs <TX> <Befehl>` | Kommandofeld: `/nXXXX`, `/oXXXX`, `/i` zum Schliessen einer Sitzung |
| `SapGuiOpenNewTransaction.vbs <TX>` | neue Sitzung per `/o` |
| `SapGuiSwitchTransaction.vbs <von> <nach>` | Transaktion in derselben Sitzung wechseln |
| `SapGuiBringToFront.vbs <Titelteil>` | Sitzung in den Vordergrund holen, damit Ingo sie snippen kann |
| `SapGuiFeldSetzen.vbs <TX> <Id> <Wert>` | Eingabefeld mit `SetFocus` davor und Rueckmessung danach. **Der Normalfall fuer Felder in Modaldialogen** |
| `SapGuiComboSetzen.vbs <TX> <Id> <Schluessel>` | Auswahlliste ueber den Schluessel setzen, nicht ueber den Anzeigetext. Umlaute ueberleben den Weg ueber die PowerShell-Kommandozeile nicht |
| `SapGuiFokus.vbs <TX> <Id> [VKey]` | Cursor auf ein Element setzen und optional eine Taste senden. In klassischen Listen haengt die Wirkung eines Knopfes an der Cursorzeile, und Labels lassen sich nicht „auswaehlen" |

### Auswerten

**Token-Regel (Wunsch Ingo 2026-11-19, gilt vor allem anderen hier, siehe `router.md` „Vorrang 0“):** Listen, Tabellen und
Protokolle nie in den Chat lesen, um darin zu suchen. Erst in eine Datei ziehen (`table-read ... --format csv --quiet > datei`,
`P76Se16Export.vbs`/`P76Se16nExport.vbs`, `%PC`, cscript-Ausgabe umgeleitet), dann mit `Select-String`, `Measure-Object`,
`grep -c`, `diff` oder einem kurzen Python-Skript filtern und zaehlen. In den Chat kommt nur das Ergebnis.

| Skript | Zweck |
|---|---|
| `P76Se16Export.vbs <Sitzungs-Id> <TABELLE> <Datei> [FELD=wert\|FELD=von..bis\|FELD@datei.txt\|MAX=n]` | **NUR LESEN P76**, eigene SE16-Sitzung (Id aus `P76Lesen.vbs neu:SE16`): Liste per `%PC` als Tab-Datei auf den PC; Ausgabe `TREFFER=<n> DATEI=...`; jedes unerwartete Fenster = Abbruch. Aus Fabios Paket uebernommen 2026-11-19 (dort seit 11.11., in P76 benutzt) |
| `P76Se16nExport.vbs <Sitzungs-Id> <TABELLE> <Datei> [Selektionen] [AUS=F1,F2] [MAX=n]` | **NUR LESEN P76**, wie oben ueber SE16N, wenn SE16 nur Schluesselfelder anbietet (EINA, KONP, VBRK); `AUS=` gibt nur die genannten Felder aus, dazu `<Datei>.felder` mit den Kurztexten; prueft, dass „Eintraege pflegen“ leer ist. Uebernommen 2026-11-19 |
| `P76SitzungAufraeumen.vbs <Sitzungs-Id>` | nach einem abgebrochenen Export: offene Dialoge der **eigenen** P76-Lesesitzung nur mit „Abbrechen“/F3 schliessen, damit `P76SitzungSchliessen.vbs` greift. Uebernommen 2026-11-19 |
| `Get-SapList.ps1 -Transaktion <TX>` | setzt eine klassische ABAP-Liste aus den `GuiLabel`-Koordinaten zu lesbaren Zeilen zusammen. **Der wichtigste Zeitsparer** |
| `SapGuiReadEditor.vbs <TX> <Datei>` | Versuch, den ABAP-Editor zu lesen. **Funktioniert nicht**, bewusst als Beleg behalten |
| `SapGuiProbeEditor.vbs` | zeigt, welche Lesemethoden das Editor-Control nicht kennt. Ebenfalls ein Beleg |
| `SapGuiProbeSe38Editor.vbs [Datei]` | dasselbe fuer SE38, und zwar fuer die Eigenschaft `Text`, die in der aelteren Sonde fehlte. Ergebnis: 19 Zeichen, also nur der Steuerelementtitel. Direkt gibt der Editor den Quelltext nicht heraus. *Ueberholt am 2026-09-30:* ueber die Zwischenablage doch, siehe naechste Zeile |
| `SapGuiReportInClipboard.vbs <SitzungsIndex>` | **Quelltext eines in SE38 angezeigten Reports in die Windows-Zwischenablage**, dann `Get-Clipboard -Raw`. Seit 2026-09-30 der Weg, einen Report ohne RFC-Passwort zu lesen |
| `SapGuiBaumLesen.vbs <TX> <BaumId>` | einen `GuiTree` vollstaendig auslesen, etwa Objektlisten in SE01/SE09 |
| `SapGuiGridLesen.vbs <TX> [GridId] [MaxZeilen]` | ein **ALV-Grid** ueber `RowCount`, `ColumnOrder` und `GetCellValue` auslesen. Ohne `GridId` meldet es die gefundenen Grid-Ids. Noetig ueberall dort, wo `Get-SapList.ps1` „Keine Listenzeilen gefunden" sagt, obwohl sichtbar Daten am Bildschirm stehen |
| `SapGuiGridMarkieren.vbs <TX> <GridId> <Zeilen>` | Zeilen eines ALV-Grids ueber `SelectedRows` markieren, nullbasiert und kommagetrennt. Der Vergleich in der Versionsverwaltung erwartet genau zwei markierte Zeilen |
| `SapGuiTabelleSuchen.vbs <TX> <TabId> <Text> [Feld] [VKey]` | in einer `GuiTableControl` seitenweise nach einem Text suchen, optional Cursor setzen und Taste senden. **Noetig bei MD04**, wo nur fuenf Zeilen sichtbar sind und ein Dump so aussieht, als fehle die Zeile |
| `SapGuiTabelleMarkieren.vbs <TX> <TabId> [Zeile\|alle]` | Zeilen einer `GuiTableControl` markieren und zurueckmessen, etwa die Planauftragsliste in CO41 |

### Entwicklungsobjekte aendern und aktivieren

| Skript | Zweck |
|---|---|
| `SapGuiSetBadiMethodSource.vbs <Impl> <Methode> <Datei>` | Methodenquelltext einer BAdI-Implementierung aus einer Datei setzen und sichern |
| `SapGuiShowBadiMethod.vbs <Impl> <Methode>` | Methode nur anzeigen, ohne zu aendern |
| `SapGuiSetFunctionSourceFromFile.vbs <FB> <Datei>` | Quelltext eines Funktionsbausteins aus einer Datei setzen und sichern |
| `SapGuiActivateFunction.vbs` | Funktionsbaustein aktivieren (oeffnet den Arbeitsvorrat) |
| `SapGuiActivateClass.vbs` | Klasse als Ganzes ueber das SE24-Einstiegsbild aktivieren |
| `SapGuiActivateBadiImpl.vbs` | BAdI-Implementierung aktivieren und `RSEXSCRN-ACTIVE` zurueckmessen |
| `SapGuiDeactivateBadi.vbs <Impl>` | **Rueckfallschalter.** Implementierung deaktivieren, mit Statuskontrolle |
| `SapGuiActivateBadi.vbs <Impl>` | Gegenstueck dazu, Implementierung aktivieren. Nimmt den Namen als Argument. Das aeltere `SapGuiActivateBadiImpl.vbs` hat den Namen `Z_ZZPRDAT_AT_RELEASE` fest eingebaut und steigt bei jedem anderen **still mit Code 5** aus |
| `SapGuiWorklistWaehlen.vbs <TX> <LOCAL\|TRANSPORT> [Namen...]` | Dialog „Inaktive Objekte", Reiter waehlen, genau die genannten Objekte markieren und alles andere demarkieren. Ohne Namen wird nur aufgelistet. Ersetzt `SapGuiWorklistSelect.vbs` und `SapGuiWorklistTransport.vbs`, deren Namensfilter fest verdrahtet sind |
| `SapGuiBadiMethodeHier.vbs <Methode> <Datei>` | wie oben, aber **ohne Navigation** auf dem gerade offenen SE19-Bild. Noetig, solange die Implementierung noch nicht gesichert ist |
| `SapGuiSetReportSourceAuftrag.vbs <Sitzung> <Prog> <Datei> <Auftrag>` | wie oben, beantwortet aber die Transportabfrage (beim Aendern und beim Sichern) mit dem genannten Auftrag; danach steht der Dialog „Inaktive Objekte" offen -> `SapGuiInaktiveMarkieren.vbs`. Seit 2026-10-07 (ZM_OFFENE_FAUF) |
| `SapGuiSetReportSource.vbs <Prog> <Datei>` | Quelltext eines **bestehenden** Reports ersetzen, sichern und aktivieren. Legt keinen Report an |
| `SapGuiPaketZuordnen.vbs <TX> <Paket> [Fenster]` | Dialog „Objektkatalogeintrag anlegen" beantworten. Die anschliessende Auftragsfrage bleibt bewusst offen |
| `SapGuiWorklistSelect.vbs <TX> waehle\|liste` | Dialog „Inaktive Objekte", Reiter **Lokale Objekte** ($TMP) |
| `SapGuiWorklistTransport.vbs <TX> waehle\|liste` | derselbe Dialog, Reiter **Transportierbare Objekte**. Sobald die Objekte in `ZPP1` liegen, stehen sie nur noch dort |
| `SapGuiInaktiveMarkieren.vbs <Sitzung> pruefen\|aktivieren <Name> [...]` | derselbe Dialog, aber setzt den Reiter selbst, entmarkiert zuerst alles und blaettert durch die ganze Liste. `pruefen` zeigt die Auswahl, ohne zu aktivieren |
| `SapGuiRedefinierenZeile.vbs <Sitzung> <Methode>` | geerbte Methode in SE24 redefinieren, ueber die **vorhandene** Zeile statt ueber eine Neuanlage |
| `SapGuiKlassenMethodeQuelltext.vbs <Sitzung> <Methode> <Datei>` | Methodenquelltext im Class Builder setzen und sichern, Methode wird in der Tabelle gesucht |
| `SapGuiMethodeneditorSchreiben.vbs <Sitzung> <Methode> <Datei>` | dasselbe, wenn der Editor bereits offen ist (direkt nach dem Redefinieren) |
| `SapGuiMethodenTabelle.vbs <Sitzung> [Scroll] [Suchname]` | Methodentabelle in SE24 auflisten oder eine Methode ueber alle Seiten suchen |
| `SapGuiFensterDump.vbs <Sitzung> [Fenster] [Tiefe]` | rekursiver Dump eines Fensters mit Id, Typ, Text und Tooltip. Erste Wahl, wenn eine Maske unbekannt ist |
| `SapGuiStrukturAnlegen.vbs <Sitzung> <Name> <Kurztext>` | **Neue DDIC-Struktur in SE11 anlegen** (Schritte 1 bis 3 aus SE11 oben). Seit 2026-10-01 |
| `SapGuiKlasseAendernMitAuftrag.vbs <Sitzung> <Klasse> <Auftrag>` | SE24, Klasse mit F6 im Aendern-Modus oeffnen, Reiter Methoden. **Gemessen 2026-10-01:** F6 fragt bei einer freigegebenen, nicht gesperrten Klasse nicht nach dem Auftrag; die Abfrage kommt erst beim Sichern der Methode, dann `KO008-TRKORR` ausdruecklich setzen |
| `SapGuiVerbindungen.vbs` | NUR LESEN: alle Verbindungen mit System, Anwendungsserver, Verbindungsstring und Sitzungen. Zeigt z. B., dass die P76-GUI an `trasp76s` haengt, das OData aber ueber `travp762` laeuft (2026-10-16) |
| `SapGuiNeueSitzungT76.vbs` | eigene neue T76-Sitzung oeffnen und Index melden (nie Ingos Sitzung uebernehmen) |
| `SapGuiFensterStatus.vbs </app/con[x]/ses[y]>` | NUR LESEN: Fenstertitel wnd[0..2] und Statuszeile |
| `SapGuiQuelltextLesen.vbs <Programm/Include> <Datei> <Sitzung>` | NUR LESEN: Quelltext per SE38 in UTF-8-Datei, auch Klassen-Includes (`...==CM01W`); Ersatz fuer `abap-read` ohne Passwort |
| `SapGuiZc27Lauf.vbs <Sitzung> <ARBPL[,BIS]> <TT.MM.JJJJ> [Typencode]` | NUR LESEN: ZC27 starten und Gutmenge je Arbeitsplatz aus dem ALV summieren (Abgleich `ShopRmSet`) |
| `SapGuiGridAusgeben.vbs <volle Sitzungs-Id>` | NUR LESEN: erstes ALV-Grid vollstaendig ausgeben |
| `P76Pruefung_Shopfloor_2026-10-16.ps1` (Start: `P76Pruefung_Shopfloor_Start.cmd`) | NUR LESEN P76 mit SapProbe gegen `trasp76s`: E070/E071, REPOSRC, DD02L, abap-read, Gateway-Fehlerprotokoll; Passwort einmal verdeckt, bricht nach dem ersten Fehler ab. Vorlage fuer weitere P76-Pruefungen *(ueberholt am 2026-11-05: keine Vorlage mehr, Ingo gibt kein SAP-Passwort ein; P76 lesen nur ueber die angemeldete GUI mit `P76Lesen.vbs`, Beispiel STKO/MAST in `zlo03/FIX26_BASISMENGE_2026-11-05.md` 5)* |
| `P76Pruefung_ZLO03_B63485.ps1` (Start: `P76Pruefung_ZLO03_Start.cmd`) | NUR LESEN P76: `ZMD04_CALC`, `ZPOWERBI_VC_TXT`, `MARA`, `REPOSRC` fuer den ZLO03-Fall B63485 (2026-10-16). Start ueber `explorer.exe <cmd>`; `Start-Process cmd` aus der Sitzung oeffnet kein sichtbares Fenster *(ueberholt am 2026-11-05 wie die Zeile darueber, markiert 2026-11-12: das Skript fragt das P76-Passwort ab (`Read-Host`, Zeile 12) und wird nicht mehr benutzt. `.claude/agents/sap-t76.md`: „Die alten Vorlagen `P76Pruefung_*.ps1` (SapProbe mit P76-Passwortabfrage) sind ueberholt und werden nicht benutzt (LEARNINGS 2026-11-05).“ P76 lesen nur ueber die angemeldete GUI mit `P76Lesen.vbs`)* |
| `SapGuiGatewayStatus.vbs <Sitzung> <RequestUri>` | **GET im Gateway Client mit Statuscode, Begruendung, `content-length` und Laufzeit.** Seit 2026-09-30; das aeltere `SapGuiGatewayClient.vbs` gibt ~~den Status nicht aus~~ nur den Statuscode aus, ohne Begruendung, `content-length` und Laufzeit *(berichtigt 2026-11-12 gegen das Skript, Zeile 58 `STATUSCODE=`)*. Die Kodierung von `$filter` (`%20`, Hochkommas) wird unveraendert durchgereicht |
| `SapGuiT76GatewayGet.vbs` (seit 2026-11-26) | **GET im Gateway Client von T76 mit Antwortrumpf** (`GetLineText` auf `shellcont[3]/shell`), nur GET, prueft die Id der eigenen Sitzung; gebaut vom Agenten sap-t76 fuer Shopfloor Welle 2, Aufruf im Skriptkopf |
| `SapGuiGatewayClient.vbs <Sitzung> <RequestUri> <Datei>` | GET im Gateway Client absetzen. ~~Liefert HTTP-Status, `content-length` und die gemessene Dauer; der Antwortrumpf bleibt unlesbar~~ *(berichtigt 2026-11-12 gegen das Skript: es gibt Meldung, Meldungstyp und Statuscode aus und schreibt den Text, den es aus den Editorbereichen liest, in die Datei, sonst die Warnung „kein Antworttext aus den Editorbereichen gelesen“; `content-length` und eine Zeitmessung kommen im Skript nicht vor, dafuer `SapGuiGatewayStatus.vbs` nehmen)* |
| `SapGuiP76Hilfe.vbs neu\|info\|ok\|dump\|press\|check\|set\|vkey\|select\|grid\|gridrow\|tips ...` | **P76**, nur in einer eigenen Sitzung (bricht bei `ses[0]` ab): neue Sitzung oeffnen, OK-Code, Felder, Ankreuzfeld per `.Selected`, Grid und Knopf-Tooltips lesen; meldet je Schritt System und Anwendungsserver. Angelegt 2026-11-02 fuer das Leeren der Gateway-Caches in P76. *Seit 2026-11-19 Fassung aus Fabios Paket: `neu` findet die neue Sitzung ueber den Id-Vergleich vorher/nachher und merkt sie in `p76_eigene_sitzung.txt`; jeder andere Befehl bricht ab, wenn vorher kein `neu` lief oder die Sitzung nicht die gemerkte ist. Die alte Aufrufweise mit einem frei gewaehlten Index (z. B. `zreichw/NOTES.md` 03.11.) geht damit nicht mehr.* |
| `SapGuiT76Hilfe.vbs neu\|info\|ok\|dump\|press\|set\|vkey\|select\|check\|menus\|tree\|grid\|gridcols\|tabrow\|focus\|zu ...` | **T76/100**, Gegenstueck zu `SapGuiP76Hilfe.vbs`: `neu` oeffnet eine eigene Sitzung und merkt sich deren Id (`t76_eigene_sitzung.txt`), jeder weitere Befehl bricht ab, wenn die Sitzung nicht diese Id hat; Verbindung ueber `SystemName`/`Client`, nie ueber `Children(0)`. `zu` schliesst sie mit `/i` und loescht die gemerkte Id. Angelegt 2026-11-06 (ZZPRDAT, Transport buendeln in SE09). *Seit 2026-11-19 Fassung aus Fabios Paket: `neu` nimmt nicht mehr `Children(Count-1)` (die Collection ist nicht nach Erzeugung geordnet, traf am 11.11. eine fremde Sitzung), sondern die Id, die vorher nicht da war; neu `gridcols <ses> <grid> F1,F2` (nur gewaehlte Spalten, blaettert, statt `grid` mit 400-Zeichen-Grenze), `tabrow` (Zeile eines Table Controls markieren), `focus` (Cursor setzen, etwa vor F2).* |
| `SapGuiAlvListLayoutP76.vbs <Ses> list\|show "<Spalte>"\|hide "<Spalte>"` | **P76**, eigene Sitzung, offener Dialog „Layout aendern“ einer klassischen ALV-Liste (SAPLSKBH 0810): Spalten nach Namen ein- und ausblenden (Achtung: `APP_WL_SING` blendet ein, `APP_FL_SING` aus). Sichern macht das Skript nicht. Angelegt 2026-11-03 fuer ZC22 |
| `SapGuiGatewayStatusP76.vbs <Sitzung> <RequestUri>` | wie `SapGuiGatewayStatus.vbs`, aber fuer die P76-Verbindung (nur GET) |
| `SapGuiOkCode.vbs <Sitzung> <Befehl>` | Befehl ins Befehlsfeld, adressiert ueber den **Sitzungsindex**. Ersatz fuer `SapGuiCommand.vbs`, wenn die aktuelle Transaktion unbekannt ist |

### Zustand pruefen

| Skript | Zweck |
|---|---|
| `SapGuiBadiStatus.vbs <Impl>` | ist die BAdI-Implementierung aktiv? |
| `SapGuiFunctionStatus.vbs <FB>` | ist der Funktionsbaustein aktiv? |
| `SapGuiEnhImplStatus.vbs <Name>` | Status der uebergeordneten Erweiterungsimplementierung |
| `SapGuiSe11Show.vbs <Datentyp>` | Datentyp in SE11 anzeigen |
| `SapGuiSe18Show.vbs <BAdI>` | BAdI-Definition anzeigen, etwa fuer „mehrfach nutzbar" und „filterabhaengig" |
| `SapGuiSm13.vbs [Benutzer]` | Verbuchungsauftraege des Tages |
| `SapGuiSt22.vbs [Benutzer]` | Kurzdumps des Tages |

### Fertigungsauftraege

| Skript | Zweck |
|---|---|
| `SapGuiRunFlow.vbs co01 <matnr> <werks> <auart> <menge> <ende> <ja\|nein>` | Auftrag anlegen, wahlweise freigeben, sichern. **Ein Aufruf statt sieben** |
| `SapGuiRunFlow.vbs co02release <aufnr>` | bestehenden Auftrag freigeben und sichern |
| `SapGuiRunFlow.vbs status <aufnr>` | Auftragsstatus lesen, ohne zu aendern |
| `SapGuiCo02ChangeEnd.vbs <aufnr> <TT.MM.JJJJ>` | Eckendtermin verschieben und sichern. Der Write-once-Nachweis |
| `SapGuiCo01Start.vbs`, `SapGuiCo01FillHeader.vbs` | Einzelschritte von CO01, falls `SapGuiRunFlow` an einer neuen Maske haengt |

### SapProbe ueber RFC

| Skript | Zweck |
|---|---|
| `SapCredential.ps1` | `Set-SapPassword`, `Test-SapPassword`, `Get-SapPassword`, `Remove-SapPassword`. Nur T76 |
| `RunSapProbe.ps1 <Argumente>` | SapProbe ohne Passwortabfrage, wenn eine Ablage existiert |
| `RunSapProbeInteractive.ps1` | aeltere Fassung mit Fenster und Eingabe |
| `Set-SapScriptingWarnings.ps1 -Aus\|-Ein` | Warnfenster von SAP GUI Scripting schalten. **Muss Ingo selbst ausfuehren** |
| `SapGuiProbeSession.vbs` | Diagnose bei `Sessions=0`: fragt `DisabledByServer` je Verbindung ab. `Wahr` heisst serverseitig abgeschaltet, siehe Abschnitt 0 |
| `SapGuiAktivieren.vbs <SitzungsIndex> <Name...>` | markiert genau die genannten Objekte im Dialog „Inaktive Objekte" und aktiviert sie **in einer COM-Sitzung**. Nimmt den Sitzungsindex, nicht den Transaktionscode |
| `SapGuiDialogKnoepfe.vbs <TX> [Fenster]` | Knoepfe eines Modaldialogs mit Tooltip, fuer beliebiges Fenster. Ersetzt `SapGuiInspectDialogButtons.vbs`, das fest auf SE19 und `wnd[1]` verdrahtet ist |
| `SapGuiSitzungSchliessen.vbs <ConnIdx> <SesIdx>` | Sitzung ueber ihren Index schliessen |

### Aufgabenspezifisch, nur als Vorlage lesen

`SapGuiRunZzprdatCheck.vbs` fuellt das Selektionsbild des Nachweisreports und fuehrt ihn
aus. Der Report heisst seit dem 2026-09-04 im System `Z_ZZPRDAT_CHECK` und liegt im Paket
`ZPP1`; der frueher dort verwendete `$TMP`-Report `ZTESTQQ` ist geloescht. Die uebrigen
`*Zzprdat*`- und `RunPpwr*`-Skripte stammen aus einzelnen Arbeitsschritten und sind
nicht allgemein verwendbar; sie zeigen aber, wie ein bestimmter Dialog bedient wird.
`probe_*.ps1` und `diag_password.ps1` sind Altbestand aus frueheren Untersuchungen.

**Anzupassen bei einer neuen Aufgabe:** Die Namensfilter in `SapGuiWorklistSelect.vbs`
sind fest auf die ZZPRDAT-Objekte gesetzt. Ohne Anpassung markiert das Skript fuer eine
andere Aufgabe gar nichts, was sicher, aber wirkungslos ist.

### Weitere Einzelschritt-Skripte, aus dem Lauf vom 2026-09-03

Sie machen jeweils einen einzelnen Schritt und sind vor allem als Vorlage nuetzlich, wenn
dieselbe Maske noch einmal bedient werden muss.

| Skript | Zweck |
|---|---|
| `SapGuiCheckFunction.vbs`, `SapGuiCheckMethod.vbs` | Syntaxpruefung in SE37 beziehungsweise im Class Builder ausloesen |
| `SapGuiSetFunctionSource.vbs` | aeltere Fassung mit fest eingebautem Quelltext; besser `SapGuiSetFunctionSourceFromFile.vbs` |
| `SapGuiSetUpdateAndOpenSource.vbs` | Verarbeitungsart eines Bausteins auf Verbuchung stellen und den Quelltextreiter oeffnen |
| `SapGuiListInactiveObjects.vbs` | Dialog „Inaktive Objekte" vollstaendig auflisten, mit Markierungsstand |
| `SapGuiSelectOwnInactiveObjects.vbs` | fruehere Auswahlfassung; besser `SapGuiWorklistSelect.vbs` |
| `SapGuiChooseLocalObject.vbs`, `SapGuiChooseSe37GroupLocal.vbs` | im Objektkatalog „Lokales Objekt" waehlen, also `$TMP` ohne Transport |
| `SapGuiStartFunctionCreate.vbs`, `SapGuiFillFunctionCreate.vbs` | Funktionsbaustein anlegen |
| `SapGuiStartFunctionGroupCreate.vbs`, `SapGuiFillFunctionGroupCreate.vbs` | Funktionsgruppe anlegen |
| `SapGuiFillFunctionImports.vbs` | Importparameter eines Bausteins eintragen |
| `SapGuiStartEnhancementContainer.vbs`, `SapGuiNameEnhancementContainer.vbs`, `SapGuiSelectEnhancementContainer.vbs`, `SapGuiInspectEnhancementSelection.vbs` | Erweiterungsimplementierung anlegen und zuordnen |
| `SapGuiStartZzprdatBadiCreate.vbs`, `SapGuiNameZzprdatBadi.vbs`, `SapGuiSaveZzprdatBadiHeader.vbs` | BAdI-Implementierung anlegen und benennen |
| `SapGuiOpenBadiInterfaceTab.vbs`, `SapGuiOpenAtRelease.vbs`, `SapGuiSetAtReleaseSource.vbs` | Interface-Reiter und Methode `AT_RELEASE` |
| `SapGuiSwitchSe37ToSe80.vbs`, `SapGuiOpenT76.vbs` | Navigationshilfen |

Die `RunZzprdat*`- und `RunPpwr*`-Skripte oeffnen jeweils ein Fenster fuer die
Passworteingabe und fuehren dann eine feste Folge von SapProbe-Aufrufen aus. Seit es
`SapCredential.ps1` gibt, ist `RunSapProbe.ps1` der bessere Weg. `probe_*.ps1` und
`diag_password.ps1` sind Altbestand aus frueheren Untersuchungen.

## 7. Empfohlener Ablauf fuer eine neue Aufgabe

**Erst Plan, dann genau den Plan ausfuehren (Tipp Fabio, eingefuehrt 2026-11-11).** Bei Customizing- und
Schreibauftraegen zuerst lesend einen Plan erstellen: Ist-Stand mit Belegen, je Schritt Transaktion, Schluessel und alle
Feldwerte, Rueckleseprobe mit erwartetem Wert, Rueckbau, offene Entscheide gesammelt am Ende. Ingo gibt den Plan frei,
dann fuehrt ein Agent genau diese Schritte aus und haelt bei jeder Abweichung an. Spart Token und Rueckfragen, weil
waehrend der Ausfuehrung nichts mehr gesucht oder entschieden wird. Muster: `saptasks/ic_preisfindung/PLAN_V1_CUSTOMIZING_2026-11-11.md`.
Vor einem GUI-Schritt pruefen, dass SAP Logon laeuft und Ingo angemeldet ist (`Get-Process saplogon`; LEARNINGS 2026-11-11).

**Paket fuer Fabio (2026-11-11):** `Downloads\SAP-Werkzeug_Fabio_2026-11-11.zip`, aus Kopien gebaut, `.tmp_sap_probe/`
unveraendert (Pruefsummen vorher/nachher gleich). Inhalt: SapProbe.exe, `RunSapProbe.ps1` mit Pflicht-Benutzer
(`Set-SapUser`, immer `--user`, ohne Benutzer Abbruch, weil SapProbe sonst als KOI anmeldet und KOI sperren koennte),
`SapCredential.ps1`, `Pruefe-Voraussetzungen.ps1`, nur `SapGuiT76Hilfe.vbs`/`SapGuiP76Hilfe.vbs`/P76-Lesehilfen und rein
lesende GUI-Skripte; gekuerztes Wissen (`SAP_BEDIENUNG.md`, `SAP_LEARNINGS.md`; *Vermerk 2026-11-12: beide Dateien und
`Pruefe-Voraussetzungen.ps1` liegen nur im Paket, nicht im Repo, kein Treffer in `git ls-files` und in `.tmp_sap_probe/`*), `CLAUDE.md` mit den Regeln, IC-V1-Plan als
Muster, Quelltext. Bewusst nicht im Paket: 14 Skripte, die eine Sitzung ohne Schutz steuern (Verbindung 0 ohne Systempruefung
oder beliebiger Sitzungsindex inkl. ses[0], z. B. `SapGuiOkCode.vbs`, `SapGuiAktivieren.vbs`, `SapGuiQuelltextLesen.vbs`);
das gilt auch fuer unseren eigenen Bestand.

**Fabios Stand des Pakets (`Downloads\sap-werkzeug.zip`, 19.11. 10:05, Git-Repo mit drei Commits bis 12.11. und
ungesicherten Aenderungen bis 19.11.), verglichen am 2026-11-19 per `diff`:**

- *Uebernommen* nach `.tmp_sap_probe/` (bytegleich, an Ingos Arbeitsplatz noch nicht wieder gelaufen): `P76Lesen.vbs`
  (neue Sitzung mit `CreateSession` aus einer Nicht-ses[0]-Sitzung, Id-Vergleich, prueft P76/100 und Transaktion),
  `P76SitzungSchliessen.vbs` (auch SE16N), `SapGuiP76Hilfe.vbs`, `SapGuiT76Hilfe.vbs` (Zeilen in Abschnitt 6), dazu die
  lesenden Exporthilfen `P76Se16Export.vbs`, `P76Se16nExport.vbs`, `P76SitzungAufraeumen.vbs` (Abschnitt 6 „Auswerten“).
  Unsere Fassungen hatten bis dahin noch den Fehler `Children(Count-1)`.
- *Bewusst nicht uebernommen:* `RunSapProbe.ps1`/`SapCredential.ps1` (im Paket mit Pflicht-Benutzer, gewollt anders);
  die Schreibskripte `Kondition_Anlegen.vbs`, `Kondition_Abgrenzen*.vbs`, `Infosatz_*.vbs`, `P76NachSchreibenZuSe16.vbs`
  (laut Fabios Learnings auch in P76 benutzt, das widerspricht unserer Regel „Schreiben nur in T76“); die rund 25
  `IC-*.ps1`/`Test-IC-*.ps1` des IC-Wochenlaufs (Pfade `C:\Users\FPA\...`, Fachstand bei Fabio, Doku dort
  `wissen\IC_WOCHENLAUF.md`; fachlich gehoert das zu `saptasks/ic_preisfindung/`).
- *Paket nicht neuer:* Fabios `LIESMICH.md` hat den Abschnitt zu den RFC-Rechten von FPA nicht mehr; der Absatz unten bleibt.
- *Wissen:* Fabios `wissen\SAP_LEARNINGS.md` hat gegenueber dem 11.11. 66 neue Zeilen (11.11. bis 19.11.); die
  fuer uns wichtigen stehen in `docs/rag/LEARNINGS.md` 2026-11-19. Eine Token-Regel enthaelt das Paket nicht;
  Textvorschlag fuer Fabios `CLAUDE.md` ging am 19.11. im Chat an Ingo.

**Paket fuer Fabio, Neuauflage (2026-12-04, Auftrag Ingo „bringe auf neusten Stand, Zip auf Desktop“):**
`Desktop\SAP-Werkzeug_2026-12-04.zip` (38 Dateien), gebaut im Scratchpad aus dem Paket vom 11.11.; `.tmp_sap_probe/` und
die Skills im Repo unveraendert. Neu darin: die Repo-Fassungen von `P76Lesen.vbs`, `P76SitzungSchliessen.vbs`,
`SapGuiP76Hilfe.vbs`, `SapGuiT76Hilfe.vbs` (Id-Vergleich, `gridcols`), dazu `P76Se16Export.vbs`, `P76Se16nExport.vbs`,
`P76SitzungAufraeumen.vbs` und `SapGuiT76GatewayGet.vbs` (alle mit Pruefung der eigenen Sitzung). Nicht aufgenommen:
`SapGuiGatewayStatusP76.vbs` (Sitzungsindex ohne Id-Pruefung) und alle Skripte fuer Auftraege, Klassen und Caches.
Die Skills `sap-gui-sitzung`, `sap-lesen` und `sap-plan-zwei-phasen` liegen als Paketfassung unter `.claude\skills\`
(Pfade umgeschrieben, Kopfnotiz „Ingo meint den Benutzer des Pakets“); `gateway-set-aendern` und `sap-transportauftrag`
fehlen bewusst, ihre Skripte sind nicht im Paket. `CLAUDE.md` des Pakets: P76 nur lesen **und nur mit Freigabe des
Menschen je Schritt** (wie Ingos Regel vom 03.12.), keine Wegwerfskripte, SAP-GUI-Sicherheit nur der Mensch,
`MSYS_NO_PATHCONV=1`. `wissen\SAP_LEARNINGS.md` um 72 SAP-Zeilen aus `docs/rag/LEARNINGS.md` seit 11.11. ergaenzt
(ohne Spalte Detail, zwei Finanzzeilen mit Personennamen weggelassen), `SAP_BEDIENUNG.md` mit Nachtrag oben,
`LIESMICH.md` mit Abschnitt „Neu seit 11.11.“. Fabios eigene Ergaenzungen (IC-Wochenlauf-Skripte, eigene Learnings,
Git-Repo, siehe oben) kennt das Paket nicht; das LIESMICH sagt deshalb: alten Ordner behalten, Eigenes von Hand
uebernehmen. `RunSapProbe.ps1` des Pakets hat dieselbe `--out`-Falle wie unseres (Skill `sap-lesen` nennt sie).
Verteilung an Fabio macht Ingo.

**RFC-Rechte von FPA in T76 (gelesen 2026-11-11, AGR_USERS/AGR_1251/TFDIR):** FPA hat `Z_RFC_ALLES_RW` (seit 2010), dieselbe
RFC-Rolle wie KOI. Damit gehen `system-info` (SRFC) und `table-read` (SDTX; S_TABU_DIS 03 fuer &NC&, AA-OZ, QA-ZZ, ohne P*).
Nicht abgedeckt: `table-fields` (SDIFRUNTIME), `function-info`/`function-search` (RFC1), `abap-read`/`abap-write` (SIFP). KOI
kann alles nur dank `Z_SAP_ALL_OHNE_HR_FI_UM` (S_RFC/S_TABU/S_DEVELOP `*`), fuer FPA zu breit. Eine schmale Z-Rolle fuer die
drei Gruppen gibt es nicht. Zustaendig fuer Rollen ist **Lucas** (Hinweis Fabio 2026-11-11); Ingo ordnet nur zu.

1. `docs/AGENT_COORDINATION.md` lesen und eintragen.
2. Diese Datei und die fachliche Arbeitsdatei lesen.
3. `cscript //nologo .tmp_sap_probe\SapGuiInspect.vbs` — welche Sitzungen sind offen?
4. **Fuer alles Lesende zuerst pruefen, ob ein ABAP-Report die Frage beantwortet.**
   Wenn ja: Report schreiben, im Chat posten, Ingo legt ihn in SE38 als `$TMP` an und
   fuehrt ihn aus. Vorlage: `saptasks/zzprdat/produktiv/Z_ZZPRDAT_CHECK.abap`.
5. Erst fuer Schreiboperationen zum GUI-Scripting greifen, und dort jede Aenderung
   ueber ein Zustandsfeld zurueckmessen.
6. **Geaenderten Klassen- oder Reportquelltext ueber RFC zuruecklesen**
   (`abap-read <KLASSE>==CM0xx`), nicht der Bildschirmmeldung glauben. Die
   Includenummer findet man ueber
   `table-read TRDIR --where "NAME LIKE '<KLASSE>%' AND UDAT = '<heute>'"`.
7. Bei OData-Aenderungen: ~~`/IWFND/CACHE_CLEANUP` fuer die Modell-ID~~ *(ueberholt, berichtigt 2026-11-12 nach
   `docs/rag/LEARNINGS.md` 2026-11-02 und `.claude/agents/sap-t76.md`: in T76 zuerst `/IWBEP/CACHE_CLEANUP`, dann
   `/IWFND/CACHE_CLEANUP`; Unterabschnitt „Gateway-Caches“ in Abschnitt 3)*, dann im
   Gateway Client **drei** Dinge pruefen — `$metadata`, das neue EntitySet und
   **ein bestehendes EntitySet**. Der dritte Punkt ist der wichtigste, sobald
   eine generische Methode redefiniert wurde: ueber sie laufen alle Sets des
   Service.
8. Am Ende `UserScripting` wieder auf `0`, Doku nachfuehren, committen.

## 8. Fertige Befehlsfolgen zum Kopieren

Alle Aufrufe laufen aus der Repository-Wurzel. Sie setzen voraus, dass SAP GUI mit einer
angemeldeten T76/100-Sitzung offen ist und `UserScripting` auf `1` steht.

### Lage feststellen

```powershell
cscript.exe //nologo '.tmp_sap_probe\SapGuiInspect.vbs'
cscript.exe //nologo '.tmp_sap_probe\SapGuiOpenNewTransaction.vbs' SE38
```

### Einen Bildschirm verstehen

Das ist der Einstieg in **jede** neue Maske. Ohne den Baum kennt man die Element-Ids nicht.

```powershell
$o = "$PWD\.tmp_sap_probe\dump.txt"
cscript.exe //nologo '.tmp_sap_probe\SapGuiDumpSession.vbs' CO01 $o | Out-Null
Select-String -Path $o -Pattern '/usr/ctxt|/usr/txt|wnd\[1\]' | ForEach-Object { $_.Line.Trim() }
cscript.exe //nologo '.tmp_sap_probe\SapGuiInspectMainToolbar.vbs' CO01
```

### Fertigungsauftrag anlegen und freigeben — der schnelle Weg

`SapGuiRunFlow.vbs` erledigt den ganzen Vorgang in **einem** Aufruf und beantwortet die
Zwischendialoge selbst:

```powershell
# anlegen und freigeben; gibt am Ende AUFTRAGSNUMMER=... aus
cscript.exe //nologo '.tmp_sap_probe\SapGuiRunFlow.vbs' co01 '36385' '1100' 'PP21' '1' '09.10.2026' 'ja'

# anlegen ohne Freigabe (fuer Tests, bei denen erst spaeter freigegeben wird)
cscript.exe //nologo '.tmp_sap_probe\SapGuiRunFlow.vbs' co01 '36385' '1100' 'PP21' '1' '09.10.2026' 'nein'

# bestehenden Auftrag freigeben und sichern
cscript.exe //nologo '.tmp_sap_probe\SapGuiRunFlow.vbs' co02release '1241803'

# nur den Status lesen, ohne etwas zu aendern
cscript.exe //nologo '.tmp_sap_probe\SapGuiRunFlow.vbs' status '1241804'
```

Am 2026-09-03 gemessen: aus sieben Einzelaufrufen wurde einer, mit derselben Wirkung.

**Wichtige Eigenschaft:** Ein Dialog, den die Regeltabelle nicht kennt, wird **nicht** blind
weggeklickt. Der Ablauf bricht ab, meldet Titel und verfuegbare Schaltflaechen und
ueberlaesst die Entscheidung dem Menschen. Blindklicken in einem gemeinsam genutzten
Testsystem ist die gefaehrlichste Abkuerzung, die es gibt. Wer eine neue Maske trifft,
ergaenzt die Funktion `DialogRegel` um eine Zeile.

Bekannte Dialoge und ihre Antworten:

| Dialogtitel | Antwort |
|---|---|
| Materialstatuspruefung | Ja, Komponente uebernehmen |
| Information | Weiter |
| Auftrag freigeben | freigeben, oder Abbrechen im Modus `nein` |
| Statusverarbeitung: Freigeben | Weiter |

### Fertigungsauftrag anlegen und freigeben — Einzelschritte

Nur noch noetig, wenn der Ablauf oben an einer neuen Maske haengt. Die Dialoge kommen in
dieser Reihenfolge.

```powershell
# 1. Einstiegsbild: Material, Werk, Auftragsart
cscript.exe //nologo '.tmp_sap_probe\SapGuiCo01Start.vbs' '36385' '1100' 'PP21'

# 2. Kopf: Menge und Eckendtermin. Kein Wochenende waehlen, sonst Warnung.
cscript.exe //nologo '.tmp_sap_probe\SapGuiCo01FillHeader.vbs' '1' '02.10.2026'

# 3. "Materialstatuspruefung": Komponente trotzdem uebernehmen
cscript.exe //nologo '.tmp_sap_probe\SapGuiPressButton.vbs' CO01 'wnd[1]/usr/btnSPOP-VAROPTION1'

# 4. "Information: Fehlende Materialverfuegbarkeit" bestaetigen
cscript.exe //nologo '.tmp_sap_probe\SapGuiPressButton.vbs' CO01 'wnd[1]/tbar[0]/btn[0]'

# 5. "Auftrag freigeben": freigeben (btnCANCEL statt VAROPTION1 sichert OHNE Freigabe)
cscript.exe //nologo '.tmp_sap_probe\SapGuiPressButton.vbs' CO01 'wnd[1]/usr/btnSPOP-VAROPTION1'

# 6. "Statusverarbeitung: Freigeben" mit Weiter schliessen
cscript.exe //nologo '.tmp_sap_probe\SapGuiPressButton.vbs' CO01 'wnd[1]/usr/btnOPTION2'

# 7. Sichern. Die Auftragsnummer steht in der Statusmeldung.
cscript.exe //nologo '.tmp_sap_probe\SapGuiPressButton.vbs' CO01 'wnd[0]/tbar[0]/btn[11]'
```

Die Freigabe-Schaltflaeche im Kopf ist `wnd[0]/tbar[1]/btn[25]` (Strg+F1). Den Auftragsstatus
liest man aus `wnd[0]/usr/txtCAUFVD-STTXT`; `FREI` heisst freigegeben.

**Achtung:** Auftragsart `PP21` gibt beim Sichern automatisch frei. Der Dialog „Auftrag
freigeben" erscheint auch dann, wenn man die Freigabe nie angestossen hat. Wer bewusst
einen unfreigegebenen Auftrag braucht, drueckt dort `wnd[1]/usr/btnCANCEL`; die Meldung
lautet dann „Freigabe abgelehnt", der Auftrag wird trotzdem gesichert.

### Bestehenden Auftrag freigeben (CO02)

```powershell
cscript.exe //nologo '.tmp_sap_probe\SapGuiOpenNewTransaction.vbs' CO02
# Auftragsnummer steht meist schon im Feld; sonst wnd[0]/usr/ctxtCAUFVD-AUFNR setzen
cscript.exe //nologo '.tmp_sap_probe\SapGuiSendVKey.vbs' CO02 0
cscript.exe //nologo '.tmp_sap_probe\SapGuiPressButton.vbs' CO02 'wnd[0]/tbar[1]/btn[25]'
cscript.exe //nologo '.tmp_sap_probe\SapGuiPressButton.vbs' CO02 'wnd[1]/usr/btnSPOP-VAROPTION1'
cscript.exe //nologo '.tmp_sap_probe\SapGuiPressButton.vbs' CO02 'wnd[0]/tbar[0]/btn[11]'
```

### Report ausfuehren und die Liste auslesen

Der Report heisst im System **`Z_ZZPRDAT_CHECK`** und liegt im Paket `ZPP1`; die Vorlage im
Repository ist `saptasks/zzprdat/produktiv/Z_ZZPRDAT_CHECK.abap`. Bis zum 2026-09-04 hiess
er `ZTESTQQ` und lag in `$TMP`; dieser Report ist geloescht.

```powershell
# Falls die Liste noch offen ist: mit F3 zurueck auf das Selektionsbild
cscript.exe //nologo '.tmp_sap_probe\SapGuiSendVKey.vbs' SE38 3
cscript.exe //nologo '.tmp_sap_probe\SapGuiRunZzprdatCheck.vbs' '1241802' '1241803'
```

**Das Auslesen der Listenausgabe ist der Trick, der am meisten Zeit spart.** Eine klassische
ABAP-Liste besteht aus `GuiLabel`-Elementen mit Spalten- und Zeilenkoordinate. Dieses
Snippet setzt sie wieder zu lesbaren Zeilen zusammen:

```powershell
$o = "$PWD\.tmp_sap_probe\liste.txt"
cscript.exe //nologo '.tmp_sap_probe\SapGuiDumpSession.vbs' SE38 $o | Out-Null
$zeilen = @{}
foreach ($l in (Get-Content $o)) {
  if ($l -match 'lbl\[(\d+),(\d+)\].*\| Text=(.*)$') {
    $sp=[int]$Matches[1]; $ze=[int]$Matches[2]; $tx=$Matches[3]
    if (-not $zeilen.ContainsKey($ze)) { $zeilen[$ze] = @{} }
    $zeilen[$ze][$sp] = $tx
  }
}
foreach ($ze in ($zeilen.Keys | Sort-Object)) {
  $s = ""
  foreach ($sp in ($zeilen[$ze].Keys | Sort-Object)) {
    $s += (" " * [Math]::Max(0, $sp - $s.Length)) + $zeilen[$ze][$sp]
  }
  if ($s.Trim()) { $s }
}
```

Damit laesst sich jede klassische `WRITE`-Liste vollstaendig auswerten, ohne Ingo um einen
Screenshot zu bitten. Fuer ALV-Grids gilt das nicht; dort ist `GetCellValue` der Weg.

### Eine Methode einer Klasse aendern, aktivieren und gegenlesen

Der vollstaendige Ablauf vom 2026-09-11, ohne einen einzigen Klick. Aus der
Bash-Shell, deshalb die Pfadkonvertierung abschalten.

*(Nicht mehr gueltig als Kopiervorlage, markiert 2026-11-12: Die Befehlsfolge unten arbeitet durchgehend mit Sitzungsindex 0,
also Ingos Sitzung, und mit `SapGuiOkCode.vbs`, das Abschnitt 7 (Absatz „Paket fuer Fabio“) unter den Skripten nennt, „die
eine Sitzung ohne Schutz steuern“. Geltende Regel aus `.claude/agents/sap-t76.md`: „immer in einer **eigenen** Sitzung
arbeiten, Ingos Sitzungen (`ses[0]`) nie benutzen, eigene Sitzung am Ende schliessen.“ `docs/rag/LEARNINGS.md` 2026-10-22:
„Sitzung nur ueber `.Id` plus `SystemName`/`Client` waehlen, nie ueber den Index in `Children`“; 2026-11-09: „Nur den Index
verwenden, den `SapGuiNeueSitzungT76.vbs` meldet, und vor jedem Schritt pruefen, dass er auf die eigene `ses[n]`-Id zeigt;
besser Skripte mit fester Id“. Die Folge bleibt als Beleg fuer die Schrittreihenfolge vom 2026-09-11 stehen und ist nicht
auf den heutigen Weg umgeschrieben; siehe `SapGuiT76Hilfe.vbs` in Abschnitt 6 und den Vermerk in Abschnitt 0.)*

```bash
export MSYS_NO_PATHCONV=1 MSYS2_ARG_CONV_EXCL='*'

CL=ZCL_ZPOWERBI_EINKAUF_DPC_EXT
M='/IWBEP/IF_MGW_APPL_SRV_RUNTIME~GET_ENTITYSET'
F='C:\...\docs\abap\ZFIN_JOURNAL_DPC_GET_ENTITYSET.abap'

# 1. Klasse im Aendern-Modus oeffnen (ueber den Sitzungsindex, nicht den TX-Code)
cscript //nologo .tmp_sap_probe/SapGuiOkCode.vbs 0 '/nSE24'
cscript //nologo .tmp_sap_probe/SapGuiFeldSetzen.vbs SE24 'wnd[0]/usr/ctxtSEOCLASS-CLSNAME' "$CL"
cscript //nologo .tmp_sap_probe/SapGuiPressButton.vbs SE24 'wnd[0]/usr/btnPUSH_CHANGE'

# 2. Quelltext setzen und sichern
cscript //nologo .tmp_sap_probe/SapGuiKlassenMethodeQuelltext.vbs 0 "$M" "$F"

# 3. Syntax pruefen (Strg+F2)
cscript //nologo .tmp_sap_probe/SapGuiPressButton.vbs SE24 'wnd[0]/tbar[1]/btn[26]'

# 4. Ganze Klasse ueber das Einstiegsbild aktivieren (Strg+F3)
cscript //nologo .tmp_sap_probe/SapGuiOkCode.vbs 0 '/nSE24'
cscript //nologo .tmp_sap_probe/SapGuiFeldSetzen.vbs SE24 'wnd[0]/usr/ctxtSEOCLASS-CLSNAME' "$CL"
cscript //nologo .tmp_sap_probe/SapGuiPressButton.vbs SE24 'wnd[0]/tbar[1]/btn[27]'
cscript //nologo .tmp_sap_probe/SapGuiInaktiveMarkieren.vbs 0 aktivieren "$CL"

# 5. Gegenlesen ueber RFC, nicht ueber den Bildschirm
powershell -File .tmp_sap_probe/RunSapProbe.ps1 abap-read "${CL}==CM01W" --quiet
```

Schritt 4 laeuft je Klasse einzeln: der Arbeitsvorrat aus dem Einstiegsbild
enthaelt nur die Objekte **dieser** Klasse.

### Quelltext aus dem System holen, wenn der Editor ihn nicht hergibt

*(Ueberholt als erster Weg, markiert 2026-11-12: Den Ist-Stand liefert `abap-read` ueber RFC mit der DPAPI-Ablage, auch fuer
Klassen-Includes (Abschnitt „ABAP aus Klassen IST lesbar“, 2026-09-11; Abschnitt 9). „Der Weg ohne Passwort“ unten stammt
aus der Zeit, als RFC eine Passworteingabe kostete. Der Wegwerfreport bleibt als Notweg stehen.)*

Der ABAP-Editor ist ueber die Scripting-Schnittstelle nicht auslesbar, auch nicht ueber die
Eigenschaft `Text`. Wer aber `SapGuiSetReportSource.vbs` oder
`SapGuiSetBadiMethodSource.vbs` benutzt, ersetzt den **gesamten** Puffer und braucht deshalb
zwingend den exakten Ist-Stand — sonst zerstoert das Zurueckschreiben das Objekt.

Der Weg ohne Passwort ist ein Wegwerfreport in `$TMP`, der `READ REPORT` macht und das
Ergebnis mit `gui_download` auf einen **festen** Pfad schreibt. Fest deshalb, weil ein
Dateidialog ein Windows-Fenster waere, das kein Skript bedienen kann. Fuer einen
Methodenrumpf einer Klasse braucht es zuerst den Namen des Includes:

```abap
data ls_key type seocpdkey.
ls_key-clsname = 'ZCL_IM__ZZPRDAT_UPDATE'.
ls_key-cpdname = 'IF_EX_WORKORDER_UPDATE~BEFORE_UPDATE'.
lv_prog = cl_oo_classname_service=>get_method_include( mtdkey = ls_key ).
read report lv_prog into lt_src.
```

Am 2026-09-07 lieferte das `ZCL_IM__ZZPRDAT_UPDATE========CM008`, 50 Zeilen. Die Vorlage
liegt als `saptasks/zc12/Z_KOI_SRC_DUMP.abap` im Repository; das Objekt selbst ist nach
Gebrauch geloescht worden.

**Zwei Fallen dabei.** Erstens fragt SAP GUI beim Schreiben auf die Platte nach, und diese
Sicherheitsabfrage ist ein Windows-Dialog: Die Sitzung meldet danach „Die fuer diesen Vorgang
erforderlichen Daten sind noch nicht verfuegbar", bis jemand sie bestaetigt. Zweitens schreibt
`gui_download` mit `codepage = '4110'` UTF-8, waehrend `SapGuiSetReportSource.vbs` die Datei
frueher in der ANSI-Codepage gelesen hat. Deutsche Umlaute waeren dabei still zu
Buchstabensalat geworden; das Skript liest seit dem 2026-09-07 ueber `ADODB.Stream` als UTF-8.

### Versionsverwaltung eines Reports auswerten

Am 2026-09-04 fuer `ZM_ABGLEICH_KTSCH` durchlaufen. Der Weg beantwortet drei Fragen ohne
eine einzige Aenderung am Objekt: wer hat wann geaendert, welcher Transport gehoert dazu,
und **in welchen Versionen kommt ein bestimmter Bezeichner ueberhaupt vor**.

```powershell
# SE38, Programm eintragen, Quelltext anzeigen
cscript.exe //nologo '.tmp_sap_probe\SapGuiFeldSetzen.vbs' SE38 'wnd[0]/usr/ctxtRS38M-PROGRAMM' 'ZM_ABGLEICH_KTSCH'
cscript.exe //nologo '.tmp_sap_probe\SapGuiSelectElement.vbs' SE38 'wnd[0]/usr/radRS38M-FUNC_EDIT'
cscript.exe //nologo '.tmp_sap_probe\SapGuiPressButton.vbs' SE38 'wnd[0]/usr/btnSHOP'

# Hilfsmittel -> Versionen -> Versionsverwaltung
cscript.exe //nologo '.tmp_sap_probe\SapGuiSelectElement.vbs' SE38 'wnd[0]/mbar/menu[3]/menu[12]/menu[0]'

# Die Versionsliste ist ein ALV-Grid, kein klassisches Listenbild
$grid = 'wnd[0]/usr/cntlCONT/shellcont/shell/shellcont[0]/shell'
cscript.exe //nologo '.tmp_sap_probe\SapGuiGridLesen.vbs' SE38 $grid 60
```

**Menuepunkte brauchen `SapGuiSelectElement.vbs`, nicht `SapGuiPressButton.vbs`.** Ein
`GuiMenu` kennt `Press` nicht; der Aufruf endet mit „Das Objekt unterstuetzt diese
Eigenschaft oder Methode nicht".

**Der eigentliche Zeitsparer ist die Suche ueber alle Versionen**, Knopf `tbar[1]/btn[9]`
(F9). Das Suchfeld ist ein Control, kein Textfeld; `SapGuiFeldSetzen.vbs` setzt es trotzdem.
Danach traegt die Spalte `COMPARE` bei den Treffern das Symbol `Gefunden`. So laesst sich in
einem Durchgang datieren, **wann ein Bezeichner ins Programm kam**, ohne einen einzigen
Zeilenvergleich zu oeffnen.

**Sie sucht in den geaenderten Zeilen, nicht im ganzen Text der Version.** Der Dialog sagt es
selbst: „Suchen Sie nach Aenderungen innerhalb von Versionen". Am 2026-09-04 belegt: die Suche
nach `report z_abgleich_ktsch` meldet nur Version 3, obwohl der Zeilenvergleich die Zeilen 1
bis 116 von Version 4 als unveraendert gegenueber Version 3 ausweist, die Anweisung dort also
ebenfalls steht. „Gefunden" heisst **eingefuehrt oder geaendert**, „nicht gefunden" heisst
**unveraendert**, nicht „nicht vorhanden". Wer daraus „kommt nur in dieser Version vor" liest,
zieht falsche Schluesse. Fuer die Frage „ist der Bezeichner ueberhaupt drin" ist der
Zeilenvergleich die Quelle.

```powershell
cscript.exe //nologo '.tmp_sap_probe\SapGuiPressButton.vbs' SE38 'wnd[0]/tbar[1]/btn[9]'
cscript.exe //nologo '.tmp_sap_probe\SapGuiFeldSetzen.vbs' SE38 'wnd[1]/usr/cntlCONT_TEXT/shellcont/shell' 'fmt_quan'
cscript.exe //nologo '.tmp_sap_probe\SapGuiPressButton.vbs' SE38 'wnd[1]/tbar[0]/btn[0]'
```

Der Zeilenvergleich braucht genau zwei markierte Zeilen und `tbar[1]/btn[8]` (F8). Sein
Ergebnis ist wieder eine klassische Liste, also `Get-SapList.ps1`, und sie ist lang:
weiterblaettern mit VKey `82`.

```powershell
cscript.exe //nologo '.tmp_sap_probe\SapGuiGridMarkieren.vbs' SE38 $grid '1,2'
cscript.exe //nologo '.tmp_sap_probe\SapGuiPressButton.vbs' SE38 'wnd[0]/tbar[1]/btn[8]'
& '.\.tmp_sap_probe\Get-SapList.ps1' -Transaktion SE38
```

**Wenn ploetzlich kein Aufruf mehr durchkommt, zuerst die Verbindung pruefen, nicht das
Skript.** Am 2026-09-04 blieb mitten in einer Reihe von Suchlaeufen jeder Aufruf haengen, bis
hin zu `SapGuiInspect.vbs`. Der Verdacht fiel zuerst auf einen offenen Modaldialog; tatsaechlich
war der VPN abgebrochen und mit ihm die SAP-Sitzung. `SapGuiInspect.vbs` meldet dann
`Connections=0`, und nach der Neuanmeldung steht die Verbindung zuerst mit `Client=000` und
leerem Benutzer auf dem Anmeldebild — alle Skripte hier suchen aber gezielt `T76` mit
`Client=100` und finden noch nichts. Eine Warteschleife auf `Client=100 User=...` erspart das
Raten.

### Objekte in einem echten Paket statt in `$TMP` anlegen

Der Ablauf ist bei jedem Objekttyp derselbe: anlegen, sichern, **Paket** eintragen,
**Transportauftrag** bestaetigen. Zwei Dialoge, immer in dieser Reihenfolge. Am 2026-09-04
in T76/100 fuer Paket `ZPP1` und Auftrag `T76K912490` durchlaufen.

```powershell
# Paketdialog "Objektkatalogeintrag anlegen" beantworten.
# Das Fenster ist je nach Verschachtelung wnd[1], wnd[2] oder wnd[3].
cscript.exe //nologo '.tmp_sap_probe\SapGuiPaketZuordnen.vbs' SE19 ZPP1 'wnd[2]'

# Danach "Abfrage transportierbarer Workbench-Auftrag".
# Ein passender Auftrag steht meist schon im Feld KO008-TRKORR; dann genuegt btn[0].
# Beim allerersten Objekt legt btn[8] einen neuen Auftrag an.
cscript.exe //nologo '.tmp_sap_probe\SapGuiPressButton.vbs' SE19 'wnd[2]/tbar[0]/btn[0]'
```

**Report anlegen** geht nicht mit `SapGuiSetReportSource.vbs`, das nur bestehende Reports
aendert. In SE38: Name setzen, `btnNEW` druecken, im Eigenschaftenbild `RS38M-REPTI`
fuellen **und** die Auswahlliste `TRDIR-SUBC` auf Schluessel `1` („Ausfuehrbares Programm")
setzen. Ohne Typ kommt „Bitte geben Sie einen Wert an", und die Meldung nennt das Feld
nicht. Erst danach sichern, Paket, Auftrag; dann den Quelltext einspielen.

**Aktivieren:** Sobald die Objekte in einem echten Paket liegen, stehen sie im Dialog
„Inaktive Objekte" auf dem Reiter **Transportierbare Objekte**, nicht mehr unter „Lokale
Objekte". Wer weiter `SapGuiWorklistSelect.vbs` benutzt, markiert nichts und der Dialog
bleibt scheinbar wirkungslos stehen. Dafuer gibt es `SapGuiWorklistTransport.vbs`.

**Nachweisen, was im Auftrag steckt:** SE01, Reiter „Einzelanzeige", Auftragsnummer,
„Anzeigen". Die Objektliste steckt nicht im Auftrag, sondern in seiner Aufgabe: mit
`SapGuiFokus.vbs SE01 '<Label der Aufgabenzeile>' 2` hineinspringen, dann Reiter „Objekte".
Die Tabelle liest man ueber `TRE071X-OBJECT`, `TRE071X-OBJ_NAME` und `TRE071X-OBJ_DESCRI`.

### Planauftrag umsetzen: MD04 und CO41

Beide brauchen einen Planauftrag aus MD11.

```powershell
cscript.exe //nologo '.tmp_sap_probe\SapGuiMd11Profil.vbs'
cscript.exe //nologo '.tmp_sap_probe\SapGuiMd11Anlegen.vbs' '36385' '1100' '1' '19.10.2026'
```

**MD04:** Material und Werk stehen meist schon im Einstiegsbild, Enter zeigt die Liste. Die
Tabelle zeigt nur fuenf Zeilen; der Planauftrag steht weiter unten und wird mit
`SapGuiTabelleSuchen.vbs` gefunden und mit `F2` geoeffnet. Im Detailfenster fuehrt
`wnd[1]/tbar[0]/btn[25]` („-> FertAuftr") in die CO01-Maske; danach laufen dieselben
Dialoge wie beim Anlegen.

```powershell
$tab = 'wnd[0]/usr/subINCLUDE1XX:SAPMM61R:0750/tblSAPMM61RTC_EZ'
cscript.exe //nologo '.tmp_sap_probe\SapGuiTabelleSuchen.vbs' MD04 $tab '2406064' 'MDEZ-EXTRA' 2
cscript.exe //nologo '.tmp_sap_probe\SapGuiPressButton.vbs' MD04 'wnd[1]/tbar[0]/btn[25]'
```

**Achtung, Sitzungskollision:** Die Umsetzung aus MD04 laeuft intern unter dem
Transaktionscode **CO40**. Alle Skripte hier suchen die Sitzung ueber den
Transaktionscode und nehmen die **erste** passende. Ist noch eine aeltere CO40- oder
CO01-Sitzung offen, landen die Klicks dort. Erst die alte Sitzung mit `/n` parken, dann
weiterarbeiten. Am 2026-09-04 hat das zwei Rundreisen gekostet.

**CO41:** Werk steht meist schon da, Material eintragen, `F8`. Die Trefferliste ist eine
`GuiTableControl`; Zeile markieren, dann `wnd[0]/tbar[1]/btn[20]` („Umsetzen"). Die
Rueckfrage „Fehlende Verfuegbarkeit" wird mit `wnd[1]/usr/btnDY_VAROPTION1` bejaht.

```powershell
cscript.exe //nologo '.tmp_sap_probe\SapGuiFeldSetzen.vbs' CO41 'wnd[0]/usr/ctxtCAUFVD-MATNR' '36385'
cscript.exe //nologo '.tmp_sap_probe\SapGuiSendVKey.vbs' CO41 8
cscript.exe //nologo '.tmp_sap_probe\SapGuiTabelleMarkieren.vbs' CO41 'wnd[0]/usr/tblSAPLCOUPTCTRL_0200' '0'
cscript.exe //nologo '.tmp_sap_probe\SapGuiPressButton.vbs' CO41 'wnd[0]/tbar[1]/btn[20]'
```

**CO41 gibt nicht frei.** Der Auftrag entsteht und wird gesichert, aber ohne Freigabe. Wer
den Freigabetrigger messen will, gibt anschliessend ueber CO02 oder COHV frei.

**Nachtrag vom 2026-09-07 zu den aufgabenspezifischen Skripten.** Drei davon sind auf einen
bestimmten Bildschirmzustand zugeschnitten und brechen sonst ab, ohne dass der Grund am
Fehlertext ablesbar waere:

* `SapGuiMd11Anlegen.vbs` erwartet das Anlagebild „Planauftrag anlegen: Lagerauftrag". Nach
  jedem gesicherten Planauftrag steht MD11 wieder auf dem Einstiegsbild, deshalb vor **jedem**
  weiteren Anlegen erneut `SapGuiMd11Profil.vbs` aufrufen.
* `SapGuiCo40Umsetzen.vbs` braucht **zwei** Argumente, Planauftrag und Auftragsart. Fehlt das
  zweite, endet es mit „Index ausserhalb des gueltigen Bereichs".
* `SapGuiCohvSammelfreigabe.vbs` ist an der Ruecklesung der Funktionsauswahl gescheitert. Der
  Bildschirm selbst ist in Ordnung: Reiter „Massenbearbeitung - Freigabe" waehlen, Funktion
  steht dann schon auf „Freigabe", Auftragsbereich auf dem Reiter „Selektion" setzen, `F8`,
  Zeile mit `SapGuiGridMarkieren.vbs` markieren, dann Menue „Massenbearbeitung → Ausfuehren"
  und den Dialog „Auftrag freigeben" bestaetigen.

Beim Anlegen ueber CO01 fragt SAP fuer Material 36385 nach dem Materialstatus der Komponente
`D24057`. `SapGuiRunFlow.vbs` beantwortet das selbst; wer von Hand klickt, bekommt den Dialog
scheinbar endlos wieder, weil der Ablauf ohne den passenden naechsten Schritt an derselben
Stelle stehen bleibt.

### Kleine Regeln, die Rundreisen sparen

* Nach jedem Knopfdruck meldet `SapGuiPressButton.vbs` bereits Fenster, Statustyp,
  Statusmeldung und offenen Dialog. Ein zusaetzlicher Dump ist meist unnoetig.
* Erscheint „The control could not be found by id", hat sich die Maske zwischen Dump und
  Klick geaendert. Dann neu dumpen statt den Aufruf zu wiederholen.
* Eingabefelder behalten ihre Werte zwischen Aufrufen. CO02 hat die zuletzt bearbeitete
  Auftragsnummer meist schon stehen, SE38 den zuletzt ausgefuehrten Report.
* Nach dem Sichern springt CO01 auf das Einstiegsbild zurueck und **leert die Felder**.
  Fuer den naechsten Auftrag wieder mit `SapGuiCo01Start.vbs` beginnen.

## 9. Passwort einmal statt bei jedem Lauf

SapProbe fragt von sich aus bei jedem Aufruf nach dem Passwort. In einer Analysesitzung
sind das schnell ein Dutzend Unterbrechungen, bei denen jemand am Rechner sitzen muss.

`SapCredential.ps1` legt das Passwort einmalig mit der Windows-Datenschutz-API (DPAPI) ab.
Der Schluessel haengt am Windows-Konto und am Rechner: Die Datei ist anderswo wertlos. Sie
liegt unter `%LOCALAPPDATA%\TrafagSap\` und **nicht** im Repository.

```powershell
. .\.tmp_sap_probe\SapCredential.ps1
Set-SapPassword       # einmalig, verdeckte Eingabe
Test-SapPassword      # zeigt, ob und seit wann etwas abgelegt ist
Remove-SapPassword    # loescht die Ablage wieder
```

Danach laeuft SapProbe ohne Rueckfrage:

```powershell
.\.tmp_sap_probe\RunSapProbe.ps1 system-info
.\.tmp_sap_probe\RunSapProbe.ps1 table-read AUFK --where "AUFNR EQ '000001241804'" --fields "AUFNR,AUART"
```

*(Beispiel berichtigt am 2026-11-12 nach dem Kopf von `RunSapProbe.ps1`. Vorher stand hier
`table-read AUFK 5 "AUFNR EQ '000001241804'"`; die Zeilenzahl als Positionsargument bricht ab („Unexpected positional
argument“, `docs/rag/LEARNINGS.md` 2026-11-10).)*

Ist nichts abgelegt, fragt `RunSapProbe.ps1` einmal fuer diesen Lauf und speichert nichts.
*(Fuer Agenten gilt das nicht, markiert 2026-11-12. `.claude/agents/sap-t76.md`: „`.tmp_sap_probe/RunSapProbe.ps1 <befehl>`
nimmt die DPAPI-Ablage aus `SapCredential.ps1` (vorher `Test-SapPassword`). Keine Ablage vorhanden: anhalten und das im
Bericht sagen, nicht fragen.“ Die Abfrage also nie ausloesen; `docs/rag/LEARNINGS.md` 2026-11-05: „nie ein Passwort
erfragen“.)*

**Absichtliche Grenze: nur T76.** Fuer das Produktivsystem P76 wird kein Passwort
gespeichert; `Get-SapPassword -System 'P76'` bricht mit einer Meldung ab. Diese Grenze ist
hart im Code verankert und nicht ueber einen Parameter aufhebbar. Ein gespeichertes
Produktivpasswort auf einem Arbeitsplatz ist ein anderes Risiko als eine Eingabe pro Lauf,
und diese Entscheidung soll nicht beilaeufig fallen.
*(Ueberholt am 2026-11-05, was „eine Eingabe pro Lauf“ angeht, markiert 2026-11-12: Fuer P76 wird weiterhin kein Passwort
gespeichert, es wird aber auch keines eingegeben. `.claude/agents/sap-t76.md`: „Fuer P76 wird kein Passwort gespeichert, und
das bleibt so.“ `docs/rag/LEARNINGS.md` 2026-11-05: „P76 nur ueber die angemeldete GUI lesen (`P76Lesen.vbs`, SE16 in eigener
Sitzung), T76-RFC nur mit der DPAPI-Ablage; nie ein Passwort erfragen.“)*

## 10. Was bewusst *nicht* nach ABAP verlagert wurde

Der urspruengliche Gedanke war, das Anlegen und Freigeben eines Testauftrags per
`BAPI_PRODORD_CREATE` und `BAPI_PRODORD_RELEASE` in einen Report zu packen. Das ist
bewusst unterblieben, aus zwei Gruenden:

1. **Der Nutzen ist weg.** Seit `SapGuiRunFlow.vbs` existiert, kostet der Dialogweg genau
   einen Aufruf. Ein BAPI-Report waere nicht schneller.
2. **Der Beweiswert waere geringer.** Die Mailkette beschreibt einen Fehler im
   Dialogweg ueber CO01, CO02, CO40, COHV, MD04 und CO41. Ein BAPI-Aufruf durchlaeuft nicht
   zwingend dieselben BAdI-Aufrufe. Ein gruener BAPI-Test waere kein Nachweis fuer den Weg,
   um den es fachlich geht.

Nach ABAP gehoert deshalb alles **Messende**: `Z_ZZPRDAT_CHECK` liest und urteilt, das
Anlegen bleibt im Dialog. Diese Aufteilung ist die schnellste und zugleich die mit dem
hoechsten Beweiswert.

## 11. Diagnosesonden richtig bauen

Am 2026-09-03 ist eine Diagnose ins Leere gelaufen, weil die Sonde von genau den Daten
abhing, die sie pruefen sollte. Der Fehler ist lehrreich genug, um ihn festzuhalten.

Gemessen werden sollte, ob eine BAdI-Methode ueberhaupt laeuft. Die Sonde uebernahm dafuer
die Auftragsnummer aus der Schnittstellenstruktur und schrieb ein Erkennungsdatum in genau
diesen Auftrag. War die Nummer in der Struktur leer, machte `CONVERSION_EXIT_ALPHA_INPUT`
daraus zwoelf Nullen, das `UPDATE` traf null Saetze, und das Ergebnis sah exakt so aus wie
„die Methode wurde nie gerufen".

**Regel: Eine Sonde darf keinen Eingabewert verwenden, dessen Richtigkeit sie gerade
klaeren soll.** Sie schreibt in ein festes, vorher bekanntes Ziel:

```abap
METHOD if_ex_workorder_update~at_save.
  CALL FUNCTION 'Z_PP_PRDDAT_SET' IN UPDATE TASK
    EXPORTING
      iv_aufnr  = '000001241805'   " fester Testauftrag
      iv_prddat = '19000102'.      " fachlich unmoegliche Marke
ENDMETHOD.
```

Zwei weitere Punkte, die sich bewaehrt haben:

* **Je Methode eine eigene Marke und ein eigenes Ziel.** Dann beantwortet ein einziger
  Testlauf mehrere Fragen gleichzeitig, statt sie nacheinander abzuarbeiten. Jeder
  Testauftrag verbraucht einen erstmaligen Freigabeuebergang und ist danach verbraucht.
* **Ein fachlich unmoegliches Datum als Marke**, etwa `01.01.1900`. Es kann nicht zufaellig
  entstehen und ist im Nachweisreport sofort als Diagnosewert erkennbar.

## 12. Die Warnfenster von SAP GUI Scripting

Mit `WarnOnAttach = 1` und `WarnOnConnection = 1` fragt SAP GUI bei jedem Anhaengen eines
Skripts nach. Das macht unbeaufsichtigtes Arbeiten unmoeglich und aeussert sich zwischendurch
als Laufzeitfehler `Erlaubnis verweigert: 'a.GetScriptingEngine'`; ein Wiederholen desselben
Aufrufs genuegt dann meist.

Abschalten, damit im Hintergrund gearbeitet werden kann:

```powershell
$p = 'HKCU:\Software\SAP\SAPGUI Front\SAP Frontend Server\Security'
Set-ItemProperty $p WarnOnAttach 0 -Type DWord
Set-ItemProperty $p WarnOnConnection 0 -Type DWord
```

**Zurueck am Ende der SAP-Arbeit, zusammen mit `UserScripting`:**

```powershell
$p = 'HKCU:\Software\SAP\SAPGUI Front\SAP Frontend Server\Security'
Set-ItemProperty $p WarnOnAttach 1 -Type DWord
Set-ItemProperty $p WarnOnConnection 1 -Type DWord
Set-ItemProperty $p UserScripting 0 -Type DWord
```

Diese Aenderung schaltet eine Sicherheitsabfrage ab und muss deshalb **vom Benutzer selbst**
ausgefuehrt werden. Ohne die Warnungen haengt sich jedes Skript ohne Rueckfrage an eine
angemeldete SAP-Sitzung an. In einer Umgebung, in der auch produktive Systeme angemeldet
sein koennen, ist das keine Nebensaechlichkeit.

## 13. Wenn eine Struktur nicht auslesbar ist: dynamischer Komponentenzugriff

Am 2026-09-03 wurde die Zeilenstruktur von `COBAI_T_HEADER` gebraucht, um `BEFORE_UPDATE`
des BAdI `WORKORDER_UPDATE` zu implementieren. Sie liegt in einer **Typgruppe**, nicht als
DDIC-Struktur. SE11 springt dorthin, der Quelltext steht in einem ABAP-Editor, und der ist
ueber die Scripting-Schnittstelle nicht lesbar. Auch die Signaturtabelle im Class Builder
erscheint nicht im Steuerelementbaum.

Der Ausweg braucht die Struktur gar nicht:

```abap
FIELD-SYMBOLS: <ls_kopf>  TYPE any,
               <lv_aufnr> TYPE any,
               <lv_gltrp> TYPE any.

LOOP AT it_header ASSIGNING <ls_kopf>.
  UNASSIGN: <lv_aufnr>, <lv_gltrp>.
  ASSIGN COMPONENT 'AUFNR' OF STRUCTURE <ls_kopf> TO <lv_aufnr>.
  CHECK sy-subrc = 0.
  ASSIGN COMPONENT 'GLTRP' OF STRUCTURE <ls_kopf> TO <lv_gltrp>.
  CHECK sy-subrc = 0.
  " ...
ENDLOOP.
```

`ASSIGN COMPONENT` loest den Feldnamen zur Laufzeit auf. Der Uebersetzer muss die Struktur
nicht kennen, und ein fehlendes Feld fuehrt nicht zum Abbruch, sondern zu `sy-subrc <> 0`.
Die Feldnamen selbst waren aus `AUFK` und `AFKO` ohnehin bekannt.

**Das ist kein Notbehelf, sondern oft die bessere Wahl**, wenn eine Schnittstelle nur
gelesen wird: Sie bleibt auch dann uebersetzbar, wenn SAP die Struktur in einem Release
erweitert.

Kosten: Der Zugriff ist nicht typgeprueft. Deshalb sollten die Werte sofort in getypte
Variablen uebernommen werden, wie oben in `lv_aufnr` und `lv_prddat`.

### Nachtrag 2026-10-07 (ZM_OFFENE_FAUF)

* `SapGuiStrukturFelder.vbs` schreibt ab Zeile 0 und **ueberschreibt** bestehende Felder. Fuer Erweiterungen das neue dritte Argument `ErsteZeile` setzen (Anzahl vorhandener Felder, vorher per `DD03L` zaehlen und die Zeile am Bildschirm pruefen).
* Nach `SapGuiReportAnlegenLokal.vbs` steht der Dialog „Objektkatalogeintrag anlegen" offen; **sofort** `SapGuiLokalesObjekt.vbs` aufrufen. Ein dazwischen gesendetes `/nSE38` bricht die Anlage ab.
* Lokale Objekte (`$TMP`) aktiviert `SapGuiInaktiveLokalAktivieren.vbs`, nicht `SapGuiInaktiveMarkieren.vbs` (der sucht auf dem Reiter „Transportierbare Objekte").
* Selektionstexte: SE38, Radio `RS38M-FUNC_TEXT`, F6, Reiter `tabpSSSS`, Tabelle `tblSAPLSETXPSELPAR`, Spalten `RS38M-STEXTI[0,r]` (Name) und `RS38M-STEXTT[1,r]` (Text); sichern fragt nach dem Auftrag, danach aktivieren.
* `RunSapProbe.ps1` aus Bash: `powershell -NoProfile -ExecutionPolicy Bypass -File ...`, sonst blockt die Ausfuehrungsrichtlinie; aus dem PowerShell-Werkzeug bricht `table-read` mit NativeCommandError ab.
* **OData-Modell erweitert, Set liefert 404:** nach `/IWFND/CACHE_CLEANUP` (Modell `ZPOWERBI_EINKAUF_MDL`) zusaetzlich `/IWBEP/CACHE_CLEANUP` ausfuehren; der Bildschirm hat nur die Option „Cache f. alle Modelle" (`chkALLMODEL`, F8). Gemessen 2026-10-07 bei ShopZd05Set/ShopAufSet. *(Reihenfolge berichtigt am 2026-11-02, markiert 2026-11-12: zuerst `/IWBEP/CACHE_CLEANUP`, dann `/IWFND/CACHE_CLEANUP`, `docs/rag/LEARNINGS.md` 2026-11-02; Unterabschnitt „Gateway-Caches“ in Abschnitt 3.)*
* **Aus Bash immer `export MSYS_NO_PATHCONV=1 MSYS2_ARG_CONV_EXCL='*'`**, sonst wird `/nSE24` zu einem Pfad.

### Nachtrag 2026-10-12 (ZM_OFFENE_KDAUF)

* **Report kopieren** (mit Textelementen, Oberflaeche, Dynpros): `SapGuiReportKopieren.vbs <Sitzung> start <Quelle> <Ziel>`, dann `... bestaetigen los`, dann sofort `SapGuiLokalesObjekt.vbs`. Das Zielfeld im Kopierdialog heisst `txtPROGRAM_GLOBAL`.
* **Funktionsgruppe und -baustein anlegen**: `SapGuiFbAnlegen.vbs <Sitzung> gruppe|baustein ...`, danach `SapGuiLokalesObjekt.vbs`; Parameter mit `SapGuiFbParameter.vbs <Sitzung> import|export <Name> <Typ>` (Wertuebergabe wird gesetzt), RFC-faehig mit `SapGuiFbRemote.vbs` (fest Sitzung 1). *(Vorsicht, markiert 2026-11-12: ein fester Sitzungsindex kann Ingos Sitzung sein, `docs/rag/LEARNINGS.md` 2026-10-16 „Index 1 war Ingos Sitzung“ und 2026-11-09; siehe Vermerk in Abschnitt 0.)*
* **Aktivieren** mit Liste der inaktiven Objekte: `SapGuiAktivierenListe.vbs <Sitzung>`, dann `SapGuiInaktiveLokalAktivieren.vbs <Sitzung> <Name...>`; ein Name darf mehrere Zeilen haben (REPS, CUA, Texte), das Skript verlangt seit 2026-10-12 nur noch mindestens eine.
* **Vor `SapGuiSetFunctionSourceFromFile.vbs` Sitzung 1 mit `/nSE37` vorbereiten**, sonst oeffnet das Skript eine zweite Sitzung, und der Baustein bleibt dort gesperrt. *(Vorsicht, markiert 2026-11-12: „Sitzung 1“ ist ein fester Index und kann Ingos Sitzung sein, `docs/rag/LEARNINGS.md` 2026-10-16 und 2026-11-09; nur in der eigenen Sitzung arbeiten, siehe Vermerk in Abschnitt 0.)*
* **Ganze Liste lesen**: `SapGuiListeAlleSeiten.vbs <Sitzung> [MaxSeiten]` blaettert mit Bild ab; `Get-SapList.ps1` sieht nur den sichtbaren Ausschnitt.
* **Dialoggrenze 600 s** (`rdisp/scheduler/prio_high/max_runtime`): grosse Laeufe als Job. Jobstatus per `TBTCO` immer mit JOBNAME, JOBCOUNT und STRTDATE abfragen.
* **Kurzdumps lesen**: `/nST22`, `wnd[0]/usr/btnTODAY` druecken (`SapGuiDruecken.vbs`), Liste mit `SapGuiGridLesen.vbs ST22 <GridId>`, Zeile oeffnen mit `SapGuiGridZeileOeffnen.vbs`, Langtext mit `SapGuiListeAlleSeiten.vbs`.
* **Paket eines `$TMP`-Objekts aendern**: SE38 `RSWBO052` (`SapGuiReportSelektion.vbs`), Objekt ankreuzen und ausfuehren (`SapGuiTadirFugr.vbs` fuer Funktionsgruppen), Cursor auf die Zeile und "Objektkatalog aendern" (`SapGuiListeCursorTaste.vbs ... tbar[1]/btn[19]`), Paket setzen (`SapGuiPaketAendern.vbs`), neuen Auftrag anlegen (`SapGuiAuftragNeu.vbs`).
* `SapGuiSetReportSourceAuftrag.vbs` liest die Quelldatei seit 2026-10-12 als UTF-8 (vorher ANSI: Umlaute aus UTF-8-Dateien waeren verstuemmelt worden).
* `BP_JOBLOG_READ` und `RSPO_RETURN_ABAP_SPOOLJOB` sind nicht RFC-faehig; Joblisten deshalb vom Job selbst ablegen lassen (Beispiel: CMP schreibt nach `INDX(ZK)`).

### Nachtrag 2026-10-13 (lesend in P76, Berechtigungsfall)

* **Lesen in P76 ueber Ingos angemeldete GUI**: `P76Lesen.vbs` (neue Sitzung nur mit Anzeige-TX, Ingos Sitzungen bleiben unberuehrt), `P76SitzungSchliessen.vbs`, Listen auswerten mit `SapListeZeilen.py`. Die uebrigen Skripte sperren P76 absichtlich. Anleitung, Feld-Ids fuer `AGR_TCODES`/`AGR_1251`/`AGR_1252`/`EKKO` und Fallen: `saptasks/BERECHTIGUNG_RAHMENVERTRAG_AT_2026-10-13.md` Abschnitt 5.
* **Berechtigungsfaelle**: Vorgehen in sieben Schritten (Beleg klaeren, Betroffene klaeren, SU53, AGR_TCODES, AGR_1251/AGR_1252, Kandidaten suchen, nur Rollen zuordnen) in `saptasks/BERECHTIGUNG_RAHMENVERTRAG_AT_2026-10-13.md` Abschnitt 4.
* P76 ist Produktion: auch lesend nur nach Ingos ausdruecklichem Auftrag; der Auto-Modus lehnt solche Zugriffe sonst ab.

### Nachtrag 2026-11-06 (Transportauftraege buendeln, SE09)

* **Auftraege verschmelzen**: SE09, Auswahlliste der aenderbaren Auftraege, Cursor auf den Quellauftrag,
  *Hilfsmittel > Reorganisieren > Auftraege verschmelzen...* (`SAPLSTRI` 0800, Felder `KO021-TRKORR_BEF`
  Quelle und `KO021-TRKORR_AFT` Ziel, F5 prueft). Der Quellauftrag wird geloescht, seine Aufgaben haengen
  danach am Ziel, im Ziel steht ein Protokolleintrag `CORR MERG <Quelle> <Datum> <Zeit> <Benutzer>`. In
  der Einzelanzeige (F5) ist der Menuepunkt nur im Aendern-Modus nutzbar.
* **Objekte von Hand in eine Aufgabe aufnehmen**: Doppelklick auf die Aufgabe, Reiter *Objekte*, Strg+F1,
  Zeilen in `tblSAPLSCTS_OLETC_OLE` (`TRE071X-PGMID/OBJECT/OBJ_NAME`) eintragen, Enter, Sichern. **Die
  Zeilen sind danach nicht gesperrt**; *Alle markieren* und *Objekt sperren* (`btnDB_LOCK`) setzen
  `LOCKFLAG` und `TLOCK`. Bildnamen in `E071` ohne Leerraum (`SAPLXCO10100`). *Objekte aufnehmen > Frei
  gewaehlte Objekte* aus der Auftragsliste brach mit „Positionieren Sie den Cursor auf einem aenderbaren
  Auftrag“ ab. Beispiel: `saptasks/ZZPRDAT_TRANSPORTPLAN.md` Abschnitt 1, Nachtrag 2026-11-06.
* **Kurzdumps ueber RFC**: `table-read SNAP` meldet `TABLE_NOT_AVAILABLE`; ST22 in eigener Sitzung lesen
  (`SapGuiT76Hilfe.vbs grid <ses> wnd[0]/usr/cntlRSSHOWRABAX_ALV_100/shellcont/shell`).
