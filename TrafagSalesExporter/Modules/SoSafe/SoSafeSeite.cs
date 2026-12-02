namespace TrafagSalesExporter.Modules.SoSafe;

/// <summary>Auswahlwerte und kleine Helfer der Seite (in .cs, weil der Uebersetzungstest in .razor jedes Paar "a", "b" als Text liest).</summary>
public static class SoSafeSeite
{
    public const string LegendeBestaetigt = "bestätigt";
    public const string LegendeFraglich = "fraglich";

    /// <summary>
    /// Reiter der Seite in der Reihenfolge der MudTabs (Wunsch Ingo 02.12.2026: als Unterpunkte im linken Menue, damit man nicht
    /// ueber Kacheln und Grafiken zum Reiter scrollen muss). Adresse <c>/sosafe/{Pfad}</c> zeigt nur den Reiter, <c>/sosafe</c> die Uebersicht.
    /// </summary>
    public static readonly IReadOnlyList<string> Reiter = ["erstbericht", "wochen", "fraglich", "ohne-vorgesetzten", "gruppen", "import", "outbox", "versand"];

    /// <summary>Index des Reiters zur Adresse, null fuer die Uebersicht oder unbekannte Pfade.</summary>
    public static int? ReiterIndex(string? pfad)
    {
        if (string.IsNullOrWhiteSpace(pfad))
            return null;
        for (var i = 0; i < Reiter.Count; i++)
            if (string.Equals(Reiter[i], pfad.Trim(), StringComparison.OrdinalIgnoreCase))
                return i;
        return null;
    }

    public sealed record Zeitraum(string Schluessel, string Text, int Monate);

    public static readonly IReadOnlyList<Zeitraum> Zeitraeume =
    [
        new Zeitraum("6", "letzte 6 Monate", 6),
        new Zeitraum("3", "letzte 3 Monate", 3),
        new Zeitraum("12", "letzte 12 Monate", 12),
        new Zeitraum("0", "alle Daten", 0)
    ];

    public static (DateOnly Von, DateOnly Bis) Fenster(string schluessel, DateOnly heute, IEnumerable<SsZustellung> daten)
    {
        var z = Zeitraeume.FirstOrDefault(x => x.Schluessel == schluessel) ?? Zeitraeume[0];
        if (z.Monate > 0)
            return SoSafeAuswertung.Erstbericht(heute, z.Monate);
        var erste = daten.Select(d => d.Gesendet).DefaultIfEmpty(heute.ToDateTime(TimeOnly.MinValue)).Min();
        return (DateOnly.FromDateTime(erste), heute.AddDays(-1));
    }

    public static string Datum(DateTime? d) => d is { } x ? x.ToString("dd.MM.yyyy HH:mm") : "–";
    public static string Datum(DateOnly d) => d.ToString("dd.MM.yyyy");
    public static string Liste(IEnumerable<string> werte) => string.Join(", ", werte);

    public static string Sekunden(DateTime gesendet, DateTime geklickt)
    {
        var s = (geklickt - gesendet).TotalSeconds;
        return s < 120 ? $"{s:0} s nach Versand" : s < 7200 ? $"{s / 60:0} min nach Versand" : $"{s / 3600:0.#} h nach Versand";
    }

    public static string StatusText(string status) => status switch
    {
        SoSafeVersand.Gesendet => "gesendet",
        SoSafeVersand.Test => "Test",
        SoSafeVersand.Fehler => "Fehler",
        _ => status
    };

    /// <summary>Status eines Outbox-Eintrags fuer die Anzeige; „offen“ heisst: kann (noch) echt versendet werden.</summary>
    public static string OutboxStatusText(string status) => status switch
    {
        SoSafeOutbox.Entwurf => "Entwurf",
        SoSafeOutbox.Test => "im Test gesendet (offen)",
        SoSafeOutbox.Gesendet => "gesendet",
        SoSafeOutbox.Fehler => "Fehler (offen)",
        SoSafeOutbox.Verworfen => "verworfen",
        _ => status
    };

    /// <summary>Zeitraum-Schluessel lesbar: „KW:2026-11-23“ wird „KW 48/2026 (23.11. bis 29.11.2026)“, „6M:von:bis“ wird „Erstbericht 01.06.2026 bis 30.11.2026“.</summary>
    public static string ZeitraumText(string? schluessel)
    {
        if (SoSafeMuster.IstMuster(schluessel))
            return "Musterfälle (erfunden, nur Test)";
        var t = (schluessel ?? string.Empty).Split(':');
        if (t.Length == 2 && t[0] == "KW" && DateOnly.TryParseExact(t[1], "yyyy-MM-dd", out var montag))
            return SoSafeAuswertung.WochenTitel(montag);
        if (t.Length == 3 && t[0] == "6M" && DateOnly.TryParseExact(t[1], "yyyy-MM-dd", out var von) && DateOnly.TryParseExact(t[2], "yyyy-MM-dd", out var bis))
            return $"Erstbericht {von:dd.MM.yyyy} bis {bis:dd.MM.yyyy}";
        return schluessel ?? string.Empty;
    }
}
