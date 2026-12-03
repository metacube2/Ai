using System;
using System.IO;
using System.Text.Json;

namespace AgentMonitor.App;

public enum DisplayMode
{
    /// <summary>Fenster springt auf, sobald ein Agent denkt oder arbeitet, und blendet sich danach aus.</summary>
    Popup,
    /// <summary>Fenster bleibt dauerhaft offen.</summary>
    Pinned,
}

/// <summary>Einstellungen unter %APPDATA%\AgentMonitor\settings.json.</summary>
public sealed class MonitorSettings
{
    public const int DefaultPort = 47811;

    public DisplayMode Mode { get; set; } = DisplayMode.Popup;
    public int AutoHideSeconds { get; set; } = 8;
    public bool Topmost { get; set; } = true;
    /// <summary>Klaenge bei Agent fertig / wartet / Fehler (Auswahl der Klaenge in der Windows-Systemsteuerung).</summary>
    public bool Sounds { get; set; } = true;
    public int Port { get; set; } = DefaultPort;
    public double? Left { get; set; }
    public double? Top { get; set; }
    public double Width { get; set; } = 620;
    public double Height { get; set; } = 820;

    /// <summary>Vergroesserung der ganzen Anzeige (1.0 = 100 %). Standard gross, gut lesbar mit Brille.</summary>
    public double Scale { get; set; } = 1.4;

    public const double MinScale = 0.8, MaxScale = 2.5;

    /// <summary>Fertige Aktionen einzeln, zusammengefasst (Standard) oder nur laufende anzeigen.</summary>
    public AgentMonitor.Core.FinishedDisplay FinishedDisplay { get; set; } = AgentMonitor.Core.FinishedDisplay.Compact;

    /// <summary>Fertige Aktionen verschwinden so viele Minuten nach ihrem Ende; 0 = nie. Standard 2 (Wunsch des Auftraggebers 20.11.).</summary>
    public int FinishedRetentionMinutes { get; set; } = 2;

    public TimeSpan? FinishedRetention => FinishedRetentionMinutes > 0 ? TimeSpan.FromMinutes(FinishedRetentionMinutes) : null;

    /// <summary>Mail-Wächter (seit 26.11.2026): Absenderliste, Intervall, Rechte der stillen Analyse (alle aus).</summary>
    public AgentMonitor.Core.Mail.MailWatchSettings Mail { get; set; } = new();

    /// <summary>Vorlesen der Antwort-Zusammenfassung ueber tts.ingok.ch (seit 27.11.2026).</summary>
    public AgentMonitor.Core.Speech.SpeechSettings Speech { get; set; } = new();

    /// <summary>Auto-Update ueber GitHub Releases (seit 03.12.2026): pruefen und automatisch installieren, beides Standard an.</summary>
    public AgentMonitor.Core.Update.UpdateSettings Update { get; set; } = new();

    /// <summary>Beim ersten Start einmal den Autostart einrichten; danach gilt, was im Tray-Menue gewaehlt ist.</summary>
    public bool AutostartInitialized { get; set; }

    /// <summary>
    /// Nur zur Fehlersuche: rohe Hook-Ereignisse in eine Datei schreiben. Standard aus, weil die
    /// Rohdaten Befehle und Pfade enthalten.
    /// </summary>
    public bool DebugLog { get; set; }

    /// <summary>Felder einer neueren Version bleiben beim Speichern erhalten (seit 1.4.1).</summary>
    [System.Text.Json.Serialization.JsonExtensionData]
    public System.Collections.Generic.Dictionary<string, JsonElement>? Extra { get; set; }

    public static string Folder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AgentMonitor");

    private static string FilePath => Path.Combine(Folder, "settings.json");

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public static MonitorSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<MonitorSettings>(File.ReadAllText(FilePath)) ?? new();
        }
        catch (Exception)
        {
            // Kaputte Datei: mit Standardwerten weiter, beim naechsten Speichern wird sie ersetzt. Vorher beiseite legen,
            // weil Absenderliste und Arbeitsordner des Mail-Waechters seit 03.12.2026 nur noch hier stehen (keine Vorgabe im Code).
            try { File.Copy(FilePath, FilePath + $".kaputt-{DateTime.Now:yyyyMMdd-HHmmss}", overwrite: true); }
            catch (Exception) { }
        }
        return new();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, Json));
        }
        catch (Exception)
        {
            // Einstellungen sind Komfort; ein Schreibfehler darf den Monitor nicht stoppen.
        }
    }

    /// <summary>Letzter bekannter Planverbrauch, damit er nach einem Neustart sofort sichtbar ist.</summary>
    private static string PlanPath => Path.Combine(Folder, "planverbrauch.json");

    public static AgentMonitor.Core.PlanUsage? LoadPlan()
    {
        try
        {
            if (File.Exists(PlanPath))
                return JsonSerializer.Deserialize<AgentMonitor.Core.PlanUsage>(File.ReadAllText(PlanPath));
        }
        catch (Exception)
        {
        }
        return null;
    }

    public static void SavePlan(AgentMonitor.Core.PlanUsage plan)
    {
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(PlanPath, JsonSerializer.Serialize(plan, Json));
        }
        catch (Exception)
        {
        }
    }

    /// <summary>Tageszahlen (nur Zaehler, keine Inhalte), damit sie einen Neustart des Monitors ueberstehen.</summary>
    private static string TodayPath => Path.Combine(Folder, "tageszahlen.json");

    public static AgentMonitor.Core.DayStats? LoadToday()
    {
        try
        {
            if (File.Exists(TodayPath))
                return JsonSerializer.Deserialize<AgentMonitor.Core.DayStats>(File.ReadAllText(TodayPath));
        }
        catch (Exception)
        {
        }
        return null;
    }

    public static void SaveToday(AgentMonitor.Core.DayStats today)
    {
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(TodayPath, JsonSerializer.Serialize(today, Json));
        }
        catch (Exception)
        {
        }
    }

    /// <summary>Gelernte Dauern je Aktionsart (nur Werkzeug und Befehlsanfang, keine Inhalte).</summary>
    private static string EstimatorPath => Path.Combine(Folder, "dauern.json");

    public static AgentMonitor.Core.DurationEstimator LoadEstimator()
    {
        var e = new AgentMonitor.Core.DurationEstimator();
        try
        {
            if (File.Exists(EstimatorPath)) e.LoadJson(File.ReadAllText(EstimatorPath));
        }
        catch (Exception)
        {
            // Unlesbar: neu lernen.
        }
        return e;
    }

    public static void SaveEstimator(AgentMonitor.Core.DurationEstimator e)
    {
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(EstimatorPath, e.ToJson());
            e.MarkSaved();
        }
        catch (Exception)
        {
        }
    }
}
