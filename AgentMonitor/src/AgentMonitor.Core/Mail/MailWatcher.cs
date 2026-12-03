namespace AgentMonitor.Core.Mail;

/// <summary>Ergebnis eines Prozesslaufs der Analyse.</summary>
public sealed record AnalysisRun(int ExitCode, string Stdout, string Stderr, bool TimedOut);

/// <summary>Startet <c>claude</c> (in der App) bzw. einen Ersatz (in Tests).</summary>
public interface IAnalysisRunner
{
    Task<AnalysisRun> RunAsync(IReadOnlyList<string> arguments, string stdin, string workDir, TimeSpan timeout, CancellationToken ct);
}

public sealed record PollResult(DateTimeOffset At, bool SourceAvailable, string Message, int Found, int New, int Queued);

/// <summary>
/// Ablauf des Mail-Wächters: abrufen (nur lesen), neue Mails ablegen, Karte anlegen, still analysieren
/// (hoechstens eine Analyse gleichzeitig), Antwortvorschlag in die Warteschlange.
/// Sendet nie: Antworten werden nur als Entwurf gespeichert (<see cref="SaveDrafts"/>).
/// </summary>
public sealed class MailWatcher
{
    private readonly IMailSource _source;
    private readonly IAnalysisRunner _runner;
    private readonly MailStore _store;
    private readonly Func<MailWatchSettings> _settings;
    private readonly Func<string?> _template;
    private readonly Func<string?> _mcpConfig;
    private readonly Func<DateTimeOffset> _clock;
    private readonly object _lock = new();
    private readonly SemaphoreSlim _pollGate = new(1, 1);
    private readonly Queue<string> _queue = new();
    private readonly MailWatchState _state;
    private Task _worker = Task.CompletedTask;
    private bool _workerRunning;

    /// <summary>Beim allerersten Abruf (ohne Zustandsdatei) wird nur die neueste Mail analysiert, die uebrigen als „nicht analysiert“ abgelegt.</summary>
    public const int FirstRunAnalyzeLimit = 1;

    /// <summary>Abruf schaut hoechstens so weit zurueck (zusaetzlich zum Stichtag).</summary>
    public static readonly TimeSpan MaxLookBack = TimeSpan.FromDays(3);

    public MailWatcher(IMailSource source, IAnalysisRunner runner, MailStore store, Func<MailWatchSettings> settings,
        Func<string?>? template = null, Func<string?>? mcpConfig = null, Func<DateTimeOffset>? clock = null)
    {
        _source = source;
        _runner = runner;
        _store = store;
        _settings = settings;
        _template = template ?? (() => null);
        _mcpConfig = mcpConfig ?? (() => null);
        _clock = clock ?? (() => DateTimeOffset.Now);
        _state = store.LoadState();
        // Nach einem Neustart: angefangene Analysen gelten als fehlgeschlagen (Knopf „erneut“).
        foreach (var c in _state.Cards.Where(c => c.Status is MailCardStatus.Analyzing or MailCardStatus.Queued))
        {
            c.Status = MailCardStatus.Failed;
            c.Error = "Monitor wurde während der Analyse beendet.";
        }
    }

    /// <summary>Zustand geaendert (aus beliebigem Thread).</summary>
    public event Action? Changed;

    /// <summary>Eine Karte ist fertig (analysiert oder fehlgeschlagen): Klang und Tray-Hinweis.</summary>
    public event Action<MailCard>? CardReady;

    public PollResult? LastResult { get; private set; }
    public string? AnalyzingCardId { get; private set; }
    public DateTimeOffset? AnalyzingSince { get; private set; }
    public bool IsPolling => _pollGate.CurrentCount == 0;

    public IReadOnlyList<MailCard> Cards
    {
        get { lock (_lock) return _state.Cards.Where(c => !c.Dismissed).OrderByDescending(c => c.Received).ToList(); }
    }

    public IReadOnlyList<ReplyEntry> Replies
    {
        get { lock (_lock) return _state.Replies.Where(r => !r.Removed).OrderByDescending(r => r.Created).ToList(); }
    }

    public DateTimeOffset? LastPoll { get { lock (_lock) return _state.LastPoll; } }

    public bool IsProcessed(string entryId) { lock (_lock) return _state.ProcessedEntryIds.Contains(entryId); }

    public string FolderOf(MailCard card) => _store.FolderPath(card);

