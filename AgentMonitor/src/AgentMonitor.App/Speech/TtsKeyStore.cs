using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using AgentMonitor.Core.Speech;

namespace AgentMonitor.App.Speech;

/// <summary>
/// Schluessel fuer tts.ingok.ch, verschluesselt fuer den angemeldeten Windows-Benutzer (DPAPI) in
/// %APPDATA%\AgentMonitor\tts_schluessel.bin. Reihenfolge beim Laden:
///   1. tts_schluessel.txt im selben Ordner (legt das Setup aus dem Paket ab): wird verschluesselt und geloescht;
///   2. tts_schluessel.bin;
///   3. der Schluessel von VideoDoku (%APPDATA%\VideoDoku\schluessel.bin), falls vorhanden (Entwicklungsrechner).
/// Der Schluessel steht nie in settings.json, nie im Repo und wird nie angezeigt.
/// </summary>
public static class TtsKeyStore
{
    public static string KeyPath => Path.Combine(MonitorSettings.Folder, "tts_schluessel.bin");
    public static string ImportPath => Path.Combine(MonitorSettings.Folder, "tts_schluessel.txt");
    private static string VideoDokuKeyPath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "VideoDoku", "schluessel.bin");

    /// <summary>Woher der aktuelle Schluessel kommt (fuer das Tray-Menue), ohne ihn zu zeigen.</summary>
    public static string Source { get; private set; } = "keiner";

    public static string? Load()
    {
        try
        {
            if (File.Exists(ImportPath))
            {
                var raw = File.ReadAllText(ImportPath);
                if (TtsServiceClient.NormalizeKey(raw).Length > 0) Save(raw);
                File.Delete(ImportPath);
            }
        }
        catch (Exception) { }

        foreach (var (path, label) in new[] { (KeyPath, "Agenten-Monitor"), (VideoDokuKeyPath, "VideoDoku") })
        {
            try
            {
                if (!File.Exists(path)) continue;
                var plain = ProtectedData.Unprotect(File.ReadAllBytes(path), null, DataProtectionScope.CurrentUser);
                var key = TtsServiceClient.NormalizeKey(Encoding.UTF8.GetString(plain));
                if (key.Length == 0) continue;
                Source = label;
                return key;
            }
            catch (Exception) { }
        }
        Source = "keiner";
        return null;
    }

    /// <summary>Speichert einen (neuen) Schluessel; leerer Text loescht den eigenen Schluessel.</summary>
    public static void Save(string raw)
    {
        var key = TtsServiceClient.NormalizeKey(raw);
        Directory.CreateDirectory(MonitorSettings.Folder);
        if (key.Length == 0)
        {
            if (File.Exists(KeyPath)) File.Delete(KeyPath);
            return;
        }
        var cipher = ProtectedData.Protect(Encoding.UTF8.GetBytes(key), null, DataProtectionScope.CurrentUser);
        File.WriteAllBytes(KeyPath, cipher);
    }
}
