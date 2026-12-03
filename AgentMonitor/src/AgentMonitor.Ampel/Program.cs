// Pflegewerkzeug fuer die Ampel im Agenten-Monitor: ampel setze/entferne/liste (siehe AmpelCommands.Hilfe).
// Die Zeit kommt aus der Uhr dieses Rechners, nie aus dem Aufruf.
using System.Text;
using AgentMonitor.Core.Ampel;

Console.OutputEncoding = new UTF8Encoding(false);
return AmpelCommands.Run(args, AmpelStore.StandardPfad, () => DateTime.Now, Console.Out, Console.Error);
