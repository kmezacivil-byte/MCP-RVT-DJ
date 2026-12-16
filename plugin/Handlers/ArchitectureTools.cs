#nullable disable
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Structure;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DjRevitMcp.Handlers
{
    public class CreateLevelTool : McpTool
    {
        public override string Name => "create_level";
        public override string Description => "Crea un nivel a una elevación en metros. No crea su vista de planta.";
        public override bool ReadOnly => false;

        public override JObject InputSchema => Schema.Object(new[] { "nombre", "elevacion_m" },
            ("nombre", "string", "Nombre del nivel"),
            ("elevacion_m", "number", "Elevación en metros"));

        public override object Run(ToolArgs args, ToolContext ctx)
        {
            var doc = ctx.RequireDoc();
            var nombre = args.RequireStr("nombre");
            var elevation = ToolHelpers.Feet(args.RequireDbl("elevacion_m"));

            return ToolHelpers.InTransaction(doc, "Crear nivel", () =>
            {
                var level = Level.Create(doc, elevation);
                try { level.Name = nombre; }
                catch (Autodesk.Revit.Exceptions.ArgumentException) { throw new ToolException($"Ya existe un nivel llamado '{nombre}'"); }
                return new { id = level.Id.GetId(), nombre = level.Name, elevacion_m = Units.M(level.Elevation) };
            });
        }
    }

    public class CreateGridTool : McpTool
    {
        public override string Name => "create_grid";
        public override string Description => "Crea un eje (rejilla) recto entre dos puntos en metros.";
        public override bool ReadOnly => false;

        public override JObject InputSchema => Schema.Object(new[] { "x1", "y1", "x2", "y2" },
            ("x1", "number", "X inicial (m)"), ("y1", "number", "Y inicial (m)"),
            ("x2", "number", "X final (m)"), ("y2", "number", "Y final (m)"),
            ("nombre", "string", "Nombre del eje, p.ej. \"A\" o \"1\" (opcional)"));

        public override object Run(ToolArgs args, ToolContext ctx)
        {
            var doc = ctx.RequireDoc();
            var p1 = new XYZ(ToolHelpers.Feet(args.RequireDbl("x1")), ToolHelpers.Feet(args.RequireDbl("y1")), 0);
            var p2 = new XYZ(ToolHelpers.Feet(args.RequireDbl("x2")), ToolHelpers.Feet(args.RequireDbl("y2")), 0);
            if (p1.DistanceTo(p2) < 1e-6) throw new ToolException("Los puntos coinciden: el eje no tendría longitud");
            var nombre = args.Str("nombre");

            return ToolHelpers.InTransaction(doc, "Crear eje", () =>
            {
                var grid = Grid.Create(doc, Line.CreateBound(p1, p2));
                if (nombre != "")
                {
                    try { grid.Name = nombre; }
                    catch (Autodesk.Revit.Exceptions.ArgumentException) { throw new ToolException($"Ya existe un eje llamado '{nombre}'"); }
                }
                return new { id = grid.Id.GetId(), nombre = grid.Name };
            });
        }
    }

    public class CreateWallTool : McpTool
    {
        public override string Name => "create_wall";
        public override string Description => "Crea un muro recto entre dos puntos en metros.";
        public override bool ReadOnly => false;

        public override JObject InputSchema => Schema.Object(new[] { "x1", "y1", "x2", "y2" },
            ("x1", "number", "X inicial (m)"), ("y1", "number", "Y inicial (m)"),
            ("x2", "number", "X final (m)"), ("y2", "number", "Y final (m)"),
            ("nivel", "string", "Nombre del nivel; vacío = el más bajo"),
            ("tipo_muro", "string", "Nombre del tipo de muro (ver get_system_types); vacío = un muro básico genérico"),
            ("altura_m", "number", "Altura en metros (3.0 por defecto)"));

        public override object Run(ToolArgs args, ToolContext ctx)
        {
            var doc = ctx.RequireDoc();
            var level = ToolHelpers.FindLevel(doc, args.Str("nivel"));
            var wallType = args.Str("tipo_muro") != "" ? ToolHelpers.FindType<WallType>(doc, args.Str("tipo_muro"), "tipos de muro") : DefaultTypes.Wall(doc);
            var altura = args.Dbl("altura_m", 3.0);
            if (altura <= 0) throw new ToolException("'altura_m' debe ser positiva");
            var p1 = new XYZ(ToolHelpers.Feet(args.RequireDbl("x1")), ToolHelpers.Feet(args.RequireDbl("y1")), level.Elevation);
            var p2 = new XYZ(ToolHelpers.Feet(args.RequireDbl("x2")), ToolHelpers.Feet(args.RequireDbl("y2")), level.Elevation);
            if (p1.DistanceTo(p2) < 1e-6) throw new ToolException("Los puntos coinciden: el muro no tendría longitud");

            return ToolHelpers.InTransaction(doc, "Crear muro", () =>
            {
                var wall = Wall.Create(doc, Line.CreateBound(p1, p2), wallType.Id, level.Id, ToolHelpers.Feet(altura), 0, false, false);
                return new { id = wall.Id.GetId(), tipo = wallType.Name, nivel = level.Name, longitud_m = Units.M(p1.DistanceTo(p2)), altura_m = altura };
            });
        }
    }

    public class CreateFloorTool : McpTool
    {
        public override string Name => "create_floor";
        public override string Description => "Crea un piso (losa) a partir de un polígono cerrado [[x,y],...] en metros, sobre un nivel.";
        public override bool ReadOnly => false;

        public override JObject InputSchema => Schema.Object(new[] { "puntos" },
            ("puntos", "number[][]", "Vértices del contorno en orden: [[x,y],...] (m), mínimo 3"),
            ("nivel", "string", "Nombre del nivel; vacío = el más bajo"),
            ("tipo_piso", "string", "Nombre del tipo de piso; vacío = el primero"));

        public override object Run(ToolArgs args, ToolContext ctx)
        {
            var doc = ctx.RequireDoc();
            var pts = args.Points("puntos", 3);
            var level = ToolHelpers.FindLevel(doc, args.Str("nivel"));
            var floorType = ToolHelpers.FindType<FloorType>(doc, args.Str("tipo_piso"), "tipos de piso");
            var lines = Outlines.Closed(pts, level.Elevation);

            return ToolHelpers.InTransaction(doc, "Crear piso", () =>
            {
#if REVIT2021
                var curves = new CurveArray();
                foreach (var l in lines) curves.Append(l);
                var floor = doc.Create.NewFloor(curves, floorType, level, false);
#else
                var floor = Floor.Create(doc, new List<CurveLoop> { CurveLoop.Create(lines.Cast<Curve>().ToList()) }, floorType.Id, level.Id);
#endif
                return new { id = floor.Id.GetId(), tipo = floorType.Name, nivel = level.Name, vertices = pts.Count };
            });
        }
    }

    public class CreateRoofTool : McpTool
    {
        public override string Name => "create_roof";
        public override string Description =>
            "Crea un techo a partir de un polígono cerrado [[x,y],...] en metros. Sin pendiente_grados queda plano; " +
            "con pendiente se inclinan todos los lados.";
        public override bool ReadOnly => false;

        public override JObject InputSchema => Schema.Object(new[] { "puntos" },
            ("puntos", "number[][]", "Vértices del contorno en orden: [[x,y],...] (m), mínimo 3"),
            ("nivel", "string", "Nivel de base del techo; vacío = el más alto"),
            ("tipo_techo", "string", "Nombre del tipo de techo; vacío = una cubierta básica genérica"),
            ("pendiente_grados", "number", "Inclinación de los lados en grados (opcional)"));

        public override object Run(ToolArgs args, ToolContext ctx)
        {
            var doc = ctx.RequireDoc();
            var pts = args.Points("puntos", 3);
            var level = args.Str("nivel") != "" ? ToolHelpers.FindLevel(doc, args.Str("nivel"))
                : new FilteredElementCollector(doc).OfClass(typeof(Level)).Cast<Level>().OrderByDescending(l => l.Elevation).FirstOrDefault();
            if (level == null) throw new ToolException("El proyecto no tiene niveles");
            var roofType = args.Str("tipo_techo") != "" ? ToolHelpers.FindType<RoofType>(doc, args.Str("tipo_techo"), "tipos de techo") : DefaultTypes.Roof(doc);
            var degrees = args.Dbl("pendiente_grados", 0);
            if (degrees < 0 || degrees >= 90) throw new ToolException("'pendiente_grados' debe estar entre 0 y 90");

            var curves = new CurveArray();
            foreach (var line in Outlines.Closed(pts, level.Elevation)) curves.Append(line);

            return ToolHelpers.InTransaction(doc, "Crear techo", () =>
            {
                var mapping = new ModelCurveArray();
                var roof = doc.Create.NewFootPrintRoof(curves, level, roofType, out mapping);
                if (degrees > 0)
                    foreach (ModelCurve side in mapping)
                    {
                        roof.set_DefinesSlope(side, true);
                        roof.set_SlopeAngle(side, Math.Tan(degrees * Math.PI / 180.0));
                    }
                return new { id = roof.Id.GetId(), tipo = roofType.Name, nivel = level.Name, pendiente_grados = degrees };
            });
        }
    }

    /// <summary>Tipo cuando no se indica: el primero del proyecto suele ser un muro cortina o una cristalera, que no es lo esperado.</summary>
    internal static class DefaultTypes
    {
        public static WallType Wall(Document doc) =>
            Pick(new FilteredElementCollector(doc).OfClass(typeof(WallType)).Cast<WallType>().Where(t => t.Kind == WallKind.Basic),
                 "No hay muros básicos en el proyecto: indica 'tipo_muro'");

        public static RoofType Roof(Document doc) =>
            Pick(new FilteredElementCollector(doc).OfClass(typeof(RoofType)).Cast<RoofType>().Where(t => t.GetCompoundStructure() != null),
                 "No hay cubiertas básicas en el proyecto: indica 'tipo_techo'");

        private static T Pick<T>(IEnumerable<T> types, string error) where T : ElementType
        {
            var list = types.OrderBy(ToolHelpers.SafeName, StringComparer.Ordinal).ToList();
            var generic = list.FirstOrDefault(t => ToolHelpers.SafeName(t).StartsWith("Gen", StringComparison.OrdinalIgnoreCase));
            return generic ?? list.FirstOrDefault() ?? throw new ToolException(error);
        }
    }

    internal static class Outlines
    {
        /// <summary>Contorno cerrado a partir de vértices en metros, a la cota dada (pies).</summary>
        public static List<Line> Closed(List<double[]> pts, double z)
        {
            var xyz = pts.Select(p => new XYZ(ToolHelpers.Feet(p[0]), ToolHelpers.Feet(p[1]), z)).ToList();
            var lines = new List<Line>();
            for (int i = 0; i < xyz.Count; i++)
            {
                var a = xyz[i];
                var b = xyz[(i + 1) % xyz.Count];
                if (a.DistanceTo(b) < 1e-6) throw new ToolException("Hay dos vértices consecutivos iguales");
                lines.Add(Line.CreateBound(a, b));
            }
            return lines;
        }
    }

    /// <summary>Base de puertas y ventanas: se alojan en un muro, a una distancia desde su inicio.</summary>
    public abstract class CreateHostedTool : McpTool
    {
        protected abstract BuiltInCategory Category { get; }
        protected abstract string Label { get; }     // "puerta" / "ventana"
        protected virtual bool HasSill => false;

        public override bool ReadOnly => false;

        public override JObject InputSchema
        {
            get
            {
                var props = new List<(string, string, string)>
                {
                    ("muro_id", "integer", "Id del muro anfitrión"),
                    ("distancia_m", "number", $"Distancia desde el inicio del muro al centro de la {Label} (m)"),
                    ("familia", "string", $"Familia de {Label} (ver get_families); vacío = la primera"),
                    ("tipo", "string", "Nombre del tipo; vacío = el primero"),
                };
                if (HasSill) props.Add(("altura_antepecho_m", "number", "Altura del antepecho en metros (0.9 por defecto)"));
                return Schema.Object(new[] { "muro_id", "distancia_m" }, props.ToArray());
            }
        }

        public override object Run(ToolArgs args, ToolContext ctx)
        {
            var doc = ctx.RequireDoc();
            var wall = ToolHelpers.RequireElement(doc, args.RequireLong("muro_id")) as Wall;
            if (wall == null) throw new ToolException("El id indicado no es un muro");
            var curve = (wall.Location as LocationCurve)?.Curve;
            if (curve == null) throw new ToolException("Ese muro no tiene una línea de ubicación");

            var distance = ToolHelpers.Feet(args.RequireDbl("distancia_m"));
            if (distance < 0 || distance > curve.Length)
                throw new ToolException($"'distancia_m' debe estar entre 0 y {Units.M(curve.Length)} (largo del muro)");

            var symbol = ToolHelpers.FindSymbol(doc, args.Str("familia"), args.Str("tipo"), Label, Category);
            var level = doc.GetElement(wall.LevelId) as Level ?? ToolHelpers.FindLevel(doc, "");
            var sill = HasSill ? ToolHelpers.Feet(args.Dbl("altura_antepecho_m", 0.9)) : 0;
            var onCurve = curve.Evaluate(distance / curve.Length, true);
            var point = new XYZ(onCurve.X, onCurve.Y, level.Elevation + sill);

            return ToolHelpers.InTransaction(doc, "Colocar " + Label, () =>
            {
                ToolHelpers.Activate(doc, symbol);
                var inst = doc.Create.NewFamilyInstance(point, symbol, wall, level, StructuralType.NonStructural);
                if (HasSill) inst.get_Parameter(BuiltInParameter.INSTANCE_SILL_HEIGHT_PARAM)?.Set(sill);
                return new
                {
                    id = inst.Id.GetId(), familia = symbol.FamilyName, tipo = ToolHelpers.SafeName(symbol),
                    muro_id = wall.Id.GetId(), distancia_m = Units.M(distance)
                };
            });
        }
    }

    public class CreateDoorTool : CreateHostedTool
    {
        public override string Name => "create_door";
        public override string Description => "Coloca una puerta en un muro, a una distancia desde el inicio del muro.";
        protected override BuiltInCategory Category => BuiltInCategory.OST_Doors;
        protected override string Label => "puerta";
    }

    public class CreateWindowTool : CreateHostedTool
    {
        public override string Name => "create_window";
        public override string Description => "Coloca una ventana en un muro, a una distancia desde el inicio del muro y con altura de antepecho.";
        protected override BuiltInCategory Category => BuiltInCategory.OST_Windows;
        protected override string Label => "ventana";
        protected override bool HasSill => true;
    }

    public class CreateRoomTool : McpTool
    {
        public override string Name => "create_room";
        public override string Description => "Crea un ambiente en el punto (x, y) en metros, dentro de un recinto cerrado por muros.";
        public override bool ReadOnly => false;

        public override JObject InputSchema => Schema.Object(new[] { "x", "y" },
            ("x", "number", "X de un punto dentro del recinto (m)"), ("y", "number", "Y del punto (m)"),
            ("nivel", "string", "Nombre del nivel; vacío = el más bajo"),
            ("nombre", "string", "Nombre del ambiente (opcional)"),
            ("numero", "string", "Número del ambiente (opcional)"));

        public override object Run(ToolArgs args, ToolContext ctx)
        {
            var doc = ctx.RequireDoc();
            var level = ToolHelpers.FindLevel(doc, args.Str("nivel"));
            var uv = new UV(ToolHelpers.Feet(args.RequireDbl("x")), ToolHelpers.Feet(args.RequireDbl("y")));
            var nombre = args.Str("nombre");
            var numero = args.Str("numero");

            return ToolHelpers.InTransaction(doc, "Crear ambiente", () =>
            {
                var room = doc.Create.NewRoom(level, uv);
                if (room == null) throw new ToolException("Revit no pudo crear el ambiente en ese punto");
                if (nombre != "") room.Name = nombre;
                if (numero != "") room.Number = numero;
                doc.Regenerate();
                return new
                {
                    id = room.Id.GetId(), numero = room.Number, nombre = ToolHelpers.SafeName(room), area_m2 = Units.M2(room.Area),
                    aviso = room.Area <= 0 ? "El punto no está en un recinto cerrado: el ambiente quedó sin área" : null
                };
            });
        }
    }

    public class PlaceFamilyInstanceTool : McpTool
    {
        public override string Name => "place_family_instance";
        public override string Description =>
            "Coloca una familia cargada (mobiliario, equipos, aparatos...) en un punto en metros. " +
            "Si la familia necesita anfitrión, indica 'anfitrion'.";
        public override bool ReadOnly => false;

        public override JObject InputSchema => Schema.Object(new[] { "familia", "x", "y" },
            ("familia", "string", "Nombre exacto de la familia (ver get_families)"),
            ("tipo", "string", "Nombre del tipo; vacío = el primero"),
            ("x", "number", "X (m)"), ("y", "number", "Y (m)"),
            ("z", "number", "Desfase sobre el nivel (m, 0 por defecto)"),
            ("nivel", "string", "Nombre del nivel; vacío = el más bajo"),
            ("rotacion_grados", "number", "Giro en planta (0 por defecto)"),
            ("anfitrion", "integer", "Id del elemento anfitrión, si la familia lo requiere"));

        public override object Run(ToolArgs args, ToolContext ctx)
        {
            var doc = ctx.RequireDoc();
            var familia = args.RequireStr("familia");
            var tipo = args.Str("tipo");
            var matches = new FilteredElementCollector(doc).OfClass(typeof(FamilySymbol)).Cast<FamilySymbol>()
                .Where(s => string.Equals(s.FamilyName, familia, StringComparison.OrdinalIgnoreCase))
                .Where(s => tipo == "" || ToolHelpers.SafeName(s).Equals(tipo, StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (matches.Count == 0) throw new ToolException($"No se encontró la familia '{familia}' con tipo '{tipo}' (usa get_families)");
            var symbol = matches[0];

            var level = ToolHelpers.FindLevel(doc, args.Str("nivel"));
            var offset = ToolHelpers.Feet(args.Dbl("z", 0));
            var point = new XYZ(ToolHelpers.Feet(args.RequireDbl("x")), ToolHelpers.Feet(args.RequireDbl("y")), level.Elevation + offset);
            var host = args.Has("anfitrion") ? ToolHelpers.RequireElement(doc, args.RequireLong("anfitrion")) : null;
            var degrees = args.Dbl("rotacion_grados", 0);

            return ToolHelpers.InTransaction(doc, "Colocar familia", () =>
            {
                ToolHelpers.Activate(doc, symbol);
                var inst = host != null
                    ? doc.Create.NewFamilyInstance(point, symbol, host, level, StructuralType.NonStructural)
                    : doc.Create.NewFamilyInstance(point, symbol, level, StructuralType.NonStructural);

                // El desfase se fija de forma explícita: según la familia, Revit interpreta la Z del punto de distinta manera.
                if (host == null)
                {
                    var p = inst.get_Parameter(BuiltInParameter.INSTANCE_FREE_HOST_OFFSET_PARAM);
                    if (p != null && !p.IsReadOnly) p.Set(offset);
                }
                if (Math.Abs(degrees) > 1e-9)
                    ElementTransformUtils.RotateElement(doc, inst.Id, Line.CreateBound(point, point + XYZ.BasisZ), degrees * Math.PI / 180.0);

                return new { id = inst.Id.GetId(), familia = symbol.FamilyName, tipo = ToolHelpers.SafeName(symbol), nivel = level.Name };
            });
        }
    }
}
