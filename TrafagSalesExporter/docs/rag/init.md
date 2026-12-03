# RAG-Einstieg: Ladereihenfolge und Abschlussregel

Stand: 2026-12-03 14:08 (Absatz Skills und Werkzeug Tools/Ablauf); davor 2026-11-26 (Qdrant-Absatz: Autostart bei Anmeldung; davor Qdrant-Absatz: Suchseite im Browser `Tools/Qdrant/Start-Suche.ps1`); davor 2026-11-12 (Doku-Pruefung: Kopfstand nachgefuehrt, Schritt 1a Koordinationsdatei in die Ladereihenfolge aufgenommen); davor 2026-11-10 (Abschlussregel Punkt 6: Reindex mit `-WennVeraltet`, `1161767`); davor 2026-10-29 (Abschlussregel um LEARNINGS und Kurzauskunft ergaenzt wie `CLAUDE.md` 3 und 3a); davor 2026-10-22 (Archiv `docs/archiv/`, Umfang von `lastchange.md`; davor 2026-10-01 Verweis auf `LEARNINGS.md`)

## Ladereihenfolge fuer eine neue Sitzung

1. `router.md` (Repo-Wurzel) — Themenaeste und Vorrangregeln, immer zuerst, und gleich danach
   **`docs/rag/LEARNINGS.md`** — die gemachten Fehler mit der Regel daraus (seit 2026-10-01)

   1a. Vor jeder Aenderung, jedem Test, Build und Deploy: `docs/AGENT_COORDINATION.md` lesen und den
   eigenen Bereich eintragen (`CLAUDE.md` Abschnitt 2, `router.md` Regel 6); eine reine Kurzauskunft
   braucht das nicht (`CLAUDE.md` 3a). *(Eingefuegt 2026-11-12: Der Schritt stand bisher nur unten als
   Abschlusspunkt 5.)*
2. Der passende Unterrouter unter `docs/router/`, von dort die Detaildatei oder die
   RAG-Kurzdatei aus `docs/rag/` (etwa `FINANCE.md`, `PURCHASING.md`, `PROJECT.md`,
   `MANUAL_IMPORT.md`, `DEPLOYMENT.md`). Das ist derselbe Ladeweg wie in `router.md`
   und `CLAUDE.md` (angeglichen am 2026-09-29).
3. `lastchange.md` (Repo-Wurzel) nur bei Bedarf: Aenderungsstand mit dem juengsten Abschnitt
   oben; seit dem 2026-10-22 nur noch die Abschnitte seit Oktober 2026 (damals rund 560 Zeilen, am 2026-10-29 rund 730), aeltere
   verbatim in `docs/archiv/`
4. `persona.md` (Repo-Wurzel) — Arbeitsregeln und fachliche Grenzen, sobald fachliche
   Verantwortung im Spiel ist
5. **Sobald SAP im Spiel ist: `saptasks/SAP_ARBEITSWEISE_UND_WERKZEUGE.md`, vor der
   ersten Aktion.** Dort steht, dass ein Agent SAP vollstaendig fernsteuern kann —
   Quelltext lesen und schreiben, Klassen aktivieren, DDIC-Objekte anlegen, Reports
   ausfuehren, OData ohne Anmeldung pruefen — und welche Fallen dabei Stunden kosten.
   Ohne diese Datei beginnt jede SAP-Aufgabe wieder mit der Frage, ob das ueberhaupt
   geht. Am 2026-09-10 hat allein `Sessions=0` zwei Stunden gekostet, weil die Ursache
   am Server lag und nicht am Arbeitsplatz.

Aelteres liegt im Archiv (`docs/archiv/`, davor nur noch in Git, siehe `docs/archiv/README.md`) und
wird nicht standardmaessig geladen.
Den vollstaendigen Bestand listet `baum.md`; das ist ein Pruefindex, keine Lesereihenfolge.

