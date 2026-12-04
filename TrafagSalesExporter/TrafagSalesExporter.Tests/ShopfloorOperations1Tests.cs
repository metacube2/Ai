using TrafagSalesExporter.Services.Shopfloor;

namespace TrafagSalesExporter.Tests;

/// <summary>Operations1 (Shopfloor Punkt 7b): Vorgaben aus der Mail zum API-Benutzer API_User_Shopfloor vom 04.12.2026.</summary>
public class ShopfloorOperations1Tests
{
    [Fact]
    public void Vorgaben_Passen_Zur_Mail_Vom_04_12()
    {
        var o = new ShopfloorOperations1Options();
        Assert.Equal("2026-10-19", o.AcceptVersion);                        // Header accept-version
        Assert.Equal("orders", o.OrdersPfad);                               // GET /orders
        Assert.EndsWith("/tenants/trafag", o.BaseUrl);                      // Tenant trafag
        Assert.Equal("not-started,in-progress,paused,problem", o.OffenStatus);   // scheduled zaehlt nicht
        Assert.True(o.PauseMs * 49 / 1000.0 >= 60.0 * 49 / 100 - 0.001);   // hoechstens 100 Anfragen pro Minute bei 50 Seiten
        Assert.False(o.Enabled);
        Assert.Equal(string.Empty, o.Token);                                // Token nur auf dem Server
    }
}
