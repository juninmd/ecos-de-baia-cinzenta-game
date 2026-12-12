using System.Collections.Generic;
using UnityEngine;

namespace Ecos.Effects
{
    /// <summary>
    /// Onde estão as poças (planos "Poça" do gerador, sem collider). Pés, cápsulas e balas
    /// perguntam aqui se caíram na água. Recolhe sozinho na primeira consulta de cada cena.
    /// </summary>
    public static class PuddleRegistry
    {
        private static readonly List<Bounds> Puddles = new();
        private static ulong _sceneHandle = ulong.MaxValue;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            Puddles.Clear();
            _sceneHandle = ulong.MaxValue;
        }

        public static IReadOnlyList<Bounds> All { get { Ensure(); return Puddles; } }

        /// <summary>O ponto está sobre uma poça (no plano XZ, até 1.4 m acima: o pivô dos personagens fica no meio do corpo)?</summary>
        public static bool Contains(Vector3 point)
        {
            Ensure();
            foreach (var b in Puddles)
                if (point.x >= b.min.x && point.x <= b.max.x && point.z >= b.min.z && point.z <= b.max.z
                    && point.y >= b.min.y - 0.2f && point.y <= b.max.y + 1.4f)
                    return true;
            return false;
        }

        private static void Ensure()
        {
            ulong handle = UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle.GetRawData();
            if (handle == _sceneHandle) return;
            _sceneHandle = handle;
            Puddles.Clear();
            foreach (var r in Object.FindObjectsByType<MeshRenderer>())
                if (r != null && SurfaceMath.Classify(r.name) == SurfaceKind.Water)
                    Puddles.Add(r.bounds);
        }
    }
}
