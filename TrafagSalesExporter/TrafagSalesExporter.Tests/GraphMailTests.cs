using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json.Nodes;
using TrafagSalesExporter.Modules.SoSafe;
using TrafagSalesExporter.Services.Mail;
using TrafagSalesExporter.Services.Shopfloor;

namespace TrafagSalesExporter.Tests;

// Mailversand ueber Microsoft Graph 2026-12-01. Nur erfundene IDs und ein Zertifikat, das der Test selbst erzeugt (oeffentliches Repo:
// die echten Werte stehen nur in appsettings.Production.json auf dem Server). Kein Netz: ein Handler spielt Entra und Graph.
public sealed class GraphMailTests
{
    private const string Mandant = "11111111-2222-3333-4444-555555555555";
    private const string Anwendung = "66666666-7777-8888-9999-000000000000";

    private static X509Certificate2 TestZertifikat()
    {
        using var rsa = RSA.Create(2048);
        var req = new CertificateRequest("CN=Graph Test", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return req.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(1));
    }

    private static GraphMailOptions Optionen(X509Certificate2 cert) => new() { TenantId = Mandant, ClientId = Anwendung, Zertifikat = cert.Thumbprint };

    private static MailMessage Mail(string von = "absender@firma.test")
    {
        var m = new MailMessage { From = new MailAddress(von, "Absender"), Subject = "Betreff äöü", Body = "<p>Hallo</p>", IsBodyHtml = true };
        m.To.Add(new MailAddress("chef@firma.test", "Chef Muster"));
        m.CC.Add(new MailAddress("kopie@firma.test"));
        return m;
    }

    /// <summary>Spielt Token-Endpunkt und Graph; zaehlt Aufrufe und merkt sich die Anfragen.</summary>
    private sealed class FakeHandler : HttpMessageHandler
    {
        public readonly List<(HttpMethod Methode, string Url, string? Auth, string Inhalt)> Anfragen = [];
        public Func<int, HttpResponseMessage> Token = _ => Json(HttpStatusCode.OK, """{"access_token":"tok-1","expires_in":3599}""");
        public Func<int, HttpResponseMessage> Graph = _ => new HttpResponseMessage(HttpStatusCode.Accepted);
        public Exception? Netzfehler;
        public int TokenAufrufe, GraphAufrufe;

        public static HttpResponseMessage Json(HttpStatusCode code, string json)
            => new(code) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

        protected override HttpResponseMessage Send(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (Netzfehler is not null) throw Netzfehler;
            var inhalt = request.Content is null ? string.Empty : request.Content.ReadAsStringAsync(cancellationToken).GetAwaiter().GetResult();
            Anfragen.Add((request.Method, request.RequestUri!.ToString(), request.Headers.Authorization?.ToString(), inhalt));
            return request.RequestUri!.Host == "login.microsoftonline.com" ? Token(++TokenAufrufe) : Graph(++GraphAufrufe);
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(Send(request, cancellationToken));
    }

    [Fact]
    public void Fingerabdruck_Wird_Von_Leerzeichen_Und_Unsichtbaren_Zeichen_Befreit()
    {
        var o = new GraphMailOptions { Zertifikat = "‎ab cd ef 01 23 45 67 89 ab cd ef 01 23 45 67 89 ab cd ef 01" };
        Assert.Equal("ABCDEF0123456789ABCDEF0123456789ABCDEF01", o.Fingerabdruck);
        Assert.Equal("Zertifikat …CDEF01", o.Kurz);
    }

    [Fact]
    public void Optionen_Melden_Was_Fehlt()
    {
        var leer = new GraphMailOptions();
        Assert.Equal(3, leer.Fehlt().Count);
        Assert.False(leer.Bereit);
        var kurz = new GraphMailOptions { TenantId = Mandant, ClientId = Anwendung, Zertifikat = "ABC" };
        Assert.Single(kurz.Fehlt());
        Assert.Contains("40 Zeichen", kurz.Fehlt()[0]);
        Assert.True(new GraphMailOptions { TenantId = Mandant, ClientId = Anwendung, Zertifikat = new string('a', 40) }.Bereit);
    }

