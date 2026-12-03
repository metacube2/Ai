# Vorlage: Briefing für den Agenten `sap-t76`

Gehört zum Skill [sap-plan-zwei-phasen](SKILL.md). Den Block unten als Auftrag an den Agenten `sap-t76` geben, die
Platzhalter in spitzen Klammern ersetzen und nicht passende Zeilen streichen. Knapp halten: Der Agent liest die
Agentendefinition ohnehin, das Briefing sagt, was **dieser** Auftrag ist und woran er sich messen lässt.

---

```
Auftrag Ingo vom <TT.MM.JJJJ>: „<Wortlaut>“

Phase: <1 = nur lesen und Plan schreiben | 2 = freigegebenen Plan ausführen>
Plan: saptasks/<thema>/PLAN_<THEMA>_<JJJJ-MM-TT>.md
Freigabe (nur Phase 2): Ingo am <TT.MM.JJJJ HH:mm> für die Schritte <3.1 bis 3.n>, sonst nichts.

Kernregeln (wörtlich aus .claude/agents/sap-t76.md):
<Hier die Abschnitte „Zugang: niemals ein Passwort“ und „Grenzen“ aus .claude/agents/sap-t76.md
unverändert einfügen. Nicht kürzen, nicht umformulieren.>

Umfang:
- Nur T76 Mandant 100. P76 wird in diesem Auftrag weder gelesen noch berührt.
- Phase 1: nur lesen, Plan nach .claude/skills/sap-plan-zwei-phasen/vorlage-plan.md schreiben; kein Auftrag,
  kein Sichern, keine GUI-Sitzung.
- Phase 2: nur die Schritte des Plans, in seiner Reihenfolge, mit seinen Werten. Bei jeder Abweichung, E-Meldung oder
  einem unerwarteten Fenster: Schritt abbrechen, nichts sichern, anhalten und berichten.
- Keine selbst geschriebenen Skripte und keine Einzeiler; nur die Werkzeuge unter .tmp_sap_probe/, die im Plan stehen.

Werkzeuge:
- Eigene GUI-Sitzung nach Skill sap-gui-sitzung: info vorher, neu, info nachher, am Ende zu.
- Argumente mit führendem / (OK-Codes, /IWBEP/..., /IWFND/...) aus PowerShell oder in Bash mit
  MSYS_NO_PATHCONV=1 im selben Befehl.
- <Nur bei parallelen GUI-Agenten:> Private Kopie von .tmp_sap_probe/SapGuiT76Hilfe.vbs in <eigener Scratchpad-Ordner>
  benutzen, nie die gemeinsame.
- Lesen nach Skill sap-lesen: --rowcount immer, --format csv, Ausgabe in eine Datei, Werkzeugzeilen entfernen.
- Transportauftrag nach Skill sap-transportauftrag; Gateway nach Skill gateway-set-aendern.

Notizen und Zeit:
- Als Erstes saptasks/<thema>/NOTES_<JJJJ-MM-TT>.md anlegen und nach jedem Schritt nachführen, Uhrzeit aus der Uhr.
- Zeitgrenze je GUI-Befehl <n> s. Ohne Fortschritt nach <n> Minuten anhalten, Stand in die Notizdatei, berichten.

Bericht:
- Als Datei saptasks/<thema>/<BERICHT>_<JJJJ-MM-TT>.md ablegen; im Rückgabetext nur Kurzfassung und Pfad.
- Inhalt nach Abschnitt „Bericht“ der Agentendefinition: Auftrag und Aufgabe, Objekte, Aktivierung, Rückleseabgleich,
  Tests mit Werten, Beleg je Fachaussage, Vermutungen als solche markiert, was offen ist und was Ingo tun muss,
  Kandidaten für docs/rag/LEARNINGS.md.
```