    /// <summary>
    /// Faellig, wenn eingeschaltet, der Arbeitsordner der Analyse existiert und das Intervall seit dem letzten Abruf
    /// um ist. Ohne Arbeitsordner (z. B. Monitor aus dem Paket für andere Benutzer) bleibt der Wächter untaetig.
    /// </summary>
    public static bool IsDue(MailWatchSettings s, DateTimeOffset? lastPoll, DateTimeOffset now, Func<string, bool>? dirExists = null) =>
        s.Enabled && (dirExists ?? Directory.Exists)(s.RepoPath) && (lastPoll is null || now - lastPoll.Value >= s.Interval);

    public bool IsDue(DateTimeOffset now) => IsDue(_settings(), LastPoll, now);

    /// <summary>
    /// Ruft ab, legt neue Mails ab und stellt sie zur Analyse an. Laeuft schon ein Abruf, kommt sofort
    /// eine Meldung zurueck. <paramref name="analyzeNewest"/> begrenzt die Analyse auf die neuesten N neuen Mails.
    /// </summary>
    public PollResult Poll(int? analyzeNewest = null)
    {
        var now = _clock();
        if (!_pollGate.Wait(0)) return new PollResult(now, true, "Abruf läuft bereits", 0, 0, 0);
        try
        {
            var settings = _settings();
            bool firstRun;
            DateTimeOffset cutoff;
            lock (_lock)
            {
                firstRun = _state.Cutoff is null;
                _state.Cutoff ??= new DateTimeOffset(now.LocalDateTime.Date, now.Offset);
                cutoff = _state.Cutoff.Value;
            }
            var since = cutoff > now - MaxLookBack ? cutoff : now - MaxLookBack;
            var senders = settings.Senders.Select(s => s.Clone()).ToList();
            var addresses = senders.Where(s => s.Enabled && s.Address.Trim().Length > 0)
                .Select(s => SenderFilter.Normalize(s.Address))
                .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (addresses.Count == 0)
            {
                lock (_lock) if (firstRun) _state.Cutoff = null;
                var rNone = new PollResult(now, true, "Kein aktiver Absender in den Einstellungen", 0, 0, 0);
                Finish(rNone);
                return rNone;
            }

            MailFetchResult fetched;
            try
            {
                fetched = _source.FetchSince(since, addresses);
            }
            catch (Exception ex)
            {
                fetched = MailFetchResult.NotAvailable("Abruf fehlgeschlagen: " + ex.Message);
            }

            if (!fetched.Available)
            {
                if (firstRun) lock (_lock) _state.Cutoff = null; // Stichtag erst setzen, wenn wirklich abgerufen wurde
                var r0 = new PollResult(now, false, fetched.Message, 0, 0, 0);
                Finish(r0);
                return r0;
            }

            var matches = fetched.Mails
                .Where(m => m.Received >= cutoff && SenderFilter.Match(senders, m.SenderAddress) is not null)
                .ToList();
            List<MailMessageData> fresh;
            lock (_lock) fresh = matches.Where(m => !_state.ProcessedEntryIds.Contains(m.EntryId))
                .GroupBy(m => m.EntryId).Select(g => g.First())
                .OrderByDescending(m => m.Received).ToList();

            var limit = analyzeNewest ?? (firstRun ? FirstRunAnalyzeLimit : int.MaxValue);
            var queued = 0;
            foreach (var m in fresh)
            {
                var card = Store(m, senders);
                lock (_lock)
                {
                    card.Status = queued < limit ? MailCardStatus.Queued : MailCardStatus.NotAnalyzed;
                    _state.Cards.Add(card);
                    _state.ProcessedEntryIds.Add(m.EntryId);
                }
                if (card.Status == MailCardStatus.Queued)
                {
                    queued++;
                    Enqueue(card.Id);
                }
            }

            var msg = $"{matches.Count} Mail{(matches.Count == 1 ? "" : "s")} von beobachteten Absendern seit {cutoff.LocalDateTime:dd.MM. HH:mm}, " +
                      $"{fresh.Count} neu{(fresh.Count > queued ? $", {fresh.Count - queued} nicht analysiert" : "")}";
            var r = new PollResult(now, true, msg, matches.Count, fresh.Count, queued);
            Finish(r);
            return r;
        }
        finally
        {
            _pollGate.Release();
        }
    }

    private void Finish(PollResult r)
    {
        lock (_lock)
        {
            _state.LastPoll = r.At;
            LastResult = r;
            Save();
        }
        Changed?.Invoke();
    }

