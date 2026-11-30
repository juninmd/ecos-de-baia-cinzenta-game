using UnityEngine;

namespace Ecos.Characters
{
    /// <summary>Contas puras da física dos personagens (testáveis fora do Play).</summary>
    public static class RagdollMath
    {
        /// <summary>Fração da massa total por parte do corpo (soma 1). Base: tabelas de antropometria simplificadas.</summary>
        public const float Hips = 0.19f, Torso = 0.21f, Head = 0.07f;
        public const float UpperLeg = 0.12f, LowerLeg = 0.07f, UpperArm = 0.04f, LowerArm = 0.03f;

        public static float TotalFraction =>
            Hips + Torso + Head + 2f * (UpperLeg + LowerLeg + UpperArm + LowerArm);

        /// <summary>Um passo de mola amortecida (ângulo em graus). Usado na reação procedural ao golpe.</summary>
        public static void SpringStep(ref Vector3 angle, ref Vector3 velocity, float stiffness, float damping, float dt)
        {
            Vector3 accel = -stiffness * angle - damping * velocity;
            velocity += accel * dt;
            angle += velocity * dt;
        }

        /// <summary>Golpe final: chefe, ou o último inimigo vivo por perto.</summary>
        public static bool IsFinalBlow(bool isBoss, int othersAliveNearby) => isBoss || othersAliveNearby == 0;

        /// <summary>Força do empurrão do ragdoll por tipo de golpe (impulso em N·s por kg de massa total).</summary>
        public static float ImpulsePerKg(Combat.AttackKind kind, bool finalBlow)
        {
            float k = kind switch
            {
                Combat.AttackKind.Light => 1.6f,
                Combat.AttackKind.Heavy => 3.2f,
                Combat.AttackKind.Counter => 3.8f,
                _ => 4.5f,
            };
            return finalBlow ? k * 1.6f : k;
        }

        /// <summary>Peso do pé no IK: total parado, quase nada correndo (a animação manda).</summary>
        public static float FootIkWeight(float speed, float fadeAt = 3f) => Mathf.Clamp01(1f - speed / fadeAt);
    }
}
