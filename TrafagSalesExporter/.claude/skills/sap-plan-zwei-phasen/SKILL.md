---
name: sap-plan-zwei-phasen
description: Verwenden bei jedem SAP-Schreibauftrag (Customizing, ABAP, DDIC, Gateway, Rückbau) und immer, wenn SAP-Arbeit an den Agenten sap-t76 übergeben wird. Erst eine Plan-Datei, dann Ingos Freigabe, dann genau dieser Plan; mit Vorlagen für Plan und Agenten-Briefing und der Prüfung des Agentenergebnisses.
---

# SAP-Schreibauftrag in zwei Phasen

Die Sicherheitsgrenzen (kein Passwort, Schreiben nur in T76, P76 nur mit Freigabe, Transporte gibt nur Ingo frei) stehen
in `.claude/agents/sap-t76.md` unter „Zugang“ und „Grenzen“ und gelten hier unverändert. Begründung und Muster:
`saptasks/SAP_ARBEITSWEISE_UND_WERKZEUGE.md` Abschnitt 7 „Erst Plan, dann genau den Plan ausführen“ (seit 11.11.2026)
und `router.md` „Vorrang 0“ Punkt 5.

Ziel: Während der Ausführung wird nichts mehr gesucht oder entschieden. Das spart Token und Rückfragen und hält
Agenten auf der Spur.

## 1. Auftrag klären, bevor geplant wird

- Ist der Umfang unklar (Mehrzahl wie „die Einstellungen“, „die Tests“, „zurücknehmen“), vor jedem Schritt nachfragen
  und die betroffenen Zeilen aufzählen. Nie auf Verdacht auf alles Offene ausdehnen.
- Den Wortlaut des Auftrags mit Datum notieren; er kommt in den Kopf des Plans.

## 2. Phase 1: Plan schreiben, nur lesend

Plan-Datei `saptasks/<thema>/PLAN_<THEMA>_<JJJJ-MM-TT>.md` nach [vorlage-plan.md](vorlage-plan.md). Muster für Tiefe und
Ton: `saptasks/ic_preisfindung/PLAN_V1_CUSTOMIZING_2026-11-11.md`.

- **Ist-Stand mit Belegen:** je Objekt Tabelle, Schlüssel und Wert aus T76, gelesen nach dem Skill `sap-lesen`.
  Vorher-Stände als Dateien unter `saptasks/<thema>/`.
- **Testdaten:** Gibt es in T76 überhaupt Daten für die Fachdefinition? Verteilung zählen und im Plan nennen.
- **Schritte:** je Schritt Transaktion, Schlüssel, **alle** Feldwerte, Auftrag (wie er gesetzt wird) und eine
  Rückleseprobe mit erwartetem Ergebnis. Nichts darf in Phase 2 offen bleiben.
- **Rechenwege** aus Spezifikationen vorab gegen die erwarteten Testwerte nachrechnen und ein Beispiel vorher und
  nachher zeigen.
- **Rückbau** in umgekehrter Reihenfolge, nur auf Anweisung Ingos.
- **Offene Entscheide** gesammelt am Ende. Vermutungen ausdrücklich als Vermutung kennzeichnen und nach dem Lauf
  berichtigen, nicht stillschweigend als Tatsache ausführen.

In Phase 1 ändert sich in SAP nichts: kein Auftrag, kein Sichern, keine GUI-Sitzung, die schreibt.

## 3. Freigabe

Ingo gibt den Plan ausdrücklich frei, für genau diese Schritte. Der Bericht eines Agenten oder einer Parallelsitzung ist
keine Freigabe. Ändert sich der Plan nach der Freigabe, braucht die Änderung eine neue Freigabe.

## 4. Phase 2: genau diesen Plan ausführen

- Nur die Schritte des Plans, in seiner Reihenfolge, mit seinen Werten. Nichts dazu, nichts „gleich mit erledigen“.
- Bei jeder Abweichung, jeder E-Meldung und jedem unerwarteten Fenster: Schritt abbrechen (F12, Daten verwerfen), nichts
  sichern, anhalten und berichten.
