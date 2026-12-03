using System.Text;
using System.Text.RegularExpressions;
using AgentMonitor.Core.Ampel;

namespace AgentMonitor.Tests;

/// <summary>Ampel 1.4.2: Reiter je Gruppe, Kopieren als HTML (CF_HTML), Unicode-Tabelle und Markdown. Inhalte erfunden.</summary>
public class AmpelExportTests
{
    private const string Beispiel = """
        { "version": 1,
          "geaendert": "2026-12-03 08:50",
          "gruppen": [
            { "name": "Garten", "punkte": [
              { "id": "g1", "farbe": "gruen", "titel": "Rasen mähen", "stand": "erledigt", "geaendert": "2026-12-01 09:00" },
              { "id": "g2", "farbe": "gelb", "titel": "Hecke", "stand": "halb", "wer": "Robo", "todo": "7" },
              { "id": "g3", "farbe": "rot", "titel": "Zaun", "stand": "kaputt" } ] },
            { "name": "Leer", "punkte": [] },
            { "name": "Keller", "punkte": [
              { "id": "k1", "farbe": "grau", "titel": "Licht", "stand": "wartet" },
              { "id": "k2", "farbe": "rot", "titel": "Pumpe", "stand": "läuft nicht" } ] },
            { "name": "Garten", "punkte": [
              { "id": "g4", "farbe": "rot", "titel": "Tor", "stand": "klemmt" } ] } ] }
        """;

    private static AmpelDatei Datei(string json = Beispiel)
    {
        var e = AmpelStore.Parse(json);
        Assert.Equal(AmpelLadeStatus.Ok, e.Status);
        return e.Datei!;
    }

    private static AmpelPunkt P(string id, string farbe, string titel, string stand = "", string? wer = null, string? todo = null) =>
        new() { Id = id, Farbe = farbe, Titel = titel, Stand = stand, Wer = wer, Todo = todo, Geaendert = "2026-12-03 07:15" };

    private static AmpelReiter Reiter(params AmpelPunkt[] punkte)
    {
        var d = new AmpelDatei { Gruppen = { new AmpelGruppe { Name = "Werkstatt", Punkte = punkte.ToList() } } };
        return AmpelReiterBau.Aufbauen(d)[1];
    }

    // ------------------------------------------------------------------ Reiter

    [Fact]
    public void Reiter_Alle_zuerst_dann_je_Gruppe_mit_Summen_leere_weg_gleiche_Namen_zusammen()
    {
        var reiter = AmpelReiterBau.Aufbauen(Datei());

        Assert.Equal(new[] { "Alle", "Garten", "Keller" }, reiter.Select(r => r.Name));
        Assert.True(reiter[0].IstAlle);
        Assert.Null(reiter[0].Schluessel);
        Assert.Equal(new AmpelSummen(3, 1, 1, 1), reiter[0].Summen);
        Assert.Equal(new AmpelSummen(2, 1, 1, 0), reiter[1].Summen); // zweite Gruppe „Garten“ zusammengelegt
        Assert.Equal(new AmpelSummen(1, 0, 0, 1), reiter[2].Summen);

        // Gruppenreiter: ein Abschnitt ohne Ueberschrift, sortiert rot, gelb, grau, gruen, sonst Dateireihenfolge
        var garten = Assert.Single(reiter[1].Abschnitte);
        Assert.Null(garten.Ueberschrift);
        Assert.Equal(new[] { "g3", "g4", "g2", "g1" }, garten.Punkte.Select(p => p.Id));
        Assert.Equal(new[] { "k2", "k1" }, reiter[2].AllePunkte.Select(p => p.Id));

        // „Alle“: je Gruppe ein Abschnitt mit Ueberschrift und Gruppensummen
        Assert.Equal(new[] { "Garten", "Keller" }, reiter[0].Abschnitte.Select(a => a.Ueberschrift));
        Assert.Equal(6, reiter[0].AllePunkte.Count());
    }

