namespace AgentMonitor.Core.Speech;

/// <summary>
/// Einstellungen fuer das Vorlesen (seit 27.11.2026). Der Antworttext geht dabei an den Sprachdienst
/// tts.ingok.ch (Entscheid des Auftraggebers: fuer alle Benutzer gleich, abschaltbar im Tray).
/// </summary>
public sealed class SpeechSettings
{
    /// <summary>Stimme, die andere Benutzer ohne eigene Wahl bekommen (Entscheid des Auftraggebers 27.11.).</summary>
    public const string DefaultVoice = "horst";

    /// <summary>Stimmen, die im Tray immer zur Wahl stehen, auch wenn der Dienst gerade nicht antwortet.</summary>
    public static readonly string[] KnownVoices = [DefaultVoice, "commanderdataTNG3"];

    public bool Enabled { get; set; } = true;
    public string Voice { get; set; } = DefaultVoice;
    public string BaseUrl { get; set; } = TtsServiceClient.DefaultBaseUrl;
    public string Language { get; set; } = "de";
    public int MaxChars { get; set; } = SpeechText.DefaultMaxChars;
    /// <summary>Ein Text, der laenger als so viele Sekunden wartet, wird nicht mehr vorgelesen.</summary>
    public int MaxAgeSeconds { get; set; } = 45;
    /// <summary>So lange darf der Dienst fuer eine Antwort brauchen (erster Aufruf laedt die Stimme, ueber 2 Minuten).</summary>
    public int TimeoutSeconds { get; set; } = 180;
    /// <summary>Ohne Schluessel oder bei Fehlern die lokale Windows-Stimme nehmen.</summary>
    public bool WindowsFallback { get; set; } = true;
}