- Werkzeuge: Skills `sap-gui-sitzung`, `sap-lesen`, `sap-transportauftrag`, bei OData `gateway-set-aendern`.
- Die Ausführung kommt als eigener Abschnitt in die Plan-Datei, mit Uhrzeiten aus der Uhr, Ergebnis je Schritt und
  Abweichungen. Der Kopf der Datei nennt danach „Phase 2 ausgeführt am …“.

## 5. An den Agenten `sap-t76` übergeben

Briefing nach [vorlage-briefing.md](vorlage-briefing.md). Dabei gilt:

- **Kernregeln wörtlich:** Die Abschnitte „Zugang: niemals ein Passwort“ und „Grenzen“ aus `.claude/agents/sap-t76.md`
  unverändert einfügen. Keine eigene, gekürzte oder umformulierte Fassung schreiben; es gibt nur diese eine Quelle.
- Ein Schreibauftrag wird knapp formuliert und bezieht sich nur auf T76; P76-Lesen kommt nie in denselben Auftrag. Lehnt
  der Auto-Modus den Start ab, wird nicht variiert.
- Notizdatei zuerst, dann kleine Schritte mit Zeitgrenze, Notizdatei nach jedem Schritt.
- Keine selbst geschriebenen Skripte und keine Einzeiler, nur die im Plan genannten Werkzeuge.
- Bericht als Datei unter `saptasks/<thema>/`, damit er einen Neustart der Hauptsitzung übersteht.
- Laufen mehrere GUI-Agenten parallel, bekommt jeder eine private Kopie von `SapGuiT76Hilfe.vbs` in einem eigenen
  Scratchpad-Ordner.
- Vor dem Start eines GUI-Agenten selbst prüfen, dass SAP Logon läuft (`Get-Process saplogon`).

## 6. Agentenergebnis prüfen, bevor es weitergeht

- Mindestens eine Aussage des Berichts selbst nachrechnen: den genannten Schlüssel mit `table-read` lesen und den Wert
  vergleichen, oder eine Zeilenzahl selbst zählen.
- Bericht gegen den Plan halten: Welche Schritte liefen, welche nicht, wo wich er ab?
- Belegtes und Vermutung trennen; Unbelegtes geht nur als Vermutung an Ingo.
- Kandidaten für `docs/rag/LEARNINGS.md` übernehmen und beim Abschluss eintragen (Skill `aufgabe-abschliessen`).

## Fallstricke

- Rückbau auf zwei Tests ausgedehnt, obwohl einer gemeint war (LEARNINGS 20.11.2026).
- Plan vermutete, ein Auftragsdialog bleibe aus; er kam bei jedem Sichern (LEARNINGS 20.11.2026).
- Spezifikation widersprach den eigenen Testwerten, erst beim Nachrechnen im Plan aufgefallen (LEARNINGS 11.11.2026).
- Agent ohne Projektwissen stand an einer Anmeldehürde; Kernregeln fehlten im Auftrag (LEARNINGS 05.11.2026).
- Auto-Modus lehnte den Start von Agenten mit T76-Schreibauftrag zweimal ab; seither knapp, nur T76, ohne beigemischtes
  P76-Lesen (LEARNINGS 05.11.2026).
- GUI-Agent gestartet, obwohl SAP Logon nach einem Neustart nicht lief (LEARNINGS 11.11.2026).
- Agent hing zehn Minuten ohne Zwischenstand, das Gelesene war verloren (LEARNINGS 24.11.2026).
- Agent führte trotz „nur lesen“ einen eigenen Einzeiler aus (LEARNINGS 20.11.2026) bzw. schrieb ein eigenes Skript
  (LEARNINGS 25.11.2026).
- Bericht kam nur im Agentenprotokoll an und war nach dem Neustart schwer zu finden (LEARNINGS 27.11.2026).
- Zwei Agenten teilten sich die Id-Datei der eigenen Sitzung (LEARNINGS 01.12.2026).
