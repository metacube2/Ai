namespace AgentMonitor.Core.Update;

/// <summary>Schalter in settings.json unter „Update“ (seit 03.12.2026). Standard: pruefen und automatisch installieren.</summary>
public sealed class UpdateSettings
{
    /// <summary>Beim Start (verzoegert) und alle 6 Stunden bei GitHub nach einem neuen Release fragen.</summary>
    public bool Check { get; set; } = true;

    /// <summary>Gefundenes Update laden und installieren, sobald keine Claude-Sitzung arbeitet. Aus = nur pruefen und melden.</summary>
    public bool AutoInstall { get; set; } = true;
}

/// <summary>Was der Monitor von einer Sitzung fuer die Update-Entscheidung braucht (auch ausgeblendete Sitzungen).</summary>
public sealed record SessionActivity(string Id, bool Busy, DateTimeOffset LastEvent);

public sealed record InstallGate(bool Allowed, string Reason);

/// <summary>
/// Wann darf ein Update den Monitor neu starten? Nur wenn keine Claude-Sitzung arbeitet (denkt, Werkzeug laeuft, wartet auf
/// Freigabe), seit ein paar Minuten kein Hook-Ereignis kam und der Mail-Waechter nicht gerade abruft. Waehrend des Neustarts
/// (wenige Sekunden) bekaeme eine arbeitende Sitzung sonst „Hook error … ECONNREFUSED“ und der Monitor verloere ihren Stand.
/// </summary>
public static class UpdatePolicy
{
    /// <summary>So lange nach dem letzten Hook-Ereignis gilt der Rechner noch als „gerade aktiv“.</summary>
    public static readonly TimeSpan QuietPeriod = TimeSpan.FromMinutes(3);

    /// <summary>
    /// Eine Sitzung, die als arbeitend gilt, aber so lange kein Ereignis mehr geschickt hat, ist sehr wahrscheinlich ohne
    /// Stop-Ereignis beendet worden (Fenster zu). Sie haelt das Update nicht ewig auf.
    /// </summary>
    public static readonly TimeSpan StaleBusy = TimeSpan.FromHours(3);

    public static InstallGate Decide(IEnumerable<SessionActivity> sessions, DateTimeOffset? lastHookEvent, bool mailBusy, DateTimeOffset now)
    {
        var busy = sessions.Where(s => s.Busy && now - s.LastEvent < StaleBusy).ToList();
        if (busy.Count > 0)
            return new InstallGate(false, busy.Count == 1 ? "eine Claude-Sitzung arbeitet" : $"{busy.Count} Claude-Sitzungen arbeiten");
        if (lastHookEvent is { } t && now - t < QuietPeriod)
            return new InstallGate(false, "eben war noch eine Sitzung aktiv");
        if (mailBusy)
            return new InstallGate(false, "der Mail-Wächter ruft ab oder analysiert");
        return new InstallGate(true, "alle Sitzungen ruhen");
    }
}