    /// <summary>Legt Ordner, mail.txt und Anhaenge an und liefert die Karte.</summary>
    private MailCard Store(MailMessageData m, List<MailSenderEntry> senders)
    {
        var folderName = MailStore.FolderName(m.Received.ToLocalTime(), m.EntryId);
        var folder = _store.CreateFolder(folderName);
        IReadOnlyList<string> saved = [];
        string? attachmentError = null;
        if (m.AttachmentNames.Count > 0)
        {
            try { saved = _source.SaveAttachments(m.EntryId, folder); }
            catch (Exception ex) { attachmentError = ex.Message; }
        }
        var listed = SenderFilter.Match(senders, m.SenderAddress);
        var text = MailStore.FormatMail(m with
        {
            AttachmentNames = saved.Count > 0 ? saved : m.AttachmentNames,
            // Name gesperrt (Outlook-Richtlinie): Name aus der Absenderliste
            SenderName = m.SenderName.Trim().Length > 0 ? m.SenderName : listed?.Name ?? "",
        });
        if (attachmentError is not null) text += Environment.NewLine + "[Anhänge nicht gespeichert: " + attachmentError + "]" + Environment.NewLine;
        _store.WriteText(folder, MailStore.MailFile, text);
        var watched = SenderFilter.Match(senders, m.SenderAddress);
        return new MailCard
        {
            Id = folderName,
            EntryId = m.EntryId,
            Folder = folderName,
            SenderName = m.SenderName.Trim().Length > 0 ? m.SenderName : watched?.Name ?? "",
            SenderAddress = m.SenderAddress,
            WatchedName = watched?.Name ?? m.SenderName,
            Subject = m.Subject,
            Received = m.Received,
            AttachmentCount = saved.Count,
            TextBlocked = m.TextBlocked,
        };
    }

    /// <summary>Stellt eine Karte (neu, fehlgeschlagen oder nicht analysiert) zur Analyse an.</summary>
    public void Enqueue(string cardId)
    {
        lock (_lock)
        {
            var card = _state.Cards.FirstOrDefault(c => c.Id == cardId);
            if (card is null || card.Status == MailCardStatus.Analyzing || _queue.Contains(cardId)) return;
            card.Status = MailCardStatus.Queued;
            card.Error = null;
            _queue.Enqueue(cardId);
            if (!_workerRunning)
            {
                _workerRunning = true;
                _worker = Task.Run(WorkAsync);
            }
        }
        Changed?.Invoke();
    }

    /// <summary>Fuer Tests und zum Beenden: wartet, bis die Warteschlange leer ist.</summary>
    public Task WhenIdle()
    {
        lock (_lock) return _worker;
    }

    private async Task WorkAsync()
    {
        while (true)
        {
            MailCard? card;
            lock (_lock)
            {
                if (!_queue.TryDequeue(out var id))
                {
                    _workerRunning = false;
                    AnalyzingCardId = null;
                    AnalyzingSince = null;
                    return;
                }
                card = _state.Cards.FirstOrDefault(c => c.Id == id);
                if (card is null || card.Dismissed) continue;
                card.Status = MailCardStatus.Analyzing;
                AnalyzingCardId = card.Id;
                AnalyzingSince = _clock();
            }
            Changed?.Invoke();
            await AnalyzeAsync(card).ConfigureAwait(false);
            Changed?.Invoke();
            CardReady?.Invoke(card);
        }
    }

    private async Task AnalyzeAsync(MailCard card)
    {
        var settings = _settings();
        var perms = settings.Permissions;
        var folder = _store.FolderPath(card);
        try
        {
            var sender = SenderFilter.Match(settings.Senders, card.SenderAddress)?.Clone()
                         ?? new MailSenderEntry { Name = card.WatchedName, Address = card.SenderAddress };
            var mailPath = Path.Combine(folder, MailStore.MailFile);
            var prompt = AnalysisPrompt.Build(_template(), sender, folder, mailPath, perms,
                card.TextBlocked ? new BlockedMail(card.SenderAddress, card.Subject, card.Received) : null, settings.User);
            _store.WriteText(folder, MailStore.PromptFile, prompt);
            var args = AnalysisCommand.Arguments(perms, folder, _mcpConfig());
            _store.WriteText(folder, "befehl.txt", "claude " + string.Join(" ", args.Select(a => a.Contains(' ') ? $"\"{a}\"" : a)) + Environment.NewLine);

            var run = await _runner.RunAsync(args, prompt, settings.RepoPath, settings.AnalysisTimeout, CancellationToken.None).ConfigureAwait(false);
            _store.WriteText(folder, MailStore.RawFile, run.Stdout);
            if (run.Stderr.Trim().Length > 0) _store.WriteText(folder, MailStore.ErrorFile, run.Stderr);

            if (run.TimedOut)
            {
                Fail(card, $"Zeitlimit von {settings.AnalysisTimeoutMinutes} min überschritten, Analyse abgebrochen.");
                return;
            }
            var outcome = AnalysisParser.Parse(run.Stdout, perms.DraftReply);
            if (outcome.Result is null)
            {
                var detail = run.ExitCode != 0 ? $" (Exitcode {run.ExitCode}{(run.Stderr.Trim().Length > 0 ? ": " + Short(run.Stderr) : "")})" : "";
                Fail(card, (outcome.Error ?? "unbekannter Fehler") + detail);
                return;
            }
            _store.WriteText(folder, MailStore.AnalysisFile, _store.SerializeAnalysis(outcome.Result));
            lock (_lock)
            {
                card.Analysis = outcome.Result;
                card.Status = MailCardStatus.Analyzed;
                card.AnalyzedAt = _clock();
                card.Error = null;
                ReplyQueue.AddFromAnalysis(_state.Replies, card, outcome.Result, perms.DraftReply, _clock());
                Save();
            }
        }
        catch (Exception ex)
        {
            Fail(card, ex.Message);
        }
    }

