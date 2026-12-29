using System.Collections.Generic;
using UnityEngine;

namespace Ecos.Level
{
    /// <summary>
    /// O que toda planta de nível tem de cumprir, conferido no CI sem abrir a Unity: modelo na escala certa,
    /// kit modular montado por partes, caminho livre para o jogador e nenhum trecho dele no breu.
    /// </summary>
    public static class BlueprintRules
    {
        public const float BodyRadius = 0.4f;
        public const float BodyHeight = 1.85f;
        public const float StepHeight = 0.3f;
        /// <summary>Acima disto um objeto de cena está na escala errada (o maior certo é o carro, 5 m).</summary>
        public const float MaxPropMeters = 5.5f;
        private const float Sample = 0.25f;

        public static List<string> Check(LevelBlueprint bp)
        {
            var errors = new List<string>();
            foreach (var p in bp.Pieces) CheckPiece(p, errors);
            foreach (var l in bp.Lights)
                if (l.Intensity <= 0f || l.Range <= 0f) errors.Add($"Luz sem força ou alcance: {l.Name}");
            foreach (var z in bp.Zones)
                if (z.Size.x <= 0f || z.Size.y <= 0f || z.Size.z <= 0f) errors.Add($"Zona sem tamanho: {z.Name}");
            CheckPath(bp, errors);
            return errors;
        }

        private static void CheckPiece(Piece p, List<string> errors)
        {
            if (p.Kind == PieceKind.Module)
            {
                if (p.Nodes == null || p.Nodes.Length == 0) errors.Add($"{p.Model}: módulo sem partes escolhidas");
                return;
            }
            if (p.Kind != PieceKind.Model)
            {
                if (p.Finish == null) errors.Add($"{p.Name}: sem acabamento");
                return;
            }
            if (ModelCatalog.IsKit(p.Model)) { errors.Add($"{p.Model}: kit modular inteiro na cena; use Module com as partes"); return; }
            if (!ModelCatalog.TryGet(p.Model, out var box)) { errors.Add($"{p.Model}: fora do ModelCatalog"); return; }

            Vector3 size = box.Size * p.Size.x;
            float biggest = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            if (biggest > MaxPropMeters) errors.Add($"{p.Model}: {biggest:0.0} m, fora de escala");
            // Objeto deitado (pitch) troca altura por profundidade: a conta de baixo não vale.
            float bottom = p.Position.y + box.Min.y * p.Size.x;
            if (p.Pitch == 0f && bottom < -0.08f) errors.Add($"{p.Model}: {-bottom:0.00} m enterrado no chão");
        }

        private static void CheckPath(LevelBlueprint bp, List<string> errors)
        {
            if (bp.Path.Count < 2) { errors.Add("Planta sem caminho do jogador"); return; }
            Vector3 toSpawn = bp.Path[0] - bp.Spawn;
            if (Mathf.Abs(toSpawn.x) > 0.5f || Mathf.Abs(toSpawn.z) > 0.5f) errors.Add("O caminho não começa onde o jogador nasce");

            var blocked = new HashSet<string>();
            bool dark = false;
            for (int i = 1; i < bp.Path.Count; i++)
            {
                Vector3 a = bp.Path[i - 1], b = bp.Path[i];
                int steps = System.Math.Max(1, (int)System.Math.Ceiling((b - a).magnitude / Sample));
                for (int s = 0; s <= steps; s++)
                {
                    Vector3 at = a + (b - a) * (s / (float)steps);
                    foreach (var p in bp.Pieces)
                        if (Blocks(p, at) && blocked.Add(p.Name)) errors.Add($"{p.Name} bloqueia o caminho em ({at.x:0.0}, {at.z:0.0})");
                    if (!dark && !Lit(bp, at)) { dark = true; errors.Add($"Caminho sem luz por perto em ({at.x:0.0}, {at.z:0.0})"); }
                }
            }
        }

        /// <summary>Um corpo em pé neste ponto do chão esbarra na peça?</summary>
        public static bool Blocks(Piece p, Vector3 floor)
        {
            if (!p.Solid || p.Kind == PieceKind.Floor || p.Kind == PieceKind.Puddle || p.Kind == PieceKind.Module || p.Pitch != 0f) return false;
            Vector3 min, max;
            if (p.Kind == PieceKind.Block) { max = p.Size * 0.5f; min = max * -1f; }
            else
            {
                if (!ModelCatalog.TryGet(p.Model, out var box)) return false;
                // O importador espelha o X do glTF.
                min = new Vector3(-box.Max.x, box.Min.y, box.Min.z) * p.Size.x;
                max = new Vector3(-box.Min.x, box.Max.y, box.Max.z) * p.Size.x;
            }
            if (p.Position.y + max.y <= floor.y + StepHeight || p.Position.y + min.y >= floor.y + BodyHeight) return false;
            // Ponto no espaço da peça: distância no plano até a caixa.
            Vector3 local = Turn.Apply(new Vector3(0f, 0f, 0f), -p.Yaw, floor.x - p.Position.x, 0f, floor.z - p.Position.z);
            float dx = Mathf.Max(0f, Mathf.Max(min.x - local.x, local.x - max.x));
            float dz = Mathf.Max(0f, Mathf.Max(min.z - local.z, local.z - max.z));
            return dx * dx + dz * dz < BodyRadius * BodyRadius;
        }

        private static bool Lit(LevelBlueprint bp, Vector3 floor)
        {
            Vector3 chest = floor + new Vector3(0f, 1.2f, 0f);
            foreach (var l in bp.Lights)
                if ((l.Position - chest).magnitude < l.Range) return true;
            return false;
        }
    }
}
