using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

// Traegt Shopfloor:Unterhalt:Operations1:Token in appsettings.Production.json ein (Shopfloor Punkt 7b, 04.12.2026).
// Der Token wird verdeckt eingegeben, nie angezeigt und nie protokolliert. Vorher entsteht eine Sicherung daneben.
// Geaendert wird nur dieser eine Wert; der Rest der Datei bleibt zeichengleich (geprueft vor dem Schreiben).

const string StandardPfad = @"\\trch-webapp-bidashboard.trafagch.local\BiDashboard$\appsettings.Production.json";

if (args.Contains("--selbsttest"))
    return TokenDatei.Selbsttest();

var pfad = args.FirstOrDefault(a => !a.StartsWith("--", StringComparison.Ordinal)) ?? StandardPfad;
if (!File.Exists(pfad))
{
    Console.WriteLine($"Datei nicht gefunden: {pfad}");
    Console.WriteLine("Firmennetz oder VPN verbunden? Nichts geaendert.");
    return 2;
}

var roh = File.ReadAllBytes(pfad);
if (args.Contains("--pruefen"))
{
    var vorhanden = TokenDatei.TokenLaenge(TokenDatei.Text(roh).Text);
    Console.WriteLine(vorhanden is { } n ? $"Token ist eingetragen ({n} Zeichen)." : "Kein Token eingetragen.");
    return 0;
}

Console.WriteLine("Operations1-Token fuer das Shopfloor-Board eintragen");
Console.WriteLine($"Datei: {pfad}");
Console.WriteLine("Token einfuegen (Rechtsklick oder Strg+V) und Enter druecken. Die Eingabe wird nicht angezeigt.");
var token = VerdecktLesen("Token: ");
if (token.Length == 0)
{
    Console.WriteLine("Keine Eingabe, nichts geaendert.");
    return 1;
}
var nochmal = VerdecktLesen("Zur Kontrolle noch einmal: ");
if (!string.Equals(token, nochmal, StringComparison.Ordinal))
{
    Console.WriteLine("Die beiden Eingaben stimmen nicht ueberein, nichts geaendert.");
    return 1;
}

string neu;
try
{
    neu = TokenDatei.Setzen(roh, token);
}
catch (InvalidOperationException ex)
{
    Console.WriteLine($"Nicht geaendert: {ex.Message}");
    return 1;
}

var sicherung = $"{pfad}.vor-token-{DateTime.Now:yyyyMMdd-HHmmss}.bak";
File.Copy(pfad, sicherung);
File.WriteAllBytes(pfad, TokenDatei.Bytes(roh, neu));
Console.WriteLine($"Token eingetragen ({token.Length} Zeichen). Sicherung: {Path.GetFileName(sicherung)}");
Console.WriteLine("Die App liest die Datei ohne Neustart neu ein. Der Abruf bleibt aus, bis Shopfloor:Unterhalt:Operations1:Enabled eingeschaltet wird.");
return 0;

static string VerdecktLesen(string frage)
{
    Console.Write(frage);
    var sb = new StringBuilder();
    if (Console.IsInputRedirected)
    {
        var zeile = Console.ReadLine() ?? string.Empty;
        Console.WriteLine();
        return zeile.Trim();
    }
    while (true)
    {
        var k = Console.ReadKey(intercept: true);
        if (k.Key == ConsoleKey.Enter) break;
        if (k.Key == ConsoleKey.Backspace)
        {
            if (sb.Length > 0) { sb.Length--; Console.Write("\b \b"); }
            continue;
        }
        if (!char.IsControl(k.KeyChar))
        {
            sb.Append(k.KeyChar);
            Console.Write('*');
        }
    }
    Console.WriteLine();
    return sb.ToString().Trim();
}

/// <summary>Reine Textfunktionen (ohne Konsole), damit der Selbsttest sie pruefen kann.</summary>
internal static class TokenDatei
{
    private static readonly string[] Weg = ["Shopfloor", "Unterhalt", "Operations1", "Token"];

    public static (string Text, bool Bom) Text(byte[] roh)
    {
        var bom = roh.Length >= 3 && roh[0] == 0xEF && roh[1] == 0xBB && roh[2] == 0xBF;
        return (Encoding.UTF8.GetString(roh, bom ? 3 : 0, roh.Length - (bom ? 3 : 0)), bom);
    }

