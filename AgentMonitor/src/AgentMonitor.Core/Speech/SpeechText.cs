using System.Text;
using System.Text.RegularExpressions;

namespace AgentMonitor.Core.Speech;

/// <summary>
/// Macht aus der letzten Antwort von Claude einen kurzen Sprechtext (Vorlesen seit 27.11.2026).
/// Vorrang hat die Zeile, die mit dem Lautsprecher-Zeichen beginnt (Claude schreibt sie auf Anweisung
/// in ~/.claude/CLAUDE.md ans Ende jeder Antwort). Fehlt sie, wird der erste Textabsatz genommen,
/// ohne Markdown, Code und Tabellen, auf eine Hoechstlaenge gekuerzt.
/// </summary>
public static class SpeechText
{
    /// <summary>Lautsprecher-Zeichen U+1F50A, mit dem die Sprechzeile beginnt.</summary>
    public const string Marker = "\U0001F50A";

    public const int DefaultMaxChars = 300;

    public static string? Extract(string? message, int maxChars = DefaultMaxChars)
    {
        if (string.IsNullOrWhiteSpace(message)) return null;
        var lines = message.Replace("\r\n", "\n").Split('\n');

        // 1. Letzte Lautsprecher-Zeile (auch mit Markdown davor, z. B. "> 🔊" oder "**🔊**").
        for (var i = lines.Length - 1; i >= 0; i--)
        {
            var l = lines[i].Trim().TrimStart('>', '*', '_', '-', ' ');
            if (!l.StartsWith(Marker, StringComparison.Ordinal)) continue;
            var t = Clean(l[Marker.Length..]);
            if (t.Length > 0) return Cut(t, maxChars);
        }

        // 2. Erster Absatz mit Fliesstext (keine Codebloecke, Tabellen, Ueberschriften allein).
        var para = new StringBuilder();
        var inCode = false;
        foreach (var raw in lines)
        {
            var line = raw.Trim();
            if (line.StartsWith("```", StringComparison.Ordinal)) { inCode = !inCode; if (para.Length > 0) break; continue; }
            if (inCode) continue;
            if (line.Length == 0) { if (para.Length > 0) break; continue; }
            if (line.StartsWith('|') || line.StartsWith('┌') || line.StartsWith('│') || line.StartsWith('├') || line.StartsWith('└'))
            {
                if (para.Length > 0) break;
                continue;
            }
            if (line.StartsWith('#') && para.Length == 0) continue; // Ueberschrift allein ist kein Inhalt
            para.Append(line).Append(' ');
        }
        var text = Clean(para.ToString());
        return text.Length == 0 ? null : Cut(text, maxChars);
    }

    /// <summary>Entfernt Markdown-Zeichen, Code, Links und Emojis, die vorgelesen nur stoeren.</summary>
    public static string Clean(string s)
    {
        s = Regex.Replace(s, @"`([^`]*)`", "$1");                    // Inline-Code: Inhalt behalten
        s = Regex.Replace(s, @"\[([^\]]+)\]\([^)]*\)", "$1");        // [Text](Link) -> Text
        s = Regex.Replace(s, @"https?://\S+", "");                    // nackte Links
        s = Regex.Replace(s, @"(\*\*|__|\*|~~)", "");                 // Hervorhebungen
        s = Regex.Replace(s, @"^\s*([-*+]|\d+\.)\s+", "");            // Aufzaehlungszeichen am Anfang
        s = Regex.Replace(s, @"^\s*#+\s*", "");                       // Ueberschrift-Zeichen
        // Emojis und Bildzeichen (Surrogate-Paare, Variation Selector) entfernen
        var sb = new StringBuilder(s.Length);
        for (var i = 0; i < s.Length; i++)
        {
            var c = s[i];
            if (char.IsHighSurrogate(c) && i + 1 < s.Length && char.IsLowSurrogate(s[i + 1])) { i++; continue; }
            if (c is '️' or '‍') continue;
            if (c >= '☀' && c <= '➿') continue; // Symbole wie ☀ ✅ ❌
            if (c >= '←' && c <= '⇿') { sb.Append(' '); continue; } // Pfeile
            sb.Append(c);
        }
        return Regex.Replace(sb.ToString(), @"\s+", " ").Trim().TrimStart(':', '-', ' ').Trim();
    }

    /// <summary>Kuerzt am letzten Satz- oder Wortende vor der Grenze.</summary>
    public static string Cut(string s, int maxChars)
    {
        if (maxChars <= 0 || s.Length <= maxChars) return s;
        var cut = s[..maxChars];
        var end = cut.LastIndexOfAny(['.', '!', '?']);
        if (end >= maxChars / 2) return cut[..(end + 1)];
        var sp = cut.LastIndexOf(' ');
        return (sp > 0 ? cut[..sp] : cut).TrimEnd(',', ';', ':') + " …";
    }
}
