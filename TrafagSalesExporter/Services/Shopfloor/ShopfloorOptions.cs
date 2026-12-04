using System.Security.Claims;
using Microsoft.Extensions.Options;

namespace TrafagSalesExporter.Services.Shopfloor;

/// <summary>
/// Einstellungen des Reiters "Operations (Shopfloor)" (appsettings, Abschnitt "Shopfloor").
/// Doku: docs/SHOPFLOOR_2026-10-07.md.
/// </summary>
public sealed class ShopfloorOptions
{
    public const string SectionName = "Shopfloor";

    /// <summary>Pfad der SQLite-Datei. Leer = &lt;ContentRoot&gt;/shopfloor/shopfloor.db.</summary>
    public string DatabasePath { get; set; } = string.Empty;

    /// <summary>Ordner der Tagessicherungen. Leer = "backups" neben der Datenbank.</summary>
    public string BackupDirectory { get; set; } = string.Empty;

    public int BackupKeepDays { get; set; } = 60;

    /// <summary>Bearer-Token fuer POST /shopfloor/api/integration/push. Leer = Schnittstelle gesperrt.</summary>
    public string ApiToken { get; set; } = string.Empty;

    /// <summary>Windows-Konten mit Zugriff (mit oder ohne Domaene, ohne Gross-/Kleinschreibung). Leer = niemand.</summary>
    public List<string> AllowedUsers { get; set; } = [];

    /// <summary>Login fuer alle anderen (2026-10-08, analog Finance/HR): Benutzername.</summary>
    public string LoginUsername { get; set; } = "operations";

    /// <summary>SHA-256-Hash des Passworts (Hex, wie HR KPI). Leer = Login ausgeschaltet, nur AllowedUsers.</summary>
    public string LoginPasswordHash { get; set; } = string.Empty;

    /// <summary>Gueltigkeit der Anmeldung in Stunden.</summary>
    public int LoginHours { get; set; } = 12;

    /// <summary>true = alle angemeldeten Benutzer. Erst nach Freigabe durch die Leitung Produktion setzen.</summary>
    public bool OpenForAll { get; set; }

    /// <summary>Adresse der Oberflaeche fuer Links in Mails, z. B. https://server/BiDashboard/shopfloor/index.html.</summary>
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>Mailversand (2026-11-26, Fabio Punkt 11); Standard aus, siehe <see cref="ShopfloorMailOptions"/>.</summary>
    public ShopfloorMailOptions Mail { get; set; } = new();

    /// <summary>SAP-Abgleich (ShopZd05Set, ShopAufSet). Erst einschalten, wenn T76K912718 in P76 ist.</summary>
    public bool SapSyncEnabled { get; set; }

    /// <summary>
    /// Mengen des Vortags aus SAP schreiben (J5 Logistik, J8 SEH/TR5, J11 FPY SEH; ShopRmSet/ShopProdSet), 2026-10-16.
    /// Erst einschalten, wenn die Vorschau (GET sap/mengen) in P76 gegen ZC27 stimmt.
    /// </summary>
    public bool SapMengenEnabled { get; set; }

    /// <summary>
    /// Verkauf J4 aus Fiori «Umsatz prüfen» schreiben (erwarteter Umsatz Monat, Gutschriften), 2026-11-02.
    /// Erst einschalten, wenn die Vorschau (GET sap/verkauf) in P76 Fabios Kontrollwerte trifft.
    /// </summary>
    public bool SapVerkaufEnabled { get; set; }

    /// <summary>
    /// PPD-Verzug je Abteilung wie ZC22 schreiben (ShopAufSet Typ VZ), 2026-11-02 (Mail Fabio). Erst einschalten, wenn der Transport
    /// T76K912797 in P76 ist und die Vorschau (GET sap/verzug) zu ZC22 passt.
    /// </summary>
    public bool SapVerzugEnabled { get; set; }

    /// <summary>
    /// Auftragsvorrat, offene KW und SEH-Tagesmenge wie ZC22 schreiben (ShopAufSet Typ VR), 2026-11-09 (Mail Fabio, Punkt a). Erst
    /// einschalten, wenn der Transport T76K912860 in P76 ist und die Vorschau (GET sap/vorrat) zu ZC22 passt.
    /// </summary>
    public bool SapVorratEnabled { get; set; }

