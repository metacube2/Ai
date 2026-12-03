using AgentMonitor.Core.Speech;

namespace AgentMonitor.Tests;

public class SpeechTests
{
    [Fact]
    public void Extract_nimmt_die_letzte_Lautsprecherzeile()
    {
        var msg = "Captain, hier der Stand.\n\n| a | b |\n|---|---|\n\n🔊 Alt.\n\nMehr Text.\n\n🔊 Die Verdichtung lief **ohne Fehler**, SCMON hat `1,56 Mio.` Records.";
        Assert.Equal("Die Verdichtung lief ohne Fehler, SCMON hat 1,56 Mio. Records.", SpeechText.Extract(msg));
    }

    [Fact]
    public void Extract_erkennt_Zeile_mit_Markdown_davor()
    {
        Assert.Equal("Fertig.", SpeechText.Extract("Text\n\n> 🔊 Fertig."));
        Assert.Equal("Fertig.", SpeechText.Extract("Text\n\n**🔊 Fertig.**"));
    }

    [Fact]
    public void Extract_ohne_Zeile_nimmt_ersten_Absatz_ohne_Tabelle_und_Code()
    {
        var msg = "## Ergebnis\n\n```\ncode\n```\n\nDer **Agent** ist zurück: alles `ok`.\nZweite Zeile.\n\nNächster Absatz.";
        Assert.Equal("Der Agent ist zurück: alles ok. Zweite Zeile.", SpeechText.Extract(msg));
    }

    [Fact]
    public void Extract_ueberspringt_Rahmentabelle_und_Emojis()
    {
        var msg = "┌──┐\n│ x │\n└──┘\n\n✅ Alles erledigt 🟢 → weiter.";
        Assert.Equal("Alles erledigt weiter.", SpeechText.Extract(msg));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   \n  ")]
    [InlineData("```\nnur code\n```")]
    public void Extract_ohne_Text_gibt_null(string? msg) => Assert.Null(SpeechText.Extract(msg));

    [Fact]
    public void Extract_kuerzt_am_Satzende()
    {
        var lang = string.Join(" ", Enumerable.Repeat("Das ist ein Satz.", 40));
        var t = SpeechText.Extract(lang, 100)!;
        Assert.True(t.Length <= 100);
        Assert.EndsWith(".", t);
    }

    [Fact]
    public void Cut_ohne_Satzende_kuerzt_am_Wort()
    {
        var t = SpeechText.Cut(string.Join(" ", Enumerable.Repeat("wort", 50)), 30);
        Assert.EndsWith(" …", t);
        Assert.DoesNotContain("wor …", t);
    }

    [Fact]
    public void Links_werden_zu_Text()
    {
        Assert.Equal("Siehe Doku hier.", SpeechText.Clean("Siehe [Doku](https://x.y/z) hier."));
        Assert.Equal("Adresse und weiter", SpeechText.Clean("Adresse https://a.b/c und weiter"));
    }

    [Fact]
    public void Queue_neuere_Antwort_ersetzt_aeltere_derselben_Sitzung()
    {
        var q = new SpeechQueue();
        var t0 = DateTimeOffset.Now;
        q.Enqueue(new("s1", "alt", t0));
        q.Enqueue(new("s2", "andere", t0.AddSeconds(1)));
        q.Enqueue(new("s1", "neu", t0.AddSeconds(2)));
        Assert.Equal("andere", q.TryTake(t0.AddSeconds(3), out _)!.Text);
        Assert.Equal("neu", q.TryTake(t0.AddSeconds(3), out _)!.Text);
        Assert.Null(q.TryTake(t0.AddSeconds(3), out _));
    }

    [Fact]
    public void Queue_verwirft_veraltete()
    {
        var q = new SpeechQueue { MaxAge = TimeSpan.FromSeconds(45) };
        var t0 = DateTimeOffset.Now;
        q.Enqueue(new("s1", "alt", t0));
        q.Enqueue(new("s2", "frisch", t0.AddSeconds(40)));
        var item = q.TryTake(t0.AddSeconds(50), out var dropped);
        Assert.Equal(1, dropped);
        Assert.Equal("frisch", item!.Text);
    }

    [Fact]
    public void Queue_HasNewer_erkennt_naechste_Antwort()
    {
        var q = new SpeechQueue();
        var t0 = DateTimeOffset.Now;
        var first = new SpeechItem("s1", "a", t0);
        q.Enqueue(first);
        var taken = q.TryTake(t0, out _)!;
        Assert.False(q.HasNewer(taken));
        q.Enqueue(new("s1", "b", t0.AddSeconds(1)));
        Assert.True(q.HasNewer(taken));
    }

    [Theory]
    [InlineData("""["horst","commanderdataTNG3"]""")]
    [InlineData("""{"voices":[{"id":"horst","name":"Horst"},{"id":"commanderdataTNG3"}]}""")]
    public void ParseVoices_liest_beide_Formen(string json) =>
        Assert.Equal(["horst", "commanderdataTNG3"], TtsServiceClient.ParseVoices(json));

    [Theory]
    [InlineData(" abc_DEF-1 \n", "abc_DEF-1")]
    [InlineData("video-doku=abc123", "abc123")]
    [InlineData("\"abc\"", "abc")]
    public void NormalizeKey_bereinigt(string raw, string expected) => Assert.Equal(expected, TtsServiceClient.NormalizeKey(raw));

    [Fact]
    public void Standardstimme_fuer_andere_ist_commanderdata()
    {
        Assert.Equal("commanderdataTNG3", new SpeechSettings().Voice);
        Assert.True(new SpeechSettings().Enabled);
        Assert.Contains("horst", SpeechSettings.KnownVoices);
    }
}
