# Shopfloor B2: Kunde (Kunnr, Name1) in `ShopKdTerminSet` (T76, 2026-12-02)

Stand: 2026-12-02 15:05. Gebaut vom Agenten sap-t76 im Auftrag der Hauptsitzung (Captain 02.12. „ja angehen“, Sammelmail Fabio
02.12. Punkt B2). Nur T76 Mandant 100; P76 weder gelesen noch beschrieben. **Auftrag `T76K912978` ist nicht freigegeben.**
Gebaut direkt nach dem Briefing der Hauptsitzung, ohne eigene Planfreigabe (Abschnitt 7 der SAP-Arbeitsweise); deshalb bleibt
der Auftrag offen, bis Ingo ihn freigibt. Board-Seite (liest `Name1` der KD-Zeilen) hat die Hauptsitzung gebaut.

## 1. Fachliche Definition (Briefing)

Fuer Zeilen vom Typ `KD`: `Kunnr` = VBAK-KUNNR (Auftraggeber) des Kundenauftrags, `Name1` = KNA1-NAME1 dieses Kunden. Zeilen `FA`
und `PA` bleiben leer. Sonst keine Logik geaendert.

Belege T76 (`DD03L`/`DD04L`, AS4LOCAL A): `VBAK-KUNNR` hat das Datenelement **KUNAG** (CHAR 10), `KNA1-NAME1` **NAME1_GP**
(CHAR 35); Datenelement `KUNNR` CHAR 10 (Domaene KUNNR). Das Strukturfeld `KUNNR` hat wie im Briefing das Datenelement `KUNNR`;
gleiche Laenge und Art wie VBAK-KUNNR, die Zuweisung ist verlustfrei.

## 2. Objekte, Auftrag `T76K912978` „Shopfloor B2: Kundenname in ShopKdTerminSet (Gateway)“

Workbench K, Ziel P76, Status D, KOI, angelegt 14:53:45; Aufgabe `T76K912979` (S, D). Der Auftrag entstand beim Aktivieren der
Struktur mit `SapGuiAktivierenNeuerAuftrag.vbs … NEU` (Vorschlagsfeld war leer; `T76K912971` wurde nicht benutzt). Beide Klassen
mit `SapGuiKlasseAendernMitAuftrag.vbs … T76K912978`, beim Sichern der Methoden den Auftrag mit `SapGuiAuftragDialog.vbs`
ausdruecklich auf `T76K912978` gesetzt. `E071` der Aufgabe genau:

| Pos | Objekt |
| --- | --- |
| 1 | `LIMU TABD ZSTR_SHOP_KDTERM` (Struktur bestand schon, deshalb TABD statt R3TR TABL, wie `T76K912906`) |
| 2 | `LIMU METH ZCL_ZPOWERBI_EINKAUF_MPC_EXT DEFINE` |
| 3 | `LIMU METH ZCL_ZPOWERBI_EINKAUF_DPC_EXT /IWBEP/IF_MGW_APPL_SRV_RUNTIME~GET_ENTITYSET` |

`E071K` leer. `DWINACTIV` (KOI) danach nur die vier alten Reports, keine eigenen inaktiven Objekte.

| Objekt | Aenderung | Ruecklesen |
| --- | --- | --- |
| `ZSTR_SHOP_KDTERM` | Felder 24 `KUNNR` (KUNNR) und 25 `NAME1` (NAME1_GP) am Ende; `ZSTR_SHOP_KDTERM_felder_2026-12-02.txt` | `DD03L` 25 Felder, Positionen 1 bis 23 unveraendert, 24 KUNNR CHAR 10, 25 NAME1 CHAR 35, alle A; `DD02L` INTTAB A 14:53:48 |
| `MPC_EXT->DEFINE` (`CM001`) | Eigenschaften `Kunnr` (Edm.String 10) und `Name1` (Edm.String 35) nach `Dnrel`, vor `bind_structure` | `abap-read` 3'460 Zeilen = `MPC_EXT_DEFINE_2026-12-02_kunde_neu.abap` (`diff` 0); gegen `_vorher` (3'447) 13 Zugaenge, 0 Abgaenge |
| `DPC_EXT->GET_ENTITYSET` (`CM01W`) | Zweig `ShopKdTerminSet`: TYPES `ty_kt_kd`, DATA `lt_kt_kd`/`ls_kt_kd`, ein gesammelter SELECT VBAK LEFT OUTER JOIN KNA1 (FOR ALL ENTRIES ueber `lt_kt_pos`), READ in der KD-Zeile | `abap-read` 3'475 Zeilen = `DPC_EXT_GET_ENTITYSET_2026-12-02_kunde_neu.abap` (`diff` 0); gegen `_vorher` (3'456) 19 Zugaenge in 4 Bloecken (`1043a`, `1070a`, `1151a`, `1167a`), 0 Abgaenge |

