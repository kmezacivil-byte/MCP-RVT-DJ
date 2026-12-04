#nullable disable
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DjRevitMcp.Handlers
{
    public class GetSystemTypesTool : McpTool
    {
        public override string Name => "get_system_types";
        public override string Description =>
            "Tipos de familias de sistema que get_families no devuelve: muros, pisos, techos o cielorrasos. " +
            "Úsala para saber el nombre exacto antes de crear o cambiar tipos.";

        public override JObject InputSchema => Schema.Object(new[] { "clase" },
            ("clase", "string", "\"muro\", \"piso\", \"techo\" o \"cielorraso\""));

        public override object Run(ToolArgs args, ToolContext ctx)
        {
            var doc = ctx.RequireDoc();
            var clase = args.RequireStr("clase").ToLowerInvariant();
            Type type;
            switch (clase)
            {
                case "muro": case "wall": type = typeof(WallType); break;
                case "piso": case "floor": type = typeof(FloorType); break;
                case "techo": case "roof": type = typeof(RoofType); break;
                case "cielorraso": case "ceiling": type = typeof(CeilingType); break;
                default: throw new ToolException("'clase' debe ser \"muro\", \"piso\", \"techo\" o \"cielorraso\"");
            }

            var types = new FilteredElementCollector(doc).OfClass(type).Cast<ElementType>()
                .OrderBy(t => ToolHelpers.SafeName(t)).ToList();
            return new
            {
                clase,
                total = types.Count,
                tipos = types.Select(t => new
                {
                    id = t.Id.GetId(),
                    nombre = ToolHelpers.SafeName(t),
                    familia = t.FamilyName,
                    clase_muro = (t as WallType)?.Kind.ToString(),
                    ancho_m = t is WallType w ? (double?)Units.M(w.Width) : null
                })
            };
        }
    }






}
