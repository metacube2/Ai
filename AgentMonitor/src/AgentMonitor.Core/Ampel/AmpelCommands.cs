using System.Text;

namespace AgentMonitor.Core.Ampel;

/// <summary>
/// Pflegebefehle fuer ampel.json (Werkzeug ampel.exe). Zeitstempel kommen immer aus der Uhr, nie aus dem Aufruf.
/// Rueckgabe: 0 erledigt, 1 fachlicher Fehler (Id unbekannt, Datei kaputt), 2 Aufruf falsch.
/// </summary>
public static class AmpelCommands
{
    public const int Ok = 0, Fehler = 1, Aufruf = 2;

    /// <summary>Mehrere Agenten koennen gleichzeitig pflegen: Lesen-Aendern-Schreiben laeuft unter diesem Namen.</summary>
    private const string MutexName = @"Local\AgentMonitor-Ampel-Datei";

    public const string Hilfe =
        """
        ampel – Pflege der Ampel im Agenten-Monitor (Datei %LOCALAPPDATA%\AgentMonitor\ampel\ampel.json)

          ampel setze --id <id> [--gruppe <name>] [--titel <text>] [--farbe rot|gelb|gruen|grau]
                      [--stand <text>] [--wer <name>] [--todo <nr>]
              Neuer Punkt: --gruppe, --titel und --farbe sind Pflicht.
              Vorhandener Punkt: nur die genannten Felder ändern sich; --gruppe verschiebt ihn.
              --wer "" bzw. --todo "" löscht das Feld. Die Zeit setzt das Werkzeug selbst.
          ampel entferne --id <id>
          ampel liste
          ampel hilfe

          --datei <pfad>   andere Datei (z. B. für Tests)

        Rückgabe: 0 erledigt, 1 Fehler (Id unbekannt, Datei kaputt), 2 Aufruf falsch.
        """;

    private static readonly HashSet<string> SetzeOptionen = new(StringComparer.Ordinal)
        { "id", "gruppe", "titel", "farbe", "stand", "wer", "todo" };

    public static int Run(string[] args, string standardPfad, Func<DateTime> uhr, TextWriter aus, TextWriter fehler)
    {
        if (args.Length == 0 || args[0] is "hilfe" or "help" or "-h" or "--help" or "/?")
        {
            aus.WriteLine(Hilfe);
            return args.Length == 0 ? Aufruf : Ok;
        }

        var befehl = args[0].ToLowerInvariant();
        if (!TryOptionen(args.Skip(1).ToArray(), out var opt, out var meldung))
        {
            fehler.WriteLine(meldung);
            return Aufruf;
        }
        var pfad = opt.TryGetValue("datei", out var d) && d.Length > 0 ? d : standardPfad;
        opt.Remove("datei");

        switch (befehl)
        {
            case "liste":
                if (opt.Count > 0) return Falsch(fehler, "liste kennt nur --datei.");
                return Liste(pfad, aus, fehler);
            case "setze":
                var fremd = opt.Keys.FirstOrDefault(k => !SetzeOptionen.Contains(k));
                if (fremd is not null) return Falsch(fehler, $"Unbekannte Option --{fremd}.");
                return Gesperrt(() => Setze(pfad, opt, uhr, aus, fehler));
            case "entferne":
                if (opt.Keys.Any(k => k != "id")) return Falsch(fehler, "entferne kennt nur --id und --datei.");
                return Gesperrt(() => Entferne(pfad, opt.GetValueOrDefault("id"), uhr, aus, fehler));
            default:
                return Falsch(fehler, $"Unbekannter Befehl „{args[0]}“. Befehle: setze, entferne, liste, hilfe.");
        }
    }

    private static int Falsch(TextWriter fehler, string text)
    {
        fehler.WriteLine(text);
        return Aufruf;
    }

    private static bool TryOptionen(string[] args, out Dictionary<string, string> opt, out string meldung)
    {
        opt = new Dictionary<string, string>(StringComparer.Ordinal);
        meldung = "";
        for (var i = 0; i < args.Length; i++)
        {
            var a = args[i];
            if (!a.StartsWith("--", StringComparison.Ordinal) || a.Length < 3)
            {
                meldung = $"Unerwartet: „{a}“. Optionen stehen als --name wert.";
                return false;
            }
            var name = a[2..].ToLowerInvariant();
            if (i + 1 >= args.Length)
            {
                meldung = $"Zu --{name} fehlt der Wert.";
                return false;
            }
            if (opt.ContainsKey(name))
            {
                meldung = $"--{name} steht doppelt.";
                return false;
            }
            opt[name] = args[++i];
        }
        return true;
    }

