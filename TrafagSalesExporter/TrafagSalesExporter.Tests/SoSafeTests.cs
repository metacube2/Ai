using System.Net.Mail;
using System.Text;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TrafagSalesExporter.Modules.SoSafe;
using TrafagSalesExporter.Services;

namespace TrafagSalesExporter.Tests;

// SoSafe Analytics 2026-12-01. Nur erfundene Daten (Adressen *.test, Gruppen ACL-Test-*), nie der echte Export.
public sealed class SoSafeTests : IDisposable
{
    private const string Kopf = "Kundenname;Kunden-ID;Kampagnenname;Kampagnen-ID;Template ID;Template Name;E-Mail-Betreff;E-Mail-Absender;Benutzer-E-Mail;Vorname des Benutzers;Nachname des Benutzers;Sprache des Benutzers;Nutzergruppe;Mail Status;Gesendet;Geöffnet;Geklickt;Interagiert;Gelernt;Geantwortet;Gemeldet;Mobile;Landingpage";

    private static string Zeile(string mail, string gesendet, string geoeffnet = "", string geklickt = "", string gruppe = "ACL-Test-CH-Mitarbeiter",
        string template = "T1", string betreff = "Paket wartet", string status = "Ausgeliefert", string vorname = "Anna", string nachname = "Muster")
        => $"Firma;K1;Kampagne;C1;{template};Vorlage {template};{betreff};absender@phish.test;{mail};{vorname};{nachname};de;{gruppe};{status};{gesendet};{geoeffnet};{geklickt};;;;;false;true";

    private readonly string _pfad = Path.Combine(Path.GetTempPath(), $"sosafe_{Guid.NewGuid():N}.db");
    private readonly Factory _factory;
    private readonly FakeAd _ad = new();
    private readonly SoSafeOptions _optionen = new();
    private readonly SoSafeService _service;

