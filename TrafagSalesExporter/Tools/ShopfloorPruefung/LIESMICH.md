# Shopfloor-Board ohne Browser pruefen (2026-11-30)

Zwei kleine Node-Skripte aus der Sitzung vom 30.11.2026 (Mail Fabio 27.11., Punkte 14–20).

- `sfver.js <wwwroot/shopfloor>`: setzt die Cache-Version in `index.html` (erste 8 Zeichen SHA256 von `app.js` + `style.css`
  ohne CR). Der Test `IndexHtml_Laedt_AppJs_Und_StyleCss_Mit_Aktueller_Version` faellt, solange sie nicht stimmt.
- `sfharness.js <app.js> [Seiten]`: fuehrt `app.js` in Node mit einem Minimal-DOM aus und zeichnet die genannten Seiten
  (Vorgabe: Startseite, Verkauf, TR5, PPD, ZD05, Aenderungen) mit **echten Produktivdaten**. Nur GET (per `curl --ntlm`), jeder
  POST wird nur protokolliert, nie gesendet. Ausgabe je Seite als HTML in `OUTDIR`, am Ende „Fehler: keine“ oder die Ausnahmen.
  `LOCALCFG=<shopfloor_config.json>` nimmt die lokale Konfiguration statt `api/config` (fuer noch nicht ausgelieferte Module).
  In Git Bash `MSYS_NO_PATHCONV=1` setzen und Windows-Pfade (`C:/...`) uebergeben, sonst wird `#/` zu einem Dateipfad.

Ersetzt nicht den Blick im Browser (CSS, Klicks, Dialoge); belegt nur, dass die Seiten ohne Laufzeitfehler mit echten Daten
zeichnen und was im HTML steht. Siehe `docs/SHOPFLOOR_2026-10-07.md` 30 und `docs/rag/LEARNINGS.md` 30.11.