    [Fact]
    public void ClientAssertion_Ist_Gueltig_Signiert_Mit_Zertifikatskennung()
    {
        using var cert = TestZertifikat();
        var jetzt = new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
        var jwt = GraphMailClient.ClientAssertion(cert, Mandant, Anwendung, jetzt);
        var teile = jwt.Split('.');
        Assert.Equal(3, teile.Length);

        static byte[] Dekodiere(string s) => Convert.FromBase64String(s.Replace('-', '+').Replace('_', '/').PadRight(s.Length + (4 - s.Length % 4) % 4, '='));
        var kopf = JsonNode.Parse(Dekodiere(teile[0]))!;
        var inhalt = JsonNode.Parse(Dekodiere(teile[1]))!;
        Assert.Equal("RS256", kopf["alg"]!.GetValue<string>());
        Assert.Equal(GraphMailClient.B64Url(cert.GetCertHash()), kopf["x5t"]!.GetValue<string>());
        Assert.Equal(GraphMailClient.B64Url(cert.GetCertHash(HashAlgorithmName.SHA256)), kopf["x5t#S256"]!.GetValue<string>());
        Assert.Equal($"https://login.microsoftonline.com/{Mandant}/oauth2/v2.0/token", inhalt["aud"]!.GetValue<string>());
        Assert.Equal(Anwendung, inhalt["iss"]!.GetValue<string>());
        Assert.Equal(Anwendung, inhalt["sub"]!.GetValue<string>());
        Assert.Equal(jetzt.ToUnixTimeSeconds() + 600, inhalt["exp"]!.GetValue<long>());
        Assert.False(string.IsNullOrEmpty(inhalt["jti"]!.GetValue<string>()));

        using var oeffentlich = cert.GetRSAPublicKey()!;
        Assert.True(oeffentlich.VerifyData(Encoding.ASCII.GetBytes(teile[0] + "." + teile[1]), Dekodiere(teile[2]),
            HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));
    }

    [Fact]
    public void ClientAssertion_Ohne_Privaten_Schluessel_Meldet_Schluessel()
    {
        using var cert = TestZertifikat();
        using var nurOeffentlich = new X509Certificate2(cert.Export(X509ContentType.Cert));
        var ex = Assert.Throws<GraphMailException>(() => GraphMailClient.ClientAssertion(nurOeffentlich, Mandant, Anwendung, DateTimeOffset.UtcNow));
        Assert.Equal("Schluessel", ex.Schritt);
    }

    [Fact]
    public void MailJson_Uebernimmt_Betreff_Html_Und_Empfaenger()
    {
        var j = GraphMailClient.MailJson(Mail());
        var n = j["message"]!;
        Assert.Equal("Betreff äöü", n["subject"]!.GetValue<string>());
        Assert.Equal("HTML", n["body"]!["contentType"]!.GetValue<string>());
        Assert.Equal("<p>Hallo</p>", n["body"]!["content"]!.GetValue<string>());
        Assert.Equal("chef@firma.test", n["toRecipients"]![0]!["emailAddress"]!["address"]!.GetValue<string>());
        Assert.Equal("Chef Muster", n["toRecipients"]![0]!["emailAddress"]!["name"]!.GetValue<string>());
        Assert.Null(n["ccRecipients"]![0]!["emailAddress"]!["name"]);
        Assert.Null(n["bccRecipients"]);
        Assert.True(j["saveToSentItems"]!.GetValue<bool>());

        var text = new MailMessage("a@firma.test", "b@firma.test", "S", "nur Text");
        Assert.Equal("Text", GraphMailClient.MailJson(text)["message"]!["body"]!["contentType"]!.GetValue<string>());
    }

    [Fact]
    public void Senden_Holt_Token_Einmal_Und_Schickt_An_Das_Absenderpostfach()
    {
        using var cert = TestZertifikat();
        var h = new FakeHandler();
        var c = new GraphMailClient(Optionen(cert), h, () => cert);
        c.Senden(Mail());
        c.Senden(Mail());

        Assert.Equal(1, h.TokenAufrufe);
        Assert.Equal(2, h.GraphAufrufe);
        var token = h.Anfragen[0];
        Assert.Equal($"https://login.microsoftonline.com/{Mandant}/oauth2/v2.0/token", token.Url);
        Assert.Contains("grant_type=client_credentials", token.Inhalt);
        Assert.Contains("client_assertion_type=urn%3Aietf%3Aparams%3Aoauth%3Aclient-assertion-type%3Ajwt-bearer", token.Inhalt);
        Assert.Contains("scope=https%3A%2F%2Fgraph.microsoft.com%2F.default", token.Inhalt);
        Assert.DoesNotContain("client_secret", token.Inhalt);
        var mail = h.Anfragen[1];
        Assert.Equal(HttpMethod.Post, mail.Methode);
        Assert.Equal("https://graph.microsoft.com/v1.0/users/absender%40firma.test/sendMail", mail.Url);
        Assert.Equal("Bearer tok-1", mail.Auth);
        Assert.Contains("chef@firma.test", mail.Inhalt);
    }

    [Fact]
    public void Abgelehnte_Anmeldung_Meldet_Den_Entra_Text()
    {
        using var cert = TestZertifikat();
        var h = new FakeHandler
        {
            Token = _ => FakeHandler.Json(HttpStatusCode.Unauthorized,
                """{"error":"invalid_client","error_description":"AADSTS700027: Client assertion failed signature validation.\r\nTrace ID: x"}""")
        };
        var ex = Assert.Throws<GraphMailException>(() => new GraphMailClient(Optionen(cert), h, () => cert).Senden(Mail()));
        Assert.Equal("Anmeldung", ex.Schritt);
        Assert.Contains("AADSTS700027", ex.Message);
        Assert.DoesNotContain("Trace ID", ex.Message);
        Assert.Equal(0, h.GraphAufrufe);
    }

