using System;
using System.Windows;

namespace AgentMonitor.App;

/// <summary>Knopf ✉ in der Kopfzeile: oeffnet den Mail-Wächter (seit 26.11.2026).</summary>
public partial class MainWindow
{
    /// <summary>Die App oeffnet darauf das Fenster des Mail-Wächters.</summary>
    public event Action? MailRequested;

    private void MailButton_Click(object sender, RoutedEventArgs e) => MailRequested?.Invoke();
}
