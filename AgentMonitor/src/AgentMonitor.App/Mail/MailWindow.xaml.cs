using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using AgentMonitor.Core.Mail;

namespace AgentMonitor.App.Mail;

/// <summary>
/// Fenster des Mail-Wächters: Karten, Antwort-Warteschlange und Einstellungen.
/// Der Monitor sendet nie (Entscheid des Auftraggebers 26.11.2026): Antworten werden nur als Entwurf gespeichert.
/// </summary>
public partial class MailWindow : Window
{
    private readonly MailWatcher _watcher;
    private readonly MonitorSettings _settings;
    private readonly string _templatePath;
    private readonly ObservableCollection<MailCardVm> _cards = new();
    private readonly ObservableCollection<ReplyVm> _replies = new();
    private readonly ObservableCollection<DraftVm> _drafts = new();
    private ObservableCollection<MailSenderEntry> _senders = new();
    private readonly DispatcherTimer _timer;
    private int _tick;

    public MailWindow(MailWatcher watcher, MonitorSettings settings, string templatePath)
    {
        _watcher = watcher;
        _settings = settings;
        _templatePath = templatePath;
        InitializeComponent();
        CardList.ItemsSource = _cards;
        ReplyList.ItemsSource = _replies;
        DraftList.ItemsSource = _drafts;
        ApplyScale(settings.Scale);
        LoadSettingsIntoForm();
        _watcher.Changed += OnChanged;
        _timer = new DispatcherTimer(TimeSpan.FromSeconds(1), DispatcherPriority.Background, (_, _) =>
        {
            UpdateStatus();
            // Alle 5 s nachsehen, ob die Sitzung fuer Outlook im Web vorbereitet.json geschrieben hat.
            if (++_tick % 5 == 0 && IsVisible) _watcher.ApplyPreparedFiles();
        }, Dispatcher);
        _timer.Start();
        Refresh();
    }

