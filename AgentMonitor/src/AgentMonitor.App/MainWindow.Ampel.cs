using System;
using System.Windows;
using AgentMonitor.Core.Ampel;

namespace AgentMonitor.App;

/// <summary>Knopf 🚦 in der Kopfzeile: Summen der Ampel, oeffnet das Fenster „Ampel“ (seit 03.12.2026).</summary>
public partial class MainWindow
{
    /// <summary>Die App oeffnet darauf das Fenster „Ampel“.</summary>
    public event Action? AmpelRequested;

    private void AmpelButton_Click(object sender, RoutedEventArgs e) => AmpelRequested?.Invoke();

    /// <summary>Zeigt die Summen im Knopf, z. B. „🚦 2 ● 5 ● 7 ●“; grau nur, wenn vorhanden. ⚠ bei kaputter Datei.</summary>
    public void ShowAmpel(AmpelZustand z)
    {
        var s = z.Summen;
        var any = s.Gesamt > 0;
        AmpelEmpty.Visibility = any ? Visibility.Collapsed : Visibility.Visible;
        AmpelCounts.Visibility = any ? Visibility.Visible : Visibility.Collapsed;
        AmpelRot.Text = s.Rot.ToString();
        AmpelGelb.Text = s.Gelb.ToString();
        AmpelGrau.Text = s.Grau.ToString();
        AmpelGrauPanel.Visibility = s.Grau > 0 ? Visibility.Visible : Visibility.Collapsed;
        AmpelGruen.Text = s.Gruen.ToString();
        AmpelError.Visibility = z.Fehler is null ? Visibility.Collapsed : Visibility.Visible;

        var stand = z.Datei?.Geaendert is { Length: > 0 } g ? $" · Stand {g}" : "";
        AmpelButton.ToolTip = z.Fehler is not null
            ? $"Ampel: {z.Fehler}"
            : z.Datei is null
                ? "Ampel: noch keine Datei (Claude pflegt sie mit ampel.exe)"
                : $"Ampel: {s.Text()}{stand}";
    }
}
