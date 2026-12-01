using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Server.IISIntegration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MudBlazor.Services;
using TrafagSalesExporter.Data;
using TrafagSalesExporter.Models;
using TrafagSalesExporter.Security;
using TrafagSalesExporter.Services;
using TrafagSalesExporter.Services.DataSources;
using TrafagSalesExporter.Services.Shopfloor;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();
builder.Logging.AddFilter("Microsoft.EntityFrameworkCore.Database.Command", LogLevel.Warning);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddHttpContextAccessor();

var securitySettings = builder.Configuration.GetSection(SecurityOptions.SectionName).Get<SecurityOptions>() ?? new SecurityOptions();
var useDevelopmentAuthentication = builder.Environment.IsDevelopment() && securitySettings.DevelopmentBypass;

if (useDevelopmentAuthentication)
{
    builder.Services
        .AddAuthentication(DevelopmentAuthenticationHandler.SchemeName)
        .AddScheme<AuthenticationSchemeOptions, DevelopmentAuthenticationHandler>(
            DevelopmentAuthenticationHandler.SchemeName,
            options => { });
}
else
{
    builder.Services.AddAuthentication(IISDefaults.AuthenticationScheme);
}

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = SecurityPolicyFactory.BuildAccessPolicy(securitySettings, useDevelopmentAuthentication);
    options.AddPolicy(SecurityPolicies.AdminOnly, SecurityPolicyFactory.BuildAdminPolicy(securitySettings, useDevelopmentAuthentication));
});

// Operations (Shopfloor) 2026-10-07: PPA-Shopfloor im Cockpit, Zugriff ueber Shopfloor:AllowedUsers, docs/SHOPFLOOR_2026-10-07.md.
builder.Services.AddShopfloor(builder.Configuration);
// Handbestellwesen 2026-10-22: Plugin-Modul, Schalter Handbestellwesen:Enabled, docs/HANDBESTELLWESEN_KONZEPT_2026-10-22.md.
TrafagSalesExporter.Modules.Handbestellwesen.HbRegistration.AddHandbestellwesen(builder.Services, builder.Configuration);
// SoSafe Analytics 2026-12-01: Phishing-Simulation, eigene DB sosafe/, Schalter SoSafe:Enabled, docs/SOSAFE_ANALYTICS_2026-12-01.md.
TrafagSalesExporter.Modules.SoSafe.SoSafeRegistration.AddSoSafe(builder.Services, builder.Configuration);
// Lieferantenbewertung 2026-11-19: Eingabeteil Paket 2, eigene DB lbdaten/, Schalter Lieferantenbewertung:Enabled.
TrafagSalesExporter.Modules.Lieferantenbewertung.LbRegistration.AddLieferantenbewertung(builder.Services, builder.Configuration);

builder.Services.AddMudServices();
builder.Services.AddHttpClient(nameof(ExchangeRateImportService));
builder.Services.Configure<HrKpiDataSourceOptions>(builder.Configuration.GetSection(HrKpiDataSourceOptions.SectionName));
// Logistik live: Notschalter LogisticsLive:Enabled, docs/LOGISTIK_LIVE_2026-10-01.md.
builder.Services.Configure<LogisticsLiveOptions>(builder.Configuration.GetSection(LogisticsLiveOptions.SectionName));
builder.Services.Configure<HrKpiAccessOptions>(builder.Configuration.GetSection(HrKpiAccessOptions.SectionName));
builder.Services.Configure<FinanceCockpitAccessOptions>(builder.Configuration.GetSection(FinanceCockpitAccessOptions.SectionName));
builder.Services.Configure<AdminAccessOptions>(builder.Configuration.GetSection(AdminAccessOptions.SectionName));
builder.Services.Configure<LandingPageOptions>(builder.Configuration.GetSection(LandingPageOptions.SectionName));
builder.Services.Configure<PauseGameOptions>(builder.Configuration.GetSection(PauseGameOptions.SectionName));

