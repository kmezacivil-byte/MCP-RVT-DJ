#nullable disable
using Autodesk.Revit.UI;

namespace DjRevitMcp
{
    /// <summary>Digital Jump · MCP Revit (consulta y modelado). Arranca el servidor MCP local y la pestaña de la cinta.</summary>
    public class Plugin : IExternalApplication
    {
        private McpHttpServer _listener;

        public Result OnStartup(UIControlledApplication application)
        {
            RevitCommandHandler.Initialize();
            try { Ui.RibbonSetup.Create(application); }
            catch (System.Exception ex) { TaskDialog.Show("Digital Jump · MCP Revit", "No se pudo crear la pestaña de la cinta: " + ex.Message); }

            _listener = new McpHttpServer();
            try { _listener.Start(); }
            catch (System.Exception ex)
            {
                TaskDialog.Show("Digital Jump · MCP Revit", $"No se pudo iniciar el servidor MCP en el puerto {McpHttpServer.Port}:\n{ex.Message}");
                return Result.Failed;
            }
            return Result.Succeeded;
        }

        public Result OnShutdown(UIControlledApplication application)
        {
            _listener?.Stop();
            return Result.Succeeded;
        }
    }
}