    private void Fail(MailCard card, string error)
    {
        lock (_lock)
        {
            card.Status = MailCardStatus.Failed;
            card.Error = error;
            card.AnalyzedAt = _clock();
            Save();
        }
    }

    private static string Short(string s)
    {
        s = s.Trim().Replace("\r", " ").Replace("\n", " ");
        return s.Length <= 200 ? s : s[..200] + " …";
    }

    public void Dismiss(string cardId)
    {
        lock (_lock)
        {
            var card = _state.Cards.FirstOrDefault(c => c.Id == cardId);
            if (card is null) return;
            card.Dismissed = true;
            Save();
        }
        Changed?.Invoke();
    }

    /// <summary>Uebernimmt Text und Haekchen eines Eintrags.</summary>
    public void UpdateReply(string id, string body, bool isChecked)
    {
        lock (_lock)
        {
            var r = _state.Replies.FirstOrDefault(x => x.Id == id);
            if (r is null || r.Removed) return;
            r.Body = body;
            r.Checked = isChecked;
            Save();
        }
    }

    public void RemoveReply(string id)
    {
        lock (_lock)
        {
            var r = _state.Replies.FirstOrDefault(x => x.Id == id);
            if (r is null) return;
            r.Removed = true;
            r.Checked = false;
            Save();
        }
        Changed?.Invoke();
    }

    // ------------------------------------------------------------------ Register der Agenten-Entwuerfe

    /// <summary>Ordner der Entwuerfe: mail\entwuerfe (darin register.json, auftrag.json, vorbereitet.json).</summary>
    public string DraftsRoot => Path.Combine(_store.Root, ReplyQueue.DraftsFolderName);

    private DraftRegister? _register;

    /// <summary>Meldung, falls register.json beim Start unlesbar war (Datei wurde beiseitegelegt).</summary>
    public string? RegisterError { get; private set; }

    /// <summary>Register, beim ersten Zugriff geladen. Unlesbar: Datei beiseitelegen, nicht still ueberschreiben.</summary>
    private DraftRegister Register
    {
        get
        {
            if (_register is not null) return _register;
            try
            {
                _register = DraftRegister.Load(DraftsRoot);
            }
            catch (Exception ex)
            {
                var path = DraftRegister.PathIn(DraftsRoot);
                var aside = Path.Combine(DraftsRoot, $"register_unlesbar_{DateTime.Now:yyyyMMdd_HHmmss}.json");
                try { File.Move(path, aside); } catch (Exception) { }
                RegisterError = $"register.json war unlesbar ({ex.Message}), beiseitegelegt als {Path.GetFileName(aside)}.";
                _register = new DraftRegister();
            }
            return _register;
        }
    }

    /// <summary>Alle Entwuerfe im Register (Kopie der Liste), neueste zuerst.</summary>
    public IReadOnlyList<DraftRecord> Drafts
    {
        get { lock (_lock) return Register.Entries.OrderByDescending(e => e.History.FirstOrDefault()?.At ?? e.StatusAt).ToList(); }
    }

    private void SaveRegister()
    {
        try { Register.Save(DraftsRoot); }
        catch (Exception ex) { RegisterError = "register.json liess sich nicht schreiben: " + ex.Message; }
    }

