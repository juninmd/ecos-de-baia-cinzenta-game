using UnityEngine;

namespace Ecos.Combat
{
    /// <summary>
    /// Contas da granada, sem MonoBehaviour: quanto tempo falta, quanto dói pela distância,
    /// quando o HUD avisa e por onde jogar para cair no alvo.
    /// </summary>
    public static class GrenadeMath
    {
        /// <summary>A partir daqui o HUD pisca o aviso.</summary>
        public const float WarnSeconds = 1.2f;

        /// <summary>A partir daqui o jogador é obrigado a sair da cobertura (o corpo reage).</summary>
        public const float ForceLeaveSeconds = 0.8f;

        /// <summary>Dano pela distância: cheio no centro, mínimo na borda. Cai rápido perto do centro.</summary>
        public static float DamageAt(float distance, float radius, float maxDamage, float minDamage)
        {
            if (radius <= 0f) return 0f;
            float t = Mathf.Clamp01(distance / radius);
            return Mathf.Lerp(maxDamage, minDamage, t * t);
        }

        /// <summary>Tempo até detonar (nunca negativo).</summary>
        public static float FuseLeft(float detonateAt, float now) => Mathf.Max(0f, detonateAt - now);

        public static bool Warning(float fuseLeft) => fuseLeft <= WarnSeconds;

        public static bool ForcesOut(float fuseLeft) => fuseLeft <= ForceLeaveSeconds;

        /// <summary>
        /// Ponto de queda limitado ao alcance do arremesso: mantém a altura pedida e corta só a
        /// distância no plano. Sem isso a granada "teleporta" para além do braço.
        /// </summary>
        public static Vector3 ClampTarget(Vector3 from, Vector3 target, float maxRange)
        {
            Vector3 delta = target - from;
            Vector3 flat = new(delta.x, 0f, delta.z);
            if (flat.magnitude <= Mathf.Max(0f, maxRange)) return target;

            Vector3 clamped = from + flat.normalized * Mathf.Max(0f, maxRange);
            clamped.y = target.y;
            return clamped;
        }

        /// <summary>
        /// Velocidade de arremesso para chegar em <paramref name="target"/> em <paramref name="seconds"/>,
        /// com a gravidade dada (negativa, como a da Unity).
        /// </summary>
        public static Vector3 Velocity(Vector3 from, Vector3 target, float seconds, float gravity)
        {
            if (seconds <= 0.01f) return Vector3.zero;
            Vector3 velocity = (target - from) / seconds;
            velocity.y -= 0.5f * gravity * seconds;
            return velocity;
        }
    }
}
