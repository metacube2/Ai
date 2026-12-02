using Microsoft.EntityFrameworkCore;
using TrafagSalesExporter.Data;
using TrafagSalesExporter.Models;
using TrafagSalesExporter.Security;

namespace TrafagSalesExporter.Services;

public class DatabaseSeedService : IDatabaseSeedService
{
    private const string SpainSharePointFolder = "https://trafagag.sharepoint.com/sites/WorldwideBIPlatform/Import/Finance/Spanien";
    private const string FinanceImportRootFolder = "/Import/Finance";

    public void SeedDefaults(AppDbContext db)
    {
        SeedIfEmpty(db);
        EnsureFinanceCentralSharePointFolder(db);
        EnsureRecommendedTransformationRules(db);
        EnsureSourceSystemDefinitions(db);
        EnsureIndiaSageHanaConfiguration(db);
        EnsureCentralHanaServerRecords(db);
        EnsureSpainManualExcelSite(db);
        EnsureGermanyManualExcelSite(db);
        EnsureUkManualExcelFolder(db);
        EnsureSapODataDachSite(db);
        EnsurePurchasingSapSite(db);
        EnsureFinanceReferenceDefaults(db);
        EnsureBudgetExchangeRateDefaults(db);
        EnsureFinanceIntercompanyRuleDefaults(db);
        EnsureFinanceRuleDefaults(db);
        EnsureNavigationMenuDefaults(db);
    }

    private static void SeedIfEmpty(AppDbContext db)
    {
        if (db.Sites.Any() || db.HanaServers.Any() || db.SharePointConfigs.Any() || db.ExportSettings.Any())
            return;

        var serverBi1 = new HanaServer { SourceSystem = "BI1", Name = "BI1", Host = "travtrp0", Port = 30015, Username = "", Password = "" };
        var serverSage = new HanaServer { SourceSystem = "SAGE", Name = "SAGE", Host = "20.197.20.60", Port = 30015, Username = "", Password = "" };
        db.HanaServers.AddRange(serverBi1, serverSage);
        db.SaveChanges();

        db.Sites.AddRange(
            new Site { HanaServerId = serverBi1.Id, Schema = "fr01_p", TSC = "TRFR", Land = "Frankreich", SourceSystem = "BI1", IsActive = true },
            new Site { HanaServerId = serverBi1.Id, Schema = "it01_p", TSC = "TRIT", Land = "Italien", SourceSystem = "BI1", IsActive = true },
            new Site { HanaServerId = serverBi1.Id, Schema = "us01_p", TSC = "TRUS", Land = "USA", SourceSystem = "BI1", IsActive = true },
            new Site { HanaServerId = serverSage.Id, Schema = "TRAFAG_LIVE", TSC = "TRIN", Land = "Indien", SourceSystem = "SAGE", IsActive = true }
        );

        db.SharePointConfigs.Add(new SharePointConfig
        {
            SiteUrl = "https://trafagag.sharepoint.com/sites/WorldwideBIPlatform",
            ExportFolder = "/Shared Documents/Exports/",
            CentralExportFolder = FinanceImportRootFolder,
            TenantId = "",
            ClientId = "",
            ClientSecret = ""
        });

        db.ExportSettings.Add(new ExportSettings
        {
            DateFilter = "2025-01-01",
            TimerHour = 3,
            TimerMinute = 0,
            TimerEnabled = true,
            DebugLoggingEnabled = false,
            LocalSiteExportFolder = "",
            LocalConsolidatedExportFolder = "",
            ExchangeRateDateField = ExchangeRateDateFields.PostingDate,
            SupplierFallbackMode = SupplierFallbackModes.ChPlantMaster,
            InternalSupplierCostSourceMode = InternalSupplierCostSourceModes.DeliveringEntityCosts
        });

        db.SaveChanges();
    }

    private static void EnsureFinanceCentralSharePointFolder(AppDbContext db)
    {
        var config = db.SharePointConfigs.OrderBy(x => x.Id).FirstOrDefault();
        if (config is null || !string.IsNullOrWhiteSpace(config.CentralExportFolder))
            return;

        config.CentralExportFolder = FinanceImportRootFolder;
        db.SaveChanges();
    }

    private static void EnsureRecommendedTransformationRules(AppDbContext db)
    {
        var recommendedRules = new[]
        {
            new FieldTransformationRule
            {
                SourceSystem = "MANUAL_EXCEL",
                SourceField = nameof(SalesRecord.SalesCurrency),
                TargetField = nameof(SalesRecord.SalesCurrency),
                TransformationType = "Replace",
                RuleScope = "Value",
                Argument = "$=>USD",
                SortOrder = 100,
                IsActive = true
            },
            new FieldTransformationRule
            {
                SourceSystem = "MANUAL_EXCEL",
                SourceField = nameof(SalesRecord.StandardCostCurrency),
                TargetField = nameof(SalesRecord.StandardCostCurrency),
                TransformationType = "Replace",
                RuleScope = "Value",
                Argument = "$=>USD",
                SortOrder = 110,
                IsActive = true
            },
            // Andreas' Issue-Log 2026-07-28: „Customer Country code is not standardized".
            // Spanien liefert spanische Klartextnamen (ESPANA/BRASIL/PERU/ALEMANIA/...),
            // alle anderen Gesellschaften ISO-2-Codes. Die Strategie mappt die bekannten
            // Namen und laesst unbekannte Werte unveraendert stehen, damit Luecken sichtbar
            // bleiben. Betrifft MANUAL_EXCEL (dort haengt Spanien) und ist fuer die anderen
            // MANUAL_EXCEL-Laender wirkungslos, weil dort bereits Codes ankommen.
            // Befund/Zahlen: docs/FINANCE_ISSUE_LOG_ANDREAS_2026-07-28.md
            new FieldTransformationRule
            {
                SourceSystem = "MANUAL_EXCEL",
                SourceField = nameof(SalesRecord.CustomerCountry),
                TargetField = nameof(SalesRecord.CustomerCountry),
                TransformationType = "NormalizeCountryCode",
                RuleScope = "Value",
                Argument = string.Empty,
                SortOrder = 120,
                IsActive = true
            },
            new FieldTransformationRule
            {
                SourceSystem = "MANUAL_EXCEL",
                SourceField = nameof(SalesRecord.SupplierCountry),
                TargetField = nameof(SalesRecord.SupplierCountry),
                TransformationType = "NormalizeCountryCode",
                RuleScope = "Value",
                Argument = string.Empty,
                SortOrder = 130,
                IsActive = true
            }
        };

        var hasChanges = false;

        foreach (var rule in recommendedRules)
        {
            var exists = db.FieldTransformationRules.Any(existing =>
                existing.SourceSystem == rule.SourceSystem &&
                existing.RuleScope == rule.RuleScope &&
                existing.SourceField == rule.SourceField &&
                existing.TargetField == rule.TargetField &&
                existing.TransformationType == rule.TransformationType &&
                existing.Argument == rule.Argument);

            if (exists)
                continue;

            db.FieldTransformationRules.Add(rule);
            hasChanges = true;
        }

        if (hasChanges)
            db.SaveChanges();
    }

    private static void EnsureNavigationMenuDefaults(AppDbContext db)
    {
        var defaults = BuildDefaultNavigationMenuItems();
        var changed = false;

        foreach (var item in defaults)
        {
            var existing = db.NavigationMenuItems.FirstOrDefault(x => x.Key == item.Key);
            if (existing is null)
            {
                // Handbestellwesen 2026-10-22: erst sichtbar, wenn die Altdaten importiert sind; Ingo blendet es unter
                // Admin > Menuestruktur ein. Danach entscheidet nur noch die Menuestruktur.
                if (item.Key == "handbestellwesen")
                    item.IsVisible = false;
                db.NavigationMenuItems.Add(item);
                changed = true;
                continue;
            }

            if (string.IsNullOrWhiteSpace(existing.TitleDe)) existing.TitleDe = item.TitleDe;
            if (string.IsNullOrWhiteSpace(existing.TitleEn)) existing.TitleEn = item.TitleEn;
            if (string.IsNullOrWhiteSpace(existing.Icon)) existing.Icon = item.Icon;
            if (string.IsNullOrWhiteSpace(existing.Href)) existing.Href = item.Href;
            if (string.IsNullOrWhiteSpace(existing.ItemType)) existing.ItemType = item.ItemType;
            if (string.IsNullOrWhiteSpace(existing.Match)) existing.Match = item.Match;
            if (string.IsNullOrWhiteSpace(existing.RequiredPolicy)) existing.RequiredPolicy = item.RequiredPolicy;
            if (existing.Key == "purchasing-ideas")
            {
                existing.ItemType = item.ItemType;
                existing.Href = item.Href;
                existing.Match = item.Match;
                existing.Icon = item.Icon;
                existing.IsExpanded = item.IsExpanded;
            }
            if (existing.Key == "management-home")
            {
                existing.ParentKey = item.ParentKey;
                existing.SortOrder = item.SortOrder;
                existing.Href = item.Href;
                existing.Match = item.Match;
                existing.Icon = item.Icon;
            }
            if (existing.Key == "purchasing-supplier-evaluation")
            {
                // 2026-11-25 (Wunsch Ingo): Reiter heisst „Lieferantenentwicklung“ statt „Lieferantenbewertung“;
                // Schluessel und Adresse /einkauf/lieferantenbewertung bleiben, damit Links weiter gehen.
                existing.TitleDe = item.TitleDe;
                existing.TitleEn = item.TitleEn;
            }
            if (existing.Key == "network-sosafe" && existing.ItemType == NavigationMenuItemTypes.Link)
            {
                // 2026-12-02 (Wunsch Ingo): SoSafe wird Gruppe mit den Reitern als Unterpunkte (einmalig, Sichtbarkeit bleibt).
                existing.ItemType = item.ItemType;
                existing.Href = string.Empty;
            }
            if (existing.Key == "finance-journal-import")
            {
                // Titel-Korrektur 2026-07-14: umfasst neben B1 (FR/IT/US/IN) jetzt auch CH/AT via SAP OData.
                existing.TitleDe = item.TitleDe;
                existing.TitleEn = item.TitleEn;
            }
            existing.IsSystem = true;
            changed = true;
        }

        // Menuebereinigung 2026-08-11: Bisher gab es zwei getrennte Einstiege - die
        // Gruppe "Admin" innerhalb von Finance und den Root-Link "Admin Bereich" fuer
        // aktive Sessions. Bestehende Installationen werden nur dann automatisch
        // umgestellt, wenn genau diese alte Standardstruktur noch vorliegt. Eine bereits
        // individuell verschobene Menuestruktur wird dadurch nicht ueberschrieben.
        var financeAdmin = db.NavigationMenuItems.FirstOrDefault(x => x.Key == "finance-admin");
        var adminSessions = db.NavigationMenuItems.FirstOrDefault(x => x.Key == "admin-sessions");
        if (financeAdmin is not null && adminSessions is not null &&
            string.Equals(financeAdmin.ParentKey, "finance", StringComparison.OrdinalIgnoreCase) &&
            string.IsNullOrWhiteSpace(adminSessions.ParentKey))
        {
            financeAdmin.ParentKey = null;
            financeAdmin.TitleDe = "Admin Bereich";
            financeAdmin.TitleEn = "Admin area";
            financeAdmin.Icon = "AdminPanelSettings";
            financeAdmin.ItemType = NavigationMenuItemTypes.Group;
            financeAdmin.Href = string.Empty;
            financeAdmin.Match = "Prefix";
            financeAdmin.SortOrder = 90;

            adminSessions.ParentKey = "finance-admin";
            adminSessions.TitleDe = "Aktive Logins";
            adminSessions.TitleEn = "Active logins";
            adminSessions.SortOrder = 10;

            var adminChildOrder = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            {
                ["sites"] = 20,
                ["transformations"] = 30,
                ["finance-rules"] = 40,
                ["settings"] = 50,
                ["menu-structure"] = 60,
                ["logs"] = 70
            };
            foreach (var child in db.NavigationMenuItems.Where(x => adminChildOrder.Keys.Contains(x.Key)))
            {
                if (!string.Equals(child.ParentKey, "finance-admin", StringComparison.OrdinalIgnoreCase))
                    continue;

                child.SortOrder = adminChildOrder[child.Key];
            }

            changed = true;
        }

        // Weltlage 2026-10-06: bestehende Installationen von der obersten Ebene unter Finance Cockpit
        // verschieben, aber nur solange die alte Standardlage (ohne Eltern) noch vorliegt.
        var world = db.NavigationMenuItems.FirstOrDefault(x => x.Key == "world");
        if (world is not null && string.IsNullOrWhiteSpace(world.ParentKey))
        {
            world.ParentKey = "finance";
            world.SortOrder = 60;
            changed = true;
        }

        // Trafag Projekte 2026-10-09: der Link "projects" kommt aus der Gruppe "Poor Man's Project Management Suite"
        // auf die oberste Ebene, die leere Gruppe faellt weg. Nur solange die alte Standardlage vorliegt.
        var projects = db.NavigationMenuItems.FirstOrDefault(x => x.Key == "projects");
        if (projects is not null && string.Equals(projects.ParentKey, "poor-mans-project-management", StringComparison.OrdinalIgnoreCase))
        {
            projects.ParentKey = null;
            projects.TitleDe = "Trafag Projekte";
            projects.TitleEn = "Trafag Projects";
            projects.SortOrder = 40;
            projects.Match = "Prefix";
            db.SaveChanges();
        }
        // Operations 2026-10-14: der bisherige Link "operations" (Shopfloor) wird zur Gruppe mit KPI und Shopfloor.
        // Nur solange die alte Standardlage (Link auf "operations") noch vorliegt.
        var operations = db.NavigationMenuItems.FirstOrDefault(x => x.Key == "operations");
        if (operations is not null && operations.ItemType == NavigationMenuItemTypes.Link &&
            string.Equals(operations.Href, "operations", StringComparison.OrdinalIgnoreCase))
        {
            operations.ItemType = NavigationMenuItemTypes.Group;
            operations.Href = string.Empty;
            operations.Match = "Prefix";
            operations.TitleDe = "Operations";
            operations.TitleEn = "Operations";
            changed = true;
        }

        var oldProjectGroup = db.NavigationMenuItems.FirstOrDefault(x => x.Key == "poor-mans-project-management");
        if (oldProjectGroup is not null && !db.NavigationMenuItems.Any(x => x.ParentKey == "poor-mans-project-management"))
        {
            db.NavigationMenuItems.Remove(oldProjectGroup);
            changed = true;
        }

        if (changed)
            db.SaveChanges();

        HideUnclearPurchasingViewsOnce(db);
        HideOldSpendTabOnce(db);
        HideOpenOrdersAndContractsOnce(db);
    }