    public bool AllowClose { get; set; }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        // Schliessen = ausblenden, der Wächter laeuft im Monitor weiter.
        if (!AllowClose)
        {
            e.Cancel = true;
            Hide();
            return;
        }
        _watcher.Changed -= OnChanged;
        _timer.Stop();
        base.OnClosing(e);
    }

    public void ShowTab(string tab)
    {
        if (tab == "settings") TabSettings.IsChecked = true;
        else if (tab == "replies") TabReplies.IsChecked = true;
        else TabMails.IsChecked = true;
        Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
    }

    private void OnChanged() => Dispatcher.BeginInvoke(Refresh);

    // ------------------------------------------------------------------ Anzeige

    private void Refresh()
    {
        var cards = _watcher.Cards;
        CollectionSync.Sync(_cards, cards, c => c.Id, vm => vm.Id, c => new MailCardVm(c), (vm, c) => vm.Update(c));
        NoCards.Visibility = cards.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        var replies = _watcher.Replies.Where(r => r.State == ReplyState.Open).ToList();
        CollectionSync.Sync(_replies, replies, r => r.Id, vm => vm.Id, r => new ReplyVm(r, _watcher), (vm, r) => vm.Update(r));
        NoReplies.Visibility = replies.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        var allDrafts = _watcher.Drafts;
        var shown = DraftFilterAll.IsChecked == true ? allDrafts : allDrafts.Where(d => d.IsOpen).ToList();
        CollectionSync.Sync(_drafts, shown, d => d.Id, vm => vm.Id, d => new DraftVm(d), (vm, d) => vm.Update(d));
        NoDrafts.Visibility = shown.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        RegisterError.Text = _watcher.RegisterError ?? "";
        RegisterError.Visibility = _watcher.RegisterError is null ? Visibility.Collapsed : Visibility.Visible;
        var pending = _watcher.PendingForOrder;
        PrepareOwaButton.Content = pending > 0 ? $"Alle Entwürfe in Outlook Web vorbereiten ({pending})" : "Alle Entwürfe in Outlook Web vorbereiten";

        var openCount = replies.Count + allDrafts.Count(d => d.IsOpen);
        TabReplies.Content = openCount > 0 ? $"Antworten ({openCount})" : "Antworten";
        TabMails.Content = cards.Count > 0 ? $"Mails ({cards.Count})" : "Mails";
        UpdateStatus();
    }

    private void UpdateStatus()
    {
        var r = _watcher.LastResult;
        var last = _watcher.LastPoll;
        PollStatus.Text = _watcher.IsPolling
            ? "Abruf läuft …"
            : r is not null
                ? $"Letzter Abruf {r.At.LocalDateTime:HH:mm}: {(r.SourceAvailable ? r.Message : "⚠ " + r.Message)}"
                : last is { } l ? $"Letzter Abruf {l.LocalDateTime:dd.MM. HH:mm}" : "Noch kein Abruf.";
        if (!_settings.Mail.Enabled) PollStatus.Text += " · Wächter ausgeschaltet";
        else if (last is { } lp) PollStatus.Text += $" · nächster etwa {(lp + _settings.Mail.Interval).LocalDateTime:HH:mm}";

        AnalysisStatus.Text = _watcher.AnalyzingSince is { } since
            ? $"Analyse läuft seit {Format.Duration(DateTimeOffset.Now - since)} (Zeitlimit {_settings.Mail.AnalysisTimeoutMinutes} min)"
            : "";
        PollButton.IsEnabled = !_watcher.IsPolling;
    }

    // ------------------------------------------------------------------ Bedienung oben

    private void Poll_Click(object sender, RoutedEventArgs e) => TriggerPoll();

    /// <summary>„Jetzt abrufen“ (Knopf, Tray). Laeuft im Hintergrund.</summary>
    public void TriggerPoll()
    {
        PollButton.IsEnabled = false;
        PollStatus.Text = "Abruf läuft …";
        System.Threading.Tasks.Task.Run(() => _watcher.Poll());
    }

    private void Tab_Checked(object sender, RoutedEventArgs e)
    {
        if (MailsPanel is null) return; // waehrend InitializeComponent
        MailsPanel.Visibility = TabMails.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        RepliesPanel.Visibility = TabReplies.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        SettingsPanel.Visibility = TabSettings.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        if (TabSettings.IsChecked == true) LoadSettingsIntoForm();
    }

    // ------------------------------------------------------------------ Karten

    private static MailCardVm? CardOf(object sender) => (sender as FrameworkElement)?.DataContext as MailCardVm;

    private void CopyDraft_Click(object sender, RoutedEventArgs e)
    {
        if (CardOf(sender) is not { HasDraft: true } c) return;
        try { Clipboard.SetText(c.Draft); }
        catch (Exception) { MessageBox.Show(this, "Zwischenablage belegt, bitte nochmals.", "Mail-Wächter"); }
    }

    private void StartSession_Click(object sender, RoutedEventArgs e)
    {
        if (CardOf(sender) is not { } c) return;
        StartClaude(AnalysisPrompt.SessionStart(_watcher.FolderOf(c.Card)));
    }

    /// <summary>Neues Konsolenfenster mit interaktivem claude im Repo; der Startauftrag ist cmd-sicher.</summary>
    private void StartClaude(string prompt)
    {
        try
        {
            Process.Start(new ProcessStartInfo("cmd.exe", $"/k claude \"{prompt}\"")
            {
                UseShellExecute = true,
                WorkingDirectory = _settings.Mail.RepoPath,
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Claude-Sitzung liess sich nicht starten: " + ex.Message, "Mail-Wächter");
        }
    }

    private void OpenFolder_Click(object sender, RoutedEventArgs e)
    {
        if (CardOf(sender) is { } c) OpenFolder(_watcher.FolderOf(c.Card));
    }

    private void Retry_Click(object sender, RoutedEventArgs e)
    {
        if (CardOf(sender) is { } c) _watcher.Enqueue(c.Id);
    }

    private void Dismiss_Click(object sender, RoutedEventArgs e)
    {
        if (CardOf(sender) is { } c) _watcher.Dismiss(c.Id);
    }

    private static void OpenFolder(string path)
    {
        try
        {
            if (Directory.Exists(path)) Process.Start(new ProcessStartInfo("explorer.exe", $"\"{path}\"") { UseShellExecute = true });
        }
        catch (Exception) { }
    }

    // ------------------------------------------------------------------ Antworten (nur Entwuerfe, nie senden)

    private static ReplyVm? ReplyOf(object sender) => (sender as FrameworkElement)?.DataContext as ReplyVm;
    private static DraftVm? DraftOf(object sender) => (sender as FrameworkElement)?.DataContext as DraftVm;

    private void OpenReplyFolder_Click(object sender, RoutedEventArgs e)
    {
        if (ReplyOf(sender) is { } r) OpenFolder(Path.Combine(MailStore.DefaultRoot, r.Folder));
    }

    private void RemoveReply_Click(object sender, RoutedEventArgs e)
    {
        if (ReplyOf(sender) is { } r) _watcher.RemoveReply(r.Id);
    }

    private void DraftFilter_Checked(object sender, RoutedEventArgs e)
    {
        if (DraftList is not null) Refresh();
    }

    /// <summary>
    /// „In Outlook öffnen“: die .eml mit dem Standardprogramm oeffnen und „in Outlook geöffnet“ setzen
    /// (das neue Outlook legt dabei sofort einen Entwurf an; der Chrome-Lauf nimmt den Eintrag danach nie mehr).
    /// </summary>
    private void OpenDraft_Click(object sender, RoutedEventArgs e)
    {
        if (DraftOf(sender) is not { } d) return;
        try
        {
            if (!File.Exists(d.EmlPath))
            {
                DraftStatus.Text = "Entwurfsdatei fehlt: " + d.EmlPath;
                return;
            }
            _watcher.SetDraftStatus(d.Id, AgentMonitor.Core.Mail.DraftStatus.OpenedInOutlook);
            Process.Start(new ProcessStartInfo(d.EmlPath) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            DraftStatus.Text = "Entwurf liess sich nicht öffnen: " + ex.Message;
        }
    }

    /// <summary>„Erledigt“: vom Benutzer von Hand, wenn gesendet oder verworfen.</summary>
    private void DraftDone_Click(object sender, RoutedEventArgs e)
    {
        if (DraftOf(sender) is { } d) _watcher.SetDraftStatus(d.Id, AgentMonitor.Core.Mail.DraftStatus.Done);
    }

    private void OpenDraftFolder_Click(object sender, RoutedEventArgs e)
    {
        if (DraftOf(sender) is { } d && Path.GetDirectoryName(d.EmlPath) is { } dir) OpenFolder(dir);
    }

    /// <summary>„Angehakte als Entwurf speichern“: .eml und .json je Vorschlag, Eintrag im Register; sendet nichts.</summary>
    private void SaveDrafts_Click(object sender, RoutedEventArgs e)
    {
        Keyboard.ClearFocus(); // offene Eingaben (LostFocus) uebernehmen
        foreach (var vm in _replies) vm.Push();
        if (ReplyQueue.Checked(_watcher.Replies).Count == 0)
        {
            DraftStatus.Text = "Nichts angehakt.";
            return;
        }
        var results = _watcher.SaveDrafts();
        var ok = results.Count(x => x.Draft is not null);
        var failed = results.Count - ok;
        DraftStatus.Text = $"{ok} Entwurf/Entwürfe gespeichert{(failed > 0 ? $", {failed} mit Fehler (siehe Vorschlag)" : "")}.";
        Refresh();
    }

    /// <summary>Pfad der Auftragsdatei fuer den Chrome-Lauf (neben der App).</summary>
    public static string PrepareTaskPath => Path.Combine(AppContext.BaseDirectory, DraftRegister.TaskFileName);

    /// <summary>
    /// „Alle Entwürfe in Outlook Web vorbereiten“: auftrag.json mit allen Eintraegen „eml gespeichert“ (nie „geöffnet“
    /// oder „vorbereitet“), dann sichtbares, interaktives claude mit Auftragsdatei.
    /// </summary>
    private void PrepareOwa_Click(object sender, RoutedEventArgs e)
    {
        var count = _watcher.PendingForOrder;
        if (count == 0)
        {
            DraftStatus.Text = "Keine Entwürfe mit „eml gespeichert“, nichts vorzubereiten.";
            return;
        }
        var ok = MessageBox.Show(this,
            $"Ein Terminal mit claude öffnen, das {count} Entwurf/Entwürfe (Status „eml gespeichert“) mit Claude in Chrome " +
            "in Outlook im Web als Antwort-Entwurf mit Kategorie „Agent-Entwurf“ anlegt?" + Environment.NewLine + Environment.NewLine +
            "Es klickt nie auf Senden. Du siehst die Sitzung und kannst sie jederzeit abbrechen.",
            "Entwürfe in Outlook Web vorbereiten", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No);
        if (ok != MessageBoxResult.Yes) return;
        (string orderPath, int count)? order;
        try
        {
            order = _watcher.WriteOrder(PrepareTaskPath);
        }
        catch (Exception ex)
        {
            DraftStatus.Text = "Auftrag liess sich nicht schreiben: " + ex.Message;
            return;
        }
        if (order is null)
        {
            DraftStatus.Text = "Nichts vorzubereiten.";
            return;
        }
        StartClaude(DraftRegister.SessionStart(PrepareTaskPath));
        DraftStatus.Text = $"Sitzung gestartet ({order.Value.count} Einträge); der Stand kommt über vorbereitet.json zurück.";
    }

    // ------------------------------------------------------------------ Einstellungen

    private void LoadSettingsIntoForm()
    {
        var m = _settings.Mail;
        SetEnabled.IsChecked = m.Enabled;
        SetInterval.Text = m.IntervalMinutes.ToString();
        SetTimeout.Text = m.AnalysisTimeoutMinutes.ToString();
        SetT76.IsChecked = m.AllowT76Read;
        SetP76.IsChecked = m.AllowP76Read;
        SetDraft.IsChecked = m.DraftReply;
        SetRepo.Text = m.RepoPath;
        _senders = new ObservableCollection<MailSenderEntry>(m.Senders.Select(s => s.Clone()));
        SenderList.ItemsSource = _senders;
        SettingsStatus.Text = "";
    }

    private void AddSender_Click(object sender, RoutedEventArgs e) =>
        _senders.Add(new MailSenderEntry { Name = "", Address = "", Enabled = true });

    private void RemoveSender_Click(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is MailSenderEntry s) _senders.Remove(s);
    }

    private void SaveSettings_Click(object sender, RoutedEventArgs e)
    {
        Keyboard.ClearFocus(); // TextBox-Bindungen uebernehmen
        if (!int.TryParse(SetInterval.Text.Trim(), out var interval) || interval < 1 || interval > 1440)
        {
            SettingsStatus.Text = "Intervall: ganze Minuten von 1 bis 1440.";
            return;
        }
        if (!int.TryParse(SetTimeout.Text.Trim(), out var timeout) || timeout < 1 || timeout > 120)
        {
            SettingsStatus.Text = "Zeitlimit: ganze Minuten von 1 bis 120.";
            return;
        }
        var senders = _senders
            .Select(s => new MailSenderEntry { Name = s.Name.Trim(), Address = SenderFilter.Normalize(s.Address), Enabled = s.Enabled })
            .Where(s => s.Address.Length > 0)
            .ToList();
        if (senders.Any(s => !SenderFilter.LooksLikeSmtp(s.Address)))
        {
            SettingsStatus.Text = "Jede Adresse braucht die Form name@firma.com.";
            return;
        }
        var m = _settings.Mail.Clone();
        m.Enabled = SetEnabled.IsChecked == true;
        m.IntervalMinutes = interval;
        m.AnalysisTimeoutMinutes = timeout;
        m.AllowT76Read = SetT76.IsChecked == true;
        m.AllowP76Read = SetP76.IsChecked == true;
        m.DraftReply = SetDraft.IsChecked == true;
        m.RepoPath = SetRepo.Text.Trim().Length > 0 ? SetRepo.Text.Trim() : MailWatchSettings.DefaultRepo;
        m.Senders = senders;
        _settings.Mail = m;
        _settings.Save();
        LoadSettingsIntoForm();
        SettingsStatus.Text = $"gespeichert {DateTime.Now:HH:mm:ss}";
        UpdateStatus();
    }

    private void OpenTemplate_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!File.Exists(_templatePath)) File.WriteAllText(_templatePath, AnalysisPrompt.DefaultTemplate);
            Process.Start(new ProcessStartInfo("notepad.exe", $"\"{_templatePath}\"") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            SettingsStatus.Text = "Vorlage nicht zu öffnen: " + ex.Message;
        }
    }

    // ------------------------------------------------------------------ Grösse

    public void ApplyScale(double scale)
    {
        scale = Math.Round(Math.Clamp(scale, MonitorSettings.MinScale, MonitorSettings.MaxScale), 2);
        Zoom.ScaleX = Zoom.ScaleY = scale;
    }

    private double _scale = 0;

    private void Window_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if ((Keyboard.Modifiers & ModifierKeys.Control) == 0) return;
        if (_scale == 0) _scale = Zoom.ScaleX;
        _scale = Math.Clamp(_scale + (e.Delta > 0 ? 0.1 : -0.1), MonitorSettings.MinScale, MonitorSettings.MaxScale);
        ApplyScale(_scale);
        e.Handled = true;
    }
}

