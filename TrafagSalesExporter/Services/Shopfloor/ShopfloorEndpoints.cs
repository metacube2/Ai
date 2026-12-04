using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace TrafagSalesExporter.Services.Shopfloor;

/// <summary>Liefert den Store beim ersten Zugriff (Datenbank wird erst dann angelegt) und bildet die Pfade auf dem Server.</summary>
public sealed class ShopfloorStoreProvider
{
    private readonly Lazy<ShopfloorStore> _store;
    private readonly IHostEnvironment _env;
    private readonly IOptionsMonitor<ShopfloorOptions> _options;

    public ShopfloorStoreProvider(IHostEnvironment env, IOptionsMonitor<ShopfloorOptions> options)
    {
        _env = env;
        _options = options;
        _store = new Lazy<ShopfloorStore>(Create, LazyThreadSafetyMode.ExecutionAndPublication);
    }

    public ShopfloorStore Store => _store.Value;

    public string DatabasePath => Resolve(_options.CurrentValue.DatabasePath, Path.Combine("shopfloor", "shopfloor.db"));

    public string BackupDirectory
        => string.IsNullOrWhiteSpace(_options.CurrentValue.BackupDirectory)
            ? Path.Combine(Path.GetDirectoryName(DatabasePath) ?? _env.ContentRootPath, "backups")
            : Resolve(_options.CurrentValue.BackupDirectory, "backups");

    private string Resolve(string configured, string fallbackRelative)
    {
        var p = string.IsNullOrWhiteSpace(configured) ? fallbackRelative : configured.Trim();
        return Path.IsPathRooted(p) ? p : Path.Combine(_env.ContentRootPath, p);
    }

    private ShopfloorStore Create()
    {
        var root = Path.Combine(_env.ContentRootPath, "Services", "Shopfloor");
        var config = ShopfloorConfig.Load(Path.Combine(root, "shopfloor_config.json"));
        var db = new ShopfloorDb(DatabasePath);
        db.Initialize(Path.Combine(root, "seed", "shopfloor.seed.db"));
        return new ShopfloorStore(db, config, () => _options.CurrentValue.BaseUrl ?? string.Empty);
    }
}

/// <summary>Tagessicherung der Datenbank (stuendliche Pruefung, eine Kopie pro Tag, 60 Tage Aufbewahrung).</summary>
public sealed class ShopfloorBackupService : BackgroundService
{
    private readonly ShopfloorStoreProvider _provider;
    private readonly IOptionsMonitor<ShopfloorOptions> _options;
    private readonly ILogger<ShopfloorBackupService> _logger;

    public ShopfloorBackupService(ShopfloorStoreProvider provider, IOptionsMonitor<ShopfloorOptions> options, ILogger<ShopfloorBackupService> logger)
    {
        _provider = provider;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken).ConfigureAwait(false);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var o = _options.CurrentValue;
                // Solange niemand freigegeben ist, wird weder eine Datenbank angelegt noch gesichert.
                if (o.OpenForAll || o.AllowedUsers.Count > 0)
                    _provider.Store.Db.Backup(_provider.BackupDirectory, o.BackupKeepDays);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Shopfloor-Sicherung fehlgeschlagen.");
            }
            await Task.Delay(TimeSpan.FromHours(1), stoppingToken).ConfigureAwait(false);
        }
    }
}

public static class ShopfloorEndpoints
{
    public const string Root = "/shopfloor";
    public const string ApiRoot = "/shopfloor/api";

    /// <summary>Zweite Adresse der Schnittstelle (2026-10-15), wie in Fabios Paket vom 14.10. beschrieben.</summary>
    public const string PushAlias = "/api/integration/push";
    public const string IndexPath = "shopfloor/index.html";
    private const string NoAccessText = "Kein Zugriff. Bitte im Reiter Operations anmelden.";
    public const string LoginPage = "/shopfloor/login.html";
    public const string LoginApi = "/shopfloor/api/login";

    /// <summary>Zugriff: freigegebenes Windows-Konto ODER gueltige Shopfloor-Anmeldung (Cookie, seit 2026-10-08).</summary>
    public static bool HasAccess(HttpContext ctx, System.Security.Claims.ClaimsPrincipal? user)
        => ctx.RequestServices.GetRequiredService<IShopfloorAccess>().IsAllowed(user)
           || ShopfloorLogin.IsValidCookie(ctx.RequestServices.GetRequiredService<Microsoft.AspNetCore.DataProtection.IDataProtectionProvider>(),
                  ctx.Request.Cookies[ShopfloorLogin.CookieName], DateTimeOffset.UtcNow,
                  ctx.RequestServices.GetRequiredService<IOptionsMonitor<ShopfloorOptions>>().CurrentValue.LoginPasswordHash);

