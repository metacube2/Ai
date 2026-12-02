using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TrafagSalesExporter.Services;
using TrafagSalesExporter.Services.Mail;

namespace TrafagSalesExporter.Modules.SoSafe;

/// <summary>Plugin-Einstieg wie Handbestellwesen: eine Zeile in Program.cs, Schalter <c>SoSafe:Enabled</c>.</summary>
public static class SoSafeRegistration
{
    public static IServiceCollection AddSoSafe(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<SoSafeOptions>(configuration.GetSection(SoSafeOptions.SectionName));
        // Graph-Werte (Mandant, Anwendung, Zertifikat) stehen einmal im gemeinsamen Abschnitt GraphMail (2026-12-01)
        services.PostConfigure<SoSafeOptions>(o => configuration.GetSection(GraphMailOptions.SectionName).Bind(o.Mail.Graph));
        services.AddDbContextFactory<SoSafeDbContext>((sp, o) =>
            o.UseSqlite(VerbindungFuer(DatenbankPfad(sp.GetRequiredService<IHostEnvironment>(), sp.GetRequiredService<IOptionsMonitor<SoSafeOptions>>().CurrentValue))));
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<ISoSafeAd, SoSafeAd>();
        services.AddSingleton<SoSafeService>();
        services.AddScoped<SoSafeAccessService>();
        services.AddHostedService<SoSafeStartUndSicherung>();
        return services;
    }

    public static string DatenbankPfad(IHostEnvironment env, SoSafeOptions o)
    {
        var pfad = string.IsNullOrWhiteSpace(o.DatabasePath) ? Path.Combine("sosafe", "sosafe.db") : o.DatabasePath;
        return Path.IsPathRooted(pfad) ? pfad : Path.Combine(env.ContentRootPath, pfad);
    }

    public static string VerbindungFuer(string pfad)
        => new SqliteConnectionStringBuilder { DataSource = pfad, DefaultTimeout = 15 }.ToString();
}

/// <summary>Freischaltung der Seite je Browser-Verbindung (Circuit), Passwort als SHA-256-Hash wie HR KPI und Logistik.</summary>
public sealed class SoSafeAccessService(IOptionsMonitor<SoSafeOptions> options)
{
    public bool IsConfigured => !string.IsNullOrWhiteSpace(options.CurrentValue.LoginPasswordHash);
    public string Username => options.CurrentValue.LoginUsername;
    public bool IsUnlocked { get; private set; }

    public bool TryUnlock(string username, string password)
    {
        var o = options.CurrentValue;
        IsUnlocked = IsConfigured
            && string.Equals((username ?? "").Trim(), o.LoginUsername.Trim(), StringComparison.OrdinalIgnoreCase)
            && System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
                System.Text.Encoding.UTF8.GetBytes(AccessPasswordSettingsWriter.HashPassword(password ?? "")),
                System.Text.Encoding.UTF8.GetBytes(o.LoginPasswordHash.Trim().ToUpperInvariant()));
        return IsUnlocked;
    }

    public void Lock() => IsUnlocked = false;
}

/// <summary>Legt die Datenbank beim Start an (WAL) und sichert sie alle sechs Stunden einmal taeglich wie das Handbestellwesen.</summary>
internal sealed class SoSafeStartUndSicherung(
    IDbContextFactory<SoSafeDbContext> dbFactory,
    IOptionsMonitor<SoSafeOptions> options,
    IHostEnvironment env,
    ILogger<SoSafeStartUndSicherung> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.CurrentValue.Enabled)
            return;
        try
        {
            var pfad = SoSafeRegistration.DatenbankPfad(env, options.CurrentValue);
            Directory.CreateDirectory(Path.GetDirectoryName(pfad)!);
            await using (var db = await dbFactory.CreateDbContextAsync(stoppingToken))
            {
                await db.Database.EnsureCreatedAsync(stoppingToken);
                // Outbox (02.12.2026) auch in einer schon bestehenden Datenbank anlegen
                await db.Database.ExecuteSqlRawAsync(SoSafeOutbox.CreateSql, stoppingToken);
                // Spalte Angepasst (02.12.2026) in einer Outbox von vorher nachziehen; gibt es sie schon, meldet SQLite „duplicate column“
                try { await db.Database.ExecuteSqlRawAsync(SoSafeOutbox.AngepasstSql, stoppingToken); }
                catch (Microsoft.Data.Sqlite.SqliteException ex) when (ex.Message.Contains("duplicate column", StringComparison.OrdinalIgnoreCase)) { }
                await db.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;", stoppingToken);
            }
            logger.LogInformation("SoSafe: Datenbank bereit unter {Pfad}", pfad);
            while (!stoppingToken.IsCancellationRequested)
            {
                Sichere(pfad);
                await Task.Delay(TimeSpan.FromHours(6), stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "SoSafe: Start oder Sicherung fehlgeschlagen");
        }
    }

    private void Sichere(string pfad)
    {
        var ordner = Path.Combine(Path.GetDirectoryName(pfad)!, "backup");
        Directory.CreateDirectory(ordner);
        var ziel = Path.Combine(ordner, $"sosafe_{DateTime.Now:yyyyMMdd}.db");
        if (!File.Exists(ziel))
        {
            using var quelle = new SqliteConnection(SoSafeRegistration.VerbindungFuer(pfad));
            using var kopie = new SqliteConnection(SoSafeRegistration.VerbindungFuer(ziel));
            quelle.Open();
            kopie.Open();
            quelle.BackupDatabase(kopie);
            logger.LogInformation("SoSafe: Sicherung {Ziel}", ziel);
        }
        var grenze = DateTime.Now.AddDays(-Math.Max(1, options.CurrentValue.BackupKeepDays));
        foreach (var alt in Directory.GetFiles(ordner, "sosafe_*.db").Where(f => File.GetLastWriteTime(f) < grenze))
            File.Delete(alt);
    }
}
