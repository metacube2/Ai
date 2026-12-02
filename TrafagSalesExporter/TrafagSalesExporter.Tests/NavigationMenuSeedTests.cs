using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TrafagSalesExporter.Data;
using TrafagSalesExporter.Models;
using TrafagSalesExporter.Services;

namespace TrafagSalesExporter.Tests;

public class NavigationMenuSeedTests
{
    // 2026-10-06: Weltlage liegt unter Finance Cockpit; alte Installationen mit Weltlage auf oberster Ebene werden verschoben.
    [Fact]
    public void SeedDefaults_Verschiebt_Weltlage_Unter_Finance()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        using var db = new AppDbContext(options);
        db.Database.EnsureCreated();
        db.NavigationMenuItems.Add(new NavigationMenuItem
        {
            Key = "world", ParentKey = null, TitleDe = "Weltlage", TitleEn = "World situation", Icon = "TravelExplore",
            ItemType = NavigationMenuItemTypes.Group, SortOrder = 38
        });
        db.SaveChanges();

        new DatabaseSeedService().SeedDefaults(db);

        var world = db.NavigationMenuItems.Single(x => x.Key == "world");
        Assert.Equal("finance", world.ParentKey);
        Assert.Equal(60, world.SortOrder);
        Assert.Equal("world", db.NavigationMenuItems.Single(x => x.Key == "world-radar").ParentKey);
    }

    // 2026-10-14: Operations wird von einem Link (Shopfloor) zur Gruppe mit KPI und Shopfloor.
    [Fact]
    public void SeedDefaults_Macht_Operations_Zur_Gruppe_Mit_Kpi_Und_Shopfloor()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        using var db = new AppDbContext(options);
        db.Database.EnsureCreated();
        db.NavigationMenuItems.Add(new NavigationMenuItem
        {
            Key = "operations", ParentKey = null, TitleDe = "Operations (Shopfloor)", TitleEn = "Operations (Shopfloor)", Icon = "Factory",
            ItemType = NavigationMenuItemTypes.Link, Href = "operations", Match = "All", SortOrder = 36
        });
        db.SaveChanges();

        new DatabaseSeedService().SeedDefaults(db);

        var operations = db.NavigationMenuItems.Single(x => x.Key == "operations");
        Assert.Equal(NavigationMenuItemTypes.Group, operations.ItemType);
        Assert.Equal("Operations", operations.TitleDe);
        Assert.True(string.IsNullOrEmpty(operations.Href));
        Assert.Equal("operations", db.NavigationMenuItems.Single(x => x.Key == "operations-kpi").ParentKey);
        Assert.Equal("operations-kpi", db.NavigationMenuItems.Single(x => x.Key == "operations-kpi-delivery").ParentKey);
        var shopfloor = db.NavigationMenuItems.Single(x => x.Key == "operations-shopfloor");
        Assert.Equal(("operations", "operations", "All"), (shopfloor.ParentKey, shopfloor.Href, shopfloor.Match));
    }

    // 2026-10-06: Benutzerhandbuch, Journal Import, Marktsegmente und Projekte zeigten einen grauen Kreis,
    // weil ihr Seed-Icon im Resolver fehlte.
    [Fact]
    public void SeedDefaults_JedesMenueIcon_Ist_Aufgeloest()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        using var db = new AppDbContext(options);
        db.Database.EnsureCreated();
        new DatabaseSeedService().SeedDefaults(db);

        var missing = db.NavigationMenuItems.AsEnumerable()
            .Where(x => !string.IsNullOrEmpty(x.Icon) && NavigationIconResolver.Resolve(x.Icon) == MudBlazor.Icons.Material.Filled.Circle)
            .Select(x => x.Key + ":" + x.Icon)
            .ToList();
        Assert.Empty(missing);
        Assert.Contains(db.NavigationMenuItems, x => x.Key == "user-manual" && x.ParentKey == null && x.Href == "handbuch");
    }

    // Feedback Einkauf 2026-10-22: unklare Ansichten einmalig ausblenden, ein Admin kann sie wieder einblenden.
    [Fact]
    public void SeedDefaults_Blendet_Unklare_Einkaufsansichten_Einmalig_Aus()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        using var db = new AppDbContext(options);
        db.Database.EnsureCreated();
        var seed = new DatabaseSeedService();
        seed.SeedDefaults(db);

        foreach (var key in new[] { "purchasing-coverage", "purchasing-material-dependency", "purchasing-interactive" })
            Assert.False(db.NavigationMenuItems.Single(x => x.Key == key).IsVisible);
        Assert.True(db.NavigationMenuItems.Single(x => x.Key == "purchasing-delivery-performance").IsVisible);

        db.NavigationMenuItems.Single(x => x.Key == "purchasing-interactive").IsVisible = true;
        db.SaveChanges();
        seed.SeedDefaults(db);
        Assert.True(db.NavigationMenuItems.Single(x => x.Key == "purchasing-interactive").IsVisible);
    }

    private static readonly string[] AdminChildKeys =
    [
        "admin-sessions",
        "sites",
        "transformations",
        "finance-rules",
        "settings",
        "menu-structure",
        "logs"
    ];

    [Fact]
    public void SeedDefaults_CreatesSingleRootAdminAreaWithAllAdminChildren()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        using var db = new AppDbContext(options);
        db.Database.EnsureCreated();

        new DatabaseSeedService().SeedDefaults(db);

        var adminArea = db.NavigationMenuItems.Single(x => x.Key == "finance-admin");
        Assert.Null(adminArea.ParentKey);
        Assert.Equal("Admin Bereich", adminArea.TitleDe);
        Assert.Equal(NavigationMenuItemTypes.Group, adminArea.ItemType);
        Assert.Empty(adminArea.Href);

        var children = db.NavigationMenuItems
            .Where(x => AdminChildKeys.Contains(x.Key))
            .OrderBy(x => x.SortOrder)
            .ToList();
        Assert.Equal(AdminChildKeys, children.Select(x => x.Key));
        Assert.All(children, child => Assert.Equal("finance-admin", child.ParentKey));

        var sessions = children.Single(x => x.Key == "admin-sessions");
        Assert.Equal("Aktive Logins", sessions.TitleDe);
        Assert.Equal("admin/sessions", sessions.Href);
    }

    [Fact]
    public void SeedDefaults_MigratesLegacyDefaultAdminStructure()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        using var db = new AppDbContext(options);
        db.Database.EnsureCreated();
        var seed = new DatabaseSeedService();
        seed.SeedDefaults(db);

        var adminArea = db.NavigationMenuItems.Single(x => x.Key == "finance-admin");
        adminArea.ParentKey = "finance";
        adminArea.TitleDe = "Admin";
        adminArea.TitleEn = "Admin";
        adminArea.SortOrder = 60;
        var sessions = db.NavigationMenuItems.Single(x => x.Key == "admin-sessions");
        sessions.ParentKey = null;
        sessions.TitleDe = "Admin Bereich";
        sessions.TitleEn = "Admin area";
        sessions.SortOrder = 90;
        db.SaveChanges();

        seed.SeedDefaults(db);

        Assert.Null(adminArea.ParentKey);
        Assert.Equal("Admin Bereich", adminArea.TitleDe);
        Assert.Equal(90, adminArea.SortOrder);
        Assert.Equal("finance-admin", sessions.ParentKey);
        Assert.Equal("Aktive Logins", sessions.TitleDe);
        Assert.Equal(10, sessions.SortOrder);
    }

    // 2026-11-25 (Wunsch Ingo): Reiter „Lieferantenbewertung“ heisst „Lieferantenentwicklung“; bestehende Installationen
    // bekommen den neuen Titel, Schluessel und Adresse /einkauf/lieferantenbewertung bleiben gleich.
    [Fact]
    public void SeedDefaults_Benennt_Lieferantenbewertung_In_Lieferantenentwicklung_Um()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        using var db = new AppDbContext(options);
        db.Database.EnsureCreated();
        db.NavigationMenuItems.Add(new NavigationMenuItem
        {
            Key = "purchasing-supplier-evaluation", ParentKey = "purchasing", TitleDe = "Lieferantenbewertung",
            TitleEn = "Supplier evaluation", Icon = "FactCheck", ItemType = NavigationMenuItemTypes.Link,
            Href = "einkauf/lieferantenbewertung", Match = "All", SortOrder = 52
        });
        db.SaveChanges();

        new DatabaseSeedService().SeedDefaults(db);

        var item = db.NavigationMenuItems.Single(x => x.Key == "purchasing-supplier-evaluation");
        Assert.Equal(("Lieferantenentwicklung", "Supplier development"), (item.TitleDe, item.TitleEn));
        Assert.Equal("einkauf/lieferantenbewertung", item.Href);
    }

    // 2026-12-02 (Wunsch Ingo): SoSafe Analytics wird von einem Link zur Gruppe; je Reiter der Seite ein Unterpunkt /sosafe/{reiter},
    // dazu die Uebersicht /sosafe. Ein ausgeblendeter Eintrag bleibt ausgeblendet.
    [Fact]
    public void SeedDefaults_Macht_SoSafe_Zur_Gruppe_Mit_Einem_Unterpunkt_Je_Reiter()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options;
        using var db = new AppDbContext(options);
        db.Database.EnsureCreated();
        db.NavigationMenuItems.Add(new NavigationMenuItem
        {
            Key = "network-sosafe", ParentKey = "network", TitleDe = "SoSafe Analytics", TitleEn = "SoSafe Analytics", Icon = "Phishing",
            ItemType = NavigationMenuItemTypes.Link, Href = "sosafe", Match = "Prefix", SortOrder = 55, IsVisible = false
        });
        db.SaveChanges();
        var seed = new DatabaseSeedService();

        seed.SeedDefaults(db);
        seed.SeedDefaults(db);

        var gruppe = db.NavigationMenuItems.Single(x => x.Key == "network-sosafe");
        Assert.Equal(NavigationMenuItemTypes.Group, gruppe.ItemType);
        Assert.True(string.IsNullOrEmpty(gruppe.Href));
        Assert.False(gruppe.IsVisible);
        var unterpunkte = db.NavigationMenuItems.Where(x => x.ParentKey == "network-sosafe").OrderBy(x => x.SortOrder).ToList();
        Assert.Equal(new[] { "sosafe" }.Concat(TrafagSalesExporter.Modules.SoSafe.SoSafeSeite.Reiter.Select(r => "sosafe/" + r)),
            unterpunkte.Select(x => x.Href));
        Assert.All(unterpunkte, x => Assert.Equal("All", x.Match));
    }
}
