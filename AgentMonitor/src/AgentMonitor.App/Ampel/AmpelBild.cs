using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using AgentMonitor.Core.Ampel;

namespace AgentMonitor.App.Ampel;

/// <summary>
/// Bild eines Reiters fuer die Zwischenablage (seit 1.4.2): eigens aufgebautes Visual im Stil des Fensters, mit
/// RenderTargetBitmap gerendert. Kein Bildschirmfoto, deshalb auch bei langen Listen vollstaendig. Bewusst ohne
/// Bindungen und Vorlagen gebaut: Die werden ausserhalb eines Fensters nicht zuverlaessig angewendet.
/// </summary>
public static class AmpelBild
{
    private const double Breite = 860;
    /// <summary>Hoechstens so viele Pixel; darueber wird kleiner gerendert (nie unter 96 dpi), nie abgeschnitten.</summary>
    private const double MaxPixel = 40_000_000;

    private static readonly Brush Hintergrund = AmpelPunktVm.Frozen(0x1B, 0x1C, 0x21);
    private static readonly Brush Karte = AmpelPunktVm.Frozen(0x25, 0x27, 0x2E);
    private static readonly Brush Text = AmpelPunktVm.Frozen(0xF1, 0xF2, 0xF5);
    private static readonly Brush Matt = AmpelPunktVm.Frozen(0xB4, 0xB8, 0xC4);

    public static BitmapSource Erzeugen(AmpelReiter reiter, string kopfzeile)
    {
        var inhalt = new StackPanel { Margin = new Thickness(18, 16, 18, 12) };
        var wurzel = new Border { Background = Hintergrund, Width = Breite, Child = inhalt };
        System.Windows.Documents.TextElement.SetFontFamily(wurzel, new FontFamily("Segoe UI"));
        TextOptions.SetTextFormattingMode(wurzel, TextFormattingMode.Ideal);

        inhalt.Children.Add(Zeile(kopfzeile, 20, Text, FontWeights.SemiBold, new Thickness(0, 0, 0, 10)));

        foreach (var a in reiter.Abschnitte)
        {
            if (a.Ueberschrift is not null)
            {
                var t = new TextBlock { Foreground = Text, FontSize = 23, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(2, 8, 0, 6) };
                t.Inlines.Add(new System.Windows.Documents.Run(a.Ueberschrift));
                t.Inlines.Add(new System.Windows.Documents.Run("  " + a.Summen.Text()) { Foreground = Matt, FontSize = 16, FontWeight = FontWeights.Normal });
                inhalt.Children.Add(t);
            }
            foreach (var p in a.Punkte) inhalt.Children.Add(KarteVon(new AmpelPunktVm(p)));
        }
        if (reiter.Abschnitte.Count == 0)
            inhalt.Children.Add(Zeile("keine Punkte", 18.5, Matt, FontWeights.Normal, new Thickness(0)));

        wurzel.Measure(new Size(Breite, double.PositiveInfinity));
        wurzel.Arrange(new Rect(wurzel.DesiredSize));
        wurzel.UpdateLayout();

        var w = wurzel.ActualWidth;
        var h = Math.Max(1, wurzel.ActualHeight);
        var faktor = Math.Max(1.0, Math.Min(1.5, Math.Sqrt(MaxPixel / (w * h))));
        var rtb = new RenderTargetBitmap((int)Math.Ceiling(w * faktor), (int)Math.Ceiling(h * faktor), 96 * faktor, 96 * faktor, PixelFormats.Pbgra32);
        rtb.Render(wurzel);
        // Deckend, ohne Alphakanal: manche Programme zeigen durchsichtige Bitmaps schwarz
        var bild = new FormatConvertedBitmap(rtb, PixelFormats.Bgr24, null, 0);
        bild.Freeze();
        return bild;
    }

    public static byte[] Png(BitmapSource bild)
    {
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(bild));
        using var ms = new MemoryStream();
        enc.Save(ms);
        return ms.ToArray();
    }

    private static TextBlock Zeile(string text, double groesse, Brush farbe, FontWeight gewicht, Thickness rand) =>
        new() { Text = text, FontSize = groesse, Foreground = farbe, FontWeight = gewicht, TextWrapping = TextWrapping.Wrap, Margin = rand };

    /// <summary>Karte wie im Fenster: farbiger Rand links, grosser Farbpunkt, Titel, Stand, Angaben.</summary>
    private static Border KarteVon(AmpelPunktVm p)
    {
        var texte = new StackPanel();
        texte.Children.Add(Zeile(p.Titel, 21, Text, FontWeights.SemiBold, new Thickness(0)));
        if (p.Stand.Length > 0) texte.Children.Add(Zeile(p.Stand, 18.5, Text, FontWeights.Normal, new Thickness(0, 2, 0, 0)));
        texte.Children.Add(Zeile(p.Meta, 15.5, Matt, FontWeights.Normal, new Thickness(0, 3, 0, 0)));
        Grid.SetColumn(texte, 1);

        var punkt = new Ellipse { Width = 32, Height = 32, Fill = p.Brush, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 1, 12, 0) };
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.Children.Add(punkt);
        grid.Children.Add(texte);

        return new Border
        {
            Background = Karte,
            CornerRadius = new CornerRadius(8),
            Margin = new Thickness(0, 0, 0, 6),
            BorderBrush = p.Brush,
            BorderThickness = new Thickness(5, 0, 0, 0),
            Padding = new Thickness(12, 8, 12, 8),
            Child = grid,
        };
    }
}
