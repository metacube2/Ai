using System.Text.Json.Nodes;
using TrafagSalesExporter.Services.Shopfloor;

namespace TrafagSalesExporter.Tests;

/// <summary>Mail Fabio 27.11.2026 (erneut 30.11.): Punkte 14 bis 20 (Go-for-it, Aenderungen, Ablauf, Gaeste, Pendenz aus Status,
/// Materialverfuegbarkeit, Radar-Ziel).</summary>
public class ShopfloorPaket2711Tests
{
    private static ShopfloorConfig Cfg() => ShopfloorConfig.Load(Path.Combine(ShopfloorTestEnv.ShopfloorDir, "shopfloor_config.json"));

    private static bool Flag(JsonObject o, string key)
        => o[key] is JsonValue v && v.TryGetValue<bool>(out var b) && b;

    private static bool ImAblauf(JsonObject a) => !(a["ablauf"] is JsonValue v && v.TryGetValue<bool>(out var b) && !b);

    private static void Rs(Microsoft.Data.Sqlite.SqliteConnection con, string module, string nr, string json)
        => ShopfloorDb.Exec(con, "INSERT INTO records(module,nr,data) VALUES(?,?,?)", module, nr, json);

    private static void Prod(Microsoft.Data.Sqlite.SqliteConnection con, string module, string day, double prod)
        => ShopfloorDb.Exec(con, "INSERT INTO daily(module,day,data) VALUES(?,?,?)", module, day, $$"""{"prod":{{prod}}}""");

    // ---------------------------------------------------------------- Punkt 16: Ablauf Shop-Floor-Meeting

    [Fact]
    public void Punkt16_Ablauf_In_Der_Reihenfolge_Der_Agenda_Ohne_Vorziehen()
    {
        var cfg = Cfg();
        Assert.Empty(ShopfloorMeeting.Lesen(cfg.RawJson).Zuerst);
        var agenda = (JsonNode.Parse(cfg.RawJson)!["agenda"] as JsonArray)!.OfType<JsonObject>().ToList();
        var ablauf = agenda.Where(a => ImAblauf(a) && !Flag(a, "friday")).Select(a => (string)a["module"]!).ToList();
        Assert.Equal(new[] { "pendenzen", "seh", "tr5", "tx", "dw", "ppd", "logistik", "unterhalt", "zd05", "verkauf" }, ablauf);
    }

    [Fact]
    public void Punkt16_Uebersprungene_Punkte_Bleiben_In_Der_Navigation()
    {
        var agenda = (JsonNode.Parse(Cfg().RawJson)!["agenda"] as JsonArray)!.OfType<JsonObject>().ToList();
        var aus = agenda.Where(a => !ImAblauf(a)).Select(a => (string)a["module"]!).ToHashSet();
        foreach (var k in new[] { "highlights", "zust", "ea", "rs_seh", "rs_tr5", "rs_tx", "rs_dw", "grafik", "tvav", "angebote", "forecast" })   // czch seit 02.12. ganz aus der Navigation (Fabio)
            Assert.Contains(k, aus);
        Assert.All(agenda.Where(a => Flag(a, "sub")), a => Assert.False(ImAblauf(a)));
    }

    // ---------------------------------------------------------------- Punkt 20: Radar Ziel < 0,6 %

    [Fact]
    public void Punkt20_Ziel_Aus_Der_Konfiguration()
    {
        var z = ShopfloorZiele.Lesen(Cfg().RawJson);
        Assert.Equal(0.6, z.RadarVerzugPct);
        Assert.Equal(99.6, z.MaterialverfuegbarkeitPct);
        Assert.Equal(ShopfloorZiele.Standard, ShopfloorZiele.Lesen("""{"modules":[]}"""));
    }

    [Theory]
    [InlineData(0.59, true)]
    [InlineData(0.6, false)]     // „rot ab 0,6 %“
    [InlineData(1.34, false)]
    [InlineData(0.0, true)]
    public void Punkt20_Gruen_Unter_Ziel_Rot_Ab_Ziel(double pct, bool imZiel)
        => Assert.Equal(imZiel, ShopfloorZiele.RadarImZiel(pct, ShopfloorZiele.Standard));

