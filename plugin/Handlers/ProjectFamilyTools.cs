#nullable disable
using Autodesk.Revit.DB;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DjRevitMcp.Handlers
{

    public class GetFamilyGeometryTool : McpTool
    {
        public override string Name => "get_family_geometry";
        public override string Description =>
            "Devuelve la caja envolvente y los sólidos (volumen, área, dimensiones) de un elemento del proyecto (id), " +
            "para verificar dimensiones sin abrir Revit. Medidas en metros.";
        public override string Example => "{\"id\":123456}";

        public override JObject InputSchema => Schema.Object(new[] { "id" },
            ("id", "integer", "Id de un elemento del proyecto (instancia o tipo)"));

        private sealed class Box
        {
            public double[] Min = { double.MaxValue, double.MaxValue, double.MaxValue };
            public double[] Max = { double.MinValue, double.MinValue, double.MinValue };
            public bool Empty => Min[0] == double.MaxValue;
            public void Add(XYZ p) { var c = new[] { p.X, p.Y, p.Z }; for (int i = 0; i < 3; i++) { Min[i] = Math.Min(Min[i], c[i]); Max[i] = Math.Max(Max[i], c[i]); } }
            public void Add(Box b) { if (b.Empty) return; for (int i = 0; i < 3; i++) { Min[i] = Math.Min(Min[i], b.Min[i]); Max[i] = Math.Max(Max[i], b.Max[i]); } }
            public object ToJson() => Empty ? null : (object)new
            {
                min = new { x = Units.M(Min[0]), y = Units.M(Min[1]), z = Units.M(Min[2]) },
                max = new { x = Units.M(Max[0]), y = Units.M(Max[1]), z = Units.M(Max[2]) },
                dimensiones_m = new { x = Units.M(Max[0] - Min[0]), y = Units.M(Max[1] - Min[1]), z = Units.M(Max[2] - Min[2]) }
            };
        }

        private static IEnumerable<Solid> Walk(GeometryObject o)
        {
            if (o is Solid s && s.Volume > 1e-9) yield return s;
            else if (o is GeometryInstance gi)
                foreach (var child in gi.GetInstanceGeometry())
                    foreach (var r in Walk(child)) yield return r;
        }

        private static List<Solid> Solids(Element e)
        {
            var geometry = e.get_Geometry(new Options { DetailLevel = ViewDetailLevel.Fine });
            var list = new List<Solid>();
            if (geometry != null) foreach (var o in geometry) list.AddRange(Walk(o));
            return list;
        }

        private static object Summarize(Element e, out Box box)
        {
            box = new Box();
            var solids = Solids(e);
            var rows = new List<object>();
            foreach (var solid in solids)
            {
                var b = new Box();
                foreach (Edge edge in solid.Edges) foreach (var p in edge.Tessellate()) b.Add(p);
                box.Add(b);
                rows.Add(new { volumen_m3 = Units.M3(solid.Volume), area_m2 = Units.M2(solid.SurfaceArea), caras = solid.Faces.Size, caja = b.ToJson() });
            }
            return new { solidos = rows, volumen_total_m3 = Units.M3(solids.Sum(x => x.Volume)) };
        }

        public override object Run(ToolArgs args, ToolContext ctx)
        {
            var doc = ctx.RequireDoc();
            var e = ToolHelpers.RequireElement(doc, args.RequireLong("id"));
            var summary = Summarize(e, out var box);
            return new { id = e.Id.GetId(), nombre = ToolHelpers.SafeName(e), caja_envolvente_m = box.ToJson(), detalle = summary };
        }
    }
}
