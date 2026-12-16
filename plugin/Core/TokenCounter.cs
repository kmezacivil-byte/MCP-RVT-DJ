#nullable disable
using System;
using System.Collections.Generic;
using System.Linq;

namespace DjRevitMcp
{
    /// <summary>
    /// Contador de tokens de la sesión (desde que se abrió Revit o desde el último reinicio).
    /// Es una ESTIMACIÓN (4 caracteres ≈ 1 token): el servidor MCP solo ve lo que entra y sale por sus herramientas,
    /// no la conversación, el razonamiento del modelo ni la facturación del cliente de IA.
    /// </summary>
    public static class TokenCounter
    {
        private const int CharsPerToken = 4;

        private static readonly object Gate = new object();
        private static readonly Dictionary<string, ToolUsage> ByTool = new Dictionary<string, ToolUsage>(StringComparer.OrdinalIgnoreCase);

        public sealed class ToolUsage
        {
            public string Tool;
            public int Calls;
            public long SentTokens;       // argumentos que la IA envió a Revit
            public long ReceivedTokens;   // respuestas que Revit devolvió a la IA
            public long Total => SentTokens + ReceivedTokens;
        }

        public static long Estimate(string text) =>
            string.IsNullOrEmpty(text) ? 0 : (text.Length + CharsPerToken - 1) / CharsPerToken;

        public static void Record(string tool, string arguments, string response)
        {
            if (string.IsNullOrEmpty(tool)) return;
            lock (Gate)
            {
                if (!ByTool.TryGetValue(tool, out var u)) ByTool[tool] = u = new ToolUsage { Tool = tool };
                u.Calls++;
                u.SentTokens += Estimate(arguments);
                u.ReceivedTokens += Estimate(response);
            }
        }

        /// <summary>Copia del consumo por herramienta, de mayor a menor.</summary>
        public static List<ToolUsage> Snapshot()
        {
            lock (Gate)
                return ByTool.Values
                    .Select(u => new ToolUsage { Tool = u.Tool, Calls = u.Calls, SentTokens = u.SentTokens, ReceivedTokens = u.ReceivedTokens })
                    .OrderByDescending(u => u.Total).ThenBy(u => u.Tool, StringComparer.Ordinal)
                    .ToList();
        }

        public static void Reset()
        {
            lock (Gate) ByTool.Clear();
        }
    }
}