    [Fact]
    public void Punkt20_Radar_Liefert_Ziel_Und_Farbe_Je_Sparte_Und_Total()
    {
        using var env = new ShopfloorTestEnv();
        env.Write(con =>
        {
            Prod(con, "tr5", "2026-03-02", 10000);
            Prod(con, "dw", "2026-03-02", 10000);
            Rs(con, "rs_tr5", "A", """{"datum":"2026-03-01","menge_rs":50,"verursacher":["Einkauf"]}""");   // 0,50 % -> gruen
            Rs(con, "rs_dw", "B", """{"datum":"2026-03-01","menge_rs":60,"verursacher":["GFS DE"]}""");     // 0,60 % -> rot
            return true;
        });
        var r = env.Write(con => ShopfloorRadar.Compute(con, "2026-11-30", ShopfloorZiele.Standard));
        JsonObject Row(string k) => r["rows"]!.AsArray().Select(x => x!.AsObject()).Single(x => (string)x["key"]! == k);
        Assert.Equal(0.6, (double)r["ziel_pct"]!);
        Assert.True((bool)Row("tr5")["im_ziel"]!);
        Assert.False((bool)Row("dw")["im_ziel"]!);
        Assert.True((bool)Row("total")["im_ziel"]!);      // 110 / 20'000 = 0,55 %
        Assert.Null(Row("tx")["im_ziel"]);                // ohne Produktion keine Farbe
    }

    // ---------------------------------------------------------------- Punkt 19: Materialverfuegbarkeit statt Bewertungskennzahl

    private static void Zd05Tag(Microsoft.Data.Sqlite.SqliteConnection con, string day, int code2)
        => ShopfloorDb.Exec(con, "INSERT INTO zd05_days(day,kpi) VALUES(?,?)", day, $$"""{"code2":{{code2}},"kennzahl":1.4}""");

    [Theory]
    [InlineData(99.6, true)]      // „Ist 99,60 gruen?“ ja: Ziel ≥ 99,6
    [InlineData(99.59, false)]
    [InlineData(99.68, true)]     // YTD laut Fabio 27.11.: gruen
    public void Punkt19_Gruen_Ab_Ziel(double mv, bool imZiel)
        => Assert.Equal(imZiel, ShopfloorZiele.MatVerfImZiel(mv, ShopfloorZiele.Standard));

    [Fact]
    public void Punkt19_Kachel_Zeigt_Vorwoche_Solange_Laufende_Kw_Keinen_Sap_Nenner_Hat()
    {
        using var env = new ShopfloorTestEnv();
        env.Write(con =>
        {
            Zd05Tag(con, "2026-11-24", 6);   // KW 48: 6 / 1582 -> 99,62 %
            Zd05Tag(con, "2026-11-30", 6);   // KW 49 laufend, ohne Nenner
            ShopfloorZd05.SaveWeek(con, "2026-W48", new JsonObject { ["nenner"] = 1582 }, "koi");
            ShopfloorZd05.SaveWeek(con, "2026-W49", new JsonObject { ["nenner"] = 900 }, "koi");   // Handwert: zaehlt fuer die Kachel nicht
            Zd05Tag(con, "2026-10-13", 8);   // KW 42: 8 / 1465 -> 99,45 % rot
            ShopfloorZd05.SaveWeek(con, "2026-W42", new JsonObject { ["nenner"] = 1465 }, "koi");
            return true;
        });
        var h = env.Write(con => ShopfloorZd05.History(con, ziele: ShopfloorZiele.Standard, heute: new DateTime(2026, 11, 30)));
        var k = h["mv_kachel"]!.AsObject();
        Assert.Equal("vorwoche", (string)k["quelle"]!);
        Assert.Equal("2026-W48", (string)k["kw"]!);
        Assert.Equal(99.62, (double)k["mv"]!, 2);
        Assert.True((bool)k["im_ziel"]!);
        Assert.Equal(99.6, (double)h["mv_ziel"]!);
        Assert.Equal(new[] { "2026-W42", "2026-W48" }, k["verlauf"]!.AsArray().Select(x => (string)x!["kw"]!).ToArray());
        var weeks = h["weeks"]!.AsArray().Select(w => w!.AsObject()).ToDictionary(w => (string)w["kw"]!);
        Assert.True((bool)weeks["2026-W48"]["mv_im_ziel"]!);
        Assert.False((bool)weeks["2026-W42"]["mv_im_ziel"]!);
        Assert.NotNull(h["mv_ytd"]!["im_ziel"]);
    }

