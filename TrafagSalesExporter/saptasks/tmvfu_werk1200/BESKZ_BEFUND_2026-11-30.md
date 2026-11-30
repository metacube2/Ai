# Beschaffungsart X beim Erweitern auf Werk 1200 (Anfrage Fabio, Mail 30.11.2026)

Stand: 2026-11-30 nachmittags. Agent sap-t76, **nur gelesen** in T76/100 (RFC `RunSapProbe.ps1` mit DPAPI-Ablage, GUI in eigener
Sitzung `/app/con[0]/ses[1]`, am Ende mit `zu` geschlossen). Nichts gesichert, kein Auftrag, kein Customizing geaendert, P76 nicht
angefasst. Abweichung von „nur anzeigen“: In MM01 standen in Dispo 1 einige Werte nur im Bild (DISGR, DISPO, DISMM,
Losgroesse), damit die Bilder Dispo 2 und 3 erreichbar waren; danach `/n`, kein Satz entstand (Abschnitt 4). Vorgeschichte: `NOTES.md` Abschnitte 2, 3, 7 (TMVFU 1200 in T76/100 seit 27.11. auf 02, TMW00 FERT/HAWA 1200 = 0002,
Auftrag `T76K912962`). Rohdaten und Quelltexte: Scratchpad der Sitzung, Ordner `beskz1200\` (nicht im Repo).

## 1. Fabios Fall

Beim Erweitern auf 1200 steht in Dispo 2 die Beschaffungsart X statt F, auch mit Vorlagematerial. P76: Material 67718,
Vorlage 65329 (laut Fabio in 1200 BESKZ F, MTVFP 02); beide Werte kamen nicht an. Frage: woher kommt X, geht ein fester Vorschlag F
fuer Werk 1200 per Customizing oder nur je Materialart?

## 2. Woher das X kommt (belegt)

**Der Vorschlag kommt aus der Materialart, nicht aus dem Werk.** Tabelle T134 („Materialarten“), Felder `BSEXT` („Externe
Bestellungen erlaubt“) und `BSINT` („Interne Bestellungen erlaubt“), Domaenenwerte (DD07T): 0 = nicht erlaubt, 1 = erlaubt mit
Warnung, 2 = erlaubt. Pflege in OMS2.

| MTART | BSEXT | BSINT | Vorschlag BESKZ |
|---|---|---|---|
| FERT | 1 | 2 | X |
| HALB | 1 | 2 | X |
| HAWA | 2 | 2 | X |
| LEER | 2 | 1 | X |
| VERP | 2 | 1 | X |
| NGRP | 0 | 0 | leer |

Rechenregel im Standard, `LMG02F00` FORM `beskz_vorschlagen` (Zeilen 17–33; gleich `MM03MI00_BESKZ_VORSCHLAGEN` 17–29), Konstanten
aus `MMMGXV12` (`BESCH_N` 0, `BESCH_W` 1, `BESCH_J` 2):
- BSEXT 0 und BSINT 1/2 -> E
- BSINT 0 und BSEXT 1/2 -> F
- beide 1/2 -> X

Aufrufkette: `READ_MATERIALTYPE` (`LMG02U02`:171 `PERFORM beskz_vorschlagen`) liefert `mtart_beskz` nach `RMMG2-BESKZ`
(`LMGMMI0X`:63); `MMMGXRBD`:80 bzw. `MMMGXRBU`:64 reichen ihn an `MARC_D_ADD_REFERENCE_BEFORE` weiter; dort `LMG10U38`:507–529
„Beschaffungskennzeichen aus der Materialart übernehmen“: `IF WMARC-BESKZ IS INITIAL ... WMARC-BESKZ = MTART_BESKZ`. Es gibt in
diesem Pfad kein Werk; die Werksparameter fuer die Stammdatenpflege (T130W) haben fuer 1100 und 1200 dieselbe Feldreferenz `0001`.

## 3. Warum die Vorlage nicht ankam: Regel im Standard (belegt)

**Vorschlagswerte ueberschreiben die Vorlage nicht, die Vorlage geht vor.**
- MM01 PBO im Bildprogramm `SAPLMGD1` (die Dispo-Bilder im Test waren `SAPLMGD1`; Includes laut D010INC):
  - Modul `ZUSREF_VORSCHLAGEN_B` (`LMGD1O17`:14, Kommentar „Vorlagenhandling VOR dem Modul REFDATEN_VORSCHLAGEN“) setzt die
    Vorschlaege aus Materialart (BESKZ, `LMG10U38`:508) und TMVFU (MTVFP, `LMG10U24`:27 `IF WMARC-MTVFP IS INITIAL`) nur in leere
    Felder.
  - Danach kopiert Modul `REFDATEN_VORSCHLAGEN` (`LMGD1O1A`:42, Aufruf `MATERIAL_REFERENCE_GEN` Zeile 54, Quelltext `LMREFU01`) die
    Vorlage.
  - Zuletzt laeuft Modul `ZUSREF_VORSCHLAGEN_A` (`LMGD1O16`:14, „NACH dem Modul REFDATEN_VORSCHLAGEN“).
  - Dieselbe Folge steht im Schwesterprogramm `SAPLMGD2` (`LMGD2OXX`:1114 und 1416).
- `LMREFU01`:229–240, Kommentar und Code: „Das Beschaffungskennzeichen wird aus dem Vorlagematerial vorgeschlagen, wenn es bei der
  Materialart auf 'X' sitzt (**nur bei gleicher Materialart des Vorlagematerials**) und beim Vorlagematerial NE Space“:
  `IF fauswtab-fname = marc_beskz AND wmarc-beskz = beskzx AND rmara-mtart = wt134-mtart AND rmarc-beskz NE space` ->
  `wmarc-beskz = rmarc-beskz`.
- `LMREFU01`:256–271: Weicht die Vorlage bei DISGR bzw. MTVFP vom Vorschlag ab und ist die Sicht D bzw. V im Werk noch nicht
  angelegt, wird der Vorschlag geloescht; danach `LMREFU01`:428–466 `IF <f2> IS INITIAL ... MOVE <f1> TO <f2>`, also Vorlagewert.
- T130F (Feldeigenschaften, T76/100) fuer alle gefragten Felder `KZREF` = X („Feldinhalt von der Vorlage vorschlagen“),
  `REFTY` 1 („Vorschlag für alle Materialtypen“; QMATV 2): MARC-BESKZ (FGRUP 055, PSTAT D), MTVFP (092, VD), DISGR (239, D),
  EKGRP (052, ED), SSQSS (099, Q), PLIFZ (052, D), SOBSL (051, D). `KZCPY` ist laut DD04T „nur Retail“ und spielt hier keine Rolle.
- Feldauswahl: `CHECK fauswtab-kzinp EQ 1` (`LMREFU01`:154) kopiert nur eingabebereite Felder. In T76/100 sperrt sie die Uebernahme
  nicht, **belegt nur durch Test A** (Abschnitt 4: FERT, Felder BESKZ, MTVFP, DISGR). T130A (`FAUSW`, 128 Zeichen) zeigt an den
  Stellen 052, 055, 092 und 099 nur `.` oder `+`. Dass die Stelle der Feldgruppe entspricht, ist **nicht belegt**; Gruppe 239
  passt nicht in 128 Zeichen. Deshalb taugt T130A hier nicht als Beleg.

**Bedingungen, unter denen die Vorlage nicht greift** (aus dem Code, jede mit Zeile):
1. **Kein Vorlagewerk** im Dialog „Organisationsebenen“ (`RMMG1_REF-WERKS`): dann gibt es keine Werksdaten der Vorlage. Im Test
   (Abschnitt 4, Lauf B) **belegt**. Fuer den Benutzer KOI in T76 war das Feld leer. Der Dialog hat „Als Voreinstellung sichern“
   und „Organisationsebenen/Profile nur auf Anforderung“. Mit einer gesicherten Voreinstellung kann er ganz ausbleiben, und das
   Vorlagewerk bleibt dann leer, ohne dass man es sieht (**Vermutung**).
2. **Andere Materialart** als die Vorlage: Nur BESKZ bleibt X (`LMREFU01`:238 `rmara-mtart = wt134-mtart`), MTVFP und DISGR kaemen
   trotzdem. Das ist **nur im Code gelesen, nicht getestet**.
3. **Sicht schon vorhanden:** Das Werkssegment wurde frueher ohne Vorlagewerk angelegt, z. B. erst Vertrieb oder Einkauf, Dispo
   spaeter. `LMREFU01`:182 kopiert ein Feld nur, wenn keiner seiner Status schon im Werk existiert. MTVFP gehoert zu V und D, also
   bleibt der Wert aus dem ersten Anlegen (TMVFU), und die Vorlage aendert ihn nicht mehr. BESKZ gehoert nur zu D. Das ist **nur im
   Code gelesen, nicht getestet**.

## 4. Test MM01 in T76/100, ohne Sichern (30.11., eigene Sitzung)

Zielmaterial `000000000000063726` (FERT, nur in 1100: BESKZ E, MTVFP 02, DISGR 0021). Vorlage `000000000000053531` (FERT) Werk 1100:
BESKZ E, MTVFP KP, DISGR 0022. Die Vorlage unterscheidet sich vom Vorschlag fuer 1200 (X, TMVFU 02, TMW00 0002). Sichten Dispo 1
bis 4, Werk 1200. Werte im Bild abgelesen, auf dem das Feld steht. Danach `/n` ohne Sicherungsabfrage.

| Lauf | Vorlagewerk | Dispo 1 DISGR | Dispo 2 BESKZ | Dispo 3 MTVFP |
|---|---|---|---|---|
| A | 1100 | **0022** (Vorlage) | **E** (Vorlage) | **KP** (Vorlage) |
| B | leer | 0002 (TMW00) | **X** (Materialart) | 02 (TMVFU) |

- Lauf A: Dispogruppe 0022 und Disponent EK7 gibt es in 1200 nicht (Fehlermeldungen). Damit das Bild weitergeht, standen nur im
  Bild DISGR 0002 und DISPO 001. Lauf B: DISMM, DISPO und Losgroesse waren leer, also keine Werksdaten der Vorlage; nur im Bild PD,
  001, EX eingetragen.
- Nachher per RFC: MARC `63726` hat nur die Zeile 1100, kein Satz 1200. Eigene Sitzung geschlossen, danach wieder nur `ses[0]`.

**Ergebnis:**
- Mit Vorlage **und Vorlagewerk** kommen BESKZ, MTVFP und DISGR aus der Vorlage, nicht X, TMVFU oder TMW00.
- Ohne Vorlagewerk kommen trotz Vorlagematerial X, TMVFU und TMW00. Das passt zu Fabios Bild: In P76 gaebe es dann X und Z2 (P76
  TMVFU 1200 FERT = Z2, NOTES 7).
- EKGRP, SSQSS und PLIFZ zeigt der Test nicht: EKGRP und PLIFZ sind in der Vorlage leer bzw. 0, und die QM-Sicht war nicht
  gewaehlt. Fuer diese Felder tragen nur T130F (KZREF X) und der Code.
- Zum Vergleich der Test ohne Vorlage vom 27.11. (NOTES 7): X, 02, 0002.
- Das eigene 1100-Segment des Zielmaterials (E, 02, 0021) wird nicht genommen (Lauf B: X und 0002).

## 5. Fabios Fall 67718/65329 (nicht abschliessend)

- T76/100: `65329` existiert (MARA FERT, angelegt 24.02.2026). MARC 1100: BESKZ E, MTVFP 02, DISGR 0021, EKGRP leer, SSQSS Z001,
  PLIFZ 0. MARC 1200: BESKZ leer, MTVFP Z2, DISGR leer, EKGRP 120, SSQSS leer, PLIFZ 0, **PSTAT VBE** (ohne Dispo). In P76 hat
  65329/1200 laut Fabio F und 02. Dass die T76-Kopie vor Fabios Pflege entstand, ist **Vermutung**. **`67718` gibt es in T76/100
  nicht** (MARA, MARC).
- Nebenbefund zu Bedingung 3: Das Muster „V vor D, MTVFP aus TMVFU“ zeigt 65329/1200 in T76 selbst.
- Wahrscheinlichste Ursache, **Vermutung**: Vorlagewerk 1200 nicht eingetragen (Abschnitt 3 Punkt 1). Eingetragen haette es nach
  Test A F und 02 gebracht, wenn 67718 auch FERT ist und 1200 vorher nicht ohne Vorlage angelegt war.
- Fragen an Fabio:
  1. Musste er in Dispo 1 Dispomerkmal, Disponent und Losgroesse von Hand eintragen? Das ist das Bild ohne Vorlagewerk (Lauf B).
  2. Stand im Dialog „Organisationsebenen“ unter „Kopieren von“ das Werk 1200, oder kam der Dialog gar nicht (Voreinstellung)?
  3. Welche Materialart hat 67718?
  4. Wurde 67718/1200 in einem Schritt angelegt oder zuerst mit anderen Sichten (MARC-PSTAT in P76)?

## 6. Gibt es einen Vorschlag „F fest fuer Werk 1200“?

- **Kein Standardweg je Werk gefunden.** Der Vorschlagspfad (Abschnitt 2) kennt kein Werk; T130W unterscheidet 1100 und 1200 nicht.
- **Je Materialart (OMS2):** F nur mit BSINT 0. Das gilt mandantenweit in allen Werken. `MARC_BESKZ_MTART` (`LMG10U60`, aus
  `MARC_D_SPECIAL_CHECK` `LMG10U22`:42, Hinweis „note 2819343“) bricht dann jede andere Beschaffungsart als F mit E142 ab, also auch
  E in 1100. Fuer FERT/HALB nicht brauchbar.
- **Vorlagematerial mit Vorlagewerk:** funktioniert (Test A), bei BESKZ nur bei gleicher Materialart. Fabio hatte am 27.11. gesagt,
  dass die Vorlage reicht (NOTES 6).
- **Dispositionsprofil** (MMD1, im selben Dialog „Organisationsebenen“, Feld `RMMG1-DISPR`): MDIP („Dispositionsprofile
  (Feldinhalte)“) hat die Felder BESKZ, MTVFP, DISGR, EKGRP und SOBSL, Schluessel nur MANDT+DISPR, also kein Werk. Laut
  `LMG10U38`:107–160 setzt das Profil die Werte fest (`IT401A_REQ`) oder als Vorschlag (`IT401A_OPT`), bevor die Vorlage kommt.
  In T76/100 ist MDIP leer. Ob ein Profil eine Vorlage verdraengt, ist **nicht getestet**; das Profil muss der Anwender jedes Mal
  eintragen. **Vermutung:** taugt als „Werk-1200-Profil“, wenn ein Profil fuer AT angelegt wird.
- **BAdI `BADI_MATERIAL_REF`** (Schnittstelle `IF_EX_MATERIAL_REFERENCE`):
  - Keine Implementierung in T76/100 (SXC_EXIT leer).
  - **Aufrufstelle belegt:** `MMMGXRAD`:262–299 FORM `ref_user_exit_d` holt das BAdI per `cl_exithandler=>get_instance`.
    Aufgerufen wird die FORM aus Modul `ZUSREF_VORSCHLAGEN_A` (`LMGD1O16`:38), also nach der Vorlage, mit der Bedingung
    `t130m-aktyp EQ aktyph` (Zeile 20) und ohne Pruefung auf ein Vorlagematerial.
  - Dass MM01-Erweitern dabei als Aktivitaetstyp „Hinzufuegen“ laeuft, ist **Vermutung**. Die Transaktion ist MM01, Meldung „wird
    erweitert“, aktyp nicht gelesen.
  - Damit waere ein Vorschlag je Werk per Eigenentwicklung moeglich. Fabio will aber keine (NOTES 6).

## 7. Gelesen (T76/100, RFC)

Lesewege:
- DD03L, DD04T, DD07T, DD02T
- T134, T130F, T130W, T130A, MDIP
- MARA und MARC (65329, 67718, 53531, F89025, 63726)
- TFDIR, CROSS, WBCROSSGT, SXC_EXIT, SXC_ATTR, MODACT

Quelltexte:
- `LMG10U60`, `LMG10U22`, `LMG10U24`, `LMG10U38`, `LMG10U39`, `LMG10FSQ`, `LMG09U19`
- `LMG02F00`, `LMG02U02`, `LMG02TOP`, `MMMGXV12`
- `MM03MI00_BESKZ_VORSCHLAGEN`, `LMGMMF3W`, `LMGMMI0X`, `LMGD2OXX`
- `LMGD1O16`, `LMGD1O17`, `LMGD1O1A` (alle PBO-Includes `LMGD1O*` von `SAPLMGD1` durchsucht), `MMMGXRAD`
- `MMMGXRBD`, `MMMGXRBU`, `LMREFU01`
- D010INC (Zuordnung Include zu Programm)

Grenzen:
- Die Zeilenangaben gelten fuer die `abap-read`-Ausgabe im Scratchpad. Diese hat 6 Kopfzeilen (SapProbe), also Zeile im SAP-Editor
  = angegebene Zeile minus 6.
- T130F, T130A, T134 und MDIP sind mandantenabhaengiges Customizing und nur in 100 gelesen. Fuer P76 (gepflegt in 090) sind sie
  Hinweise.
- Die Quelltexte sind Standard und sollten in P76 gleich sein (nicht geprueft).