    /// <summary>
    /// „Angehakte als Entwurf speichern“: je angehaktem Vorschlag .eml (X-Unsent) und .json unter mail\entwuerfe,
    /// Eintrag im Register mit „eml gespeichert“. Sendet nichts.
    /// </summary>
    public IReadOnlyList<DraftOutcome> SaveDrafts()
    {
        IReadOnlyList<DraftOutcome> results;
        lock (_lock)
        {
            results = ReplyQueue.SaveChecked(_state.Replies, Register, DraftsRoot, _clock(), OriginalText);
            SaveRegister();
            Save();
        }
        Changed?.Invoke();
        return results;
    }

    /// <summary>Originaltext aus mail.txt (Teil nach der ersten Leerzeile), nur wenn er nicht gesperrt war.</summary>
    private string? OriginalText(ReplyEntry r)
    {
        var card = _state.Cards.FirstOrDefault(c => c.Id == r.CardId);
        if (card is null || card.TextBlocked) return null;
        try
        {
            var text = File.ReadAllText(Path.Combine(_store.Root, card.Folder, MailStore.MailFile)).Replace("\r\n", "\n");
            var i = text.IndexOf("\n\n", StringComparison.Ordinal);
            return i < 0 ? null : text[(i + 2)..].Trim();
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>Setzt einen Status im Register (z. B. „in Outlook geöffnet“, „erledigt“). Liefert false bei unerlaubtem Uebergang.</summary>
    public bool SetDraftStatus(string id, DraftStatus status, string? reason = null)
    {
        bool ok;
        lock (_lock)
        {
            ok = Register.SetStatus(id, status, _clock(), reason);
            if (ok) SaveRegister();
        }
        if (ok) Changed?.Invoke();
        return ok;
    }

    /// <summary>Eintraege, die der naechste Chrome-Lauf bekaeme (nur „eml gespeichert“).</summary>
    public int PendingForOrder { get { lock (_lock) return Register.ForOrder().Count; } }

    /// <summary>
    /// Schreibt die Auftragsliste auftrag.json (nur „eml gespeichert“, ueber alle Tage) und den Auftrag fuer die
    /// sichtbare Sitzung. Eine alte vorbereitet.json wird vorher beiseitegelegt. Liefert die Auftragsdatei und die Anzahl,
    /// oder null, wenn nichts vorzubereiten ist.
    /// </summary>
    public (string orderPath, int count)? WriteOrder(string taskFilePath)
    {
        lock (_lock)
        {
            var entries = Register.ForOrder();
            if (entries.Count == 0) return null;
            var now = _clock();
            Directory.CreateDirectory(DraftsRoot);
            var prepared = Path.Combine(DraftsRoot, DraftRegister.PreparedFileName);
            if (File.Exists(prepared))
                File.Move(prepared, Path.Combine(DraftsRoot, $"vorbereitet_{now:yyyyMMdd_HHmmss}.json"), overwrite: true);
            var orderPath = Path.Combine(DraftsRoot, DraftRegister.OrderFileName);
            File.WriteAllText(orderPath, DraftRegister.BuildOrderJson(entries, now), new System.Text.UTF8Encoding(false));
            File.WriteAllText(taskFilePath, DraftRegister.BuildTask(orderPath, prepared, entries.Count), new System.Text.UTF8Encoding(false));
            _preparedSeen = null;
            return (orderPath, entries.Count);
        }
    }

    private DateTime? _preparedSeen;

    /// <summary>
    /// Liest vorbereitet.json (je Id) und uebernimmt den Status ins Register, nur fuer Ids aus auftrag.json.
    /// Liefert die Zahl geaenderter Eintraege.
    /// </summary>
    public int ApplyPreparedFiles()
    {
        var changed = 0;
        lock (_lock)
        {
            var prepared = Path.Combine(DraftsRoot, DraftRegister.PreparedFileName);
            var order = Path.Combine(DraftsRoot, DraftRegister.OrderFileName);
            try
            {
                if (!File.Exists(prepared) || !File.Exists(order)) return 0;
                var stamp = File.GetLastWriteTimeUtc(prepared);
                if (_preparedSeen == stamp) return 0;
                var ids = DraftRegister.OrderIds(File.ReadAllText(order));
                changed = Register.ApplyPrepared(File.ReadAllText(prepared), ids, _clock());
                _preparedSeen = stamp;
                if (changed > 0) SaveRegister();
            }
            catch (Exception)
            {
                // Halb geschriebene oder kaputte Datei: beim naechsten Blick nochmals.
            }
        }
        if (changed > 0) Changed?.Invoke();
        return changed;
    }

    private void Save()
    {
        try { _store.SaveState(_state); }
        catch (Exception) { /* Zustand ist wichtig, aber ein Schreibfehler darf den Monitor nicht stoppen. */ }
    }
}