// ====================================================================== Anzeigemodelle

public sealed class MailCardVm : Observable
{
    public string Id { get; }
    public MailCard Card { get; private set; }

    public MailCardVm(MailCard c)
    {
        Id = c.Id;
        Card = c;
        Update(c);
    }

    private string _subject = "", _time = "", _from = "", _status = "", _sapTitle = "", _sapReason = "", _summary = "",
        _steps = "", _docs = "", _questions = "", _draft = "", _retry = "";
    private Brush _statusBrush = Brushes.Gray, _sapBrush = Brushes.Gray;
    private bool _hasAnalysis, _canRetry;

    public string Subject { get => _subject; private set => Set(ref _subject, value); }
    public string Time { get => _time; private set => Set(ref _time, value); }
    public string From { get => _from; private set => Set(ref _from, value); }
    public string StatusText { get => _status; private set { Set(ref _status, value); RaiseChanged(nameof(HasStatus)); } }
    public bool HasStatus => StatusText.Length > 0;
    public Brush StatusBrush { get => _statusBrush; private set => Set(ref _statusBrush, value); }
    public bool HasAnalysis { get => _hasAnalysis; private set => Set(ref _hasAnalysis, value); }
    public string SapTitle { get => _sapTitle; private set => Set(ref _sapTitle, value); }
    public string SapReason { get => _sapReason; private set => Set(ref _sapReason, value); }
    public Brush SapBrush { get => _sapBrush; private set => Set(ref _sapBrush, value); }
    public string Summary { get => _summary; private set => Set(ref _summary, value); }
    public string Steps { get => _steps; private set { Set(ref _steps, value); RaiseChanged(nameof(HasSteps)); } }
    public bool HasSteps => Steps.Length > 0;
    public string Docs { get => _docs; private set { Set(ref _docs, value); RaiseChanged(nameof(HasDocs)); } }
    public bool HasDocs => Docs.Length > 0;
    public string Questions { get => _questions; private set { Set(ref _questions, value); RaiseChanged(nameof(HasQuestions)); } }
    public bool HasQuestions => Questions.Length > 0;
    public string Draft { get => _draft; private set { Set(ref _draft, value); RaiseChanged(nameof(HasDraft)); } }
    public bool HasDraft => Draft.Length > 0;
    public bool CanRetry { get => _canRetry; private set => Set(ref _canRetry, value); }
    public string RetryText { get => _retry; private set => Set(ref _retry, value); }

