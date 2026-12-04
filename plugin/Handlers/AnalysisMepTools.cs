#nullable disable
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Mechanical;
using Autodesk.Revit.DB.Plumbing;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace DjRevitMcp.Handlers
{
    public class DetectClashesTool : McpTool
    {
        private const int MaxFirstSet = 1000;
        private const int BudgetSeconds = 40;   // por debajo del tiempo máximo de 60 s del despachador

        public override string Name => "detect_clashes";
        public override string Description =>
            "Detecta interferencias geométricas entre dos categorías (p.ej. ductos contra vigas). " +
            "Recorre hasta 1000 elementos de la primera categoría y se detiene a los 40 s, indicándolo en 'incompleto'. " +
            "Si ambas categorías son la misma, busca choques entre sus propios elementos.";

        public override JObject InputSchema => Schema.Object(new[] { "categoria_a", "categoria_b" },
            ("categoria_a", "string", "Alias o nombre de la primera categoría"),
            ("categoria_b", "string", "Alias o nombre de la segunda categoría"),
            ("tolerancia_m", "number", "Margen en metros para considerar cercanía (0 por defecto)"),
            ("limite", "integer", "Máximo de interferencias a devolver (100 por defecto)"));

        public override object Run(ToolArgs args, ToolContext ctx)
        {
            var doc = ctx.RequireDoc();
            var filterB = Categories.Filter(doc, args.RequireStr("categoria_b"));
            var setA = ToolHelpers.Instances(doc, args.RequireStr("categoria_a")).ToList();
            bool same = args.Str("categoria_a").Equals(args.Str("categoria_b"), StringComparison.OrdinalIgnoreCase);
            double tol = args.Dbl("tolerancia_m", 0) / Units.FeetToMeters;
            int limite = args.Limit();

            var clashes = new List<object>();
            var seen = new HashSet<string>();
            var clock = Stopwatch.StartNew();
            int analyzed = 0;
            bool incomplete = setA.Count > MaxFirstSet;

            foreach (var a in setA.Take(MaxFirstSet))
            {
                if (clock.Elapsed.TotalSeconds > BudgetSeconds) { incomplete = true; break; }
                analyzed++;

                var bb = a.get_BoundingBox(null);
                if (bb == null) continue;
                var outline = new Outline(bb.Min - new XYZ(tol, tol, tol), bb.Max + new XYZ(tol, tol, tol));

                ICollection<ElementId> hits;
                try
                {
                    hits = new FilteredElementCollector(doc).WhereElementIsNotElementType()
                        .WherePasses(filterB)
                        .WherePasses(new BoundingBoxIntersectsFilter(outline))
                        .WherePasses(new ElementIntersectsElementFilter(a))
                        .ToElementIds();
                }
                catch (Autodesk.Revit.Exceptions.ArgumentException) { continue; }   // sin geometría sólida

                foreach (var hitId in hits)
                {
                    if (hitId == a.Id) continue;
                    var key = same
                        ? Math.Min(a.Id.GetId(), hitId.GetId()) + "-" + Math.Max(a.Id.GetId(), hitId.GetId())
                        : a.Id.GetId() + "-" + hitId.GetId();
                    if (!seen.Add(key)) continue;
                    if (clashes.Count < limite)
                        clashes.Add(new { a = ToolHelpers.Brief(doc, a), b = ToolHelpers.Brief(doc, doc.GetElement(hitId)) });
                }
            }

            return new
            {
                elementos_analizados = analyzed,
                total_interferencias = seen.Count,
                devueltas = clashes.Count,
                incompleto = incomplete,
                interferencias = clashes
            };
        }
    }

    public class GetMepTypesTool : McpTool
    {
        public override string Name => "get_mep_types";
        public override string Description =>
            "Tipos de ducto, tipos de tubería y tipos de sistema (mecánico y de tuberías) disponibles, " +
            "para usar con create_duct y create_pipe.";

        public override object Run(ToolArgs args, ToolContext ctx)
        {
            var doc = ctx.RequireDoc();
            List<string> Names<T>() where T : Element =>
                new FilteredElementCollector(doc).OfClass(typeof(T)).Cast<T>()
                    .Select(t => ToolHelpers.SafeName(t)).OrderBy(n => n).ToList();

            return new
            {
                tipos_ducto = Names<DuctType>(),
                tipos_tuberia = Names<PipeType>(),
                sistemas_mecanicos = Names<MechanicalSystemType>(),
                sistemas_tuberias = Names<PipingSystemType>()
            };
        }
    }


}