    /// <summary>
    /// Verkauf AE / Umsatz IST aus CO-PA schreiben (CoPaSumSet, CE11000), 2026-11-10 (Mail Fabio, Punkt d). Erst einschalten, wenn
    /// T76K912866 in P76 ist und die Vorschau (GET sap/copa) Fabios Kontrollwerte trifft. Seit 2026-11-17 in appsettings.json ein
    /// (Entscheid Ingo; Vorschau 09. bis 11.11. auf den Rappen gleich, 12.11. Auftragseingang +3'906.68 nicht geklaert).
    /// </summary>
    public bool SapCoPaEnabled { get; set; }

    /// <summary>
    /// Welle 2 / Punkt 9 (2026-11-26): TVAV, Angebote und Rueckstandslisten aus ShopKdTerminSet fuellen (Nachschlagen im Formular und Abgleich je
    /// Lauf). Erst einschalten, wenn T76K912954 in P76 ist, die Gateway-Caches geleert sind und 419371/10 zur MD04 passt.
    /// </summary>
    public bool SapKdTerminEnabled { get; set; }

    /// <summary>Nenner der Materialverfuegbarkeit je KW aus ShopMatBezugSet (2026-11-26). Erst nach T76K912954 in P76 (Abnahme KW 47 = 1'525).</summary>
    public bool SapNennerEnabled { get; set; }

    /// <summary>
    /// Rueckstands-Schnappschuss (Entscheide Fabio 03.12.2026): im Lauf der Kundenauftragstermine je offener Position den ersten bestaetigten
    /// Termin merken und Verschiebungen zaehlen. Wirkt nur mit <see cref="SapKdTerminEnabled"/>; legt nichts an, loest keine Mail aus.
    /// </summary>
    public bool SapRueckstandSnapEnabled { get; set; }

    /// <summary>
    /// Verkauf „Verrechnung bis morgen“ aus ShopVerrSet schreiben (Fabio Punkt 8, 2026-12-02). Erst einschalten, wenn der Transport in
    /// P76 ist und die Vorschau (GET sap/verrechnung) Fabios Kontrolle trifft (P76 02.12. 11:00 rund 374'000 CHF in 55 Lieferungen).
    /// </summary>
    public bool SapVerrechnungEnabled { get; set; }

    /// <summary>Auftraggeber ohne Verrechnung bis morgen (Intercompany CZ), kommagetrennt. Fabio 02.12.: 24687 und 301497.</summary>
    public string VerrechnungOhneKunden { get; set; } = "24687,301497";

    public string[] VerrechnungOhneKundenListe()
        => VerrechnungOhneKunden.Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>Unterhalt automatisch statt Handeingabe (Fabio Punkt 7, 2026-12-02), Standard aus; siehe <see cref="ShopfloorUnterhaltOptions"/>.</summary>
    public ShopfloorUnterhaltOptions Unterhalt { get; set; } = new();

    /// <summary>Abwesenheiten aus den Abwesenheitslisten PPA (Regel 04.12.2026), Standard aus; siehe <see cref="ShopfloorAbwesenheitOptions"/>.</summary>
    public ShopfloorAbwesenheitOptions Abwesenheit { get; set; } = new();

    /// <summary>Planauftraege mit diesen Beschaffungsarten nicht anzeigen (Entscheid Fabio E2 25.11.2026: nur Eigenfertigung = ohne F).</summary>
    public List<string> PaBeskzAusschluss { get; set; } = ["F"];

    /// <summary>
    /// Abteilungen, fuer die Auftragsvorrat und Verzug nur Material 1 bis 99999 zaehlen. Kommagetrennt, weil der Konfigurations-Binder
    /// eine leere Liste nicht als Ueberschreibung liest; leer = ohne Materialfilter. Verlauf: 2026-11-10 nur Verzug
    /// (`VerzugMaterialFilter`, alle vier), 2026-11-13 morgens leer (Mail Fabio), seit 2026-11-13 mittags fuer Vorrat und Verzug
    /// gemeinsam „TR5,DW“ (Paket Fabio 13.11. Punkte 2, 3 und 6: TR5 wie /PPA EKX ALLE, DW D* numerisch; SEH und TX ohne).
    /// </summary>
    public string MaterialFilter { get; set; } = string.Join(",", ShopfloorSapVerzug.StandardMaterialFilter);

