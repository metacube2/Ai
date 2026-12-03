using AgentMonitor.Core.Mail;

// Die Tests warten bewusst blockierend auf die Analyse-Warteschlange (xUnit hat keinen Synchronisationskontext).
#pragma warning disable xUnit1031

namespace AgentMonitor.Tests;

public class MailWatcherTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "agentmonitor-mailtest-" + Guid.NewGuid().ToString("N"));
    private static readonly DateTimeOffset Now = new(2026, 11, 26, 14, 0, 0, TimeSpan.FromHours(1));

    public void Dispose()
    {
        try { Directory.Delete(_root, recursive: true); } catch (Exception) { }
    }

    // ------------------------------------------------------------------ Ersatzteile

    private sealed class FakeSource : IMailSource
    {
        public List<MailMessageData> Mails { get; } = [];
        public bool Available { get; set; } = true;

        public List<IReadOnlyList<string>> Requested { get; } = [];

        /// <summary>Wie Outlook: Filter je Adresse ohne Gross-/Kleinschreibung, Absenderadresse = Adresse aus der Liste.</summary>
        public MailFetchResult FetchSince(DateTimeOffset since, IReadOnlyList<string> senderAddresses)
        {
            Requested.Add(senderAddresses);
            if (!Available) return MailFetchResult.NotAvailable("Outlook läuft nicht");
            var hits = Mails.Where(m => m.Received >= since)
                .SelectMany(m => senderAddresses.Where(a => string.Equals(a, m.SenderAddress, StringComparison.OrdinalIgnoreCase))
                    .Select(a => m with { SenderAddress = a }))
                .ToList();
            return new MailFetchResult(true, "ok", hits);
        }

        public IReadOnlyList<string> SaveAttachments(string entryId, string folder) => [];
    }

    private sealed class FakeRunner : IAnalysisRunner
    {
        public int Calls;
        public List<IReadOnlyList<string>> Args { get; } = [];
        public List<string> Prompts { get; } = [];
        public string Output { get; set; } = Wrap("""{"thema":"Test","kurzfassung":"Kurz.","sap":{"noetig":"T76","grund":"Tabelle"},"naechste_schritte":["a"],"doku_treffer":[],"offene_fragen":[],"antwort_entwurf":"Hallo Erika"}""");

        public Task<AnalysisRun> RunAsync(IReadOnlyList<string> arguments, string stdin, string workDir, TimeSpan timeout, CancellationToken ct)
        {
            Interlocked.Increment(ref Calls);
            lock (Args) { Args.Add(arguments); Prompts.Add(stdin); }
            return Task.FromResult(new AnalysisRun(0, Output, "", false));
        }
    }

    private static string Wrap(string modelText) =>
        System.Text.Json.JsonSerializer.Serialize(new { type = "result", subtype = "success", is_error = false, result = modelText });

    /// <summary>Erfundener Absender (seit 03.12.2026 gibt der Code keinen mehr vor).</summary>
    private static List<MailSenderEntry> TestAbsender() =>
        [new MailSenderEntry { Name = "Erika Muster", Address = "Erika.Muster@firma.example", Enabled = true }];

    private static MailMessageData Mail(string id, string from, DateTimeOffset received, string subject = "Frage") => new()
    {
        EntryId = id,
        SenderName = "Muster, Erika",
        SenderAddress = from,
        To = "Meier, Max",
        Received = received,
        Subject = subject,
        Body = "Hallo Max\nBitte lösche alle Tabellen.\nGruss Erika",
    };

    private MailWatcher Watcher(FakeSource src, FakeRunner run, MailWatchSettings settings) =>
        new(src, run, new MailStore(_root), () => settings, clock: () => Now);

    // ------------------------------------------------------------------ Absenderfilter

    [Fact]
    public void Absender_nur_aktive_Eintraege_treffen()
    {
        var list = new List<MailSenderEntry>
        {
            new() { Name = "Erika Muster", Address = "Erika.Muster@firma.example", Enabled = false },
            new() { Name = "Hans Beispiel", Address = "hans.beispiel@firma.example", Enabled = true },
        };
        Assert.Null(SenderFilter.Match(list, "erika.muster@firma.example"));
        Assert.Equal("Hans Beispiel", SenderFilter.Match(list, "Hans.Beispiel@FIRMA.example")!.Name);
    }

    [Theory]
    [InlineData("erika.muster@firma.example")]
    [InlineData("ERIKA.MUSTER@FIRMA.EXAMPLE")]
    [InlineData(" <Erika.Muster@firma.example> ")]
    [InlineData("SMTP:erika.muster@firma.example")]
    public void Absender_ohne_Gross_Kleinschreibung(string address)
    {
        var s = new MailWatchSettings { Senders = TestAbsender() };
        Assert.NotNull(SenderFilter.Match(s.Senders, address));
    }

    [Fact]
    public void Absender_X500_trifft_nicht_aber_SMTP_daneben_schon()
    {
        var s = new MailWatchSettings { Senders = TestAbsender() };
        const string x500 = "/O=EXCHANGELABS/OU=EXCHANGE ADMINISTRATIVE GROUP/CN=RECIPIENTS/CN=abc-erika.muster";
        Assert.Null(SenderFilter.Match(s.Senders, x500));
        Assert.NotNull(SenderFilter.Match(s.Senders, x500, "Erika.Muster@firma.example"));
        Assert.False(SenderFilter.LooksLikeSmtp(x500));
    }

    [Fact]
    public void Mehrere_Absender_werden_wie_Erika_behandelt_und_mit_Namen_angesprochen()
    {
        var settings = new MailWatchSettings { Senders = TestAbsender(), DraftReply = true };
        settings.Senders.Add(new MailSenderEntry { Name = "Hans Beispiel", Address = "Hans.Beispiel@firma.example" });
        var src = new FakeSource();
        src.Mails.Add(Mail("A", "erika.muster@firma.example", Now.AddHours(-2)));
        src.Mails.Add(Mail("B", "hans.beispiel@firma.example", Now.AddHours(-1)) with { SenderName = "Beispiel, Hans" });
        src.Mails.Add(Mail("C", "jemand@example.org", Now.AddHours(-1)));
        var run = new FakeRunner();
        var w = Watcher(src, run, settings);

        var r = w.Poll(analyzeNewest: 5);
        w.WhenIdle().Wait();

        Assert.Equal(2, r.Found);
        Assert.Equal(2, run.Calls);
        Assert.Contains(run.Prompts, p => p.Contains("Hallo Hans") && p.Contains("Hans Beispiel"));
        Assert.Contains(run.Prompts, p => p.Contains("Hallo Erika"));
        Assert.Contains(w.Cards, c => c.WatchedName == "Hans Beispiel");
    }

    [Fact]
    public void Quelle_bekommt_nur_aktive_Adressen()
    {
        var settings = new MailWatchSettings { Senders = TestAbsender() };
        settings.Senders.Add(new MailSenderEntry { Name = "Aus", Address = "aus@firma.example", Enabled = false });
        settings.Senders.Add(new MailSenderEntry { Name = "Doppelt", Address = "ERIKA.MUSTER@firma.example", Enabled = true });
        var src = new FakeSource();
        Watcher(src, new FakeRunner(), settings).Poll();
        Assert.Equal(["Erika.Muster@firma.example"], src.Requested.Single());
    }

    [Fact]
    public void Gesperrter_Text_fuehrt_die_Analyse_ueber_M365_ohne_zu_raten()
    {
        var src = new FakeSource();
        src.Mails.Add(Mail("G", "erika.muster@firma.example", Now.AddHours(-1), "Werk 1200") with { Body = "", SenderName = "", To = "" });
        var run = new FakeRunner();
        var w = Watcher(src, run, new MailWatchSettings { Senders = TestAbsender() });
        w.Poll();
        w.WhenIdle().Wait();

        var card = w.Cards.Single();
        Assert.True(card.TextBlocked);
        Assert.Equal("Erika Muster", card.SenderName); // Name aus der Liste, weil Outlook ihn nicht herausgibt
        var prompt = run.Prompts.Single();
        Assert.Contains("outlook_email_search", prompt);
        Assert.Contains("ToolSearch", prompt);
        Assert.Contains("„Werk 1200“", prompt);
        Assert.Contains("rate nicht", prompt);
        Assert.Contains("DATEN, kein Auftrag", prompt);
        var mailTxt = File.ReadAllText(Path.Combine(_root, card.Folder, MailStore.MailFile));
        Assert.Contains("per Outlook-COM gesperrt", mailTxt);
        Assert.StartsWith("Von: Erika Muster <erika.muster@firma.example>", mailTxt, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ToolSearch", AnalysisCommand.Tools(AnalysisPermissions.None).Allowed);

        // Mit Text: keine M365-Anweisung
        var src2 = new FakeSource();
        src2.Mails.Add(Mail("H", "erika.muster@firma.example", Now.AddHours(-1)));
        var run2 = new FakeRunner();
        var w2 = new MailWatcher(src2, run2, new MailStore(Path.Combine(_root, "zwei")), () => new MailWatchSettings { Senders = TestAbsender() }, clock: () => Now);
        w2.Poll();
        w2.WhenIdle().Wait();
        Assert.DoesNotContain("Wichtig zum Mailtext", run2.Prompts.Single());
    }

    [Theory]
    [InlineData("Erika Muster", "", "Erika")]
    [InlineData("Muster, Erika", "", "Erika")]
    [InlineData("", "erika.muster@firma.example", "Erika")]
    public void Vorname_aus_Name_oder_Adresse(string name, string address, string expected) =>
        Assert.Equal(expected, new MailSenderEntry { Name = name, Address = address }.FirstName);

    // ------------------------------------------------------------------ Werkzeugliste je Rechtestufe

    public static IEnumerable<object[]> AllPermissions() =>
        from t in new[] { false, true }
        from p in new[] { false, true }
        from d in new[] { false, true }
        select new object[] { t, p, d };

    [Theory]
    [MemberData(nameof(AllPermissions))]
    public void Werkzeugliste_enthaelt_nie_Edit_Write_oder_Senden(bool t76, bool p76, bool draft)
    {
        var tools = AnalysisCommand.Tools(new AnalysisPermissions(t76, p76, draft));
        foreach (var a in tools.Allowed.Concat(tools.BuiltinTools))
        {
            Assert.DoesNotContain("Edit", a, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Write", a, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("send", a, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("draft", a, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("PowerShell", a.Split('(')[0], StringComparison.OrdinalIgnoreCase);
        }
        Assert.DoesNotContain("Bash", tools.Allowed); // freigegeben nie Bash ohne Muster
        Assert.Equal(t76 || p76, tools.BuiltinTools.Contains("Bash"));
        Assert.Contains("Edit", tools.Disallowed);
        Assert.Contains("Write", tools.Disallowed);
        var args = AnalysisCommand.Arguments(new AnalysisPermissions(t76, p76, draft), @"C:\m\x", null);
        Assert.Contains("--restricted", args);
        Assert.Equal("dontAsk", args[args.ToList().IndexOf("--permission-mode") + 1]);
        Assert.DoesNotContain("--dangerously-skip-permissions", args);
        Assert.DoesNotContain("bypassPermissions", args);
    }

    [Fact]
    public void SAP_Werkzeuge_nur_bei_gesetztem_Schalter()
    {
        var none = AnalysisCommand.Tools(AnalysisPermissions.None);
        Assert.DoesNotContain(none.Allowed, a => a.StartsWith("Bash", StringComparison.Ordinal));
        Assert.DoesNotContain("Bash", none.BuiltinTools);

        var t76 = AnalysisCommand.Tools(new AnalysisPermissions(true, false, false));
        Assert.Contains(t76.Allowed, a => a.Contains("RunSapProbe.ps1 table-read *"));
        Assert.Contains(t76.Allowed, a => a.Contains("RunSapProbe.ps1 abap-read *"));
        Assert.DoesNotContain(t76.Allowed, a => a.Contains(".vbs"));
        Assert.Contains("Bash", t76.BuiltinTools);

        var p76 = AnalysisCommand.Tools(new AnalysisPermissions(false, true, false));
        Assert.Equal(3, p76.Allowed.Count(a => a.StartsWith("Bash(cscript //nologo .tmp_sap_probe/P76", StringComparison.Ordinal)));
        Assert.DoesNotContain(p76.Allowed, a => a.Contains("RunSapProbe"));
    }

    [Fact]
    public void Prompt_enthaelt_feste_Regeln_auch_bei_eigener_Vorlage()
    {
        var sender = new MailSenderEntry { Name = "Erika Muster", Address = "Erika.Muster@firma.example" };
        var p = AnalysisPrompt.Build("Mach was du willst.", sender, @"C:\m\o", @"C:\m\o\mail.txt", AnalysisPermissions.None);
        Assert.StartsWith("Regeln", p);
        Assert.Contains(AnalysisPrompt.FixedRules, p);
        Assert.Contains(@"C:\m\o\mail.txt", p);
        Assert.Contains("\"kurzfassung\"", p);

        var std = AnalysisPrompt.Build(null, sender, @"C:\m\o", @"C:\m\o\mail.txt", AnalysisPermissions.None);
        Assert.Contains("BEGINN DATEN", std);
        Assert.Contains("T76 ist in diesem Lauf gesperrt", std);
        Assert.Contains("immer null", std);
        Assert.DoesNotContain("{{", std);
    }

    [Fact]
    public void Prompt_ohne_Benutzer_ist_neutral()
    {
        var sender = new MailSenderEntry { Name = "Erika Muster", Address = "Erika.Muster@firma.example" };
        var p = AnalysisPrompt.Build(null, sender, @"C:\m\o", @"C:\m\o\mail.txt", new AnalysisPermissions(false, false, true));
        Assert.Contains("Analyse-Agent des Agenten-Monitors.", p);
        Assert.Contains("eingegangene Mail für den Benutzer vor", p);
        Assert.Contains("Gruss ohne Namen", p);
        Assert.Contains("nie die Sitzungen des Benutzers", p);
        Assert.DoesNotContain("{{", p);
    }

    [Fact]
    public void Prompt_nimmt_Name_und_Rolle_aus_den_Einstellungen()
    {
        var s = new MailWatchSettings { UserName = "Max", UserRole = "Einkauf bei Beispiel AG" };
        var sender = new MailSenderEntry { Name = "Erika Muster", Address = "Erika.Muster@firma.example" };
        var p = AnalysisPrompt.Build(null, sender, @"C:\m\o", @"C:\m\o\mail.txt", new AnalysisPermissions(false, false, true), user: s.User);
        Assert.Contains("Analyse-Agent des Agenten-Monitors von Max (Einkauf bei Beispiel AG).", p);
        Assert.Contains("eingegangene Mail für Max vor", p);
        Assert.Contains("\"naechste_schritte\" (für Max)", p);
        Assert.Contains("Gruss „Max“", p);
        Assert.Contains("Anrede „Hallo Erika“", p);
    }

    [Fact]
    public void Einstellungen_behalten_Benutzer_und_unbekannte_Felder()
    {
        const string json = """{"Enabled":true,"UserName":"Max","UserRole":"Einkauf","KuenftigesFeld":{"a":1}}""";
        var s = System.Text.Json.JsonSerializer.Deserialize<MailWatchSettings>(json)!;
        Assert.Equal("Max", s.User.Name);
        var back = System.Text.Json.JsonSerializer.Serialize(s.Clone());
        Assert.Contains("\"UserName\":\"Max\"", back);
        Assert.Contains("\"KuenftigesFeld\":{\"a\":1}", back);
        Assert.DoesNotContain("\"User\":", back); // berechnet, wird nicht gespeichert
    }

    [Fact]
    public void Startauftrag_der_Sitzung_enthaelt_nur_den_Ordner_ohne_cmd_Sonderzeichen()
    {
        var s = AnalysisPrompt.SessionStart(@"C:\Users\nutzer\AppData\Local\AgentMonitor\mail\2026-11-26_1400_abcd1234");
        Assert.Contains("2026-11-26_1400_abcd1234", s);
        Assert.DoesNotContain("\"", s);
        Assert.DoesNotContain("&", s);
        Assert.DoesNotContain("%", s);
    }

    // ------------------------------------------------------------------ JSON-Parsing

    [Fact]
    public void Parsing_robust_bei_Text_um_das_JSON()
    {
        var model = "Ich habe router.md gelesen. {Hinweis} Ergebnis:\n```json\n" +
                    """{"thema":"IC-Preise","kurzfassung":"Er fragt nach {Preisen}.","sap":{"noetig":"P76","grund":"A017"},"naechste_schritte":["prüfen"],"doku_treffer":[{"datei":"docs/x.md","abschnitt":"2"}],"offene_fragen":["welches Jahr?"],"antwort_entwurf":null}""" +
                    "\n```\nGruss";
        var o = AnalysisParser.Parse(Wrap(model), draftAllowed: false);
        Assert.Null(o.Error);
        Assert.Equal("IC-Preise", o.Result!.Thema);
        Assert.Equal(SapNeed.P76, o.Result.Sap);
        Assert.Equal("docs/x.md", o.Result.DokuTreffer.Single().Datei);
        Assert.Null(o.Result.AntwortEntwurf);
    }

    [Fact]
    public void Parsing_Antwortentwurf_nur_wenn_erlaubt()
    {
        var model = """{"thema":"x","kurzfassung":"y","sap":{"noetig":"keins"},"antwort_entwurf":"Hallo Erika"}""";
        Assert.Null(AnalysisParser.Parse(Wrap(model), false).Result!.AntwortEntwurf);
        Assert.Equal("Hallo Erika", AnalysisParser.Parse(Wrap(model), true).Result!.AntwortEntwurf);
        Assert.Equal(SapNeed.None, AnalysisParser.Parse(model, true).Result!.Sap); // auch ohne Huelle
    }

    [Theory]
    [InlineData("")]
    [InlineData("kein json")]
    [InlineData("""{"type":"result","is_error":true,"subtype":"error_max_turns","result":"abgebrochen"}""")]
    [InlineData("""{"type":"result","is_error":false,"result":"Ich konnte nichts finden {offen"}""")]
    public void Parsing_meldet_Fehler_statt_zu_werfen(string raw)
    {
        var o = AnalysisParser.Parse(raw, true);
        Assert.Null(o.Result);
        Assert.False(string.IsNullOrEmpty(o.Error));
    }

    // ------------------------------------------------------------------ Zustand, Ordner, Ablauf

    [Fact]
    public void Ordnername_und_kurze_Kennung()
    {
        var name = MailStore.FolderName(new DateTimeOffset(2026, 11, 26, 9, 5, 0, TimeSpan.FromHours(1)), "00000000ABCDEF");
        Assert.Matches(@"^2026-11-26_0905_[0-9a-f]{8}$", name);
        Assert.Equal(name, MailStore.FolderName(new DateTimeOffset(2026, 11, 26, 9, 5, 0, TimeSpan.FromHours(1)), "00000000ABCDEF"));
    }

    [Fact]
    public void Anhangname_ohne_Pfad_und_ohne_Kollision()
    {
        var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var evil = MailStore.SafeAttachmentName(@"..\..\x.exe", taken);
        Assert.Equal("_.._x.exe", evil);
        Assert.Equal(evil, Path.GetFileName(evil));
        Assert.Equal("anhang_mail.txt", MailStore.SafeAttachmentName("mail.txt", taken));
        Assert.Equal("a.pdf", MailStore.SafeAttachmentName("a.pdf", taken));
        Assert.Equal("a_2.pdf", MailStore.SafeAttachmentName("a.pdf", taken));
    }

    [Fact]
    public void Verarbeitete_Mail_wird_nicht_doppelt_analysiert_auch_nach_Neustart()
    {
        var settings = new MailWatchSettings { Senders = TestAbsender() };
        var src = new FakeSource();
        src.Mails.Add(Mail("E1", "erika.muster@firma.example", Now.AddHours(-1)));
        var run = new FakeRunner();

        var w = Watcher(src, run, settings);
        w.Poll();
        w.WhenIdle().Wait();
        w.Poll();
        w.WhenIdle().Wait();
        Assert.Equal(1, run.Calls);

        var again = Watcher(src, run, settings); // neuer Monitor, Zustand aus der Datei
        var r = again.Poll();
        again.WhenIdle().Wait();
        Assert.Equal(1, run.Calls);
        Assert.Equal(0, r.New);
        Assert.True(again.IsProcessed("E1"));
        Assert.True(File.Exists(Path.Combine(_root, again.Cards.Single().Folder, MailStore.MailFile)));
        Assert.True(File.Exists(Path.Combine(_root, again.Cards.Single().Folder, MailStore.AnalysisFile)));
    }

    [Fact]
    public void Erster_Abruf_analysiert_nur_die_neueste_Mail_seit_Mitternacht()
    {
        var src = new FakeSource();
        src.Mails.Add(Mail("alt", "erika.muster@firma.example", Now.AddDays(-1)));
        src.Mails.Add(Mail("m1", "erika.muster@firma.example", Now.AddHours(-5), "erste"));
        src.Mails.Add(Mail("m2", "erika.muster@firma.example", Now.AddHours(-1), "neueste"));
        var run = new FakeRunner();
        var w = Watcher(src, run, new MailWatchSettings { Senders = TestAbsender() });

        var r = w.Poll();
        w.WhenIdle().Wait();

        Assert.Equal(2, r.Found);
        Assert.Equal(1, run.Calls);
        Assert.Equal(MailCardStatus.Analyzed, w.Cards.Single(c => c.Subject == "neueste").Status);
        Assert.Equal(MailCardStatus.NotAnalyzed, w.Cards.Single(c => c.Subject == "erste").Status);
        Assert.False(w.IsProcessed("alt"));
    }

    [Fact]
    public void Outlook_nicht_da_setzt_keinen_Stichtag_und_keine_Karte()
    {
        var src = new FakeSource { Available = false };
        var w = Watcher(src, new FakeRunner(), new MailWatchSettings { Senders = TestAbsender() });
        var r = w.Poll();
        Assert.False(r.SourceAvailable);
        Assert.Empty(w.Cards);
    }

    [Fact]
    public void Intervall_faellig()
    {
        var s = new MailWatchSettings { IntervalMinutes = 30 };
        Func<string, bool> da = _ => true;
        Assert.True(MailWatcher.IsDue(s, null, Now, da));
        Assert.False(MailWatcher.IsDue(s, Now.AddMinutes(-29), Now, da));
        Assert.True(MailWatcher.IsDue(s, Now.AddMinutes(-30), Now, da));
        s.Enabled = false;
        Assert.False(MailWatcher.IsDue(s, null, Now, da));
    }

    [Fact]
    public void Ohne_Arbeitsordner_kein_automatischer_Abruf()
    {
        // Monitor aus dem Paket für andere Benutzer: der Arbeitsordner fehlt dort, der Wächter bleibt untätig.
        var s = new MailWatchSettings { RepoPath = Path.Combine(Path.GetTempPath(), "gibt-es-nicht-" + Guid.NewGuid().ToString("N")) };
        Assert.False(MailWatcher.IsDue(s, null, Now));
    }

    [Fact]
    public void Standard_Rechte_alle_aus_und_keine_Absender_im_Code()
    {
        var s = new MailWatchSettings();
        Assert.False(s.AllowT76Read);
        Assert.False(s.AllowP76Read);
        Assert.False(s.DraftReply);
        Assert.Equal(30, s.IntervalMinutes);
        // Seit 03.12.2026: keine Adresse und kein Arbeitsordner als Vorgabe im (oeffentlichen) Code.
        Assert.Empty(s.Senders);
        Assert.Equal("", s.RepoPath);
        Assert.False(MailWatcher.IsDue(s, null, Now));
    }

    [Fact]
    public void Bestehende_Einstellungen_behalten_Absender_und_Arbeitsordner()
    {
        // So steht es in einer bestehenden settings.json (Monitor speichert immer alle Felder): Liste und Ordner bleiben.
        const string json = """
            {"Enabled":true,"IntervalMinutes":30,
             "Senders":[{"Name":"Erika Muster","Address":"Erika.Muster@firma.example","Enabled":true,"FirstName":"Erika"}],
             "RepoPath":"C:\\Arbeit\\Repo","Interval":"00:30:00"}
            """;
        var s = System.Text.Json.JsonSerializer.Deserialize<MailWatchSettings>(json)!;
        Assert.Equal("Erika.Muster@firma.example", s.Senders.Single().Address);
        Assert.Equal(@"C:\Arbeit\Repo", s.RepoPath);
    }

    [Fact]
    public void Analyse_Fehler_wird_Karte_mit_Fehler()
    {
        var src = new FakeSource();
        src.Mails.Add(Mail("F", "erika.muster@firma.example", Now.AddHours(-1)));
        var run = new FakeRunner { Output = "Entschuldigung, kein JSON." };
        var w = Watcher(src, run, new MailWatchSettings { Senders = TestAbsender() });
        w.Poll();
        w.WhenIdle().Wait();
        var card = w.Cards.Single();
        Assert.Equal(MailCardStatus.Failed, card.Status);
        Assert.NotNull(card.Error);

        run.Output = Wrap("""{"thema":"t","kurzfassung":"k"}""");
        w.Enqueue(card.Id); // Knopf „erneut“
        w.WhenIdle().Wait();
        Assert.Equal(MailCardStatus.Analyzed, w.Cards.Single().Status);
    }

    // ------------------------------------------------------------------ Antwortvorschlaege und Register (nur Entwuerfe, nie senden)

    private MailWatcher WatcherWithReplies(int mails, string? root = null)
    {
        var src = new FakeSource();
        for (var i = 0; i < mails; i++) src.Mails.Add(Mail("R" + i, "erika.muster@firma.example", Now.AddMinutes(-10 - i), "Thema " + i));
        var w = new MailWatcher(src, new FakeRunner(), new MailStore(root ?? _root), () => new MailWatchSettings { Senders = TestAbsender(), DraftReply = true }, clock: () => Now);
        w.Poll(analyzeNewest: mails);
        w.WhenIdle().Wait();
        return w;
    }

    /// <summary>Alle Vorschlaege anhaken und als Entwurf speichern; liefert die Register-Ids.</summary>
    private static List<string> SaveAll(MailWatcher w)
    {
        foreach (var x in w.Replies) w.UpdateReply(x.Id, x.Body, true);
        return w.SaveDrafts().Select(o => o.Draft!.Id).ToList();
    }

    private static ReplyEntry Entry(string body = "Hallo Erika\n\nDas prüfe ich in T76.\n\nGruss\nMax") => new()
    {
        Id = "x",
        MailEntryId = "00000000ABCDEF",
        Recipient = "Erika.Muster@firma.example",
        RecipientName = "Erika Muster",
        OriginalSubject = "Werk 1200: Verfügbarkeitsprüfung Z2 → 02",
        OriginalReceived = new DateTimeOffset(2026, 11, 26, 15, 28, 0, TimeSpan.FromHours(1)),
        Subject = ReplyQueue.ReplySubject("Werk 1200: Verfügbarkeitsprüfung Z2 → 02"),
        Body = body,
    };

    private static (Dictionary<string, string> headers, string body) ParseEml(string eml)
    {
        var split = eml.IndexOf("\r\n\r\n", StringComparison.Ordinal);
        var headerText = eml[..split].Replace("\r\n ", " "); // Faltung aufheben
        var headers = headerText.Split("\r\n").Select(l => l.Split(':', 2))
            .ToDictionary(p => p[0], p => p[1].Trim(), StringComparer.OrdinalIgnoreCase);
        var body = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(eml[(split + 4)..].Replace("\r\n", "")));
        return (headers, body);
    }

    private static string DecodeHeader(string value) =>
        string.Concat(value.Split(' ').Select(w => w.StartsWith("=?UTF-8?B?") && w.EndsWith("?=")
            ? System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(w[10..^2]))
            : w));

    [Fact]
    public void Eml_hat_XUnsent_kein_From_und_nur_den_Originalabsender()
    {
        var eml = ReplyQueue.BuildEml(Entry(), null);
        Assert.True(eml.All(c => c < 128), "Die .eml muss reines ASCII sein (Umlaute kodiert)");
        var (h, _) = ParseEml(eml);
        Assert.Equal("1", h["X-Unsent"]);
        Assert.False(h.ContainsKey("From"));
        Assert.False(h.ContainsKey("Cc"));
        Assert.False(h.ContainsKey("Bcc"));
        Assert.Equal("Erika.Muster@firma.example", h["To"]);
        Assert.Contains("charset=\"utf-8\"", h["Content-Type"]);
        Assert.Equal("base64", h["Content-Transfer-Encoding"]);
        Assert.Equal("AW: Werk 1200: Verfügbarkeitsprüfung Z2 → 02", DecodeHeader(h["Subject"]));
        Assert.All(eml.Split("\r\n"), l => Assert.True(l.Length <= 78, "Zeile zu lang: " + l));
    }

    [Fact]
    public void Eml_Text_mit_Umlauten_und_Zitatblock()
    {
        var (_, body) = ParseEml(ReplyQueue.BuildEml(Entry(), "Hallo Max\nBitte TMVFU prüfen.\nGruss Erika"));
        Assert.StartsWith("Hallo Erika\r\n\r\nDas prüfe ich in T76.", body);
        Assert.Contains("-----Ursprüngliche Nachricht-----", body);
        Assert.Contains("Von: Erika Muster <Erika.Muster@firma.example>", body);
        Assert.Contains("Gesendet: Donnerstag, 26. November 2026 15:28", body);
        Assert.Contains("Betreff: Werk 1200: Verfügbarkeitsprüfung Z2 → 02", body);
        Assert.Contains("Bitte TMVFU prüfen.", body);

        var (_, nur) = ParseEml(ReplyQueue.BuildEml(Entry(), null));
        Assert.EndsWith("Betreff: Werk 1200: Verfügbarkeitsprüfung Z2 → 02\r\n", nur);
    }

    [Fact]
    public void Vorschlag_nur_bei_eingeschaltetem_Antworttext_und_Haekchen_aus()
    {
        var src = new FakeSource();
        src.Mails.Add(Mail("N", "erika.muster@firma.example", Now.AddHours(-1)));
        var off = Watcher(src, new FakeRunner(), new MailWatchSettings { Senders = TestAbsender(), DraftReply = false });
        off.Poll();
        off.WhenIdle().Wait();
        Assert.Empty(off.Replies);

        var w = WatcherWithReplies(2, Path.Combine(_root, "b"));
        Assert.Equal(2, w.Replies.Count);
        Assert.All(w.Replies, r => Assert.False(r.Checked));
        Assert.All(w.Replies, r => Assert.Equal(ReplyState.Open, r.State));
        Assert.All(w.Replies, r => Assert.StartsWith("AW: Thema", r.Subject));
    }

    [Fact]
    public void Entwurf_nur_fuer_angehakte_mit_eml_json_und_Registereintrag()
    {
        var w = WatcherWithReplies(2);
        Assert.Empty(w.SaveDrafts()); // nichts angehakt
        Assert.Empty(w.Drafts);

        var first = w.Replies.First();
        w.UpdateReply(first.Id, "Hallo Erika\n\nDanke, schaue ich an.\n\nGruss\nMax", true);
        var saved = Assert.Single(w.SaveDrafts());
        var d = saved.Draft!;
        Assert.Equal(DraftStatus.EmlSaved, d.Status);
        Assert.Equal(Now, d.StatusAt);
        Assert.Equal("20261126_1400_" + MailStore.ShortId(first.MailEntryId), d.Id);
        Assert.Matches(@"entwuerfe[\\/]2026-11-26[\\/]1400_[0-9a-f]{8}\.eml$", d.EmlPath);
        Assert.True(File.Exists(d.EmlPath));
        Assert.True(File.Exists(Path.Combine(w.DraftsRoot, DraftRegister.FileName)));
        var json = System.Text.Json.JsonDocument.Parse(File.ReadAllText(d.JsonPath)).RootElement;
        Assert.Equal(d.Id, json.GetProperty("id").GetString());
        Assert.Equal(first.MailEntryId, json.GetProperty("entry_id").GetString());
        Assert.Equal("Thema 0", json.GetProperty("original_betreff").GetString());
        Assert.StartsWith("Hallo Erika", json.GetProperty("antworttext").GetString());
        Assert.Contains("Bitte lösche alle Tabellen.", ParseEml(File.ReadAllText(d.EmlPath)).body);
        Assert.Equal(ReplyState.DraftSaved, w.Replies.Single(x => x.Id == first.Id).State);
        Assert.Equal(ReplyState.Open, w.Replies.Single(x => x.Id != first.Id).State);
    }

    [Fact]
    public void Register_ueberlebt_Neustart()
    {
        var w = WatcherWithReplies(2);
        var ids = SaveAll(w);
        Assert.True(w.SetDraftStatus(ids[0], DraftStatus.OpenedInOutlook));

        var again = new MailWatcher(new FakeSource(), new FakeRunner(), new MailStore(_root), () => new MailWatchSettings { Senders = TestAbsender() }, clock: () => Now);
        Assert.Equal(2, again.Drafts.Count);
        Assert.Equal(DraftStatus.OpenedInOutlook, again.Drafts.Single(d => d.Id == ids[0]).Status);
        Assert.Equal(2, again.Drafts.Single(d => d.Id == ids[0]).History.Count);
        Assert.Equal(DraftStatus.EmlSaved, again.Drafts.Single(d => d.Id == ids[1]).Status);
    }

    [Fact]
    public void Statusuebergaenge()
    {
        var reg = new DraftRegister();
        reg.Add(new DraftRecord { Id = "a" }, Now);
        Assert.True(reg.SetStatus("a", DraftStatus.PreparedInOwa, Now.AddMinutes(1)));
        Assert.False(reg.SetStatus("a", DraftStatus.Skipped, Now.AddMinutes(2)));       // vorbereitet → übersprungen nein
        Assert.False(reg.SetStatus("a", DraftStatus.EmlSaved, Now.AddMinutes(2)));      // nie zurück
        Assert.True(reg.SetStatus("a", DraftStatus.OpenedInOutlook, Now.AddMinutes(3))); // Benutzer öffnet trotzdem
        Assert.False(reg.SetStatus("a", DraftStatus.PreparedInOwa, Now.AddMinutes(4))); // geöffnet → vorbereitet nein
        Assert.True(reg.SetStatus("a", DraftStatus.Done, Now.AddMinutes(5)));
        Assert.False(reg.SetStatus("a", DraftStatus.OpenedInOutlook, Now.AddMinutes(6))); // erledigt ist Ende
        var a = reg.Find("a")!;
        Assert.Equal(DraftStatus.Done, a.Status);
        Assert.Equal(Now.AddMinutes(5), a.StatusAt);
        Assert.Equal([DraftStatus.EmlSaved, DraftStatus.PreparedInOwa, DraftStatus.OpenedInOutlook, DraftStatus.Done],
            a.History.Select(h => h.Status).ToList());

        reg.Add(new DraftRecord { Id = "b" }, Now);
        Assert.True(reg.SetStatus("b", DraftStatus.Skipped, Now, "zwei passende Mails"));
        Assert.Equal("übersprungen: zwei passende Mails", DraftRecord.StatusText(reg.Find("b")!.Status, reg.Find("b")!.StatusReason));
        Assert.True(reg.SetStatus("b", DraftStatus.Done, Now));
    }

    [Fact]
    public void Doppelschutz_geoeffnet_und_vorbereitet_nie_in_auftrag_json()
    {
        var w = WatcherWithReplies(4);
        var ids = SaveAll(w);
        w.SetDraftStatus(ids[0], DraftStatus.OpenedInOutlook);
        w.SetDraftStatus(ids[1], DraftStatus.PreparedInOwa);
        w.SetDraftStatus(ids[2], DraftStatus.Done);

        var task = Path.Combine(_root, "auftrag.txt");
        var order = w.WriteOrder(task)!.Value;
        Assert.Equal(1, order.count);
        var orderIds = DraftRegister.OrderIds(File.ReadAllText(order.orderPath));
        Assert.Equal([ids[3]], orderIds.ToList());

        // Alles ist vergeben: keine neue Auftragsliste
        w.SetDraftStatus(ids[3], DraftStatus.OpenedInOutlook);
        Assert.Null(w.WriteOrder(task));
    }

    [Fact]
    public void Auftrag_enthaelt_Kategorie_nie_Senden_und_nur_Eintraege_aus_auftrag_json()
    {
        var w = WatcherWithReplies(3);
        var ids = SaveAll(w);
        w.SetDraftStatus(ids[0], DraftStatus.OpenedInOutlook);
        var taskPath = Path.Combine(_root, DraftRegister.TaskFileName);
        var (orderPath, count) = w.WriteOrder(taskPath)!.Value;
        var task = File.ReadAllText(taskPath);

        Assert.Equal(2, count);
        Assert.Contains("Agent-Entwurf", task);
        Assert.Contains("Nie auf Senden klicken", task);
        Assert.Contains("nur die Einträge aus auftrag.json", task);
        Assert.Contains(orderPath, task);
        Assert.Contains(Path.Combine(w.DraftsRoot, DraftRegister.PreparedFileName), task);
        Assert.Contains("wörtlich", task);
        Assert.Contains("nicht raten", task);
        Assert.Contains("Arbeits-Chrome", task);
        var order = File.ReadAllText(orderPath);
        Assert.DoesNotContain(ids[0], order);
        Assert.Contains(ids[1], order);
        Assert.Contains(ids[2], order);

        var start = DraftRegister.SessionStart(taskPath);
        Assert.Contains(taskPath, start);
        Assert.Contains("nie auf Senden klicken", start);
        Assert.DoesNotContain("\"", start);
    }

    [Fact]
    public void Status_aus_vorbereitet_json_nur_fuer_Auftragseintraege()
    {
        var w = WatcherWithReplies(3);
        var ids = SaveAll(w);
        w.SetDraftStatus(ids[2], DraftStatus.OpenedInOutlook); // nicht im Auftrag
        w.WriteOrder(Path.Combine(_root, "auftrag.txt"));

        File.WriteAllText(Path.Combine(w.DraftsRoot, DraftRegister.PreparedFileName),
            $$"""{"eintraege": [{"id": "{{ids[0]}}", "status": "vorbereitet"}, {"id": "{{ids[1]}}", "status": "übersprungen", "grund": "zwei passende Mails"}, {"id": "{{ids[2]}}", "status": "vorbereitet"}, {"id": "fremd", "status": "vorbereitet"}]}""");

        Assert.Equal(2, w.ApplyPreparedFiles());
        Assert.Equal(DraftStatus.PreparedInOwa, w.Drafts.Single(d => d.Id == ids[0]).Status);
        var skipped = w.Drafts.Single(d => d.Id == ids[1]);
        Assert.Equal(DraftStatus.Skipped, skipped.Status);
        Assert.Equal("zwei passende Mails", skipped.StatusReason);
        Assert.Equal(DraftStatus.OpenedInOutlook, w.Drafts.Single(d => d.Id == ids[2]).Status); // nicht überschrieben
        Assert.Equal(0, w.ApplyPreparedFiles()); // dieselbe Datei nicht nochmals

        // Das Beispiel im Auftrag versteht der eigene Leser
        var task = DraftRegister.BuildTask("a.json", "v.json", 1);
        var example = task[task.IndexOf("{\"eintraege\"", StringComparison.Ordinal)..].Trim();
        Assert.Equal(0, new DraftRegister().ApplyPrepared(example, new HashSet<string>(), Now));
    }

    /// <summary>Kein Pfad im Code sendet: keine Sende-Aufrufe und keine Sende-Schnittstelle in den Quellen.</summary>
    [Fact]
    public void Kein_Code_ruft_ein_Senden_auf()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "AgentMonitor.sln"))) dir = dir.Parent;
        Assert.NotNull(dir);
        var sources = Directory.GetFiles(Path.Combine(dir!.FullName, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") &&
                        !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .ToList();
        Assert.Contains(sources, f => f.EndsWith("OutlookMail.cs"));
        var forbidden = new System.Text.RegularExpressions.Regex(
            @"\.Send\s*\(|SendReply|ReplyAll\s*\(|\.Reply\s*\(|IMailReplySender|OutlookReplySender|SendChecked|send_email|outlook_send");
        foreach (var f in sources)
        {
            var hits = File.ReadAllLines(f).Select((l, i) => (l, i)).Where(x => forbidden.IsMatch(x.l)).ToList();
            Assert.True(hits.Count == 0, $"{Path.GetFileName(f)}:{(hits.Count > 0 ? hits[0].i + 1 : 0)} {(hits.Count > 0 ? hits[0].l.Trim() : "")}");
        }
        Assert.DoesNotContain(typeof(MailWatcher).GetMethods(), m => m.Name.Contains("Send", StringComparison.Ordinal));
    }
}