    private static int Gesperrt(Func<int> arbeit)
    {
        using var m = new Mutex(false, MutexName);
        var habe = false;
        try
        {
            try { habe = m.WaitOne(TimeSpan.FromSeconds(10)); }
            catch (AbandonedMutexException) { habe = true; }
            return arbeit();
        }
        finally
        {
            if (habe) m.ReleaseMutex();
        }
    }

    /// <summary>Datei laden; fehlt sie, beginnt eine leere. Kaputt: null (nie ueberschreiben).</summary>
    private static AmpelDatei? LadenZumAendern(string pfad, TextWriter fehler)
    {
        var e = AmpelStore.Laden(pfad);
        switch (e.Status)
        {
            case AmpelLadeStatus.Ok: return e.Datei!;
            case AmpelLadeStatus.Fehlt: return new AmpelDatei();
            default:
                fehler.WriteLine(e.Fehler);
                fehler.WriteLine("Nichts geändert. Bitte die Datei zuerst reparieren.");
                return null;
        }
    }

    private static (AmpelGruppe Gruppe, AmpelPunkt Punkt)? Finde(AmpelDatei d, string id)
    {
        foreach (var g in d.Gruppen)
            foreach (var p in g.Punkte)
                if (string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase)) return (g, p);
        return null;
    }

    private static AmpelGruppe GruppeHolen(AmpelDatei d, string name)
    {
        var g = d.Gruppen.FirstOrDefault(x => string.Equals(x.Name.Trim(), name, StringComparison.OrdinalIgnoreCase));
        if (g is not null) return g;
        g = new AmpelGruppe { Name = name };
        d.Gruppen.Add(g);
        return g;
    }

    private static int Setze(string pfad, Dictionary<string, string> opt, Func<DateTime> uhr, TextWriter aus, TextWriter fehler)
    {
        var id = opt.GetValueOrDefault("id")?.Trim() ?? "";
        if (id.Length == 0) return Falsch(fehler, "setze braucht --id.");

        string? farbe = null;
        if (opt.TryGetValue("farbe", out var f))
        {
            farbe = AmpelFarben.Normalisieren(f);
            if (farbe is null) return Falsch(fehler, $"Farbe „{f}“ unbekannt. Erlaubt: rot, gelb, gruen, grau.");
        }
        var gruppe = opt.TryGetValue("gruppe", out var gr) ? gr.Trim() : null;
        if (gruppe is { Length: 0 }) return Falsch(fehler, "--gruppe darf nicht leer sein.");
        var titel = opt.TryGetValue("titel", out var ti) ? ti.Trim() : null;
        if (titel is { Length: 0 }) return Falsch(fehler, "--titel darf nicht leer sein.");

        var datei = LadenZumAendern(pfad, fehler);
        if (datei is null) return Fehler;

        var jetzt = AmpelZeit.Text(uhr());
        var gefunden = Finde(datei, id);
        AmpelPunkt punkt;
        var aenderungen = new List<string>();

        if (gefunden is null)
        {
            var fehlt = new List<string>();
            if (gruppe is null) fehlt.Add("--gruppe");
            if (titel is null) fehlt.Add("--titel");
            if (farbe is null) fehlt.Add("--farbe");
            if (fehlt.Count > 0)
                return Falsch(fehler, $"Punkt „{id}“ gibt es noch nicht. Zum Anlegen fehlt: {string.Join(", ", fehlt)}.");
            punkt = new AmpelPunkt { Id = id, Farbe = farbe!, Titel = titel!, Stand = opt.GetValueOrDefault("stand")?.Trim() ?? "" };
            if (opt.TryGetValue("wer", out var w0)) punkt.Wer = Leer(w0);
            if (opt.TryGetValue("todo", out var t0)) punkt.Todo = Leer(t0);
            punkt.Geaendert = jetzt;
            GruppeHolen(datei, gruppe!).Punkte.Add(punkt);
            datei.Geaendert = jetzt;
            AmpelStore.Speichern(pfad, datei);
            aus.WriteLine($"angelegt: {id} in „{gruppe}“, {farbe}, {jetzt}");
            return Ok;
        }

        var (alteGruppe, p) = gefunden.Value;
        punkt = p;
        if (opt.Count == 1) return Falsch(fehler, $"Für „{id}“ ist nichts zu ändern angegeben.");

        if (farbe is not null && farbe != AmpelFarben.Anzeige(punkt.Farbe)) aenderungen.Add($"farbe {AmpelFarben.Anzeige(punkt.Farbe)} → {farbe}");
        if (farbe is not null) punkt.Farbe = farbe;
        if (titel is not null && titel != punkt.Titel) { punkt.Titel = titel; aenderungen.Add("titel"); }
        if (opt.TryGetValue("stand", out var st) && st.Trim() != punkt.Stand) { punkt.Stand = st.Trim(); aenderungen.Add("stand"); }
        if (opt.TryGetValue("wer", out var w) && Leer(w) != punkt.Wer) { punkt.Wer = Leer(w); aenderungen.Add("wer"); }
        if (opt.TryGetValue("todo", out var t) && Leer(t) != punkt.Todo) { punkt.Todo = Leer(t); aenderungen.Add("todo"); }
        if (gruppe is not null && !string.Equals(alteGruppe.Name.Trim(), gruppe, StringComparison.OrdinalIgnoreCase))
        {
            alteGruppe.Punkte.Remove(punkt);
            if (alteGruppe.Punkte.Count == 0) datei.Gruppen.Remove(alteGruppe);
            GruppeHolen(datei, gruppe).Punkte.Add(punkt);
            aenderungen.Add($"gruppe → {gruppe}");
        }

        punkt.Geaendert = jetzt;
        datei.Geaendert = jetzt;
        AmpelStore.Speichern(pfad, datei);
        aus.WriteLine(aenderungen.Count == 0
            ? $"bestätigt: {id} (Inhalt gleich, Zeit {jetzt})"
            : $"geändert: {id}: {string.Join(", ", aenderungen)}, {jetzt}");
        return Ok;
    }

    private static string? Leer(string s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static int Entferne(string pfad, string? id, Func<DateTime> uhr, TextWriter aus, TextWriter fehler)
    {
        id = id?.Trim() ?? "";
        if (id.Length == 0) return Falsch(fehler, "entferne braucht --id.");
        var datei = LadenZumAendern(pfad, fehler);
        if (datei is null) return Fehler;
        if (Finde(datei, id) is not { } gefunden)
        {
            fehler.WriteLine($"Punkt „{id}“ gibt es nicht. Nichts geändert.");
            return Fehler;
        }
        gefunden.Gruppe.Punkte.Remove(gefunden.Punkt);
        if (gefunden.Gruppe.Punkte.Count == 0) datei.Gruppen.Remove(gefunden.Gruppe);
        var jetzt = AmpelZeit.Text(uhr());
        datei.Geaendert = jetzt;
        AmpelStore.Speichern(pfad, datei);
        aus.WriteLine($"entfernt: {id}, {jetzt}");
        return Ok;
    }

    private static int Liste(string pfad, TextWriter aus, TextWriter fehler)
    {
        var e = AmpelStore.Laden(pfad);
        if (e.Status == AmpelLadeStatus.Fehler)
        {
            fehler.WriteLine(e.Fehler);
            return Fehler;
        }
        if (e.Status == AmpelLadeStatus.Fehlt)
        {
            aus.WriteLine($"Ampel leer: {pfad} gibt es noch nicht.");
            return Ok;
        }
        aus.Write(ListeText(e.Datei!));
        return Ok;
    }

    public static string ListeText(AmpelDatei d)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Ampel · Stand {d.Geaendert ?? "unbekannt"} · {AmpelSummen.Aus(d).Text()}");
        foreach (var g in d.Gruppen)
        {
            sb.AppendLine();
            sb.AppendLine(g.Name);
            foreach (var p in AmpelAnsicht.Sortiert(g))
            {
                var farbe = AmpelFarben.Normalisieren(p.Farbe) ?? $"grau (unbekannt: {p.Farbe})";
                sb.AppendLine($"  [{farbe}] {p.Id}: {p.Titel}");
                if (p.Stand.Length > 0) sb.AppendLine($"      Stand: {p.Stand}");
                var meta = new List<string>();
                if (p.Wer is { Length: > 0 }) meta.Add($"wer: {p.Wer}");
                if (p.Todo is { Length: > 0 }) meta.Add($"Todo {p.Todo}");
                if (p.Geaendert is { Length: > 0 }) meta.Add($"geändert {p.Geaendert}");
                if (meta.Count > 0) sb.AppendLine("      " + string.Join(" · ", meta));
            }
        }
        return sb.ToString();
    }
}