    [Fact]
    public void Punkt19_Kachel_Rechnet_Laufende_Kw_Mit_Sap_Nenner()
    {
        using var env = new ShopfloorTestEnv();
        env.Write(con =>
        {
            Zd05Tag(con, "2026-12-01", 2);
            Zd05Tag(con, "2026-12-02", 4);   // hoechster Tageswert bisher
            ShopfloorZd05.SaveWeekSap(con, "2026-W49", 1000);
            return true;
        });
        var k = env.Write(con => ShopfloorZd05.History(con, heute: new DateTime(2026, 12, 2)))["mv_kachel"]!.AsObject();
        Assert.Equal("laufend", (string)k["quelle"]!);
        Assert.Equal("2026-W49", (string)k["kw"]!);
        Assert.Equal(99.6, (double)k["mv"]!, 2);
        Assert.True((bool)k["im_ziel"]!);
    }

    [Fact]
    public void Punkt19_Seite_Zeigt_Die_Bewertungskennzahl_Nicht_Mehr()
    {
        var js = File.ReadAllText(Path.Combine(ShopfloorTestEnv.ProjectRoot, "wwwroot", "shopfloor", "app.js"));
        Assert.DoesNotContain("Bewertungskennzahl ·", js);
        Assert.DoesNotContain(">Kennzahl ${f2(", js);
        Assert.DoesNotContain("zdTrendSvg", js);
        Assert.Contains("Materialverfügbarkeit", js);
    }

    // ---------------------------------------------------------------- Punkt 15: Seite „Aenderungen“

    private static void Hist(Microsoft.Data.Sqlite.SqliteConnection con, string module, string refKey, string ts, string user, string source, string changes)
        => ShopfloorDb.Exec(con, "INSERT INTO history(module,ref,ts,user,source,changes) VALUES(?,?,?,?,?,?)", module, refKey, ts, user, source, changes);

    [Fact]
    public void Punkt15_Vorgabe_Seit_Gestern_Neueste_Zuerst_Mit_Filterlisten()
    {
        using var env = new ShopfloorTestEnv();
        env.Write(con =>
        {
            Hist(con, "tr5", "2026-11-27", "2026-11-28 08:00:00", "alt", "manuell", """{"prod":[1,2]}""");            // vor gestern
            Hist(con, "tr5", "2026-11-29", "2026-11-29 07:00:00", "koi", "manuell", """{"prod":[null,800]}""");
            Hist(con, "pendenzen", "P-1", "2026-11-30 09:00:00", "wid", "manuell", """{"_geloescht":[false,true]}""");
            Hist(con, "zd05", "2026-11-30/B66360", "2026-11-30 10:00:00", "wid", "manuell", """{"code":[null,"2"]}""");
            Hist(con, "seh", "2026-11-30", "2026-11-30 04:00:00", "SAP", "SAP", """{"prod":[null,3000]}""");
            return true;
        });
        var r = env.Write(con => ShopfloorAenderungen.Query(con, null, null, null, null, null, heute: new DateTime(2026, 11, 30)));
        Assert.Equal("2026-11-29", (string)r["von"]!);
        Assert.Equal(4, (long)r["total"]!);
        var rows = r["rows"]!.AsArray().Select(x => x!.AsObject()).ToList();
        Assert.Equal("zd05", (string)rows[0]["module"]!);
        Assert.True((bool)rows.Single(x => (string)x["module"]! == "pendenzen")["geloescht"]!);
        Assert.Equal(new[] { "SAP", "manuell" }, r["sources"]!.AsArray().Select(x => (string)x!).ToArray());
        Assert.DoesNotContain("alt", r["users"]!.AsArray().Select(x => (string)x!));
    }