    [Fact]
    public void Verweigerter_Versand_Nennt_Exchange_Freigabe()
    {
        using var cert = TestZertifikat();
        var h = new FakeHandler
        {
            Graph = _ => FakeHandler.Json(HttpStatusCode.Forbidden, """{"error":{"code":"ErrorAccessDenied","message":"Access is denied."}}""")
        };
        var ex = Assert.Throws<GraphMailException>(() => new GraphMailClient(Optionen(cert), h, () => cert).Senden(Mail()));
        Assert.Equal("Graph", ex.Schritt);
        Assert.Contains("403 ErrorAccessDenied Access is denied.", ex.Message);
        Assert.Contains("Exchange-Freigabe fuer absender@firma.test", ex.Message);
    }

    [Fact]
    public void Unauthorized_Beim_Versand_Holt_Token_Einmal_Neu()
    {
        using var cert = TestZertifikat();
        var h = new FakeHandler
        {
            Token = n => FakeHandler.Json(HttpStatusCode.OK, $$"""{"access_token":"tok-{{n}}","expires_in":3599}"""),
            Graph = n => n == 1 ? new HttpResponseMessage(HttpStatusCode.Unauthorized) { Content = new StringContent("") } : new HttpResponseMessage(HttpStatusCode.Accepted)
        };
        new GraphMailClient(Optionen(cert), h, () => cert).Senden(Mail());
        Assert.Equal(2, h.TokenAufrufe);
        Assert.Equal("Bearer tok-2", h.Anfragen[^1].Auth);
    }

    [Fact]
    public void Netzfehler_Wird_Als_Verbindungsproblem_Gemeldet()
    {
        using var cert = TestZertifikat();
        var h = new FakeHandler { Netzfehler = new HttpRequestException("Host nicht erreichbar") };
        var ex = Assert.Throws<GraphMailException>(() => new GraphMailClient(Optionen(cert), h, () => cert).Senden(Mail()));
        Assert.Equal("Anmeldung", ex.Schritt);
        Assert.Contains("keine Verbindung zu login.microsoftonline.com", ex.Message);
    }

    [Fact]
    public void Fehlendes_Zertifikat_Wird_Benannt()
    {
        var o = new GraphMailOptions { TenantId = Mandant, ClientId = Anwendung, Zertifikat = new string('0', 40), Speicher = "CurrentUser" };
        var ex = Assert.Throws<GraphMailException>(() => GraphMailClient.LadeZertifikat(o));
        Assert.Equal("Zertifikat", ex.Schritt);
    }

    [Fact]
    public void SoSafe_Weg_Graph_Braucht_Kein_Passwort_Aber_Die_Graph_Werte()
    {
        var o = new SoSafeMailOptions { Modus = "test", Weg = "graph", Benutzer = "ict@firma.test", Absender = "ict@firma.test", TestEmpfaenger = "ich@firma.test" };
        Assert.True(o.PerGraph);
        Assert.Contains(o.Fehlt(), f => f.Contains("GraphMail:TenantId"));
        Assert.DoesNotContain(o.Fehlt(), f => f.Contains("Passwort") || f.Contains("Mailserver"));
        o.Graph = new GraphMailOptions { TenantId = Mandant, ClientId = Anwendung, Zertifikat = new string('a', 40) };
        Assert.True(o.Bereit);
        Assert.StartsWith("Microsoft Graph", o.WegText);
        Assert.False(new SoSafeMailOptions { Modus = "test", Absender = "a@firma.test", TestEmpfaenger = "b@firma.test" }.PerGraph);
    }

    [Fact]
    public void Shopfloor_Modus_Graph_Ist_Ein_Und_Braucht_Keinen_Mailserver()
    {
        var o = new ShopfloorMailOptions { Modus = "graph", Absender = "shop@firma.test", SendenAb = "2026-12-01 12:00", FreigabeEcht = "Test-Freigabe" };
        Assert.True(o.Ein);
        Assert.True(o.PerGraph);
        Assert.Contains(o.Fehlt(), f => f.Contains("GraphMail:ClientId"));
        o.Graph = new GraphMailOptions { TenantId = Mandant, ClientId = Anwendung, Zertifikat = new string('b', 40) };
        Assert.True(o.Bereit);
        Assert.False(new ShopfloorMailOptions { Modus = "aus", Absender = "shop@firma.test", SendenAb = "2026-12-01" }.Bereit);
    }
}
