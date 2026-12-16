#nullable disable
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Newtonsoft.Json.Linq;
using System.Linq;

namespace DjRevitMcp.Handlers
{
    public class CreateColumnTool : McpTool
    {
        public override string Name => "create_column";
        public override string Description =>
            "Coloca una columna (estructural o arquitectónica) en un punto en metros. Llega hasta nivel_superior o, " +
            "si no se indica, mide altura_m (3.0 por defecto).";
        public override bool ReadOnly => false;

        public override JObject InputSchema => Schema.Object(new[] { "x", "y" },
            ("x", "number", "X (m)"), ("y", "number", "Y (m)"),
            ("familia", "string", "Familia (get_families con \"columnas_estructurales\" o \"columnas\"); vacío = la primera, estructural si hay"),
            ("tipo", "string", "Nombre del tipo; vacío = el primero"),
            ("nivel", "string", "Nivel de base; vacío = el más bajo"),
            ("nivel_superior", "string", "Nivel donde termina (opcional)"),
            ("altura_m", "number", "Altura si no hay nivel_superior (3.0 por defecto)"));

        public override object Run(ToolArgs args, ToolContext ctx)
        {
            var doc = ctx.RequireDoc();
            var symbol = ToolHelpers.FindSymbol(doc, args.Str("familia"), args.Str("tipo"), "columna",
                BuiltInCategory.OST_StructuralColumns, BuiltInCategory.OST_Columns);
            var level = ToolHelpers.FindLevel(doc, args.Str("nivel"));
            var top = args.Str("nivel_superior") != "" ? ToolHelpers.FindLevel(doc, args.Str("nivel_superior")) : null;
            var altura = args.Dbl("altura_m", 3.0);
            if (top != null && top.Elevation <= level.Elevation) throw new ToolException("'nivel_superior' debe estar por encima del nivel de base");
            if (top == null && altura <= 0) throw new ToolException("'altura_m' debe ser positiva");
            var point = new XYZ(ToolHelpers.Feet(args.RequireDbl("x")), ToolHelpers.Feet(args.RequireDbl("y")), level.Elevation);
            var structural = symbol.Category.Id.GetId() == (long)BuiltInCategory.OST_StructuralColumns;

            return ToolHelpers.InTransaction(doc, "Crear columna", () =>
            {
                ToolHelpers.Activate(doc, symbol);
                var column = doc.Create.NewFamilyInstance(point, symbol, level, structural ? StructuralType.Column : StructuralType.NonStructural);
                column.get_Parameter(BuiltInParameter.FAMILY_TOP_LEVEL_PARAM)?.Set((top ?? level).Id);
                column.get_Parameter(BuiltInParameter.FAMILY_TOP_LEVEL_OFFSET_PARAM)?.Set(top != null ? 0 : ToolHelpers.Feet(altura));
                column.get_Parameter(BuiltInParameter.FAMILY_BASE_LEVEL_OFFSET_PARAM)?.Set(0);
                return new
                {
                    id = column.Id.GetId(), familia = symbol.FamilyName, tipo = ToolHelpers.SafeName(symbol),
                    estructural = structural, nivel = level.Name,
                    nivel_superior = top?.Name,
                    altura_m = Units.M(top != null ? top.Elevation - level.Elevation : ToolHelpers.Feet(altura))
                };
            });
        }
    }

    public class CreateBeamTool : McpTool
    {
        public override string Name => "create_beam";
        public override string Description => "Crea una viga recta entre dos puntos en metros, referida a un nivel.";
        public override bool ReadOnly => false;

