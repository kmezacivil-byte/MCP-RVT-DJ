#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace DjRevitMcp
{
    /// <summary>
    /// Qué herramientas quiere publicar el usuario y de qué forma. Se guarda en tools.json (carpeta de datos del plugin).
    /// La lee el hilo HTTP y la cambia la ventana de Revit: cada cambio sustituye la instantánea completa.
    /// Se guardan las DESACTIVADAS, así una herramienta nueva de una versión posterior nace activa.
    /// </summary>
    public static class ToolSettings
    {
        public sealed class State
        {
            public readonly bool Compact;
            private readonly HashSet<string> _disabled;

            public State(bool compact, IEnumerable<string> disabled)
            {
                Compact = compact;
                _disabled = new HashSet<string>(disabled ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            }

            public bool IsEnabled(string tool) => !_disabled.Contains(tool);
            public IEnumerable<string> Disabled => _disabled.OrderBy(n => n, StringComparer.Ordinal);
        }

        private static volatile State _current;
        private static volatile int _revision;

        public static string FilePath { get; set; }

        /// <summary>Aumenta con cada cambio; las ventanas lo usan para saber si deben redibujar.</summary>
        public static int Revision => _revision;

        public static State Current => _current ?? (_current = Load());

        /// <summary>Aplica y guarda. Si no se puede escribir el archivo, el cambio vale igual para esta sesión y se devuelve false.</summary>
        public static bool Save(bool compact, IEnumerable<string> disabled)
        {
            var state = new State(compact, disabled);
            _current = state;
            _revision++;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllText(FilePath, new JObject
                {
                    ["modo_ahorro"] = state.Compact,
                    ["desactivadas"] = new JArray(state.Disabled)
                }.ToString());
                return true;
            }
            catch (Exception) { return false; }
        }

        private static State Load()
        {
            try
            {
                if (FilePath != null && File.Exists(FilePath))
                {
                    var o = JObject.Parse(File.ReadAllText(FilePath));
                    return new State((bool?)o["modo_ahorro"] ?? false, (o["desactivadas"] as JArray)?.Select(t => (string)t));
                }
            }
            catch (Exception) { /* archivo dañado: se usan los valores por defecto */ }
            return new State(false, null);
        }
    }
}
