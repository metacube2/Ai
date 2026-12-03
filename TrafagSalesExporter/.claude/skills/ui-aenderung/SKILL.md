---
name: ui-aenderung
description: Verwenden bei jeder Änderung an Razor-Seiten, Oberflächentexten (T-Texten), Menüeinträgen, Datumsfeldern, SVG-Grafiken oder CSS des BI-Dashboards und wenn ein Anzeigefehler gemeldet wird. Kurze Prüfliste gegen die wiederkehrenden Build-, Übersetzungs- und Anzeigefehler.
---

# Oberflächenänderung: Prüfliste

Koordination, Tests und Abschluss regeln `CLAUDE.md` und `persona.md`. Was sich testen lässt, steht in der Testsuite; diese
Liste nennt nur die Handgriffe davor und danach.

## Vor dem Bauen

- **Gemeldeter Anzeigefehler ist ein Muster.** Zuerst per Suche klären, wie viele Stellen dasselbe Muster verwenden, und alle
  beheben, nicht nur die gemeldete.
- **Neuer Reiter oder Menüpunkt:** sichtbar erst nach Freigabe durch die Fachabteilung, bis dahin hinter Login (LEARNINGS
  06.10.2026).

## Beim Schreiben

- **Jeder neue `T("de", "en")`-Text sofort übersetzen**, vor dem ersten Testlauf: in die passende Datei
  `Services/*UiTextGeneratedTranslations.cs` (allgemein, Einkauf, Logistik oder Supply Chain; Sprachen es, it, hi, sq, tr,
  tlh) **und** in `Services/UiTextBerneseTranslations.cs`. Fünfmal vergessen (LEARNINGS 01.10., 16.10., 22.10., 28.10.,
  24.11.2026).
- **Vor einem neuen Schlüssel** ohne Gross- und Kleinschreibung nach dem deutschen Text suchen (`grep -i`); die Kataloge
  vergleichen ohne Gross/Klein, ein Doppel bliebe wirkungslos (LEARNINGS 10.11.2026).
- **Texte in ganzen, natürlichen Sätzen**, keine Stichwortverkürzungen, nie interne Enum-Werte in deutschem Text; einmal laut
  lesen (LEARNINGS 09.10.2026).
- **In `.razor` keine zwei Zeichenketten mit Komma nebeneinander**, die keine Anzeigetexte sind (etwa `AddAttribute(seq++,
  "class", "x")` oder `new("a", "B")`); der Übersetzungstest hält sie für ein Textpaar. Als Konstante auslagern (LEARNINGS
  01.10., 09.10.2026).
- **SVG-`<text>` in jedem Codeblock (`@for`, `@foreach`, `@if`) in ein `<g>` packen**, sonst RZ1023 (LEARNINGS 02.10., 09.10.,
  29.10.2026).
- **Datumsfelder (`MudDatePicker`):** Breite über einen umgebenden Container setzen, nie über `Style`; Eingabefelder mit
  `Editable`, `DateFormat` und Kultur de-CH. Test `DatePickerMarkupTests` (LEARNINGS 25.11.2026).
- **Menü-Icons** nur mit Namen aus `Services/NavigationIconResolver.cs` oder dort ergänzen; sonst erscheint ein grauer Punkt.
  Test `SeedDefaults_JedesMenueIcon_Ist_Aufgeloest` (LEARNINGS 06.10., 22.10.2026).
- **Eigene statische Dateien** (JavaScript, CSS) mit `Cache-Control: no-cache` oder Versionsangabe ausliefern, sonst sieht der
  Browser nach dem Deploy den alten Stand (LEARNINGS 08.10.2026).

## Vor dem Commit

- Ganze Suite grün, Ausgabe gelesen; der Deploy startet erst danach, nie im selben Schritt (LEARNINGS 16.10.2026).
- Nur eigene Dateien stagen, `git show --stat HEAD` prüfen.

## Nach dem Deploy: ansehen

Eine Oberfläche ist erst fertig, wenn sie angemeldet im Browser angesehen wurde; ein Element kann im DOM stehen und trotzdem
unsichtbar sein. Belegt wird am Produktivstand, nicht an einer lokal gestarteten App (`router.md` Vorrangregel 8).

- Adresse immer mit dem Pfad `/BiDashboard/<seite>`; ohne ihn hängt die Seite bei „Loading …“ (LEARNINGS 03.11., 17.11.,
  19.11., 24.11.2026).
- Im Arbeits-Chrome einen **neuen** Tab öffnen, nie einen vorhandenen Tab benutzen (LEARNINGS 26.11.2026). Zeigen interne
  Seiten nur Fehler, zuerst den verbundenen Browser prüfen (LEARNINGS 09.11.2026).
- Anmeldeseiten und Kontoauswahl nie bedienen; bei einer Anmeldung sofort abbrechen und melden (LEARNINGS 12.11.2026).
- Bei Stiländerungen frisch laden, damit kein Cache den alten Stand zeigt.
