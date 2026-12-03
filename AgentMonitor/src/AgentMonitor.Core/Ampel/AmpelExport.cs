using System.Globalization;
using System.Text;

namespace AgentMonitor.Core.Ampel;

// Kopieren aus dem Fenster „Ampel“ (seit 1.4.2, 03.12.2026). Knopf „📋 Kopieren“ legt drei Formate in die
// Zwischenablage: HTML (CfHtml, echte Tabelle fuer Word, Outlook, Teams), Bild (baut die App) und Unicode-Text
// (Rahmentabelle wie im Chat). Knopf „📝 Markdown für Claude“ legt nur Markdown ab.

public static class AmpelExport
{
    /// <summary>Kopfzeile, z. B. „Ampel Einkauf · Stand 2026-12-03 08:50 · 1 rot · 13 gelb · 8 grün · 0 grau“.</summary>
    public static string Kopfzeile(AmpelReiter reiter, string stand) =>
        $"Ampel {reiter.Name} · Stand {stand} · {reiter.Summen.TextVoll()}";

    /// <summary>Stand fuer die Kopfzeile: Feld „geaendert“ der Datei, sonst die Uhrzeit des Kopierens.</summary>
    public static string Stand(AmpelDatei? datei, DateTime jetzt) =>
        datei?.Geaendert is { Length: > 0 } g ? g : AmpelZeit.Text(jetzt);

    /// <summary>Titel eines Punkts wie im Fenster (leer: Id).</summary>
    public static string Titel(AmpelPunkt p) => p.Titel.Length > 0 ? p.Titel : p.Id;

    private static readonly string[] Spalten = { "Farbe", "Titel", "Stand", "wer", "Todo", "geändert" };

    // ------------------------------------------------------------------ HTML

    /// <summary>
    /// HTML-Fragment: Kopfzeile und eine Tabelle mit Inline-Styles (Word, Outlook und Teams uebernehmen keinen CSS-Block
    /// zuverlaessig). Im Reiter „Alle“ steht vor jeder Gruppe eine Zeile ueber alle Spalten.
    /// </summary>
    public static string Html(AmpelReiter reiter, string stand)
    {
        const string font = "font-family:'Segoe UI',Calibri,Arial,sans-serif;";
        const string zelle = "border:1px solid #9CA3AF;padding:3pt 6pt;vertical-align:top;";
        var sb = new StringBuilder();
        sb.Append($"<div style=\"{font}font-size:11pt\">");
        sb.Append($"<p style=\"{font}margin:0 0 6pt 0;font-size:12pt;font-weight:bold\">{H(Kopfzeile(reiter, stand))}</p>");
        sb.Append($"<table border=\"1\" cellspacing=\"0\" cellpadding=\"4\" style=\"{font}border-collapse:collapse;border:1px solid #9CA3AF;font-size:10.5pt\">");
        sb.Append("<tr>");
        foreach (var s in Spalten)
            sb.Append($"<th bgcolor=\"#374151\" style=\"{zelle}background:#374151;color:#FFFFFF;text-align:left;font-weight:bold\">{H(s)}</th>");
        sb.Append("</tr>");

        foreach (var a in reiter.Abschnitte)
        {
            if (a.Ueberschrift is not null)
                sb.Append($"<tr><td colspan=\"{Spalten.Length}\" bgcolor=\"#E5E7EB\" style=\"{zelle}background:#E5E7EB;font-weight:bold;font-size:11.5pt\">")
                  .Append(H(a.Ueberschrift)).Append(" <span style=\"font-weight:normal;color:#4B5563\">· ")
                  .Append(H(a.Summen.TextVoll())).Append("</span></td></tr>");
            foreach (var p in a.Punkte)
            {
                var hex = AmpelFarben.Hex(p.Farbe);
                var schrift = AmpelFarben.Anzeige(p.Farbe) == AmpelFarben.Rot ? "#FFFFFF" : "#111827";
                sb.Append("<tr>");
                sb.Append($"<td bgcolor=\"{hex}\" style=\"{zelle}background:{hex};color:{schrift};font-weight:bold;white-space:nowrap\">&#9679; {H(AmpelFarben.Wort(p.Farbe))}</td>");
                sb.Append($"<td style=\"{zelle}font-weight:bold\">{H(Titel(p))}</td>");
                sb.Append($"<td style=\"{zelle}\">{H(p.Stand)}</td>");
                sb.Append($"<td style=\"{zelle}\">{H(p.Wer ?? "")}</td>");
                sb.Append($"<td style=\"{zelle}\">{H(p.Todo ?? "")}</td>");
                sb.Append($"<td style=\"{zelle}white-space:nowrap\">{H(p.Geaendert ?? "")}</td>");
                sb.Append("</tr>");
            }
        }
        sb.Append("</table></div>");
        return sb.ToString();
    }

