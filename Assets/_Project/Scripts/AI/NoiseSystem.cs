using System;
using UnityEngine;

namespace Ecos.AI
{
    /// <summary>Tipo de barulho: os inimigos reagem diferente a passos e a tiros.</summary>
    public enum NoiseKind { Footstep, Impact, Gunshot, Explosion, Voice }

    /// <summary>
    /// Barulho no mundo: qualquer sistema chama <see cref="Emit"/> (passos, garrafa quebrando, tiro)
    /// e quem escuta (inimigos, civis) decide o que fazer. "radius" é o alcance em metros.
    /// Padrão de canal de eventos do Unity Open Project 1 (Apache-2.0), aqui como evento estático.
    /// </summary>
    public static class NoiseSystem
    {
        public static event Action<Vector3, float, NoiseKind, GameObject> Emitted;

        public static void Emit(Vector3 position, float radius, NoiseKind kind, GameObject source = null)
        {
            if (radius <= 0f) return;
            Emitted?.Invoke(position, radius, kind, source);
        }
    }
}
