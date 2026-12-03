---
name: arbeitszweig-worktree
description: Verwenden, wenn für eine Code-Aufgabe im TrafagSalesExporter ein eigener Zweig oder Worktree angelegt wird, wenn darin gebaut oder getestet wird oder wenn ein Agent in einem Worktree arbeiten soll. Regelt Basis-Commit, Datenbank für den Build, Stagen und das Briefing für Worktree-Agenten.
---

# Arbeitszweig und Worktree

Koordination und Abschluss regeln `CLAUDE.md` Abschnitt 2 und 3, den Deploy Abschnitt 5. Dieser Skill beschreibt nur, **wie**
ein Arbeitszweig angelegt und benutzt wird. Den Worktree samt Zweig vorher im Koordinationseintrag nennen (Skill
`koordination`).

## 1. Basis wählen: der zuletzt deployte Commit

Basis ist der Produktivstand, nie der Arbeitszweig des Hauptordners. Der kann Commits enthalten, die nie deployt wurden
(LEARNINGS 17.11.2026).

1. Produktiven Commit ablesen: Zeile „Commit“ im jüngsten `.tmp_deploy_*.log` im Projektordner, gegengeprüft am Kurzstand
   oben in `docs/rag/DEPLOYMENT.md` und an `docs/AGENT_COORDINATION.md`.
2. Seit wann gibt es neue Merges oder Deploys anderer Sitzungen? `git log --all --oneline --since=<Datum>` überfliegen.
3. Belegen, dass die Basis den Produktivstand enthält: `git merge-base --is-ancestor <produktiv> <basis>` (Exitcode 0).

## 2. Anlegen

Die Git-Wurzel ist der Ordner über dem Projektordner. Ein Worktree enthält deshalb das ganze Repository; der Projektordner
darin heisst wieder `TrafagSalesExporter`.

```
git worktree add -b <thema>-<TTMM> <ordner> <basis-commit>
```

- Zweigname wie bisher: kurzes Thema plus Datum `TTMM`. Den Ordner ausserhalb des Repositorys anlegen, neben den vorhandenen
  Worktrees (`git worktree list` zeigt den üblichen Ablageort).
- **Sofort danach die Datenbank bereitstellen.** Das Projekt kopiert `trafag_exporter.db` beim Build; fehlt sie, bricht der
  Build mit MSB3030 ab (LEARNINGS 10.11., 20.11., 26.11.2026). Für den Build genügt eine leere Datei im Projektordner
  des Worktrees (`touch TrafagSalesExporter/trafag_exporter.db`, gitignoriert; so am 10.11. und 26.11.). Für die ganze
  Testsuite wurde am 20.11. die Datei aus dem Release-Worktree kopiert. Nie die Produktivdatenbank nehmen.

## 3. Arbeiten im Worktree

- Pfade in Git-Befehlen gelten relativ zum aktuellen Ordner. Ein leeres `git log -- <pfad>` nicht als „unverändert“ deuten,
  bevor es mit einer sicher geänderten Datei gegengeprüft ist (LEARNINGS 20.11.2026).
- Dateien mit CRLF nur mit dem Edit-Werkzeug ändern, nicht mit `sed -i`; nach jeder Änderung `git diff --stat` lesen
  (LEARNINGS 25.11., 01.12.2026: ein Zeilenwechsel ergab 4'000 Diff-Zeilen). Das Zeilenende einer Datei mit
  `git cat-file blob <rev>:<pfad>` bestimmen, nicht mit `git show`, das umwandelt.
- Tests im Projektordner des Worktrees, ganze Suite mit Protokoll, damit ein roter Test mit Namen festgehalten ist
  (LEARNINGS 17.11.2026):

  ```
  dotnet test TrafagSalesExporter.Tests --logger "trx;LogFileName=<thema>.trx"
  ```

- Nur eigene Dateien stagen (`git add <pfad>`), nie `-A`; `TestResults` vor dem Commit entfernen (LEARNINGS 23.11.2026).

## 4. Agenten in einem Worktree

Ein Agent mit `isolation: worktree` startet auf `main`, das hunderte Commits hinter dem Arbeitsstand liegt (LEARNINGS 05.11.
und 10.11.2026). Ins Briefing gehören deshalb wörtlich:

- vorher sehen, wo der Worktree steht: `git log -1 -- TrafagSalesExporter` und `git worktree list`;
- der Ziel-Commit und als erster Schritt `git reset --hard <commit>` im eigenen Zweig des Agenten;
- die Prüfung danach: `git rev-parse --short HEAD` muss den Ziel-Commit zeigen;
- die leere `trafag_exporter.db` im Projektordner vor dem ersten Build;
- nur eigene Dateien stagen; Koordination, Wochen_Todo und `lastchange.md` macht die Hauptsitzung; nicht deployen.

Der Agent nennt seine Basis im Bericht. Die Hauptsitzung prüft das Ergebnis, bevor es weitergeht.

## 5. Vor dem Deploy und danach

- Deployt wird nur aus dem Release-Worktree und nur mit dem Werkzeug (`CLAUDE.md` Abschnitt 5).
- Unmittelbar vorher den produktiven Commit neu ablesen. Hat eine andere Sitzung seit der eigenen Basis deployt, deren Commit
  in den eigenen Zweig mergen und mit `git merge-base --is-ancestor <produktiv> <deploy-commit>` belegen; sonst nimmt der
  Deploy ihren Stand zurück (LEARNINGS 17.11.2026).
- Nach dem Deploy die alte Basis und den alten Produktiv-Commit in der Doku suchen (Skill `aufgabe-abschliessen`, Schritt 8).
- Worktrees und Zweige nur nach Rückfrage bei Ingo entfernen (`git worktree remove <ordner>`); Aufräumen löscht.
