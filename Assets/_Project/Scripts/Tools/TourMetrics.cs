using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Ecos.Tools
{
    /// <summary>
    /// Números medidos no build pelo tour (não no papel): tempo de capítulo, tempo-para-matar por arma,
    /// janelas de reação. Escreve um arquivo texto em Prints/ para a planilha de comparação.
    /// </summary>
    public static class TourMetrics
    {
        private static readonly List<(string key, float value)> Rows = new();

        public static void Add(string key, float value)
        {
            Rows.Add((key, value));
            Debug.Log($"[Métrica] {key} = {value:0.000}");
        }

        /// <summary>Grava as linhas em <paramref name="dir"/> e devolve quantas foram.</summary>
        public static int Dump(string dir)
        {
            if (string.IsNullOrEmpty(dir) || Rows.Count == 0) return 0;
            Directory.CreateDirectory(dir);
            var text = new StringBuilder();
            text.AppendLine("# Medições do tour (build real)");
            text.AppendLine("chave\tvalor");
            foreach (var (key, value) in Rows) text.AppendLine($"{key}\t{value:0.000}");
            File.WriteAllText(Path.Combine(dir, "metrics.txt"), text.ToString());
            return Rows.Count;
        }
    }
}
