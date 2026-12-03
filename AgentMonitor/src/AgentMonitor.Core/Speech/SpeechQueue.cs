namespace AgentMonitor.Core.Speech;

/// <summary>Ein vorzulesender Text einer Sitzung.</summary>
public sealed record SpeechItem(string SessionId, string Text, DateTimeOffset Created);

/// <summary>
/// Warteschlange fuer das Vorlesen: je Sitzung zaehlt nur der neueste Text, und ein Text, der zu alt ist,
/// bis er an die Reihe kommt, faellt weg (sonst redet der Monitor Minuten spaeter ueber Erledigtes).
/// Thread-sicher; das Abspielen selbst macht der Aufrufer, immer nur eines nach dem anderen.
/// </summary>
public sealed class SpeechQueue
{
    private readonly object _lock = new();
    private readonly List<SpeechItem> _items = new();

    public TimeSpan MaxAge { get; set; } = TimeSpan.FromSeconds(45);

    public int Count { get { lock (_lock) return _items.Count; } }

    public void Enqueue(SpeechItem item)
    {
        lock (_lock)
        {
            _items.RemoveAll(i => i.SessionId == item.SessionId); // neuere Antwort ersetzt die aeltere
            _items.Add(item);
        }
    }

    /// <summary>Naechster noch frischer Text (aelteste Sitzung zuerst), oder null. Veraltete werden verworfen.</summary>
    public SpeechItem? TryTake(DateTimeOffset now, out int dropped)
    {
        lock (_lock)
        {
            dropped = _items.RemoveAll(i => now - i.Created > MaxAge);
            if (_items.Count == 0) return null;
            var first = _items[0];
            _items.RemoveAt(0);
            return first;
        }
    }

    /// <summary>True, wenn fuer die Sitzung schon ein neuerer Text wartet (dann lohnt das alte Abspielen nicht).</summary>
    public bool HasNewer(SpeechItem item)
    {
        lock (_lock) return _items.Any(i => i.SessionId == item.SessionId && i.Created > item.Created);
    }
}
