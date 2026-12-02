using System.Collections.Concurrent;
using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace TrafagSalesExporter.Services.Mail;

/// <summary>
/// Gemeinsame Einstellungen fuer den Mailversand ueber Microsoft Graph (Entscheid Ingo 2026-12-01, ICT: kein Passwort im Klartext).
/// appsettings <c>GraphMail</c>; die echten Werte stehen nur in <c>appsettings.Production.json</c> auf dem Server (oeffentliches
/// Repository). Eine App-Registrierung fuer SoSafe (ict@) und Shopfloor (shopfloor_CH@); welche Postfaecher sie benutzen darf,
/// regelt die Exchange-Freigabe (RBAC for Applications), nicht dieser Code.
/// </summary>
public sealed class GraphMailOptions
{
    public const string SectionName = "GraphMail";

    /// <summary>Verzeichnis-ID (Mandant) aus Entra.</summary>
    public string TenantId { get; set; } = string.Empty;
    /// <summary>Anwendungs-ID (Client) der App-Registrierung.</summary>
    public string ClientId { get; set; } = string.Empty;
    /// <summary>Fingerabdruck des Zertifikats; Leerzeichen und unsichtbare Zeichen aus dem Zertifikatsdialog werden entfernt.</summary>
    public string Zertifikat { get; set; } = string.Empty;
    /// <summary>„LocalMachine“ (Standard, Webserver) oder „CurrentUser“.</summary>
    public string Speicher { get; set; } = "LocalMachine";
    /// <summary>Optionaler Proxy, z. B. http://proxy:8080 (leer = Systemeinstellung).</summary>
    public string Proxy { get; set; } = string.Empty;

    public string Fingerabdruck => NormalisiereFingerabdruck(Zertifikat);

    public static string NormalisiereFingerabdruck(string? wert)
        => new((wert ?? string.Empty).Where(Uri.IsHexDigit).Select(char.ToUpperInvariant).ToArray());

    /// <summary>Was fehlt, damit ueber Graph versendet werden kann (leer = bereit).</summary>
    public List<string> Fehlt()
    {
        var f = new List<string>();
        if (!Guid.TryParse(TenantId?.Trim(), out _)) f.Add("Mandanten-ID (GraphMail:TenantId)");
        if (!Guid.TryParse(ClientId?.Trim(), out _)) f.Add("Anwendungs-ID (GraphMail:ClientId)");
        if (Fingerabdruck.Length != 40) f.Add("Zertifikat-Fingerabdruck mit 40 Zeichen (GraphMail:Zertifikat)");
        return f;
    }

    public bool Bereit => Fehlt().Count == 0;

    /// <summary>Kurzform fuer Statusanzeigen (ohne IDs): die letzten sechs Zeichen des Fingerabdrucks.</summary>
    public string Kurz => Fingerabdruck.Length >= 6 ? "Zertifikat …" + Fingerabdruck[^6..] : "Zertifikat fehlt";
}

/// <summary>Fehler beim Graph-Versand mit dem Schritt, an dem es scheiterte (fuer Protokoll und Statusanzeige).</summary>
public sealed class GraphMailException(string schritt, string meldung, Exception? inner = null)
    : Exception($"{schritt}: {meldung}", inner)
{
    public string Schritt { get; } = schritt;
}

/// <summary>
/// Holt ein Token per Client-Credentials mit Zertifikat (signierte Client-Assertion, kein geheimer Schluessel) und versendet
/// ueber <c>POST /users/{absender}/sendMail</c>. Synchron, weil beide Aufrufer (SoSafe, Shopfloor) eine <see cref="Action{MailMessage}"/>
/// erwarten und schon im Hintergrund laufen.
/// </summary>
public sealed class GraphMailClient
{
    private static readonly ConcurrentDictionary<string, GraphMailClient> Clients = new();

    private readonly GraphMailOptions _o;
    private readonly HttpClient _http;
    private readonly Func<X509Certificate2> _zertifikat;
    private readonly TimeProvider _zeit;
    private readonly object _sperre = new();
    private string? _token;
    private DateTimeOffset _gueltigBis;

    public const string LoginHost = "https://login.microsoftonline.com";
    public const string GraphHost = "https://graph.microsoft.com";

