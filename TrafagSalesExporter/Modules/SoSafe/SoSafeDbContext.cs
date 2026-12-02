using Microsoft.EntityFrameworkCore;

namespace TrafagSalesExporter.Modules.SoSafe;

/// <summary>Eigene SQLite-Datenbank (sosafe\sosafe.db), getrennt von trafag_exporter.db, wie Handbestellwesen.</summary>
public sealed class SoSafeDbContext(DbContextOptions<SoSafeDbContext> options) : DbContext(options)
{
    public DbSet<SsZustellung> Zustellungen => Set<SsZustellung>();
    public DbSet<SsImport> Importe => Set<SsImport>();
    public DbSet<SsPerson> Personen => Set<SsPerson>();
    public DbSet<SsGruppenregel> Gruppenregeln => Set<SsGruppenregel>();
    public DbSet<SsMailProtokoll> MailProtokoll => Set<SsMailProtokoll>();
    public DbSet<SsOutbox> Outbox => Set<SsOutbox>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<SsZustellung>(e =>
        {
            e.ToTable("Zustellung");
            e.HasIndex(x => new { x.KampagnenId, x.TemplateId, x.Mail, x.Gesendet }).IsUnique();
            e.HasIndex(x => x.Geklickt);
            e.Ignore(x => x.Name);
        });
        b.Entity<SsImport>(e => e.ToTable("Import"));
        b.Entity<SsPerson>(e => { e.ToTable("Person"); e.HasKey(x => x.Mail); });
        b.Entity<SsGruppenregel>(e => { e.ToTable("Gruppenregel"); e.HasKey(x => x.Nutzergruppe); });
        b.Entity<SsMailProtokoll>(e =>
        {
            e.ToTable("MailProtokoll");
            e.HasIndex(x => new { x.Zeitraum, x.VorgesetzterMail });
        });
        b.Entity<SsOutbox>(e =>
        {
            e.ToTable("Outbox");
            e.HasIndex(x => new { x.Zeitraum, x.An });
        });
    }
}