    internal static readonly Brush Green = Frozen("#34D399"), Orange = Frozen("#FBBF24"), Red = Frozen("#F87171"),
        Blue = Frozen("#60A5FA"), Muted = Frozen("#9A9DA8");

    private static Brush Frozen(string hex)
    {
        var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        b.Freeze();
        return b;
    }

    public void Update(MailCard c)
    {
        Card = c;
        Subject = c.Subject.Length > 0 ? c.Subject : "(ohne Betreff)";
        var local = c.Received.LocalDateTime;
        Time = local.Date == DateTime.Today ? local.ToString("HH:mm") : local.ToString("dd.MM. HH:mm");
        var name = c.SenderName.Length > 0 ? c.SenderName : c.WatchedName;
        From = $"von {name} <{c.SenderAddress}>{(c.AttachmentCount > 0 ? $" · {c.AttachmentCount} Anhang/Anhänge gespeichert" : "")}" +
               (c.TextBlocked ? " · Text in Outlook für Programme gesperrt, Analyse liest ihn über M365" : "");

        (StatusText, StatusBrush) = c.Status switch
        {
            MailCardStatus.Queued => ("Analyse wartet …", Blue),
            MailCardStatus.Analyzing => ("Analyse läuft …", Blue),
            MailCardStatus.Failed => ("Analyse fehlgeschlagen: " + (c.Error ?? "unbekannt"), Red),
            MailCardStatus.NotAnalyzed => ("Abgelegt, nicht analysiert (älter als die neueste Mail beim ersten Abruf).", Muted),
            _ => ("", Muted),
        };
        CanRetry = c.Status is MailCardStatus.Failed or MailCardStatus.NotAnalyzed;
        RetryText = c.Status == MailCardStatus.Failed ? "Erneut analysieren" : "Analysieren";

        var a = c.Analysis;
        HasAnalysis = a is not null && c.Status == MailCardStatus.Analyzed;
        if (a is null)
        {
            Summary = Steps = Docs = Questions = Draft = SapTitle = SapReason = "";
            return;
        }
        (SapTitle, SapBrush) = a.Sap switch
        {
            SapNeed.T76 => ("SAP nötig: T76 · Bitte SAP T76 öffnen", Orange),
            SapNeed.P76 => ("SAP nötig: P76 · Bitte SAP P76 öffnen", Red),
            _ => ("SAP nötig: keins", Green),
        };
        SapReason = a.SapGrund;
        Summary = (a.Thema.Length > 0 ? a.Thema + ": " : "") + a.Kurzfassung;
        Steps = string.Join(Environment.NewLine, a.NaechsteSchritte.Select(s => "• " + s));
        Docs = string.Join(Environment.NewLine, a.DokuTreffer.Select(d => d.Abschnitt.Length > 0 ? $"{d.Datei} › {d.Abschnitt}" : d.Datei));
        Questions = string.Join(Environment.NewLine, a.OffeneFragen.Select(s => "• " + s));
        Draft = a.AntwortEntwurf ?? "";
    }
}

