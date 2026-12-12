using System.Collections.Generic;

namespace Ecos.Combat
{
    /// <summary>
    /// Limita quantos inimigos atacam o Gabo ao mesmo tempo (os outros esperam a vez).
    /// Deixa a luta legível, como nos jogos de combate fluido.
    /// </summary>
    public static class AttackCoordinator
    {
        public static int MaxAttackers = 2;
        private static readonly HashSet<object> Holders = new();

        public static int ActiveCount => Holders.Count;

        public static bool TryAcquire(object attacker)
        {
            if (Holders.Contains(attacker)) return true;
            if (Holders.Count >= MaxAttackers) return false;
            Holders.Add(attacker);
            return true;
        }

        public static void Release(object attacker) => Holders.Remove(attacker);

        public static void Clear() => Holders.Clear();

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() => Holders.Clear();
    }
}