    [Fact]
    public void Ohne_Datei_nur_Reiter_Alle_ohne_Punkte()
    {
        var reiter = AmpelReiterBau.Aufbauen(null);
        var alle = Assert.Single(reiter);
        Assert.True(alle.IstAlle);
        Assert.Equal(0, alle.Summen.Gesamt);
        Assert.Contains("0 rot · 0 gelb · 0 grün · 0 grau", AmpelExport.Unicode(alle, "x"));
    }

    [Fact]
    public void Auswahl_bleibt_beim_Neuladen_und_faellt_auf_Alle_wenn_Gruppe_verschwindet()
    {
        var reiter = AmpelReiterBau.Aufbauen(Datei());
        Assert.Equal("Keller", AmpelReiterBau.Waehlen(reiter, "Keller").Name);
        Assert.True(AmpelReiterBau.Waehlen(reiter, null).IstAlle);

        // Keller verschwindet (alle Punkte entfernt)
        var d = Datei();
        d.Gruppen.RemoveAll(g => g.Name == "Keller");
        var neu = AmpelReiterBau.Aufbauen(d);
        Assert.True(AmpelReiterBau.Waehlen(neu, "Keller").IstAlle);
        Assert.Equal("Garten", AmpelReiterBau.Waehlen(neu, "Garten").Name);

        // Eine Gruppe, die „Alle“ heisst, kollidiert nicht mit dem Reiter „Alle“
        var mitAlle = AmpelReiterBau.Aufbauen(new AmpelDatei { Gruppen = { new AmpelGruppe { Name = "Alle", Punkte = { P("a1", "rot", "x") } } } });
        Assert.Equal(2, mitAlle.Count);
        Assert.False(AmpelReiterBau.Waehlen(mitAlle, "Alle").IstAlle);
    }

    // ------------------------------------------------------------------ CF_HTML

    [Fact]
    public void CfHtml_Offsets_sind_Bytes_in_UTF8_und_treffen_Fragment_genau()
    {
        var fragment = "<p>Größe ändern · Übermaß 🔴 „Zitat“</p>";
        var daten = CfHtml.Erzeugen(fragment);

        Assert.False(daten.Length >= 3 && daten[0] == 0xEF && daten[1] == 0xBB && daten[2] == 0xBF, "kein BOM");
        var kopf = Encoding.ASCII.GetString(daten, 0, 120);
        int Wert(string name) => int.Parse(Regex.Match(kopf, name + @":(\d{10})\r\n").Groups[1].Value);
        Assert.StartsWith("Version:0.9\r\n", kopf);
        int sh = Wert("StartHTML"), eh = Wert("EndHTML"), sf = Wert("StartFragment"), ef = Wert("EndFragment");

        Assert.Equal(daten.Length, eh);
        Assert.Equal(fragment, Encoding.UTF8.GetString(daten, sf, ef - sf));
        Assert.StartsWith("<html>", Encoding.UTF8.GetString(daten, sh, 6));
        Assert.EndsWith("</html>", Encoding.UTF8.GetString(daten, sh, eh - sh));
        Assert.EndsWith("<!--StartFragment-->", Encoding.UTF8.GetString(daten, 0, sf));
        Assert.StartsWith("<!--EndFragment-->", Encoding.UTF8.GetString(daten, ef, eh - ef));
        // Umlaute und Emoji: Byte- und Zeichenzahl unterscheiden sich, Offsets muessen Bytes sein
        Assert.NotEqual(fragment.Length, ef - sf);
        Assert.Equal(fragment, CfHtml.Fragment(daten));
    }