    [Fact]
    public void Punkt15_Filter_Seite_Benutzer_Quelle_Und_Seiten()
    {
        using var env = new ShopfloorTestEnv();
        env.Write(con =>
        {
            for (var i = 0; i < 7; i++)
                Hist(con, "tr5", "2026-11-30", $"2026-11-30 08:0{i}:00", i % 2 == 0 ? "koi" : "wid", i < 5 ? "manuell" : "Excel-Import", """{"ziel":[1,2]}""");
            Hist(con, "tx", "2026-11-30", "2026-11-30 09:00:00", "koi", "manuell", """{"ziel":[1,2]}""");
            return true;
        });
        var heute = new DateTime(2026, 11, 30);
        Assert.Equal(7, (long)env.Write(con => ShopfloorAenderungen.Query(con, "2026-11-30", "2026-11-30", "tr5", null, null, heute: heute))["total"]!);
        Assert.Equal(5, (long)env.Write(con => ShopfloorAenderungen.Query(con, null, null, null, "koi", null, heute: heute))["total"]!);
        Assert.Equal(2, (long)env.Write(con => ShopfloorAenderungen.Query(con, null, null, null, null, "Excel-Import", heute: heute))["total"]!);
        var seite2 = env.Write(con => ShopfloorAenderungen.Query(con, null, null, null, null, null, limit: 3, offset: 6, heute: heute));
        Assert.Equal(8, (long)seite2["total"]!);
        Assert.Equal(2, seite2["rows"]!.AsArray().Count);
        // Zeitraum: bis einschliesslich, vertauschte Grenzen werden getauscht
        Assert.Equal(8, (long)env.Write(con => ShopfloorAenderungen.Query(con, "2026-11-30", "2026-11-01", null, null, null, heute: heute))["total"]!);
    }

    [Fact]
    public void Punkt15_Kw_Werte_Der_Zd05_Stehen_Im_Verlauf()
    {
        using var env = new ShopfloorTestEnv();
        env.Write(con =>
        {
            ShopfloorZd05.SaveWeek(con, "2026-W48", new JsonObject { ["nenner"] = 1582 }, "wid");
            ShopfloorZd05.SaveWeek(con, "2026-W48", new JsonObject { ["nenner"] = 1582 }, "wid");    // unveraendert: kein Eintrag
            ShopfloorZd05.SaveWeek(con, "2026-W48", new JsonObject { ["off_best"] = "12" }, "wid");
            return true;
        });
        var h = env.Write(con => ShopfloorDb.Query(con, "SELECT changes FROM history WHERE module='zd05_week' AND ref='2026-W48' ORDER BY id")
            .Select(x => x.Str("changes")).ToList());
        Assert.Equal(2, h.Count);
        Assert.Contains("\"nenner\":[null,1582]", h[0]!);
        Assert.Contains("\"off_best\":[null,12]", h[1]!);
    }

    [Fact]
    public void Punkt15_Seite_Und_Route_Im_Board()
    {
        var js = File.ReadAllText(Path.Combine(ShopfloorTestEnv.ProjectRoot, "wwwroot", "shopfloor", "app.js"));
        Assert.Contains("href=\"#/aenderungen\"", js);
        Assert.Contains("parts[0] === \"aenderungen\") await viewAenderungen()", js);
        Assert.Contains("api/history/all?", js);
    }

    // ---------------------------------------------------------------- Punkt 17: Freitag: Gaeste

    [Fact]
    public void Punkt17_Gaesteseite_Freitags_Am_Schluss_Und_Abteilungen_Ergaenzt()
    {
        var cfg = Cfg();
        var root = JsonNode.Parse(cfg.RawJson)!.AsObject();
        Assert.Equal(new[] { "GFS", "CZ", "IT", "Masterdata", "Qualitätssicherung (Wareneingangsprüfung)", "Facility Management", "Prozesstechnik" }, root["lists"]!["gaeste"]!.AsArray().Select(x => (string)x!).ToArray());
        var abt = root["lists"]!["abteilung"]!.AsArray().Select(x => (string)x!).ToList();
        foreach (var a in new[] { "GFS", "IT", "Masterdata", "CZ" })
            Assert.Contains(a, abt);
        Assert.Equal("list", cfg.Modules["gaeste"].Kind);
        Assert.Equal(new[] { "gast", "info", "datum", "eintrag" }, cfg.Modules["gaeste"].Fields.Select(f => f.Key).ToArray());
        var agenda = (root["agenda"] as JsonArray)!.OfType<JsonObject>().ToList();
        var letzte = agenda[^1];
        Assert.Equal("gaeste", (string)letzte["module"]!);
        Assert.True(Flag(letzte, "friday"));
        Assert.True(ImAblauf(letzte));
        Assert.Equal("verkauf", (string)agenda[^2]["module"]!);
    }