    /// <summary>
    /// HTML-Text: &amp; &lt; &gt; &quot; ' maskiert, Zeilenumbrueche als &lt;br&gt;. Umlaute bleiben als UTF-8
    /// (WebUtility.HtmlEncode machte aus „ü“ „&amp;#252;“).
    /// </summary>
    private static string H(string s) => s
        .Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;").Replace("'", "&#39;")
        .Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", "<br>");

    // ------------------------------------------------------------------ Unicode-Tabelle

    private static readonly int[] MaxBreite = { 2, 36, 48, 16, 10, 16 };

    /// <summary>
    /// Text mit Rahmenzeichen und Farbpunkten wie im Chat. Spaltenbreiten aus dem Inhalt (mit Obergrenze), lange Texte
    /// umbrochen; Emoji zaehlen zwei Zeichen breit. Im Reiter „Alle“ eine Zeile je Gruppe ueber alle Spalten.
    /// </summary>
    public static string Unicode(AmpelReiter reiter, string stand)
    {
        var kopf = new[] { "", "Titel", "Stand", "wer", "Todo", "geändert" };
        var zeilen = reiter.Abschnitte.SelectMany(a => a.Punkte).Select(Zellen).ToList();

        var w = new int[kopf.Length];
        for (var i = 0; i < w.Length; i++)
        {
            var inhalt = zeilen.Select(z => z[i]).Append(kopf[i])
                .SelectMany(t => t.Replace("\r", "").Split('\n')).Select(Breite).DefaultIfEmpty(0).Max();
            w[i] = Math.Max(Math.Min(inhalt, MaxBreite[i]), Breite(kopf[i]));
            w[i] = Math.Max(w[i], 2);
        }
        var innen = w.Sum(x => x + 2) + w.Length - 1;

        string Linie(char links, char mitte, char rechts) =>
            links + string.Join(mitte, w.Select(x => new string('─', x + 2))) + rechts;

        var sb = new StringBuilder();
        void Zeile(string s) => sb.Append(s).Append('\n');

        Zeile(Kopfzeile(reiter, stand));
        Zeile(Linie('┌', '┬', '┐'));
        Zeilen(kopf);
        var vorher = "kopf";
        var zi = 0;
        foreach (var a in reiter.Abschnitte)
        {
            if (a.Ueberschrift is not null)
            {
                Zeile(Linie('├', '┴', '┤'));
                foreach (var t in Umbrechen($"{a.Ueberschrift} · {a.Summen.TextVoll()}", innen - 2))
                    Zeile("│ " + Auffuellen(t, innen - 2) + " │");
                vorher = "gruppe";
            }
            foreach (var _ in a.Punkte)
            {
                Zeile(vorher == "gruppe" ? Linie('├', '┬', '┤') : Linie('├', '┼', '┤'));
                Zeilen(zeilen[zi++]);
                vorher = "punkt";
            }
        }
        Zeile(vorher == "gruppe" ? Linie('└', '─', '┘') : Linie('└', '┴', '┘'));
        return sb.ToString();

        void Zeilen(string[] zellen)
        {
            var teile = zellen.Select((z, i) => Umbrechen(z, w[i])).ToList();
            var hoehe = teile.Max(t => t.Count);
            for (var r = 0; r < hoehe; r++)
                Zeile("│" + string.Join("│", teile.Select((t, i) => " " + Auffuellen(r < t.Count ? t[r] : "", w[i]) + " ")) + "│");
        }
    }

    private static string[] Zellen(AmpelPunkt p) =>
        new[] { AmpelFarben.Emoji(p.Farbe), Titel(p), p.Stand, p.Wer ?? "", p.Todo ?? "", p.Geaendert ?? "" };