    /// <summary>Unsichtbarer Merker: die Ausblendung von Offene Bestellungen und Kontrakte vom 2026-11-13 ist erledigt.</summary>
    internal const string PurchasingOpenOrdersContractsHideMarkerKey = "migration-2026-11-13-einkauf-bestellungen-kontrakte-ausblenden";

    /// <summary>Mail Marco Widmer 2026-11-12 (mit Armin abgesprochen, Entscheid Ingo 2026-11-13 „nur ausblenden“): Offene
    /// Bestellungen und Kontrakte bieten gegen die SAP-Transaktionen keinen Mehrwert. Einmalig ausgeblendet, die Routen bleiben
    /// erreichbar; ein Admin kann sie unter Menuestruktur wieder einblenden, ohne dass der Start sie erneut versteckt.</summary>
    private static void HideOpenOrdersAndContractsOnce(AppDbContext db)
    {
        if (db.NavigationMenuItems.Any(x => x.Key == PurchasingOpenOrdersContractsHideMarkerKey))
            return;
        foreach (var key in new[] { "purchasing-open-orders", "purchasing-contracts" })
        {
            var item = db.NavigationMenuItems.FirstOrDefault(x => x.Key == key);
            if (item is not null)
                item.IsVisible = false;
        }
        var marker = Link(PurchasingOpenOrdersContractsHideMarkerKey, "finance-admin", "Merker Einkauf-Ausblendung 2026-11-13", "Marker purchasing hide 2026-11-13", "Settings", string.Empty, 999);
        marker.IsVisible = false;
        db.NavigationMenuItems.Add(marker);
        db.SaveChanges();
    }

    /// <summary>Unsichtbarer Merker: die Ausblendung des alten Reiters Spend vom 2026-10-28 ist erledigt.</summary>
    internal const string PurchasingSpendHideMarkerKey = "migration-2026-10-28-einkauf-spend-ausblenden";

    /// <summary>Wunsch Ingo 2026-10-28: Die Matrix Lieferant / Jahr steht jetzt auch im Spend-Aufriss, der alte Reiter
    /// Spend wird damit nicht mehr gebraucht. Einmalig ausgeblendet, die Route /einkauf/spend bleibt erreichbar; ein Admin
    /// kann den Reiter unter Menuestruktur wieder einblenden, ohne dass der Start ihn erneut versteckt.</summary>
    private static void HideOldSpendTabOnce(AppDbContext db)
    {
        if (db.NavigationMenuItems.Any(x => x.Key == PurchasingSpendHideMarkerKey))
            return;
        var item = db.NavigationMenuItems.FirstOrDefault(x => x.Key == "purchasing-spend");
        if (item is not null)
            item.IsVisible = false;
        var marker = Link(PurchasingSpendHideMarkerKey, "finance-admin", "Merker Einkauf-Spend-Ausblendung 2026-10-28", "Marker purchasing spend hide 2026-10-28", "Settings", string.Empty, 999);
        marker.IsVisible = false;
        db.NavigationMenuItems.Add(marker);
        db.SaveChanges();
    }

    /// <summary>Unsichtbarer Merker: die Ausblendung vom 2026-10-22 ist erledigt und wird nicht wiederholt.</summary>
    internal const string PurchasingFeedbackHideMarkerKey = "migration-2026-10-22-einkauf-ausblenden";

    /// <summary>Feedback Erich/Sandro/Marco 2026-10-22 (Auftrag Ingo): bis zum Zwischenstand Ende Oktober zeigt das
    /// Einkaufs-Dashboard nur, was belastbar ist. Bestellbedarf & Deckung und Materialabhaengigkeit lesen den
    /// Verwendungs-Cache, der produktiv nur 86 Zeilen zu 5 Materialien hat; "Interaktiv" konnte niemand deuten.
    /// Einmalig ausgeblendet; ein Admin kann sie unter Menuestruktur wieder einblenden, ohne dass der Start sie erneut versteckt.</summary>
    private static void HideUnclearPurchasingViewsOnce(AppDbContext db)
    {
        if (db.NavigationMenuItems.Any(x => x.Key == PurchasingFeedbackHideMarkerKey))
            return;
        foreach (var key in new[] { "purchasing-coverage", "purchasing-material-dependency", "purchasing-interactive" })
        {
            var item = db.NavigationMenuItems.FirstOrDefault(x => x.Key == key);
            if (item is not null)
                item.IsVisible = false;
        }
        var marker = Link(PurchasingFeedbackHideMarkerKey, "finance-admin", "Merker Einkauf-Ausblendung 2026-10-22", "Marker purchasing hide 2026-10-22", "Settings", string.Empty, 999);
        marker.IsVisible = false;
        db.NavigationMenuItems.Add(marker);
        db.SaveChanges();
    }