Ist unklar, in welcher Datei eine Aussage steht, gibt es zusaetzlich das MCP-Werkzeug
`qdrant-find`: eine semantische Suche ueber alle Markdown-Dateien, eingerichtet in
`Tools/Qdrant/`. Sie ersetzt die Ladereihenfolge nicht, sondern findet den Einstiegspunkt,
und ihre Treffer sind Hinweise, keine Belege — die genannte Datei danach vollstaendig
lesen. Antwortet sie nicht, laeuft Qdrant nicht (`Tools/Qdrant/Start-Suche.ps1`; seit 2026-11-26 startet eine
geplante Aufgabe es bei der Anmeldung, README 3).
Im Browser sucht man dieselbe Sammlung seit 2026-11-26 ueber `Tools/Qdrant/Start-Suche.ps1`
(Adresse <http://127.0.0.1:6340/>, Beschreibung in `Tools/Qdrant/README.md` Abschnitt 8).

## Skills und Werkzeug `Tools/Ablauf` (seit 2026-12-03)

Wiederkehrende Ablaeufe stehen als Skills unter `.claude/skills/` und werden bei Bedarf geladen (Liste im Skill-Verzeichnis der
Sitzung): `koordination`, `aufgabe-abschliessen`, `wochen-todo`, `arbeitszweig-worktree`, `ui-aenderung`, `paket-pruefen`,
`sap-gui-sitzung`, `sap-lesen`, `sap-transportauftrag`, `gateway-set-aendern`, `sap-plan-zwei-phasen`. Dazu private Skills des
Benutzers (Deploy, Produktivpruefung, P76, Transport nach P76, Berechtigungsfall, Mailentwurf, Ampel), die nicht im Repository liegen.
**Skills beschreiben das Wie; die Pflichten und Grenzen in `CLAUDE.md`, `router.md` und den Agentendefinitionen gelten unveraendert.**
Uhrzeiten in Koordination, Kopfstand, `lastchange.md` und Wochen_Todo setzt `dotnet run --project Tools/Ablauf -- …` aus der Uhr
(`Tools/Ablauf/README.md`); nie von Hand tippen. Herkunft: Katalog vom 03.12.2026, Wochen_Todo 183.

## Abschlussregel: committen und Doku nachfuehren

**Jede abgeschlossene Aufgabe endet mit einem Commit und nachgefuehrter Dokumentation.**
Nicht erst beim Deploy, nicht erst auf Nachfrage. Die verbindliche Fassung mit Begruendung
steht in `CLAUDE.md` Abschnitt 3; hier die Kurzform:

1. Committen — Code und Tests als Funktionscommit, Doku dazu oder als eigener Commit.
2. Doku vollstaendig nachfuehren. Ein angehaengter Nachtrag genuegt NICHT, solange Titel,
   Kopfstand oder fruehere Abschnitte derselben Datei etwas anderes behaupten. Ueberholte
   Aussagen als ueberholt markieren, die datierte Historie nicht umschreiben.
3. Statusquelle mitnehmen: `docs/Issue_Log_Konsolidiert_2026-08-12.tsv` und, wo betroffen,
   `projektmanagement/Wochen_Todo.tsv` samt neu erzeugter `.xlsx`.
4. **Diese Kurzdateien hier selbst pruefen.** Sie werden zu Sitzungsbeginn geladen; eine
   veraltete Aussage wirkt hier staerker als in einer Detaildatei, weil sie die naechste
   Sitzung falsch startet.
5. `docs/AGENT_COORDINATION.md` abschliessen und die Reservierung freigeben.
6. Wurde Dokumentation geaendert: `Tools/Qdrant/Reindex-Docs.ps1 -WennVeraltet` ausfuehren (prueft und baut nur
   bei Bedarf neu; `-NurPruefen` meldet nur, Exitcode 3 = veraltet; seit 2026-11-10 auch mit umgeleiteter Ausgabe). Der
   Suchindex wird nicht automatisch nachgefuehrt und widerspricht sonst still den
   Dateien, die er abbildet — dieselbe Falle wie Punkt 4, nur eine Ebene tiefer.
7. Ist ein Fehler passiert oder wiederholt worden: eine Zeile in `docs/rag/LEARNINGS.md`, im
   selben Commit wie die Korrektur (`CLAUDE.md` 3 Punkt 6).

**Ausnahme Kurzauskunft:** Eine reine Frage, bei der sich im Repository und im Produktivsystem
nichts aendert, ist mit der Antwort im Chat erledigt, ohne Commit, Doku und Koordinationseintrag.
Sobald doch etwas geaendert wird, gilt die Regel oben vollstaendig. Abgrenzung: `CLAUDE.md` 3a.
