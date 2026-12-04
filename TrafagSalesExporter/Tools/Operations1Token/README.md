# Operations1-Token eintragen

Stand: 2026-12-04 (angelegt fuer Shopfloor Punkt 7b, offene Instandhaltungen aus Operations1)

Traegt den Token des API-Benutzers `API_User_Shopfloor` als `Shopfloor:Unterhalt:Operations1:Token` in
`\\trch-webapp-bidashboard.trafagch.local\BiDashboard$\appsettings.Production.json` ein. Der Token gehoert nur dorthin, nicht in
Code, Mail, Chat oder Repository.

## Bedienung

1. Firmennetz oder VPN verbinden.
2. `Token-eintragen.cmd` in diesem Ordner doppelklicken.
3. Token einfuegen (Rechtsklick oder Strg+V), Enter, zur Kontrolle ein zweites Mal einfuegen, Enter. Die Eingabe zeigt nur Sterne.

Das Werkzeug

- legt vorher `appsettings.Production.json.vor-token-<JJJJMMTT-HHMMSS>.bak` daneben an,
- aendert nur diesen einen Wert (fehlt der Abschnitt `Unterhalt`/`Operations1`, wird er angelegt; ein vorhandener Token wird ersetzt),
- prueft vor dem Schreiben, dass die Datei gueltiges JSON bleibt und sich ausser dem Token nichts aendert,
- zeigt am Ende nur die Laenge des Tokens.

Die App liest die Datei ohne Neustart neu ein. Der automatische Abruf bleibt aus, bis `Shopfloor:Unterhalt:Operations1:Enabled`
eingeschaltet wird; die Vorschau `…/BiDashboard/shopfloor/api/unterhalt/operations1` geht schon vorher.

## Weitere Aufrufe (aus dem Projektordner)

```
dotnet run --project Tools/Operations1Token -- --pruefen      # nur: ist ein Token eingetragen, wie lang
dotnet run --project Tools/Operations1Token -- --selbsttest    # Textlogik pruefen, schreibt nichts
dotnet run --project Tools/Operations1Token -- <pfad.json>     # andere Datei (Probe an einer Kopie)
```

Wird der Token ersetzt (er gilt bis 31.12.2039), einfach erneut eintragen. Rueckgaengig: die `.vor-token-*.bak` zurueckkopieren.