builder.Services.AddDbContextFactory<AppDbContext>(options =>
    options.UseSqlite("Data Source=trafag_exporter.db;Default Timeout=60")
        // Groesserer Seitencache und Memory-Mapping je Verbindung, siehe SqlitePerformanceInterceptor.
        .AddInterceptors(new SqlitePerformanceInterceptor()));

// Stateless Infrastruktur- und Connector-Services: Singleton.
builder.Services.AddSingleton<IHanaQueryService, HanaQueryService>();
builder.Services.AddSingleton<IExcelExportService, ExcelExportService>();
builder.Services.AddSingleton<ISharePointUploadService, SharePointUploadService>();
builder.Services.AddSingleton<ISapGatewayService, SapGatewayService>();
builder.Services.AddSingleton<IMappedSalesRecordComposer, MappedSalesRecordComposer>();
builder.Services.AddSingleton<ISapCompositionService, SapCompositionService>();
builder.Services.AddSingleton<ITransformationStrategy, CopyTransformationStrategy>();
builder.Services.AddSingleton<ITransformationStrategy, UppercaseTransformationStrategy>();
builder.Services.AddSingleton<ITransformationStrategy, LowercaseTransformationStrategy>();
builder.Services.AddSingleton<ITransformationStrategy, PrefixTransformationStrategy>();
builder.Services.AddSingleton<ITransformationStrategy, SuffixTransformationStrategy>();
builder.Services.AddSingleton<ITransformationStrategy, ReplaceTransformationStrategy>();
builder.Services.AddSingleton<ITransformationStrategy, ConstantTransformationStrategy>();
builder.Services.AddSingleton<ITransformationStrategy, NormalizeCurrencyCodeTransformationStrategy>();
builder.Services.AddSingleton<ITransformationStrategy, NormalizeCountryCodeTransformationStrategy>();
builder.Services.AddSingleton<ICurrencyExchangeRateService, CurrencyExchangeRateService>();
builder.Services.AddSingleton<IExchangeRateImportService, ExchangeRateImportService>();
builder.Services.AddSingleton<IRecordTransformationStrategy, FirstNonEmptyRecordTransformationStrategy>();
builder.Services.AddSingleton<IRecordTransformationStrategy, ConvertCurrencyRecordTransformationStrategy>();
builder.Services.AddSingleton<ITransformationCatalog, TransformationCatalog>();
builder.Services.AddSingleton<IRecordTransformationService, RecordTransformationService>();
builder.Services.AddSingleton<IAppEventLogService, AppEventLogService>();
builder.Services.AddSingleton<IManagementCockpitService, ManagementCockpitService>();
builder.Services.AddSingleton<IHrKpiService, HrKpiService>();
builder.Services.AddSingleton<IManualExcelImportService, ManualExcelImportService>();
builder.Services.AddSingleton<IExportAuditCsvService, ExportAuditCsvService>();
builder.Services.AddSingleton<IConsolidatedExportService, ConsolidatedExportService>();
builder.Services.AddSingleton<IExportLogService, ExportLogService>();
builder.Services.AddSingleton<ICentralSalesRecordService, CentralSalesRecordService>();
builder.Services.AddSingleton<ICentralSalesDataProvider, CentralSalesDataProvider>();
builder.Services.AddSingleton<IConfigTransferService, ConfigTransferService>();
builder.Services.AddSingleton<IFinanceReconciliationService, FinanceReconciliationService>();
builder.Services.AddSingleton<IFinancialJournalReader, HanaFinancialJournalReader>();
builder.Services.AddSingleton<ISapGatewayFinancialJournalReader, SapGatewayFinancialJournalReader>();
builder.Services.AddSingleton<ISapGatewayStandardCostReader, SapGatewayStandardCostReader>();
builder.Services.AddSingleton<ISapGatewayPlantMaterialReader, SapGatewayPlantMaterialReader>();
// Singleton, weil der Reader den zuletzt gelesenen Lagerwert im Speicher haelt: ein frischer
// Read kostet ueber 100 MB und darf nicht an einem Seitenaufruf haengen.
builder.Services.AddSingleton<ISapGatewayStockValueReader, SapGatewayStockValueReader>();
builder.Services.AddSingleton<IFinancialJournalRefreshService, FinancialJournalRefreshService>();
builder.Services.AddSingleton<IDatabaseSchemaMaintenanceService, DatabaseSchemaMaintenanceService>();
builder.Services.AddSingleton<IDatabaseSeedService, DatabaseSeedService>();
builder.Services.AddSingleton<IDatabaseInitializationService, DatabaseInitializationService>();
// UI language belongs to one Blazor circuit/user. A singleton leaked language
// changes into every active session and made language switching unpredictable.
builder.Services.AddScoped<IUiTextService, UiTextService>();
// Sammelstelle fuer die Statusampel in der Kopfleiste. BEWUSST Scoped, nicht Singleton:
// Meldungen entstehen aus den Aktionen EINES Benutzers, ein Singleton wuerde die Meldungen
// aller Sitzungen vermischen und fremde Vorgaenge sichtbar machen.
builder.Services.AddScoped<IAppNotificationCenter, AppNotificationCenter>();
builder.Services.AddSingleton<IAccessSessionTracker, AccessSessionTracker>();
builder.Services.AddSingleton<ILandingPageSettingsService, LandingPageSettingsService>();
builder.Services.AddSingleton<IPauseGameSettingsService, PauseGameSettingsService>();
builder.Services.AddSingleton<INavigationMenuService, NavigationMenuService>();