    [Fact]
    public void Html_hat_Kopfzeile_Farben_alle_Punkte_und_maskiert_Sonderzeichen()
    {
        var alle = AmpelReiterBau.Aufbauen(Datei())[0];
        var html = AmpelExport.Html(alle, "2026-12-03 08:50");

        Assert.Contains("Ampel Alle · Stand 2026-12-03 08:50 · 3 rot · 1 gelb · 1 grün · 1 grau", html);
        foreach (var t in new[] { "Rasen mähen", "Hecke", "Zaun", "Tor", "Licht", "Pumpe", "läuft nicht", "Robo" })
            Assert.Contains(t, html);
        foreach (var hex in new[] { "#EF4444", "#FACC15", "#22C55E", "#8B909C" })
            Assert.Contains($"background:{hex}", html);
        Assert.Equal(6 + 1 + 2, Regex.Matches(html, "<tr>").Count); // Punkte, Kopf, zwei Gruppenzeilen
        Assert.Contains("colspan=\"6\"", html);
        Assert.Contains(">Garten <span", html);

        var boese = Reiter(P("x1", "rot", "A <b> & \"C\"", "Zeile 1\nZeile 2"));
        var h2 = AmpelExport.Html(boese, "s");
        Assert.Contains("A &lt;b&gt; &amp; &quot;C&quot;", h2);
        Assert.Contains("Zeile 1<br>Zeile 2", h2);
        Assert.DoesNotContain("<b>", h2);
        Assert.DoesNotContain("colspan", h2); // Gruppenreiter ohne Gruppenzeile
    }

    // ------------------------------------------------------------------ Unicode-Tabelle

    [Fact]
    public void Unicode_Tabelle_ist_geschlossen_gleich_breit_und_bricht_lange_Texte_um()
    {
        var langerStand = string.Join(" ", Enumerable.Repeat("Bestellung bestätigt", 8)) + " Wortohneendeundohneleerzeichenwirdhartgeteiltweilerzulangist";
        var r = Reiter(P("w1", "gelb", "Bohrmaschine", langerStand, "Robo", "3"), P("w2", "gruen", "Säge", "fertig"), P("w3", "fremd", "Leim", ""));
        var text = AmpelExport.Unicode(r, "2026-12-03 08:50");
        var zeilen = text.TrimEnd('\n').Split('\n');

        Assert.Equal("Ampel Werkstatt · Stand 2026-12-03 08:50 · 0 rot · 1 gelb · 1 grün · 1 grau", zeilen[0]);
        var tabelle = zeilen.Skip(1).ToArray();
        Assert.StartsWith("┌", tabelle[0]);
        Assert.EndsWith("┐", tabelle[0]);
        Assert.StartsWith("└", tabelle[^1]);
        Assert.EndsWith("┘", tabelle[^1]);
        var breite = AmpelExport.Breite(tabelle[0]);
        foreach (var z in tabelle)
        {
            Assert.Equal(breite, AmpelExport.Breite(z));
            Assert.True(z[0] is '┌' or '│' or '├' or '└', z);
            Assert.True(z[^1] is '┐' or '│' or '┤' or '┘', z);
        }
        Assert.Contains("│ \U0001F7E1 │ Bohrmaschine", text);
        Assert.Contains("⚪", text); // unbekannte Farbe als grau
        // umbrochen: der lange Stand steht auf mehreren Zeilen, keine Zeile sprengt die Spalte
        Assert.True(tabelle.Count(z => z.Contains("Bestellung")) >= 3);
        Assert.Contains("Wortohneendeundohneleerzeichen", text.Replace("\n", "").Replace("│", "").Replace(" ", ""));
        // Zeilen zwischen den Punkten
        Assert.Equal(3, tabelle.Count(z => z.StartsWith("├")));
    }

    [Fact]
    public void Unicode_Alle_mit_Gruppenzeile_ueber_alle_Spalten()
    {
        var alle = AmpelReiterBau.Aufbauen(Datei())[0];
        var zeilen = AmpelExport.Unicode(alle, "s").TrimEnd('\n').Split('\n').Skip(1).ToArray();
        var breite = AmpelExport.Breite(zeilen[0]);
        Assert.All(zeilen, z => Assert.Equal(breite, AmpelExport.Breite(z)));
        var i = Array.FindIndex(zeilen, z => z.StartsWith("│ Garten · 2 rot"));
        Assert.True(i > 0);
        Assert.Contains('┴', zeilen[i - 1]);
        Assert.Contains('┬', zeilen[i + 1]);
        Assert.Contains(zeilen, z => z.StartsWith("│ Keller · 1 rot"));
    }

