#nullable disable
using Autodesk.Revit.UI;
using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Threading;

namespace DjRevitMcp
{
    /// <summary>
    /// Puente entre el hilo HTTP (background) y el hilo principal de Revit.
    /// Se ejecuta en el contexto de la API de Revit mediante ExternalEvent.
    /// </summary>
    public class RevitCommandHandler : IExternalEventHandler
    {
        private static RevitCommandHandler _instance;
        private static ExternalEvent _externalEvent;

        // Estado compartido con RevitDispatcher (que serializa las llamadas con un lock)
        public string PendingCommand { get; set; }
        public JObject PendingArgs { get; set; }
        public string LastResult { get; private set; }
        public ManualResetEventSlim ExecutionDone { get; } = new ManualResetEventSlim(false);

        public static RevitCommandHandler Instance => _instance;
        public static ExternalEvent Event => _externalEvent;

        public static void Initialize()
        {
            _instance = new RevitCommandHandler();
            _externalEvent = ExternalEvent.Create(_instance);
        }

        private RevitCommandHandler() { }

        public void Execute(UIApplication app)
        {
            try
            {
                var tool = ToolRegistry.Find(PendingCommand);
                if (tool == null)
                {
                    LastResult = JsonConvert.SerializeObject(new
                    {
                        ok = false,
                        error = $"Herramienta desconocida: '{PendingCommand}'"
                    });
                    return;
                }

                if (!ToolRegistry.Enabled(tool))
                    throw new ToolException($"'{PendingCommand}' no está disponible o está desactivada");

                TransactionRunner.TakeNotices();   // descarta restos de una llamada anterior
                var result = tool.Run(new ToolArgs(PendingArgs), new ToolContext(app));

                // Los avisos de Revit (muros solapados, etc.) viajan con el resultado para que la IA los conozca.
                var notices = TransactionRunner.TakeNotices();
                object payload = result;
                if (notices.Count > 0)
                {
                    var withNotices = JObject.FromObject(result);
                    withNotices["avisos_revit"] = new JArray(notices);
                    payload = withNotices;
                }
                LastResult = JsonConvert.SerializeObject(new { ok = true, result = payload });
            }
            catch (ToolException ex)
            {
                LastResult = JsonConvert.SerializeObject(new { ok = false, error = ex.Message });
            }
            catch (Exception ex)
            {
                LastResult = JsonConvert.SerializeObject(new { ok = false, error = $"{ex.GetType().Name}: {ex.Message}" });
            }
            finally
            {
                ExecutionDone.Set();
            }
        }

        public string GetName() => "RevitMcpHandler";
    }
}