    public SoSafeTests()
    {
        _factory = new Factory(SoSafeRegistration.VerbindungFuer(_pfad));
        using (var db = _factory.CreateDbContext())
            db.Database.EnsureCreated();
        _service = new SoSafeService(_factory, _ad, new OptionsStub(_optionen),
            new FesteZeit(new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero)), NullLogger<SoSafeService>.Instance);
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        foreach (var f in new[] { _pfad, _pfad + "-wal", _pfad + "-shm" })
            if (File.Exists(f)) File.Delete(f);
    }

    private static Stream Csv(params string[] zeilen)
        => new MemoryStream(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(Kopf + "\r\n" + string.Join("\r\n", zeilen) + "\r\n")).ToArray());

    // ---------------------------------------------------------------- CSV

    [Fact]
    public void Csv_Liest_Kopf_Mit_Bom_Datumswerte_Leere_Felder_Und_Anfuehrungszeichen()
    {
        var text = Kopf + "\n" +
                   "Firma;K1;Kampagne;C1;T1;Vorlage;\"Rechnung; offen \"\"dringend\"\"\";a@x.test;Anna@Beispiel.TEST;Anna;Muster;de;ACL-Test-CH;Ausgeliefert;2026-03-01T07:35:13;;2026-03-01T09:00:00;;;;;false;true\n";
        var r = SoSafeCsv.Lies(new MemoryStream(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(text)).ToArray()));
        Assert.Empty(r.Fehler);
        var z = Assert.Single(r.Zeilen);
        Assert.Equal("anna@beispiel.test", z.Mail);
        Assert.Equal("Rechnung; offen \"dringend\"", z.Betreff);
        Assert.Equal(new DateTime(2026, 3, 1, 7, 35, 13), z.Gesendet);
        Assert.Null(z.Geoeffnet);
        Assert.Equal(new DateTime(2026, 3, 1, 9, 0, 0), z.Geklickt);
        Assert.True(z.Landingpage);
        Assert.False(z.Mobile);
    }

    [Fact]
    public void Csv_Ohne_Pflichtspalten_Meldet_Fehler()
    {
        var r = SoSafeCsv.Lies(new StringReader("Name;Mail\nA;b@x.test\n"));
        Assert.Empty(r.Zeilen);
        Assert.Contains("Spalten fehlen", Assert.Single(r.Fehler));
    }

    // ---------------------------------------------------------------- Import

    [Fact]
    public async Task Import_Ist_Idempotent_Und_Aktualisiert_Dieselbe_Zustellung()
    {
        var a = await _service.ImportiereAsync(Csv(Zeile("a@x.test", "2026-11-02T08:00:00"), Zeile("b@x.test", "2026-11-02T08:00:00")), "eins.csv", "koi");
        Assert.Equal(2, a.Neu);
        var b = await _service.ImportiereAsync(Csv(Zeile("a@x.test", "2026-11-02T08:00:00", "2026-11-02T09:00:00", "2026-11-02T09:01:00")), "zwei.csv", "koi");
        Assert.Equal(0, b.Neu);
        Assert.Equal(1, b.Aktualisiert);
        var d = await _service.LadeAsync();
        Assert.Equal(2, d.Zustellungen.Count);
        Assert.NotNull(d.Zustellungen.Single(z => z.Mail == "a@x.test").Geklickt);
        Assert.Equal(2, d.Importe.Count);
    }

    // ---------------------------------------------------------------- Regeln

    [Theory]
    [InlineData("2026-11-02T08:00:00", "2026-11-02T08:00:30", "2026-11-02T08:00:40", true)]   // 40 s nach Versand
    [InlineData("2026-11-02T08:00:00", null, "2026-11-02T10:00:00", true)]                    // nie geoeffnet
    [InlineData("2026-11-02T08:00:00", "2026-11-02T08:00:30", "2026-11-02T08:01:01", false)]  // 61 s, geoeffnet
    [InlineData("2026-11-02T08:00:00", "2026-11-02T08:00:30", null, false)]                   // kein Klick
    public void Fraglich_Regel(string gesendet, string? geoeffnet, string? geklickt, bool erwartet)
        => Assert.Equal(erwartet, SoSafeAuswertung.IstFraglich(DateTime.Parse(gesendet), geoeffnet is null ? null : DateTime.Parse(geoeffnet),
            geklickt is null ? null : DateTime.Parse(geklickt), 60));

    [Fact]
    public void Fenster_Erstbericht_Und_Wochen()
    {
        var heute = new DateOnly(2026, 12, 1);   // Dienstag
        Assert.Equal((new DateOnly(2026, 6, 1), new DateOnly(2026, 11, 30)), SoSafeAuswertung.Erstbericht(heute, 6));
        Assert.Equal(new DateOnly(2026, 11, 23), SoSafeAuswertung.LetzteWoche(heute));
        Assert.Equal(new DateOnly(2026, 11, 23), SoSafeAuswertung.Wochenstart(new DateOnly(2026, 11, 29)));   // Sonntag
        Assert.Equal(new DateOnly(2026, 11, 30), SoSafeAuswertung.Wochenstart(new DateOnly(2026, 11, 30)));   // Montag

        var z = new List<SsZustellung>
        {
            Klick("rand1@x.test", new DateTime(2026, 6, 1, 0, 0, 0)),      // erster Tag, drin
            Klick("rand2@x.test", new DateTime(2026, 11, 30, 23, 59, 0)),  // gestern, drin
            Klick("raus1@x.test", new DateTime(2026, 5, 31, 23, 59, 0)),   // davor
            Klick("raus2@x.test", new DateTime(2026, 12, 1, 7, 0, 0)),     // heute, nicht im Erstbericht
        };
        var b = SoSafeAuswertung.Bericht(z, Personen(), Regeln(), new DateOnly(2026, 6, 1), new DateOnly(2026, 11, 30), 60, "x", "x");
        Assert.Equal(new[] { "rand1@x.test", "rand2@x.test" }, b.AllePersonen.Select(p => p.Mail).OrderBy(x => x).ToArray());
    }

    [Fact]
    public void Vorgesetzter_Reihenfolge_Hand_Dann_Gruppe_Dann_Ad()
    {
        var regeln = SoSafeAuswertung.RegelnNachGruppe([new SsGruppenregel { Nutzergruppe = "ACL-Test-US", VorgesetzterName = "Gruppenchef", VorgesetzterMail = "Gruppe@X.test" }]);
        var mitAd = new SsPerson { Mail = "p@x.test", ManagerName = "AD Chef", ManagerMail = "ad@x.test" };
        var mitAllem = new SsPerson { Mail = "p@x.test", ManagerName = "AD Chef", ManagerMail = "ad@x.test", OverrideName = "Hand", OverrideMail = "hand@x.test" };

        Assert.Equal(SoSafeQuelle.Override, SoSafeAuswertung.VorgesetzterFuer("ACL-Test-US", mitAllem, regeln)!.Quelle);
        var g = SoSafeAuswertung.VorgesetzterFuer("ACL-Test-US", mitAd, regeln)!;   // Gruppenregel schlaegt AD
        Assert.Equal((SoSafeQuelle.Gruppe, "gruppe@x.test"), (g.Quelle, g.Mail));
        Assert.Equal(SoSafeQuelle.AD, SoSafeAuswertung.VorgesetzterFuer("ACL-Test-CH", mitAd, regeln)!.Quelle);
        Assert.Null(SoSafeAuswertung.VorgesetzterFuer("ACL-Test-CH", new SsPerson { Mail = "p@x.test" }, regeln));
        Assert.Null(SoSafeAuswertung.VorgesetzterFuer("ACL-Test-CH", null, regeln));
    }

    [Fact]
    public void Bericht_Gruppiert_Je_Vorgesetztem_Und_Liste_Ohne_Vorgesetzten()
    {
        var personen = Personen(
            new SsPerson { Mail = "a@x.test", ManagerName = "Chef", ManagerMail = "chef@x.test" },
            new SsPerson { Mail = "b@x.test", ManagerName = "Chef", ManagerMail = "CHEF@x.test" },
            new SsPerson { Mail = "c@x.test", OverrideName = "Hand", OverrideMail = "hand@x.test" });
        var z = new List<SsZustellung>
        {
            Klick("a@x.test", new DateTime(2026, 11, 3, 10, 0, 0)), Klick("a@x.test", new DateTime(2026, 11, 4, 10, 0, 0)),
            Klick("b@x.test", new DateTime(2026, 11, 5, 10, 0, 0)), Klick("c@x.test", new DateTime(2026, 11, 5, 10, 0, 0)),
            Klick("d@x.test", new DateTime(2026, 11, 5, 10, 0, 0)),
        };
        var b = SoSafeAuswertung.Bericht(z, personen, Regeln(), new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30), 60, "x", "x");
        Assert.Equal(2, b.Teams.Count);
        var chef = b.Teams.Single(t => t.Vorgesetzter.Mail == "chef@x.test");
        Assert.Equal(2, chef.Personen.Count);
        Assert.True(chef.Personen.Single(p => p.Mail == "a@x.test").Wiederholt);
        Assert.Equal("d@x.test", Assert.Single(b.OhneVorgesetzten).Mail);
    }

    // ---------------------------------------------------------------- Mail

    [Fact]
    public void Mailtext_Deutsch_Englisch_Und_Nur_Zaehlende_Klicks()
    {
        var de = Team(Person("a@x.test", "ACL-Test-CH-Mitarbeiter", Klick(fraglich: false), Klick(fraglich: true)));
        var m = SoSafeMailText.Erstelle(de, new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 29))!;
        Assert.StartsWith("E-Mail Phishing Simulation", m.Betreff);
        Assert.Contains("Phishing Training (Refresher)", m.Text);   // Regeln noch nicht in Kraft
        Assert.Contains("Die Bedrohung durch Cyberkriminalität", m.Text);   // Begruendung (Vorgabe IT-Leitung)
        Assert.DoesNotContain("Bei Fragen", m.Text);
        Assert.DoesNotContain("HR", m.Text);
        Assert.False(m.HrKopie);
        Assert.Equal(1, m.Klicks);   // fraglicher Klick zaehlt nicht

        var en = SoSafeMailText.Erstelle(Team(Person("b@x.test", "ACL-Test-US-Mitarbeiter", Klick(false))), new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 29))!;
        Assert.StartsWith("Email phishing simulation", en.Betreff);
        Assert.Contains("Phishing training (refresher)", en.Text);
        Assert.Contains("The threat of cybercrime", en.Text);
        Assert.DoesNotContain("Refresher)", en.Text);

        var gemischt = SoSafeMailText.Erstelle(Team(Person("a@x.test", "ACL-Test-AT-Mitarbeiter", Klick(false)), Person("b@x.test", "ACL-Test-IN-Mitarbeiter", Klick(false))),
            new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 29))!;
        Assert.Contains("Phishing Training (Refresher)", gemischt.Text);
        Assert.Contains("Phishing training (refresher)", gemischt.Text);

        Assert.Null(SoSafeMailText.Erstelle(Team(Person("c@x.test", "ACL-Test-CH-Mitarbeiter", Klick(true))), new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 29)));
        Assert.True(SoSafeAuswertung.IstDeutsch("ACL-SoSafe-MSATRDE"));
        Assert.True(SoSafeAuswertung.IstDeutsch("ACL-SoSafe-DE-GFS-Mitarbeiter"));
        Assert.False(SoSafeAuswertung.IstDeutsch("ACL-SoSafe-CZ-Mitarbeiter"));
    }

    [Fact]
    public void Versand_Aus_Wirft_Test_Geht_An_Testempfaenger_Echt_Nur_Einmal()
    {
        var bericht = new SoSafeBericht(new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 29), "KW:2026-11-23", "KW 48",
            [Team(Person("a@x.test", "ACL-Test-CH-Mitarbeiter", Klick(false)))], []);
        var gesendet = new List<MailMessage>();
        void Send(MailMessage m) => gesendet.Add(m);
        var jetzt = new DateTime(2026, 12, 1, 9, 0, 0);

        var aus = new SoSafeMailOptions { Host = "smtp.test", Absender = "ict@x.test" };
        Assert.Throws<InvalidOperationException>(() => SoSafeVersand.Versende(bericht, [], aus, "koi", jetzt, Send));

        var test = new SoSafeMailOptions { Modus = "test", Host = "smtp.test", Absender = "ict@x.test", TestEmpfaenger = "tester@x.test" };
        var t1 = SoSafeVersand.Versende(bericht, [], test, "koi", jetzt, Send);
        Assert.Equal(SoSafeVersand.Test, Assert.Single(t1).Status);
        Assert.Equal("tester@x.test", gesendet.Single().To.Single().Address);
        Assert.StartsWith("[TEST]", gesendet.Single().Subject);

        var echt = new SoSafeMailOptions { Modus = "smtp", Host = "smtp.test", Absender = "ict@x.test" };
        var e1 = SoSafeVersand.Versende(bericht, t1, echt, "koi", jetzt, Send);   // Testversand blockiert nicht
        Assert.Equal(SoSafeVersand.Gesendet, Assert.Single(e1).Status);
        Assert.Equal("a@x.test", gesendet.Last().To.Single().Address);   // 1 Klick bzw. Refresher: an die Person selbst (Versandplan 01.12.)
        Assert.Empty(SoSafeVersand.Versende(bericht, e1, echt, "koi", jetzt, Send));               // einmal je Zeitraum
        Assert.Single(SoSafeVersand.Versende(bericht, e1, echt, "koi", jetzt, Send, erneut: true));  // bewusst erneut

        var fehler = SoSafeVersand.Versende(bericht, [], echt, "koi", jetzt, _ => throw new SmtpException("kaputt"));
        Assert.Equal(SoSafeVersand.Fehler, Assert.Single(fehler).Status);
    }

    [Fact]
    public void Stufe_Zaehlt_Klicks_Ab_Stichtag_Bis_Ende_Des_Zeitraums()
    {
        var z = new List<SsZustellung>
        {
            Klick("a@x.test", new DateTime(2026, 11, 20, 9, 0, 0)),   // vor dem Stichtag: zaehlt nicht fuer die Stufe
            Klick("a@x.test", new DateTime(2026, 12, 2, 9, 0, 0)),
            Klick("a@x.test", new DateTime(2026, 12, 9, 9, 0, 0)),
            Klick("a@x.test", new DateTime(2026, 12, 16, 9, 0, 0)),   // nach dem Zeitraum: zaehlt nicht
            Klick("b@x.test", new DateTime(2026, 12, 8, 9, 0, 0)),
            Klick("c@x.test", new DateTime(2026, 11, 25, 9, 0, 0)),   // nur vor dem Stichtag
        };
        // fraglicher Klick (keine Oeffnung) zaehlt nicht, solange er nicht bestaetigt ist
        z.Add(new SsZustellung { Mail = "b@x.test", Nutzergruppe = "ACL-Test-CH-Mitarbeiter", MailStatus = "Ausgeliefert",
            Gesendet = new DateTime(2026, 12, 9, 9, 0, 0), Geklickt = new DateTime(2026, 12, 9, 9, 0, 10), Betreff = "B" });
        var stichtag = new DateOnly(2026, 12, 1);
        var woche = SoSafeAuswertung.Bericht(z, Personen(), Regeln(), new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 13), 60, "x", "x", stichtag);
        Assert.Equal(2, woche.AllePersonen.Single(p => p.Mail == "a@x.test").Stufe);
        Assert.Equal(1, woche.AllePersonen.Single(p => p.Mail == "b@x.test").Stufe);
        // fruehere Klicks fuer die Mail: nur ab Stichtag und vor dem Zeitraum
        var a = woche.AllePersonen.Single(p => p.Mail == "a@x.test");
        Assert.Equal(new DateTime(2026, 12, 2, 9, 0, 0), Assert.Single(a.FruehereKlicks).Geklickt);
        var team = new SoSafeTeam(new SoSafeVorgesetzter("Chef", "chef@x.test", SoSafeQuelle.AD), [a]);
        var mail = SoSafeMailText.Erstelle(team, new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 13), regelnAb: stichtag)!;
        Assert.Contains("frühere Klicks seit 01.12.2026 (zählen für die Massnahme):", mail.Text);
        Assert.Contains("02.12.2026 09:00", mail.Text);
        // seit 02.12. (Kaderinformation): Klicks vor dem Stichtag im ersten Mail zur Information, sonst gar nicht
        Assert.Contains("frühere Klicks vor dem 01.12.2026 (nur zur Information, zählen nicht für die Massnahme):", mail.Text);
        Assert.Contains("20.11.2026", mail.Text);
        Assert.DoesNotContain("20.11.2026", SoSafeMailText.Erstelle(team, new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 13), regelnAb: stichtag, mitFrueheren: false)!.Text);
        Assert.Contains("2. Klick", mail.Text);
        var erst = SoSafeAuswertung.Bericht(z, Personen(), Regeln(), new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30), 60, "x", "x", stichtag);
        Assert.All(erst.AllePersonen, p => Assert.Equal(0, p.Stufe));
        var ohne = SoSafeAuswertung.Bericht(z, Personen(), Regeln(), new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 13), 60, "x", "x");
        Assert.All(ohne.AllePersonen, p => Assert.Equal(0, p.Stufe));
    }

    [Fact]
    public void Mailtext_Stufen_Mit_Hinweis_Fuer_Hr_Gelbe_Und_Rote_Karte()
    {
        var ab = new DateOnly(2026, 12, 1);
        var team = Team(Person("a@x.test", "ACL-Test-CH-Mitarbeiter", Klick(false)) with { Stufe = 1 },
            Person("b@x.test", "ACL-Test-CH-Mitarbeiter", Klick(false)) with { Stufe = 2 },
            Person("c@x.test", "ACL-Test-CH-Mitarbeiter", Klick(false)) with { Stufe = 3 },
            Person("d@x.test", "ACL-Test-CH-Mitarbeiter", Klick(false)) with { Stufe = 5 });
        var ohneHr = SoSafeMailText.Erstelle(team, new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 13), regelnAb: ab)!;
        Assert.False(ohneHr.HrKopie);   // vorerst ohne Mail an HR (Entscheid 01.12.)
        Assert.DoesNotContain("Hinweis für P&C", ohneHr.Text);
        Assert.Contains("5. Klick: Weitere disziplinarische Massnahmen falls nötig: „rote Karte“", ohneHr.Text);
        Assert.Contains("- 3x Klicken: Gespräch mit Teamleiter und Bereichsleiter (Gesprächsnotizen an P&C): „gelbe Karte“", ohneHr.Text);
        var m = SoSafeMailText.Erstelle(team, new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 13), regelnAb: ab, hrKopie: "hr@x.test")!;
        Assert.True(m.HrKopie);
        Assert.Contains("1. Klick: Verpflichtendes Phishing Training", m.Text);
        Assert.Contains("2. Klick: Gespräch mit Teamleiter (Gesprächsnotizen an P&C)", m.Text);
        Assert.Contains("Hinweis für P&C (in Kopie):", m.Text);
        Assert.Contains("- Person c@x.test: 3. Klick, Achtung: gelbe Karte für diesen Mitarbeitenden", m.Text);
        Assert.Contains("- Person d@x.test: 5. Klick, Achtung: rote Karte für diesen Mitarbeitenden", m.Text);
        Assert.DoesNotContain("Person a@x.test: 1. Klick", m.Text);
        Assert.Contains("Seit dem 01.12.2026 gelten folgende Regeln", m.Text);

        var nurEins = SoSafeMailText.Erstelle(Team(Person("a@x.test", "ACL-Test-CH-Mitarbeiter", Klick(false)) with { Stufe = 1 }),
            new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 13), regelnAb: ab, hrKopie: "hr@x.test")!;
        Assert.False(nurEins.HrKopie);
        Assert.DoesNotContain("Hinweis für P&C", nurEins.Text);
    }

    [Fact]
    public void Versand_Hr_In_Kopie_Nur_Echt_Und_Im_Test_Nur_Als_Hinweis()
    {
        var bericht = new SoSafeBericht(new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 13), "KW:2026-12-07", "KW 50",
            [Team(Person("a@x.test", "ACL-Test-CH-Mitarbeiter", Klick(false)) with { Stufe = 2, Vorgesetzter = new SoSafeVorgesetzter("Chef", "chef@x.test", SoSafeQuelle.AD) })], []);
        var gesendet = new List<MailMessage>();
        void Send(MailMessage m) => gesendet.Add(m);
        var jetzt = new DateTime(2026, 12, 14, 9, 0, 0);

        var test = new SoSafeMailOptions { Modus = "test", Host = "smtp.test", Absender = "ict@x.test", TestEmpfaenger = "tester@x.test",
            RegelnAb = "2026-12-01", HrKopie = "hr@x.test" };
        SoSafeVersand.Versende(bericht, [], test, "koi", jetzt, Send);
        Assert.Empty(gesendet.Single().CC);
        Assert.Contains("[TEST] Kopie ginge an: hr@x.test", gesendet.Single().Body);

        var echtOhneHr = new SoSafeMailOptions { Modus = "smtp", Host = "smtp.test", Absender = "ict@x.test", RegelnAb = "2026-12-01" };
        Assert.True(echtOhneHr.Bereit);   // ohne HR-Adresse darf versendet werden, dann ohne Kopie
        SoSafeVersand.Versende(bericht, [], echtOhneHr, "koi", jetzt, Send);
        Assert.Empty(gesendet.Last().CC);
        Assert.DoesNotContain("Hinweis für P&C", gesendet.Last().Body);
        var echt = new SoSafeMailOptions { Modus = "smtp", Host = "smtp.test", Absender = "ict@x.test", RegelnAb = "2026-12-01", HrKopie = "hr@x.test; hr2@x.test" };
        Assert.True(echt.Bereit);
        var e = SoSafeVersand.Versende(bericht, [], echt, "koi", jetzt, Send);
        Assert.Equal(new[] { "hr@x.test", "hr2@x.test" }, gesendet.Last().CC.Select(c => c.Address).ToArray());
        Assert.Equal("chef@x.test (Cc P&C)", Assert.Single(e).Empfaenger);
        Assert.Contains(new SoSafeMailOptions { Modus = "test", Absender = "a@x.test", Host = "h", TestEmpfaenger = "t@x.test", RegelnAb = "01.12.2026" }.Fehlt(),
            f => f.Contains("JJJJ-MM-TT"));
    }

    // Seit 02.12.2026 nach der Kaderinformation Oscar: Schweiz jede Woche an den Teamleiter mit allen Klickenden, Bereichsleiter in Kopie;
    // 1. Klick zusaetzlich an die Person; Tochtergesellschaften ab 2 an den Laenderverantwortlichen; P&C-Log, sobald eine Adresse da ist.
    [Fact]
    public void Versandplan_Nach_Kaderinformation()
    {
        var tl = new SoSafeVorgesetzter("Team Leiter", "tl@x.test", SoSafeQuelle.AD);
        var tl2 = new SoSafeVorgesetzter("Ohne Chef", "tl2@x.test", SoSafeQuelle.AD);
        var cx = new SoSafeVorgesetzter("Land Chef", "cx@x.test", SoSafeQuelle.Gruppe);
        SoSafeKlickPerson P(string mail, string gruppe, int stufe, SoSafeVorgesetzter? v, bool deaktiviert = false)
            => Person(mail, gruppe, Klick(false)) with { Stufe = stufe, Vorgesetzter = v, AdDeaktiviert = deaktiviert };
        var b = new SoSafeBericht(new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 13), "KW:2026-12-07", "KW 50",
            [Team(P("eins@x.test", "ACL-Test-CH-Mitarbeiter", 1, tl), P("zwei@x.test", "ACL-Test-CH-Mitarbeiter", 2, tl),
                P("drei@x.test", "ACL-Test-CH-Mitarbeiter", 3, tl), P("vier@x.test", "ACL-Test-CH-Mitarbeiter", 4, tl2),
                P("tg@x.test", "ACL-Test-US-Mitarbeiter", 2, cx), P("weg@x.test", "ACL-Test-CH-Mitarbeiter", 1, tl, deaktiviert: true))],
            [P("ohne@x.test", "ACL-Test-CH-Mitarbeiter", 2, null)]);
        var plan = SoSafeVersandPlan.Erstelle(b, new DateOnly(2026, 12, 1),
            mail => mail == "tl@x.test" ? new SoSafeVorgesetzter("Bereich Leiter", "BL@x.test", SoSafeQuelle.AD) : null);

        var person = Assert.Single(plan.Mails, m => m.Rolle == SoSafeRolle.Mitarbeitende);
        Assert.Equal("eins@x.test", person.Mail);
        var tlPlan = Assert.Single(plan.Mails, m => m.Mail == "tl@x.test");
        Assert.Equal(SoSafeRolle.Teamleiter, tlPlan.Rolle);
        Assert.Equal(["drei@x.test", "eins@x.test", "weg@x.test", "zwei@x.test"], tlPlan.Personen.Select(p => p.Mail).Order());   // alle Stufen
        Assert.Equal("bl@x.test", Assert.Single(tlPlan.Kopie).Mail);
        Assert.DoesNotContain(plan.Mails, m => m.Rolle == SoSafeRolle.Bereichsleiter);
        var ohneBl = Assert.Single(plan.Mails, m => m.Mail == "tl2@x.test");   // Bereichsleiter fehlt: ohne Kopie, mit Hinweis
        Assert.Empty(ohneBl.Kopie);
        Assert.Contains(plan.Hinweise, h => h.Contains("Ohne Chef: Bereichsleiter nicht im AD"));
        Assert.Equal(SoSafeRolle.Laenderverantwortlicher, Assert.Single(plan.Mails, m => m.Mail == "cx@x.test").Rolle);
        Assert.Contains(plan.Hinweise, h => h.Contains("deaktiviert"));
        Assert.Contains(plan.Hinweise, h => h.Contains("kein Teamleiter hinterlegt"));
        Assert.Contains(plan.Hinweise, h => h.Contains("P&C-Log nicht geplant"));
        Assert.Equal(4, plan.Mails.Count);

        var tlMail = SoSafeMailText.FuerPlan(tlPlan, b.Von, b.Bis, new DateOnly(2026, 12, 1));
        Assert.StartsWith("E-Mail Phishing Simulation: Klicks in Ihrem Team", tlMail.Betreff);
        Assert.Contains("Diese Mail geht in Kopie an Bereich Leiter (Bereichsleiter).", tlMail.Text);
        Assert.Contains("3. Klick: Gespräch mit Teamleiter und Bereichsleiter (Gesprächsnotizen an P&C)", tlMail.Text);
        Assert.Contains("ab dem 3. Klick zusammen mit dem Bereichsleiter", tlMail.Text);
        Assert.DoesNotContain("HR", tlMail.Text);
        var pm = SoSafeMailText.FuerPlan(person, b.Von, b.Bis, new DateOnly(2026, 12, 1), "test@x.test");
        Assert.Contains("[TEST] Diese Mail ginge an: Person eins@x.test <eins@x.test> (Mitarbeitende)", pm.Text);
        Assert.Contains("Für Sie gilt deshalb: Verpflichtendes Phishing Training", pm.Text);
        Assert.Contains("Die Bedrohung durch Cyberkriminalität", pm.Text);
        Assert.False(pm.HrKopie);
        Assert.Contains("Please hold or arrange the conversation",
            SoSafeMailText.FuerPlan(plan.Mails.Single(m => m.Mail == "cx@x.test"), b.Von, b.Bis, new DateOnly(2026, 12, 1)).Text);

        // P&C-Log: alle Personen, erste Adresse An, weitere Kopie, nur deutsch
        var mitPnc = SoSafeVersandPlan.Erstelle(b, new DateOnly(2026, 12, 1), _ => null, ["pc@x.test", "pc2@x.test"]);
        var log = Assert.Single(mitPnc.Mails, m => m.Rolle == SoSafeRolle.PundC);
        Assert.Equal(("pc@x.test", "pc2@x.test", 7), (log.Mail, log.Kopie.Single().Mail, log.Personen.Count));
        var logText = SoSafeMailText.FuerPlan(log, b.Von, b.Bis, new DateOnly(2026, 12, 1));
        Assert.StartsWith("E-Mail Phishing Simulation: Log für P&C", logText.Betreff);
        Assert.Contains("Vorgesetzter: Land Chef", logText.Text);
        Assert.DoesNotContain("Dear", logText.Text);

        // ohne Stichtag: Refresher an jede Person, Schweiz trotzdem an den Teamleiter, Tochtergesellschaften nicht
        var ohne = SoSafeVersandPlan.Erstelle(b, null, _ => null);
        Assert.Equal(6, ohne.Anzahl(SoSafeRolle.Mitarbeitende));   // 7 Personen, weg@ deaktiviert
        Assert.Equal(2, ohne.Anzahl(SoSafeRolle.Teamleiter));
        Assert.Equal(0, ohne.Anzahl(SoSafeRolle.Laenderverantwortlicher));
    }

    // Kaderinformation 02.12.: fruehere Klicks nur im ersten Mail an einen Empfaenger; vor dem Stichtag nur zur Information.
    [Fact]
    public void Fruehere_Klicks_Nur_Im_Ersten_Mail()
    {
        var tl = new SoSafeVorgesetzter("Team Leiter", "tl@x.test", SoSafeQuelle.AD);
        var alt = new SoSafeKlick(7, new DateTime(2026, 7, 1, 8, 0, 0), new DateTime(2026, 7, 1, 9, 0, 0), null, "Alte Mail", false, false, null);
        var p = Person("a@x.test", "ACL-Test-CH-Mitarbeiter", Klick(false)) with { Stufe = 1, Vorgesetzter = tl, VorStichtag = [alt] };
        var b = new SoSafeBericht(new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 13), "KW:2026-12-07", "KW 50", [Team(p)], []);
        var gm = Assert.Single(SoSafeVersandPlan.Erstelle(b, new DateOnly(2026, 12, 2), _ => null).Mails, m => m.Rolle == SoSafeRolle.Teamleiter);
        var erstes = SoSafeMailText.FuerPlan(gm, b.Von, b.Bis, new DateOnly(2026, 12, 2), mitFrueheren: true).Text;
        Assert.Contains("frühere Klicks vor dem 02.12.2026 (nur zur Information, zählen nicht für die Massnahme):", erstes);
        Assert.Contains("„Alte Mail“", erstes);
        var spaeter = SoSafeMailText.FuerPlan(gm, b.Von, b.Bis, new DateOnly(2026, 12, 2), mitFrueheren: false).Text;
        Assert.DoesNotContain("Alte Mail", spaeter);
        Assert.Contains("Massnahme: 1. Klick", spaeter);

        Assert.Equal(["tl@x.test"], SoSafeOutbox.SchonAngeschrieben([
            new SsMailProtokoll { VorgesetzterMail = "TL@x.test", Status = SoSafeVersand.Gesendet },
            new SsMailProtokoll { VorgesetzterMail = "test@x.test", Status = SoSafeVersand.Test }]).Select(x => x.ToLowerInvariant()));
    }

    // Wunsch Ingo 02.12.: offenen Outbox-Eintrag von Hand anpassen (An, Cc, Bcc, Betreff, Text), nur eigene Domaene, Absender fest.
    [Fact]
    public async Task Outbox_Eintrag_Anpassen()
    {
        var tl = new SoSafeVorgesetzter("Team Leiter", "tl@x.test", SoSafeQuelle.AD);
        var bericht = new SoSafeBericht(new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 13), "KW:2026-12-07", "KW 50",
            [Team(Person("eins@x.test", "ACL-Test-CH-Mitarbeiter", Klick(false)) with { Stufe = 2, Vorgesetzter = tl })], []);
        _optionen.Mail = new SoSafeMailOptions { Modus = "echt", Host = "smtp.test", Absender = "ict@x.test", RegelnAb = "2026-12-02" };
        await _service.InOutboxAsync(bericht, "koi", erneut: false);
        var e = Assert.Single((await _service.LadeAsync()).Outbox!, x => x.An == "tl@x.test");

        await _service.OutboxAnpassenAsync(e.Id, "Neu Leiter", " Neu@X.test ", "bl@x.test; neu@x.test", "archiv@x.test", "Betreff neu", "Text\r\nneu", "ad");
        var a = Assert.Single((await _service.LadeAsync()).Outbox!, x => x.Id == e.Id);
        Assert.Equal(("Neu Leiter", "neu@x.test", "bl@x.test", "archiv@x.test", "Betreff neu", "Text\nneu"), (a.EmpfaengerName, a.An, a.Cc, a.Bcc, a.Betreff, a.Text));
        Assert.StartsWith("ad ", a.Angepasst);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.OutboxAnpassenAsync(e.Id, "X", "jemand@extern.test", null, null, "B", "T", "ad"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.OutboxAnpassenAsync(e.Id, "X", "a@x.test; b@x.test", null, null, "B", "T", "ad"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.OutboxAnpassenAsync(e.Id, "X", "a@x.test", "kaputt", null, "B", "T", "ad"));

        // echter Versand nimmt die angepassten Werte
        var mails = new List<MailMessage>();
        Assert.Equal((1, 0), await _service.OutboxSendenAsync([e.Id], "koi", mails.Add));
        var m = Assert.Single(mails);
        Assert.Equal(("neu@x.test", "bl@x.test", "archiv@x.test", "Betreff neu", "ict@x.test"),
            (m.To.Single().Address, m.CC.Single().Address, m.Bcc.Single().Address, m.Subject, m.From!.Address));
        // gesendet: nicht mehr anpassbar
        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.OutboxAnpassenAsync(e.Id, "X", "a@x.test", null, null, "B", "T", "ad"));
    }

    // Wunsch Ingo 02.12.: Musterfaelle fuer jede Stufe und Rolle in der Outbox, erfunden, nur Testversand.
    [Fact]
    public async Task Musterfaelle_Alle_Rollen_Nur_Testversand()
    {
        _optionen.Mail = new SoSafeMailOptions { Modus = "echt", Host = "smtp.test", Absender = "ict@x.test", RegelnAb = "2026-12-02",
            PncLog = "echt-pc@x.test" };
        var (neu, ersetzt, _) = await _service.MusterInOutboxAsync("koi");
        Assert.Equal((5, 0), (neu, ersetzt));   // Personenmails Anna und Emma (1. Klick), Teamleiter (Anna bis Daniel), Land (Frank), P&C-Log
        var ob = (await _service.LadeAsync()).Outbox!.Where(e => e.Zeitraum == SoSafeMuster.Schluessel).ToList();
        Assert.All(ob, e => Assert.EndsWith("@" + SoSafeMuster.Domaene, e.An));
        var tl = Assert.Single(ob, e => e.An == SoSafeMuster.Teamleiter.Mail);
        Assert.Equal(SoSafeMuster.BereichsleiterMuster.Mail, tl.Cc);
        Assert.Contains("„gelbe Karte“", tl.Text);
        Assert.Contains("„rote Karte“", tl.Text);
        Assert.Contains("nur zur Information", tl.Text);
        Assert.Contains("Dear Muster Länderverantwortlicher", Assert.Single(ob, e => e.An == SoSafeMuster.Land.Mail).Text);
        Assert.Equal(SoSafeMuster.PncAdresse, Assert.Single(ob, e => e.Rolle == "P&C (Log)").An);   // nie die echte P&C-Adresse
        Assert.Equal("Musterfälle (erfunden, nur Test)", SoSafeSeite.ZeitraumText(tl.Zeitraum));

        // nochmals: ersetzt, nicht verdoppelt
        Assert.Equal((0, 5, 0), await _service.MusterInOutboxAsync("koi"));
        // echter Versand abgewiesen, Testversand geht
        var mails = new List<MailMessage>();
        Assert.Equal((0, 1), await _service.OutboxSendenAsync([tl.Id], "koi", mails.Add));
        Assert.Empty(mails);
        Assert.Equal((1, 0), await _service.OutboxTestAsync([tl.Id], "ingo@x.test", "koi", mails.Add));
        Assert.Equal("ingo@x.test", Assert.Single(mails).To.Single().Address);
    }

    // Offene Outbox-Eintraege eines Zeitraums, deren Empfaenger nicht mehr im Plan steht, werden beim Ablegen verworfen.
    [Fact]
    public void Ablegen_Verwirft_Nicht_Mehr_Geplante_Eintraege()
    {
        var tl = new SoSafeVorgesetzter("Team Leiter", "tl@x.test", SoSafeQuelle.AD);
        var b = new SoSafeBericht(new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 13), "KW:2026-12-07", "KW 50",
            [Team(Person("a@x.test", "ACL-Test-CH-Mitarbeiter", Klick(false)) with { Stufe = 2, Vorgesetzter = tl })], []);
        var o = new SoSafeMailOptions { Modus = "echt", Host = "h", Absender = "ict@x.test", RegelnAb = "2026-12-02" };
        var alt = new SsOutbox { Id = 9, Zeitraum = "KW:2026-12-07", An = "bl-alt@x.test", Status = SoSafeOutbox.Test };
        var anders = new SsOutbox { Id = 10, Zeitraum = "KW:2026-11-30", An = "bl-alt@x.test", Status = SoSafeOutbox.Entwurf };
        var (neu, ersetzt, verworfen) = SoSafeOutbox.Ablegen(b, o, "koi", new DateTime(2026, 12, 14, 8, 0, 0), [], [alt, anders], false, _ => null);
        Assert.Equal(SoSafeOutbox.Verworfen, Assert.Single(verworfen).Status);
        Assert.Equal(SoSafeOutbox.Entwurf, anders.Status);   // anderer Zeitraum bleibt
        Assert.Equal(["tl@x.test"], neu.Select(e => e.An));
        Assert.Empty(ersetzt);
    }

    [Fact]
    public async Task Outbox_Ablegen_Zeigt_Echte_Empfaenger_Und_Versendet_Nur_Markierte()
    {
        var tl = new SoSafeVorgesetzter("Team Leiter", "tl@x.test", SoSafeQuelle.AD);
        var bericht = new SoSafeBericht(new DateOnly(2026, 12, 7), new DateOnly(2026, 12, 13), "KW:2026-12-07", "KW 50",
            [Team(Person("eins@x.test", "ACL-Test-CH-Mitarbeiter", Klick(false)) with { Stufe = 1, Vorgesetzter = tl },
                  Person("zwei@x.test", "ACL-Test-CH-Mitarbeiter", Klick(false)) with { Stufe = 2, Vorgesetzter = tl })], []);
        _optionen.Mail = new SoSafeMailOptions { Modus = "test", Host = "smtp.test", Absender = "ict@x.test", TestEmpfaenger = "tester@x.test",
            RegelnAb = "2026-12-01", HrKopie = "hr@x.test", BccKopie = "archiv@x.test" };

        var (neu, ersetzt, verworfen) = await _service.InOutboxAsync(bericht, "koi", erneut: false);
        Assert.Equal((2, 0, 0), (neu, ersetzt, verworfen));
        var ob = (await _service.LadeAsync()).Outbox!;
        var person = Assert.Single(ob, e => e.An == "eins@x.test");
        var chef = Assert.Single(ob, e => e.An == "tl@x.test");
        Assert.Equal(("Mitarbeitende", "", "archiv@x.test"), (person.Rolle, person.Cc, person.Bcc));
        Assert.Equal(("Teamleiter", "hr@x.test"), (chef.Rolle, chef.Cc));
        Assert.All(ob, e => Assert.Equal(SoSafeOutbox.Entwurf, e.Status));
        Assert.DoesNotContain("[TEST]", chef.Text);

        // nochmals ablegen: offene Eintraege werden ersetzt, nicht verdoppelt
        Assert.Equal((0, 2, 0), await _service.InOutboxAsync(bericht, "koi", erneut: false));

        // Testversand (Alex, ICT): nur an eine Adresse der Absender-Domaene, unabhaengig vom Modus, Status bleibt
        var tests = new List<MailMessage>();
        Assert.Equal((1, 0), await _service.OutboxTestAsync([chef.Id], "Alex@x.test", "ad", tests.Add));
        Assert.Equal("alex@x.test", Assert.Single(tests).To.Single().Address);
        Assert.Contains("[TEST] Diese Mail ginge an: Team Leiter <tl@x.test> (Teamleiter)", tests[0].Body);
        Assert.Equal(SoSafeOutbox.Entwurf, (await _service.LadeAsync()).Outbox!.Single(e => e.An == "tl@x.test").Status);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.OutboxTestAsync([chef.Id], "jemand@extern.test", "ad", tests.Add));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.OutboxTestAsync([chef.Id], "a@x.test; b@x.test", "ad", tests.Add));

        // Test: nur der markierte geht raus, an den Testempfaenger, mit den echten Empfaengern im Kopf
        var gesendet = new List<MailMessage>();
        Assert.Equal((1, 0), await _service.OutboxSendenAsync([chef.Id], "koi", gesendet.Add));
        var m = Assert.Single(gesendet);
        Assert.Equal("tester@x.test", m.To.Single().Address);
        Assert.Empty(m.CC);
        Assert.Contains("[TEST] Diese Mail ginge an: Team Leiter <tl@x.test> (Teamleiter)", m.Body);
        Assert.Contains("[TEST] Cc: hr@x.test", m.Body);
        Assert.Contains("[TEST] Bcc: archiv@x.test", m.Body);
        ob = (await _service.LadeAsync()).Outbox!;
        Assert.Equal(SoSafeOutbox.Test, ob.Single(e => e.An == "tl@x.test").Status);
        Assert.Equal(SoSafeOutbox.Entwurf, ob.Single(e => e.An == "eins@x.test").Status);

        // echt: An/Cc/Bcc wie angezeigt, danach gesendet und einmal je Zeitraum
        _optionen.Mail = new SoSafeMailOptions { Modus = "smtp", Host = "smtp.test", Absender = "ict@x.test", RegelnAb = "2026-12-01",
            HrKopie = "hr@x.test", BccKopie = "archiv@x.test" };
        Assert.Equal((1, 0), await _service.OutboxSendenAsync([chef.Id], "koi", gesendet.Add));
        var echt = gesendet.Last();
        Assert.Equal(("tl@x.test", "hr@x.test", "archiv@x.test"), (echt.To.Single().Address, echt.CC.Single().Address, echt.Bcc.Single().Address));
        Assert.Equal(SoSafeOutbox.Gesendet, (await _service.LadeAsync()).Outbox!.Single(e => e.An == "tl@x.test").Status);
        // erneut ablegen: der gesendete Teamleiter kommt nicht mehr, nur der offene Personen-Eintrag wird ersetzt
        Assert.Equal((0, 1, 0), await _service.InOutboxAsync(bericht, "koi", erneut: false));

        // verwerfen: verschwindet aus der Outbox
        await _service.OutboxVerwerfenAsync([person.Id]);
        Assert.DoesNotContain((await _service.LadeAsync()).Outbox!, e => e.An == "eins@x.test");
    }

    [Fact]
    public void Mailoptionen_Melden_Was_Fehlt()
    {
        var o = new SoSafeMailOptions { Modus = "smtp", Host = "smtp.test", Absender = "ict@x.test", Benutzer = "ict@x.test" };
        Assert.Contains(o.Fehlt(), f => f.Contains("SoSafe__Mail__Passwort"));
        o.Passwort = "erfunden";
        Assert.True(o.Bereit);
        Assert.False(new SoSafeMailOptions().Bereit);
        Assert.Contains(new SoSafeMailOptions { Modus = "test", Host = "h", Absender = "a@x.test" }.Fehlt(), f => f.Contains("Testempfänger"));
    }

    // ---------------------------------------------------------------- Statistik

    [Fact]
    public void Statistik_Klickrate_Wiederholer_Und_Vorlagen()
    {
        var z = new List<SsZustellung>();
        for (var i = 0; i < 25; i++)
            z.Add(Zustellung($"p{i}@x.test", new DateTime(2026, 11, 2, 8, 0, 0), "T-A"));
        z.Add(Zustellung("x@x.test", new DateTime(2026, 11, 2, 8, 0, 0), "T-B", status: "Unbekannt"));   // zaehlt nicht als zugestellt
        // p0 zweimal echt, p1 einmal echt, p2 einmal fraglich
        z[0].Geoeffnet = z[0].Gesendet.AddMinutes(5); z[0].Geklickt = z[0].Gesendet.AddMinutes(6);
        z.Add(Zustellung("p0@x.test", new DateTime(2026, 11, 9, 8, 0, 0), "T-A", geklickt: true));
        z[1].Geoeffnet = z[1].Gesendet.AddMinutes(5); z[1].Geklickt = z[1].Gesendet.AddMinutes(6);
        z[2].Geklickt = z[2].Gesendet.AddSeconds(10);

        var s = SoSafeStatistik.Rechne(z, Personen(), Regeln(), new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30), null, 60, 4);
        Assert.Equal(26, s.Kennzahlen.Zustellungen);
        Assert.Equal(3, s.Kennzahlen.Fehlklicks);
        Assert.Equal(1, s.Kennzahlen.Fraglich);
        Assert.Equal(3.0 / 26, s.Kennzahlen.Klickrate!.Value, 6);
        Assert.Equal(2, s.Kennzahlen.PersonenMitFehlklick);
        Assert.Equal(1, s.Kennzahlen.Wiederholer);
        Assert.Equal(2, s.Kennzahlen.OhneVorgesetzten);
        Assert.Equal(new[] { 1, 1, 0, 0, 0 }, s.Wiederholer.Select(w => w.Personen).ToArray());
        Assert.Equal("T-A", Assert.Single(s.Vorlagen).Bezeichnung);   // T-B unter der Mindestzahl
        Assert.Equal(4, s.Wochen.Count);
        Assert.Equal(3, s.Heatmap.Cast<int>().Sum());
    }

    // ---------------------------------------------------------------- Zugang

    [Fact]
    public void Zugang_Nur_Mit_Gesetztem_Passwort()
    {
        var o = new SoSafeOptions();
        var access = new SoSafeAccessService(new OptionsStub(o));
        Assert.False(access.IsConfigured);
        Assert.False(access.TryUnlock("Sosafe", "irgendwas"));
        o.LoginPasswordHash = AccessPasswordSettingsWriter.HashPassword("erfunden-123");
        Assert.True(access.IsConfigured);
        Assert.False(access.TryUnlock("Sosafe", "falsch"));
        Assert.True(access.TryUnlock("sosafe", "erfunden-123"));   // Benutzer ohne Gross/Klein
        access.Lock();
        Assert.False(access.IsUnlocked);
    }

    [Fact]
    public async Task Ad_Aktualisierung_Und_Override()
    {
        await _service.ImportiereAsync(Csv(
            Zeile("a@x.test", "2026-11-02T08:00:00", "2026-11-02T09:00:00", "2026-11-02T09:05:00"),
            Zeile("b@x.test", "2026-11-02T08:00:00", "2026-11-02T09:00:00", "2026-11-02T09:05:00", gruppe: "ACL-Test-DE"),
            Zeile("c@x.test", "2026-11-02T08:00:00")), "f.csv", "koi");
        _ad.Treffer["a@x.test"] = new SoSafeAdTreffer("a", false, "Chef A", "chef.a@x.test");
        var r = await _service.AktualisiereAdAsync(nurFehlende: true);
        Assert.Equal((2, 1, 1, 0), r);   // nur Klicker, b nicht im AD
        await _service.SetzeOverrideAsync("B@x.test", "Hand", "hand@x.test", "koi");
        await _service.SpeichereRegelAsync("ACL-Test-CH-Mitarbeiter", "Regel", "regel@x.test", "koi");
        var d = await _service.LadeAsync();
        var b = SoSafeAuswertung.Bericht(d.Zustellungen, d.Personen, d.Regeln, new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30), 60, "x", "x");
        Assert.Equal(SoSafeQuelle.Gruppe, b.AllePersonen.Single(p => p.Mail == "a@x.test").Vorgesetzter!.Quelle);
        Assert.Equal(SoSafeQuelle.Override, b.AllePersonen.Single(p => p.Mail == "b@x.test").Vorgesetzter!.Quelle);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.SpeichereRegelAsync("G", "x", "keine-mail", "koi"));
    }

    // 02.12.2026 (Pruefliste Bezeichnungen, „korrigieren alles“): Modus heisst „echt“, „smtp“ bleibt als alter Wert gueltig;
    // Zeitraum und Outbox-Status lesbar statt als Schluessel.
    [Fact]
    public void Bezeichnungen_Modus_Echt_Zeitraum_Und_Outboxstatus()
    {
        var echt = new SoSafeMailOptions { Modus = "echt", Weg = "smtp", Host = "smtp.test", Absender = "ict@x.test" };
        Assert.True(echt.IstSmtp);
        Assert.Equal("echt", echt.ModusText);
        Assert.True(echt.Bereit);
        Assert.Equal("echt", new SoSafeMailOptions { Modus = "SMTP" }.ModusText);
        Assert.Equal("test", new SoSafeMailOptions { Modus = "test" }.ModusText);
        var aus = new SoSafeMailOptions();
        Assert.Equal("aus", aus.ModusText);
        Assert.Contains(aus.Fehlt(), f => f.Contains("„echt“"));

        Assert.Equal("KW 48/2026 (23.11. bis 29.11.2026)", SoSafeSeite.ZeitraumText("KW:2026-11-23"));
        Assert.Equal("Erstbericht 01.06.2026 bis 30.11.2026", SoSafeSeite.ZeitraumText("6M:2026-06-01:2026-11-30"));
        Assert.Equal("irgendwas", SoSafeSeite.ZeitraumText("irgendwas"));
        Assert.Equal("im Test gesendet (offen)", SoSafeSeite.OutboxStatusText(SoSafeOutbox.Test));
        Assert.Equal("Entwurf", SoSafeSeite.OutboxStatusText(SoSafeOutbox.Entwurf));
        Assert.Equal("Länderverantwortlicher", SoSafeVersandPlan.RolleText(SoSafeRolle.Laenderverantwortlicher));
    }

    // 02.12.2026 (Wunsch Ingo): Reiter als Unterpunkte im linken Menue; die Liste muss zur Reihenfolge der MudTabs passen.
    [Fact]
    public void Reiter_Adressen_Passen_Zu_Den_Tabs_Der_Seite()
    {
        Assert.Null(SoSafeSeite.ReiterIndex(null));
        Assert.Null(SoSafeSeite.ReiterIndex("gibtsnicht"));
        Assert.Equal(0, SoSafeSeite.ReiterIndex("erstbericht"));
        Assert.Equal(6, SoSafeSeite.ReiterIndex("Outbox"));
        Assert.Equal(7, SoSafeSeite.ReiterIndex("versand"));

        var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."));
        var seite = File.ReadAllText(Path.Combine(root, "Modules", "SoSafe", "SoSafePage.razor"));
        var tabs = System.Text.RegularExpressions.Regex.Matches(seite, @"<MudTabPanel Text=""@?\(?\$?""?([^""(]*)").Select(m => m.Groups[1].Value.Trim().ToLowerInvariant()).ToList();
        Assert.Equal(SoSafeSeite.Reiter.Count, tabs.Count);
        Assert.StartsWith("erstbericht", tabs[0]);
        Assert.Equal("wochen", tabs[1]);
        Assert.StartsWith("fraglich", tabs[2]);
        Assert.StartsWith("ohne vorgesetzten", tabs[3]);
        Assert.StartsWith("gruppen", tabs[4]);
        Assert.Equal("import", tabs[5]);
        Assert.StartsWith("outbox", tabs[6]);
        Assert.Equal("versand", tabs[7]);
    }

    // ---------------------------------------------------------------- Hilfen

    private static SsZustellung Klick(string mail, DateTime geklickt)
        => new() { Mail = mail, Vorname = mail, Nutzergruppe = "ACL-Test-CH-Mitarbeiter", MailStatus = "Ausgeliefert", Gesendet = geklickt.AddHours(-2), Geoeffnet = geklickt.AddMinutes(-1), Geklickt = geklickt, Betreff = "B" };

    private static SsZustellung Zustellung(string mail, DateTime gesendet, string template, string status = "Ausgeliefert", bool geklickt = false)
        => new() { Mail = mail, Nutzergruppe = "ACL-Test-CH-Mitarbeiter", MailStatus = status, Gesendet = gesendet, TemplateName = template,
            Geoeffnet = geklickt ? gesendet.AddMinutes(5) : null, Geklickt = geklickt ? gesendet.AddMinutes(6) : null };

    private static SoSafeKlick Klick(bool fraglich)
        => new(1, new DateTime(2026, 11, 24, 8, 0, 0), new DateTime(2026, 11, 24, 9, 0, 0), null, "Paket wartet", fraglich, false, null);

    private static SoSafeKlickPerson Person(string mail, string gruppe, params SoSafeKlick[] klicks)
        => new(mail, "Person " + mail, gruppe, true, false, null, klicks.ToList());

    private static SoSafeTeam Team(params SoSafeKlickPerson[] leute)
        => new(new SoSafeVorgesetzter("Chef", "chef@x.test", SoSafeQuelle.AD), leute.ToList());

    private static Dictionary<string, SsPerson> Personen(params SsPerson[] p) => p.ToDictionary(x => x.Mail, StringComparer.OrdinalIgnoreCase);
    private static Dictionary<string, SsGruppenregel> Regeln() => new(StringComparer.Ordinal);

    private sealed class Factory(string cs) : IDbContextFactory<SoSafeDbContext>
    {
        public SoSafeDbContext CreateDbContext() => new(new DbContextOptionsBuilder<SoSafeDbContext>().UseSqlite(cs).Options);
    }

    private sealed class OptionsStub(SoSafeOptions value) : IOptionsMonitor<SoSafeOptions>
    {
        public SoSafeOptions CurrentValue => value;
        public SoSafeOptions Get(string? name) => value;
        public IDisposable? OnChange(Action<SoSafeOptions, string?> listener) => null;
    }

    private sealed class FesteZeit(DateTimeOffset jetzt) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => jetzt;
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    private sealed class FakeAd : ISoSafeAd
    {
        public Dictionary<string, SoSafeAdTreffer> Treffer { get; } = new(StringComparer.OrdinalIgnoreCase);
        public SoSafeAdTreffer? Suche(string mail) => Treffer.GetValueOrDefault(mail);
    }
}