    [Fact]
    public void Punkt17_Gast_Zeile_Wird_Gespeichert_Und_Ueberschrieben()
    {
        using var env = new ShopfloorTestEnv();
        var neu = env.Store.PostRecord(ShopfloorTestEnv.Obj("""{"module":"gaeste","changes":{"gast":"CZ","info":"Lieferung KW 49","datum":"2026-11-27"}}"""), "koi");
        var id = (long)neu["id"]!;
        env.Store.PostRecord(ShopfloorTestEnv.Obj($$$"""{"module":"gaeste","id":{{{id}}},"changes":{"info":"KW 50 ok","datum":"2026-12-04"}}"""), "koi");
        var rows = env.Write(con => ShopfloorDb.Query(con, "SELECT data FROM records WHERE module='gaeste'"));
        Assert.Single(rows);
        Assert.Contains("KW 50 ok", rows[0].Str("data"));
        var hist = env.Write(con => ShopfloorDb.Query(con, "SELECT changes FROM history WHERE module='gaeste'"));
        Assert.Equal(2, hist.Count);   // alte Info bleibt im Verlauf
    }

    // ---------------------------------------------------------------- Punkt 18: Pendenz aus dem Status

    [Fact]
    public void Punkt18_Pendenzen_Felder_Und_Zuordnung_Der_Tagesseiten()
    {
        var cfg = Cfg();
        var p = cfg.Modules["pendenzen"];
        Assert.Equal("Sofortmassnahme (kurzfristig)", p.Fields.Single(f => f.Key == "massnahme").Label);
        Assert.Equal("I", p.Fields.Single(f => f.Key == "massnahme").Col);   // Excel ordnet ueber die Spalte zu, nicht ueber den Text
        Assert.Contains(p.Fields, f => f.Key == "massnahme_lang" && f.Label == "Nachhaltige Lösung (langfristig)" && f.Col is null);
        Assert.Contains(p.Fields, f => f.Key == "status_ref");
        var root = JsonNode.Parse(cfg.RawJson)!.AsObject();
        var felder = root["modules"]!.AsArray().OfType<JsonObject>().Single(m => (string)m["key"]! == "pendenzen")["fields"]!.AsArray().OfType<JsonObject>().ToList();
        foreach (var k in new[] { "verantwortlich", "zieltermin" })
        {
            var f = felder.Single(x => (string)x["key"]! == k);
            Assert.True(Flag(f, "required_new"));   // Pflicht beim Anlegen, nicht fuer Import und alte Eintraege
            Assert.False(Flag(f, "required"));
        }
        var sp = root["status_pendenz"]!.AsObject();
        Assert.Equal(new[] { "orange", "rot" }, sp["ausloeser"]!.AsArray().Select(x => (string)x!).ToArray());
        foreach (var kv in sp["abteilung"]!.AsObject())
        {
            Assert.True(cfg.Modules.ContainsKey(kv.Key), kv.Key);
            if (kv.Key != "zd05") Assert.Contains(cfg.Modules[kv.Key].Fields, f => f.Key == "ampel");
        }
        Assert.Contains("ueberfaellig", cfg.NotifyRules["pendenzen"].Ereignisse);
        Assert.Contains("neu", cfg.NotifyRules["pendenzen"].Ereignisse);
        Assert.Contains("done", cfg.NotifyRules["pendenzen"].Ereignisse);
    }

    private static void Pendenz(Microsoft.Data.Sqlite.SqliteConnection con, string nr, string ziel, string status, string verantwortlich = "Marco Widmer")
        => ShopfloorDb.Exec(con, "INSERT INTO records(module,nr,data) VALUES(?,?,?)", "pendenzen", nr,
            $$"""{"beschreibung":"Thema {{nr}}","verantwortlich":"{{verantwortlich}}","zieltermin":"{{ziel}}","status":"{{status}}"}""");

