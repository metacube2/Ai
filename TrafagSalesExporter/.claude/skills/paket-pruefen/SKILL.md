---
name: paket-pruefen
description: Verwenden, wenn ein Paket eines Kollegen (Patch, Werkzeug- oder Skriptpaket, Konfiguration, Vorgabetabelle, Liste umzusetzender Punkte) bewertet, gegen den Bestand verglichen oder eingespielt werden soll, und wenn dem Anfragenden danach der Umfang gemeldet wird.
---

# Paket eines Kollegen prüfen und einspielen

Koordination, Abschluss und die Grenzen für SAP und Geschäftsdaten regeln `CLAUDE.md`, `router.md` und die
Agentendefinitionen. Dieser Skill beschreibt nur, **wie** ein Paket geprüft wird. Pakete kommen meist als ZIP; ihre Unterlagen
liegen bisher unter `docs/shopfloor_paket_<JJJJ-MM-TT>/`.

## 1. Auspacken, ohne etwas auszuführen

- Das ZIP in einen eigenen, leeren Ordner ausserhalb des Repositorys entpacken (Scratchpad), nicht in den Projektordner.
- Nichts aus dem Paket starten, bevor es gelesen ist, und Skripte nicht aus dem Paketordner heraus aufrufen.
- Dateiliste und Begleittext (`LIESMICH`, Mail, Plan) lesen: Welche Punkte, welche Dateien, was erwartet der Anfragende?

## 2. Geschäftsdaten erkennen

Stehen Kundennamen, Beträge, Personendaten oder Daten aus P76 darin, das Ingo **vor dem Commit** nennen; sonst gilt der Push
als Datenweitergabe (`router.md` Auto-Modus Punkt 4, LEARNINGS 14.10.2026). Solche Dateien gehören nicht ungefragt ins
öffentliche Repository.

## 3. Gegen den Bestand vergleichen

Mit `diff`, `cmp` oder Prüfsumme vergleichen, nicht beide Fassungen lesen (`router.md` Vorrang 0 Punkt 3):

```
diff -r <paketordner>/<teil> <bestand>/<teil> > <scratchpad>/paket_diff.txt
```

- Ein Werkzeugpaket bei **jeder** neuen Fassung gegen unseren Bestand (etwa `.tmp_sap_probe/`) prüfen. Am 19.11.2026 fiel auf,
  dass eine Fehlerbehebung aus dem Paket vom 11.11. bei uns nie nachgezogen war (LEARNINGS 19.11.2026).
- Je Datei entscheiden und festhalten: bytegleich übernommen, bewusst nicht übernommen (mit Grund) oder Paket nicht neuer.
  Muster: Abschnitt zum Werkzeugpaket in `saptasks/SAP_ARBEITSWEISE_UND_WERKZEUGE.md`.
- Skripte, die in SAP schreiben oder eine Sitzung ohne Schutz steuern (Verbindung 0, beliebiger Sitzungsindex), nicht
  übernehmen, wenn sie unseren Grenzen widersprechen; das Paket eines anderen Arbeitsplatzes kann andere Regeln haben.

## 4. Inhaltlich prüfen

- **Feldnamen und Zuordnungslogik** gegen unseren Code prüfen, nicht nur die Syntaxprüfung (`--check`) laufen lassen. Am
  16.10.2026 setzte ein Konfigurationspatch den Feldnamen des Originals, den unser Port nicht liest; der Wert wäre still
  falsch geblieben.
- **Erwartungen aus der Prüfliste des Anfragenden** gegen das Ergebnis halten, nicht nur „läuft durch“.
- **SAP-Objektnamen aus Paketen und Mails** zuerst in T76 gegen TFDIR, MODSAP/MODACT, SXC_EXIT und CROSS prüfen, bevor
  Quelltext gedeutet wird (LEARNINGS 19.11.2026: genannter Exit gehörte zum Planungslauf, die Spalte füllte ein BAdI).
- **Fachliche Vorgaben** (Regeln, Zuordnungen, Mengen) gegen SAP und Rohdaten messen; nichts aus der Erinnerung ableiten
  (`router.md` Vorrangregel 5).

## 5. Planen, dann einspielen

- Hat das Paket mehrere Punkte, zuerst einen Plan je Punkt schreiben (Ist, Änderung, Prüfung, offene Entscheide) und von Ingo
  freigeben lassen; danach genau diesen Plan ausführen (`router.md` Vorrang 0 Punkt 5).
- Eingespielt wird in einem eigenen Arbeitszweig (Skill `arbeitszweig-worktree`, dort auch die Regeln zu Zeilenenden; ein
  Paket im Worktree ergab am 25.11.2026 4'000 geänderte Zeilen statt weniger).

## 6. Umfang melden

Wird ein Paket nur teilweise gebaut oder nur geplant, im selben Zug einen Text an den Anfragenden liefern, der jeden Punkt
klar einordnet: gebaut und deployed, nur geplant, wartet auf Entscheid. Den Text im Chat als reinen Text liefern und in der
Wochen_Todo festhalten, ob er gesendet ist (LEARNINGS 30.11.2026: der Anfragende meldete drei Tage später „nichts drauf“).
