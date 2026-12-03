using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using AgentMonitor.Core.Mail;

// COM ueber dynamic: der Compiler kann Null hier nicht verfolgen; Fehler fangen die Safe-Aufrufe ab.
#nullable disable warnings

namespace AgentMonitor.App.Mail;

/// <summary>
/// Verbindung zu einem bereits laufenden Outlook (late binding ueber COM). Outlook wird nie gestartet:
/// zuerst muss ein Prozess OUTLOOK laufen, dann wird nur das laufende Objekt aus der Running Object Table geholt.
/// Jeder Zugriff laeuft auf einem eigenen STA-Thread; danach werden die COM-Objekte freigegeben, damit der
/// Monitor Outlook nach dem Schliessen nicht am Leben haelt.
/// </summary>
internal static class Outlook
{
    private const string ProgId = "Outlook.Application";
    public const int OlFolderInbox = 6;
    public const int OlMail = 43;
    public const string PrSmtpAddress = "http://schemas.microsoft.com/mapi/proptag/0x39FE001E";
    public const string PrSenderSmtpAddress = "http://schemas.microsoft.com/mapi/proptag/0x5D01001F";

    public static bool IsRunning() => Process.GetProcessesByName("OUTLOOK").Length > 0;

    /// <summary>Fuehrt <paramref name="work"/> auf einem STA-Thread mit dem laufenden Outlook aus.</summary>
    public static T Run<T>(Func<dynamic, T> work, TimeSpan timeout)
    {
        T result = default!;
        Exception? error = null;
        var t = new Thread(() =>
        {
            try
            {
                var type = Type.GetTypeFromProgID(ProgId) ?? throw new InvalidOperationException("Outlook ist nicht installiert.");
                var clsid = type.GUID;
                GetActiveObject(ref clsid, IntPtr.Zero, out var app);
                try { result = work(app); }
                finally
                {
                    Marshal.ReleaseComObject(app);
                }
            }
            catch (COMException ex) when ((uint)ex.HResult == 0x800401E3) // MK_E_UNAVAILABLE
            {
                error = new InvalidOperationException("Outlook läuft, ist aber nicht erreichbar (anderer Benutzer oder Administratorrechte?).");
            }
            catch (Exception ex)
            {
                error = ex;
            }
            finally
            {
                // Verbleibende Laufzeit-Wrapper (dynamic) freigeben.
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
            }
        }) { IsBackground = true, Name = "Outlook-COM" };
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
        if (!t.Join(timeout)) throw new TimeoutException($"Outlook hat nach {timeout.TotalSeconds:0} s nicht geantwortet (Sicherheitsabfrage offen?).");
        if (error is not null) throw error;
        return result;
    }

    [DllImport("oleaut32.dll", PreserveSig = false)]
    private static extern void GetActiveObject(ref Guid rclsid, IntPtr pvReserved, [MarshalAs(UnmanagedType.IUnknown)] out object ppunk);

    public static T? Safe<T>(Func<T> f)
    {
        try { return f(); }
        catch (Exception) { return default; }
    }
}

/// <summary>Nur lesende Quelle: Posteingang durchsehen, nichts verschieben, nichts als gelesen markieren.</summary>
public sealed class OutlookMailSource : IMailSource
{
    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(3);
    private const int MaxItems = 3000;