    [Fact]
    public void Punkt18_Mail_Bei_Ueberschrittenem_Zieltermin_Einmal_Und_Ohne_Altlast()
    {
        using var env = new ShopfloorTestEnv();
        var cfg = env.Store.Config;
        env.Write(con =>
        {
            ShopfloorMail.SavePeople(con, [ShopfloorTestEnv.Obj("""{"name":"Marco Widmer","kuerzel":"wid","email":"marco@example.test"}""")]);
            Pendenz(con, "SFP-26-001", "2026-11-20", "offen");      // schon ueberfaellig beim ersten Lauf: nur gemerkt
            Pendenz(con, "SFP-26-002", "2026-12-05", "offen");
            Pendenz(con, "SFP-26-003", "2026-11-20", "erledigt");   // abgeschlossen: nie
            Pendenz(con, "SFP-26-004", "2026-12-01", "storniert");  // abgeschlossen nach closed_status: nie
            Pendenz(con, "SFP-26-005", "2026-12-01", "Abgesagt");
            return true;
        });
        Assert.Equal(0, env.Write(con => ShopfloorMail.Ueberfaellig(con, cfg, "", new DateTime(2026, 11, 30))));
        Assert.Equal(0, env.Write(con => ShopfloorMail.Ueberfaellig(con, cfg, "", new DateTime(2026, 12, 5))));   // Termin heute: noch nicht
        Assert.Equal(1, env.Write(con => ShopfloorMail.Ueberfaellig(con, cfg, "", new DateTime(2026, 12, 6))));
        Assert.Equal(0, env.Write(con => ShopfloorMail.Ueberfaellig(con, cfg, "", new DateTime(2026, 12, 7))));   // einmal je Termin
        // neuer Zieltermin, wieder ueberschritten -> wieder eine Mail
        env.Write(con => ShopfloorDb.Exec(con, "UPDATE records SET data=replace(data,'2026-12-05','2026-12-10') WHERE nr='SFP-26-002'"));
        Assert.Equal(1, env.Write(con => ShopfloorMail.Ueberfaellig(con, cfg, "", new DateTime(2026, 12, 11))));
        var mails = env.Write(con => ShopfloorDb.Query(con, "SELECT ref, reason, subject, text FROM mail_outbox"));
        Assert.Equal(2, mails.Count);
        Assert.All(mails, m => Assert.Equal("SFP-26-002", m.Str("ref")));
        Assert.All(mails, m => Assert.Equal("ueberfaellig", m.Str("reason")));
        Assert.Contains("Zieltermin überschritten", mails[0].Str("subject"));
        Assert.DoesNotContain("geändert von", mails[0].Str("text"));
    }

    [Fact]
    public void Punkt17_18_Board_Hat_Gaesteseite_Und_Pendenz_Aus_Status()
    {
        var js = File.ReadAllText(Path.Combine(ShopfloorTestEnv.ProjectRoot, "wwwroot", "shopfloor", "app.js"));
        Assert.Contains("if (m.key === \"gaeste\") await viewGaeste(m);", js);
        Assert.Contains("async function spCheck(m, farbe, text)", js);
        Assert.Contains("isReq(f, isNew)", js);
        Assert.Contains("<div id=\"spBox\"></div>", js);
    }

    // ---------------------------------------------------------------- Punkt 13 (Mail 27.11. 08:22): Radar je Stichtag festhalten

    private static void RadarDaten(Microsoft.Data.Sqlite.SqliteConnection con)
    {
        Prod(con, "tr5", "2026-03-02", 10000);
        Rs(con, "rs_tr5", "A", """{"datum":"2026-11-10","menge_rs":50,"verursacher":["Einkauf"]}""");
    }

