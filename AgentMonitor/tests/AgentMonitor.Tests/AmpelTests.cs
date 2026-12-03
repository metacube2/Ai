using System.Text;
using AgentMonitor.Core.Ampel;

namespace AgentMonitor.Tests;

/// <summary>Ampel (seit 03.12.2026): Datei, Sortierung, Summen, Pflegebefehle. Alle Inhalte erfunden.</summary>
public class AmpelTests : IDisposable
{
    private readonly string _ordner = Path.Combine(Path.GetTempPath(), "ampeltest_" + Guid.NewGuid().ToString("N"));
    private string Pfad => Path.Combine(_ordner, "ampel.json");
    private DateTime _jetzt = new(2026, 12, 3, 8, 50, 0);

    public void Dispose()
    {
        try { Directory.Delete(_ordner, recursive: true); } catch (Exception) { }
    }

    private (int Code, string Aus, string Fehler) Lauf(params string[] args)
    {
        var aus = new StringWriter();
        var fehler = new StringWriter();
        var code = AmpelCommands.Run(args, Pfad, () => _jetzt, aus, fehler);
        return (code, aus.ToString(), fehler.ToString());
    }

    private AmpelDatei Datei()
    {
        var e = AmpelStore.Laden(Pfad);
        Assert.Equal(AmpelLadeStatus.Ok, e.Status);
        return e.Datei!;
    }

    private const string Beispiel = """
        { "version": 1,
          "geaendert": "2026-12-01 10:00",
          "gruppen": [
            { "name": "Garten", "punkte": [
              { "id": "g1", "farbe": "gruen", "titel": "Rasen mähen", "stand": "erledigt", "geaendert": "2026-12-01 09:00" },
              { "id": "g2", "farbe": "gelb", "titel": "Hecke", "stand": "halb", "wer": "Robo", "todo": "7" },
              { "id": "g3", "farbe": "rot", "titel": "Zaun", "stand": "kaputt" },
              { "id": "g4", "farbe": "grau", "titel": "Teich", "stand": "später" },
              { "id": "g5", "farbe": "rot", "titel": "Tor", "stand": "klemmt" },
              { "id": "g6", "farbe": "gelb", "titel": "Beet", "stand": "" } ] },
            { "name": "Keller", "punkte": [
              { "id": "k1", "farbe": "gruen", "titel": "Licht", "stand": "geht" } ] } ] }
        """;

    // ------------------------------------------------------------------ Laden, Speichern

    [Fact]
    public void Laden_und_Speichern_behalten_Inhalt_und_Umlaute_ohne_BOM()
    {
        var e = AmpelStore.Parse(Beispiel);
        Assert.Equal(AmpelLadeStatus.Ok, e.Status);
        AmpelStore.Speichern(Pfad, e.Datei!);

        var bytes = File.ReadAllBytes(Pfad);
        Assert.False(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF, "kein BOM");
        var text = Encoding.UTF8.GetString(bytes);
        Assert.Contains("Rasen mähen", text);   // Umlaut unverändert, nicht als Escape
        Assert.Contains("später", text);
        Assert.DoesNotContain("\\u00", text);
        Assert.DoesNotContain("\"wer\": null", text); // optionale Felder fehlen statt null
        Assert.DoesNotContain("AllePunkte", text);
        Assert.DoesNotContain('\r', text); // Zeilenende einheitlich LF
        var d = Datei();
        Assert.Equal("2026-12-01 10:00", d.Geaendert);
        Assert.Equal(2, d.Gruppen.Count);
        Assert.Equal("Robo", d.Gruppen[0].Punkte[1].Wer);
        Assert.Equal("7", d.Gruppen[0].Punkte[1].Todo);
        Assert.Empty(Directory.GetFiles(_ordner, "*.tmp")); // atomar ersetzt, nichts liegen gelassen
    }