public sealed class ReplyVm : Observable
{
    private readonly MailWatcher _watcher;
    public string Id { get; }
    public string Folder { get; }

    private bool _checked;
    private string _body, _error = "", _subject = "", _to = "";

    public ReplyVm(ReplyEntry r, MailWatcher watcher)
    {
        _watcher = watcher;
        Id = r.Id;
        Folder = r.Folder;
        _body = r.Body;
        _checked = r.Checked;
        Update(r);
    }

    public string Subject { get => _subject; private set => Set(ref _subject, value); }
    public string ToText { get => _to; private set => Set(ref _to, value); }
    public string Error { get => _error; private set { Set(ref _error, value); RaiseChanged(nameof(HasError)); } }
    public bool HasError => Error.Length > 0;

    public bool IsChecked { get => _checked; set { Set(ref _checked, value); Push(); } }
    public string Body { get => _body; set { Set(ref _body, value); Push(); } }

    /// <summary>Eingaben in den Zustand uebernehmen.</summary>
    public void Push() => _watcher.UpdateReply(Id, _body, _checked);

    public void Update(ReplyEntry r)
    {
        Subject = r.Subject;
        ToText = $"An: {(r.RecipientName.Length > 0 ? r.RecipientName + " " : "")}<{r.Recipient}> (nur Originalabsender)";
        if (_checked != r.Checked) { _checked = r.Checked; RaiseChanged(nameof(IsChecked)); }
        Error = r.Error ?? "";
    }
}

