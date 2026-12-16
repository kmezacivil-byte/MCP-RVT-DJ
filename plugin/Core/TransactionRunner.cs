#nullable disable
using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;

namespace DjRevitMcp
{
    /// <summary>
    /// Recoge los fallos que Revit publica al cerrar una transacción y evita que aparezcan como cuadros modales (que bloquean
    /// el hilo principal y dejan colgada la llamada MCP). Los avisos se anotan; ante un error la transacción se revierte.
    /// </summary>
    internal sealed class FailureCollector : IFailuresPreprocessor
    {
        public List<string> Errors { get; } = new List<string>();
        public List<string> Warnings { get; } = new List<string>();

        public FailureProcessingResult PreprocessFailures(FailuresAccessor failures)
        {
            bool hasError = false;
            foreach (var message in failures.GetFailureMessages())
            {
                var text = message.GetDescriptionText();
                if (message.GetSeverity() == FailureSeverity.Warning)
                {
                    Warnings.Add(text);
                    failures.DeleteWarning(message);
                }
                else
                {
                    Errors.Add(text);
                    hasError = true;
                }
            }
            // No se eligen resoluciones automáticas: las que ofrece Revit suelen ser borrar elementos.
            return hasError ? FailureProcessingResult.ProceedWithRollBack : FailureProcessingResult.Continue;
        }
    }

    internal static class TransactionRunner
    {
        // Avisos de la llamada en curso; RevitCommandHandler los añade al resultado.
        private static readonly List<string> Notices = new List<string>();

        public static List<string> TakeNotices()
        {
            var copy = Notices.Distinct().ToList();
            Notices.Clear();
            return copy;
        }

        /// <summary>
        /// Ejecuta una creación en una transacción con nombre (Ctrl+Z la deshace). Si Revit no la deja confirmada,
        /// lanza ToolException con el motivo: nunca se informa de éxito sobre algo que no se escribió.
        /// </summary>
        public static T Run<T>(Document doc, string name, Func<T> action)
        {
            var collector = new FailureCollector();
            using (var tx = new Transaction(doc, name + " (MCP)"))
            {
                if (tx.Start() != TransactionStatus.Started)
                    throw new ToolException($"No se pudo iniciar «{name}»: el documento no admite cambios ahora");

                var options = tx.GetFailureHandlingOptions();
                options.SetFailuresPreprocessor(collector);
                options.SetClearAfterRollback(true);
                options.SetForcedModalHandling(false);
                tx.SetFailureHandlingOptions(options);

                try
                {
                    var result = action();
                    var status = tx.Commit();
                    if (status != TransactionStatus.Committed)
                        throw new ToolException($"«{name}» NO se aplicó (estado {status}): no se creó nada. " +
                            (collector.Errors.Count > 0 ? "Motivo según Revit: " + string.Join(" | ", collector.Errors.Distinct()) : "Revit no indicó el motivo."));
                    Notices.AddRange(collector.Warnings);
                    return result;
                }
                catch (Exception ex)
                {
                    if (tx.GetStatus() == TransactionStatus.Started) tx.RollBack();
                    if (ex is Autodesk.Revit.Exceptions.ApplicationException)
                        throw new ToolException($"Revit rechazó «{name}» y no se creó nada: {ex.Message}");
                    throw;
                }
            }
        }
    }
}