    [Fact]
    public void Fehlende_Datei_ist_leere_Ampel_mit_Hinweis()
    {
        Assert.Equal(AmpelLadeStatus.Fehlt, AmpelStore.Laden(Pfad).Status);
        var z = new AmpelZustand();
        z.Uebernehmen(AmpelStore.Laden(Pfad));
        Assert.True(z.Fehlt);
        Assert.Null(z.Fehler);
        Assert.Equal(0, z.Summen.Gesamt);
        var (code, aus, _) = Lauf("liste");
        Assert.Equal(0, code);
        Assert.Contains("Ampel leer", aus);
    }

    [Fact]
    public void Kaputtes_JSON_meldet_Fehler_und_letzter_guter_Stand_bleibt()
    {
        var z = new AmpelZustand();
        z.Uebernehmen(AmpelStore.Parse(Beispiel));
        Assert.Equal(7, z.Summen.Gesamt);

        Directory.CreateDirectory(_ordner);
        File.WriteAllText(Pfad, "{ \"version\": 1, \"gruppen\": [ { \"name\": ");
        var e = AmpelStore.Laden(Pfad);
        Assert.Equal(AmpelLadeStatus.Fehler, e.Status);
        Assert.Contains("kein gültiges JSON", e.Fehler);

        z.Uebernehmen(e);
        Assert.NotNull(z.Fehler);
        Assert.Equal(7, z.Summen.Gesamt); // letzter guter Stand sichtbar

        z.Uebernehmen(AmpelStore.Parse(Beispiel));
        Assert.Null(z.Fehler);
    }

    [Fact]
    public void Kaputte_Datei_wird_von_setze_und_entferne_nie_ueberschrieben()
    {
        Directory.CreateDirectory(_ordner);
        const string kaputt = "{ nicht json";
        File.WriteAllText(Pfad, kaputt);
        var (c1, _, f1) = Lauf("setze", "--id", "x", "--gruppe", "G", "--titel", "T", "--farbe", "rot");
        var (c2, _, _) = Lauf("entferne", "--id", "x");
        var (c3, _, _) = Lauf("liste");
        Assert.Equal(1, c1);
        Assert.Equal(1, c2);
        Assert.Equal(1, c3);
        Assert.Contains("Nichts geändert", f1);
        Assert.Equal(kaputt, File.ReadAllText(Pfad));
    }

    // ------------------------------------------------------------------ Sortierung und Summen

    [Fact]
    public void Sortierung_rot_gelb_grau_gruen_sonst_Dateireihenfolge()
    {
        var d = AmpelStore.Parse(Beispiel).Datei!;
        var ids = AmpelAnsicht.Sortiert(d.Gruppen[0]).Select(p => p.Id).ToArray();
        Assert.Equal(new[] { "g3", "g5", "g2", "g6", "g4", "g1" }, ids);
    }

    [Fact]
    public void Summen_je_Farbe_unbekannte_Farbe_zaehlt_grau()
    {
        var d = AmpelStore.Parse(Beispiel).Datei!;
        var s = AmpelSummen.Aus(d);
        Assert.Equal(new AmpelSummen(2, 2, 2, 1), s);
        Assert.Equal("2 rot · 2 gelb · 2 grün · 1 grau", s.Text());

        d.Gruppen[1].Punkte[0].Farbe = "lila";
        Assert.Equal(new AmpelSummen(2, 2, 1, 2), AmpelSummen.Aus(d));
        Assert.Equal("keine Punkte", AmpelSummen.Aus(null).Text());
    }

    [Theory]
    [InlineData("rot", "rot")]
    [InlineData("Gelb", "gelb")]
    [InlineData("grün", "gruen")]
    [InlineData(" GRUEN ", "gruen")]
    [InlineData("grau", "grau")]
    [InlineData("orange", null)]
    [InlineData("", null)]
    public void Farben_werden_normalisiert(string ein, string? erwartet) =>
        Assert.Equal(erwartet, AmpelFarben.Normalisieren(ein));

    // ------------------------------------------------------------------ setze