// Datenquellen-Adapter (Strategy per ConnectionKind).
builder.Services.AddSingleton<IDataSourceAdapter, HanaDataSourceAdapter>();
builder.Services.AddSingleton<IDataSourceAdapter, SapGatewayDataSourceAdapter>();
builder.Services.AddSingleton<IDataSourceAdapter, ManualExcelDataSourceAdapter>();
builder.Services.AddSingleton<IDataSourceAdapterResolver, DataSourceAdapterResolver>();
builder.Services.AddSingleton<ISiteExportService, SiteExportService>();

// Orchestrator mit gemeinsamem Status ueber alle Circuits.
builder.Services.AddSingleton<ExportOrchestrationService>();
builder.Services.AddSingleton<TimerBackgroundService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<TimerBackgroundService>());

// Lesende Server-Analyse: laeuft nur, wenn im Ordner _analysis eine Triggerdatei liegt.
// Notwendig, weil einzelne Standortsysteme (Indiens HANA) nur der Server erreicht und dort
// weder Remoteausfuehrung noch RDP zur Verfuegung steht.
builder.Services.AddHostedService<ServerAnalysisBackgroundService>();
// Wochensicherung der Datenbank in der App (seit 2026-11-24): Samstag 03:00 bis 05:00, nie waehrend eines Einkauf-Laufs, vier
// eigene Sicherungen neben der Datenbank; Knopf unter Admin > Aktive Logins. docs/rag/DEPLOYMENT.md.
builder.Services.Configure<DatabaseBackupOptions>(builder.Configuration.GetSection(DatabaseBackupOptions.SectionName));
builder.Services.AddSingleton<DatabaseBackupManager>();
builder.Services.AddHostedService<DatabaseBackupService>();
// Holt die SAP-HR-Felder taeglich ueber OData (HrKpiSet) statt aus dem Handexport, docs/HR_KPI.md 8.6.
builder.Services.AddHostedService<HrKpiSapRefreshService>();
// Rexx Hub (vorbereitet 2026-11-10): holt #775/#777 taeglich per API statt Handexport, nur mit HrKpi:RexxHub:Enabled;
// Zugang aus Quellsystem REXXHUB (Admin > Settings), Testabruf ohne Schreiben unter /admin/rexxhub/test. docs/HR_KPI.md 8.17.
builder.Services.AddRexxHub(builder.Configuration);

