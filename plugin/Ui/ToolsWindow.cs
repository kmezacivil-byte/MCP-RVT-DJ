#nullable disable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DjRevitMcp.Ui
{
    /// <summary>
    /// Gestor de herramientas: el usuario elige cuáles ve la IA y si usa el modo ahorro.
    /// Los cambios se aplican al pulsar Aplicar (cada cambio obliga al cliente a releer la lista).
    /// </summary>
    internal sealed class ToolsWindow : Window
    {
        private readonly Dictionary<string, CheckBox> _tools = new Dictionary<string, CheckBox>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, long> _cost = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        private readonly CheckBox _compact = Check("Modo ahorro (la IA pide cada herramienta cuando la necesita)");
        private readonly TextBlock _estimate = DjTheme.Body("");
        private readonly TextBlock _saved = DjTheme.Body("", true);

        public ToolsWindow()
        {
            Title = "Digital Jump · Herramientas MCP";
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

            var footer = new StackPanel { Margin = new Thickness(32, 12, 22, 20) };
            _estimate.FontWeight = FontWeights.SemiBold;
            footer.Children.Add(_estimate);
            _saved.FontSize = 12.5;
            _saved.Margin = new Thickness(0, 2, 0, 0);
            footer.Children.Add(_saved);
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
            buttons.Children.Add(DjTheme.Button("Aplicar", true, (s, e) => Apply()));
            buttons.Children.Add(DjTheme.Button("Cerrar", false, (s, e) => Close()));
            footer.Children.Add(buttons);
            DockPanel.SetDock(footer, Dock.Bottom);
            root.Children.Add(footer);

            var body = new StackPanel { Margin = new Thickness(32, 24, 32, 0) };
            body.Children.Add(DjTheme.Label("MCP Revit · Herramientas"));
            body.Children.Add(DjTheme.Title("Carga solo lo que vas a usar"));
            body.Children.Add(DjTheme.Body("Cada herramienta publicada ocupa contexto en tu IA, aunque no la use.", true));

            var state = ToolSettings.Current;
            _compact.IsChecked = state.Compact;
            _compact.FontWeight = FontWeights.SemiBold;
            _compact.Margin = new Thickness(0, 18, 0, 0);
            _compact.Click += (s, e) => Recalculate();
            body.Children.Add(_compact);

            var presets = new WrapPanel { Margin = new Thickness(0, 16, 0, 0) };
            presets.Children.Add(Preset("Todo", ToolRegistry.Groups.Select(g => g.Name).ToArray()));
            presets.Children.Add(Preset("Consulta", "consulta"));
            presets.Children.Add(Preset("Arquitectura", "consulta", "general", "arquitectura"));
            presets.Children.Add(Preset("Estructura", "consulta", "general", "estructura"));
            presets.Children.Add(Preset("MEP", "consulta", "general", "instalaciones"));
            body.Children.Add(presets);

            foreach (var (name, tools) in ToolRegistry.Groups)
            {
                body.Children.Add(Spaced(DjTheme.Label(name), 18));
                var panel = new WrapPanel();
                foreach (var toolName in tools)
                {
                    var tool = ToolRegistry.Find(toolName);
                    if (tool == null || !ToolRegistry.Visible(tool)) continue;

                    var box = Check(toolName);
                    box.Width = 225;
                    box.Margin = new Thickness(0, 7, 0, 0);
                    box.ToolTip = tool.Description;
                    box.IsChecked = state.IsEnabled(toolName);
                    box.Click += (s, e) => Recalculate();
                    _tools[toolName] = box;
                    _cost[toolName] = TokenCounter.Estimate(ToolRegistry.DefinitionsJson(new[] { tool }).ToString(Newtonsoft.Json.Formatting.None));
                    panel.Children.Add(box);
                }
                body.Children.Add(panel);
            }

            root.Children.Add(new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
            Content = root;
            Recalculate();
        }

        private Button Preset(string text, params string[] groups)
        {
            var button = DjTheme.Button(text, false, (s, e) => Select(groups));
            button.Padding = new Thickness(6, 6, 6, 6);   // los cinco en una sola fila
            button.Margin = new Thickness(0, 0, 5, 0);
            button.FontSize = 11;
            return button;
        }

        private void Select(string[] groups)
        {
            var on = new HashSet<string>(ToolRegistry.Groups.Where(g => groups.Contains(g.Name)).SelectMany(g => g.Tools), StringComparer.OrdinalIgnoreCase);
            foreach (var pair in _tools) pair.Value.IsChecked = on.Contains(pair.Key);
            Recalculate();
        }

        // Estimación de la selección que se ve en pantalla, aunque todavía no esté aplicada.
        private void Recalculate()
        {
            var count = _tools.Count(p => p.Value.IsChecked == true);
            var full = _tools.Where(p => p.Value.IsChecked == true).Sum(p => _cost[p.Key]);
            var everything = _cost.Values.Sum();

            if (_compact.IsChecked == true)
            {
                // El catálogo de nombres crece con la selección: se estima sobre el texto real de los dos accesos.
                var gateway = TokenCounter.Estimate(ToolGateway.ListJson(n => _tools.TryGetValue(n, out var box) && box.IsChecked == true).ToString(Newtonsoft.Json.Formatting.None));
                _estimate.Text = $"{count} herramientas · definiciones ≈ {N(gateway)} tokens";
                _saved.Text = $"Sin modo ahorro serían ≈ {N(full)}. Cada herramienta que la IA consulte suma su definición.";
            }
            else
            {
                _estimate.Text = $"{count} herramientas · definiciones ≈ {N(full)} tokens";
                _saved.Text = $"Con todas activas serían ≈ {N(everything)}.";
            }
        }

        private void Apply()
        {
            var disabled = _tools.Where(p => p.Value.IsChecked != true).Select(p => p.Key).ToList();
            var saved = ToolSettings.Save(_compact.IsChecked == true, disabled);
            Recalculate();
            _saved.Text = saved
                ? "Aplicado. Si tu cliente de IA no actualiza la lista, reinícialo o abre un chat nuevo."
                : "Aplicado solo para esta sesión: no se pudo guardar tools.json.";
        }

        private static string N(long value) => value.ToString("N0", CultureInfo.CurrentCulture);

        private static T Spaced<T>(T element, double top) where T : FrameworkElement
        {
            element.Margin = new Thickness(0, top, 0, 0);
            return element;
        }

        // El nombre va en un TextBlock para que los guiones bajos no se tomen como teclas de acceso.
        private static CheckBox Check(string text) => new CheckBox
        {
            Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap },
            FontFamily = DjTheme.Sg, FontSize = 13, Foreground = DjTheme.B(DjTheme.Grafito),
            VerticalContentAlignment = VerticalAlignment.Center
        };
    }
}