    [Fact]
    public void Setze_legt_neuen_Punkt_an_mit_Zeit_aus_der_Uhr()
    {
        var (code, aus, fehler) = Lauf("setze", "--id", "h1", "--gruppe", "Haus", "--titel", "Dach prüfen",
            "--farbe", "gelb", "--stand", "Leiter fehlt – Öl auch", "--wer", "Robo", "--todo", "12");
        Assert.True(code == 0, fehler);
        Assert.Contains("angelegt: h1", aus);

        var d = Datei();
        Assert.Equal(1, d.Version);
        Assert.Equal("2026-12-03 08:50", d.Geaendert);
        var p = Assert.Single(Assert.Single(d.Gruppen).Punkte);
        Assert.Equal("Haus", d.Gruppen[0].Name);
        Assert.Equal(("h1", "gelb", "Dach prüfen", "Leiter fehlt – Öl auch", "Robo", "12", "2026-12-03 08:50"),
            (p.Id, p.Farbe, p.Titel, p.Stand, p.Wer, p.Todo, p.Geaendert));
        Assert.Contains("Öl auch", File.ReadAllText(Pfad, Encoding.UTF8));
    }

    [Fact]
    public void Setze_neuer_Punkt_braucht_Gruppe_Titel_Farbe_und_schreibt_sonst_nichts()
    {
        var (code, _, fehler) = Lauf("setze", "--id", "h1", "--titel", "Dach");
        Assert.Equal(2, code);
        Assert.Contains("--gruppe", fehler);
        Assert.Contains("--farbe", fehler);
        Assert.DoesNotContain("--titel", fehler);
        Assert.False(File.Exists(Pfad));
    }

    [Fact]
    public void Setze_aendert_nur_genannte_Felder()
    {
        Directory.CreateDirectory(_ordner);
        File.WriteAllText(Pfad, Beispiel);
        _jetzt = new DateTime(2026, 12, 3, 14, 5, 59);

        var (code, aus, fehler) = Lauf("setze", "--id", "G2", "--farbe", "grün");
        Assert.True(code == 0, fehler);
        Assert.Contains("farbe gelb → gruen", aus);

        var d = Datei();
        var p = d.Gruppen[0].Punkte[1];
        Assert.Equal(("g2", "gruen", "Hecke", "halb", "Robo", "7"), (p.Id, p.Farbe, p.Titel, p.Stand, p.Wer, p.Todo));
        Assert.Equal("2026-12-03 14:05", p.Geaendert);
        Assert.Equal("2026-12-03 14:05", d.Geaendert);
        // andere Punkte unveraendert, auch ihr Zeitstempel
        Assert.Equal("2026-12-01 09:00", d.Gruppen[0].Punkte[0].Geaendert);
        Assert.Null(d.Gruppen[0].Punkte[2].Geaendert);
        Assert.Equal(6, d.Gruppen[0].Punkte.Count);
    }

    [Fact]
    public void Setze_leerer_Wert_loescht_wer_und_todo()
    {
        Directory.CreateDirectory(_ordner);
        File.WriteAllText(Pfad, Beispiel);
        Assert.Equal(0, Lauf("setze", "--id", "g2", "--wer", "", "--todo", "").Code);
        var p = Datei().Gruppen[0].Punkte[1];
        Assert.Null(p.Wer);
        Assert.Null(p.Todo);
        Assert.DoesNotContain("\"wer\"", File.ReadAllText(Pfad).Split("\"g2\"")[1].Split('}')[0]);
    }

    [Fact]
    public void Setze_mit_anderer_Gruppe_verschiebt_und_leere_Gruppe_verschwindet()
    {
        Directory.CreateDirectory(_ordner);
        File.WriteAllText(Pfad, Beispiel);
        Assert.Equal(0, Lauf("setze", "--id", "k1", "--gruppe", "garten").Code);
        var d = Datei();
        Assert.Single(d.Gruppen);
        Assert.Equal("k1", d.Gruppen[0].Punkte.Last().Id);

        Assert.Equal(0, Lauf("setze", "--id", "g1", "--gruppe", "Dachboden").Code);
        d = Datei();
        Assert.Equal(new[] { "Garten", "Dachboden" }, d.Gruppen.Select(g => g.Name).ToArray());
    }

