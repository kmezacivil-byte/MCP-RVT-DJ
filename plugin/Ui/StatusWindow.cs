#nullable disable
using Autodesk.Revit.UI;
using System;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace DjRevitMcp.Ui
{
    /// <summary>
    /// Ventana de estado: servidor, contador de tokens y herramientas publicadas. Sin ajustes ni cuenta.
    /// Es no modal para que el contador se actualice mientras la IA trabaja (con un diálogo modal Revit no ejecutaría las llamadas).
    /// </summary>
    internal sealed class StatusWindow : Window
    {
        private readonly TextBlock _total = Mono(26);
        private readonly TextBlock _detail = Mono(12.5);
        private readonly TextBlock _toolList = Mono(12.5);
        private readonly TextBlock _toolTitle;
        private long _definitionTokens;
        private int _revision = -1;

        public StatusWindow()
        {
            Title = "Digital Jump · MCP Revit";
            Width = 560;
            Height = Math.Min(780, SystemParameters.WorkArea.Height - 40);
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
            footer.Children.Add(DjTheme.Button("Reiniciar contador", false, (s, e) => { TokenCounter.Reset(); Refresh(); }));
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
            body.Children.Add(DjTheme.Label("MCP Revit · Consulta y modelado"));
            body.Children.Add(DjTheme.Title("Tu IA puede trabajar en este modelo"));
            body.Children.Add(DjTheme.Body(
                "El servidor está activo en esta computadora. Conecta Claude u otro cliente MCP para consultar el modelo y crear elementos. " +
                "No borra ni modifica lo existente y no guarda el archivo; cada creación se deshace con Ctrl+Z.", true));

            body.Children.Add(Card("Dirección local", $"http://127.0.0.1:{McpHttpServer.Port}/mcp", DjTheme.VerdeObra));

            var counter = new StackPanel();
            counter.Children.Add(_total);
            _detail.Margin = new Thickness(0, 6, 0, 0);
            counter.Children.Add(_detail);
            body.Children.Add(Card("Tokens de esta sesión (estimados)", null, DjTheme.VerdeObra, counter));

            _toolList.LineHeight = 19;
            var scroll = new ScrollViewer { Content = _toolList, MaxHeight = 150, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            var toolCard = Card("Herramientas", null, DjTheme.Amarillo, scroll);
            _toolTitle = (TextBlock)((StackPanel)((DockPanel)toolCard.Child).Children[1]).Children[0];
            body.Children.Add(toolCard);

            root.Children.Add(new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
            Content = root;

            Refresh();
            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            timer.Tick += (s, e) => Refresh();
            timer.Start();
            Closed += (s, e) => timer.Stop();
        }

        // La lista y el peso de las definiciones solo se recalculan si cambió la selección en la ventana Herramientas.
        private void RefreshTools()
        {
            if (_revision == ToolSettings.Revision) return;
            _revision = ToolSettings.Revision;

            var published = ToolRegistry.ListJson();
            _definitionTokens = TokenCounter.Estimate(published.ToString(Newtonsoft.Json.Formatting.None));
            var names = ToolRegistry.EnabledTools().Select(t => t.Name).ToList();
            _toolList.Text = string.Join("\n", names);
            var title = ToolSettings.Current.Compact ? $"{names.Count} herramientas · modo ahorro" : $"{names.Count} herramientas activas";
            _toolTitle.Text = title.ToUpper(CultureInfo.CurrentCulture);
        }

        private void Refresh()
        {
            RefreshTools();
            var usage = TokenCounter.Snapshot();
            long sent = usage.Sum(u => u.SentTokens), received = usage.Sum(u => u.ReceivedTokens);

            _total.Text = "≈ " + N(sent + received) + " tokens";
            var text = $"{usage.Sum(u => u.Calls)} llamadas · enviados {N(sent)} · recibidos {N(received)}\n" +
                       $"Definiciones de herramientas: ≈ {N(_definitionTokens)} (aparte; depende del cliente)";
            if (usage.Count > 0)
                text += "\n\nMayor consumo:\n" + string.Join("\n", usage.Take(3).Select(u => $"  {u.Tool} × {u.Calls}: {N(u.Total)}"));
            text += "\n\nNo incluye la conversación ni el razonamiento de la IA.";
            _detail.Text = text;
        }

        private static string N(long value) => value.ToString("N0", CultureInfo.CurrentCulture);

        private static TextBlock Mono(double size) => new TextBlock
        {
            FontFamily = new FontFamily("Consolas"), FontSize = size, Foreground = DjTheme.B(DjTheme.Grafito), TextWrapping = TextWrapping.Wrap
        };

        /// <summary>Tarjeta blanca de esquinas rectas con barra superior de color (6 px) y un título en label.</summary>
        private static Border Card(string label, string value, Color bar, UIElement extra = null)
        {
            var stack = new StackPanel { Margin = new Thickness(18, 14, 18, 14) };
            stack.Children.Add(DjTheme.Label(label));
            if (value != null)
            {
                var text = Mono(13);
                text.Text = value;
                text.Margin = new Thickness(0, 6, 0, 0);
                stack.Children.Add(text);
            }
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