    /// <summary>
    /// Ein Filter je Absender direkt in Outlook (DASL auf PR_SENDER_SMTP_ADDRESS, ohne Gross-/Kleinschreibung).
    /// Geprueft am 26.11.2026 auf dem Entwicklungsrechner: Der Filter laeuft, obwohl Outlook externe Programme als nicht
    /// vertrauenswuerdig einstuft (IsTrusted = false) und SenderName, To, Body, PropertyAccessor leer liefert.
    /// Lesbar bleiben Betreff, Eingangszeit, EntryID und Anhangnamen. Kein Datumsfilter im DASL (Zeitzone);
    /// stattdessen absteigend sortieren und beim Stichtag abbrechen.
    /// </summary>
    public MailFetchResult FetchSince(DateTimeOffset since, IReadOnlyList<string> senderAddresses)
    {
        if (!Outlook.IsRunning()) return MailFetchResult.NotAvailable("Outlook läuft nicht (wird nie selbst gestartet).");
        return Outlook.Run(app =>
        {
            var list = new List<MailMessageData>();
            var seenIds = new HashSet<string>(StringComparer.Ordinal);
            dynamic ns = app.GetNamespace("MAPI");
            dynamic inbox = ns.GetDefaultFolder(Outlook.OlFolderInbox);
            bool trusted = Outlook.Safe(() => (bool)app.IsTrusted);
            var sinceLocal = since.LocalDateTime;
            foreach (var address in senderAddresses)
            {
                var filter = "@SQL=\"" + Outlook.PrSenderSmtpAddress + "\" = '" + address.Replace("'", "''") + "'";
                dynamic items = inbox.Items.Restrict(filter);
                items.Sort("[ReceivedTime]", true);
                var n = 0;
                dynamic item = items.GetFirst();
                while (item != null && n++ < MaxItems)
                {
                    DateTime? received = Outlook.Safe(() => (DateTime?)(DateTime)item.ReceivedTime);
                    if (received is { } r && r < sinceLocal) break;
                    string entryId = Outlook.Safe(() => (string)item.EntryID) ?? "";
                    if (received is not null && entryId.Length > 0 && Outlook.Safe(() => (int)item.Class) == Outlook.OlMail && seenIds.Add(entryId))
                    {
                        var names = new List<string>();
                        int count = Outlook.Safe(() => (int)item.Attachments.Count);
                        for (var i = 1; i <= count; i++)
                        {
                            var idx = i;
                            var fn = Outlook.Safe(() => (string)item.Attachments.Item(idx).FileName);
                            if (!string.IsNullOrEmpty(fn)) names.Add(fn!);
                        }
                        list.Add(new MailMessageData
                        {
                            EntryId = entryId,
                            SenderName = Outlook.Safe(() => (string)item.SenderName) ?? "",
                            SenderAddress = address, // aus dem Filter; die Absenderfelder sind ggf. gesperrt
                            To = Outlook.Safe(() => (string)item.To) ?? "",
                            Cc = Outlook.Safe(() => (string)item.CC) ?? "",
                            Received = new DateTimeOffset(received.Value),
                            Subject = Outlook.Safe(() => (string)item.Subject) ?? "",
                            Body = Outlook.Safe(() => (string)item.Body) ?? "",
                            AttachmentNames = names,
                        });
                    }
                    item = items.GetNext();
                }
            }
            var guard = trusted ? "" : " (Outlook gibt Text und Empfänger nicht an Programme heraus; Text über M365)";
            return new MailFetchResult(true, $"Outlook läuft{guard}", list);
        }, Timeout);
    }

    public IReadOnlyList<string> SaveAttachments(string entryId, string folder)
    {
        if (!Outlook.IsRunning()) return [];
        return Outlook.Run(app =>
        {
            var saved = new List<string>();
            var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            dynamic mail = app.GetNamespace("MAPI").GetItemFromID(entryId);
            int count = mail.Attachments.Count;
            for (var i = 1; i <= count; i++)
            {
                dynamic a = mail.Attachments.Item(i);
                // Nur Dateien (1 = olByValue); eingebettete Outlook-Elemente und Verweise werden uebersprungen.
                int type = Outlook.Safe(() => (int)a.Type);
                if (type != 1) continue;
                var name = MailStore.SafeAttachmentName((string)a.FileName, taken);
                var path = Path.Combine(folder, name);
                try { a.SaveAsFile(path); } // nur speichern, nie entpacken oder ausfuehren
                catch (Exception) { }
                // Bei gesperrtem Programmzugriff legt Outlook still nichts ab: nur fuehren, was wirklich da ist.
                if (File.Exists(path)) saved.Add(name);
            }
            if (count > 0 && saved.Count == 0)
                throw new InvalidOperationException("Outlook-Richtlinie verweigert das Speichern von Anhängen durch Programme.");
            return (IReadOnlyList<string>)saved;
        }, Timeout);
    }
}