    private static List<NavigationMenuItem> BuildDefaultNavigationMenuItems() =>
    [
        Link("management-home", null, "Home", "Home", "Home", string.Empty, 0, "All"),
        // Benutzerhandbuch 2026-10-06: betriebswirtschaftliches Handbuch aller Module, oberste Ebene, Word-Download.
        Link("user-manual", null, "Benutzerhandbuch", "User manual", "MenuBook", "handbuch", 5, "All"),
        Group("finance", null, "Finance Cockpit", "Finance Cockpit", "Analytics", 10, expanded: true),
        Link("export-dashboard", "finance", "Export Dashboard", "Export dashboard", "Dashboard", "export-dashboard", 10),
        Group("management-analysis", "finance", "Management Analyse", "Management analysis", "QueryStats", 20),
        Link("management-quick", "management-analysis", "Schnelluebersicht", "Quick overview", "Speed", "management-cockpit", 10, "All"),
        Link("management-decisions", "management-analysis", "Management Entscheidungen", "Management decisions", "Rule", "management-cockpit?section=decisions", 20, "All"),
        Group("experts", "management-analysis", "Experten", "Experts", "Tune", 40),
        Link("finance-summary", "experts", "Finance Summary", "Finance summary", "Dashboard", "management-cockpit?section=summary", 10, "All"),
        Link("country-diagnostics", "experts", "Laender Diagnose", "Country diagnostics", "Public", "management-cockpit?section=countries", 20, "All"),
        Link("data-status", "experts", "Datenstatus", "Data status", "FactCheck", "management-cockpit?section=status", 30, "All"),
        Link("deviations", "experts", "Abweichungen", "Deviations", "WarningAmber", "management-cockpit?section=deviations", 40, "All"),
        Link("credits", "experts", "Gutschriften", "Credit notes", "AssignmentReturn", "management-cockpit?section=credits", 50, "All"),
        Link("data-quality", "experts", "Datenqualitaet", "Data quality", "Rule", "management-cockpit?section=quality", 60, "All"),
        Link("finance-pivot", "experts", "Finance Pivot", "Finance pivot", "TableChart", "management-cockpit?section=pivot", 70, "All"),
        Link("division-finance", "experts", "Sparten-Finanzanalyse", "Division finance", "PieChart", "management-cockpit?section=division&division=finance", 80, "All"),
        Link("division-central", "experts", "Zentrale Spartenzuordnung", "Central division mapping", "AccountTree", "management-cockpit?section=division&division=central", 90, "All"),
        Link("finance-audit-ledger", "experts", "Finance Pruefbuch", "Finance audit ledger", "FactCheck", "management-cockpit?section=ledger", 100, "All"),
        Link("group-margin", "experts", "Gruppenmarge", "Group margin", "StackedLineChart", "management-cockpit?section=groupmargin", 110, "All"),
        Link("finance-3d", "experts", "3D Datenanalyse", "3D data analysis", "ViewInAr", "management-cockpit?section=3d", 120, "All"),
        Link("raw-diagnostics", "experts", "Rohdaten Diagnose", "Raw-data diagnostics", "QueryStats", "management-cockpit?section=raw", 130, "All"),
        Link("finance-heartbeat", "experts", "Daten-Heartbeat", "Data heartbeat", "MonitorHeart", "management-cockpit?section=heartbeat", 140, "All"),
        Link("finance-comparison", "finance", "Soll/Ist Vergleich", "Actual/reference comparison", "CompareArrows", "finance-cockpit/vergleich", 30),
        // Controlling 2026-10-05 (Eigeninitiative, ohne Passwort wie Verkauf). Doku docs/CONTROLLING_2026-10-05.md.
        Link("finance-controlling", "finance", "Controlling", "Controlling", "Insights", "finance-cockpit/controlling", 35),
        Link("finance-training", "finance", "Finance Schulung", "Finance training", "School", "finance-cockpit/schulung", 40),
        Link("manual-imports", "finance", "Manuelle Importe", "Manual imports", "UploadFile", "manual-imports", 50),
        Link("finance-journal-import", "finance", "Journal Import", "Journal import", "AccountBalance", "finance-journal-import", 55),
        // Bewusst unter Finance und nicht im Admin-Bereich: die Zuordnung ist eine
        // fachliche Aussage des Vertriebs, keine technische Konfiguration.
        Link("market-segments", "finance", "Marktsegmente", "Market segments", "Category", "marktsegmente", 58),
        Link("material-mapping", "finance", "Mapping Artikelnummern", "Material number mapping", "JoinInner", "finance-cockpit/mapping", 59),
        // Ein einziger, aeusserer Admin-Bereich. Er ist bewusst keine Untergruppe von
        // Finance: Sitzungen und technische Konfiguration gelten fuer die ganze App.
        Group("finance-admin", null, "Admin Bereich", "Admin area", "AdminPanelSettings", 90),
        Link("admin-sessions", "finance-admin", "Aktive Logins", "Active logins", "PeopleAlt", "admin/sessions", 10),
        // Anonyme Nutzungsmessung 2026-10-14 (Wunsch Ingo): welche Seiten genutzt werden, ohne Namen.
        Link("admin-usage", "finance-admin", "Nutzung", "Usage", "QueryStats", "admin/nutzung", 15, requiredPolicy: SecurityPolicies.AdminOnly),
        // Passwoerter aller Bereichs-Logins an einer Stelle, 2026-10-15 (Wunsch Ingo), gespeichert in der DB.
        Link("admin-passwords", "finance-admin", "Passwörter", "Passwords", "Password", "admin/passwoerter", 17, requiredPolicy: SecurityPolicies.AdminOnly),
        Link("sites", "finance-admin", "Standorte", "Sites", "LocationOn", "standorte", 20, requiredPolicy: SecurityPolicies.AdminOnly),
        Link("transformations", "finance-admin", "Transformationen", "Transformations", "Transform", "transformations", 30, requiredPolicy: SecurityPolicies.AdminOnly),
        Link("finance-rules", "finance-admin", "Finance Regeln", "Finance rules", "Rule", "finance-rules", 40, requiredPolicy: SecurityPolicies.AdminOnly),
        Link("settings", "finance-admin", "Settings", "Settings", "Settings", "settings", 50, requiredPolicy: SecurityPolicies.AdminOnly),
        Link("menu-structure", "finance-admin", "Menuestruktur", "Menu structure", "AccountTree", "admin/menu-structure", 60, requiredPolicy: SecurityPolicies.AdminOnly),
        Link("logs", "finance-admin", "Logs", "Logs", "List", "logs", 70),
        Action("finance-lock", "finance", "Finance sperren", "Lock finance", "Lock", 70),
        // Pausenspiel 2026-08-07. Rein additiv, eigene Route, kein Datenzugriff.
        // Ausblenden: IsVisible hier auf false setzen (Eintrag weg) oder
        // "Pause:Enabled" in appsettings.json auf false (Seite antwortet nicht mehr).
        Link("pause-game", null, "Pause", "Break", "SportsEsports", "pause", 900, "All"),
        Group("hr", null, "HR KPI (Login)", "HR KPI (login)", "Groups", 20),
        Link("hr-dashboard", "hr", "HR Dashboard", "HR dashboard", "Dashboard", "hr-kpi", 10, "All"),
        Link("hr-training", "hr", "HR KPI Schulung", "HR KPI training", "School", "hr-kpi/schulung", 20),
        Group("purchasing", null, "Einkauf", "Purchasing", "ShoppingCart", 30),
        // Handbestellwesen 2026-10-22 (Auftrag Ingo): Abloesung der PHP-Anwendung, eigener Reiter, Modul unter Modules/Handbestellwesen.
        Link("handbestellwesen", null, "Handbestellwesen", "Manual orders", "Inventory", "handbestellwesen", 31),
        Link("purchasing-dashboard", "purchasing", "Einkauf Dashboard", "Purchasing dashboard", "Dashboard", "einkauf", 10, "All"),
        Link("purchasing-spend", "purchasing", "Spend", "Spend", "Payments", "einkauf/spend", 20, "All"),
        Link("purchasing-open-orders", "purchasing", "Offene Bestellungen", "Open orders", "PendingActions", "einkauf/offene-bestellungen", 30, "All"),
        Link("purchasing-contracts", "purchasing", "Kontrakte", "Contracts", "Assignment", "einkauf/kontrakte", 40, "All"),
        Link("purchasing-suppliers", "purchasing", "Lieferanten", "Suppliers", "Verified", "einkauf/lieferanten", 50, "All"),
        // Lieferantenbewertung 2026-11-19 (Wunsch Armin „neues Registerblatt unter dem Einkauf“): Klasse A/B/C und Paket 2.
        Link("purchasing-supplier-evaluation", "purchasing", "Lieferantenentwicklung", "Supplier development", "FactCheck", "einkauf/lieferantenbewertung", 52, "All"),
        Link("purchasing-breakdown", "purchasing", "Spend-Aufriss", "Spend breakdown", "AccountTree", "einkauf/aufriss", 55, "All"),
        // Additive Supply-Chain-Reiter 2026-08-06. Eigene Routen und eigener Read-only-Service;
        // keine bestehende Einkaufsseite oder Berechnung wird ersetzt.
        Link("purchasing-coverage", "purchasing", "Bestellbedarf & Deckung", "Purchase demand & coverage", "PlaylistAddCheck", "einkauf/bestellbedarf", 56, "All"),
        Link("purchasing-material-dependency", "purchasing", "Materialabhaengigkeit", "Material dependency", "Hub", "einkauf/materialabhaengigkeit", 57, "All"),
        Link("purchasing-delivery-performance", "purchasing", "Lieferperformance", "Delivery performance", "EventAvailable", "einkauf/lieferperformance", 58, "All"),
        Group("purchasing-ideas", "purchasing", "Ideen", "Ideas", "Lightbulb", 60, expanded: true),
        Link("purchasing-ideas-overview", "purchasing-ideas", "Uebersicht", "Overview", "Lightbulb", "einkauf/ideen", 10, "All"),
        Link("purchasing-idea-data-service", "purchasing-ideas", "Einkauf-Datenservice", "Purchasing data service", "Storage", "einkauf/ideen/datenservice", 20, "All"),
        Link("purchasing-idea-delivery-risk", "purchasing-ideas", "Liefertermin-Risiko", "Delivery due-date risk", "PendingActions", "einkauf/ideen/liefertermin-risiko", 30, "All"),
        Link("purchasing-idea-price-variance", "purchasing-ideas", "Preisentwicklung", "Price trend", "TrendingUp", "einkauf/ideen/preisabweichung", 40, "All"),
        Link("purchasing-idea-spend-concentration", "purchasing-ideas", "Spend-Konzentration", "Spend concentration", "PieChart", "einkauf/ideen/spend-konzentration", 50, "All"),
        Link("purchasing-idea-data-quality", "purchasing-ideas", "Datenqualitaet", "Data quality", "FactCheck", "einkauf/ideen/datenqualitaet", 60, "All"),
        Link("purchasing-kpi-catalog", "purchasing", "Kennzahlen-Katalog", "KPI catalogue", "Checklist", "einkauf/kennzahlen", 70, "All"),
        Link("purchasing-pbix", "purchasing", "PBIX Vorlage", "PBIX template", "InsertChart", "einkauf/pbix", 80, "All"),
        Link("purchasing-3d", "purchasing", "3D Simulation", "3D simulation", "ViewInAr", "einkauf/3d", 90, "All"),
        // Einkauf Interaktiv 2026-10-05: neun animierte Ansichten wie im Verkauf, auf den Bestellungen.
        Link("purchasing-interactive", "purchasing", "Interaktiv", "Interactive", "AutoAwesome", "einkauf/interaktiv", 95, "All"),
        Link("purchasing-data-sources", "purchasing", "Datenquellen", "Data sources", "Hub", "einkauf/verbindungen", 100, "All"),
        // Logistik 2026-07-21 (Wunsch Ingo): eigener Root-Reiter; die Stuecklistendaten (ZLO03/
        // ZAT_VC via MaterialUsageDataRefreshService) koennen spaeter auch im Einkauf verwendet
        // werden, starten aber bewusst als eigenes Thema.
        // Verkauf 2026-10-02 (Wunsch Ingo): Kundenanalysen nach Finance-Regeln, hinter der Finance-Freischaltung. Doku docs/VERKAUF_2026-10-02.md.
        Group("sales", null, "Verkauf", "Sales", "Storefront", 33),
        Link("sales-customers", "sales", "Kunden", "Customers", "Storefront", "verkauf", 10, "All"),
        Link("sales-decline", "sales", "Rueckgang", "Decline", "TrendingDown", "verkauf/rueckgang", 20, "All"),
        Link("sales-movement", "sales", "Neue und verlorene Kunden", "New and lost customers", "SwapVert", "verkauf/kundenbewegung", 30, "All"),
        Link("sales-concentration", "sales", "Konzentration", "Concentration", "PieChart", "verkauf/konzentration", 40, "All"),
        Link("sales-crosssell", "sales", "Cross-Selling", "Cross-selling", "JoinInner", "verkauf/cross-selling", 50, "All"),
        Link("sales-prices", "sales", "Preisstreuung", "Price spread", "PriceChange", "verkauf/preise", 60, "All"),
        Link("sales-forecast", "sales", "Saison und Prognose", "Season and forecast", "QueryStats", "verkauf/prognose", 70, "All"),
        // Verkauf Monthly Review Gesellschaften 2026-11-05 (Entwurf Patrick Hertach), docs/monthly_review/MONTHLY_REVIEW_2026-11-04.md.
        Link("sales-monthly-review", "sales", "Monthly Review Gesellschaften", "Monthly review companies", "Summarize", "verkauf/monthly-review", 75),
        Link("sales-worldmap", "sales", "Weltkarte", "World map", "Public", "verkauf/weltkarte", 80, "All"),
        // Verkauf Interaktiv 2026-10-05: neun animierte Ansichten mit eigener Reiterleiste.
        Link("sales-interactive", "sales", "Interaktiv", "Interactive", "AutoAwesome", "verkauf/interaktiv", 90, "All"),
        Group("logistics", null, "Logistik", "Logistics", "LocalShipping", 35),
        Link("logistics-bom-analysis", "logistics", "Stuecklistenanalyse", "BOM analysis", "AccountTree", "logistik/stuecklistenanalyse", 10, "All"),
        Link("logistics-material-disposition", "logistics", "Materialdisposition & Fehlteile", "Material planning & shortages", "Inventory", "logistik/materialdisposition", 20, "All"),
        // Logistik live 2026-10-01: Kommissionierung und Produktion aus SAP, Abruf nur bei offener Seite.
        Link("logistics-live", "logistics", "Logistik live", "Logistics live", "Sensors", "logistik/live", 5, "All"),
        // Verwendung & Risiko 2026-10-01: mehrstufige Verwendung der LZ-Code-Komponenten mit Lieferantenrisiko.
        Link("logistics-usage-risk", "logistics", "Verwendung & Risiko", "Usage & risk", "AccountTree", "logistik/verwendung-risiko", 15, "All"),
        Link("logistics-planning-audit", "logistics", "Dispositionspruefung", "Planning parameter audit", "FactCheck", "logistik/dispositionspruefung", 30, "All"),
        // Netzwerk 2026-10-02 (Wunsch Ingo): nur lesend, feste Zielliste, Doku docs/NETZWERK_2026-10-02.md.
        // Operations (Shopfloor) 2026-10-07: PPA-Shopfloor im Cockpit, oberste Ebene; Zugriff nur fuer freigegebene Windows-Konten
        // (Shopfloor:AllowedUsers / Shopfloor:OpenForAll), Doku docs/SHOPFLOOR_2026-10-07.md.
        // Seit 2026-10-14 (Wunsch Ingo, Spezifikation Fabio): Gruppe Operations mit KPI (Uebersicht, OTD / OTIF / OTP) und Shopfloor.
        // Doku docs/OPERATIONS_KPI_2026-10-14.md.
        Group("operations", null, "Operations", "Operations", "Factory", 36),
        Group("operations-kpi", "operations", "KPI", "KPI", "Insights", 10, expanded: true),
        Link("operations-kpi-overview", "operations-kpi", "Uebersicht", "Overview", "Dashboard", "operations/kpi", 10, "All"),
        Link("operations-kpi-delivery", "operations-kpi", "OTD / OTIF / OTP", "OTD / OTIF / OTP", "LocalShipping", "operations/kpi/liefertreue", 20, "All"),
        Link("operations-shopfloor", "operations", "Shopfloor", "Shopfloor", "Factory", "operations", 20, "All"),
        Group("network", null, "Netzwerk", "Network", "Lan", 37),
        // Trafag Reddit 2026-10-09 (Wunsch Ingo): Forum mit Abstimmung fuer alles, was in SharePoint keinen Platz findet,
        // sofort fuer alle sichtbar (Entscheid Ingo), Doku docs/TRAFAG_REDDIT_2026-10-09.md.
        Link("trafag-reddit", null, "Trafag Reddit", "Trafag Reddit", "Forum", "forum", 38, "Prefix"),
        Link("network-overview", "network", "Uebersicht", "Overview", "Hub", "netzwerk", 10, "All"),
        Link("network-availability", "network", "Verfuegbarkeit", "Availability", "Timeline", "netzwerk/verfuegbarkeit", 20, "All"),
        Link("network-exports", "network", "Netz oder Daten", "Network or data", "CompareArrows", "netzwerk/netz-oder-daten", 30, "All"),
        Link("network-security", "network", "Sicherheit", "Security", "Security", "netzwerk/sicherheit", 40, "All"),
        Link("network-ad", "network", "Active Directory", "Active Directory", "Domain", "netzwerk/ad", 45, "All"),
        Link("network-ad-infra", "network", "AD-Infrastruktur", "AD infrastructure", "SyncAlt", "netzwerk/ad-infrastruktur", 46, "All"),
        Link("network-gpo", "network", "Gruppenrichtlinien", "Group policies", "Policy", "netzwerk/gruppenrichtlinien", 47, "All"),
        Link("network-dns", "network", "DNS", "DNS", "Dns", "netzwerk/dns", 48, "All"),
        Link("network-history", "network", "Verlauf", "History", "History", "netzwerk/verlauf", 49, "All"),
        Link("network-migration", "network", "Migration", "Migration", "MoveUp", "netzwerk/migration", 52, "All"),
        Link("network-report", "network", "Bericht", "Report", "Summarize", "netzwerk/bericht", 53, "All"),
        Link("network-workplaces", "network", "Arbeitsplaetze", "Workplaces", "Wifi", "netzwerk/arbeitsplaetze", 50, "All"),
        // SoSafe Analytics 2026-12-01 (Auftrag Ingo): Phishing-Simulation, passwortgeschuetzt, docs/SOSAFE_ANALYTICS_2026-12-01.md.
        // 2026-12-02 (Wunsch Ingo): Gruppe mit den Reitern als Unterpunkte, damit man nicht ueber die Grafiken zum Reiter scrollen muss.
        // /sosafe/{reiter} zeigt nur den Reiter (SoSafeSeite.Reiter); bestehender Link-Eintrag wird unten zur Gruppe umgestellt.
        Group("network-sosafe", "network", "SoSafe Analytics", "SoSafe Analytics", "Phishing", 55),
        Link("network-sosafe-overview", "network-sosafe", "Übersicht", "Overview", "Dashboard", "sosafe", 10, "All"),
        Link("network-sosafe-erstbericht", "network-sosafe", "Erstbericht 6 Monate", "First report 6 months", "Summarize", "sosafe/erstbericht", 20, "All"),
        Link("network-sosafe-wochen", "network-sosafe", "Wochen", "Weeks", "Timeline", "sosafe/wochen", 30, "All"),
        Link("network-sosafe-fraglich", "network-sosafe", "Fraglich", "Questionable", "WarningAmber", "sosafe/fraglich", 40, "All"),
        Link("network-sosafe-ohne-vorgesetzten", "network-sosafe", "Ohne Vorgesetzten", "Without manager", "PeopleAlt", "sosafe/ohne-vorgesetzten", 50, "All"),
        Link("network-sosafe-gruppen", "network-sosafe", "Gruppen und Regeln", "Groups and rules", "Rule", "sosafe/gruppen", 60, "All"),
        Link("network-sosafe-import", "network-sosafe", "Import", "Import", "UploadFile", "sosafe/import", 70, "All"),
        Link("network-sosafe-outbox", "network-sosafe", "Outbox", "Outbox", "PendingActions", "sosafe/outbox", 80, "All"),
        Link("network-sosafe-versand", "network-sosafe", "Versand", "Sending", "Tune", "sosafe/versand", 90, "All"),
        // Weltlage 2026-10-05 (Wunsch Ingo, erster Wurf): externe Quellen gegen unser Geschaeft, offen fuer alle, Doku docs/WELTLAGE_2026-10-05.md.
        // Weltlage seit 2026-10-06 unter Finance Cockpit und hinter dem Finance-Passwort (Wunsch Ingo:
        // Rueckfragen landeten bei Andreas, der nicht Auftraggeber war).
        Group("world", "finance", "Weltlage", "World situation", "TravelExplore", 60),
        Link("world-radar", "world", "Radar", "Radar", "Radar", "weltlage", 10, "All"),
        Link("world-countries", "world", "Laender", "Countries", "Public", "weltlage/laender", 20, "All"),
        Link("world-markets", "world", "Rohstoffe und Waehrungen", "Commodities and currencies", "ShowChart", "weltlage/maerkte", 30, "All"),
        Link("world-events", "world", "Ereignisse", "Events", "Feed", "weltlage/ereignisse", 40, "All"),
        // Trafag Projekte 2026-10-09 (Wunsch Ingo) ersetzt die Gruppe "Poor Man's Project Management Suite";
        // Board, Backlog, Liste, Zeitachse, Kalender, Diagramme. Doku docs/TRAFAG_PROJEKTE_2026-10-09.md.
        Link("projects", null, "Trafag Projekte", "Trafag Projects", "ViewKanban", "projekte", 40, "Prefix"),
        // Datenverantwortung (Dataowner) 2026-11-03, Wunsch Chef nach der Abschlussrunde: lesen fuer alle, bearbeiten mit Admin-Login.
        Link("data-owners", null, "Datenverantwortung", "Data ownership", "Verified", "datenverantwortung", 41, "All"),
    ];

