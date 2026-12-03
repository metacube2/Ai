# Werkzeuge für die eigene T76-Sitzung

Nachschlageliste zum Skill [sap-gui-sitzung](SKILL.md). Vollständige Skripttabellen: `saptasks/SAP_ARBEITSWEISE_UND_WERKZEUGE.md`
Abschnitt 6. Geprüft am 03.12.2026 gegen die Skripte selbst.

## `SapGuiT76Hilfe.vbs`

Aufruf `cscript //nologo .tmp_sap_probe/SapGuiT76Hilfe.vbs <befehl> ...`. `<n>` ist der Index in der T76-Verbindung; jeder
Befehl ausser `neu` und `info` prüft, dass `<n>` die gemerkte Id hat und nicht `ses[0]` ist.

| Befehl | Wirkung |
| --- | --- |
| `neu` | eigene Sitzung öffnen, neue Id über den Vergleich vorher und nachher finden und merken |
| `info` | alle T76-Sitzungen mit Index, Transaktion und Id |
| `ok <n> <okcode>` | OK-Code ins Befehlsfeld und Enter |
| `dump <n> [fenster] [tiefe]` | Elemente eines Fensters mit Id, Typ, Text und Tooltip |
| `press <n> <id>` | Knopf drücken |
| `set <n> <id> <wert>` | Feld setzen mit SetFocus und Rückmessung (`WERT=`); leeren geht nicht |
| `vkey <n> <taste> [fenster]` | Funktionstaste: 0 Enter, 3 F3, 8 F8, 11 Sichern, 12 Abbrechen |
| `select <n> <id>` | Menüpunkt, Reiter oder Radiobutton wählen |
| `check <n> <id> <0\|1>` | Ankreuzfeld setzen |
| `combo <n> <id> <schlüssel>` | Auswahlliste über den Schlüssel setzen, nicht über den Text |
| `menus <n>` | Menüleiste mit Texten |
| `tree <n> <baumId>`, `treesel`, `treedbl` | Baum lesen, Knoten markieren oder doppelklicken |
| `grid <n> <gridId>` | ALV-Grid zeilenweise, jede Zeile auf 400 Zeichen gekürzt |
| `gridcols <n> <gridId> <F1,F2>` | nur die genannten Spalten, alle Zeilen, blättert selbst |
| `gridsel <n> <gridId> <zeilen>` | Grid-Zeilen markieren, nullbasiert und kommagetrennt |
| `tabrow <n> <tableControlId> <zeile>` | sichtbare Zeile eines Table Controls markieren |
| `focus <n> <id>` | Cursor setzen, etwa vor F2 in einer Liste |
| `zu <n>` | eigene Sitzung mit `/i` schliessen und die gemerkte Id löschen |

`gridcols`, `tabrow` und `focus` stehen im Code, aber nicht in der Befehlsliste im Skriptkopf.

## Andere Skripte und ihr Sitzungsschutz

| Skript | Sitzung | Hinweis |
| --- | --- | --- |
| `SapGuiT76GatewayGet.vbs <n> <uri> <datei>` | prüft die gemerkte Id | Gateway Client muss das aktive Bild sein; nur aus PowerShell |
| `SapGuiInspect.vbs` | nur lesen, alle Verbindungen | Überblick mit System, Mandant, Transaktion |
| `SapGuiVerbindungen.vbs` | nur lesen | Verbindungen mit System und Sitzungen |
| `SapGuiFensterStatus.vbs </app/con[x]/ses[y]>` | volle Id | nur lesen: Fenstertitel und Statuszeile |
| `SapGuiFensterDump.vbs` | fest die erste Verbindung | nicht verwenden, stattdessen `dump` der Hilfe |
| `SapGuiNeueSitzungT76.vbs` | älterer Weg | durch `neu` ersetzt |
| `Get-SapList.ps1`, `SapGuiDumpSession.vbs`, `SapGuiGridLesen.vbs`, `SapGuiActivateClass.vbs` | erste T76-Sitzung mit dem genannten Transaktionscode | kann Ingos Sitzung treffen; nur, wenn `info` zeigt, dass keine andere Sitzung dieselbe Transaktion hat |
| `SapGuiAuftragNeu.vbs`, `SapGuiAuftragDialog.vbs`, `SapGuiAuftragNeuImDialog.vbs`, `SapGuiAktivierenNeuerAuftrag.vbs` | Index in der T76-Verbindung, keine Id-Prüfung | Index aus dem letzten `info`; siehe Skill `sap-transportauftrag` |
| `SapGuiKlasseAendernMitAuftrag.vbs`, `SapGuiKlassenMethodeQuelltext.vbs`, `SapGuiInaktiveMarkieren.vbs` | Index in der T76-Verbindung, keine Id-Prüfung | siehe Skill `gateway-set-aendern` |
| `SapGuiCacheCleanup.vbs`, `SapGuiGatewayStatus.vbs`, `SapGuiQuelltextLesen.vbs` | Index in der T76-Verbindung, keine Id-Prüfung | Index aus dem letzten `info` |
| `Set-SapScriptingWarnings.ps1 -Aus\|-Ein` | keine | führt nur Ingo aus |

Skripte, die die Sitzung über einen frei gewählten Index ohne Systemprüfung ansprechen (etwa `SapGuiOkCode.vbs`), sind für
die Arbeit neben Ingos Sitzungen nicht geeignet (Abschnitt 7, Absatz zum Paket vom 11.11.2026).