// Einkauf-Laeufe laufen an der Anwendung, nicht am Blazor-Circuit des Anwenders. Derselbe
// Singleton raeumt beim Start liegengebliebene `Running`-Eintraege auf. Begruendung in
// PurchasingRefreshRunner.
builder.Services.AddSingleton<PurchasingRefreshRunner>();
builder.Services.AddSingleton<IPurchasingRefreshRunner>(sp => sp.GetRequiredService<PurchasingRefreshRunner>());
builder.Services.AddHostedService(sp => sp.GetRequiredService<PurchasingRefreshRunner>());
// Die Einkaufsauswertung fuehrt rund 30-40 Vollcache-Aggregationen aus. Identische Filter
// werden deshalb fuer alle Circuits geteilt; erfolgreiche Full-/Delta-Laeufe invalidieren.
builder.Services.AddSingleton<PurchasingDashboardSnapshotCache>();
// Ein gemeinsamer SAP-Abruf fuer alle Betrachter der Seite Logistik live, nur solange sie offen ist.
builder.Services.AddSingleton<LogisticsLiveService>();
// Verwendung & Risiko: rechnet aus MaterialParentCache und Einkaufscache, gemerkt bis neue Daten kommen.
builder.Services.AddSingleton<BomInheritanceService>();
// Reiter Netzwerk (2026-10-02): feste Zielliste, Pruefung alle 5 Min. nur in Produktion,
// Notschalter NetworkProbe:Enabled, AD-Auswertung nur mit NetworkProbe:AdEnabled.
builder.Services.Configure<NetworkProbeOptions>(builder.Configuration.GetSection(NetworkProbeOptions.SectionName));
builder.Services.AddSingleton<NetworkStore>();
builder.Services.AddSingleton<NetworkTargetCatalog>();
builder.Services.AddSingleton<NetworkAnalysisService>();
builder.Services.AddSingleton<AdComputerService>();
// AD-Infrastruktur, Gruppenrichtlinien, DNS-Zonen und Tagesschnappschuss (2026-10-02), nur mit AdEnabled.
builder.Services.AddSingleton<AdInfrastructureService>();
builder.Services.AddSingleton<AdGpoService>();
builder.Services.AddSingleton<AdDnsZoneService>();
builder.Services.AddSingleton<AdSnapshotService>();
// Reiter Verkauf (2026-10-02): Verkaufszeilen nach Finance-Regeln, in CHF, gemerkt bis neuer Quellstand.
builder.Services.AddSingleton<SalesDataService>();
// Verkauf Monthly Review (2026-11-05): Q-Faelle aus SAP, Schalter MonthlyReview:QmEnabled, docs/monthly_review/MONTHLY_REVIEW_2026-11-04.md.
builder.Services.AddMonthlyReview(builder.Configuration);
// Reiter Weltlage (2026-10-05): externe Quellen ohne Anmeldung, nur in Produktion, docs/WELTLAGE_2026-10-05.md.
builder.Services.AddHttpClient("Weltlage");
builder.Services.AddSingleton<WorldDataService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<WorldDataService>());
builder.Services.AddSingleton<WorldImpactService>();
// Logistik live, Kapazitaet je Bereich und Tag (2026-10-05), docs/LOGISTIK_LIVE_2026-10-01.md.
builder.Services.AddSingleton<LogisticsCapacityStore>();
// Logistik live, Namen nur nach Anmeldung (HR-Freigabe laut Ingo 2026-10-05), Passwort-Hash in LogisticsPeopleAccess.
builder.Services.Configure<LogisticsPeopleAccessOptions>(builder.Configuration.GetSection(LogisticsPeopleAccessOptions.SectionName));
builder.Services.AddScoped<LogisticsPeopleAccessService>();
// Einkauf Interaktiv (2026-10-05): Bestellungen in Verkaufszeilen-Form fuer die neun Ansichten, 30 Minuten gemerkt.
builder.Services.AddSingleton<PurchasingInteractiveService>();
builder.Services.AddHostedService<NetworkProbeService>();
builder.Services.AddScoped<Microsoft.AspNetCore.Components.Server.Circuits.CircuitHandler, ClientConnectionTracker>();