Schritt 0 vor dem Schreiben: `E071` auf `ZCL_ZPOWERBI_EINKAUF_%` und `ZSTR_SHOP%` (534 Zeilen) gegen alle offenen Auftraege
(`E070` D/L/O: 705, alle D) **0 Treffer**; `T76K912974`/`975` Status R (14:43). `abap-read` beider Methoden zeilengleich mit
`*_2026-12-02_verrechnung_neu.abap` (`diff` rc 0); diese Staende sind als `*_2026-12-02_kunde_vorher.abap` abgelegt.

Ablauf: eigene Sitzung `/app/con[0]/ses[2]` (`SapGuiT76Hilfe.vbs neu`, Index 1; vor jedem indexbasierten Skript mit `info`
geprueft; Ingos `ses[0]` SE10 nicht angefasst). SE11 `SapGuiSe11Aendern.vbs` (kein Dialog bei F6), `SapGuiStrukturFelder.vbs` mit
Startzeile 23 (vorher waren nur die Zeilen 0 bis 17 sichtbar und gelesen; nach dem Eintrag Zeile 22 DNREL, 23 KUNNR, 24 NAME1,
25 leer; dass Positionen 1 bis 23 unveraendert sind, belegt der `DD03L`-Ruecklesevergleich), Aktivieren „Objekt wurde gesichert und aktiviert“. Methoden mit
`SapGuiKlassenMethodeQuelltext.vbs`; Syntaxpruefung je „Es wurden keine Syntaxfehler gefunden“, Aktivieren vom Klassenbild je
„Objekt(e) wurde(n) aktiviert“, kein Fehlerdialog. Eigene Sitzung am Ende mit `zu` geschlossen.

## 3. Caches T76