    /// <summary>Bricht an Leerzeichen und Zeilenumbruechen um; zu lange Woerter werden hart geteilt. Nie leer.</summary>
    public static List<string> Umbrechen(string text, int breite)
    {
        var aus = new List<string>();
        foreach (var absatz in text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
        {
            var zeile = "";
            foreach (var wort in absatz.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                var rest = wort;
                while (Breite(rest) > breite)
                {
                    if (zeile.Length > 0) { aus.Add(zeile); zeile = ""; }
                    var (kopf, schwanz) = Teilen(rest, breite);
                    aus.Add(kopf);
                    rest = schwanz;
                }
                if (rest.Length == 0) continue;
                if (zeile.Length == 0) zeile = rest;
                else if (Breite(zeile) + 1 + Breite(rest) <= breite) zeile += " " + rest;
                else { aus.Add(zeile); zeile = rest; }
            }
            aus.Add(zeile);
        }
        // Leere Absaetze am Ende (z. B. abschliessender Umbruch) nicht als eigene Zeilen
        while (aus.Count > 1 && aus[^1].Length == 0) aus.RemoveAt(aus.Count - 1);
        return aus;
    }

    private static (string, string) Teilen(string wort, int breite)
    {
        var e = StringInfo.GetTextElementEnumerator(wort);
        var b = 0;
        var ende = 0;
        while (e.MoveNext())
        {
            var el = (string)e.Current;
            var eb = Breite(el);
            if (b + eb > breite && ende > 0) break;
            b += eb;
            ende = e.ElementIndex + el.Length;
        }
        return (wort[..ende], wort[ende..]);
    }

    private static string Auffuellen(string s, int breite) => s + new string(' ', Math.Max(0, breite - Breite(s)));

    /// <summary>
    /// Anzeigebreite in Zellen einer Festbreitenschrift: je Textelement 1, Emoji und ostasiatische breite Zeichen 2.
    /// </summary>
    public static int Breite(string s)
    {
        var b = 0;
        var e = StringInfo.GetTextElementEnumerator(s);
        while (e.MoveNext())
        {
            var el = (string)e.Current;
            var cp = char.ConvertToUtf32(el, 0);
            b += IstBreit(cp) || el.Contains('️') ? 2 : 1;
        }
        return b;
    }

    private static bool IstBreit(int cp) =>
        cp is >= 0x1100 and <= 0x115F
            or >= 0x2E80 and <= 0xA4CF
            or >= 0xAC00 and <= 0xD7A3
            or >= 0xF900 and <= 0xFAFF
            or >= 0xFE30 and <= 0xFE4F
            or >= 0xFF00 and <= 0xFF60
            or >= 0xFFE0 and <= 0xFFE6
            or >= 0x1F000 and <= 0x1FAFF
            or >= 0x20000 and <= 0x3FFFD
            or 0x231A or 0x231B or 0x23F0 or 0x23F3 or 0x25FD or 0x25FE or 0x2614 or 0x2615
            or 0x26A1 or 0x26AA or 0x26AB or 0x26BD or 0x26BE or 0x26D4 or 0x26EA or 0x26F5 or 0x26FD
            or 0x2705 or 0x270A or 0x270B or 0x2728 or 0x274C or 0x274E or 0x2753 or 0x2754 or 0x2755 or 0x2757
            or 0x2795 or 0x2796 or 0x2797 or 0x27B0 or 0x27BF or 0x2B1B or 0x2B1C or 0x2B50 or 0x2B55;

    // ------------------------------------------------------------------ Markdown

    /// <summary>
    /// Markdown fuer Claude: Kopf mit Stand und Summen, je Punkt eine Tabellenzeile mit Id, darunter der Pflegebefehl.
    /// Im Reiter „Alle“ eine Tabelle je Gruppe unter einer Ueberschrift.
    /// </summary>
    public static string Markdown(AmpelReiter reiter, string stand)
    {
        var sb = new StringBuilder();
        sb.Append("## Ampel ").Append(M(reiter.Name)).Append('\n');
        sb.Append("Stand ").Append(M(stand)).Append(" · ").Append(reiter.Summen.TextVoll()).Append('\n');
        foreach (var a in reiter.Abschnitte)
        {
            sb.Append('\n');
            if (a.Ueberschrift is not null)
                sb.Append("### ").Append(M(a.Ueberschrift)).Append(" (").Append(a.Summen.TextVoll()).Append(")\n\n");
            sb.Append("| Id | Farbe | Titel | Stand | wer | Todo | geändert |\n");
            sb.Append("| --- | --- | --- | --- | --- | --- | --- |\n");
            foreach (var p in a.Punkte)
            {
                var zellen = new[]
                {
                    p.Id, AmpelFarben.Emoji(p.Farbe) + " " + AmpelFarben.Wort(p.Farbe), Titel(p), p.Stand,
                    p.Wer ?? "", p.Todo ?? "", p.Geaendert ?? "",
                };
                sb.Append("| ").Append(string.Join(" | ", zellen.Select(M))).Append(" |\n");
            }
        }
        if (!reiter.AllePunkte.Any()) sb.Append("\n(keine Punkte)\n");
        sb.Append('\n');
        sb.Append("Ändern mit: `ampel.exe setze --id <id> --farbe rot|gelb|gruen|grau --stand \"…\"` ")
          .Append("(Werkzeug `%LOCALAPPDATA%\\AgentMonitor\\werkzeug\\ampel.exe`, aus der Git-Bash: ")
          .Append("`\"$LOCALAPPDATA/AgentMonitor/werkzeug/ampel.exe\" setze --id <id> …`)\n");
        return sb.ToString();
    }

    /// <summary>Zelleninhalt fuer eine Markdown-Tabelle: Pipe maskiert, Zeilenumbruch als Leerzeichen.</summary>
    public static string M(string s) =>
        s.Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ').Replace("|", "\\|").Trim();
}

/// <summary>
/// Zwischenablageformat „HTML Format“ (CF_HTML): Kopf mit Byte-Offsets (UTF-8) auf HTML und Fragment.
/// Die Offsets sind zehnstellig, damit die Kopflaenge nicht von den Zahlen abhaengt.
/// </summary>
public static class CfHtml
{
    public const string FormatName = "HTML Format";