        public override JObject InputSchema => Schema.Object(new[] { "x1", "y1", "x2", "y2" },
            ("x1", "number", "X inicial (m)"), ("y1", "number", "Y inicial (m)"), ("z1", "number", "Z inicial sobre el nivel (m, 0 por defecto)"),
            ("x2", "number", "X final (m)"), ("y2", "number", "Y final (m)"), ("z2", "number", "Z final sobre el nivel (m, igual a z1 por defecto)"),
            ("familia", "string", "Familia de viga (ver get_families); vacío = la primera"),
            ("tipo", "string", "Nombre del tipo; vacío = el primero"),
            ("nivel", "string", "Nivel de referencia; vacío = el más bajo"));

        public override object Run(ToolArgs args, ToolContext ctx)
        {
            var doc = ctx.RequireDoc();
            var symbol = ToolHelpers.FindSymbol(doc, args.Str("familia"), args.Str("tipo"), "viga", BuiltInCategory.OST_StructuralFraming);
            var level = ToolHelpers.FindLevel(doc, args.Str("nivel"));
            var z1 = args.Dbl("z1", 0);
            var p1 = new XYZ(ToolHelpers.Feet(args.RequireDbl("x1")), ToolHelpers.Feet(args.RequireDbl("y1")), level.Elevation + ToolHelpers.Feet(z1));
            var p2 = new XYZ(ToolHelpers.Feet(args.RequireDbl("x2")), ToolHelpers.Feet(args.RequireDbl("y2")), level.Elevation + ToolHelpers.Feet(args.Dbl("z2", z1)));
            if (p1.DistanceTo(p2) < 1e-6) throw new ToolException("Los puntos coinciden: la viga no tendría longitud");

            return ToolHelpers.InTransaction(doc, "Crear viga", () =>
            {
                ToolHelpers.Activate(doc, symbol);
                var beam = doc.Create.NewFamilyInstance(Line.CreateBound(p1, p2), symbol, level, StructuralType.Beam);
                return new
                {
                    id = beam.Id.GetId(), familia = symbol.FamilyName, tipo = ToolHelpers.SafeName(symbol),
                    nivel = level.Name, longitud_m = Units.M(p1.DistanceTo(p2))
                };
            });
        }
    }

    public class CreateFoundationTool : McpTool
    {
        public override string Name => "create_foundation";
        public override string Description => "Coloca una zapata aislada (cimentación) en un punto en metros.";
        public override bool ReadOnly => false;

        public override JObject InputSchema => Schema.Object(new[] { "x", "y" },
            ("x", "number", "X (m)"), ("y", "number", "Y (m)"),
            ("z", "number", "Desfase sobre el nivel (m, 0 por defecto; negativo = por debajo)"),
            ("familia", "string", "Familia de cimentación (ver get_families); vacío = la primera"),
            ("tipo", "string", "Nombre del tipo; vacío = el primero"),
            ("nivel", "string", "Nombre del nivel; vacío = el más bajo"));

        public override object Run(ToolArgs args, ToolContext ctx)
        {
            var doc = ctx.RequireDoc();
            var symbol = ToolHelpers.FindSymbol(doc, args.Str("familia"), args.Str("tipo"), "cimentación", BuiltInCategory.OST_StructuralFoundation);
            var level = ToolHelpers.FindLevel(doc, args.Str("nivel"));
            var offset = ToolHelpers.Feet(args.Dbl("z", 0));
            var point = new XYZ(ToolHelpers.Feet(args.RequireDbl("x")), ToolHelpers.Feet(args.RequireDbl("y")), level.Elevation + offset);

            return ToolHelpers.InTransaction(doc, "Crear zapata", () =>
            {
                ToolHelpers.Activate(doc, symbol);
                var footing = doc.Create.NewFamilyInstance(point, symbol, level, StructuralType.Footing);
                var p = footing.get_Parameter(BuiltInParameter.INSTANCE_FREE_HOST_OFFSET_PARAM);
                if (p != null && !p.IsReadOnly) p.Set(offset);
                return new { id = footing.Id.GetId(), familia = symbol.FamilyName, tipo = ToolHelpers.SafeName(symbol), nivel = level.Name };
            });
        }
    }
}