/// <summary>Ein Eintrag im Register „Agenten-Entwürfe“.</summary>
public sealed class DraftVm : Observable
{
    public string Id { get; }
    private string _subject = "", _info = "", _state = "", _eml = "";
    private bool _isOpen;
    private Brush _stateBrush = Brushes.Gray;

    public DraftVm(DraftRecord d)
    {
        Id = d.Id;
        Update(d);
    }

    public string Subject { get => _subject; private set => Set(ref _subject, value); }
    public string Info { get => _info; private set => Set(ref _info, value); }
    public string StateText { get => _state; private set => Set(ref _state, value); }
    public Brush StateBrush { get => _stateBrush; private set => Set(ref _stateBrush, value); }
    public bool IsOpen { get => _isOpen; private set => Set(ref _isOpen, value); }
    public string EmlPath { get => _eml; private set => Set(ref _eml, value); }

    public void Update(DraftRecord d)
    {
        Subject = d.Subject;
        var saved = d.History.FirstOrDefault()?.At ?? d.StatusAt;
        Info = $"An: {(d.RecipientName.Length > 0 ? d.RecipientName + " " : "")}<{d.Recipient}> · gespeichert {saved.LocalDateTime:dd.MM. HH:mm} · {d.Id}";
        StateText = $"{DraftRecord.StatusText(d.Status, d.StatusReason)} · {d.StatusAt.LocalDateTime:dd.MM. HH:mm}";
        StateBrush = d.Status switch
        {
            DraftStatus.EmlSaved => MailCardVm.Blue,
            DraftStatus.OpenedInOutlook => MailCardVm.Orange,
            DraftStatus.PreparedInOwa => MailCardVm.Green,
            DraftStatus.Skipped => MailCardVm.Red,
            _ => MailCardVm.Muted,
        };
        IsOpen = d.IsOpen;
        EmlPath = d.EmlPath;
    }
}