// UI-/Page-Services: Scoped = pro Blazor-Circuit.
builder.Services.AddScoped<ISettingsPageService, SettingsPageService>();
builder.Services.AddScoped<IStandortePageService, StandortePageService>();
builder.Services.AddScoped<IStandorteSapEditorService, StandorteSapEditorService>();
builder.Services.AddScoped<IManagementCockpitPageService, ManagementCockpitPageService>();
builder.Services.AddScoped<IDashboardPageService, DashboardPageService>();
builder.Services.AddScoped<ILogsPageService, LogsPageService>();
builder.Services.AddScoped<ITransformationsPageService, TransformationsPageService>();
builder.Services.AddScoped<IFinanceRulesPageService, FinanceRulesPageService>();
builder.Services.AddScoped<IMarketSegmentPageService, MarketSegmentPageService>();
builder.Services.AddScoped<IMaterialMappingSuggestionService, MaterialMappingSuggestionService>();
builder.Services.AddScoped<MarketSegmentPatternService>();
builder.Services.AddScoped<IMarketSegmentExportService, MarketSegmentExportService>();
builder.Services.AddScoped<IMarketSurveyPageService, MarketSurveyPageService>();
builder.Services.AddScoped<IPurchasingDataSourcePageService, PurchasingDataSourcePageService>();
builder.Services.AddScoped<IPurchasingDashboardService, PurchasingDashboardService>();
builder.Services.AddScoped<IPurchasingProductGroupSapReader, PurchasingProductGroupSapReader>();
builder.Services.AddScoped<IPurchasingDataRefreshService, PurchasingDataRefreshService>();
// Gespeicherter Lagerwert: ueberlebt Neustarts, damit die KPI-Kachel nicht jeden Morgen leer ist.
builder.Services.AddScoped<IPurchasingStockValueStore, PurchasingStockValueStore>();
builder.Services.AddScoped<IMaterialUsageDataRefreshService, MaterialUsageDataRefreshService>();
builder.Services.AddScoped<ISupplyChainAnalysisService, SupplyChainAnalysisService>();
builder.Services.AddScoped<IHrKpiAccessService, HrKpiAccessService>();
builder.Services.AddScoped<IFinanceCockpitAccessService, FinanceCockpitAccessService>();
builder.Services.AddScoped<IAdminAccessService, AdminAccessService>();
builder.Services.AddSingleton<TrafagSalesExporter.Services.Projects.PmNotifier>();
builder.Services.AddScoped<TrafagSalesExporter.Services.Projects.IPmService, TrafagSalesExporter.Services.Projects.PmService>();
builder.Services.AddSingleton<TrafagSalesExporter.Services.Forum.ForumNotifier>();
builder.Services.AddSingleton<TrafagSalesExporter.Services.Forum.ForumUserDirectory>();
builder.Services.AddScoped<TrafagSalesExporter.Services.Forum.IForumService, TrafagSalesExporter.Services.Forum.ForumService>();

var app = builder.Build();
var pathBase = app.Configuration["ASPNETCORE_PATHBASE"];
if (!string.IsNullOrWhiteSpace(pathBase))
{
    app.UsePathBase(pathBase.Trim());
}

using (var scope = app.Services.CreateScope())
{
    var databaseInitialization = scope.ServiceProvider.GetRequiredService<IDatabaseInitializationService>();
    await databaseInitialization.InitializeAsync();
}

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseShopfloorAccess();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapPost("/access/finance", async (HttpContext httpContext, IOptions<FinanceCockpitAccessOptions> options) =>
{
    var form = await httpContext.Request.ReadFormAsync();
    var settings = options.Value;
    var username = form["username"].ToString();
    var password = form["password"].ToString();
    if (MatchesAccess(settings.Enabled, settings.Username, settings.PasswordHash, settings.Password, username, password))
        AccessUnlockCookie.SetUnlocked(httpContext, AccessUnlockCookie.FinanceCookieName, settings.PasswordHash);

    return Results.Redirect(ResolveReturnUrl(httpContext, form["returnUrl"].ToString()));
}).DisableAntiforgery();

