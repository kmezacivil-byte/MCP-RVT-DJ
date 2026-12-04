#nullable disable
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Plumbing;
using Autodesk.Revit.DB.Structure;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace DjRevitMcp.Handlers
{

    // ════════════════════════════════════════════════════════════════════════
    public class CaptureViewTool : McpTool
    {
        public override string Name => "capture_view";
        public override string Description =>
            "Captura una vista como PNG y la devuelve como imagen para que puedas verla directamente (sin acceder al disco), " +
            "además del JSON con la ruta del archivo temporal. Sin view_id usa la vista activa. " +
            "Úsala para comprobar visualmente el resultado de lo que modelas.";
        // Solo escribe una imagen temporal en una carpeta fija (no elegida por quien llama) y no toca el modelo: es segura en remoto.
        public override bool ReadOnly => true;
        public override bool RemoteSafe => true;

        public override JObject InputSchema => Schema.Object(
            ("view_id", "integer", "Id de la vista; vacío = vista activa"),
            ("pixeles", "integer", "Tamaño en píxeles del lado mayor (1024 por defecto, máximo 2048)"));

        public override object Run(ToolArgs args, ToolContext ctx)
        {
            var doc = ctx.RequireDoc();
            var view = ViewHelpers.Resolve(args, doc);
            var dir = Path.Combine(Path.GetTempPath(), "RevitMCP", "capturas");
            Directory.CreateDirectory(dir);
            Cleanup(dir);

            var prefix = "vista_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
            var options = new ImageExportOptions
            {
                FilePath = Path.Combine(dir, prefix),
                FitDirection = FitDirectionType.Horizontal,
                HLRandWFViewsFileType = ImageFileType.PNG,
                ShadowViewsFileType = ImageFileType.PNG,
                ExportRange = ExportRange.SetOfViews,
                ZoomType = ZoomFitType.FitToPage,
                PixelSize = (int)Math.Max(256, Math.Min(args.Long("pixeles", 1024), 2048))
            };
            options.SetViewsAndSheets(new List<ElementId> { view.Id });
            doc.ExportImage(options);

            var file = Directory.GetFiles(dir, prefix + "*.png").FirstOrDefault()
                       ?? Directory.GetFiles(dir, prefix + "*").FirstOrDefault();
            if (file == null) throw new ToolException("Revit no generó la imagen (¿la vista admite exportación?)");

            var bytes = File.ReadAllBytes(file);
            return new
            {
                vista = view.Name,
                vista_id = view.Id.GetId(),
                ruta = file,
                bytes = bytes.Length,
                // El servidor saca este campo del JSON y lo envía como contenido MCP de tipo "image".
                _mcp_imagen = new { data = Convert.ToBase64String(bytes), mimeType = "image/png" }
            };
        }

        /// <summary>Borra capturas de más de una hora para que la carpeta temporal no crezca sin límite.</summary>
        private static void Cleanup(string dir)
        {
            try
            {
                foreach (var f in Directory.GetFiles(dir, "vista_*"))
                    if (File.GetLastWriteTime(f) < DateTime.Now.AddHours(-1)) File.Delete(f);
            }
            catch { /* limpiar es opcional */ }
        }
    }





}
