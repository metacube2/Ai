using System.DirectoryServices;

namespace TrafagSalesExporter.Modules.SoSafe;

public sealed record SoSafeAdTreffer(string Konto, bool Deaktiviert, string? ManagerName, string? ManagerMail);

/// <summary>AD-Suche je Mailadresse; hinter einem Interface, damit Tests ohne AD laufen.</summary>
public interface ISoSafeAd
{
    /// <summary>Null = nicht im AD gefunden. Wirft bei technischem Fehler (z. B. kein Domaenenzugriff).</summary>
    SoSafeAdTreffer? Suche(string mail);
}

/// <summary>
/// Person ueber mail, proxyAddresses oder userPrincipalName finden und das Attribut manager aufloesen (Name, Mail). Laeuft unter
/// dem App-Pool-Konto wie die AD-Seiten im Netzwerk-Reiter (<c>AdComputerService</c>) und die Personensuche im Handbestellwesen.
/// </summary>
public sealed class SoSafeAd : ISoSafeAd
{
    public SoSafeAdTreffer? Suche(string mail)
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("AD-Suche nur unter Windows.");
        return SucheWindows(mail);
    }

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static SoSafeAdTreffer? SucheWindows(string mail)
    {
        var m = Maskiere(mail.Trim());
        using var root = new DirectoryEntry();
        var filter = $"(&(objectCategory=person)(objectClass=user)(|(mail={m})(proxyAddresses=smtp:{m})(userPrincipalName={m})))";
        using var searcher = new DirectorySearcher(root, filter, ["sAMAccountName", "userAccountControl", "manager"])
        {
            SizeLimit = 2,
            ClientTimeout = TimeSpan.FromSeconds(5)
        };
        var r = searcher.FindOne();
        if (r is null)
            return null;
        string Wert(SearchResult s, string name) => s.Properties[name].Count > 0 ? Convert.ToString(s.Properties[name][0]) ?? "" : "";
        var uac = int.TryParse(Wert(r, "userAccountControl"), out var u) ? u : 0;
        var managerDn = Wert(r, "manager");
        string? name = null, managerMail = null;
        if (managerDn.Length > 0)
        {
            using var mgr = new DirectoryEntry("LDAP://" + managerDn.Replace("/", "\\/"));
            name = Convert.ToString(mgr.Properties["displayName"].Value);
            managerMail = Convert.ToString(mgr.Properties["mail"].Value);
        }
        return new SoSafeAdTreffer(Wert(r, "sAMAccountName").ToLowerInvariant(), (uac & 2) != 0,
            string.IsNullOrWhiteSpace(name) ? null : name, string.IsNullOrWhiteSpace(managerMail) ? null : managerMail.ToLowerInvariant());
    }

    /// <summary>LDAP-Filter-Maskierung (RFC 4515).</summary>
    public static string Maskiere(string wert)
        => wert.Replace("\\", "\\5c").Replace("*", "\\2a").Replace("(", "\\28").Replace(")", "\\29").Replace("\0", "\\00");
}
