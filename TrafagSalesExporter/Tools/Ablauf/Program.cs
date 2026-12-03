using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Ablauf;

/// <summary>
/// Hilfswerkzeug fuer wiederkehrende Abschlussschritte. Jede Zeitangabe kommt aus der Uhr (oder in Tests aus --jetzt).
/// Dateien behalten Zeilenenden und BOM. Befehle: zeit | koord offen|reservieren|schliessen|aufraeumen | stand | lastchange |
/// todo setze | selbsttest. Hilfe: ohne Argumente.
/// </summary>
public static class Program
{
    private static readonly UTF8Encoding Utf8 = new(false);
    private static readonly Regex Pipe = new(@"(?<!\\)\|", RegexOptions.Compiled);

    public static int Main(string[] argv)
    {
        Console.OutputEncoding = Utf8;
        try
        {
            if (argv.Length == 0) { Hilfe(); return 2; }
            var a = new Args(argv);
            var jetzt = a.Opt("jetzt") is { } j
                ? DateTime.ParseExact(j, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
                : DateTime.Now;
            switch (a.Befehl)
            {
                case "zeit":
                    Console.WriteLine($"{jetzt:yyyy-MM-dd HH:mm}  kurz {jetzt:dd.MM. HH:mm}  datei {jetzt:yyyy-MM-dd}");
                    return 0;
                case "koord":
                    return Koord(a, jetzt);
                case "stand":
                    Console.WriteLine(Stand(a.Datei(), a.Muss("text"), jetzt, a.Flag("im-titel")));
                    return 0;
                case "lastchange":
                    Console.WriteLine(LastChange(a.Pfad("lastchange.md"), a.Muss("titel"), a.Alle("punkt"), jetzt));
                    return 0;
                case "todo":
                    return Todo(a, jetzt);
                case "selbsttest":
                    return Selbsttest();
                default:
                    Hilfe();
                    return 2;
            }
        }
        catch (AblaufFehler ex)
        {
            Console.Error.WriteLine("FEHLER: " + ex.Message);
            return 1;
        }
    }

    private static void Hilfe() => Console.WriteLine("""
        ablauf: Zeitstempel und Standardzeilen schreiben (Uhrzeit kommt immer aus der Uhr).
          zeit
          koord offen
          koord reservieren --agent "<Sitzungsname>" --bereich "<Auftrag>" --dateien "<Dateien>"
          koord schliessen  --treffer "<Teil des Sitzungsnamens>" --ergebnis "<Ergebnis, Tests, Deploy, Doku>"
          koord aufraeumen  [--tage 7] [--probe]
          stand      --datei <md> --text "<was>" [--im-titel]  (Zeile "Stand: …" bzw. mit --im-titel "nachgefuehrt bis …")
          lastchange --titel "<Titel>" --punkt "<Zeile>" [--punkt …]
          todo setze --nr <Nr> --schritt "<Text>" [--status "<Status>"] [--erledigt]
          selbsttest
        Gemeinsam: --wurzel <Projektordner> (sonst wird nach oben gesucht), --jetzt "JJJJ-MM-TT HH:mm" (nur fuer Tests).
        """);

    // ------------------------------------------------------------------ Koordination

    private static int Koord(Args a, DateTime jetzt)
    {
        var pfad = a.Pfad("docs/AGENT_COORDINATION.md");
        switch (a.Unter)
        {
            case "offen":
            {
                var d = Datei.Lies(pfad);
                var (von, bis) = Tabelle(d.Zeilen, "## Aktive Bereiche");
                var n = 0;
                for (var i = von; i < bis; i++)
                {
                    if (Geschlossen(d.Zeilen[i])) continue;
                    n++;
                    var z = Zellen(d.Zeilen[i]);
                    Console.WriteLine($"- {z[0].Trim()}\n    Bereich: {Kurz(z[1], 200)}\n    Dateien: {Kurz(z.Count > 2 ? z[2] : "", 200)}\n    Status:  {Kurz(z[^1], 160)}");
                }
                Console.WriteLine($"{n} offen von {bis - von} Zeilen in „Aktive Bereiche“.");
                return 0;
            }
            case "reservieren":
            {
                var d = Datei.Lies(pfad);
                var (von, _) = Tabelle(d.Zeilen, "## Aktive Bereiche");
                var zeile = $"| {Zelle(a.Muss("agent"))} | {Zelle(a.Muss("bereich"))} | {Zelle(a.Muss("dateien"))} | **in Arbeit** seit {jetzt:dd.MM. HH:mm} |";
                d.Zeilen.Insert(von, zeile);
                d.Schreibe();
                Console.WriteLine($"reserviert {jetzt:dd.MM. HH:mm}: {a.Muss("agent")}");
                return 0;
            }
            case "schliessen":
            {
                var d = Datei.Lies(pfad);
                var (von, bis) = Tabelle(d.Zeilen, "## Aktive Bereiche");
                var treffer = a.Muss("treffer");
                var kandidaten = Enumerable.Range(von, bis - von)
                    .Where(i => !Geschlossen(d.Zeilen[i]) && Zellen(d.Zeilen[i])[0].Contains(treffer, StringComparison.OrdinalIgnoreCase))
                    .ToList();
                if (kandidaten.Count != 1)
                    throw new AblaufFehler($"„{treffer}“ trifft {kandidaten.Count} offene Zeilen, genau eine erwartet.");
                var idx = kandidaten[0];
                var m = Pipe.Matches(d.Zeilen[idx]);
                if (m.Count < 5) throw new AblaufFehler("Zeile hat nicht vier Spalten.");
                var kopf = d.Zeilen[idx][..(m[^2].Index + 1)];
                d.Zeilen[idx] = $"{kopf} **abgeschlossen {jetzt:dd.MM. HH:mm}, Reservierung frei.** {Zelle(a.Muss("ergebnis"))} |";
                d.Schreibe();
                Console.WriteLine($"geschlossen {jetzt:dd.MM. HH:mm}: {Zellen(d.Zeilen[idx])[0].Trim()}");
                return 0;
            }
            case "aufraeumen":
                Console.WriteLine(Aufraeumen(pfad, a.Pfad("docs/AGENT_COORDINATION_HISTORIE.md"), jetzt,
                    int.Parse(a.Opt("tage") ?? "7", CultureInfo.InvariantCulture), a.Flag("probe")));
                return 0;
            default:
                throw new AblaufFehler("koord: offen | reservieren | schliessen | aufraeumen");
        }
    }

    /// <summary>
    /// Verschiebt abgeschlossene Zeilen aus „Aktive Bereiche“ und Kurzindex-Zeilen aelter als <paramref name="tage"/> Tage
    /// unveraendert in die Historie. Fuer verschobene aktive Zeilen der letzten Tage entsteht eine Kurzindex-Zeile.
    /// </summary>
    public static string Aufraeumen(string hauptPfad, string historiePfad, DateTime jetzt, int tage, bool probe)
    {
        var h = Datei.Lies(hauptPfad);
        var hist = Datei.Lies(historiePfad);
        var grenze = jetzt.Date.AddDays(-tage);
        var heute = jetzt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var vorherZeilen = h.Zeilen.Count;

        // 1. Kurzindex: alte Zeilen heraus
        var (kVon, kBis) = Tabelle(h.Zeilen, "## Kurzindex");
        var kurzAlt = new List<string>();
        var kurzOhneDatum = 0;
        for (var i = kBis - 1; i >= kVon; i--)
        {
            var z = Zellen(h.Zeilen[i]);
            var m = z.Count > 2 ? Regex.Match(z[2], @"\d{4}-\d{2}-\d{2}") : Match.Empty;
            if (!m.Success) { kurzOhneDatum++; continue; }
            if (DateTime.ParseExact(m.Value, "yyyy-MM-dd", CultureInfo.InvariantCulture) >= grenze) continue;
            kurzAlt.Insert(0, h.Zeilen[i]);
            h.Zeilen.RemoveAt(i);
        }

        // 2. Aktive Bereiche: abgeschlossene heraus, juengere bekommen eine Kurzindex-Zeile
        var (aVon, aBis) = Tabelle(h.Zeilen, "## Aktive Bereiche");
        var aktivAlt = new List<string>();
        var kurzNeu = new List<string>();
        var offen = new List<string>();
        for (var i = aBis - 1; i >= aVon; i--)
        {
            var zeile = h.Zeilen[i];
            if (!Geschlossen(zeile)) { offen.Insert(0, Zellen(zeile)[0].Trim()); continue; }
            aktivAlt.Insert(0, zeile);
            h.Zeilen.RemoveAt(i);
            var z = Zellen(zeile);
            var datum = DatumAusAgent(z[0], jetzt);
            if (datum is { } d && d >= grenze)
                kurzNeu.Insert(0, $"| {z[0].Trim()} | {Kurz(z[1], 180)} | {d:yyyy-MM-dd} | {Kurz(z[^1], 240)} Volltext: Historie, Abschnitt „Aktive-Bereiche-Zeilen“, verschoben am {heute}. |");
        }
        if (kurzNeu.Count > 0)
        {
            var (kVon2, _) = Tabelle(h.Zeilen, "## Kurzindex");
            h.Zeilen.InsertRange(kVon2, kurzNeu);
        }

        // 3. Stand-Zeile der Hauptdatei kuerzen (Rest unveraendert in die Historie)
        string? standRest = null;
        var sIdx = h.Zeilen.FindIndex(x => x.StartsWith("Stand: ", StringComparison.Ordinal));
        if (sIdx >= 0)
        {
            var teile = h.Zeilen[sIdx].Split("; davor ");
            if (teile.Length > 4)
            {
                standRest = string.Join("; davor ", teile.Skip(4));
                h.Zeilen[sIdx] = string.Join("; davor ", teile.Take(4)) + $"; aeltere Staende in der Historie (verschoben am {heute}).";
            }
        }

        // 4. Hinweis „Zuletzt aufgeraeumt“
        for (var i = 0; i < h.Zeilen.Count; i++)
        {
            var neu = Regex.Replace(h.Zeilen[i], @"Zuletzt aufgeraeumt am [^.]*\.",
                $"Zuletzt aufgeraeumt am {heute} ({aktivAlt.Count} abgeschlossene Zeilen aus „Aktive Bereiche“ und {kurzAlt.Count} Kurzindex-Zeilen vor dem {grenze:yyyy-MM-dd} verschoben; davor 2026-10-22).");
            if (!ReferenceEquals(neu, h.Zeilen[i]) && neu != h.Zeilen[i]) { h.Zeilen[i] = neu; break; }
        }

        // 5. Historie: anhaengen
        var anhang = new List<string>();
        if (aktivAlt.Count > 0)
        {
            anhang.AddRange(["", $"## Aktive-Bereiche-Zeilen im Volltext (aus der Hauptdatei verschoben am {heute})", "",
                "Unveraendert uebernommene Zeilen der Tabelle „Aktive Bereiche“, alle abgeschlossen. Reihenfolge wie in der Hauptdatei (neueste oben).", "",
                "| Agent | Bereich | Reservierte Dateien / Ordner | Status |", "|---|---|---|---|"]);
            anhang.AddRange(aktivAlt);
        }
        if (kurzAlt.Count > 0)
        {
            anhang.AddRange(["", $"## Kurzindex-Zeilen vor dem {grenze:yyyy-MM-dd} (aus der Hauptdatei verschoben am {heute})", "",
                "| Agent | Bereich | Letztes Datum | Ergebnis in Kurzform |", "|---|---|---|---|"]);
            anhang.AddRange(kurzAlt);
        }
        if (standRest is not null)
            anhang.AddRange(["", $"## Stand-Zeile der Hauptdatei, aeltere Teile (verschoben am {heute})", "", standRest]);
        var histVorher = hist.Zeilen.Count;
        while (hist.Zeilen.Count > 0 && hist.Zeilen[^1].Length == 0) hist.Zeilen.RemoveAt(hist.Zeilen.Count - 1);
        hist.Zeilen.AddRange(anhang);
        var hStand = hist.Zeilen.FindIndex(x => x.StartsWith("Stand: ", StringComparison.Ordinal));
        if (hStand >= 0 && anhang.Count > 0)
            hist.Zeilen[hStand] = $"Stand: {jetzt:yyyy-MM-dd HH:mm} ({aktivAlt.Count} Volltext-Zeilen der aktiven Bereiche und {kurzAlt.Count} Kurzindex-Zeilen aus der Hauptdatei angehaengt, neue Abschnitte am Ende; der Absatz „Umfang“ unten beschreibt die Zeit davor); davor {hist.Zeilen[hStand]["Stand: ".Length..]}";

        // 6. Pruefen: jede verschobene Zeile steht unveraendert in der Historie, nichts ging verloren
        var histSet = new HashSet<string>(hist.Zeilen, StringComparer.Ordinal);
        foreach (var z in aktivAlt.Concat(kurzAlt))
            if (!histSet.Contains(z)) throw new AblaufFehler("Pruefung: verschobene Zeile fehlt in der Historie.");
        if (h.Zeilen.Count != vorherZeilen - aktivAlt.Count - kurzAlt.Count + kurzNeu.Count)
            throw new AblaufFehler("Pruefung: Zeilenzahl der Hauptdatei passt nicht.");

        var bericht = new StringBuilder();
        bericht.AppendLine($"{(probe ? "PROBE, nichts geschrieben" : "aufgeraeumt")} {jetzt:yyyy-MM-dd HH:mm}, Grenze {grenze:yyyy-MM-dd}");
        bericht.AppendLine($"Aktive Bereiche: {aktivAlt.Count} abgeschlossene Zeilen verschoben, {kurzNeu.Count} davon mit neuer Kurzindex-Zeile, {offen.Count} offen geblieben");
        foreach (var o in offen) bericht.AppendLine("  offen: " + o);
        bericht.AppendLine($"Kurzindex: {kurzAlt.Count} alte Zeilen verschoben, {kurzOhneDatum} ohne lesbares Datum belassen");
        bericht.AppendLine($"Stand-Zeile: {(standRest is null ? "unveraendert" : "gekuerzt, Rest in der Historie")}");
        bericht.Append($"Hauptdatei {vorherZeilen} -> {h.Zeilen.Count} Zeilen, {h.Bytes()} Bytes; Historie {histVorher} -> {hist.Zeilen.Count} Zeilen");
        if (!probe) { hist.Schreibe(); h.Schreibe(); }
        return bericht.ToString();
    }

    private static bool Geschlossen(string zeile)
    {
        var s = Zellen(zeile)[^1].TrimStart(' ', '*', '~', '_').ToLowerInvariant();
        return s.StartsWith("abgeschlossen") || s.StartsWith("zurueckgebaut") || s.StartsWith("zurückgebaut")
               || s.StartsWith("erledigt") || s.Contains("reservierung frei");
    }

    private static DateTime? DatumAusAgent(string agent, DateTime jetzt)
    {
        var m = Regex.Match(agent, @"(?<!\d)(\d{1,2})\.(\d{1,2})\.");
        if (!m.Success) return null;
        int tag = int.Parse(m.Groups[1].Value), monat = int.Parse(m.Groups[2].Value);
        if (monat is < 1 or > 12 || tag is < 1 or > 31) return null;
        var jahr = monat > jetzt.Month ? jetzt.Year - 1 : jetzt.Year;
        try { return new DateTime(jahr, monat, tag); } catch (ArgumentOutOfRangeException) { return null; }
    }

    /// <summary>Erste und letzte Datenzeile (exklusiv) der Tabelle im Abschnitt, dessen Ueberschrift mit <paramref name="abschnitt"/> beginnt.</summary>
    private static (int Von, int Bis) Tabelle(List<string> zeilen, string abschnitt)
    {
        var start = zeilen.FindIndex(x => x.StartsWith(abschnitt, StringComparison.Ordinal));
        if (start < 0) throw new AblaufFehler($"Abschnitt „{abschnitt}“ nicht gefunden.");
        var trenn = zeilen.FindIndex(start, x => x.StartsWith("|---", StringComparison.Ordinal));
        var naechster = zeilen.FindIndex(start + 1, x => x.StartsWith("## ", StringComparison.Ordinal));
        if (naechster < 0) naechster = zeilen.Count;
        if (trenn < 0 || trenn > naechster) throw new AblaufFehler($"Tabelle in „{abschnitt}“ nicht gefunden.");
        var bis = trenn + 1;
        while (bis < naechster && zeilen[bis].StartsWith('|')) bis++;
        return (trenn + 1, bis);
    }

    private static List<string> Zellen(string zeile)
    {
        var teile = Pipe.Split(zeile);
        return teile.Length < 3 ? [zeile] : teile[1..^1].ToList();
    }

    private static string Zelle(string text) => Pipe.Replace(text.Replace("\r", " ").Replace("\n", " ").Trim(), "\\|");

    private static string Kurz(string text, int max)
    {
        var t = Regex.Replace(text.Replace("**", "").Replace("~~", "").Replace("`", ""), @"\s+", " ").Trim();
        if (t.Length <= max) return t;
        var schnitt = t.LastIndexOf(' ', max);
        return t[..(schnitt > max / 2 ? schnitt : max)].TrimEnd(',', ';', ':', '(', '\\') + " …";
    }

    // ------------------------------------------------------------------ Kopfstand, lastchange, Wochen_Todo

    public static string Stand(string pfad, string text, DateTime jetzt, bool titel)
    {
        var d = Datei.Lies(pfad);
        var neu = $"{jetzt:yyyy-MM-dd HH:mm} ({text.Trim()}); davor ";
        if (titel)
        {
            const string marke = "nachgefuehrt bis ";
            var i = d.Zeilen.FindIndex(x => x.StartsWith("# ", StringComparison.Ordinal) && x.Contains(marke, StringComparison.Ordinal));
            if (i < 0) throw new AblaufFehler("Titelzeile mit „nachgefuehrt bis “ nicht gefunden.");
            var p = d.Zeilen[i].IndexOf(marke, StringComparison.Ordinal) + marke.Length;
            d.Zeilen[i] = d.Zeilen[i][..p] + neu + d.Zeilen[i][p..];
        }
        else
        {
            var i = d.Zeilen.FindIndex(x => x.StartsWith("Stand: ", StringComparison.Ordinal));
            if (i < 0) throw new AblaufFehler("Zeile „Stand: “ nicht gefunden (bei Titelstand --im-titel angeben).");
            d.Zeilen[i] = "Stand: " + neu + d.Zeilen[i]["Stand: ".Length..];
        }
        d.Schreibe();
        return $"Stand {jetzt:yyyy-MM-dd HH:mm} gesetzt: {Path.GetFileName(pfad)}";
    }

    public static string LastChange(string pfad, string titel, IReadOnlyList<string> punkte, DateTime jetzt)
    {
        if (punkte.Count == 0) throw new AblaufFehler("mindestens ein --punkt.");
        var d = Datei.Lies(pfad);
        var i = d.Zeilen.FindIndex(x => x.StartsWith("# ", StringComparison.Ordinal));
        if (i < 0) throw new AblaufFehler("Titelzeile nicht gefunden.");
        var block = new List<string> { "", $"## {jetzt:yyyy-MM-dd HH:mm}: {titel.Trim()}", "" };
        block.AddRange(punkte.Select(p => "- " + p.Trim()));
        d.Zeilen.InsertRange(i + 1, block);
        d.Schreibe();
        return $"lastchange {jetzt:yyyy-MM-dd HH:mm}: {titel.Trim()}";
    }

    private static int Todo(Args a, DateTime jetzt)
    {
        if (a.Unter != "setze") throw new AblaufFehler("todo: setze");
        Console.WriteLine(TodoSetze(a.Pfad("projektmanagement/Wochen_Todo.tsv"), a.Muss("nr"), a.Opt("schritt"), a.Opt("status"), a.Flag("erledigt"), jetzt));
        return 0;
    }

    public static string TodoSetze(string pfad, string nr, string? schritt, string? status, bool erledigt, DateTime jetzt)
    {
        var d = Datei.Lies(pfad);
        var kopf = d.Zeilen[0].Split('\t');
        int Spalte(string name)
        {
            var i = Array.IndexOf(kopf, name);
            return i >= 0 ? i : throw new AblaufFehler($"Spalte „{name}“ fehlt.");
        }
        var treffer = Enumerable.Range(1, d.Zeilen.Count - 1).Where(i => d.Zeilen[i].Split('\t')[0] == nr).ToList();
        if (treffer.Count != 1) throw new AblaufFehler($"Nr {nr} kommt {treffer.Count}-mal vor.");
        var f = d.Zeilen[treffer[0]].Split('\t');
        if (f.Length != kopf.Length) throw new AblaufFehler($"Zeile {nr} hat {f.Length} Felder statt {kopf.Length}.");
        string Feld(string t) => t.Contains('\t') || t.Contains('\n') ? throw new AblaufFehler("Text enthaelt Tabulator oder Zeilenumbruch.") : t.Trim();
        var was = new List<string>();
        if (schritt is not null)
        {
            var k = Spalte("Nächster Schritt");
            f[k] = $"Stand {jetzt:dd.MM. HH:mm}: {Feld(schritt)} {f[k]}".TrimEnd();
            was.Add("Schritt");
        }
        if (status is not null) { f[Spalte("Status")] = Feld(status); was.Add("Status " + status); }
        if (erledigt)
        {
            f[Spalte("Status")] = "Erledigt";
            f[Spalte("Erledigt am")] = jetzt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
            was.Add("erledigt");
        }
        if (was.Count == 0) throw new AblaufFehler("nichts zu aendern (--schritt, --status oder --erledigt).");
        d.Zeilen[treffer[0]] = string.Join('\t', f);
        d.Schreibe();
        return $"Wochen_Todo {nr}: {string.Join(", ", was)} ({jetzt:dd.MM. HH:mm}). Danach: xlsx neu erzeugen (wochen_todo_xlsx.py).";
    }

    // ------------------------------------------------------------------ Selbsttest

    private static int Selbsttest()
    {
        var tmp = Path.Combine(Path.GetTempPath(), "ablauf_test_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(tmp, "docs"));
        var fehler = 0;
        void Pruefe(bool ok, string name) { if (!ok) { fehler++; Console.WriteLine("  FEHLER " + name); } else Console.WriteLine("  ok " + name); }
        try
        {
            var jetzt = new DateTime(2026, 12, 3, 14, 5, 0);
            var haupt = Path.Combine(tmp, "docs", "AGENT_COORDINATION.md");
            var hist = Path.Combine(tmp, "docs", "AGENT_COORDINATION_HISTORIE.md");
            var alt = string.Join("; davor ", Enumerable.Range(1, 7).Select(i => $"2026-11-0{i} (x{i})"));
            File.WriteAllText(haupt, string.Join("\n", [
                "# Koordination", "", "Stand: " + alt, "", "Text. Zuletzt aufgeraeumt am 2026-10-22 (51 Zeilen verschoben).", "",
                "## Aktive Bereiche", "", "| Agent | Bereich | Reservierte Dateien / Ordner | Status |", "|---|---|---|---|",
                "| Claude (Sitzung 03.12. Lauf) | läuft `a\\|b` | x | **in Arbeit** seit 03.12. 13:00 |",
                "| Claude (Sitzung 02.12. Neu) | Bereich **fett** mit sehr langem Text | y | **abgeschlossen 02.12. 10:00, Reservierung frei.** Ergebnis |",
                "| Claude (Sitzung 18.11. Alt) | alt | z | **ZURUECKGEBAUT 20.11.**, das Folgende ist ueberholt. wartet auf Ingo |",
                "", "## Kurzindex der juengsten Eintraege", "", "| Agent | Bereich | Letztes Datum | Ergebnis in Kurzform |", "|---|---|---|---|",
                "| Claude | jung | 2026-11-30 09:00 | ok |", "| Claude | alt | 2026-10-15 | ok |", "", "## Regeln", "", "1. Regel", ""]), Utf8);
            File.WriteAllText(hist, "# Historie\r\n\r\nStand: 2026-10-22\r\n\r\n## Alt\r\n\r\nText\r\n", Utf8);

            var bericht = Aufraeumen(haupt, hist, jetzt, 7, false);
            var h = File.ReadAllText(haupt, Utf8);
            var hi = File.ReadAllText(hist, Utf8);
            Pruefe(bericht.Contains("2 abgeschlossene Zeilen verschoben, 1 davon mit neuer Kurzindex-Zeile, 1 offen"), "Aufraeumen zaehlt");
            Pruefe(h.Contains("Sitzung 03.12. Lauf") && !h.Contains("| y |") && !h.Contains("| z |"), "offene Zeile bleibt, geschlossene weg");
            Pruefe(hi.Contains("| Claude (Sitzung 18.11. Alt) | alt | z | **ZURUECKGEBAUT 20.11.**, das Folgende ist ueberholt. wartet auf Ingo |"), "Zeile unveraendert in Historie");
            Pruefe(hi.Contains("| Claude | alt | 2026-10-15 | ok |") && !h.Contains("| Claude | alt | 2026-10-15"), "alter Kurzindex verschoben");
            Pruefe(h.Contains("| Claude (Sitzung 02.12. Neu) | Bereich fett mit sehr langem Text | 2026-12-02 | abgeschlossen 02.12. 10:00"), "neue Kurzindex-Zeile");
            Pruefe(h.Contains("| Claude | jung | 2026-11-30 09:00 | ok |"), "junger Kurzindex bleibt");
            Pruefe(h.Contains("(x4); aeltere Staende in der Historie") && hi.Contains("2026-11-05 (x5); davor 2026-11-06 (x6)"), "Stand-Zeile gekuerzt, Rest verschoben");
            Pruefe(h.Contains("Zuletzt aufgeraeumt am 2026-12-03 (2 abgeschlossene"), "Hinweis Zuletzt aufgeraeumt");
            Pruefe(!h.Contains('\r') && hi.Contains("\r\n") && !Regex.IsMatch(hi, @"(?<!\r)\n"), "Zeilenenden je Datei erhalten");
            Pruefe(hi.StartsWith("# Historie") && hi.Contains("Stand: 2026-12-03 14:05 (2 Volltext-Zeilen") && hi.Contains("davor 2026-10-22"), "Historie Stand");

            // reservieren / schliessen
            var d = Datei.Lies(haupt);
            var (von, _) = Tabelle(d.Zeilen, "## Aktive Bereiche");
            d.Zeilen.Insert(von, $"| Test (Sitzung 03.12. Zwei) | b | d | **in Arbeit** seit {jetzt:dd.MM. HH:mm} |");
            d.Schreibe();
            Pruefe(!Geschlossen(Datei.Lies(haupt).Zeilen[von]) && Zellen("| a | b\\|c | d |").Count == 3, "Zellen und offen");

            // stand, lastchange, todo
            var md = Path.Combine(tmp, "x.md");
            File.WriteAllText(md, "﻿# Titel, nachgefuehrt bis 2026-12-01 (alt)\r\n\r\nStand: 2026-12-01 (alt)\r\n", Utf8);
            Stand(md, "neu", jetzt, false); Stand(md, "titelneu", jetzt, true);
            var roh = File.ReadAllBytes(md); var t = File.ReadAllText(md, Utf8);
            Pruefe(roh[0] == 0xEF && t.Contains("Stand: 2026-12-03 14:05 (neu); davor 2026-12-01 (alt)\r\n") && t.Contains("nachgefuehrt bis 2026-12-03 14:05 (titelneu); davor 2026-12-01 (alt)"), "Stand mit BOM und CRLF");
            var lc = Path.Combine(tmp, "lastchange.md");
            File.WriteAllText(lc, "# Last Change\n\n## 2026-12-01: alt\n\n- a\n", Utf8);
            LastChange(lc, "Neu", ["eins", "zwei"], jetzt);
            Pruefe(File.ReadAllText(lc, Utf8) == "# Last Change\n\n## 2026-12-03 14:05: Neu\n\n- eins\n- zwei\n\n## 2026-12-01: alt\n\n- a\n", "lastchange");
            var tsv = Path.Combine(tmp, "t.tsv");
            File.WriteAllText(tsv, "Nr\tStatus\tNächster Schritt\tErledigt am\n7\tOffen\talt\t\n8\tOffen\tb\t\n", Utf8);
            TodoSetze(tsv, "7", "neu", null, false, jetzt); TodoSetze(tsv, "8", null, null, true, jetzt);
            Pruefe(File.ReadAllText(tsv, Utf8) == "Nr\tStatus\tNächster Schritt\tErledigt am\n7\tOffen\tStand 03.12. 14:05: neu alt\t\n8\tErledigt\tb\t2026-12-03 14:05\n", "todo setze");
            var warf = false; try { TodoSetze(tsv, "9", "x", null, false, jetzt); } catch (AblaufFehler) { warf = true; }
            Pruefe(warf, "unbekannte Nr wirft");
        }
        finally { Directory.Delete(tmp, true); }
        Console.WriteLine(fehler == 0 ? "Selbsttest bestanden." : $"Selbsttest: {fehler} Fehler.");
        return fehler == 0 ? 0 : 1;
    }
}

public sealed class AblaufFehler(string meldung) : Exception(meldung);

/// <summary>Textdatei mit erhaltenem BOM und Zeilenende.</summary>
public sealed class Datei
{
    private static readonly UTF8Encoding Utf8 = new(false);
    private string _pfad = "";
    private bool _bom;
    private string _nl = "\n";
    private bool _endeMitNl;
    public List<string> Zeilen { get; private set; } = [];

    public static Datei Lies(string pfad)
    {
        if (!File.Exists(pfad)) throw new AblaufFehler("Datei fehlt: " + pfad);
        var roh = File.ReadAllBytes(pfad);
        var bom = roh.Length >= 3 && roh[0] == 0xEF && roh[1] == 0xBB && roh[2] == 0xBF;
        var text = Utf8.GetString(roh, bom ? 3 : 0, roh.Length - (bom ? 3 : 0));
        var nl = text.Contains("\r\n") ? "\r\n" : "\n";
        var norm = text.Replace("\r\n", "\n");
        var ende = norm.EndsWith('\n');
        if (ende) norm = norm[..^1];
        return new Datei { _pfad = pfad, _bom = bom, _nl = nl, _endeMitNl = ende, Zeilen = norm.Split('\n').ToList() };
    }

    private byte[] Inhalt()
    {
        var text = string.Join(_nl, Zeilen) + (_endeMitNl ? _nl : "");
        var b = Utf8.GetBytes(text);
        return _bom ? [0xEF, 0xBB, 0xBF, .. b] : b;
    }

    public int Bytes() => Inhalt().Length;

    public void Schreibe()
    {
        var tmp = _pfad + ".ablauf.tmp";
        File.WriteAllBytes(tmp, Inhalt());
        File.Move(tmp, _pfad, true);
    }
}

public sealed class Args
{
    private readonly Dictionary<string, List<string>> _opt = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _flags = new(StringComparer.OrdinalIgnoreCase);
    private static readonly HashSet<string> Schalter = new(StringComparer.OrdinalIgnoreCase) { "probe", "im-titel", "erledigt" };
    public string Befehl { get; }
    public string Unter { get; } = "";

    public Args(string[] argv)
    {
        Befehl = argv[0].ToLowerInvariant();
        var i = 1;
        if (i < argv.Length && !argv[i].StartsWith("--", StringComparison.Ordinal)) Unter = argv[i++].ToLowerInvariant();
        for (; i < argv.Length; i++)
        {
            if (!argv[i].StartsWith("--", StringComparison.Ordinal)) throw new AblaufFehler("unerwartet: " + argv[i]);
            var name = argv[i][2..];
            if (Schalter.Contains(name)) { _flags.Add(name); continue; }
            if (i + 1 >= argv.Length) throw new AblaufFehler("Wert fehlt fuer --" + name);
            if (!_opt.TryGetValue(name, out var l)) _opt[name] = l = [];
            l.Add(argv[++i]);
        }
    }

    public bool Flag(string n) => _flags.Contains(n);
    public string? Opt(string n) => _opt.TryGetValue(n, out var l) ? l[^1] : null;
    public IReadOnlyList<string> Alle(string n) => _opt.TryGetValue(n, out var l) ? l : [];
    public string Muss(string n) => Opt(n) is { Length: > 0 } v ? v : throw new AblaufFehler("--" + n + " fehlt.");

    public string Wurzel()
    {
        if (Opt("wurzel") is { } w) return w;
        for (var d = new DirectoryInfo(Directory.GetCurrentDirectory()); d is not null; d = d.Parent)
            if (File.Exists(Path.Combine(d.FullName, "docs", "AGENT_COORDINATION.md"))) return d.FullName;
        throw new AblaufFehler("Projektordner nicht gefunden (docs/AGENT_COORDINATION.md); --wurzel angeben.");
    }

    public string Pfad(string relativ) => Path.Combine(Wurzel(), relativ.Replace('/', Path.DirectorySeparatorChar));

    public string Datei()
    {
        var p = Muss("datei");
        return Path.IsPathRooted(p) ? p : Pfad(p);
    }
}