    public static byte[] Bytes(byte[] alt, string text)
    {
        var bom = Text(alt).Bom;
        var b = Encoding.UTF8.GetBytes(text);
        return bom ? [0xEF, 0xBB, 0xBF, .. b] : b;
    }

    public static int? TokenLaenge(string text)
        => Knoten(JsonNode.Parse(text), Weg) is JsonValue v && v.TryGetValue<string>(out var s) && s.Length > 0 ? s.Length : null;

    private static JsonNode? Knoten(JsonNode? n, IEnumerable<string> weg)
    {
        foreach (var k in weg)
            n = n is JsonObject o && o.TryGetPropertyValue(k, out var x) ? x : null;
        return n;
    }

    /// <summary>Neuer Dateitext mit gesetztem Token; wirft, wenn die Datei nicht eindeutig zu aendern ist.</summary>
    public static string Setzen(byte[] roh, string token)
    {
        if (token.Any(char.IsWhiteSpace))
            throw new InvalidOperationException("Der Token enthaelt Leerzeichen oder Zeilenumbrueche; bitte ohne einfuegen.");
        var (text, _) = Text(roh);
        var alt = JsonNode.Parse(text) ?? throw new InvalidOperationException("Datei ist kein JSON.");
        if (Knoten(alt, ["Shopfloor"]) is not JsonObject)
            throw new InvalidOperationException("Abschnitt Shopfloor fehlt.");
        var nl = text.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        var wert = JsonSerializer.Serialize(token);
        var zeilen = text.Split(nl).ToList();

        string neu;
        if (Knoten(alt, Weg) is JsonValue bisher)
        {
            var alterWert = bisher.ToJsonString();
            var i = EindeutigeZeile(zeilen, z => z.TrimStart().StartsWith("\"Token\"", StringComparison.Ordinal) && z.Contains(alterWert, StringComparison.Ordinal), "bisheriger Token");
            zeilen[i] = zeilen[i].Replace(alterWert, wert, StringComparison.Ordinal);
            neu = string.Join(nl, zeilen);
        }
        else
        {
            // tiefstes vorhandenes Objekt auf dem Weg suchen und den Rest als Block nach seiner oeffnenden Zeile einfuegen
            var tiefe = 1;
            while (tiefe < 3 && Knoten(alt, Weg.Take(tiefe + 1)) is JsonObject) tiefe++;
            var anker = Weg[tiefe - 1];
            var obj = (JsonObject)Knoten(alt, Weg.Take(tiefe))!;
            var i = EindeutigeZeile(zeilen, z => z.Trim() == $"\"{anker}\": {{", $"Zeile \"{anker}\": {{");
            var einzug = zeilen[i][..(zeilen[i].Length - zeilen[i].TrimStart().Length)] + "  ";
            var rest = Weg.Skip(tiefe).ToArray();   // z. B. Unterhalt, Operations1, Token
            var block = new List<string>();
            for (var t = 0; t < rest.Length - 1; t++)
                block.Add($"{einzug}{new string(' ', 2 * t)}\"{rest[t]}\": {{");
            block.Add($"{einzug}{new string(' ', 2 * (rest.Length - 1))}\"{rest[^1]}\": {wert}");
            for (var t = rest.Length - 2; t >= 0; t--)
                block.Add($"{einzug}{new string(' ', 2 * t)}}}");
            if (obj.Count > 0) block[^1] += ",";
            zeilen.InsertRange(i + 1, block);
            neu = string.Join(nl, zeilen);
        }

        // Pruefung vor dem Schreiben: gueltiges JSON, Token gesetzt, alles andere unveraendert
        var nachher = JsonNode.Parse(neu) ?? throw new InvalidOperationException("Ergebnis ist kein JSON.");
        if (Knoten(nachher, Weg)?.GetValue<string>() != token)
            throw new InvalidOperationException("Token nach dem Einfuegen nicht lesbar.");
        if (!JsonNode.DeepEquals(OhneToken(alt), OhneToken(nachher)))
            throw new InvalidOperationException("Ausser dem Token hat sich etwas geaendert.");
        return neu;
    }

