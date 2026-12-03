using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading;
using System.Windows;
using AgentMonitor.Core;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

namespace AgentMonitor.App;

public partial class App : System.Windows.Application
{
    private const string MutexName = "AgentMonitor-1C6F2B7E-Einzelinstanz";
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunValue = "AgentMonitor";

    private Mutex? _mutex;
    private HookServer? _server;
    private Speech.SpeechService? _speech;
    private MonitorState? _state;
    private MainWindow? _window;
    private Forms.NotifyIcon? _tray;
    private MonitorSettings _settings = new();
    private Update.UpdateService? _update;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _mutex = new Mutex(initiallyOwned: true, MutexName, out var isNew);
        if (!isNew)
        {
            // Schon gestartet: still beenden, die laufende Instanz empfaengt weiter.
            Shutdown();
            return;
        }

        _settings = MonitorSettings.Load();
        if (!_settings.AutostartInitialized)
        {
            // Die Hooks melden Fehler, wenn der Monitor nicht laeuft; deshalb beim ersten Start Autostart ein.
            SetAutostart(true);
            _settings.AutostartInitialized = true;
            _settings.Save();
        }
        SoundEvents.Register();
        var state = new MonitorState { Estimator = MonitorSettings.LoadEstimator() };
        if (MonitorSettings.LoadPlan() is { } savedPlan) state.RestorePlan(savedPlan, DateTimeOffset.Now);
        if (MonitorSettings.LoadToday() is { } savedToday) state.RestoreToday(savedToday, DateTimeOffset.Now);
        _state = state;
        _server = new HookServer(state, _settings);
        _speech = new Speech.SpeechService(() => _settings.Speech);
        _server.Speech = _speech;
        await _server.StartAsync();

        _window = new MainWindow(state, _server, _settings);
        _window.MailRequested += () => ShowMail("mails");
        _window.AmpelRequested += ShowAmpel;
        // Auto-Update ueber GitHub Releases (seit 03.12.2026)
        _update = new Update.UpdateService(() => _settings.Update, _settings.Save, () => _settings.Port, state,
            () => _server?.LastEvent,
            () => _mail is { } m && (m.IsPolling || m.AnalyzingCardId is not null), // Abruf oder stille Analyse laeuft
            Dispatcher);
        _window.UpdateInfo = () => _update is null ? "" :
            "v" + _update.CurrentVersion + (_update.FooterHint.Length > 0 ? " · " + _update.FooterHint : "");
        CreateTray();
        StartMailWatcher();
        StartAmpel();
        _update.Notify += (title, text) => _tray?.ShowBalloonTip(8000, title, text, Forms.ToolTipIcon.Info);
        _update.ExitRequested += ExitApp;
        _update.Start();

