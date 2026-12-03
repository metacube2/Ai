using System;
using System.IO;
using System.Windows.Threading;
using AgentMonitor.Core.Ampel;

namespace AgentMonitor.App.Ampel;

/// <summary>
/// Haelt den Stand von ampel.json und laedt neu, sobald sich die Datei aendert (seit 03.12.2026).
/// Gehoert der App, nicht dem Fenster: der Kopfzeilenknopf zeigt die Summen auch bei geschlossenem Fenster.
/// </summary>
public sealed class AmpelQuelle : IDisposable
{
    private readonly string _pfad;
    private readonly Dispatcher _dispatcher;
    private readonly DispatcherTimer _entprellen;
    private readonly DispatcherTimer _sicherheit;
    private FileSystemWatcher? _watcher;
    private DateTime _letzteZeit = DateTime.MinValue;
    private long _letzteGroesse = -1;

    public AmpelZustand Zustand { get; } = new();
    public string Pfad => _pfad;
    public DateTime? GeladenUm { get; private set; }

    /// <summary>Auf dem UI-Thread nach jedem Neuladen.</summary>
    public event Action? Changed;

    public AmpelQuelle(string pfad, Dispatcher dispatcher)
    {
        _pfad = pfad;
        _dispatcher = dispatcher;
        // Kurz entprellen: atomares Ersetzen meldet mehrere Ereignisse hintereinander.
        _entprellen = new DispatcherTimer(TimeSpan.FromMilliseconds(300), DispatcherPriority.Background, (_, _) =>
        {
            _entprellen!.Stop();
            Neuladen();
        }, dispatcher);
        _entprellen.Stop();
        // FileSystemWatcher kann Ereignisse verlieren (Pufferueberlauf, Ordner neu angelegt): alle 30 s Zeit und Groesse vergleichen.
        _sicherheit = new DispatcherTimer(TimeSpan.FromSeconds(30), DispatcherPriority.Background, (_, _) =>
        {
            if (_watcher is null) Beobachten();
            if (DateiStempel() != (_letzteZeit, _letzteGroesse)) Neuladen();
        }, dispatcher);
    }

    public void Start()
    {
        Beobachten();
        Neuladen();
        _sicherheit.Start();
    }

    private void Beobachten()
    {
        try
        {
            var ordner = Path.GetDirectoryName(_pfad)!;
            Directory.CreateDirectory(ordner); // ohne Ordner wirft der Watcher
            var w = new FileSystemWatcher(ordner, Path.GetFileName(_pfad))
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size | NotifyFilters.CreationTime,
                IncludeSubdirectories = false,
            };
            w.Changed += (_, _) => Anstossen();
            w.Created += (_, _) => Anstossen();
            w.Deleted += (_, _) => Anstossen();
            w.Renamed += (_, _) => Anstossen();
            w.Error += (_, _) => Anstossen();
            w.EnableRaisingEvents = true;
            _watcher = w;
        }
        catch (Exception)
        {
            _watcher = null; // naechster Versuch im Sicherheitstakt
        }
    }

    private void Anstossen() => _dispatcher.BeginInvoke(() =>
    {
        _entprellen.Stop();
        _entprellen.Start();
    });

    private (DateTime, long) DateiStempel()
    {
        try
        {
            var fi = new FileInfo(_pfad);
            return fi.Exists ? (fi.LastWriteTimeUtc, fi.Length) : (DateTime.MinValue, -1);
        }
        catch (Exception)
        {
            return (DateTime.MinValue, -1);
        }
    }

    /// <summary>Laedt sofort (Knopf „Neu laden“, Start). Gesperrte Datei: AmpelStore versucht mehrmals.</summary>
    public void Neuladen()
    {
        (_letzteZeit, _letzteGroesse) = DateiStempel();
        Zustand.Uebernehmen(AmpelStore.Laden(_pfad));
        GeladenUm = DateTime.Now;
        Changed?.Invoke();
    }

    public void Dispose()
    {
        _entprellen.Stop();
        _sicherheit.Stop();
        _watcher?.Dispose();
    }
}
