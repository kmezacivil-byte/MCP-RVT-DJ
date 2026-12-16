#nullable disable
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DjRevitMcp.Ui
{
    /// <summary>
    /// Sistema visual de Digital Jump para WPF (Guía de marca v1.1): fondo Gris claro, Grafito, Amarillo Señal para la acción,
    /// Verde Obra en labels, esquinas rectas (radio 0), franja amarilla y verde de proporción 4:1. Tipografía: Sora (títulos) y
    /// Space Grotesk (labels, cuerpo corto, botones) si están instaladas; si no, Segoe UI y Arial.
    /// Todo se construye en código: sin BAML ni URIs pack://, que dentro de Revit fallan según cómo se cargue el ensamblado.
    /// </summary>
    internal static class DjTheme
    {
        public static readonly Color GrisOscuro = Color.FromRgb(0x12, 0x11, 0x10);
        public static readonly Color Grafito = Color.FromRgb(0x22, 0x20, 0x1E);
        public static readonly Color GrisClaro = Color.FromRgb(0xEF, 0xED, 0xE8);
        public static readonly Color Papel = Color.FromRgb(0xFF, 0xFF, 0xFF);
        public static readonly Color Amarillo = Color.FromRgb(0xF2, 0xB6, 0x00);
        public static readonly Color VerdeObra = Color.FromRgb(0x1E, 0x6B, 0x58);
        public static readonly Color VerdeClaro = Color.FromRgb(0x5F, 0xB8, 0x9E);
        public static readonly Color InkMuted = Color.FromRgb(0x5F, 0x5C, 0x55);
        public static readonly Color Line = Color.FromRgb(0xDA, 0xD6, 0xCB);
        public static readonly Color Link = Color.FromRgb(0x34, 0x79, 0xAB);

        public static Brush B(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }

        public static readonly FontFamily Display = new FontFamily("Sora, Space Grotesk, Segoe UI, Arial");
        public static readonly FontFamily Sg = new FontFamily("Space Grotesk, Segoe UI, Arial");
        public static readonly FontFamily Largo = new FontFamily("Arial");

        public static BitmapImage Principal => Load("dj-principal.png");
        public static BitmapImage Monogram => Load("dj-monograma.png");

        private static BitmapImage Load(string resource)
        {
            try
            {
                using (var stream = typeof(DjTheme).Assembly.GetManifestResourceStream(resource))
                {
                    if (stream == null) return null;
                    var image = new BitmapImage();
                    image.BeginInit();
                    image.CacheOption = BitmapCacheOption.OnLoad;
                    image.StreamSource = stream;
                    image.EndInit();
                    image.Freeze();
                    return image;
                }
            }
            catch { return null; }
        }

        /// <summary>Franja de marca horizontal: amarillo y Verde Claro en proporción 4:1, 6 px.</summary>
        public static Grid Franja()
        {
            var g = new Grid { Height = 6 };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var a = new Border { Background = B(Amarillo) };
            var v = new Border { Background = B(VerdeClaro) };
            Grid.SetColumn(v, 1);
            g.Children.Add(a); g.Children.Add(v);
            return g;
        }

        /// <summary>Label: Space Grotesk 700, mayúsculas, en Verde Obra.</summary>
        public static TextBlock Label(string text) => new TextBlock
        {
            Text = text.ToUpperInvariant(), FontFamily = Sg, FontWeight = FontWeights.Bold, FontSize = 12,
            Foreground = B(VerdeObra)
        };

        public static TextBlock Title(string text) => new TextBlock
        {
            Text = text, FontFamily = Display, FontWeight = FontWeights.Bold, FontSize = 24, Foreground = B(Grafito),
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0)
        };

        public static TextBlock Body(string text, bool muted = false) => new TextBlock
        {
            Text = text, FontFamily = Sg, FontSize = 14, TextWrapping = TextWrapping.Wrap,
            Foreground = B(muted ? InkMuted : Grafito), Margin = new Thickness(0, 8, 0, 0)
        };

        private const string ButtonTemplate =
            "<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'>" +
            "<Border x:Name='bd' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' " +
            "BorderThickness='2' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>" +
            "<ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='bd' Property='Opacity' Value='0.88'/></Trigger>" +
            "<Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='bd' Property='BorderBrush' Value='#3479AB'/></Trigger></ControlTemplate.Triggers></ControlTemplate>";

        /// <summary>Botón recto (radio 0). Acción = amarillo con texto Gris Oscuro; contorno = transparente con borde Grafito.</summary>
        public static Button Button(string text, bool accion, RoutedEventHandler onClick)
        {
            var b = new Button
            {
                Content = new TextBlock { Text = text.ToUpperInvariant() },
                FontFamily = Sg, FontWeight = FontWeights.SemiBold, FontSize = 12.5,
                Background = accion ? B(Amarillo) : Brushes.Transparent,
                Foreground = B(accion ? GrisOscuro : Grafito),
                BorderBrush = B(accion ? Amarillo : Grafito),
                Template = (ControlTemplate)XamlReader.Parse(ButtonTemplate),
                Padding = new Thickness(18, 9, 18, 9), Margin = new Thickness(0, 0, 10, 0), Cursor = System.Windows.Input.Cursors.Hand
            };
            b.Click += onClick;
            return b;
        }
    }
}