        var startHidden = Array.Exists(e.Args, a => a.Equals("--hidden", StringComparison.OrdinalIgnoreCase));
        if (_settings.Mode == DisplayMode.Pinned || !startHidden) _window.ShowFromTray();
        if (_server.StartError is not null) _window.ShowFromTray();
        if (Array.Exists(e.Args, a => a.Equals("--mail", StringComparison.OrdinalIgnoreCase))) ShowMail("mails");
        if (Array.Exists(e.Args, a => a.Equals("--ampel", StringComparison.OrdinalIgnoreCase))) ShowAmpel();
    }

    // ------------------------------------------------------------------ Ampel (seit 03.12.2026)

    private Ampel.AmpelQuelle? _ampel;
    private Ampel.AmpelWindow? _ampelWindow;

    private void StartAmpel()
    {
        _ampel = new Ampel.AmpelQuelle(AgentMonitor.Core.Ampel.AmpelStore.StandardPfad, Dispatcher);
        _ampel.Changed += () => _window?.ShowAmpel(_ampel.Zustand);
        _ampel.Start();
    }

    private void ShowAmpel()
    {
        if (_ampel is null) return;
        _ampelWindow ??= new Ampel.AmpelWindow(_ampel, _settings);
        _ampelWindow.ShowAmpel();
    }

    // ------------------------------------------------------------------ Mail-Wächter (seit 26.11.2026)

    private AgentMonitor.Core.Mail.MailWatcher? _mail;
    private Mail.MailWindow? _mailWindow;
    private System.Windows.Threading.DispatcherTimer? _mailTimer;
    private string? _balloonCardId;

    private static string TemplatePath => System.IO.Path.Combine(AppContext.BaseDirectory, AgentMonitor.Core.Mail.AnalysisPrompt.TemplateFileName);

    private void StartMailWatcher()
    {
        try
        {
            if (!System.IO.File.Exists(TemplatePath))
                System.IO.File.WriteAllText(TemplatePath, AgentMonitor.Core.Mail.AnalysisPrompt.DefaultTemplate);
        }
        catch (Exception) { }

        _mail = new AgentMonitor.Core.Mail.MailWatcher(
            new Mail.OutlookMailSource(),
            new Mail.ClaudeRunner(),
            new AgentMonitor.Core.Mail.MailStore(AgentMonitor.Core.Mail.MailStore.DefaultRoot),
            () => _settings.Mail,
            template: () =>
            {
                try { return System.IO.File.Exists(TemplatePath) ? System.IO.File.ReadAllText(TemplatePath) : null; }
                catch (Exception) { return null; }
            },
            mcpConfig: () =>
            {
                var p = System.IO.Path.Combine(_settings.Mail.RepoPath, ".mcp.json");
                return System.IO.File.Exists(p) ? p : null;
            });
        _mail.CardReady += card => Dispatcher.BeginInvoke(() => NotifyCard(card));

        // Faelligkeit jede Minute pruefen; der erste Blick erst nach einer Minute (Monitor soll zuerst stehen).
        _mailTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
        _mailTimer.Tick += (_, _) =>
        {
            if (_mail is not null && !_mail.IsPolling && _mail.IsDue(DateTimeOffset.Now))
                System.Threading.Tasks.Task.Run(() => _mail.Poll());
            _mail?.ApplyPreparedFiles(); // Stand aus vorbereitet.json, auch wenn das Fenster zu ist
        };
        _mailTimer.Start();
    }

    private void NotifyCard(AgentMonitor.Core.Mail.MailCard card)
    {
        if (_settings.Sounds) SoundEvents.PlayMail();
        if (_tray is null) return;
        _balloonCardId = card.Id;
        var title = card.Status == AgentMonitor.Core.Mail.MailCardStatus.Failed ? "Mail-Analyse fehlgeschlagen" : "Neue Mail-Karte";
        var who = card.SenderName.Length > 0 ? card.SenderName : card.WatchedName;
        var text = $"{who}: {card.Subject}";
        _tray.ShowBalloonTip(8000, title, text.Length > 200 ? text[..200] : text, Forms.ToolTipIcon.Info);
    }

    private void ShowMail(string tab)
    {
        if (_mail is null) return;
        _mailWindow ??= new Mail.MailWindow(_mail, _settings, TemplatePath);
        _mailWindow.ShowTab(tab);
    }

    private void CreateTray()
    {
        var menu = new Forms.ContextMenuStrip();
        var show = new Forms.ToolStripMenuItem("Anzeigen", null, (_, _) => _window?.ShowFromTray());
        var popup = new Forms.ToolStripMenuItem("Aufpoppen beim Denken");
        var pinned = new Forms.ToolStripMenuItem("Immer offen");
        var topmost = new Forms.ToolStripMenuItem("Im Vordergrund") { CheckOnClick = true, Checked = _settings.Topmost };
        var autostart = new Forms.ToolStripMenuItem("Beim Anmelden starten") { CheckOnClick = true, Checked = IsAutostart() };
        var exit = new Forms.ToolStripMenuItem("Beenden", null, (_, _) => ExitApp());
        var size = new Forms.ToolStripMenuItem("Grösse");
        foreach (var pct in new[] { 100, 125, 150, 175, 200, 250 })
        {
            var item = new Forms.ToolStripMenuItem($"{pct} %") { Tag = pct / 100.0 };
            item.Click += (_, _) =>
            {
                _window?.ApplyScale((double)item.Tag!);
                _ampelWindow?.ApplyScale((double)item.Tag!);
            };
            size.DropDownItems.Add(item);
        }
        size.DropDownOpening += (_, _) =>
        {
            foreach (Forms.ToolStripMenuItem i in size.DropDownItems)
                i.Checked = Math.Abs((double)i.Tag! - _settings.Scale) < 0.05;
        };

        var sounds = new Forms.ToolStripMenuItem("Klänge") { CheckOnClick = true, Checked = _settings.Sounds };
        sounds.CheckedChanged += (_, _) => { _settings.Sounds = sounds.Checked; _settings.Save(); };
        var soundPick = new Forms.ToolStripMenuItem("Klänge auswählen …", null, (_, _) =>
        {
            // Systemsteuerung › Sound › Reiter „Sounds“; dort steht das Programm „Agenten-Monitor“.
            try { Process.Start(new ProcessStartInfo("control.exe", "mmsys.cpl,,2") { UseShellExecute = true }); }
            catch (Exception) { }
        });

        // Vorlesen der Antwort-Zusammenfassung (seit 27.11.2026, Wunsch des Auftraggebers)
        var speech = new Forms.ToolStripMenuItem("Vorlesen");
        var speechOn = new Forms.ToolStripMenuItem("Antwort vorlesen") { CheckOnClick = true, Checked = _settings.Speech.Enabled };
        speechOn.CheckedChanged += (_, _) => { _settings.Speech.Enabled = speechOn.Checked; _settings.Save(); };
        var speechInfo = new Forms.ToolStripMenuItem("Schlüssel: …") { Enabled = false };
        var speechKey = new Forms.ToolStripMenuItem("Neuen Schlüssel eintragen …", null, (_, _) =>
        {
            var raw = Microsoft.VisualBasic.Interaction.InputBox(
                "Neuen Schlüssel für den Sprachdienst tts.ingok.ch einfügen (er wird verschlüsselt gespeichert und nie angezeigt). Leer lassen = abbrechen.",
                "Agenten-Monitor: Sprachschlüssel", "");
            if (string.IsNullOrWhiteSpace(raw)) return;
            try { Speech.TtsKeyStore.Save(raw); _speech?.ResetVoiceFallback(); _speech?.Say("Der neue Schlüssel funktioniert."); }
            catch (Exception ex) { Forms.MessageBox.Show(ex.Message, "Agenten-Monitor"); }
        });
        var speechTest = new Forms.ToolStripMenuItem("Probe vorlesen", null, (_, _) =>
            _speech?.Say("Hallo. So klingt die Zusammenfassung am Ende einer Antwort."));
        var voiceHeader = new Forms.ToolStripMenuItem("Stimme:") { Enabled = false };
        speech.DropDownItems.AddRange(new Forms.ToolStripItem[]
        {
            speechOn, speechTest, new Forms.ToolStripSeparator(), voiceHeader, new Forms.ToolStripSeparator(), speechKey, speechInfo,
        });
        void AddVoices(System.Collections.Generic.IEnumerable<string> voices)
        {
            foreach (var old in speech.DropDownItems.OfType<Forms.ToolStripMenuItem>().Where(i => i.Tag is string).ToList())
                speech.DropDownItems.Remove(old);
            var at = speech.DropDownItems.IndexOf(voiceHeader) + 1;
            foreach (var v in voices.Concat(AgentMonitor.Core.Speech.SpeechSettings.KnownVoices).Append(_settings.Speech.Voice)
                         .Distinct(StringComparer.OrdinalIgnoreCase))
            {
                var item = new Forms.ToolStripMenuItem("  " + v)
                {
                    Tag = v,
                    Checked = v.Equals(_settings.Speech.Voice, StringComparison.OrdinalIgnoreCase),
                };
                item.Click += (_, _) =>
                {
                    _settings.Speech.Voice = (string)item.Tag!;
                    _settings.Save();
                    _speech?.ResetVoiceFallback();
                };
                speech.DropDownItems.Insert(at++, item);
            }
        }
        AddVoices(Array.Empty<string>());
        speech.DropDownOpening += async (_, _) =>
        {
            speechOn.Checked = _settings.Speech.Enabled;
            var key = Speech.TtsKeyStore.Load() is null ? "keiner (Windows-Stimme)" : "aus " + Speech.TtsKeyStore.Source;
            var err = _speech?.LastError is { } e2 ? " · " + (e2.Length > 80 ? e2[..80] + " …" : e2) : "";
            speechInfo.Text = "Schlüssel: " + key + err;
            AddVoices(Array.Empty<string>());
            if (_speech is not null)
            {
                var voices = await _speech.VoicesAsync();
                AddVoices(voices);
            }
        };

        // Tageszusammenfassung (nur Anzeige) und Aufraeumen (Wunsch des Auftraggebers 20.11.)
        var today = new Forms.ToolStripMenuItem("Heute") { Enabled = false };
        var clean = new Forms.ToolStripMenuItem("Erledigtes aufräumen", null, (_, _) => _window?.CleanUp());

        var finished = new Forms.ToolStripMenuItem("Fertige Aktionen");
        foreach (var (label, mode) in new[]
                 {
                     ("einzeln zeigen", FinishedDisplay.All),
                     ("zusammenfassen (letzte zwei einzeln)", FinishedDisplay.Compact),
                     ("nur laufende zeigen", FinishedDisplay.RunningOnly),
                 })
        {
            var item = new Forms.ToolStripMenuItem(label) { Tag = mode };
            item.Click += (_, _) => _window?.SetFinishedDisplay((FinishedDisplay)item.Tag!);
            finished.DropDownItems.Add(item);
        }
        finished.DropDownItems.Add(new Forms.ToolStripSeparator());
        foreach (var (label, minutes) in new[] { ("ausblenden nach 1 Minute", 1), ("ausblenden nach 2 Minuten", 2),
                     ("ausblenden nach 5 Minuten", 5), ("ausblenden nach 15 Minuten", 15), ("nie ausblenden", 0) })
        {
            var item = new Forms.ToolStripMenuItem(label) { Tag = minutes };
            item.Click += (_, _) => _window?.SetFinishedRetention((int)item.Tag!);
            finished.DropDownItems.Add(item);
        }
        finished.DropDownOpening += (_, _) =>
        {
            foreach (var i in finished.DropDownItems.OfType<Forms.ToolStripMenuItem>())
                i.Checked = i.Tag switch
                {
                    FinishedDisplay m => m == _settings.FinishedDisplay,
                    int min => min == _settings.FinishedRetentionMinutes,
                    _ => false,
                };
        };

        popup.Click += (_, _) => _window?.SetMode(DisplayMode.Popup);
        pinned.Click += (_, _) => _window?.SetMode(DisplayMode.Pinned);
        topmost.CheckedChanged += (_, _) => _window?.SetTopmost(topmost.Checked);
        autostart.CheckedChanged += (_, _) => SetAutostart(autostart.Checked);
        menu.Opening += (_, _) =>
        {
            popup.Checked = _settings.Mode == DisplayMode.Popup;
            pinned.Checked = _settings.Mode == DisplayMode.Pinned;
            today.Text = _window?.TodayText(DateTimeOffset.Now) ?? "Heute";
        };

        // Mail-Wächter (seit 26.11.2026)
        var mailOpen = new Forms.ToolStripMenuItem("Mail-Wächter …", null, (_, _) => ShowMail("mails"));
        var mailPoll = new Forms.ToolStripMenuItem("Mails jetzt abrufen", null, (_, _) =>
        {
            ShowMail("mails");
            _mailWindow?.TriggerPoll();
        });

        // Ampel (seit 03.12.2026)
        var ampelOpen = new Forms.ToolStripMenuItem("Ampel …", null, (_, _) => ShowAmpel());

        // Auto-Update ueber GitHub Releases (seit 03.12.2026)
        var update = new Forms.ToolStripMenuItem("Update");
        var updVersion = new Forms.ToolStripMenuItem("Version …") { Enabled = false };
        var updStatus = new Forms.ToolStripMenuItem("…") { Enabled = false };
        var updCheckNow = new Forms.ToolStripMenuItem("Nach Updates suchen", null, async (_, _) =>
        {
            if (_update is not null) await _update.CheckNowAsync();
        });
        var updInstall = new Forms.ToolStripMenuItem("Jetzt installieren", null, async (_, _) =>
        {
            if (_update is not null) await _update.InstallNowAsync();
        });
        var updAuto = new Forms.ToolStripMenuItem("Automatisch prüfen (alle 6 Stunden)") { CheckOnClick = true, Checked = _settings.Update.Check };
        updAuto.CheckedChanged += (_, _) => _update?.SetCheck(updAuto.Checked);
        var updAutoInstall = new Forms.ToolStripMenuItem("Automatisch installieren, wenn keine Sitzung arbeitet") { CheckOnClick = true, Checked = _settings.Update.AutoInstall };
        updAutoInstall.CheckedChanged += (_, _) => _update?.SetAutoInstall(updAutoInstall.Checked);
        update.DropDownItems.AddRange(new Forms.ToolStripItem[]
        {
            updVersion, updStatus, new Forms.ToolStripSeparator(), updCheckNow, updInstall, new Forms.ToolStripSeparator(), updAuto, updAutoInstall,
        });
        update.DropDownOpening += (_, _) =>
        {
            if (_update is null) return;
            updVersion.Text = "Version " + _update.CurrentDisplay;
            updStatus.Text = _update.Status.Length > 110 ? _update.Status[..110] + " …" : _update.Status;
            updInstall.Text = _update.Available is { } r ? $"Update {r.Version} jetzt installieren" : "Jetzt installieren";
            updInstall.Enabled = _update.Available is not null && _update.IsInstalledCopy;
            updAuto.Checked = _settings.Update.Check;
            updAutoInstall.Checked = _settings.Update.AutoInstall;
        };

        menu.Items.AddRange(new Forms.ToolStripItem[]
        {
            today, new Forms.ToolStripSeparator(),
            show, clean, new Forms.ToolStripSeparator(), ampelOpen, mailOpen, mailPoll, new Forms.ToolStripSeparator(),
            popup, pinned, size, topmost, finished, new Forms.ToolStripSeparator(),
            sounds, soundPick, speech, new Forms.ToolStripSeparator(), autostart, update, new Forms.ToolStripSeparator(), exit,
        });

        // Menue selbst gut lesbar.
        menu.Font = new Font("Segoe UI", 11f);

        _tray = new Forms.NotifyIcon
        {
            Icon = MakeIcon(),
            Text = "Agenten-Monitor",
            Visible = true,
            ContextMenuStrip = menu,
        };
        _tray.MouseClick += (_, args) =>
        {
            if (args.Button == Forms.MouseButtons.Left) _window?.ShowFromTray();
        };
        _tray.BalloonTipClicked += (_, _) =>
        {
            if (_balloonCardId is not null) ShowMail("mails");
        };

        // Kurzstand im Tooltip des Tray-Symbols (Windows erlaubt hoechstens 127 Zeichen).
        _trayTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _trayTimer.Tick += (_, _) =>
        {
            if (_tray is null || _window is null) return;
            var text = _window.StatusText.Length == 0 ? "Agenten-Monitor" : $"Agenten-Monitor · {_window.StatusText}";
            _tray.Text = text.Length <= 127 ? text : text[..127];
        };
        _trayTimer.Start();
    }

    private System.Windows.Threading.DispatcherTimer? _trayTimer;

    /// <summary>Ein schlichtes Tray-Symbol: violetter Punkt mit blauem Ring, ohne Bilddatei.</summary>
    private static Icon MakeIcon()
    {
        using var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            using var ring = new Pen(Color.FromArgb(0x60, 0xA5, 0xFA), 4);
            g.DrawEllipse(ring, 3, 3, 26, 26);
            using var dot = new SolidBrush(Color.FromArgb(0xA7, 0x8B, 0xFA));
            g.FillEllipse(dot, 10, 10, 12, 12);
        }
        return Icon.FromHandle(bmp.GetHicon());
    }

    private static bool IsAutostart()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue(RunValue) is string;
    }

    private static void SetAutostart(bool on)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
        if (key is null) return;
        if (on)
        {
            var exe = Environment.ProcessPath ?? Process.GetCurrentProcess().MainModule?.FileName;
            if (exe is not null) key.SetValue(RunValue, $"\"{exe}\" --hidden");
        }
        else
        {
            key.DeleteValue(RunValue, throwOnMissingValue: false);
        }
    }

    private async void ExitApp()
    {
        if (_window is not null)
        {
            _window.AllowClose = true;
            _window.Close();
        }
        _mailTimer?.Stop();
        _update?.Dispose();
        _ampel?.Dispose();
        if (_ampelWindow is not null)
        {
            _ampelWindow.AllowClose = true;
            _ampelWindow.Close();
        }
        if (_mailWindow is not null)
        {
            _mailWindow.AllowClose = true;
            _mailWindow.Close();
        }
        if (_tray is not null)
        {
            _tray.Visible = false;
            _tray.Dispose();
        }
        if (_server is not null) await _server.DisposeAsync();
        _speech?.Dispose();
        _trayTimer?.Stop();
        if (_state is not null)
        {
            MonitorSettings.SaveEstimator(_state.Estimator);
            MonitorSettings.SaveToday(_state.Today(DateTimeOffset.Now));
        }
        _mutex?.ReleaseMutex();
        Shutdown();
    }
}