    private static NavigationMenuItem Group(string key, string? parentKey, string titleDe, string titleEn, string icon, int sortOrder, bool expanded = false)
        => new()
        {
            Key = key,
            ParentKey = parentKey,
            TitleDe = titleDe,
            TitleEn = titleEn,
            Icon = icon,
            ItemType = NavigationMenuItemTypes.Group,
            IsExpanded = expanded,
            SortOrder = sortOrder
        };

    private static NavigationMenuItem Link(string key, string? parentKey, string titleDe, string titleEn, string icon, string href, int sortOrder, string match = "Prefix", string requiredPolicy = "")
        => new()
        {
            Key = key,
            ParentKey = parentKey,
            TitleDe = titleDe,
            TitleEn = titleEn,
            Icon = icon,
            Href = href,
            Match = match,
            RequiredPolicy = requiredPolicy,
            ItemType = NavigationMenuItemTypes.Link,
            SortOrder = sortOrder
        };

    private static NavigationMenuItem Action(string key, string? parentKey, string titleDe, string titleEn, string icon, int sortOrder)
        => new()
        {
            Key = key,
            ParentKey = parentKey,
            TitleDe = titleDe,
            TitleEn = titleEn,
            Icon = icon,
            ItemType = NavigationMenuItemTypes.Action,
            SortOrder = sortOrder
        };

    private static void EnsureCentralHanaServerRecords(AppDbContext db)
    {
        var centralSystems = db.SourceSystemDefinitions
            .AsNoTracking()
            .Where(x => x.ConnectionKind == SourceSystemConnectionKinds.Hana)
            .OrderBy(x => x.Code)
            .Select(x => x.Code)
            .ToList();
        var changed = false;

        foreach (var sourceSystem in centralSystems)
        {
            var existingCentral = db.HanaServers
                .OrderBy(x => x.Id)
                .FirstOrDefault(x => x.SourceSystem == sourceSystem);

            if (existingCentral is not null)
            {
                if (string.IsNullOrWhiteSpace(existingCentral.Name))
                {
                    existingCentral.Name = sourceSystem;
                    changed = true;
                }

                continue;
            }

            var linkedServer = db.Sites
                .Include(x => x.HanaServer)
                .Where(x => x.SourceSystem == sourceSystem && x.HanaServerId != null && x.HanaServer != null)
                .Select(x => x.HanaServer!)
                .OrderBy(x => x.Id)
                .FirstOrDefault();

            if (linkedServer is not null)
            {
                linkedServer.SourceSystem = sourceSystem;
                if (string.IsNullOrWhiteSpace(linkedServer.Name))
                    linkedServer.Name = sourceSystem;
                changed = true;
                continue;
            }

            db.HanaServers.Add(new HanaServer
            {
                SourceSystem = sourceSystem,
                Name = sourceSystem,
                Host = string.Empty,
                Port = 30015,
                Username = string.Empty,
                Password = string.Empty,
                DatabaseName = string.Empty,
                AdditionalParams = string.Empty
            });
            changed = true;
        }

        if (changed)
            db.SaveChanges();
    }

    private static void EnsureIndiaSageHanaConfiguration(AppDbContext db)
    {
        const string sageSourceSystem = "SAGE";
        const string indiaTsc = "TRIN";
        const string indiaSchema = "TRAFAG_LIVE";
        const string indiaHost = "20.197.20.60";
        const int indiaPort = 30015;

        var site = db.Sites
            .Include(x => x.HanaServer)
            .OrderBy(x => x.Id)
            .FirstOrDefault(x => x.TSC == indiaTsc || x.Land == "Indien" || x.Land == "India");

        if (site is null)
            return;

        var changed = false;
        var sourceServer = db.HanaServers
            .OrderBy(x => x.Id)
            .FirstOrDefault(x => x.Host == indiaHost)
            ?? site.HanaServer;

        var centralSageServer = db.HanaServers
            .OrderBy(x => x.Id)
            .FirstOrDefault(x => x.SourceSystem == sageSourceSystem);

        if (centralSageServer is null)
        {
            centralSageServer = sourceServer ?? new HanaServer
            {
                Name = sageSourceSystem,
                Host = indiaHost,
                Port = indiaPort,
                Username = string.Empty,
                Password = string.Empty,
                DatabaseName = string.Empty,
                AdditionalParams = string.Empty
            };

            if (centralSageServer.Id == 0)
            {
                db.HanaServers.Add(centralSageServer);
            }
        }

        if (centralSageServer.SourceSystem != sageSourceSystem)
        {
            centralSageServer.SourceSystem = sageSourceSystem;
            changed = true;
        }

        if (string.IsNullOrWhiteSpace(centralSageServer.Name))
        {
            centralSageServer.Name = sageSourceSystem;
            changed = true;
        }

        if (string.IsNullOrWhiteSpace(centralSageServer.Host))
        {
            centralSageServer.Host = !string.IsNullOrWhiteSpace(sourceServer?.Host)
                ? sourceServer.Host
                : indiaHost;
            changed = true;
        }

        if (centralSageServer.Port <= 0)
        {
            centralSageServer.Port = sourceServer?.Port > 0 ? sourceServer.Port : indiaPort;
            changed = true;
        }

        if (sourceServer is not null && !ReferenceEquals(sourceServer, centralSageServer))
        {
            if (string.IsNullOrWhiteSpace(centralSageServer.DatabaseName) &&
                !string.IsNullOrWhiteSpace(sourceServer.DatabaseName))
            {
                centralSageServer.DatabaseName = sourceServer.DatabaseName;
                changed = true;
            }

            if (string.IsNullOrWhiteSpace(centralSageServer.AdditionalParams) &&
                !string.IsNullOrWhiteSpace(sourceServer.AdditionalParams))
            {
                centralSageServer.AdditionalParams = sourceServer.AdditionalParams;
                changed = true;
            }

            if (centralSageServer.UseSsl != sourceServer.UseSsl)
            {
                centralSageServer.UseSsl = sourceServer.UseSsl;
                changed = true;
            }

            if (centralSageServer.ValidateCertificate != sourceServer.ValidateCertificate)
            {
                centralSageServer.ValidateCertificate = sourceServer.ValidateCertificate;
                changed = true;
            }
        }

        if (site.SourceSystem != sageSourceSystem)
        {
            site.SourceSystem = sageSourceSystem;
            changed = true;
        }

        if (string.IsNullOrWhiteSpace(site.Schema))
        {
            site.Schema = indiaSchema;
            changed = true;
        }

        if (site.HanaServerId != centralSageServer.Id || site.HanaServerId is null)
        {
            site.HanaServer = centralSageServer;
            changed = true;
        }

        if (changed || centralSageServer.Id == 0)
            db.SaveChanges();
    }