    public string[] MaterialFilterListe()
        => MaterialFilter.Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(x => x.ToUpperInvariant()).ToArray();

    /// <summary>
    /// Untergrenze des Eckendtermins beim PPD-Verzug (JJJJ-MM-TT, leer = ohne). Seit 2026-11-13 der 01.01.2026 (Paket Fabio 13.11.
    /// Punkt 6, wie das Excel der Teamleiter; Entscheid Ingo). Ab Januar 2027 mit Fabio neu klaeren.
    /// </summary>
    public string VerzugAb { get; set; } = "2026-01-01";

    public DateOnly? VerzugAbDatum()
        => DateOnly.TryParseExact(VerzugAb.Trim(), "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out var d) ? d : null;

    /// <summary>
    /// CO-PA (CoPaSumSet) mit Stichtag nach HZDAT abfragen: Filter <c>Hzdat le 'JJJJMMTT'</c> = Vortag (Paket Fabio 13.11. Punkt 8:
    /// „Stand bis Vortag nach HZDAT, nicht BUDAT“). Erst einschalten, wenn das Set in P76 die Eigenschaft Hzdat kennt (sonst 400).
    /// </summary>
    public bool SapCoPaHzdat { get; set; }

    /// <summary>
    /// Filter der SAP-Standardlayouts nachbilden (P76-Befund 13.11., saptasks/shopfloor_sap/P76_BEFUND_2026-11-13.md; Entscheide Ingo
    /// 13.11.). Kommagetrennte CP-Muster, leer = aus. Erst einschalten, wenn der T76-Transport mit Sttxt/Arbpl/Avo (ShopAufSet) bzw.
    /// Matex (ShopRmSet) in P76 ist und die Caches geleert sind, sonst Fehler 400 bzw. Fehlermeldung statt Zahl.
    /// <list type="bullet">
    /// <item><c>Zc22StatusAusschluss</c>: ZC22-Layout „/ P00 TX“, Systemstatus E CP (Ziel „FREI DRUC RÜCK VOKL*“), Vorrat und Verzug.</item>
    /// <item><c>Zc22ArbplAusschluss</c>: dasselbe Layout, naechster Arbeitsplatz I NP (Ziel „M*“); fordert Avo an (teuer, P76 am
    /// 17.11. rund 24 s fuer den Vorrat). Seit 2026-11-17 in appsettings.json ein (Entscheid Ingo).</item>
    /// <item><c>RmMaterialAusschluss</c>: ZC27-Layout „/NIN“, Material E CP (Ziel „E*,D*,F*,C*“), Logistik, DL790, DLQ72, TR5-Tagesmenge.</item>
    /// </list>
    /// </summary>
    public string Zc22StatusAusschluss { get; set; } = "";

    public string Zc22ArbplAusschluss { get; set; } = "";

    public string RmMaterialAusschluss { get; set; } = "";

    public ShopfloorLayoutFilter Zc22Layout()
        => new(ShopfloorLayoutFilter.Muster(Zc22StatusAusschluss), ShopfloorLayoutFilter.Muster(Zc22ArbplAusschluss));

    /// <summary>Uhrzeiten des Abgleichs (HH:mm, Werktage).</summary>
    public List<string> SapSyncTimes { get; set; } = ["04:00", "12:45"];   // 04:00 seit 2026-10-16 (Wunsch Fabio, Entscheid Ingo), vorher 05:45

    /// <summary>
    /// Uhrzeiten nur fuer den ZD05-Import (HH:mm, Werktage). Seit 2026-12-01 06:45 (Fabio: Marco zieht die ZD05 um etwa 06:50, beide
    /// sollen denselben Stand haben); die Laeufe in <see cref="SapSyncTimes"/> lesen ZD05 dann nicht mehr. Leer = ZD05 wie frueher im
    /// normalen Abgleich.
    /// </summary>
    public List<string> Zd05SyncTimes { get; set; } = ["06:45"];

    public string SapPlant { get; set; } = "1100";

    /// <summary>Disponenten fuer ZD05 (je Disponent ein Aufruf, wie die Selektion im Report). 001 bis 006 seit 2026-11-27 (Fabio/Marco, Punkt 12).</summary>
    public List<string> Zd05Dispo { get; set; } = ["001", "002", "003", "004", "005", "006"];

    /// <summary>Tage ab heute fuer Plan- und Fertigungsauftraege (Forecast).</summary>
    public int ForecastDays { get; set; } = 28;

    /// <summary>
    /// Offene Auftraege mit Termin bis so viele Tage vor heute mitlesen (ueberfaellige, Sammelmail Fabio 02.12. B1). Hoechstens 60, weil
    /// ShopAufSet ein aelteres Datum ablehnt; 0 = nur ab heute wie bis 02.12.
    /// </summary>
    public int ForecastRueckTage { get; set; } = 60;

    /// <summary>Operations KPI Liefertreue (2026-10-14): monatlicher Abruf aus den CDS-Services, ab diesem Kalendertag fuer den Vormonat.</summary>
    public bool KpiSyncEnabled { get; set; } = true;

    public int KpiSyncDay { get; set; } = 2;

    /// <summary>SAP-Mandant der CDS-Services (Referenz: sap-client=100).</summary>
    public string KpiSapClient { get; set; } = "100";

    /// <summary>Gateway-Wurzel, z. B. https://host:port. Leer = aus der Einkauf-Verbindung (alles vor /sap/opu/odata/).</summary>
    public string KpiGatewayRoot { get; set; } = string.Empty;
}

public interface IShopfloorAccess
{
    bool IsAllowed(ClaimsPrincipal? user);
    string EditorName(ClaimsPrincipal? user);
}

/// <summary>
/// Zugriffsregel: neue Reiter sind erst nach Freigabe durch die Leitung Produktion sichtbar.
/// Ohne Eintrag in AllowedUsers und ohne OpenForAll hat niemand Zugriff.
/// </summary>
public sealed class ShopfloorAccess : IShopfloorAccess
{
    private readonly IOptionsMonitor<ShopfloorOptions> _options;