    public GraphMailClient(GraphMailOptions o, HttpMessageHandler? handler = null, Func<X509Certificate2>? zertifikat = null, TimeProvider? zeit = null)
    {
        _o = o;
        _http = new HttpClient(handler ?? ErstelleHandler(o), disposeHandler: true) { Timeout = TimeSpan.FromSeconds(60) };
        _zertifikat = zertifikat ?? (() => LadeZertifikat(o));
        _zeit = zeit ?? TimeProvider.System;
    }

    /// <summary>Gemeinsamer Client je Mandant/Anwendung/Zertifikat, damit das Token (rund eine Stunde gueltig) wiederverwendet wird.</summary>
    public static GraphMailClient Fuer(GraphMailOptions o)
        => Clients.GetOrAdd($"{o.TenantId.Trim()}|{o.ClientId.Trim()}|{o.Fingerabdruck}|{o.Speicher}|{o.Proxy}", _ => new GraphMailClient(o));

    public static Action<MailMessage> Sender(GraphMailOptions o) => m => Fuer(o).Senden(m);

    private static HttpMessageHandler ErstelleHandler(GraphMailOptions o)
    {
        var h = new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(10) };
        if (!string.IsNullOrWhiteSpace(o.Proxy))
        {
            h.Proxy = new WebProxy(o.Proxy.Trim()) { UseDefaultCredentials = true };
            h.UseProxy = true;
        }
        return h;
    }

    public static X509Certificate2 LadeZertifikat(GraphMailOptions o)
    {
        var ort = string.Equals(o.Speicher?.Trim(), "CurrentUser", StringComparison.OrdinalIgnoreCase) ? StoreLocation.CurrentUser : StoreLocation.LocalMachine;
        using var store = new X509Store(StoreName.My, ort);
        try
        {
            store.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly);
        }
        catch (Exception ex)
        {
            throw new GraphMailException("Zertifikat", $"Speicher {ort}\\My laesst sich nicht oeffnen ({ex.Message})", ex);
        }
        var treffer = store.Certificates.Find(X509FindType.FindByThumbprint, o.Fingerabdruck, validOnly: false);
        if (treffer.Count == 0)
            throw new GraphMailException("Zertifikat", $"kein Zertifikat mit Fingerabdruck …{Ende(o.Fingerabdruck)} in {ort}\\My");
        var cert = treffer[0];
        if (cert.NotAfter < DateTime.Now)
            throw new GraphMailException("Zertifikat", $"abgelaufen am {cert.NotAfter:dd.MM.yyyy}, neues Zertifikat noetig (Anleitung Abschnitt 9)");
        return cert;
    }

    private static string Ende(string s) => s.Length >= 6 ? s[^6..] : s;

    /// <summary>Holt nur ein Token (keine Mail) und meldet, ob Zertifikat, Schluessel, Netz und Entra stimmen.</summary>
    public string PruefeAnmeldung()
    {
        var token = Token(erzwingen: true);
        return $"Anmeldung bei Entra erfolgreich (Token {token.Length} Zeichen, gueltig bis {_gueltigBis.ToLocalTime():HH:mm}). "
               + "Ob Exchange den Versand erlaubt, zeigt erst eine Testmail.";
    }

    public void Senden(MailMessage m)
    {
        if (m.From is null || string.IsNullOrWhiteSpace(m.From.Address))
            throw new GraphMailException("Mail", "kein Absender");
        var body = new StringContent(MailJson(m).ToJsonString(), Encoding.UTF8, "application/json");
        var url = $"{GraphHost}/v1.0/users/{Uri.EscapeDataString(m.From.Address.Trim())}/sendMail";
        for (var versuch = 1; ; versuch++)
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, url) { Content = body };
            req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Token(erzwingen: versuch > 1));
            using var resp = Schicke(req, "Graph");
            if (resp.IsSuccessStatusCode)
                return;
            var text = Lies(resp);
            // Ein abgelaufenes oder widerrufenes Token einmal neu holen, sonst den Graph-Fehler melden
            if (resp.StatusCode == HttpStatusCode.Unauthorized && versuch == 1)
            {
                body = new StringContent(MailJson(m).ToJsonString(), Encoding.UTF8, "application/json");
                continue;
            }
            throw new GraphMailException("Graph", GraphFehler((int)resp.StatusCode, text, m.From.Address.Trim()));
        }
    }

    /// <summary>
    /// Liest JSON lesend aus Graph (GET), z. B. eine SharePoint-Liste fuer das Shopfloor-Board (Fabio Punkt 7a, 2026-12-02). Nur
    /// Erweiterung, der Mailversand bleibt unberuehrt. <paramref name="pfadOderUrl"/> ist ein Pfad unter /v1.0 oder eine ganze
    /// Graph-Adresse (@odata.nextLink). 403 heisst hier: Sites.Selected oder das Leserecht auf der Site fehlt.
    /// </summary>
    public string Lesen(string pfadOderUrl)
    {
        var url = pfadOderUrl.StartsWith(GraphHost, StringComparison.OrdinalIgnoreCase)
            ? pfadOderUrl
            : $"{GraphHost}/v1.0/{pfadOderUrl.TrimStart('/')}";
        for (var versuch = 1; ; versuch++)
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", Token(erzwingen: versuch > 1));
            using var resp = Schicke(req, "Graph");
            var text = Lies(resp);
            if (resp.IsSuccessStatusCode)
                return text;
            if (resp.StatusCode == HttpStatusCode.Unauthorized && versuch == 1)
                continue;
            string meldung = text;
            try { meldung = JsonNode.Parse(text)?["error"]?["message"]?.GetValue<string>() ?? text; } catch (JsonException) { }
            var hinweis = resp.StatusCode == HttpStatusCode.Forbidden ? " (Leserecht fehlt: Sites.Selected und Recht read auf der Site, ICT)" : string.Empty;
            meldung = $"HTTP {(int)resp.StatusCode} {meldung}{hinweis}";
            throw new GraphMailException("Graph", meldung.Length > 450 ? meldung[..450] : meldung);
        }
    }

    /// <summary>Graph-Fehlertext mit Hinweis; 403 ErrorAccessDenied heisst fast immer: Exchange-Freigabe fehlt oder ist noch nicht aktiv.</summary>
    public static string GraphFehler(int status, string antwort, string absender)
    {
        string code = string.Empty, meldung = antwort;
        try
        {
            var e = JsonNode.Parse(antwort)?["error"];
            code = e?["code"]?.GetValue<string>() ?? string.Empty;
            meldung = e?["message"]?.GetValue<string>() ?? antwort;
        }
        catch (JsonException) { }
        var hinweis = status switch
        {
            403 => $" (Exchange-Freigabe fuer {absender} fehlt oder ist noch nicht aktiv; neue Freigaben brauchen bis zu 2 Stunden)",
            404 => $" (Postfach {absender} nicht gefunden)",
            _ => string.Empty
        };
        var text = $"HTTP {status} {code} {meldung}".Replace("  ", " ").Trim() + hinweis;
        return text.Length > 450 ? text[..450] : text;
    }

    private string Token(bool erzwingen)
    {
        lock (_sperre)
        {
            var jetzt = _zeit.GetUtcNow();
            if (!erzwingen && _token is not null && jetzt < _gueltigBis.AddMinutes(-5))
                return _token;
            var assertion = ClientAssertion(_zertifikat(), _o.TenantId.Trim(), _o.ClientId.Trim(), jetzt);
            using var req = new HttpRequestMessage(HttpMethod.Post, $"{LoginHost}/{Uri.EscapeDataString(_o.TenantId.Trim())}/oauth2/v2.0/token")
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["client_id"] = _o.ClientId.Trim(),
                    ["scope"] = $"{GraphHost}/.default",
                    ["client_assertion_type"] = "urn:ietf:params:oauth:client-assertion-type:jwt-bearer",
                    ["client_assertion"] = assertion,
                    ["grant_type"] = "client_credentials"
                })
            };
            using var resp = Schicke(req, "Anmeldung");
            var text = Lies(resp);
            JsonNode? j = null;
            try { j = JsonNode.Parse(text); } catch (JsonException) { }
            var token = j?["access_token"]?.GetValue<string>();
            if (!resp.IsSuccessStatusCode || string.IsNullOrEmpty(token))
            {
                var beschreibung = j?["error_description"]?.GetValue<string>() ?? text;
                var ersteZeile = beschreibung.Split('\n', '\r')[0].Trim();
                throw new GraphMailException("Anmeldung", $"Entra lehnt ab (HTTP {(int)resp.StatusCode}): {(ersteZeile.Length > 400 ? ersteZeile[..400] : ersteZeile)}");
            }
            var sekunden = j?["expires_in"] is { } e && int.TryParse(e.ToString(), out var s) ? s : 3599;
            _token = token;
            _gueltigBis = jetzt.AddSeconds(sekunden);
            return token;
        }
    }

    private HttpResponseMessage Schicke(HttpRequestMessage req, string schritt)
    {
        try
        {
            return _http.Send(req);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException)
        {
            var innen = ex.InnerException is null ? string.Empty : $" ({ex.InnerException.Message})";
            throw new GraphMailException(schritt, $"keine Verbindung zu {req.RequestUri?.Host}: {ex.Message}{innen}"
                                                  + " (Firewall/Proxy pruefen, GraphMail:Proxy)", ex);
        }
    }

    private static string Lies(HttpResponseMessage resp)
    {
        using var r = new StreamReader(resp.Content.ReadAsStream(), Encoding.UTF8);
        return r.ReadToEnd();
    }

    /// <summary>
    /// Signierte Client-Assertion (JWT, RS256) nach Microsoft identity platform „certificate credentials“: Kopf mit x5t (SHA-1) und
    /// x5t#S256 des Zertifikats, aud = Token-Endpunkt, iss = sub = Anwendungs-ID, 10 Minuten gueltig.
    /// </summary>
    public static string ClientAssertion(X509Certificate2 cert, string tenantId, string clientId, DateTimeOffset jetzt)
    {
        RSA? rsa;
        try
        {
            rsa = cert.GetRSAPrivateKey();
        }
        catch (CryptographicException ex)
        {
            throw new GraphMailException("Schluessel", "kein Zugriff auf den privaten Schluessel des Zertifikats; Leserecht fuer das Konto des "
                                                       + $"App-Pools setzen (certlm > Private Schluessel verwalten). {ex.Message}", ex);
        }
        if (rsa is null)
            throw new GraphMailException("Schluessel", "Zertifikat ohne privaten RSA-Schluessel");
        var kopf = new JsonObject
        {
            ["alg"] = "RS256",
            ["typ"] = "JWT",
            ["x5t"] = B64Url(cert.GetCertHash()),
            ["x5t#S256"] = B64Url(cert.GetCertHash(HashAlgorithmName.SHA256))
        };
        var t = jetzt.ToUnixTimeSeconds();
        var inhalt = new JsonObject
        {
            ["aud"] = $"{LoginHost}/{tenantId}/oauth2/v2.0/token",
            ["iss"] = clientId,
            ["sub"] = clientId,
            ["jti"] = Guid.NewGuid().ToString(),
            ["nbf"] = t,
            ["iat"] = t,
            ["exp"] = t + 600
        };
        var ungezeichnet = B64Url(Encoding.UTF8.GetBytes(kopf.ToJsonString())) + "." + B64Url(Encoding.UTF8.GetBytes(inhalt.ToJsonString()));
        byte[] signatur;
        try
        {
            signatur = rsa.SignData(Encoding.ASCII.GetBytes(ungezeichnet), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        }
        catch (CryptographicException ex)
        {
            throw new GraphMailException("Schluessel", $"Signieren mit dem privaten Schluessel fehlgeschlagen (Leserecht des App-Pools?): {ex.Message}", ex);
        }
        return ungezeichnet + "." + B64Url(signatur);
    }

    public static string B64Url(byte[] daten) => Convert.ToBase64String(daten).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    /// <summary>Graph-Nachricht aus einer <see cref="MailMessage"/>: Betreff, HTML oder Text, An/Cc/Bcc/Antwort an. Anhaenge gibt es nicht.</summary>
    public static JsonObject MailJson(MailMessage m)
    {
        static JsonArray Liste(IEnumerable<MailAddress> adressen)
        {
            var a = new JsonArray();
            foreach (var x in adressen)
            {
                var e = new JsonObject { ["address"] = x.Address };
                if (!string.IsNullOrWhiteSpace(x.DisplayName)) e["name"] = x.DisplayName;
                a.Add(new JsonObject { ["emailAddress"] = e });
            }
            return a;
        }

        var nachricht = new JsonObject
        {
            ["subject"] = m.Subject ?? string.Empty,
            ["body"] = new JsonObject { ["contentType"] = m.IsBodyHtml ? "HTML" : "Text", ["content"] = m.Body ?? string.Empty },
            ["toRecipients"] = Liste(m.To)
        };
        if (m.CC.Count > 0) nachricht["ccRecipients"] = Liste(m.CC);
        if (m.Bcc.Count > 0) nachricht["bccRecipients"] = Liste(m.Bcc);
        if (m.ReplyToList.Count > 0) nachricht["replyTo"] = Liste(m.ReplyToList);
        return new JsonObject { ["message"] = nachricht, ["saveToSentItems"] = true };
    }
}