    private static void EnsureSourceSystemDefinitions(AppDbContext db)
    {
        var defaults = new[]
        {
            new SourceSystemDefinition { Code = "SAP", DisplayName = "SAP OData", ConnectionKind = SourceSystemConnectionKinds.SapGateway, IsActive = true },
            new SourceSystemDefinition { Code = "SAP_HANA", DisplayName = "SAP HANA Tables/Views", ConnectionKind = SourceSystemConnectionKinds.Hana, IsActive = true },
            new SourceSystemDefinition { Code = "BI1", DisplayName = "BI1", ConnectionKind = SourceSystemConnectionKinds.Hana, IsActive = true },
            new SourceSystemDefinition { Code = "SAGE", DisplayName = "SAGE", ConnectionKind = SourceSystemConnectionKinds.Hana, IsActive = true },
            new SourceSystemDefinition { Code = "MANUAL_EXCEL", DisplayName = "Manual Excel", ConnectionKind = SourceSystemConnectionKinds.ManualExcel, IsActive = true }
        };

        var existing = db.SourceSystemDefinitions.ToList();
        var changed = false;

        foreach (var item in defaults)
        {
            var current = existing.FirstOrDefault(x => x.Code == item.Code);
            if (current is null)
            {
                db.SourceSystemDefinitions.Add(item);
                existing.Add(item);
                changed = true;
                continue;
            }

            if (string.IsNullOrWhiteSpace(current.DisplayName))
            {
                current.DisplayName = item.DisplayName;
                changed = true;
            }
            else if ((current.Code == "SAP" && current.DisplayName == "SAP") ||
                     (current.Code == "SAP_HANA" && current.DisplayName == "SAP HANA"))
            {
                current.DisplayName = item.DisplayName;
                changed = true;
            }

            if (string.IsNullOrWhiteSpace(current.ConnectionKind))
            {
                current.ConnectionKind = item.ConnectionKind;
                changed = true;
            }

            if (string.IsNullOrWhiteSpace(current.CentralServiceUrl) &&
                string.Equals(current.ConnectionKind, SourceSystemConnectionKinds.SapGateway, StringComparison.OrdinalIgnoreCase))
            {
                var sapSite = db.Sites
                    .Where(x => x.SourceSystem == current.Code && !string.IsNullOrWhiteSpace(x.SapServiceUrl))
                    .OrderBy(x => x.Id)
                    .FirstOrDefault();

                if (sapSite is not null)
                {
                    current.CentralServiceUrl = sapSite.SapServiceUrl;
                    changed = true;
                }
            }
        }

        if (changed)
            db.SaveChanges();
    }

    private static void EnsureSpainManualExcelSite(AppDbContext db)
    {
        if (db.Sites.Count() <= 1)
            return;

        var existing = db.Sites
            .OrderBy(x => x.Id)
            .FirstOrDefault(x =>
                x.TSC == "TRSE" ||
                x.TSC == "TRES" ||
                x.Land == "Spanien" ||
                x.Land == "Spain");

        if (existing is not null)
        {
            var changed = false;

            if (string.IsNullOrWhiteSpace(existing.TSC))
            {
                existing.TSC = "TRES";
                changed = true;
            }

            if (string.IsNullOrWhiteSpace(existing.Land))
            {
                existing.Land = "Spanien";
                changed = true;
            }

            if (string.IsNullOrWhiteSpace(existing.SourceSystem))
            {
                existing.SourceSystem = "MANUAL_EXCEL";
                changed = true;
            }

            if (ShouldRepairSpainManualImportPath(existing.ManualImportFilePath))
            {
                existing.ManualImportFilePath = SpainSharePointFolder;
                changed = true;
            }

            if (changed)
                db.SaveChanges();

            if (CanSeedSiteDependentTable(db, "ManualExcelColumnMappings"))
                EnsureSpainOptionalMappings(db, existing.Id);

            return;
        }

        var created = new Site
        {
            Schema = string.Empty,
            TSC = "TRES",
            Land = "Spanien",
            SourceSystem = "MANUAL_EXCEL",
            ManualImportFilePath = SpainSharePointFolder,
            IsActive = false
        };
        db.Sites.Add(created);
        db.SaveChanges();

        if (CanSeedSiteDependentTable(db, "ManualExcelColumnMappings"))
            EnsureSpainOptionalMappings(db, created.Id);
    }

    private static bool ShouldRepairSpainManualImportPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return true;