    [Fact]
    public void Punkt13_Monatsletzter_Ab_18_Uhr_Wird_Festgehalten_Und_Bleibt_Bei_Spaeteren_Aenderungen()
    {
        using var env = new ShopfloorTestEnv();
        env.Write(con => { RadarDaten(con); return true; });
        Assert.Empty(env.Write(con => ShopfloorRadar.MonatsendeFaellig(con, new DateTime(2026, 11, 30, 17, 59, 0))));   // vor 18 Uhr nicht
        Assert.Equal(new[] { "2026-11-30" }, env.Write(con => ShopfloorRadar.MonatsendeFaellig(con, new DateTime(2026, 11, 30, 18, 0, 0))));
        Assert.Empty(env.Write(con => ShopfloorRadar.MonatsendeFaellig(con, new DateTime(2026, 11, 30, 22, 0, 0))));   // nur einmal
        // RS-Zeile nachtraeglich umgeteilt: live aendert sich der Wert, der festgehaltene nicht
        env.Write(con => ShopfloorDb.Exec(con, "UPDATE records SET data=replace(data,'\"Einkauf\"','\"Dispo\"') WHERE module='rs_tr5'"));
        var r = env.Store.GetRadar("2026-12-01");
        double Pct(JsonNode x, string k) => (double)x["rows"]!.AsArray().Single(z => (string)z!["key"]! == k)!["prozent"]!;
        Assert.Equal(0.0, Pct(r, "tr5"));
        var v = r["verlauf"]!.AsArray();
        Assert.Single(v);
        Assert.Equal("2026-11-30", (string)v[0]!["stichtag"]!);
        Assert.Equal("monatsende", (string)v[0]!["art"]!);
        Assert.Equal(0.5, Pct(v[0]!, "tr5"));
    }

    [Fact]
    public void Punkt13_Fehlender_Vormonat_Wird_Nachgeholt_Aber_Nicht_Vor_Dem_Ersten_Stand()
    {
        using var env = new ShopfloorTestEnv();
        env.Write(con => { RadarDaten(con); return true; });
        // ohne bisherigen Stand: am 2.12. nichts erfinden
        Assert.Empty(env.Write(con => ShopfloorRadar.MonatsendeFaellig(con, new DateTime(2026, 12, 2, 9, 0, 0))));
        env.Write(con => ShopfloorRadar.Festhalten(con, "2026-10-31", "koi", "manuell"));
        Assert.Equal(new[] { "2026-11-30" }, env.Write(con => ShopfloorRadar.MonatsendeFaellig(con, new DateTime(2026, 12, 2, 9, 0, 0))));
        var v = env.Write(con => ShopfloorRadar.Verlauf(con));
        Assert.Equal(new[] { "2026-10-31", "2026-11-30" }, v.Select(x => (string)x!["stichtag"]!).ToArray());
        Assert.Equal("nachgeholt", (string)v[1]!["art"]!);
    }

    [Fact]
    public void Punkt13_Knopf_Ersetzt_Den_Stand_Von_Heute_Automatik_Nie()
    {
        using var env = new ShopfloorTestEnv();
        env.Write(con => { RadarDaten(con); return true; });
        Assert.NotNull(env.Write(con => ShopfloorRadar.Festhalten(con, "2026-11-30", "koi", "manuell")));
        Assert.Null(env.Write(con => ShopfloorRadar.Festhalten(con, "2026-11-30", "Shop-Floor", "monatsende")));
        Assert.NotNull(env.Write(con => ShopfloorRadar.Festhalten(con, "2026-11-30", "wid", "manuell", ueberschreiben: true)));
        var v = env.Write(con => ShopfloorRadar.Verlauf(con));
        Assert.Single(v);
        Assert.Equal("wid", (string)v[0]!["festgehalten_von"]!);
        var js = File.ReadAllText(Path.Combine(ShopfloorTestEnv.ProjectRoot, "wwwroot", "shopfloor", "app.js"));
        Assert.Contains("api/radar/stichtag", js);
        Assert.Contains("function zdRadarVerlauf(r, ziel, pct)", js);
    }

    // ---------------------------------------------------------------- Punkt 14: Status Bereich auf allen Tagesseiten

    [Fact]
    public void Punkt14_Status_Bereich_Steht_Auf_Allen_Acht_Tagesseiten()
    {
        var cfg = Cfg();
        var mitStatus = cfg.ModuleList.Where(m => m.Kind == "daily" && m.Fields.Any(f => f.Key == "ampel")).Select(m => m.Key).ToList();
        Assert.Equal(new[] { "seh", "tr5", "tx", "dw", "ppd", "logistik", "unterhalt", "verkauf" }, mitStatus);
        foreach (var k in mitStatus)
            foreach (var f in new[] { "ampel", "ampel_pct", "ampel_text" })
                Assert.Contains(cfg.Modules[k].Fields, x => x.Key == f);
        Assert.Contains(cfg.Modules["verkauf"].Fields, x => x.Key == "goforit" && x.Type == "num");
    }
}