    [Fact]
    public void Setze_unbekannte_Farbe_Option_oder_nichts_zu_aendern_ist_Aufruffehler()
    {
        Directory.CreateDirectory(_ordner);
        File.WriteAllText(Pfad, Beispiel);
        var vorher = File.ReadAllText(Pfad);
        Assert.Equal(2, Lauf("setze", "--id", "g1", "--farbe", "orange").Code);
        Assert.Equal(2, Lauf("setze", "--id", "g1", "--zeit", "2026-01-01 00:00").Code);
        Assert.Equal(2, Lauf("setze", "--id", "g1").Code);
        Assert.Equal(2, Lauf("setze", "--id", "g1", "--stand").Code);
        Assert.Equal(2, Lauf("setze", "--titel", "ohne id").Code);
        Assert.Equal(2, Lauf("kaputtbefehl").Code);
        Assert.Equal(vorher, File.ReadAllText(Pfad));
    }

    [Fact]
    public void Datei_Option_waehlt_andere_Datei()
    {
        var anders = Path.Combine(_ordner, "unter", "probe.json");
        Assert.Equal(0, Lauf("setze", "--datei", anders, "--id", "a", "--gruppe", "G", "--titel", "T", "--farbe", "rot").Code);
        Assert.True(File.Exists(anders));
        Assert.False(File.Exists(Pfad));
    }

    [Fact]
    public void Unbekannte_Felder_bleiben_beim_Zurueckschreiben_erhalten()
    {
        Directory.CreateDirectory(_ordner);
        File.WriteAllText(Pfad, """{ "version": 1, "notiz": "bleibt", "gruppen": [ { "name": "G", "punkte": [ { "id": "a", "farbe": "rot", "titel": "T", "stand": "", "extra": 5 } ] } ] }""");
        Assert.Equal(0, Lauf("setze", "--id", "a", "--stand", "neu").Code);
        var text = File.ReadAllText(Pfad);
        Assert.Contains("\"notiz\": \"bleibt\"", text);
        Assert.Contains("\"extra\": 5", text);
    }

    // ------------------------------------------------------------------ entferne, liste

    [Fact]
    public void Entferne_nimmt_Punkt_weg_und_setzt_Dateizeit()
    {
        Directory.CreateDirectory(_ordner);
        File.WriteAllText(Pfad, Beispiel);
        var (code, aus, _) = Lauf("entferne", "--id", "k1");
        Assert.Equal(0, code);
        Assert.Contains("entfernt: k1", aus);
        var d = Datei();
        Assert.Single(d.Gruppen); // Gruppe Keller war danach leer
        Assert.Equal("2026-12-03 08:50", d.Geaendert);

        var (c2, _, f2) = Lauf("entferne", "--id", "k1");
        Assert.Equal(1, c2);
        Assert.Contains("gibt es nicht", f2);
    }

    [Fact]
    public void Liste_zeigt_Summen_und_Punkte_sortiert()
    {
        Directory.CreateDirectory(_ordner);
        File.WriteAllText(Pfad, Beispiel);
        var (code, aus, _) = Lauf("liste");
        Assert.Equal(0, code);
        Assert.Contains("Stand 2026-12-01 10:00 · 2 rot · 2 gelb · 2 grün · 1 grau", aus);
        Assert.Contains("[gelb] g2: Hecke", aus);
        Assert.Contains("wer: Robo · Todo 7", aus);
        Assert.True(aus.IndexOf("g3:", StringComparison.Ordinal) < aus.IndexOf("g1:", StringComparison.Ordinal));
    }

    [Fact]
    public void Hilfe_ohne_Argumente_ist_Aufruffehler_mit_Text()
    {
        var (code, aus, _) = Lauf();
        Assert.Equal(2, code);
        Assert.Contains("ampel setze --id", aus);
        Assert.Equal(0, Lauf("hilfe").Code);
    }
}