    public ShopfloorAccess(IOptionsMonitor<ShopfloorOptions> options) => _options = options;

    public bool IsAllowed(ClaimsPrincipal? user) => IsAllowed(_options.CurrentValue, user?.Identity?.Name);

    public string EditorName(ClaimsPrincipal? user) => EditorName(user?.Identity?.Name);

    public static bool IsAllowed(ShopfloorOptions options, string? windowsName)
    {
        if (options.OpenForAll)
            return true;
        if (string.IsNullOrWhiteSpace(windowsName))
            return false;
        var full = windowsName.Trim();
        var shortName = ShortName(full);
        foreach (var entry in options.AllowedUsers)
        {
            var e = (entry ?? string.Empty).Trim();
            if (e.Length == 0)
                continue;
            // Eintrag "DOM\\koi" muss exakt passen, Eintrag "koi" passt auf jede Domaene.
            if (string.Equals(e, full, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(e, shortName, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    /// <summary>"TRAFAG\\koi" und "koi@trafag.com" ergeben "koi".</summary>
    public static string ShortName(string name)
    {
        var s = name.Trim();
        var slash = s.LastIndexOf('\\');
        if (slash >= 0)
            s = s[(slash + 1)..];
        var at = s.IndexOf('@');
        if (at > 0)
            s = s[..at];
        return s;
    }

    /// <summary>Kennung fuer updated_by/created_by: Windows-Konto ohne Domaene, klein geschrieben, maximal 40 Zeichen.</summary>
    public static string EditorName(string? windowsName)
    {
        if (string.IsNullOrWhiteSpace(windowsName))
            return "anonym";
        var s = ShortName(windowsName).ToLowerInvariant();
        return s.Length > 40 ? s[..40] : s;
    }
}
