#nullable disable
using Autodesk.Revit.UI;
using Newtonsoft.Json.Linq;
using System;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DjRevitMcp.Ui
{
    /// <summary>Ventana de estado: servidor activo, dirección local y herramientas de lectura. Sin ajustes ni cuenta.</summary>
    internal sealed class StatusWindow : Window
    {
        public StatusWindow()
        {
            Title = "Digital Jump · MCP Revit";
            Width = 560; Height = 640;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ResizeMode = ResizeMode.NoResize;
            Background = DjTheme.B(DjTheme.GrisClaro);
            FontFamily = DjTheme.Sg;
            UseLayoutRounding = true;
            var icon = DjTheme.Monogram;
            if (icon != null) Icon = icon;

            var root = new DockPanel();
            var franja = DjTheme.Franja();
            DockPanel.SetDock(franja, Dock.Top);
            root.Children.Add(franja);

            // Pie con los botones
            var footer = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(32, 12, 22, 20) };
            footer.Children.Add(DjTheme.Button("Visitar Digital Jump", true, (s, e) => Open(McpConfig.Web)));
            footer.Children.Add(DjTheme.Button("Cerrar", false, (s, e) => Close()));
            DockPanel.SetDock(footer, Dock.Bottom);
            root.Children.Add(footer);

            var body = new StackPanel { Margin = new Thickness(32, 24, 32, 0) };
            var logo = DjTheme.Principal;
            if (logo != null)
            {
                var img = new Image { Source = logo, Height = 40, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 22) };
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                body.Children.Add(img);
            }
            body.Children.Add(DjTheme.Label("MCP Revit · Solo lectura"));
            body.Children.Add(DjTheme.Title("Tu IA puede leer este modelo"));
            body.Children.Add(DjTheme.Body(
                "El servidor está activo en esta computadora. Conecta Claude u otro cliente MCP y consulta niveles, vistas, elementos y cantidades. " +
                "Esta edición no modifica el modelo ni guarda archivos.", true));

            body.Children.Add(Card("Dirección local", $"http://127.0.0.1:{McpHttpServer.Port}/mcp", DjTheme.VerdeObra));

            var tools = ToolRegistry.ListJson().OfType<JObject>().Select(t => (string)t["name"]).ToList();
            var list = new TextBlock
            {
                Text = string.Join("\n", tools), FontFamily = new FontFamily("Consolas"), FontSize = 12.5,
                Foreground = DjTheme.B(DjTheme.Grafito), LineHeight = 19
            };
            var scroll = new ScrollViewer { Content = list, MaxHeight = 230, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            body.Children.Add(Card($"{tools.Count} herramientas de lectura", null, DjTheme.Amarillo, scroll));

            root.Children.Add(body);
            Content = root;
        }

        /// <summary>Tarjeta blanca de esquinas rectas con barra superior de color (6 px) y un título en label.</summary>
        private static Border Card(string label, string value, Color bar, UIElement extra = null)
        {
            var stack = new StackPanel { Margin = new Thickness(18, 14, 18, 14) };
            stack.Children.Add(DjTheme.Label(label));
            if (value != null)
                stack.Children.Add(new TextBlock { Text = value, FontFamily = new FontFamily("Consolas"), FontSize = 13, Foreground = DjTheme.B(DjTheme.Grafito), Margin = new Thickness(0, 6, 0, 0) });
            if (extra != null) { ((FrameworkElement)extra).Margin = new Thickness(0, 8, 0, 0); stack.Children.Add(extra); }
            var dock = new DockPanel();
            var top = new Border { Height = 6, Background = DjTheme.B(bar) };
            DockPanel.SetDock(top, Dock.Top);
            dock.Children.Add(top);
            dock.Children.Add(stack);
            return new Border { Background = DjTheme.B(DjTheme.Papel), Margin = new Thickness(0, 18, 0, 0), Child = dock, BorderBrush = DjTheme.B(DjTheme.Line), BorderThickness = new Thickness(1) };
        }

        private static void Open(string url)
        {
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
            catch { TaskDialog.Show("Digital Jump", url); }
        }
    }
}
