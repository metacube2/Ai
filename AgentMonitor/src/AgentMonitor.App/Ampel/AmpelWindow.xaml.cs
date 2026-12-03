using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using AgentMonitor.Core.Ampel;

namespace AgentMonitor.App.Ampel;

/// <summary>
/// Fenster „Ampel“ (seit 03.12.2026): je Gruppe eine Ueberschrift, je Punkt Farbpunkt, Titel, Stand, wer, Todo, geaendert.
/// Laedt nicht selbst, sondern zeigt den Stand der AmpelQuelle der App (die beobachtet die Datei).
/// </summary>
public partial class AmpelWindow : Window
{
    private readonly AmpelQuelle _quelle;

    public AmpelWindow(AmpelQuelle quelle, MonitorSettings settings)
    {
        _quelle = quelle;
        InitializeComponent();
        // Nie hoeher als der Arbeitsbereich, sonst liegt die Titelleiste beim Zentrieren ausserhalb (am 03.12. gesehen).
        var area = SystemParameters.WorkArea;
        Height = Math.Min(Height, area.Height * 0.92);
        Width = Math.Min(Width, area.Width * 0.92);
        ApplyScale(settings.Scale);
        _quelle.Changed += Refresh;
        Refresh();
    }

    public bool AllowClose { get; set; }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        // Schliessen = ausblenden, die Quelle beobachtet weiter (Knopf im Hauptfenster).
        if (!AllowClose)
        {
            e.Cancel = true;
            Hide();
            return;
        }
        _quelle.Changed -= Refresh;
        base.OnClosing(e);
    }

    public void ShowAmpel()
    {
        Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
    }

    private void Reload_Click(object sender, RoutedEventArgs e) => _quelle.Neuladen();

    private void Refresh()
    {
        var z = _quelle.Zustand;
        var s = z.Summen;
        SumRot.Text = s.Rot.ToString();
        SumGelb.Text = s.Gelb.ToString();
        SumGrau.Text = s.Grau.ToString();
        SumGruen.Text = s.Gruen.ToString();

        var stand = z.Datei?.Geaendert is { Length: > 0 } g ? $"Stand {g}" : z.Datei is null ? "" : "Stand unbekannt";
        var geladen = _quelle.GeladenUm is { } t ? $"geladen {t:HH:mm:ss}" : "";
        StandText.Text = string.Join(" · ", new[] { stand, geladen }.Where(x => x.Length > 0));

        ErrorText.Text = z.Fehler is null ? "" : z.Fehler + (z.Datei is not null ? "\nAngezeigt wird der letzte gültige Stand." : "");
        ErrorBox.Visibility = z.Fehler is null ? Visibility.Collapsed : Visibility.Visible;

        if (z.Datei is null && z.Fehler is null)
            HintText.Text = $"Noch keine Ampel. Claude legt die Punkte mit dem Werkzeug ampel.exe an.\nDatei: {_quelle.Pfad}";
        else if (z.Datei is not null && s.Gesamt == 0)
            HintText.Text = "Die Ampel ist leer.";
        else
            HintText.Text = "";
        HintText.Visibility = HintText.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;

        GroupList.ItemsSource = (z.Datei?.Gruppen ?? new List<AmpelGruppe>())
            .Where(gr => gr.Punkte.Count > 0)
            .Select(gr => new AmpelGruppeVm(gr))
            .ToList();
    }

    // ------------------------------------------------------------------ Grösse

    private double _scale;

    public void ApplyScale(double scale)
    {
        _scale = Math.Round(Math.Clamp(scale, MonitorSettings.MinScale, MonitorSettings.MaxScale), 2);
        Zoom.ScaleX = Zoom.ScaleY = _scale;
    }

    private void Window_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if ((Keyboard.Modifiers & ModifierKeys.Control) == 0) return;
        ApplyScale(_scale + (e.Delta > 0 ? 0.1 : -0.1));
        e.Handled = true;
    }
}

public sealed class AmpelGruppeVm
{
    public string Name { get; }
    public string Summen { get; }
    public IReadOnlyList<AmpelPunktVm> Punkte { get; }

    public AmpelGruppeVm(AmpelGruppe g)
    {
        Name = g.Name.Length > 0 ? g.Name : "(ohne Gruppe)";
        var s = AmpelSummen.Aus(new AmpelDatei { Gruppen = { g } });
        Summen = "  " + s.Text();
        Punkte = AmpelAnsicht.Sortiert(g).Select(p => new AmpelPunktVm(p)).ToList();
    }
}

public sealed class AmpelPunktVm
{
    private static readonly Dictionary<string, Brush> Farben = new()
    {
        [AmpelFarben.Rot] = Frozen(0xEF, 0x44, 0x44),
        [AmpelFarben.Gelb] = Frozen(0xFA, 0xCC, 0x15),
        [AmpelFarben.Gruen] = Frozen(0x22, 0xC5, 0x5E),
        [AmpelFarben.Grau] = Frozen(0x8B, 0x90, 0x9C),
    };

    private static Brush Frozen(byte r, byte g, byte b)
    {
        var br = new SolidColorBrush(Color.FromRgb(r, g, b));
        br.Freeze();
        return br;
    }

    public string Titel { get; }
    public string Stand { get; }
    public Visibility StandSichtbar { get; }
    public string Meta { get; }
    public Brush Brush { get; }
    public string FarbText { get; }

    public AmpelPunktVm(AmpelPunkt p)
    {
        var farbe = AmpelFarben.Anzeige(p.Farbe);
        Brush = Farben[farbe];
        FarbText = AmpelFarben.Normalisieren(p.Farbe) is null ? $"grau (unbekannte Farbe „{p.Farbe}“)" : farbe.Replace("ue", "ü");
        Titel = p.Titel.Length > 0 ? p.Titel : p.Id;
        Stand = p.Stand;
        StandSichtbar = p.Stand.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        var meta = new List<string>();
        if (p.Wer is { Length: > 0 }) meta.Add(p.Wer);
        if (p.Todo is { Length: > 0 }) meta.Add($"Todo {p.Todo}");
        if (p.Geaendert is { Length: > 0 }) meta.Add($"geändert {p.Geaendert}");
        meta.Add(p.Id);
        Meta = string.Join("  ·  ", meta);
    }
}
