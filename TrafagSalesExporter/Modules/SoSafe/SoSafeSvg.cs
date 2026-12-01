using System.Globalization;
using System.Net;
using System.Text;

namespace TrafagSalesExporter.Modules.SoSafe;

/// <summary>
/// Schlanke SVG-Diagramme fuer die SoSafe-Seite, wie die uebrigen Dashboard-Grafiken von Hand gezeichnet (keine Bibliothek).
/// Eine y-Achse je Diagramm, duenne Marken, zurueckhaltendes Raster, Tooltip ueber &lt;title&gt;, Farben ueber CSS-Klassen
/// (sosafe.css, hell/dunkel), Texte in Textfarbe.
/// </summary>
public static class SoSafeSvg
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    private static string F(double v) => v.ToString("0.##", Inv);
    private static string E(string s) => WebUtility.HtmlEncode(s);
    public static string Pct(double? v) => v is null ? "–" : (v.Value * 100).ToString("0.0", CultureInfo.GetCultureInfo("de-CH")) + " %";
    public static string N(int v) => v.ToString("N0", CultureInfo.GetCultureInfo("de-CH"));

    private static double Oben(double max)
    {
        if (max <= 0) return 1;
        var basis = Math.Pow(10, Math.Floor(Math.Log10(max)));
        foreach (var f in new[] { 1, 1.5, 2, 2.5, 3, 4, 5, 6, 8, 10 })
            if (f * basis >= max * 1.05) return f * basis;
        return 10 * basis;
    }

    /// <summary>Obergrenze fuer Mengen: vier gleiche, ganzzahlige Schritte.</summary>
    private static double ObenGanz(double max)
    {
        var schritt = Oben(Math.Max(1, max) / 4);
        schritt = Math.Max(1, Math.Ceiling(schritt));
        while (schritt * 4 < max) schritt++;
        return schritt * 4;
    }

    private static void Raster(StringBuilder sb, double x0, double x1, double y0, double y1, double max, Func<double, string> fmt, int linien = 4)
    {
        for (var i = 0; i <= linien; i++)
        {
            var v = max * i / linien;
            var y = y1 - (y1 - y0) * i / linien;
            sb.Append($"<line class=\"ss-grid\" x1=\"{F(x0)}\" x2=\"{F(x1)}\" y1=\"{F(y)}\" y2=\"{F(y)}\"/>");
            sb.Append($"<text class=\"ss-ax\" x=\"{F(x0 - 6)}\" y=\"{F(y + 4)}\" text-anchor=\"end\">{E(fmt(v))}</text>");
        }
    }

    /// <summary>Linie (z. B. Klickrate je Woche). Werte null = Luecke.</summary>
    public static string Linie(IReadOnlyList<(string Label, double? Wert, string Tooltip)> punkte, Func<double, string> fmt, int jedesNteLabel = 2)
    {
        const double w = 900, h = 230, l = 56, r = 30, t = 12, b = 30;
        var max = Oben(punkte.Where(p => p.Wert is not null).Select(p => p.Wert!.Value).DefaultIfEmpty(0).Max());
        var sb = new StringBuilder($"<svg class=\"ss-chart\" viewBox=\"0 0 {w} {h}\" role=\"img\">");
        Raster(sb, l, w - r, t, h - b, max, fmt);
        var n = Math.Max(1, punkte.Count);
        double X(int i) => l + (w - l - r) * (n == 1 ? 0.5 : (double)i / (n - 1));
        double Y(double v) => h - b - (h - b - t) * v / max;
        var pfad = new StringBuilder();
        var offen = false;
        for (var i = 0; i < punkte.Count; i++)
        {
            if (punkte[i].Wert is not { } v) { offen = false; continue; }
            pfad.Append(offen ? " L" : " M").Append(F(X(i))).Append(' ').Append(F(Y(v)));
            offen = true;
        }
        if (pfad.Length > 0)
            sb.Append($"<path class=\"ss-line\" d=\"{pfad.ToString().Trim()}\"/>");
        for (var i = 0; i < punkte.Count; i++)
        {
            if ((punkte.Count - 1 - i) % jedesNteLabel == 0)
                sb.Append($"<text class=\"ss-ax\" x=\"{F(X(i))}\" y=\"{F(h - 10)}\" text-anchor=\"middle\">{E(punkte[i].Label)}</text>");
            if (punkte[i].Wert is { } v)
                sb.Append($"<circle class=\"ss-dot\" cx=\"{F(X(i))}\" cy=\"{F(Y(v))}\" r=\"3\"><title>{E(punkte[i].Tooltip)}</title></circle>");
        }
        return sb.Append("</svg>").ToString();
    }

    /// <summary>Saeulen, je Saeule zwei gestapelte Teile (unten Reihe A, oben Reihe B, 2 px Abstand), Legende oben.</summary>
    public static string Gestapelt(IReadOnlyList<(string Label, int A, int B, string Tooltip)> werte, string nameA, string nameB, int jedesNteLabel = 2)
    {
        const double w = 900, h = 230, l = 56, r = 12, t = 30, b = 30;
        var max = ObenGanz(werte.Select(x => (double)(x.A + x.B)).DefaultIfEmpty(0).Max());
        var sb = new StringBuilder($"<svg class=\"ss-chart\" viewBox=\"0 0 {w} {h}\" role=\"img\">");
        Legende(sb, l, 14, [(nameA, "ss-a"), (nameB, "ss-b")]);
        Raster(sb, l, w - r, t, h - b, max, v => N((int)Math.Round(v)));
        var n = Math.Max(1, werte.Count);
        var slot = (w - l - r) / n;
        var bw = Math.Max(2, slot * 0.62);
        double H(int v) => (h - b - t) * v / max;
        for (var i = 0; i < werte.Count; i++)
        {
            var x = l + slot * i + (slot - bw) / 2;
            var ya = h - b - H(werte[i].A);
            sb.Append($"<g><title>{E(werte[i].Tooltip)}</title>");
            if (werte[i].A > 0)
                sb.Append($"<rect class=\"ss-a\" x=\"{F(x)}\" y=\"{F(ya)}\" width=\"{F(bw)}\" height=\"{F(H(werte[i].A))}\" rx=\"1\"/>");
            if (werte[i].B > 0)
            {
                var hb = H(werte[i].B);
                var yb = ya - hb - (werte[i].A > 0 ? 2 : 0);
                sb.Append($"<rect class=\"ss-b\" x=\"{F(x)}\" y=\"{F(yb)}\" width=\"{F(bw)}\" height=\"{F(Math.Max(0.5, hb))}\" rx=\"1\"/>");
            }
            sb.Append($"<rect class=\"ss-hit\" x=\"{F(l + slot * i)}\" y=\"{F(t)}\" width=\"{F(slot)}\" height=\"{F(h - b - t)}\"/></g>");
            if ((werte.Count - 1 - i) % jedesNteLabel == 0)
                sb.Append($"<text class=\"ss-ax\" x=\"{F(l + slot * i + slot / 2)}\" y=\"{F(h - 10)}\" text-anchor=\"middle\">{E(werte[i].Label)}</text>");
        }
        return sb.Append("</svg>").ToString();
    }

    /// <summary>Einfache Saeulen (z. B. Personen nach Anzahl Fehlklicks), Wert ueber der Saeule.</summary>
    public static string Saeulen(IReadOnlyList<(string Label, int Wert, string Tooltip)> werte)
    {
        const double w = 440, h = 220, l = 44, r = 10, t = 16, b = 30;
        var max = ObenGanz(werte.Select(x => (double)x.Wert).DefaultIfEmpty(0).Max());
        var sb = new StringBuilder($"<svg class=\"ss-chart\" viewBox=\"0 0 {w} {h}\" role=\"img\">");
        Raster(sb, l, w - r, t, h - b, max, v => N((int)Math.Round(v)));
        var n = Math.Max(1, werte.Count);
        var slot = (w - l - r) / n;
        var bw = slot * 0.55;
        for (var i = 0; i < werte.Count; i++)
        {
            var hh = (h - b - t) * werte[i].Wert / max;
            var x = l + slot * i + (slot - bw) / 2;
            sb.Append($"<g><title>{E(werte[i].Tooltip)}</title><rect class=\"ss-a\" x=\"{F(x)}\" y=\"{F(h - b - hh)}\" width=\"{F(bw)}\" height=\"{F(hh)}\" rx=\"1\"/>");
            sb.Append($"<rect class=\"ss-hit\" x=\"{F(l + slot * i)}\" y=\"{F(t)}\" width=\"{F(slot)}\" height=\"{F(h - b - t)}\"/></g>");
            sb.Append($"<text class=\"ss-val\" x=\"{F(x + bw / 2)}\" y=\"{F(h - b - hh - 4)}\" text-anchor=\"middle\">{N(werte[i].Wert)}</text>");
            sb.Append($"<text class=\"ss-ax\" x=\"{F(x + bw / 2)}\" y=\"{F(h - 10)}\" text-anchor=\"middle\">{E(werte[i].Label)}</text>");
        }
        return sb.Append("</svg>").ToString();
    }

    /// <summary>Waagrechte Balken, absteigend wie uebergeben; Beschriftung links (gekuerzt, voller Text im Tooltip), Wert rechts.</summary>
    public static string Balken(IReadOnlyList<(string Label, double Wert, string WertText, string Tooltip)> werte, int labelZeichen = 40)
    {
        const double w = 1200, l = 330, r = 80, zeile = 24, t = 6;
        var h = t * 2 + zeile * Math.Max(1, werte.Count);
        var max = Oben(werte.Select(x => x.Wert).DefaultIfEmpty(0).Max());
        var sb = new StringBuilder($"<svg class=\"ss-chart\" viewBox=\"0 0 {w} {F(h)}\" role=\"img\">");
        sb.Append($"<line class=\"ss-axis\" x1=\"{l}\" x2=\"{l}\" y1=\"{t}\" y2=\"{F(h - t)}\"/>");
        for (var i = 0; i < werte.Count; i++)
        {
            var y = t + zeile * i;
            var bw = (w - l - r) * werte[i].Wert / max;
            var label = werte[i].Label.Length > labelZeichen ? werte[i].Label[..(labelZeichen - 1)] + "…" : werte[i].Label;
            sb.Append($"<g><title>{E(werte[i].Tooltip)}</title>");
            sb.Append($"<text class=\"ss-lbl\" x=\"{l - 8}\" y=\"{F(y + zeile / 2 + 4)}\" text-anchor=\"end\">{E(label)}</text>");
            sb.Append($"<rect class=\"ss-a\" x=\"{l + 1}\" y=\"{F(y + 5)}\" width=\"{F(Math.Max(0.5, bw))}\" height=\"{F(zeile - 10)}\" rx=\"1\"/>");
            sb.Append($"<text class=\"ss-val\" x=\"{F(l + 1 + bw + 6)}\" y=\"{F(y + zeile / 2 + 4)}\">{E(werte[i].WertText)}</text>");
            sb.Append($"<rect class=\"ss-hit\" x=\"0\" y=\"{F(y)}\" width=\"{w}\" height=\"{zeile}\"/></g>");
        }
        return sb.Append("</svg>").ToString();
    }

    /// <summary>Heatmap Wochentag x Stunde, ein Farbton von hell nach dunkel.</summary>
    public static string Heatmap(int[,] werte)
    {
        string[] tage = ["Mo", "Di", "Mi", "Do", "Fr", "Sa", "So"];
        const double l = 28, t = 4, zelle = 18, zh = 18;
        var w = l + 24 * zelle + 8;
        var h = t + 7 * zh + 24;
        var max = 0;
        foreach (var v in werte) max = Math.Max(max, v);
        var sb = new StringBuilder($"<svg class=\"ss-chart\" viewBox=\"0 0 {F(w)} {F(h)}\" role=\"img\">");
        for (var d = 0; d < 7; d++)
        {
            sb.Append($"<text class=\"ss-ax\" x=\"{F(l - 6)}\" y=\"{F(t + zh * d + zh / 2 + 4)}\" text-anchor=\"end\">{tage[d]}</text>");
            for (var s = 0; s < 24; s++)
            {
                var v = werte[d, s];
                var op = v == 0 || max == 0 ? 0 : 0.15 + 0.85 * v / max;
                sb.Append($"<rect class=\"{(v == 0 ? "ss-heat0" : "ss-heat")}\" x=\"{F(l + zelle * s + 1)}\" y=\"{F(t + zh * d + 1)}\" width=\"{F(zelle - 2)}\" height=\"{F(zh - 2)}\" rx=\"2\" style=\"fill-opacity:{F(op == 0 ? 1 : op)}\"><title>{tage[d]} {s:00}–{(s + 1) % 24:00} Uhr: {N(v)} Fehlklicks</title></rect>");
            }
        }
        for (var s = 0; s < 24; s += 3)
            sb.Append($"<text class=\"ss-ax\" x=\"{F(l + zelle * s + zelle / 2)}\" y=\"{F(h - 6)}\" text-anchor=\"middle\">{s:00}</text>");
        return sb.Append("</svg>").ToString();
    }

    private static void Legende(StringBuilder sb, double x, double y, IEnumerable<(string Name, string Klasse)> reihen)
    {
        foreach (var (name, klasse) in reihen)
        {
            sb.Append($"<rect class=\"{klasse}\" x=\"{F(x)}\" y=\"{F(y - 9)}\" width=\"10\" height=\"10\" rx=\"2\"/>");
            sb.Append($"<text class=\"ss-lbl\" x=\"{F(x + 15)}\" y=\"{F(y)}\">{E(name)}</text>");
            x += 22 + name.Length * 7;
        }
    }
}
