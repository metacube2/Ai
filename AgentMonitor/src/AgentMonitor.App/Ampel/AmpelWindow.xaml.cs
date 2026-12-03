using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using AgentMonitor.Core.Ampel;

namespace AgentMonitor.App.Ampel;

/// <summary>
/// Fenster „Ampel“ (seit 03.12.2026): je Punkt Farbpunkt, Titel, Stand, wer, Todo, geaendert. Seit 1.4.2 ein Reiter je
/// Gruppe plus „Alle“ (dort mit Gruppenueberschriften) und Kopieren in die Zwischenablage.
/// Laedt nicht selbst, sondern zeigt den Stand der AmpelQuelle der App (die beobachtet die Datei).
/// </summary>
public partial class AmpelWindow : Window
{
    private readonly AmpelQuelle _quelle;
    private readonly DispatcherTimer _rueckmeldung;
    private IReadOnlyList<AmpelReiter> _reiter = AmpelReiterBau.Aufbauen(null);
    private AmpelReiter _aktuell;
    /// <summary>Gewaehlter Reiter: Gruppenname, null = „Alle“. Bleibt beim Neuladen, solange es die Gruppe gibt.</summary>
    private string? _auswahl;
    private bool _setzeReiter;

    public AmpelWindow(AmpelQuelle quelle, MonitorSettings settings)
    {
        _quelle = quelle;
        _aktuell = _reiter[0];
        InitializeComponent();
        _rueckmeldung = new DispatcherTimer(TimeSpan.FromSeconds(4), DispatcherPriority.Background, (_, _) =>
        {
            _rueckmeldung!.Stop();
            KopiertText.Text = "";
        }, Dispatcher);
        _rueckmeldung.Stop();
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

        // Reiter neu aufbauen; der gewaehlte bleibt, verschwindet seine Gruppe, gilt wieder „Alle“.
        _reiter = AmpelReiterBau.Aufbauen(z.Datei);
        var gewaehlt = AmpelReiterBau.Waehlen(_reiter, _auswahl);
        var wechsel = gewaehlt.Schluessel != _aktuell.Schluessel;
        _auswahl = gewaehlt.Schluessel;
        _setzeReiter = true;
        try
        {
            ReiterListe.ItemsSource = _reiter.Select(r => new AmpelReiterVm(r)).ToList();
            ReiterListe.SelectedIndex = _reiter.ToList().IndexOf(gewaehlt);
        }
        finally { _setzeReiter = false; }
        Zeigen(gewaehlt, nachOben: wechsel);
    }