    public static IServiceCollection AddShopfloor(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<ShopfloorOptions>(configuration.GetSection(ShopfloorOptions.SectionName));
        // Graph-Werte (Mandant, Anwendung, Zertifikat) aus dem gemeinsamen Abschnitt GraphMail (2026-12-01)
        services.PostConfigure<ShopfloorOptions>(o => configuration.GetSection(TrafagSalesExporter.Services.Mail.GraphMailOptions.SectionName).Bind(o.Mail.Graph));
        services.AddSingleton<IShopfloorAccess, ShopfloorAccess>();
        services.AddSingleton<ShopfloorStoreProvider>();
        services.AddHostedService<ShopfloorBackupService>();
        services.AddHostedService<ShopfloorMailSender>();   // 2026-11-26: versendet erst, wenn Shopfloor:Mail bereit ist (Standard aus)
        services.AddSingleton<ShopfloorSapSync>();
        services.AddHostedService(sp => sp.GetRequiredService<ShopfloorSapSync>());
        // Unterhalt aus SharePoint und Operations1 (Fabio Punkt 7, 2026-12-02), beide Schalter Standard aus
        services.AddSingleton<ShopfloorUnterhaltSync>();
        services.AddHostedService(sp => sp.GetRequiredService<ShopfloorUnterhaltSync>());
        // Abwesenheiten aus den Abwesenheitslisten PPA (Regel 04.12.2026), Schalter Standard aus
        services.AddSingleton<ShopfloorAbwesenheitSync>();
        services.AddHostedService(sp => sp.GetRequiredService<ShopfloorAbwesenheitSync>());
        // Operations KPI Liefertreue (2026-10-14), Doku docs/OPERATIONS_KPI_2026-10-14.md
        services.AddSingleton<KpiLiefertreueSync>();
        services.AddHostedService(sp => sp.GetRequiredService<KpiLiefertreueSync>());
        // Passwoerter aller Bereichs-Logins in der DB (2026-10-15). Gehoert nach Program.cs, sobald die fremden
        // unkommittierten Aenderungen dort erledigt sind; hier, weil AddShopfloor die einzige freie Registrierstelle ist.
        AccessPasswordAdministration.Register(services);
        return services;
    }

