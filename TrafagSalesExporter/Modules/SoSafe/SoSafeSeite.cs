namespace TrafagSalesExporter.Modules.SoSafe;

/// <summary>Auswahlwerte und kleine Helfer der Seite (in .cs, weil der Uebersetzungstest in .razor jedes Paar "a", "b" als Text liest).</summary>
public static class SoSafeSeite
{
    public const string LegendeBestaetigt = "bestaetigt";
    public const string LegendeFraglich = "fraglich";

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
}