    private static JsonNode OhneToken(JsonNode n)
    {
        var c = n.DeepClone();
        if (Knoten(c, Weg.Take(3)) is JsonObject o)
        {
            o.Remove("Token");
            if (o.Count == 0 && Knoten(c, Weg.Take(2)) is JsonObject u) u.Remove("Operations1");
        }
        if (Knoten(c, Weg.Take(2)) is JsonObject un && un.Count == 0 && Knoten(c, Weg.Take(1)) is JsonObject s) s.Remove("Unterhalt");
        return c;
    }

    private static int EindeutigeZeile(List<string> zeilen, Func<string, bool> passt, string was)
    {
        var treffer = zeilen.Select((z, i) => (z, i)).Where(x => passt(x.z)).Select(x => x.i).ToList();
        return treffer.Count == 1 ? treffer[0] : throw new InvalidOperationException($"{was} nicht eindeutig gefunden ({treffer.Count} Treffer).");
    }

    public static int Selbsttest()
    {
        var fehler = 0;
        void Pruefe(string name, bool ok) { Console.WriteLine($"{(ok ? "ok    " : "FEHLER")} {name}"); if (!ok) fehler++; }
        byte[] B(string s) => Encoding.UTF8.GetBytes(s);

        var ohne = "{\r\n  \"Shopfloor\": {\r\n    \"SapKdTerminEnabled\": true\r\n  },\r\n  \"X\": \"ä\"\r\n}";
        var t1 = Setzen(B(ohne), "abc.DEF-123");
        Pruefe("ohne Unterhalt: eingefuegt", TokenLaenge(t1) == 11);
        Pruefe("ohne Unterhalt: CRLF erhalten", !t1.Replace("\r\n", "").Contains('\n'));
        Pruefe("ohne Unterhalt: Rest gleich", t1.Contains("\"SapKdTerminEnabled\": true") && t1.Contains("\"X\": \"ä\""));

        var mitUnterhalt = "{\n  \"Shopfloor\": {\n    \"Unterhalt\": {\n      \"Zeiten\": \"06:50\"\n    }\n  }\n}";
        var t2 = Setzen(B(mitUnterhalt), "tok");
        Pruefe("mit Unterhalt: eingefuegt", TokenLaenge(t2) == 3 && t2.Contains("\"Zeiten\": \"06:50\""));

        var mitToken = "{\n  \"Shopfloor\": {\n    \"Unterhalt\": {\n      \"Operations1\": {\n        \"Token\": \"alt\",\n        \"Enabled\": false\n      }\n    }\n  }\n}";
        var t3 = Setzen(B(mitToken), "neuerToken");
        Pruefe("vorhandener Token ersetzt", TokenLaenge(t3) == 10 && !t3.Contains("\"alt\"") && t3.Contains("\"Enabled\": false"));

        var leeresOps = "{\n  \"Shopfloor\": {\n    \"Unterhalt\": {\n      \"Operations1\": {\n      }\n    }\n  }\n}";
        Pruefe("leeres Operations1: ohne Komma", TokenLaenge(Setzen(B(leeresOps), "t")) == 1);

        var bomText = new byte[] { 0xEF, 0xBB, 0xBF }.Concat(B(ohne)).ToArray();
        Pruefe("BOM bleibt", Bytes(bomText, Setzen(bomText, "x"))[0] == 0xEF);

        bool Wirft(Func<string> f) { try { f(); return false; } catch (InvalidOperationException) { return true; } }
        Pruefe("Leerzeichen im Token abgelehnt", Wirft(() => Setzen(B(ohne), "a b")));
        Pruefe("ohne Shopfloor abgelehnt", Wirft(() => Setzen(B("{\n  \"A\": 1\n}"), "t")));
        Pruefe("Anfuehrungszeichen sicher kodiert", TokenLaenge(Setzen(B(ohne), "a\"b\\c")) == 5);

        Console.WriteLine(fehler == 0 ? "Selbsttest bestanden." : $"Selbsttest: {fehler} Fehler.");
        return fehler == 0 ? 0 : 1;
    }
}