    /// <summary>
    /// Zugriffssperre fuer die statischen Dateien und die API unter /shopfloor. Muss VOR UseStaticFiles stehen.
    /// Authentifiziert selbst, weil UseAuthentication erst danach laeuft. /shopfloor/ wird auf index.html umgeleitet.
    /// </summary>
    public static IApplicationBuilder UseShopfloorAccess(this IApplicationBuilder app)
    {
        return app.Use(async (ctx, next) =>
        {
            if (!ctx.Request.Path.StartsWithSegments(Root, StringComparison.OrdinalIgnoreCase))
            {
                await next().ConfigureAwait(false);
                return;
            }

            // Die Schnittstelle prueft ihr Bearer-Token selbst und braucht keinen freigegebenen Windows-Benutzer.
            var isPush = ctx.Request.Path.Equals(ApiRoot + "/integration/push", StringComparison.OrdinalIgnoreCase)
                         && ctx.Request.Headers.Authorization.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase);
            // Anmeldeseite und Anmelde-Endpunkt sind ohne Freigabe erreichbar (Login 2026-10-08).
            var isLogin = ctx.Request.Path.Equals(LoginPage, StringComparison.OrdinalIgnoreCase)
                          || ctx.Request.Path.Equals(LoginApi, StringComparison.OrdinalIgnoreCase)
                          || ctx.Request.Path.Equals(Root + "/logo.png", StringComparison.OrdinalIgnoreCase);
            if (!isPush && !isLogin)
            {
                System.Security.Claims.ClaimsPrincipal? user = ctx.User;
                if (user?.Identity?.IsAuthenticated != true)
                {
                    try
                    {
                        user = (await ctx.AuthenticateAsync().ConfigureAwait(false)).Principal ?? user;
                    }
                    catch (InvalidOperationException)
                    {
                        // kein Standard-Schema konfiguriert: gilt als nicht angemeldet
                    }
                }
                if (!HasAccess(ctx, user))
                {
                    // Seiten fuehren zur Anmeldung, API-Aufrufe bekommen 403.
                    var path = ctx.Request.Path.Value ?? string.Empty;
                    if (!path.StartsWith(ApiRoot, StringComparison.OrdinalIgnoreCase) &&
                        (path.EndsWith(".html", StringComparison.OrdinalIgnoreCase) || path.Equals(Root, StringComparison.OrdinalIgnoreCase) || path.Equals(Root + "/", StringComparison.OrdinalIgnoreCase)))
                    {
                        ctx.Response.Redirect(ctx.Request.PathBase + LoginPage);
                        return;
                    }
                    ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
                    ctx.Response.ContentType = "text/plain; charset=utf-8";
                    await ctx.Response.WriteAsync(NoAccessText).ConfigureAwait(false);
                    return;
                }
            }

            if (ctx.Request.Path.Equals(Root, StringComparison.OrdinalIgnoreCase) || ctx.Request.Path.Equals(Root + "/", StringComparison.OrdinalIgnoreCase))
                ctx.Request.Path = Root + "/index.html";
            // 2026-10-08: nach dem Design-Deploy zeigte Ingos Browser noch die alte style.css aus dem Cache. no-cache heisst
            // "vor Gebrauch beim Server nachfragen" (ETag, 304 wenn unveraendert), nicht "nie zwischenspeichern".
            if (!ctx.Request.Path.StartsWithSegments(ApiRoot, StringComparison.OrdinalIgnoreCase))
                ctx.Response.OnStarting(() =>
                {
                    ctx.Response.Headers.CacheControl = "no-cache";
                    return Task.CompletedTask;
                });
            await next().ConfigureAwait(false);
        });
    }

    // ------------------------------------------------------------ Hilfen
    private static async Task<IResult> Mengen(HttpContext c, bool write)
    {
        var tag = c.Request.Query["tag"].ToString();
        var day = DateOnly.FromDateTime(DateTime.Today);
        if (tag.Length > 0 && !DateOnly.TryParseExact(tag, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out day))
            return Results.Json(new { error = "tag als JJJJ-MM-TT" }, statusCode: 400);
        try
        {
            var result = await c.RequestServices.GetRequiredService<ShopfloorSapSync>().MengenAsync(day, write, c.RequestAborted,
                c.Request.Query.ContainsKey("matex") ? c.Request.Query["matex"].ToString() : null);
            return J(c, result);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Results.Json(new { ok = false, meldung = ex.GetBaseException().Message }, statusCode: 502);
        }
    }

    private static async Task<IResult> Verkauf(HttpContext c, bool write)
    {
        var tag = c.Request.Query["tag"].ToString();
        var day = DateOnly.FromDateTime(DateTime.Today);
        if (tag.Length > 0 && !DateOnly.TryParseExact(tag, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out day))
            return Results.Json(new { error = "tag als JJJJ-MM-TT" }, statusCode: 400);
        try
        {
            var result = await c.RequestServices.GetRequiredService<ShopfloorSapSync>().VerkaufAsync(day, write, c.RequestAborted);
            return J(c, result);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Results.Json(new { ok = false, meldung = ex.GetBaseException().Message }, statusCode: 502);
        }
    }

    private static async Task<IResult> Verzug(HttpContext c, bool write)
    {
        var tag = c.Request.Query["tag"].ToString();
        var day = DateOnly.FromDateTime(DateTime.Today);
        if (tag.Length > 0 && !DateOnly.TryParseExact(tag, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out day))
            return Results.Json(new { error = "tag als JJJJ-MM-TT" }, statusCode: 400);
        try
        {
            var result = await c.RequestServices.GetRequiredService<ShopfloorSapSync>().VerzugAsync(day, write, c.RequestAborted,
                Ersetzen(c), LayoutProbe(c));
            return J(c, result);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Results.Json(new { ok = false, meldung = ex.GetBaseException().Message }, statusCode: 502);
        }
    }

    /// <summary>Vorschau Nenner fuer die KW eines Tages (nur lesen, schreibt nichts): GET sap/nenner?tag=JJJJ-MM-TT.</summary>
    private static async Task<IResult> Nenner(HttpContext c)
    {
        var tag = c.Request.Query["tag"].ToString();
        var day = DateOnly.FromDateTime(DateTime.Today).AddDays(-7);
        if (tag.Length > 0 && !DateOnly.TryParseExact(tag, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out day))
            return Results.Json(new { error = "tag als JJJJ-MM-TT" }, statusCode: 400);
        try
        {
            return J(c, await c.RequestServices.GetRequiredService<ShopfloorSapSync>().NennerVorschauAsync(day, c.RequestAborted));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Results.Json(new { ok = false, meldung = ex.GetBaseException().Message }, statusCode: 502);
        }
    }

    /// <summary>Verkauf „Verrechnung bis morgen“ (Fabio Punkt 8, 2026-12-02): GET = Vorschau mit Liste je Lieferung, POST = schreiben.</summary>
    private static async Task<IResult> Verrechnung(HttpContext c, bool write)
    {
        try
        {
            return J(c, await c.RequestServices.GetRequiredService<ShopfloorSapSync>().VerrechnungAsync(write, c.RequestAborted));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Results.Json(new { ok = false, meldung = ex.GetBaseException().Message }, statusCode: 502);
        }
    }

    private static async Task<IResult> Abwesenheit(HttpContext c, bool write)
    {
        try
        {
            var a = c.Request.Query["ab"].ToString();
            DateOnly? ab = DateOnly.TryParseExact(a, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;
            return J(c, await c.RequestServices.GetRequiredService<ShopfloorAbwesenheitSync>().LaufAsync(write, c.RequestAborted, ab));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Results.Json(new { ok = false, meldung = ex.GetBaseException().Message }, statusCode: 502);
        }
    }

    /// <summary>Unterhalt (Fabio Punkt 7, 2026-12-02): GET = Vorschau, POST = schreiben; quelle = stoerungen oder operations1.</summary>
    private static async Task<IResult> Unterhalt(HttpContext c, string quelle, bool write)
    {
        try
        {
            var sync = c.RequestServices.GetRequiredService<ShopfloorUnterhaltSync>();
            var result = quelle switch
            {
                "stoerungen" => await sync.StoerungenAsync(write, c.RequestAborted),
                "wartungen" => await sync.WartungenAsync(write, c.RequestAborted),
                _ => await sync.Operations1Async(write, c.RequestAborted)
            };
            return J(c, result);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Results.Json(new { ok = false, meldung = ex.GetBaseException().Message }, statusCode: 502);
        }
    }

    private static async Task<IResult> CoPa(HttpContext c, bool write)
    {
        var tag = c.Request.Query["tag"].ToString();
        var day = DateOnly.FromDateTime(DateTime.Today);
        if (tag.Length > 0 && !DateOnly.TryParseExact(tag, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out day))
            return Results.Json(new { error = "tag als JJJJ-MM-TT" }, statusCode: 400);
        try
        {
            var result = await c.RequestServices.GetRequiredService<ShopfloorSapSync>().CoPaAsync(day, write, c.RequestAborted);
            return J(c, result);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Results.Json(new { ok = false, meldung = ex.GetBaseException().Message }, statusCode: 502);
        }
    }

    private static async Task<IResult> Vorrat(HttpContext c, bool write)
    {
        var tag = c.Request.Query["tag"].ToString();
        var day = DateOnly.FromDateTime(DateTime.Today);
        if (tag.Length > 0 && !DateOnly.TryParseExact(tag, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out day))
            return Results.Json(new { error = "tag als JJJJ-MM-TT" }, statusCode: 400);
        try
        {
            var result = await c.RequestServices.GetRequiredService<ShopfloorSapSync>().VorratAsync(day, write, c.RequestAborted,
                Ersetzen(c), LayoutProbe(c));
            return J(c, result);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Results.Json(new { ok = false, meldung = ex.GetBaseException().Message }, statusCode: 502);
        }
    }

    /// <summary>
    /// Nur Vorschau (GET, P76-Befund 13.11.): ZC22-Layoutfilter ausprobieren, ohne die Schalter umzulegen, z. B.
    /// <c>sap/vorrat?tag=2026-11-16&amp;zc22status=FREI DRUC RÜCK VOKL*&amp;zc22arbpl=M*</c>. Ohne beide Parameter gilt die Konfiguration.
    /// </summary>
    private static ShopfloorLayoutFilter? LayoutProbe(HttpContext c)
        => c.Request.Query.ContainsKey("zc22status") || c.Request.Query.ContainsKey("zc22arbpl")
            ? new ShopfloorLayoutFilter(ShopfloorLayoutFilter.Muster(c.Request.Query["zc22status"].ToString()),
                ShopfloorLayoutFilter.Muster(c.Request.Query["zc22arbpl"].ToString()))
            : null;

    /// <summary>Stichtagswerte bewusst neu schreiben (Mail Fabio 2026-11-13): <c>?ersetzen=1</c>; sonst bleibt der erste SAP-Wert des Tages.</summary>
    private static bool Ersetzen(HttpContext c) => c.Request.Query["ersetzen"].ToString() is "1" or "true" or "ja";

    /// <summary>Morgenwerte der Stichtagsfelder aus dem Verlauf, GET Vorschau, POST zuruecksetzen (Mail Fabio 2026-11-13).</summary>
    private static IResult Morgenwerte(HttpContext c, bool write)
    {
        var ci = System.Globalization.CultureInfo.InvariantCulture;
        var st = System.Globalization.DateTimeStyles.None;
        if (!DateOnly.TryParseExact(c.Request.Query["von"].ToString(), "yyyy-MM-dd", ci, st, out var von)
            || !DateOnly.TryParseExact(c.Request.Query["bis"].ToString(), "yyyy-MM-dd", ci, st, out var bis))
            return Results.Json(new { error = "von und bis als JJJJ-MM-TT" }, statusCode: 400);
        try
        {
            return J(c, ShopfloorStichtag.RestoreMorning(Store(c), von, bis, write));
        }
        catch (ArgumentException ex)
        {
            return Results.Json(new { error = ex.Message }, statusCode: 400);
        }
    }

    private static JsonObject KpiStatus(KpiLiefertreueSync sync, string? cut)
    {
        var result = new JsonObject
        {
            ["laeuft"] = sync.Running,
            ["letzter_abruf"] = sync.LastResult.DeepClone(),
            ["warnung"] = sync.MissingWarning(DateTime.Now),
            ["staende"] = sync.SnapshotList(),
            ["ausschluesse"] = new JsonArray(sync.Exclusions().Select(e => (JsonNode?)new JsonObject
            {
                ["id"] = e.Id, ["typ"] = e.Typ, ["schluessel"] = e.Schluessel, ["bezeichnung"] = e.Bezeichnung, ["grund"] = e.Grund
            }).ToArray())
        };
        if (sync.Snapshot(cut) is { } snap)
        {
            var s = KpiLiefertreue.Summarize(snap.Data);
            result["stand"] = new JsonObject
            {
                ["cut"] = s.Cut, ["zeitraum"] = s.Period, ["stand"] = s.Stand, ["quelle"] = snap.Source, ["erstellt"] = snap.CreatedAt,
                ["otd"] = new JsonArray(s.OtdTol, s.OtdStrict, s.OtdBase), ["otif"] = new JsonArray(s.OtifTol, s.OtifStrict, s.OtifBase),
                ["otp"] = new JsonArray(s.OtpTol, s.OtpStrict, s.OtpBase), ["monat"] = s.LastMonth,
                ["otd_monat"] = s.OtdLast, ["otif_monat"] = s.OtifLast, ["otp_monat"] = s.OtpLast, ["zu_frueh"] = s.Early5, ["zu_spaet"] = s.LateInEval
            };
        }
        return result;
    }

    private static IResult J(HttpContext ctx, JsonNode? node, int status = 200)
    {
        ctx.Response.Headers.CacheControl = "no-store";
        return Results.Text(SfJson.Dump(node), "application/json; charset=utf-8", Encoding.UTF8, status);
    }

    private static async Task<JsonObject> Body(HttpContext ctx)
    {
        using var reader = new StreamReader(ctx.Request.Body, Encoding.UTF8);
        var text = await reader.ReadToEndAsync().ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(text))
            return new JsonObject();
        try
        {
            return JsonNode.Parse(text) as JsonObject ?? new JsonObject();
        }
        catch (JsonException)
        {
            throw new ShopfloorException("Ungültiges JSON");
        }
    }

    private static string Editor(HttpContext ctx)
        => ctx.RequestServices.GetRequiredService<IShopfloorAccess>().EditorName(ctx.User);

    private static ShopfloorStore Store(HttpContext ctx) => ctx.RequestServices.GetRequiredService<ShopfloorStoreProvider>().Store;

    private static string Today() => DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static bool TokenOk(HttpContext ctx, string configured)
    {
        if (string.IsNullOrEmpty(configured))
            return false;
        var expected = Encoding.UTF8.GetBytes("Bearer " + configured);
        var given = Encoding.UTF8.GetBytes(ctx.Request.Headers.Authorization.ToString());
        return given.Length == expected.Length && CryptographicOperations.FixedTimeEquals(given, expected);
    }

    private static async ValueTask<object?> Guard(EndpointFilterInvocationContext c, EndpointFilterDelegate next)
    {
        var ctx = c.HttpContext;
        try
        {
            // Aenderungen nur mit dem Header, den die Oberflaeche immer mitschickt. Eine fremde Webseite kann ihn
            // ohne Vorabfrage (CORS) nicht setzen, das schliesst Fremdaufrufe mit dem Windows-Login des Benutzers aus.
            var isPush = ctx.Request.Path.Equals(ApiRoot + "/integration/push", StringComparison.OrdinalIgnoreCase)
                         || ctx.Request.Path.Equals(PushAlias, StringComparison.OrdinalIgnoreCase);
            if (!isPush && !HttpMethods.IsGet(ctx.Request.Method) && !ctx.Request.Headers.ContainsKey("X-User"))
                return J(ctx, new JsonObject { ["error"] = "Ungültige Anfrage" }, StatusCodes.Status403Forbidden);

            if (!isPush)
            {
                if (!HasAccess(ctx, ctx.User))
                    return Results.Text(NoAccessText, "text/plain; charset=utf-8", Encoding.UTF8, StatusCodes.Status403Forbidden);
            }
            return await next(c).ConfigureAwait(false);
        }
        catch (ShopfloorException e)
        {
            return J(ctx, new JsonObject { ["error"] = e.Message }, e.StatusCode);
        }
        catch (Exception e)
        {
            ctx.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("Shopfloor").LogError(e, "Shopfloor-Anfrage fehlgeschlagen: {Path}", ctx.Request.Path);
            return J(ctx, new JsonObject { ["error"] = e.Message }, StatusCodes.Status500InternalServerError);
        }
    }

    /// <summary>Alle Endpunkte von server.py unter /shopfloor/api, mit denselben JSON-Formen.</summary>
    public static WebApplication MapShopfloor(this WebApplication app)
    {
        // Anmeldung (2026-10-08): ausserhalb der Gruppe, weil der Guard sonst schon den Zugriff verlangt.
        app.MapPost(LoginApi, async Task<IResult> (HttpContext c) =>
        {
            var options = c.RequestServices.GetRequiredService<IOptionsMonitor<ShopfloorOptions>>().CurrentValue;
            var body = await JsonNode.ParseAsync(c.Request.Body) as JsonObject;
            var user = body?["user"]?.GetValue<string>();
            var password = body?["password"]?.GetValue<string>();
            if (!ShopfloorLogin.Verify(options, user, password))
            {
                await Task.Delay(800);   // bremst Durchprobieren
                return J(c, new JsonObject { ["ok"] = false, ["error"] = "Benutzer oder Passwort falsch" }, StatusCodes.Status401Unauthorized);
            }
            var expires = DateTimeOffset.UtcNow.AddHours(Math.Clamp(options.LoginHours, 1, 24 * 14));
            c.Response.Cookies.Append(ShopfloorLogin.CookieName,
                ShopfloorLogin.CreateCookieValue(c.RequestServices.GetRequiredService<Microsoft.AspNetCore.DataProtection.IDataProtectionProvider>(), expires, options.LoginPasswordHash),
                new CookieOptions
                {
                    HttpOnly = true,
                    Secure = c.Request.IsHttps,
                    SameSite = SameSiteMode.Strict,
                    Path = (c.Request.PathBase.HasValue ? c.Request.PathBase.Value : string.Empty) + Root,
                    Expires = expires
                });
            return J(c, new JsonObject { ["ok"] = true });
        }).DisableAntiforgery();

        var g = app.MapGroup(ApiRoot).DisableAntiforgery();
        g.AddEndpointFilter(Guard);

        // --- Lesen
        g.MapGet("/config", (HttpContext c) =>
        {
            c.Response.Headers.CacheControl = "no-store";
            return Results.Text(Store(c).Config.RawJson, "application/json; charset=utf-8", Encoding.UTF8);
        });
        g.MapGet("/whoami", (HttpContext c) => J(c, new JsonObject { ["user"] = Editor(c), ["name"] = c.User.Identity?.Name }));
        g.MapPost("/logout", (HttpContext c) =>
        {
            c.Response.Cookies.Delete(ShopfloorLogin.CookieName, new CookieOptions { Path = (c.Request.PathBase.HasValue ? c.Request.PathBase.Value : string.Empty) + Root });
            return J(c, new JsonObject { ["ok"] = true });
        });
        // SAP-Abgleich (ShopZd05Set, ShopAufSet), 2026-10-07: Status und Abgleich auf Knopfdruck.
        g.MapGet("/sap/status", (HttpContext c) => J(c, c.RequestServices.GetRequiredService<ShopfloorSapSync>().LastResult.DeepClone()));
        // Mengen des Vortags (J5, J8, J11), 2026-10-16: GET = Vorschau ohne Schreiben, POST = schreiben (manuelle Werte bleiben).
        g.MapGet("/sap/mengen", async Task<IResult> (HttpContext c) => await Mengen(c, false));
        g.MapPost("/sap/mengen", async Task<IResult> (HttpContext c) => await Mengen(c, true));
        // Verkauf J4 (erwarteter Umsatz Monat, Gutschriften aus Fiori «Umsatz prüfen»), 2026-11-02: GET = Vorschau, POST = schreiben.
        g.MapGet("/sap/verkauf", async Task<IResult> (HttpContext c) => await Verkauf(c, false));
        g.MapPost("/sap/verkauf", async Task<IResult> (HttpContext c) => await Verkauf(c, true));
        // PPD-Verzug je Abteilung wie ZC22 (ShopAufSet Typ VZ), 2026-11-02: GET = Vorschau, POST = schreiben.
        g.MapGet("/sap/verzug", async Task<IResult> (HttpContext c) => await Verzug(c, false));
        g.MapPost("/sap/verzug", async Task<IResult> (HttpContext c) => await Verzug(c, true));
        g.MapGet("/sap/vorrat", async Task<IResult> (HttpContext c) => await Vorrat(c, false));
        // Auftragsliste des Vorrats je Stichtag (Paket Fabio 19.11.2026), fuer den auftragsgenauen Abgleich mit ZC22
        g.MapGet("/sap/vorrat/auftraege", (HttpContext c) => J(c, Store(c).VorratAuftraegeTage_()));
        g.MapGet("/sap/vorrat/auftraege.csv", (HttpContext c) =>
        {
            var tag = c.Request.Query["tag"].ToString();
            var liste = Store(c).GetVorratAuftraege(tag);
            return liste is null
                ? J(c, new JsonObject { ["error"] = $"Keine Auftragsliste fuer {tag} gespeichert" }, StatusCodes.Status404NotFound)
                : Results.File(ShopfloorSapVorrat.AuftraegeCsv(tag, liste), "text/csv; charset=utf-8", $"shopfloor_vorrat_auftraege_{tag}.csv");
        });
        // Welle 2 / Punkt 9 (2026-11-26): Nachschlagen nach Kundenauftrag/Position, Vorschau Nenner; Schalter aus bis T76K912954 in P76
        g.MapGet("/sap/kdtermin", async Task<IResult> (HttpContext c) => J(c, await c.RequestServices.GetRequiredService<ShopfloorSapSync>()
            .KdTerminNachschlagenAsync(c.Request.Query["module"], c.Request.Query["vbeln"], c.Request.Query["posnr"], c.Request.Query["id"], c.RequestAborted)));
        g.MapGet("/sap/nenner", async Task<IResult> (HttpContext c) => await Nenner(c));
        // Rueckstands-Schnappschuss (Entscheide Fabio 03.12.2026): nur Zaehlung, ?alle=1 auch andere Linien
        g.MapGet("/sap/rueckstand-snap", (HttpContext c) =>
        {
            using var con = Store(c).Db.Open();
            return J(c, ShopfloorRueckstandSnap.Auswertung(con, c.Request.Query["alle"] == "1"));
        });
        g.MapGet("/sap/rueckstand-snap/ereignisse", (HttpContext c) =>
        {
            using var con = Store(c).Db.Open();
            return J(c, ShopfloorRueckstandSnap.Ereignisse(con, c.Request.Query["alle"] == "1"));
        });
        g.MapGet("/sap/copa", async Task<IResult> (HttpContext c) => await CoPa(c, false));
        g.MapPost("/sap/copa", async Task<IResult> (HttpContext c) => await CoPa(c, true));
        // Fabio 02.12.2026 Punkt 8 und 7: Verrechnung bis morgen (SAP), Stoerungen (SharePoint), offene Instandhaltungen (Operations1)
        g.MapGet("/sap/verrechnung", async Task<IResult> (HttpContext c) => await Verrechnung(c, false));
        g.MapPost("/sap/verrechnung", async Task<IResult> (HttpContext c) => await Verrechnung(c, true));
        // Abwesenheiten (Regel 04.12.2026): GET = Vorschau (Konto, Lesbarkeit, Summen, unbekannte Codes; ?ab=JJJJ-MM-TT), POST = schreiben
        g.MapGet("/abwesenheit/status", (HttpContext c) => J(c, c.RequestServices.GetRequiredService<ShopfloorAbwesenheitSync>().LastResult.DeepClone()));
        g.MapGet("/abwesenheit", async Task<IResult> (HttpContext c) => await Abwesenheit(c, false));
        g.MapPost("/abwesenheit", async Task<IResult> (HttpContext c) => await Abwesenheit(c, true));
        g.MapGet("/unterhalt/status", (HttpContext c) => J(c, c.RequestServices.GetRequiredService<ShopfloorUnterhaltSync>().LastResult.DeepClone()));
        g.MapGet("/unterhalt/stoerungen", async Task<IResult> (HttpContext c) => await Unterhalt(c, "stoerungen", false));
        g.MapPost("/unterhalt/stoerungen", async Task<IResult> (HttpContext c) => await Unterhalt(c, "stoerungen", true));
        g.MapGet("/unterhalt/operations1", async Task<IResult> (HttpContext c) => await Unterhalt(c, "operations1", false));
        g.MapPost("/unterhalt/operations1", async Task<IResult> (HttpContext c) => await Unterhalt(c, "operations1", true));
        // Wartungen (Regel Fabio 04.12.2026): GET = Vorschau je Tag mit Monatssummen, POST = schreiben
        g.MapGet("/unterhalt/wartungen", async Task<IResult> (HttpContext c) => await Unterhalt(c, "wartungen", false));
        g.MapPost("/unterhalt/wartungen", async Task<IResult> (HttpContext c) => await Unterhalt(c, "wartungen", true));
        // Reports nur lesend auswerten (Felder, Verteilungen, Monatszaehlung je Datumsfeld); ?monat=JJJJ-MM (Vorgabe Vormonat)
        g.MapGet("/unterhalt/operations1/reports", async Task<IResult> (HttpContext c) =>
        {
            try
            {
                var m = c.Request.Query["monat"].ToString();
                var monat = DateOnly.TryParseExact(m + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
                    ? d : DateOnly.FromDateTime(DateTime.Today).AddMonths(-1);
                return J(c, await c.RequestServices.GetRequiredService<ShopfloorUnterhaltSync>().ReportsVorschauAsync(monat, c.RequestAborted));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return Results.Json(new { ok = false, meldung = ex.GetBaseException().Message }, statusCode: 502);
            }
        });
        g.MapPost("/sap/vorrat", async Task<IResult> (HttpContext c) => await Vorrat(c, true));
        g.MapGet("/sap/morgenwerte", (HttpContext c) => Morgenwerte(c, false));
        g.MapPost("/sap/morgenwerte", (HttpContext c) => Morgenwerte(c, true));
        g.MapPost("/sap/sync", async Task<IResult> (HttpContext c) =>
        {
            try
            {
                var result = await c.RequestServices.GetRequiredService<ShopfloorSapSync>().RunAsync(c.RequestAborted);
                return J(c, result.DeepClone());
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return J(c, new JsonObject { ["ok"] = false, ["meldung"] = ex.GetBaseException().Message }, 502);
            }
        });
        g.MapGet("/records", (HttpContext c) => J(c, Store(c).GetRecords(c.Request.Query["module"])));
        g.MapGet("/daily", (HttpContext c) => J(c, Store(c).GetDaily(c.Request.Query["module"], c.Request.Query["from"], c.Request.Query["to"])));
        g.MapGet("/agenda", (HttpContext c) =>
        {
            var day = c.Request.Query["day"].ToString();
            return J(c, Store(c).AgendaStatus(string.IsNullOrEmpty(day) ? Today() : day));
        });
        g.MapGet("/history", (HttpContext c) => J(c, Store(c).GetHistory(c.Request.Query["module"], c.Request.Query["ref"])));
        // Uebersicht „Aenderungen“ ueber alle Seiten (Fabio 27.11.2026 Punkt 15)
        g.MapGet("/history/all", (HttpContext c) =>
        {
            var q = c.Request.Query;
            int Int(string k, int d) => int.TryParse(q[k].ToString(), out var v) ? v : d;
            return J(c, Store(c).GetHistoryAll(q["von"], q["bis"], q["module"], q["user"], q["source"], Int("limit", 200), Int("offset", 0)));
        });
        g.MapGet("/export.csv", (HttpContext c) =>
        {
            var module = c.Request.Query["module"].ToString();
            var bytes = Store(c).ExportCsv(module);
            return Results.File(bytes, "text/csv; charset=utf-8", $"shopfloor_{module}_{Today()}.csv");
        });
        g.MapGet("/zd05", (HttpContext c) => J(c, Store(c).GetZd05(c.Request.Query["day"])));
        g.MapGet("/zd05/history", (HttpContext c) => J(c, Store(c).GetZd05History()));
        g.MapGet("/radar", (HttpContext c) => J(c, Store(c).GetRadar(c.Request.Query["day"])));
        // Radar je Stichtag festhalten, Knopf „Stand heute festhalten“ (Fabio/Marco 27.11.2026 Punkt 13)
        g.MapPost("/radar/stichtag", (HttpContext c) => J(c, Store(c).RadarFesthalten(Editor(c))));
        g.MapGet("/meeting", (HttpContext c) => J(c, Store(c).GetMeeting(c.Request.Query["day"])));
        g.MapGet("/people", (HttpContext c) => J(c, Store(c).GetPeople()));
        g.MapGet("/mail", (HttpContext c) => J(c, Store(c).GetMail(c.RequestServices.GetRequiredService<IOptionsMonitor<ShopfloorOptions>>().CurrentValue.Mail)));
        g.MapGet("/mail/preview", (HttpContext c) =>
            Results.Text(Store(c).MailPreviewHtml(c.Request.Query["id"]) ?? "nicht gefunden", "text/html; charset=utf-8", Encoding.UTF8));
        g.MapGet("/forecast", (HttpContext c) => J(c, Store(c).GetForecast(c.Request.Query["monday"])));
        g.MapGet("/forecast/orders", (HttpContext c) => J(c, Store(c).GetForecastOrders()));
        g.MapGet("/integration/schema", (HttpContext c) => J(c, Store(c).IntegrationSchema()));

        // --- Schreiben
        g.MapPost("/records", async Task<IResult> (HttpContext c) => J(c, Store(c).PostRecord(await Body(c), Editor(c))));
        g.MapPost("/daily", async Task<IResult> (HttpContext c) => J(c, Store(c).PostDaily(await Body(c), Editor(c))));
        g.MapDelete("/records/{id:long}", (HttpContext c, long id) =>
        {
            Store(c).DeleteRecord(id, Editor(c));
            return J(c, new JsonObject { ["ok"] = true });
        });
        // Excel der Teamleiter einlesen (Paket Fabio 19.11.2026): ?apply=1 uebernimmt, sonst Vorschau. Rumpf = .xlsx-Datei.
        g.MapPost("/import/excel", async Task<IResult> (HttpContext c) =>
        {
            const long maxBytes = 60L * 1024 * 1024;
            if (c.Request.ContentLength is > maxBytes)
                throw new ShopfloorException("Datei zu gross (hoechstens 60 MB).");
            using var ms = new MemoryStream();
            await c.Request.Body.CopyToAsync(ms);
            if (ms.Length == 0)
                throw new ShopfloorException("Keine Datei erhalten.");
            ms.Position = 0;
            var apply = c.Request.Query["apply"].ToString() is "1" or "true";
            var provider = c.RequestServices.GetRequiredService<ShopfloorStoreProvider>();
            var name = c.Request.Query["datei"].ToString();
            return J(c, ShopfloorExcelImport.Ausfuehren(provider.Store, ms, Editor(c), apply, provider.BackupDirectory, name));
        });
        g.MapPost("/zd05/{action}", async Task<IResult> (HttpContext c, string action) => J(c, Store(c).PostZd05(action, await Body(c), Editor(c))));
        g.MapPost("/forecast/{action}", async Task<IResult> (HttpContext c, string action) => J(c, Store(c).PostForecast(action, await Body(c), Editor(c))));
        g.MapPost("/people", async Task<IResult> (HttpContext c) => J(c, Store(c).PostMail("people", await Body(c), Editor(c))));
        g.MapPost("/mail/{action}", async Task<IResult> (HttpContext c, string action) => J(c, Store(c).PostMail(action, await Body(c), Editor(c))));

        // --- Operations KPI, Liefertreue OTD/OTIF/OTP (2026-10-14)
        g.MapGet("/kpi/liefertreue", (HttpContext c) => J(c, KpiStatus(c.RequestServices.GetRequiredService<KpiLiefertreueSync>(), c.Request.Query["cut"])));
        g.MapGet("/kpi/liefertreue/export.xlsx", (HttpContext c) =>
        {
            var snap = c.RequestServices.GetRequiredService<KpiLiefertreueSync>().Snapshot(c.Request.Query["cut"])
                       ?? throw new ShopfloorException("Kein Stand vorhanden.", 404);
            var cut = snap.Data["cut"]!.GetValue<string>();
            return Results.File(KpiLiefertreue.ExportXlsx(snap.Data), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"Liefertreue_1100_verspaetet_{cut[..4]}-{cut[4..]}.xlsx");
        });
        // Rubrik Kunden (Fabio 2026-11-02): Blaetter "Kunden YTD" und "Kunden pro Monat", ?q= wie die Suche der Seite
        g.MapGet("/kpi/liefertreue/kunden.xlsx", (HttpContext c) =>
        {
            var snap = c.RequestServices.GetRequiredService<KpiLiefertreueSync>().Snapshot(c.Request.Query["cut"])
                       ?? throw new ShopfloorException("Kein Stand vorhanden.", 404);
            var cut = snap.Data["cut"]!.GetValue<string>();
            var bytes = KpiLiefertreue.ExportCustomersXlsx(snap.Data, c.Request.Query["q"])
                        ?? throw new ShopfloorException("Dieser Stand hat noch keine Kundensicht; sie entsteht mit dem nächsten Abruf.", 404);
            return Results.File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                $"Liefertreue_1100_Kunden_{cut[..4]}-{cut[4..]}.xlsx");
        });
        g.MapPost("/kpi/liefertreue/sync", async Task<IResult> (HttpContext c) =>
        {
            var body = await Body(c);
            var started = c.RequestServices.GetRequiredService<KpiLiefertreueSync>().Start(SfJson.GetString(body, "cut"), Editor(c));
            return J(c, new JsonObject { ["ok"] = started, ["meldung"] = started ? "Abruf gestartet" : "Abruf laeuft bereits" });
        });
        g.MapPost("/kpi/exclusions", async Task<IResult> (HttpContext c) =>
        {
            c.RequestServices.GetRequiredService<KpiLiefertreueSync>().SaveExclusion(await Body(c), Editor(c));
            return J(c, new JsonObject { ["ok"] = true });
        });
        g.MapDelete("/kpi/exclusions/{id:long}", (HttpContext c, long id) =>
        {
            c.RequestServices.GetRequiredService<KpiLiefertreueSync>().DeleteExclusion(id);
            return J(c, new JsonObject { ["ok"] = true });
        });
        // Seite ausserhalb von /api, damit die Zugriffssperre ohne Anmeldung auf login.html umleitet (wie index.html).
        app.MapGet(Root + "/kpi/liefertreue.html", (HttpContext c, IHostEnvironment env) =>
        {
            var sync = c.RequestServices.GetRequiredService<KpiLiefertreueSync>();
            var snap = sync.Snapshot(c.Request.Query["cut"]);
            if (snap is null)
                return Results.Text("Noch kein Stand vorhanden.", "text/plain; charset=utf-8", Encoding.UTF8, 404);
            var template = File.ReadAllText(Path.Combine(env.ContentRootPath, "wwwroot", "shopfloor", "kpi", "board_template.html"), Encoding.UTF8);
            var cut = snap.Value.Data["cut"]!.GetValue<string>();
            var html = KpiLiefertreue.BuildBoard(snap.Value.Data, template, new Dictionary<string, string>
            {
                ["__SOURCE__"] = System.Net.WebUtility.HtmlEncode(snap.Value.Source),
                ["__EXPORT__"] = "../api/kpi/liefertreue/export.xlsx?cut=" + cut,
                ["__KUNDENEXPORT__"] = "../api/kpi/liefertreue/kunden.xlsx?cut=" + cut
            });
            // Warnhinweis, wenn der Vormonat nach dem Stichtag noch fehlt (Wunsch Fabio 2026-10-14)
            if (string.IsNullOrEmpty(c.Request.Query["cut"]) && sync.MissingWarning(DateTime.Now) is { } warn)
                html = html.Replace("<div class=\"wrap\">", "<div class=\"wrap\"><div style=\"background:var(--bad);color:#fff;border-radius:6px;padding:10px 14px;font-weight:600\">"
                    + System.Net.WebUtility.HtmlEncode(warn) + "</div>", StringComparison.Ordinal);
            c.Response.Headers.CacheControl = "no-store";
            return Results.Text(html, "text/html; charset=utf-8", Encoding.UTF8);
        });

        // --- Schnittstelle fuer SAP / MES / MCP: Bearer-Token statt Benutzerfreigabe
        // AllowAnonymous, weil die FallbackPolicy des Cockpits sonst jeden Aufruf ohne Windows-Login abweisen wuerde,
        // bevor das Token geprueft wird. Die Token-Pruefung im Endpunkt ist die Zugangskontrolle dieses Pfads.
        var push = app.MapGroup(ApiRoot + "/integration").DisableAntiforgery().AllowAnonymous();
        push.AddEndpointFilter(Guard);
        push.MapPost("/push", PushHandler);
        var alias = app.MapGroup(string.Empty).DisableAntiforgery().AllowAnonymous();
        alias.AddEndpointFilter(Guard);
        alias.MapPost(PushAlias, PushHandler);
        return app;
    }

    /// <summary>
    /// Nimmt die Huelle {"source","items":[{"module","day","fields"}]} an und seit 2026-10-15 auch das Format aus Fabios
    /// Paket vom 14.10.: ein einzelnes Item ohne Huelle ({"module","day","source","values"}), "values" statt "fields".
    /// </summary>
    private static async Task<IResult> PushHandler(HttpContext c, IOptionsMonitor<ShopfloorOptions> options)
    {
        if (!TokenOk(c, options.CurrentValue.ApiToken))
            return J(c, new JsonObject { ["error"] = "Token fehlt oder ungültig" }, StatusCodes.Status401Unauthorized);
        var b = await Body(c);
        var source = SfJson.Truthy(SfJson.Get(b, "source")) ? SfJson.PyStr(SfJson.Get(b, "source")) : "extern";
        var items = PushItems(b);
        var results = Store(c).ApplyPush(new ShopfloorPush { Items = items }, source);
        return J(c, new JsonObject { ["results"] = results });
    }

    internal static JsonArray PushItems(JsonObject body)
    {
        if (SfJson.Get(body, "items") is JsonArray items)
            return items;
        if (SfJson.Get(body, "module") is not null)
            return [body.DeepClone()];
        return [];
    }
}