        var normalized = path.Trim().Replace('\\', '/');
        return normalized.Contains("/Import/Finance/Spanien/Spain_Sales_", StringComparison.OrdinalIgnoreCase) ||
               normalized.EndsWith("/Import/Finance/Spanien/Spain_Sales_2025.csv", StringComparison.OrdinalIgnoreCase);
    }

    // Spanien pflegt seine Spaltenzuordnung von Hand in den Einstellungen (anders als DE/UK,
    // die den kompletten Satz aus dem Seed ueberschreiben). ISS-004.2: der Sage-Export liefert
    // seit 2026-08-17 die Spalte PostingDate und ausserdem LineRegistrationDate, beide fehlten
    // aber in der von Hand gepflegten Liste. Da eine nicht-leere Mappingliste den generischen
    // Kopfzeilen-Fallback abschaltet (ManualExcelImportService.ReadCsvSalesRecords), bleiben die
    // Felder sonst unabhaengig vom CSV-Inhalt leer. Nur fehlende Zeilen ergaenzen, die uebrigen
    // von Hand gepflegten Zuordnungen unangetastet lassen.
    // ISS-003.3: seit 2026-11 liefert der Sage-Export zusaetzlich den Lieferanten des letzten
    // Wareneingangs als SupplierNumber, SupplierName und SupplierCountry. Fuer diese drei gilt
    // dieselbe Regel; bei leerer Liste (produktiv gemessen 2026-08-25) bleibt alles beim
    // generischen Kopfzeilen-Leser, der die Spalten selbst erkennt.
    private static void EnsureSpainOptionalMappings(AppDbContext db, int siteId)
    {
        var existingMappings = db.ManualExcelColumnMappings
            .Where(x => x.SiteId == siteId)
            .Select(x => new { x.TargetField, x.SortOrder })
            .ToList();

        // Ohne jede von Hand gepflegte Zeile faellt die Site auf den generischen
        // Kopfzeilen-Fallback zurueck, der alle Felder automatisch erkennt (siehe
        // ManualExcelImportService.ReadDefaultCsvRows). Eine einzelne neue Zeile wuerde
        // diesen Fallback abschalten und alle anderen Felder leer laufen lassen, deshalb
        // nur ergaenzen, wenn die Site bereits eine explizite Liste pflegt.
        if (existingMappings.Count == 0)
            return;

        var nextSortOrder = existingMappings.Max(x => (int?)x.SortOrder) ?? -1;
        var added = false;

        foreach (var targetField in new[]
                 {
                     nameof(SalesRecord.PostingDate),
                     nameof(SalesRecord.LineRegistrationDate),
                     nameof(SalesRecord.SupplierNumber),
                     nameof(SalesRecord.SupplierName),
                     nameof(SalesRecord.SupplierCountry)
                 })
        {
            if (existingMappings.Any(x => x.TargetField == targetField))
                continue;

            nextSortOrder++;
            db.ManualExcelColumnMappings.Add(new ManualExcelColumnMapping
            {
                SiteId = siteId,
                TargetField = targetField,
                // Der Sage-Export benennt alle diese Spalten genau so.
                SourceHeader = targetField,
                IsRequired = false,
                IsActive = true,
                SortOrder = nextSortOrder
            });
            added = true;
        }

        if (added)
            db.SaveChanges();
    }

    private static void EnsureGermanyManualExcelSite(AppDbContext db)
    {
        if (db.Sites.Count() <= 1)
            return;

        var existing = db.Sites
            .OrderBy(x => x.Id)
            .FirstOrDefault(x =>
                x.TSC == "TRDE" ||
                x.Land == "Deutschland" ||
                x.Land == "Germany");

        if (existing is null)
        {
            existing = new Site
            {
                Schema = string.Empty,
                TSC = "TRDE",
                Land = "Deutschland",
                SourceSystem = "MANUAL_EXCEL",
                IsActive = false
            };
            db.Sites.Add(existing);
            db.SaveChanges();
        }
        else
        {
            var changed = false;

            if (string.IsNullOrWhiteSpace(existing.TSC))
            {
                existing.TSC = "TRDE";
                changed = true;
            }

            if (string.IsNullOrWhiteSpace(existing.Land))
            {
                existing.Land = "Deutschland";
                changed = true;
            }

            if (string.IsNullOrWhiteSpace(existing.SourceSystem))
            {
                existing.SourceSystem = "MANUAL_EXCEL";
                changed = true;
            }

            if (changed)
                db.SaveChanges();
        }

        if (CanSeedSiteDependentTable(db, "ManualExcelColumnMappings"))
            EnsureGermanyManualExcelMapping(db, existing.Id);
    }

    private static void EnsureUkManualExcelFolder(AppDbContext db)
    {
        var existing = db.Sites
            .OrderBy(x => x.Id)
            .FirstOrDefault(x =>
                x.TSC == "TRUK" ||
                x.Land == "England" ||
                x.Land == "UK");

        if (existing is null)
            return;

        var changed = false;
        if (string.IsNullOrWhiteSpace(existing.SourceSystem))
        {
            existing.SourceSystem = "MANUAL_EXCEL";
            changed = true;
        }

        if (string.Equals(existing.SourceSystem, "MANUAL_EXCEL", StringComparison.OrdinalIgnoreCase) &&
            (string.IsNullOrWhiteSpace(existing.ManualImportFilePath) ||
             existing.ManualImportFilePath.Contains("/England", StringComparison.OrdinalIgnoreCase)))
        {
            existing.ManualImportFilePath = "https://trafagag.sharepoint.com/sites/WorldwideBIPlatform/Import/Finance/UK_B1";
            changed = true;
        }

        if (changed)
            db.SaveChanges();

        if (CanSeedSiteDependentTable(db, "ManualExcelColumnMappings"))
            EnsureUkManualExcelMapping(db, existing.Id);
    }

    private static bool CanSeedSiteDependentTable(AppDbContext db, string tableName)
    {
        var conn = db.Database.GetDbConnection();
        if (conn.State != System.Data.ConnectionState.Open)
            conn.Open();

        var columns = DatabaseSchemaTools.GetTableColumns(conn, transaction: null, tableName);
        if (columns.Count == 0)
            return false;

        return !DatabaseSchemaTools.TableReferences(conn, tableName, "Sites_old") &&
               !DatabaseSchemaTools.TableReferencesObsoleteTable(conn, tableName, "Sites");
    }

    private static void EnsureUkManualExcelMapping(AppDbContext db, int siteId)
    {
        var mappings = new (string Target, string Source, bool Required)[]
        {
            (nameof(SalesRecord.Tsc), "TSC", false),
            (nameof(SalesRecord.Land), "Land", false),
            (nameof(SalesRecord.InvoiceNumber), "Invoice Number", true),
            (nameof(SalesRecord.PositionOnInvoice), "Position on invoice", false),
            (nameof(SalesRecord.Material), "Material", false),
            (nameof(SalesRecord.Name), "Name", false),
            (nameof(SalesRecord.ProductGroup), "Product Group", false),
            (nameof(SalesRecord.Quantity), "Quantity", true),
            // Lieferant und Kostenbasis: die Spalten sind in der UK-Datei seit jeher
            // vorhanden und gefuellt (Messung 2026-07-29 an Sales_TRUK_2026-05-11.xlsx:
            // Lieferantenfelder 1881/1881, `Standard cost` 1773/1881 = 94.3 %, Waehrung CHF),
            // waren aber nie gemappt. Folge: alle 2'955 UK-Zeilen kamen ohne Kostenbasis und
            // ohne Lieferant in die zentrale Tabelle, die UK-Gruppenmarge war damit nicht
            // berechenbar und `SupplierName = "Trafag AG"` konnte nicht als interner
            // Lieferant erkannt werden (GroupMarginSupplierClassifier.ResolveDeliveringEntity).
            (nameof(SalesRecord.SupplierNumber), "Supplier number", false),
            (nameof(SalesRecord.SupplierName), "Supplier name", false),
            (nameof(SalesRecord.SupplierCountry), "Supplier country", false),
            (nameof(SalesRecord.CustomerNumber), "Customer number", false),
            (nameof(SalesRecord.CustomerName), "Customer name", false),
            (nameof(SalesRecord.CustomerCountry), "Customer country", false),
            // Kosten stehen in CHF, Umsatz in GBP. Die Konsolidierung rechnet die Kostenbasis
            // ueber ihre EIGENE Waehrung um (ManagementCockpitService.RateToChf), deshalb muss
            // die Waehrungsspalte zwingend mitgemappt sein - ohne sie waere der CHF-Betrag
            // stillschweigend als GBP interpretiert worden.
            (nameof(SalesRecord.StandardCost), "Standard cost", false),
            (nameof(SalesRecord.StandardCostCurrency), "Standard Cost Currency", false),
            (nameof(SalesRecord.SalesPriceValue), "=SageNetSales([Sales Price/Value], [Quantity], [Document Type], [DocumentType], [Type])", true),
            (nameof(SalesRecord.SalesCurrency), "=GBP", false),
            (nameof(SalesRecord.DocumentCurrency), "=GBP", false),
            (nameof(SalesRecord.CompanyCurrency), "=GBP", false),
            (nameof(SalesRecord.PostingDate), "invoice date", false),
            (nameof(SalesRecord.InvoiceDate), "invoice date", false),
            (nameof(SalesRecord.DocumentType), "Document Type", false)
        };

        var changed = false;
        for (var i = 0; i < mappings.Length; i++)
        {
            var mapping = db.ManualExcelColumnMappings
                .OrderBy(x => x.Id)
                .FirstOrDefault(x => x.SiteId == siteId && x.TargetField == mappings[i].Target);

            if (mapping is null)
            {
                db.ManualExcelColumnMappings.Add(new ManualExcelColumnMapping
                {
                    SiteId = siteId,
                    TargetField = mappings[i].Target,
                    SourceHeader = mappings[i].Source,
                    IsRequired = mappings[i].Required,
                    IsActive = true,
                    SortOrder = i
                });
                changed = true;
                continue;
            }

            if (mapping.SourceHeader != mappings[i].Source)
            {
                mapping.SourceHeader = mappings[i].Source;
                changed = true;
            }

            if (mapping.IsRequired != mappings[i].Required)
            {
                mapping.IsRequired = mappings[i].Required;
                changed = true;
            }

            if (!mapping.IsActive)
            {
                mapping.IsActive = true;
                changed = true;
            }

            if (mapping.SortOrder != i)
            {
                mapping.SortOrder = i;
                changed = true;
            }
        }

        if (changed)
            db.SaveChanges();
    }

    private static void EnsureGermanyManualExcelMapping(AppDbContext db, int siteId)
    {
        var mappings = new (string Target, string Source, bool Required)[]
        {
            (nameof(SalesRecord.ExtractionDate), "Export-Datum", false),
            (nameof(SalesRecord.Tsc), "=TRDE", false),
            (nameof(SalesRecord.Land), "=Deutschland", false),
            (nameof(SalesRecord.InvoiceNumber), "Belegnummer", true),
            (nameof(SalesRecord.PositionOnInvoice), "Position", false),
            (nameof(SalesRecord.Material), "ArtikelNummer", false),
            (nameof(SalesRecord.Name), "ArtikelBezeichnung", false),
            (nameof(SalesRecord.ProductGroup), "Warengruppen-Bezeichnung", false),
            (nameof(SalesRecord.Quantity), "Anz. VE", false),
            (nameof(SalesRecord.SupplierNumber), "Lieferanten Nummer", false),
            (nameof(SalesRecord.SupplierName), "Name Lieferant", false),
            (nameof(SalesRecord.SupplierCountry), "Land Lieferant", false),
            (nameof(SalesRecord.CustomerNumber), "AdressNummer-Kunde", false),
            (nameof(SalesRecord.CustomerName), "Name Kunde", false),
            (nameof(SalesRecord.CustomerCountry), "Land Kunde", false),
            (nameof(SalesRecord.CustomerIndustry), "Branche", false),
            (nameof(SalesRecord.StandardCost), "EinstandsPreis", false),
            (nameof(SalesRecord.StandardCostCurrency), "W\u00e4hrung", false),
            (nameof(SalesRecord.SalesPriceValue), "NettoPreisGesamtX", true),
            (nameof(SalesRecord.SalesCurrency), "W\u00e4hrung", false),
            (nameof(SalesRecord.DocumentCurrency), "W\u00e4hrung", false),
            (nameof(SalesRecord.CompanyCurrency), "W\u00e4hrung", false),
            (nameof(SalesRecord.Incoterms2020), "Versandbedingung", false),
            (nameof(SalesRecord.SalesResponsibleEmployee), "AdressNummer_V", false),
            (nameof(SalesRecord.PostingDate), "Belegdatum-Rechnung", false),
            (nameof(SalesRecord.InvoiceDate), "Belegdatum-Rechnung", false),
            (nameof(SalesRecord.OrderDate), "BelegDatum Auftrag", false),
            (nameof(SalesRecord.DocumentType), "=Alphaplan Excel", false)
        };

        var changed = false;
        for (var i = 0; i < mappings.Length; i++)
        {
            var mapping = db.ManualExcelColumnMappings
                .OrderBy(x => x.Id)
                .FirstOrDefault(x => x.SiteId == siteId && x.TargetField == mappings[i].Target);

            if (mapping is null)
            {
                db.ManualExcelColumnMappings.Add(new ManualExcelColumnMapping
                {
                    SiteId = siteId,
                    TargetField = mappings[i].Target,
                    SourceHeader = mappings[i].Source,
                    IsRequired = mappings[i].Required,
                    IsActive = true,
                    SortOrder = i
                });
                changed = true;
                continue;
            }

            if (mapping.SourceHeader != mappings[i].Source)
            {
                mapping.SourceHeader = mappings[i].Source;
                changed = true;
            }

            if (mapping.IsRequired != mappings[i].Required)
            {
                mapping.IsRequired = mappings[i].Required;
                changed = true;
            }

            if (!mapping.IsActive)
            {
                mapping.IsActive = true;
                changed = true;
            }

            if (mapping.SortOrder != i)
            {
                mapping.SortOrder = i;
                changed = true;
            }
        }

        if (changed)
            db.SaveChanges();
    }

    private static void EnsureSapODataDachSite(AppDbContext db)
    {
        if (db.Sites.Count() <= 1)
            return;

        var existing = db.Sites
            .OrderBy(x => x.Id)
            .FirstOrDefault(x =>
                x.TSC == "ZSCHWEIZ" ||
                x.Land == "Schweiz/Oesterreich" ||
                x.Land == "DACH");

        if (existing is not null)
        {
            var changed = false;

            if (string.IsNullOrWhiteSpace(existing.TSC))
            {
                existing.TSC = "ZSCHWEIZ";
                changed = true;
            }

            if (string.IsNullOrWhiteSpace(existing.Land))
            {
                existing.Land = "Schweiz/Oesterreich";
                changed = true;
            }

            if (string.IsNullOrWhiteSpace(existing.SourceSystem) ||
                string.Equals(existing.SourceSystem, "SAP_HANA", StringComparison.OrdinalIgnoreCase))
            {
                existing.SourceSystem = "SAP";
                changed = true;
            }

            if (changed)
                db.SaveChanges();

            EnsureSapODataDachMapping(db, existing.Id);
            return;
        }

        var site = new Site
        {
            Schema = string.Empty,
            TSC = "ZSCHWEIZ",
            Land = "Schweiz/Oesterreich",
            SourceSystem = "SAP",
            IsActive = false
        };
        db.Sites.Add(site);
        db.SaveChanges();
        EnsureSapODataDachMapping(db, site.Id);
    }

    private static void EnsureSapODataDachMapping(AppDbContext db, int siteId)
    {
        var changed = false;
        var source = db.SapSourceDefinitions
            .OrderBy(x => x.Id)
            .FirstOrDefault(x => x.SiteId == siteId && x.Alias == "Z");

        if (source is null)
        {
            db.SapSourceDefinitions.Add(new SapSourceDefinition
            {
                SiteId = siteId,
                Alias = "Z",
                EntitySet = "FinanzdataSchweizOeSet",
                IsPrimary = true,
                IsActive = true,
                SortOrder = 0
            });
            changed = true;
        }
        else
        {
            if (source.EntitySet != "FinanzdataSchweizOeSet")
            {
                source.EntitySet = "FinanzdataSchweizOeSet";
                changed = true;
            }

            if (!source.IsPrimary)
            {
                source.IsPrimary = true;
                changed = true;
            }

            if (!source.IsActive)
            {
                source.IsActive = true;
                changed = true;
            }

            if (source.SortOrder != 0)
            {
                source.SortOrder = 0;
                changed = true;
            }
        }

        var obsoleteSources = db.SapSourceDefinitions
            .Where(x => x.SiteId == siteId && x.Alias != "Z" && x.Alias != "P" && x.Alias != "M")
            .ToList();
        foreach (var obsoleteSource in obsoleteSources)
        {
            if (obsoleteSource.IsActive)
            {
                obsoleteSource.IsActive = false;
                changed = true;
            }

            if (obsoleteSource.IsPrimary)
            {
                obsoleteSource.IsPrimary = false;
                changed = true;
            }
        }

        var productSource = db.SapSourceDefinitions
            .OrderBy(x => x.Id)
            .FirstOrDefault(x => x.SiteId == siteId && x.Alias == "P");

        if (productSource is null)
        {
            db.SapSourceDefinitions.Add(new SapSourceDefinition
            {
                SiteId = siteId,
                Alias = "P",
                EntitySet = "ProductDivisionRefSet",
                IsPrimary = false,
                IsActive = true,
                SortOrder = 1
            });
            changed = true;
        }
        else
        {
            if (productSource.EntitySet != "ProductDivisionRefSet")
            {
                productSource.EntitySet = "ProductDivisionRefSet";
                changed = true;
            }

            if (productSource.IsPrimary)
            {
                productSource.IsPrimary = false;
                changed = true;
            }

            if (!productSource.IsActive)
            {
                productSource.IsActive = true;
                changed = true;
            }

            if (productSource.SortOrder != 1)
            {
                productSource.SortOrder = 1;
                changed = true;
            }
        }

        var productMapSource = db.SapSourceDefinitions
            .OrderBy(x => x.Id)
            .FirstOrDefault(x => x.SiteId == siteId && x.Alias == "M");

        if (productMapSource is null)
        {
            db.SapSourceDefinitions.Add(new SapSourceDefinition
            {
                SiteId = siteId,
                Alias = "M",
                EntitySet = "ProductDivisionMapSet",
                IsPrimary = false,
                IsActive = false,
                SortOrder = 2
            });
            changed = true;
        }
        else
        {
            if (productMapSource.EntitySet != "ProductDivisionMapSet")
            {
                productMapSource.EntitySet = "ProductDivisionMapSet";
                changed = true;
            }

            if (productMapSource.IsPrimary)
            {
                productMapSource.IsPrimary = false;
                changed = true;
            }

            if (productMapSource.IsActive)
            {
                productMapSource.IsActive = false;
                changed = true;
            }

            if (productMapSource.SortOrder != 2)
            {
                productMapSource.SortOrder = 2;
                changed = true;
            }
        }

        var productJoin = db.SapJoinDefinitions
            .OrderBy(x => x.Id)
            .FirstOrDefault(x =>
                x.SiteId == siteId &&
                x.LeftAlias == "Z" &&
                x.RightAlias == "P");

        if (productJoin is null)
        {
            db.SapJoinDefinitions.Add(new SapJoinDefinition
            {
                SiteId = siteId,
                LeftAlias = "Z",
                RightAlias = "P",
                LeftKeys = "Matnr",
                RightKeys = "Matnr",
                JoinType = "Left",
                IsActive = true,
                SortOrder = 1
            });
            changed = true;
        }
        else
        {
            if (productJoin.LeftKeys != "Matnr")
            {
                productJoin.LeftKeys = "Matnr";
                changed = true;
            }

            if (productJoin.RightKeys != "Matnr")
            {
                productJoin.RightKeys = "Matnr";
                changed = true;
            }

            if (productJoin.JoinType != "Left")
            {
                productJoin.JoinType = "Left";
                changed = true;
            }

            if (!productJoin.IsActive)
            {
                productJoin.IsActive = true;
                changed = true;
            }

            if (productJoin.SortOrder != 1)
            {
                productJoin.SortOrder = 1;
                changed = true;
            }
        }

        var productMapJoin = db.SapJoinDefinitions
            .OrderBy(x => x.Id)
            .FirstOrDefault(x =>
                x.SiteId == siteId &&
                x.LeftAlias == "Z" &&
                x.RightAlias == "M");

        if (productMapJoin is null)
        {
            db.SapJoinDefinitions.Add(new SapJoinDefinition
            {
                SiteId = siteId,
                LeftAlias = "Z",
                RightAlias = "M",
                LeftKeys = "Prodh",
                RightKeys = "Paph1",
                JoinType = "Left",
                IsActive = false,
                SortOrder = 2
            });
            changed = true;
        }
        else
        {
            if (productMapJoin.LeftKeys != "Prodh")
            {
                productMapJoin.LeftKeys = "Prodh";
                changed = true;
            }

            if (productMapJoin.RightKeys != "Paph1")
            {
                productMapJoin.RightKeys = "Paph1";
                changed = true;
            }

            if (productMapJoin.JoinType != "Left")
            {
                productMapJoin.JoinType = "Left";
                changed = true;
            }

            if (productMapJoin.IsActive)
            {
                productMapJoin.IsActive = false;
                changed = true;
            }

            if (productMapJoin.SortOrder != 2)
            {
                productMapJoin.SortOrder = 2;
                changed = true;
            }
        }

        var mappings = new (string Target, string Source, bool Required)[]
        {
            (nameof(SalesRecord.Tsc), "Z.Tsc", true),
            (nameof(SalesRecord.Land), "Z.Land1", true),
            (nameof(SalesRecord.DocumentEntry), "Z.Vbeln", false),
            (nameof(SalesRecord.InvoiceNumber), "Z.Vbeln", true),
            (nameof(SalesRecord.PositionOnInvoice), "Z.Posnr", true),
            (nameof(SalesRecord.PostingDate), "Z.Fkdat", true),
            (nameof(SalesRecord.InvoiceDate), "Z.Fkdat", true),
            (nameof(SalesRecord.Material), "Z.Matnr", false),
            (nameof(SalesRecord.Name), "Z.Arktx", false),
            (nameof(SalesRecord.ProductGroup), "Z.Prodh", false),
            (nameof(SalesRecord.ProductHierarchyCode), "P.Paph1", false),
            (nameof(SalesRecord.ProductHierarchyText), "P.Paph1Text", false),
            (nameof(SalesRecord.ProductFamilyCode), "P.Wwpfa", false),
            (nameof(SalesRecord.ProductFamilyText), "P.WwpfaText", false),
            (nameof(SalesRecord.ProductDivisionCode), "P.Wwpsp", false),
            (nameof(SalesRecord.ProductDivisionText), "P.WwpspText", false),
            (nameof(SalesRecord.ProductMappingAssigned), "P.IsAssigned", false),
            (nameof(SalesRecord.Quantity), "Z.Fkimg", false),
            (nameof(SalesRecord.CustomerNumber), "Z.Kunnr", false),
            (nameof(SalesRecord.CustomerName), "Z.Name1", false),
            (nameof(SalesRecord.CustomerCountry), "Z.CustomerLand", false),
            (nameof(SalesRecord.StandardCost), "Z.ResolvedStandardCost", false),
            (nameof(SalesRecord.StandardCostCurrency), "Z.ResolvedStandardCostCurrency", false),
            (nameof(SalesRecord.SalesPriceValue), "Z.NetwrHc", true),
            (nameof(SalesRecord.SalesCurrency), "Z.Hwaer", true),
            (nameof(SalesRecord.DocumentCurrency), "Z.Waerk", false),
            (nameof(SalesRecord.DocumentTotalForeignCurrency), "Z.NetwrDc", false),
            (nameof(SalesRecord.DocumentTotalLocalCurrency), "Z.NetwrHc", false),
            (nameof(SalesRecord.VatSumForeignCurrency), "=0", false),
            (nameof(SalesRecord.VatSumLocalCurrency), "=0", false),
            (nameof(SalesRecord.DocumentRate), "Z.Kurrf", false),
            (nameof(SalesRecord.CompanyCurrency), "Z.Hwaer", true),
            (nameof(SalesRecord.DocumentType), "Z.Fkart", false)
        };

        for (var i = 0; i < mappings.Length; i++)
        {
            var mapping = db.SapFieldMappings
                .OrderBy(x => x.Id)
                .FirstOrDefault(x => x.SiteId == siteId && x.TargetField == mappings[i].Target);

            if (mapping is null)
            {
                db.SapFieldMappings.Add(new SapFieldMapping
                {
                    SiteId = siteId,
                    TargetField = mappings[i].Target,
                    SourceExpression = mappings[i].Source,
                    IsRequired = mappings[i].Required,
                    IsActive = true,
                    SortOrder = i
                });
                changed = true;
                continue;
            }

            if (mapping.SourceExpression != mappings[i].Source)
            {
                mapping.SourceExpression = mappings[i].Source;
                changed = true;
            }

            if (mapping.IsRequired != mappings[i].Required)
            {
                mapping.IsRequired = mappings[i].Required;
                changed = true;
            }

            if (!mapping.IsActive)
            {
                mapping.IsActive = true;
                changed = true;
            }

            if (mapping.SortOrder != i)
            {
                mapping.SortOrder = i;
                changed = true;
            }
        }

        if (changed)
            db.SaveChanges();
    }

    private static void EnsurePurchasingSapSite(AppDbContext db)
    {
        if (db.Sites.Count() <= 1)
            return;

        var site = db.Sites
            .OrderBy(x => x.Id)
            .FirstOrDefault(x => x.TSC == PurchasingDataSourcePageService.PurchasingTsc);

        var changed = false;
        if (site is null)
        {
            site = new Site
            {
                Schema = string.Empty,
                TSC = PurchasingDataSourcePageService.PurchasingTsc,
                Land = "Einkauf SAP",
                SourceSystem = "SAP",
                IsActive = false
            };
            db.Sites.Add(site);
            db.SaveChanges();
        }
        else
        {
            if (site.SourceSystem != "SAP")
            {
                site.SourceSystem = "SAP";
                changed = true;
            }

            if (string.IsNullOrWhiteSpace(site.Land))
            {
                site.Land = "Einkauf SAP";
                changed = true;
            }
        }

        if (!db.SapSourceDefinitions.Any(x => x.SiteId == site.Id))
        {
            db.SapSourceDefinitions.AddRange(
                new SapSourceDefinition { SiteId = site.Id, Alias = "EKKO", EntitySet = "EKKOSet", IsPrimary = true, IsActive = true, SortOrder = 10 },
                new SapSourceDefinition { SiteId = site.Id, Alias = "EKPO", EntitySet = "EKPOSet", IsPrimary = false, IsActive = true, SortOrder = 20 },
                new SapSourceDefinition { SiteId = site.Id, Alias = "EKET", EntitySet = "eketSet", IsPrimary = false, IsActive = true, SortOrder = 30 },
                new SapSourceDefinition { SiteId = site.Id, Alias = "LIEF", EntitySet = "Data", IsPrimary = false, IsActive = true, SortOrder = 40 },
                new SapSourceDefinition { SiteId = site.Id, Alias = "WG", EntitySet = "Data2", IsPrimary = false, IsActive = true, SortOrder = 50 },
                new SapSourceDefinition { SiteId = site.Id, Alias = "MARA", EntitySet = "MARA001Set", IsPrimary = false, IsActive = true, SortOrder = 60 });
            changed = true;
        }

        if (!db.SapJoinDefinitions.Any(x => x.SiteId == site.Id))
        {
            db.SapJoinDefinitions.AddRange(
                new SapJoinDefinition { SiteId = site.Id, LeftAlias = "EKKO", RightAlias = "EKPO", LeftKeys = "Ebeln", RightKeys = "Ebeln", JoinType = "Left", IsActive = true, SortOrder = 10 },
                new SapJoinDefinition { SiteId = site.Id, LeftAlias = "EKPO", RightAlias = "EKET", LeftKeys = "Ebeln,Ebelp", RightKeys = "Ebeln,Ebelp", JoinType = "Left", IsActive = true, SortOrder = 20 },
                new SapJoinDefinition { SiteId = site.Id, LeftAlias = "EKKO", RightAlias = "LIEF", LeftKeys = "Lifnr", RightKeys = "Lifnr", JoinType = "Left", IsActive = true, SortOrder = 30 },
                new SapJoinDefinition { SiteId = site.Id, LeftAlias = "EKPO", RightAlias = "WG", LeftKeys = "Matkl", RightKeys = "Matkl", JoinType = "Left", IsActive = true, SortOrder = 40 },
                new SapJoinDefinition { SiteId = site.Id, LeftAlias = "EKPO", RightAlias = "MARA", LeftKeys = "Matnr", RightKeys = "Matnr", JoinType = "Left", IsActive = true, SortOrder = 50 });
            changed = true;
        }

        if (!db.SapFieldMappings.Any(x => x.SiteId == site.Id))
        {
            db.SapFieldMappings.AddRange(
                new SapFieldMapping { SiteId = site.Id, TargetField = "PurchaseOrder", SourceExpression = "EKKO.Ebeln", IsRequired = true, IsActive = true, SortOrder = 10 },
                new SapFieldMapping { SiteId = site.Id, TargetField = "PurchaseOrderDate", SourceExpression = "EKKO.Bedat", IsRequired = true, IsActive = true, SortOrder = 20 },
                new SapFieldMapping { SiteId = site.Id, TargetField = "SupplierNumber", SourceExpression = "EKKO.Lifnr", IsRequired = false, IsActive = true, SortOrder = 30 },
                new SapFieldMapping { SiteId = site.Id, TargetField = "SupplierName", SourceExpression = "LIEF.Name", IsRequired = false, IsActive = true, SortOrder = 40 },
                new SapFieldMapping { SiteId = site.Id, TargetField = "Position", SourceExpression = "EKPO.Ebelp", IsRequired = true, IsActive = true, SortOrder = 50 },
                new SapFieldMapping { SiteId = site.Id, TargetField = "Material", SourceExpression = "EKPO.Matnr", IsRequired = false, IsActive = true, SortOrder = 60 },
                new SapFieldMapping { SiteId = site.Id, TargetField = "MaterialText", SourceExpression = "EKPO.Txz01", IsRequired = false, IsActive = true, SortOrder = 70 },
                new SapFieldMapping { SiteId = site.Id, TargetField = "MaterialGroup", SourceExpression = "EKPO.Matkl", IsRequired = false, IsActive = true, SortOrder = 80 },
                new SapFieldMapping { SiteId = site.Id, TargetField = "MaterialGroupText", SourceExpression = "WG.WgKomplett", IsRequired = false, IsActive = true, SortOrder = 90 },
                new SapFieldMapping { SiteId = site.Id, TargetField = "NetValueChf", SourceExpression = "EKPO.NetwrChf", IsRequired = false, IsActive = true, SortOrder = 100 },
                new SapFieldMapping { SiteId = site.Id, TargetField = "NetValueChfPerPiece", SourceExpression = "EKPO.NetwrChfStk", IsRequired = false, IsActive = true, SortOrder = 110 },
                new SapFieldMapping { SiteId = site.Id, TargetField = "OrderQuantity", SourceExpression = "EKPO.Menge", IsRequired = false, IsActive = true, SortOrder = 120 },
                new SapFieldMapping { SiteId = site.Id, TargetField = "ScheduleDate", SourceExpression = "EKET.Eindt", IsRequired = false, IsActive = true, SortOrder = 130 },
                new SapFieldMapping { SiteId = site.Id, TargetField = "ScheduleQuantity", SourceExpression = "EKET.Menge", IsRequired = false, IsActive = true, SortOrder = 140 },
                new SapFieldMapping { SiteId = site.Id, TargetField = "MaterialStatus", SourceExpression = "MARA.Mstae", IsRequired = false, IsActive = true, SortOrder = 150 });
            changed = true;
        }

        if (changed)
            db.SaveChanges();
    }

    private static void EnsureFinanceReferenceDefaults(AppDbContext db)
    {
        var defaults = new[]
        {
            new FinanceReference { Key = "AT", Label = "Trafag AT", Year = 2025, LocalCurrencyValue = 3443863m },
            new FinanceReference { Key = "CH", Label = "Trafag CH", Year = 2025 },
            new FinanceReference { Key = "CN", Label = "Trafag CN", Year = 2025 },
            new FinanceReference { Key = "CZ", Label = "Trafag CZ", Year = 2025, LocalCurrencyValue = 95458782m },
            new FinanceReference { Key = "DE", Label = "Trafag DE", Year = 2025, LocalCurrencyValue = 3652394.46m },
            new FinanceReference { Key = "ES", Label = "Trafag ES", Year = 2025, LocalCurrencyValue = 3082320.18m, Notes = "Sitzung 2026-06-01: ES-Ist 3'082'320.18 EUR fachlich bestaetigt; alter Sollwert 3'102'333.61 war Referenz-/Excel-Fehler." },
            new FinanceReference { Key = "FR", Label = "Trafag FR", Year = 2025, LocalCurrencyValue = 1450582m, CheckValue = 1471218m },
            new FinanceReference { Key = "GFS", Label = "Trafag GfS", Year = 2025, LocalCurrencyValue = 6495513m },
            new FinanceReference { Key = "IN", Label = "Trafag IN", Year = 2025, LocalCurrencyValue = 747341702m, CheckValue = 750936591m },
            new FinanceReference { Key = "IT", Label = "Trafag IT", Year = 2025, LocalCurrencyValue = 7669840m },
            new FinanceReference { Key = "JP", Label = "Trafag JP", Year = 2025, LocalCurrencyValue = 187739814m },
            new FinanceReference { Key = "MS", Label = "Trafag MS", Year = 2025, LocalCurrencyValue = 1850199m },
            new FinanceReference { Key = "MSA", Label = "Trafag MSA", Year = 2025, LocalCurrencyValue = 1445258m },
            new FinanceReference { Key = "PL", Label = "Trafag PL Poltraf", Year = 2025, LocalCurrencyValue = 11279297m },
            new FinanceReference { Key = "RU", Label = "Trafag RU", Year = 2025 },
            new FinanceReference { Key = "UK", Label = "Trafag UK", Year = 2025, LocalCurrencyValue = 3538972m },
            new FinanceReference { Key = "US", Label = "Trafag US", Year = 2025, LocalCurrencyValue = 3896728m, CheckValue = 3749865m }
        };

        var existing = db.FinanceReferences.ToList();
        var changed = false;
        foreach (var item in defaults)
        {
            var current = existing.FirstOrDefault(x => x.Year == item.Year && x.Key == item.Key);
            if (current is not null)
            {
                if (current.Key == "UK" && current.Year == 2025)
                {
                    if (current.LocalCurrencyValue != 3538972m)
                    {
                        current.LocalCurrencyValue = 3538972m;
                        changed = true;
                    }

                    if (current.CheckValue.HasValue)
                    {
                        current.CheckValue = null;
                        changed = true;
                    }
                }

                if (current.Key == "ES" && current.Year == 2025 && current.LocalCurrencyValue != 3082320.18m)
                {
                    current.LocalCurrencyValue = 3082320.18m;
                    current.CheckValue = null;
                    current.Notes = "Sitzung 2026-06-01: ES-Ist 3'082'320.18 EUR fachlich bestaetigt; alter Sollwert 3'102'333.61 war Referenz-/Excel-Fehler.";
                    changed = true;
                }

                if (current.Key == "DE" && current.Year == 2025 && current.LocalCurrencyValue != 3652394.46m)
                {
                    current.LocalCurrencyValue = 3652394.46m;
                    changed = true;
                }

                continue;
            }

            db.FinanceReferences.Add(item);
            changed = true;
        }

        if (changed)
            db.SaveChanges();
    }

    private static void EnsureBudgetExchangeRateDefaults(AppDbContext db)
    {
        var defaults = new (int Year, string From, string To, decimal Rate)[]
        {
            (2025, "CHF", "CHF", 1m),
            (2025, "USD", "CHF", 0.85m),
            (2025, "EUR", "CHF", 0.95m),
            (2025, "GBP", "CHF", 1.13m),
            (2025, "CNY", "CHF", 1m / 8.50m),
            (2025, "INR", "CHF", 1m / 90.91m),
            (2025, "CZK", "CHF", 1m / 25.64m),
            (2025, "PLN", "CHF", 0.22m),
            (2025, "JPY", "CHF", 1m / 156.25m),
            (2026, "CHF", "CHF", 1m),
            (2026, "USD", "CHF", 0.80m),
            (2026, "EUR", "CHF", 0.94m),
            (2026, "GBP", "CHF", 1.09m),
            (2026, "CNY", "CHF", 1m / 8.50m),
            (2026, "INR", "CHF", 1m / 110m),
            (2026, "CZK", "CHF", 1m / 26m),
            (2026, "PLN", "CHF", 0.22m),
            (2026, "JPY", "CHF", 1m / 175m)
        };

        var changed = false;
        foreach (var item in defaults)
        {
            var validFrom = new DateTime(item.Year, 1, 1);
            var notes = $"Budget {item.Year}";
            var exists = db.CurrencyExchangeRates.Any(x =>
                x.FromCurrency == item.From &&
                x.ToCurrency == item.To &&
                x.ValidFrom == validFrom &&
                x.Notes == notes);
            if (exists)
                continue;

            db.CurrencyExchangeRates.Add(new CurrencyExchangeRate
            {
                FromCurrency = item.From,
                ToCurrency = item.To,
                Rate = item.Rate,
                ValidFrom = validFrom,
                ValidTo = new DateTime(item.Year, 12, 31),
                Notes = notes,
                IsActive = true
            });
            changed = true;
        }

        if (changed)
            db.SaveChanges();
    }

    private static void EnsureFinanceIntercompanyRuleDefaults(AppDbContext db)
    {
        var defaults = new[]
        {
            new FinanceIntercompanyRule { CustomerNameContains = "TRAFAG", Notes = "Default IC name marker" },
            new FinanceIntercompanyRule { CustomerNameContains = "MAGNETIC SENSE", Notes = "Default IC name marker" },
            new FinanceIntercompanyRule { CustomerNameContains = "MAGNETS SENSE", Notes = "Default IC name marker" },
            new FinanceIntercompanyRule { CustomerNameContains = "GESELLSCHAFT FUER SENSORIK", Notes = "Default IC name marker" },
            new FinanceIntercompanyRule { CustomerNameContains = "GESELLSCHAFT FUR SENSORIK", Notes = "Default IC name marker" },
            new FinanceIntercompanyRule { ScopeKey = "IT", CustomerNumber = "C_IT01_0306794", Notes = "IT IC customer number" },
            new FinanceIntercompanyRule { ScopeKey = "IT", CustomerNumber = "C_CH01_0302179", Notes = "IT IC customer number" }
        };

        var changed = false;
        foreach (var item in defaults)
        {
            var exists = db.FinanceIntercompanyRules.Any(x =>
                x.ScopeKey == item.ScopeKey &&
                x.CustomerNumber == item.CustomerNumber &&
                x.CustomerNameContains == item.CustomerNameContains);
            if (exists)
                continue;

            db.FinanceIntercompanyRules.Add(item);
            changed = true;
        }

        if (changed)
            db.SaveChanges();
    }

    private static void EnsureFinanceRuleDefaults(AppDbContext db)
    {
        if (!CanUseTable(db, "FinanceRules"))
            return;

        var changed = false;
        foreach (var item in FinanceRuleEngine.CreateDefaultRules())
        {
            var exists = db.FinanceRules.Any(rule =>
                rule.ScopeKey == item.ScopeKey &&
                rule.RuleType == item.RuleType &&
                rule.FieldName == item.FieldName &&
                rule.MatchType == item.MatchType &&
                rule.MatchValue == item.MatchValue);

            if (exists)
                continue;

            db.FinanceRules.Add(item);
            changed = true;
        }

        // DE finance year now follows the invoice date (Fakturierungsdatum). Deactivate any
        // previously seeded DE ForceYear rule so existing databases stop pinning DE to 2025.
        // Kept (not deleted) so the change stays visible and reversible in the admin UI.
        var deForceYearRules = db.FinanceRules
            .Where(rule => rule.ScopeKey == "DE"
                && rule.RuleType == FinanceRuleTypes.ForceYear
                && rule.IsActive)
            .ToList();
        foreach (var rule in deForceYearRules)
        {
            rule.IsActive = false;
            changed = true;
        }

        if (changed)
            db.SaveChanges();
    }

    private static bool CanUseTable(AppDbContext db, string tableName)
    {
        var conn = db.Database.GetDbConnection();
        if (conn.State != System.Data.ConnectionState.Open)
            conn.Open();

        return DatabaseSchemaTools.GetTableColumns(conn, transaction: null, tableName).Count > 0;
    }
}