app.MapPost("/access/admin", async (HttpContext httpContext, IOptions<AdminAccessOptions> options) =>
{
    var form = await httpContext.Request.ReadFormAsync();
    var settings = options.Value;
    var username = form["username"].ToString();
    var password = form["password"].ToString();
    if (MatchesAccess(settings.Enabled, settings.Username, settings.PasswordHash, settings.Password, username, password))
        AccessUnlockCookie.SetUnlocked(httpContext, AccessUnlockCookie.AdminCookieName, settings.PasswordHash);

    return Results.Redirect(ResolveReturnUrl(httpContext, form["returnUrl"].ToString()));
}).DisableAntiforgery();

app.MapPost("/access/hr", async (HttpContext httpContext, IOptions<HrKpiAccessOptions> options) =>
{
    var form = await httpContext.Request.ReadFormAsync();
    var settings = options.Value;
    var username = form["username"].ToString();
    var password = form["password"].ToString();
    if (TryGetHrAccessPasswordHash(settings, username, password, out var passwordHash, out var matchedUserKind))
    {
        AccessUnlockCookie.SetUnlocked(httpContext, AccessUnlockCookie.HrCookieName, passwordHash);
        app.Logger.LogInformation(
            "HR KPI access unlocked via {UserKind}. Username={Username}",
            matchedUserKind,
            username.Trim());
    }
    else
    {
        app.Logger.LogWarning(
            "HR KPI access rejected. Username={Username}, Enabled={Enabled}, PrimaryConfigured={PrimaryConfigured}, AdminUsers={AdminUserCount}",
            username.Trim(),
            settings.Enabled,
            !string.IsNullOrWhiteSpace(settings.Username) &&
                (!string.IsNullOrWhiteSpace(settings.PasswordHash) || !string.IsNullOrEmpty(settings.Password)),
            settings.AdminUsers.Count);
    }

    return Results.Redirect(ResolveReturnUrl(httpContext, form["returnUrl"].ToString()));
}).DisableAntiforgery();

app.MapShopfloor();
app.MapRexxHubTest();

app.MapRazorComponents<TrafagSalesExporter.Components.App>()
    .AddInteractiveServerRenderMode();

app.Run();

static bool MatchesAccess(bool enabled, string configuredUsername, string configuredHash, string configuredPassword, string username, string password)
{
    if (!enabled)
        return true;

    if (string.IsNullOrWhiteSpace(username) ||
        string.IsNullOrEmpty(password) ||
        !string.Equals(username.Trim(), configuredUsername.Trim(), StringComparison.Ordinal))
    {
        return false;
    }

    return !string.IsNullOrWhiteSpace(configuredHash)
        ? string.Equals(AccessPasswordSettingsWriter.HashPassword(password), configuredHash.Trim(), StringComparison.Ordinal)
        : string.Equals(password, configuredPassword, StringComparison.Ordinal);
}

static bool TryGetHrAccessPasswordHash(
    HrKpiAccessOptions settings,
    string username,
    string password,
    out string passwordHash,
    out string matchedUserKind)
{
    passwordHash = string.Empty;
    matchedUserKind = string.Empty;

    if (!settings.Enabled)
    {
        matchedUserKind = "DisabledByConfiguration";
        return true;
    }

    if (MatchesAccess(settings.Enabled, settings.Username, settings.PasswordHash, settings.Password, username, password))
    {
        passwordHash = settings.PasswordHash;
        matchedUserKind = "Primary";
        return !string.IsNullOrWhiteSpace(passwordHash);
    }

    foreach (var user in settings.AdminUsers)
    {
        if (MatchesAccess(settings.Enabled, user.Username, user.PasswordHash, user.Password, username, password))
        {
            passwordHash = user.PasswordHash;
            matchedUserKind = "AdminUser";
            return !string.IsNullOrWhiteSpace(passwordHash);
        }
    }

    return false;
}

static string ResolveReturnUrl(HttpContext httpContext, string returnUrl)
{
    if (Uri.TryCreate(returnUrl, UriKind.Absolute, out var absolute) &&
        string.Equals(absolute.Host, httpContext.Request.Host.Host, StringComparison.OrdinalIgnoreCase))
    {
        return absolute.PathAndQuery;
    }

    if (Uri.TryCreate(returnUrl, UriKind.Relative, out _))
        return returnUrl;

    return $"{httpContext.Request.PathBase}/";
}
