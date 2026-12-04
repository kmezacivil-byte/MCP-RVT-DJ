#nullable disable
using Autodesk.Revit.Attributes;
using Autodesk.Revit.UI;
using System;
using System.Windows.Interop;
using System.Windows.Media.Imaging;

namespace DjRevitMcp.Ui
{
    /// <summary>Botón de la cinta: muestra el estado del servidor MCP y las herramientas de lectura disponibles.</summary>
    [Transaction(TransactionMode.Manual)]
    public class OpenStatusCommand : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, Autodesk.Revit.DB.ElementSet elements)
        {
            try
            {
                var window = new StatusWindow();
                new WindowInteropHelper(window).Owner = commandData.Application.MainWindowHandle;
                window.ShowDialog();
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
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
                ToolTip = "Estado del servidor MCP de Digital Jump (solo lectura)",
                LongDescription = "Muestra si el servidor MCP está activo, su dirección local y las herramientas de lectura que tu IA puede usar sobre el modelo.",
                LargeImage = icon,
                Image = icon
            });
        }
    }
}