    private const string KopfVorlage =
        "Version:0.9\r\nStartHTML:{0:D10}\r\nEndHTML:{1:D10}\r\nStartFragment:{2:D10}\r\nEndFragment:{3:D10}\r\n";
    private const string Vorne = "<html><head><meta charset=\"utf-8\"></head><body>\r\n<!--StartFragment-->";
    private const string Hinten = "<!--EndFragment-->\r\n</body></html>";

    /// <summary>Vollstaendiger CF_HTML-Inhalt als UTF-8 ohne BOM.</summary>
    public static byte[] Erzeugen(string fragment)
    {
        var utf8 = new UTF8Encoding(false);
        var kopfLaenge = utf8.GetByteCount(string.Format(CultureInfo.InvariantCulture, KopfVorlage, 0, 0, 0, 0));
        var startHtml = kopfLaenge;
        var startFragment = startHtml + utf8.GetByteCount(Vorne);
        var endFragment = startFragment + utf8.GetByteCount(fragment);
        var endHtml = endFragment + utf8.GetByteCount(Hinten);
        var kopf = string.Format(CultureInfo.InvariantCulture, KopfVorlage, startHtml, endHtml, startFragment, endFragment);
        var bytes = utf8.GetBytes(kopf + Vorne + fragment + Hinten);
        if (bytes.Length != endHtml) throw new InvalidOperationException("CF_HTML: Laenge stimmt nicht.");
        return bytes;
    }

    /// <summary>Liest das Fragment ueber die Offsets im Kopf (Probe der Zwischenablage, Tests). Null, wenn der Kopf fehlt.</summary>
    public static string? Fragment(byte[] daten)
    {
        var kopf = Encoding.ASCII.GetString(daten, 0, Math.Min(daten.Length, 200));
        int? Wert(string name)
        {
            var i = kopf.IndexOf(name + ":", StringComparison.Ordinal);
            if (i < 0) return null;
            var s = new string(kopf[(i + name.Length + 1)..].TakeWhile(char.IsDigit).ToArray());
            return int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out var v) ? v : null;
        }
        if (Wert("StartFragment") is not { } a || Wert("EndFragment") is not { } b || a < 0 || b > daten.Length || b < a) return null;
        return Encoding.UTF8.GetString(daten, a, b - a);
    }
}
