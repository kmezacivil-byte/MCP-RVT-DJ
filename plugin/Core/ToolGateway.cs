#nullable disable
using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace DjRevitMcp
{
    /// <summary>
    /// Modo ahorro: en vez de publicar todas las definiciones, el cliente ve solo dos herramientas.
    /// 'buscar_herramientas' entrega los argumentos de lo que se vaya a usar y 'usar_herramienta' lo ejecuta.
    /// Así el contexto solo carga lo que la tarea necesita, con cualquier cliente MCP.
    /// </summary>
    public static class ToolGateway
    {
        public const string Search = "buscar_herramientas";
        public const string Use = "usar_herramienta";

        /// <param name="isEnabled">Selección a describir; por defecto, la aplicada. La ventana de herramientas la usa para estimar antes de aplicar.</param>
        public static JArray ListJson(Func<string, bool> isEnabled = null)
        {
            isEnabled = isEnabled ?? ToolSettings.Current.IsEnabled;
            var groups = ToolRegistry.Groups
                .Select(g => new { g.Name, Tools = g.Tools.Where(isEnabled).ToList() })
                .Where(g => g.Tools.Count > 0)
                .Select(g => $"{g.Name}: {string.Join(", ", g.Tools)}");
            var readOnly = ToolRegistry.Groups.SelectMany(x => x.Tools).Where(isEnabled).Select(ToolRegistry.Find).All(t => t == null || t.ReadOnly);

            return new JArray(
                Definition(Search,
                    "Devuelve qué hace y qué argumentos recibe cada herramienta de Revit. Llámala antes de usar una herramienta que aún no conozcas; " +
                    "pide juntas todas las que vayas a necesitar. Disponibles por grupo. " + string.Join(". ", groups) + ".",
                    Schema.Object(
                        ("nombres", "string[]", "Herramientas que quieres usar"),
                        ("grupo", "string", "O todas las de un grupo")),
                    true),
                Definition(Use,
                    "Ejecuta una herramienta de Revit con los argumentos que indica " + Search + ".",
                    Schema.Object(new[] { "nombre" },
                        ("nombre", "string", "Nombre de la herramienta"),
                        ("argumentos", "object", "Argumentos de esa herramienta")),
                    readOnly));
        }

        private static JObject Definition(string name, string description, JObject schema, bool readOnly) => new JObject
        {
            ["name"] = name,
            ["description"] = description,
            ["inputSchema"] = schema,
            ["annotations"] = new JObject { ["readOnlyHint"] = readOnly, ["destructiveHint"] = false, ["openWorldHint"] = false }
        };

        /// <summary>Respuesta de buscar_herramientas. No toca la API de Revit, así que responde sin pasar por su hilo.</summary>
        public static string Find(JObject arguments)
        {
            var args = new ToolArgs(arguments);
            var names = args.StrList("nombres");
            var group = args.Str("grupo").Trim();
            if (group.Length > 0)
            {
                var match = ToolRegistry.Groups.FirstOrDefault(g => string.Equals(g.Name, group, StringComparison.OrdinalIgnoreCase));
                if (match.Name == null)
                    return $"No existe el grupo '{group}'. Grupos: {string.Join(", ", ToolRegistry.Groups.Select(g => g.Name))}.";
                names.AddRange(match.Tools);
            }
            if (names.Count == 0) return "Indica 'nombres' o 'grupo'.";

            var found = new JArray();
            var missing = new List<string>();
            foreach (var name in names.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                var tool = ToolRegistry.Find(name);
                if (tool != null && ToolRegistry.Enabled(tool))
                    found.Add(new JObject
                    {
                        ["nombre"] = tool.Name,
                        ["descripcion"] = ToolRegistry.Description(tool),
                        ["argumentos"] = tool.InputSchema
                    });
                else missing.Add(name);
            }

            var result = new JObject { ["herramientas"] = found };
            if (missing.Count > 0) result["no_disponibles"] = new JArray(missing);
            return result.ToString(Formatting.None);
        }

        /// <summary>Saca de usar_herramienta el nombre y los argumentos reales. Admite 'argumentos' como objeto o como texto JSON.</summary>
        public static (string name, JObject arguments) Unwrap(JObject wrapper)
        {
            var name = new ToolArgs(wrapper).RequireStr("nombre");
            var raw = wrapper["argumentos"];
            if (raw == null || raw.Type == JTokenType.Null) return (name, new JObject());
            if (raw is JObject o) return (name, o);
            if (raw.Type == JTokenType.String)
            {
                var text = ((string)raw).Trim();
                if (text.Length == 0) return (name, new JObject());
                try { return (name, JObject.Parse(text)); }
                catch (JsonException) { }
            }
            throw new ToolException("'argumentos' debe ser un objeto JSON");
        }
    }
}