14:56:48 `/IWBEP/CACHE_CLEANUP` (alle Modelle, „Bereinig. Modell-Cache erfolgr.abgschlssn“), 14:57:04 `/IWFND/CACHE_CLEANUP`
`ZPOWERBI_EINKAUF_MDL` („Modellcachebereinigung erfolgreich beendet“). Danach lieferte `ShopKdTerminSet` sofort die neuen
Eigenschaften; eine zweite Runde war nicht noetig (anders als bei neuen Sets, NOTES 11.2). `$metadata` 200, 394'498 Byte
(nach der Verrechnung 394'259; Rumpf im Gateway Client nicht lesbar).

## 4. Tests (Gateway Client, eigene Sitzung, Rumpf gelesen, `sap-language=DE`)

Vorher zweimal gelesen (v1 und v2 je Set bytegleich), nachher zweimal (n1 direkt nach Aktivierung und Cache-Runde, n2 in einer
zweiten eigenen Sitzung `/app/con[0]/ses[1]`, danach geschlossen; n1 und n2 je Set bytegleich).

| Aufruf | Vorher (v1/v2) | Nachher (n1/n2) |
| --- | --- | --- |
| `ShopVerrSet` `Sttrg eq '0'` | 200, 122 Zeilen, 85'095 Byte, 1,4/1,2 s | 200, Rumpf **bytegleich**, 2,0/1,2 s |
| `ShopMatBezugSet` 1100, 09. bis 14.03.2026 | 200, 1 Zeile, 442 Byte | bytegleich |
| `ShopAufSet` 1100, Datum 20261202, Typ VR, `$top=3` | 200, 3 Zeilen, 1'484 Byte | bytegleich |
| `ShopZd05Set` 1100, Dispo 003 | 200, 66 Zeilen, 33'449 Byte, 13,9/13,8 s | bytegleich, 21,0/17,7 s |
| `ShopKdTerminSet` 1100, 409313/000010 | 9 Zeilen (1 KD, 5 FA, 3 PA), 6'129 Byte, 0,9/0,6 s | 9 Zeilen, 6'346 Byte, 1,1/0,8 s |
| `ShopKdTerminSet` 1100, 411051 | 7 Zeilen | 7 Zeilen |
| `ShopKdTerminSet` 1100 ganzes Werk, `$skip=8896/8900/8901/8902` | 5 / 2 / 1 / 0 Zeilen (8'902 Zeilen), 0,7 bis 1,1 s | 5 / 2 / 1 / 0, 0,9 bis 1,3 s |

Laufzeiten: Der Zweig `ShopZd05Set` ist nicht geaendert (alle 19 Zugaenge liegen im Zweig `ShopKdTerminSet`, alte Zeilen 986 bis
1273, der vor `ShopZd05Set` mit `RETURN` endet); die Streuung 13,8 bis 21,0 s ist deshalb Systemlast in T76, nicht die Aenderung
(Vermutung zur Ursache, nicht gemessen). Der Werksmodus von `ShopKdTerminSet` hat einen SELECT mehr ueber alle Positionen; gemessen
0,9 bis 1,3 s je Aufruf statt 0,7 bis 1,1 s.

Bei allen `ShopKdTerminSet`-Antworten (24 Zeilen in fuenf Aufrufen) ist der Rumpf nach Entfernen von `Kunnr` und `Name1` je Zeile
gleich dem Vorher-Stand; jede Zeile hat beide Eigenschaften, `FA`/`PA`-Zeilen mit `""`, jede `KD`-Zeile mit Wert.

**Zweiter Weg:** `table-read VBAK` (VBELN, KUNNR) und `KNA1` (KUNNR, NAME1) fuer 409313, 411051, 411409, 411412, 411413, 411414:
alle **9 KD-Zeilen** in `Kunnr` (ohne fuehrende Nullen) und `Name1` gleich, 0 Abweichungen.

**Beispiel 409313/10** (419371 aus dem Briefing gibt es in T76 nicht, `VBAK` leer): VBAK 0000409313 KUNNR **0000025762**,
KNA1 0000025762 NAME1 **„Hanning & Kahl“**. Set-Zeile KD: `"Vbeln":"409313","Posnr":"000010","Matnr":"55441","Kwmeng":300,
"Kunnr":"25762","Name1":"Hanning & Kahl"`; die 5 FA- und 3 PA-Zeilen derselben Position `"Kunnr":"","Name1":""`.

**Nicht mit Daten getestet:** Kunde ohne KNA1-Satz (LEFT OUTER JOIN: dann `Kunnr` gefuellt, `Name1` leer); KD-Zeilen des ganzen
Werks ausserhalb der gelesenen Fenster (`$skip` 8896 bis 8902) nur ueber die Zeilenzahl 8'902 belegt.

Ausgabeform: `Kunnr` kommt wegen `iv_bind_conversions = abap_true` (ALPHA) **ohne fuehrende Nullen** („25762“, wie `Kunag` in
`ShopVerrSet`), `Name1` ungekuerzt bis 35 Zeichen (gemessen 14 bis 35).

ST22 „Heute“ (alle Mandanten) nach den Tests: nur die drei bekannten `RFC_NO_AUTHORITY` eines anderen Benutzers (11:53, 13:51,
13:52), keiner aus den Tests.

## 5. Schnittstelle fuer die Board-Seite

`ShopKdTerminSet` hat zwei Eigenschaften mehr: `Kunnr` (Edm.String 10, Auftraggeber ohne fuehrende Nullen) und `Name1`
(Edm.String 35, Name 1 aus KNA1). Gefuellt nur bei `Typ` = "KD", sonst `""`. Kein neuer Filter, Aufrufe unveraendert.

## 6. Rueckbau

Auftrag nicht freigeben und im selben Auftrag die Methoden mit `*_2026-12-02_kunde_vorher.abap` zurueckschreiben (SE24,
`SapGuiKlassenMethodeQuelltext.vbs`), aktivieren, `abap-read` mit `diff` 0; danach in SE11 die Felder 24/25 von
`ZSTR_SHOP_KDTERM` loeschen und aktivieren (erst nach dem MPC-Rueckbau, sonst findet `bind_structure` `KUNNR`/`NAME1` nicht),
Feldliste wieder wie `ZSTR_SHOP_KDTERM_felder.txt`; Caches T76 wie Abschnitt 3.

## 7. Offen, was Ingo tun muss

1. `T76K912978` freigeben und nach P76 importieren. Danach in P76 `/IWBEP/CACHE_CLEANUP`, dann `/IWFND/CACHE_CLEANUP`
   (`ZPOWERBI_EINKAUF_MDL`); fehlen `Kunnr`/`Name1` danach, die ganze Runde wiederholen.
2. Abnahme P76: `ShopKdTerminSet?$filter=Werks eq '1100' and Vbeln eq '419371' and Posnr eq '000010'&$format=json&sap-language=DE`,
   KD-Zeile `Kunnr`/`Name1` gegen VA03 (Auftraggeber) pruefen; Board-Rueckstandsliste zeigt den Namen.
3. Bestaetigen: `Kunnr` ist der Auftraggeber aus VBAK (nicht der Warenempfaenger aus VBPA); so stand es im Briefing.

## 8. Fallen dieses Laufs (Kandidaten fuer `docs/rag/LEARNINGS.md`)

- `RunSapProbe.ps1 … --format csv` schreibt vor die Kopfzeile „Passwort aus der lokalen Ablage verwendet.“ und am Ende
  „Exitcode: 0“; `Import-Csv` nahm die erste Zeile als Kopf, die Sperrpruefung meldete deshalb zuerst „0 offene Auftraege“.
  Vor dem Einlesen beide Zeilen entfernen und die Zeilenzahl plausibel pruefen.
- `table-read` ohne `--rowcount` lieferte bei `E071 … LIKE 'T76K91297%'` nur 10 Zeilen, die eigene Aufgabe fehlte; die gezielte
  Abfrage nach `TRKORR` fand sie. Ursache belegt: `--rowcount` hat den Vorgabewert 10 (`.tmp_sap_probe/Program.cs` Zeile 1367,
  „Max rows. Default: 10.“); die Druckgrenze 100 aus SAP-Arbeitsweise Abschnitt 3 gilt erst bei groesserem `--rowcount`.
  Bei Pruefabfragen immer `--rowcount` setzen.
- Neue Eigenschaften an einem **bestehenden** Set waren nach einer Cache-Runde sofort da; das 404-Muster gilt fuer neue Sets.
