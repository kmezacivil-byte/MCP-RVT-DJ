#nullable disable
using Autodesk.Revit.Attributes;
using Autodesk.Revit.UI;
using System;
using System.Windows.Interop;
using System.Windows.Media.Imaging;

namespace DjRevitMcp.Ui
{
    /// <summary>Botón de la cinta: muestra el estado del servidor MCP, el contador de tokens y las herramientas.</summary>
    [Transaction(TransactionMode.Manual)]
    public class OpenStatusCommand : IExternalCommand
    {
        private static StatusWindow _window;

        public Result Execute(ExternalCommandData commandData, ref string message, Autodesk.Revit.DB.ElementSet elements)
        {
            try
            {
                if (_window != null) { _window.Activate(); return Result.Succeeded; }

                _window = new StatusWindow();
                _window.Closed += (s, e) => _window = null;
                new WindowInteropHelper(_window).Owner = commandData.Application.MainWindowHandle;
                _window.Show();
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                _window = null;
                message = ex.Message;
                return Result.Failed;
            }
        }
    }

    /// <summary>Botón de la cinta: elegir qué herramientas ve la IA.</summary>
    [Transaction(TransactionMode.Manual)]
    public class OpenToolsCommand : IExternalCommand
    {
        private static ToolsWindow _window;

        public Result Execute(ExternalCommandData commandData, ref string message, Autodesk.Revit.DB.ElementSet elements)
        {
            try
            {
                if (_window != null) { _window.Activate(); return Result.Succeeded; }

                _window = new ToolsWindow();
                _window.Closed += (s, e) => _window = null;
                new WindowInteropHelper(_window).Owner = commandData.Application.MainWindowHandle;
                _window.Show();
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                _window = null;
                message = ex.Message;
                return Result.Failed;
            }
        }
    }

    internal static class RibbonSetup
    {
        private const string TabName = "Digital Jump";

        public static void Create(UIControlledApplication app)
        {
            try { app.CreateRibbonTab(TabName); }
            catch { /* la pestaña ya existe */ }

            var panel = app.CreateRibbonPanel(TabName, "MCP Revit");
            var icon = DjTheme.Monogram;
            panel.AddItem(new PushButtonData(
                "DjRevitMcpStatus", "Estado\nMCP",
                typeof(OpenStatusCommand).Assembly.Location, typeof(OpenStatusCommand).FullName)
            {
                ToolTip = "Estado del servidor MCP de Digital Jump y contador de tokens",
                LongDescription = "Muestra si el servidor MCP está activo, su dirección local, los tokens estimados de la sesión y las herramientas de consulta y modelado que tu IA puede usar.",
                LargeImage = icon,
                Image = icon
            });
            panel.AddItem(new PushButtonData(
                "DjRevitMcpTools", "Herramientas",
                typeof(OpenToolsCommand).Assembly.Location, typeof(OpenToolsCommand).FullName)
            {
                ToolTip = "Elegir qué herramientas ve la IA y ahorrar tokens de contexto",
                LongDescription = "Activa solo las herramientas de tu especialidad o usa el modo ahorro, en el que la IA pide cada definición cuando la necesita.",
                LargeImage = icon,
                Image = icon
            });
        }
    }
}