    [Fact]
    public void Umbrechen_teilt_an_Woertern_und_hart_und_zaehlt_Emoji_doppelt()
    {
        Assert.Equal(new[] { "eins zwei", "drei" }, AmpelExport.Umbrechen("eins zwei drei", 9));
        Assert.Equal(new[] { "abcde", "fgh" }, AmpelExport.Umbrechen("abcdefgh", 5));
        Assert.Equal(new[] { "a", "b" }, AmpelExport.Umbrechen("a\nb", 10));
        Assert.Equal(new[] { "" }, AmpelExport.Umbrechen("", 10));
        Assert.Equal(2, AmpelExport.Breite("\U0001F534"));
        Assert.Equal(2, AmpelExport.Breite("⚪"));
        Assert.Equal(5, AmpelExport.Breite("Größe"));
    }

    // ------------------------------------------------------------------ Markdown

    [Fact]
    public void Markdown_mit_Ids_Summen_Hinweis_und_maskierten_Pipes()
    {
        var r = Reiter(P("w-7", "rot", "A|B", "Teil 1 | Teil 2\nweiter", "Robo", "12"));
        var md = AmpelExport.Markdown(r, "2026-12-03 08:50");
        var zeilen = md.Split('\n');

        Assert.Equal("## Ampel Werkstatt", zeilen[0]);
        Assert.Equal("Stand 2026-12-03 08:50 · 1 rot · 0 gelb · 0 grün · 0 grau", zeilen[1]);
        Assert.Contains("| Id | Farbe | Titel | Stand | wer | Todo | geändert |", md);
        Assert.Contains("| w-7 | \U0001F534 rot | A\\|B | Teil 1 \\| Teil 2 weiter | Robo | 12 | 2026-12-03 07:15 |", md);
        // jede Tabellenzeile hat genau 8 unmaskierte Pipes (7 Spalten)
        foreach (var z in zeilen.Where(z => z.StartsWith("| ")))
            Assert.Equal(8, Regex.Matches(z, @"(?<!\\)\|").Count);
        Assert.Contains("ampel.exe setze --id <id> --farbe rot|gelb|gruen|grau --stand \"…\"", md);
        Assert.Contains("%LOCALAPPDATA%\\AgentMonitor\\werkzeug\\ampel.exe", md);
        Assert.Contains("Git-Bash", md);
    }

    [Fact]
    public void Markdown_Alle_eine_Tabelle_je_Gruppe_mit_allen_Ids()
    {
        var alle = AmpelReiterBau.Aufbauen(Datei())[0];
        var md = AmpelExport.Markdown(alle, "2026-12-03 08:50");
        Assert.Contains("### Garten (2 rot · 1 gelb · 1 grün · 0 grau)", md);
        Assert.Contains("### Keller (1 rot · 0 gelb · 0 grün · 1 grau)", md);
        foreach (var id in new[] { "g1", "g2", "g3", "g4", "k1", "k2" })
            Assert.Contains($"| {id} | ", md);
        Assert.True(md.IndexOf("| g3 |", StringComparison.Ordinal) < md.IndexOf("| g1 |", StringComparison.Ordinal)); // rot vor gruen
    }

    [Fact]
    public void Stand_aus_Datei_sonst_Uhrzeit()
    {
        Assert.Equal("2026-12-03 08:50", AmpelExport.Stand(Datei(), new DateTime(2026, 12, 4, 9, 0, 0)));
        Assert.Equal("2026-12-04 09:00", AmpelExport.Stand(new AmpelDatei(), new DateTime(2026, 12, 4, 9, 0, 0)));
    }
}