    private void Reiter_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_setzeReiter || ReiterListe.SelectedItem is not AmpelReiterVm vm) return;
        _auswahl = vm.Reiter.Schluessel;
        Zeigen(vm.Reiter, nachOben: true);
    }

    private void Zeigen(AmpelReiter reiter, bool nachOben)
    {
        _aktuell = reiter;
        GroupList.ItemsSource = reiter.Abschnitte.Select(a => new AmpelGruppeVm(a)).ToList();
        if (nachOben) Scroller.ScrollToTop();
    }

    // ------------------------------------------------------------------ Kopieren (seit 1.4.2)

    private void Kopieren_Click(object sender, RoutedEventArgs e) => Kopieren();

    private void Markdown_Click(object sender, RoutedEventArgs e) => MarkdownKopieren();

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        var mod = Keyboard.Modifiers;
        if (e.Key != Key.C || (mod & ModifierKeys.Control) == 0 || (mod & ModifierKeys.Alt) != 0) return;
        // Strg+Umschalt+C zuerst pruefen, sonst faengt Strg+C es ab
        if ((mod & ModifierKeys.Shift) != 0) MarkdownKopieren();
        else Kopieren();
        e.Handled = true;
    }

    private string StandJetzt() => AmpelExport.Stand(_quelle.Zustand.Datei, DateTime.Now);

    /// <summary>
    /// Gewaehlter Reiter in drei Formaten in einem DataObject: „HTML Format“ (CF_HTML, Bytes genau wie getestet),
    /// Bild (Bitmap und PNG) und Unicode-Text mit Rahmen. Word, Outlook und Teams nehmen beim Einfuegen HTML.
    /// </summary>
    public void Kopieren()
    {
        try
        {
            var r = _aktuell;
            var stand = StandJetzt();
            var data = new DataObject();
            data.SetData(DataFormats.Html, new MemoryStream(CfHtml.Erzeugen(AmpelExport.Html(r, stand))));
            data.SetData(DataFormats.UnicodeText, AmpelExport.Unicode(r, stand));
            var bild = AmpelBild.Erzeugen(r, AmpelExport.Kopfzeile(r, stand));
            data.SetImage(bild);
            data.SetData("PNG", new MemoryStream(AmpelBild.Png(bild)));
            if (InZwischenablage(data))
                Melden($"✓ kopiert: {r.Name} als Tabelle, Bild und Text");
        }
        catch (Exception ex)
        {
            Melden("Kopieren fehlgeschlagen: " + ex.Message, fehler: true);
        }
    }

    /// <summary>Nur Text: Markdown des gewaehlten Reiters mit Ids und Pflegebefehl, zum Einfuegen im Chat.</summary>
    public void MarkdownKopieren()
    {
        var r = _aktuell;
        var data = new DataObject();
        data.SetData(DataFormats.UnicodeText, AmpelExport.Markdown(r, StandJetzt()));
        if (InZwischenablage(data))
            Melden($"✓ kopiert: {r.Name} als Markdown für Claude");
    }

    /// <summary>Andere Programme halten die Zwischenablage manchmal kurz offen: einige Versuche, nie abstuerzen.</summary>
    private bool InZwischenablage(DataObject data)
    {
        for (var versuch = 1; ; versuch++)
        {
            try
            {
                Clipboard.SetDataObject(data, copy: true);
                return true;
            }
            catch (ExternalException) // COMException erbt davon
            {
                if (versuch >= 5)
                {
                    Melden("Zwischenablage belegt, bitte nochmals versuchen.", fehler: true);
                    return false;
                }
                Thread.Sleep(60);
            }
        }
    }

    private void Melden(string text, bool fehler = false)
    {
        KopiertText.Text = text;
        KopiertText.Foreground = fehler ? AmpelPunktVm.Frozen(0xFC, 0xA5, 0xA5) : AmpelPunktVm.Frozen(0x86, 0xEF, 0xAC);
        _rueckmeldung.Stop();
        _rueckmeldung.Start();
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

/// <summary>Reiterkopf: Name und Summen (nur Farben, die vorkommen).</summary>
public sealed class AmpelReiterVm
{
    public AmpelReiter Reiter { get; }
    public string Name => Reiter.Name;
    public int Rot => Reiter.Summen.Rot;
    public int Gelb => Reiter.Summen.Gelb;
    public int Gruen => Reiter.Summen.Gruen;
    public int Grau => Reiter.Summen.Grau;
    public Visibility RotSichtbar => Sichtbar(Rot);
    public Visibility GelbSichtbar => Sichtbar(Gelb);
    public Visibility GruenSichtbar => Sichtbar(Gruen);
    public Visibility GrauSichtbar => Sichtbar(Grau);

    public AmpelReiterVm(AmpelReiter reiter) => Reiter = reiter;

    private static Visibility Sichtbar(int n) => n > 0 ? Visibility.Visible : Visibility.Collapsed;
}

/// <summary>Ein Abschnitt im Fenster; die Ueberschrift erscheint nur im Reiter „Alle“.</summary>
public sealed class AmpelGruppeVm
{
    public string Name { get; }
    public string Summen { get; }
    public Visibility UeberschriftSichtbar { get; }
    public IReadOnlyList<AmpelPunktVm> Punkte { get; }

    public AmpelGruppeVm(AmpelAbschnitt a)
    {
        Name = a.Ueberschrift ?? "";
        Summen = "  " + a.Summen.Text();
        UeberschriftSichtbar = a.Ueberschrift is null ? Visibility.Collapsed : Visibility.Visible;
        Punkte = a.Punkte.Select(p => new AmpelPunktVm(p)).ToList();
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

    internal static Brush Frozen(byte r, byte g, byte b)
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
        FarbText = AmpelFarben.Normalisieren(p.Farbe) is null ? $"grau (unbekannte Farbe „{p.Farbe}“)" : AmpelFarben.Wort(farbe);
        Titel = AmpelExport.Titel(p);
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
