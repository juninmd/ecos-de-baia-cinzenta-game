using System;

namespace Ecos.Player
{
    /// <summary>O que fazer com um obstáculo à frente (passar por cima, subir ou nada).</summary>
    public enum LedgeKind { None, Vault, Mantle }

    /// <summary>
    /// Contas puras da movimentação "de jogo de verdade" (testáveis, sem Unity).
    /// Mecânicas adaptadas de projetos abertos (ver THIRD_PARTY_NOTICES.md):
    ///  • grudar no chão em descida/escada e escorregar em rampa íngreme: Catlike Coding
    ///    "Movement" (MIT-0) e OpenKCC de Nicholas Maltbie (MIT);
    ///  • pular obstáculo baixo e escalar beirada: Dynamic Parkour System de Èric Canela (MIT).
    /// O resto (inércia, inclinação na curva, queda, deslize) é do próprio Ecos.
    /// </summary>
    public static class MovementMath
    {
        private const float Deg2Rad = MathF.PI / 180f;
        private const float Rad2Deg = 180f / MathF.PI;

        // ---------------- Chão ----------------

        /// <summary>
        /// Grudar no chão (Catlike "SnapToGround"): estava no chão no quadro anterior, perdeu o contato
        /// sem estar subindo e não vai rápido demais. Assim o corpo desce escada e rampa sem "voar"
        /// (e sem disparar pulo/pouso a cada degrau).
        /// </summary>
        public static bool ShouldSnapToGround(bool groundedBefore, bool groundedNow, float verticalVelocity,
            float planarSpeed, float maxSnapSpeed) =>
            groundedBefore && !groundedNow && verticalVelocity <= 0f && planarSpeed <= maxSnapSpeed;

        /// <summary>Chão mais inclinado que o limite (normal.y abaixo do cosseno do limite) não segura o corpo.</summary>
        public static bool IsSteep(float normalY, float slopeLimitDegrees) =>
            normalY < MathF.Cos(slopeLimitDegrees * Deg2Rad) - 1e-4f;

        /// <summary>Aceleração ladeira abaixo numa rampa íngreme: g · sen(θ), com normal.y = cos(θ).</summary>
        public static float SteepSlideAcceleration(float normalY, float gravityAbs)
        {
            float ny = Clamp(normalY, -1f, 1f);
            return MathF.Abs(gravityAbs) * MathF.Sqrt(MathF.Max(0f, 1f - ny * ny));
        }

        /// <summary>
        /// Quanto a rampa muda a velocidade. <paramref name="uphill"/> vai de -1 (descida a pique) a 1
        /// (subida a pique): é o seno da inclinação vezes o alinhamento do passo com a subida.
        /// Subir cansa mais do que descer ajuda.
        /// </summary>
        public static float SlopeSpeedFactor(float uphill)
        {
            float u = Clamp(uphill, -1f, 1f);
            float f = u > 0f ? 1f - 0.6f * u : 1f - 0.2f * u;
            return Clamp(f, 0.55f, 1.15f);
        }

        // ---------------- Peso e inércia ----------------

        /// <summary>Quanto mais rápido, mais devagar o corpo vira (correndo não se gira no próprio eixo).</summary>
        public static float TurnRate(float baseRate, float speed, float walkSpeed, float sprintSpeed, float minFactor = 0.6f)
        {
            if (sprintSpeed <= walkSpeed) return baseRate;
            float t = Clamp01((speed - walkSpeed) / (sprintSpeed - walkSpeed));
            return baseRate * Lerp(1f, Clamp01(minFactor), t);
        }

        /// <summary>
        /// Meia-volta em velocidade: o pedido aponta para trás (mais de 130°) da velocidade atual.
        /// Nesse caso o corpo freia antes de inverter, em vez de virar na hora.
        /// </summary>
        public static bool IsPivot(float velX, float velZ, float goalX, float goalZ, float minSpeed)
        {
            float v2 = velX * velX + velZ * velZ;
            float g2 = goalX * goalX + goalZ * goalZ;
            if (v2 < minSpeed * minSpeed || g2 < 1e-4f) return false;
            float cos = (velX * goalX + velZ * goalZ) / MathF.Sqrt(v2 * g2);
            return cos < MathF.Cos(130f * Deg2Rad);
        }

        /// <summary>
        /// Inclinação do corpo para dentro da curva (como moto/corredor): ângulo da aceleração lateral
        /// v·ω contra a gravidade, atenuado. Curva para a direita (yaw +) inclina para a direita (roll −).
        /// </summary>
        public static float LeanAngle(float yawRateDegPerSec, float speed, float maxLean, float strength = 0.35f)
        {
            float lateral = speed * yawRateDegPerSec * Deg2Rad;
            float angle = MathF.Atan(lateral / 9.81f) * Rad2Deg * strength;
            return -Clamp(angle, -maxLean, maxLean);
        }

        // ---------------- Queda ----------------

        /// <summary>Dano da queda: zero até a velocidade segura, cresce até o máximo na letal.</summary>
        public static float FallDamage(float impactSpeed, float safeSpeed, float lethalSpeed, float maxDamage)
        {
            if (impactSpeed <= safeSpeed || lethalSpeed <= safeSpeed) return 0f;
            return maxDamage * Clamp01((impactSpeed - safeSpeed) / (lethalSpeed - safeSpeed));
        }

        /// <summary>Tempo "se recompondo" depois de um pouso pesado (anda devagar, sem correr).</summary>
        public static float LandingRecovery(float impactSpeed, float hardSpeed, float safeSpeed, float maxSeconds = 0.6f)
        {
            if (impactSpeed <= hardSpeed) return 0f;
            float span = MathF.Max(0.01f, safeSpeed - hardSpeed);
            return Lerp(0.15f, maxSeconds, Clamp01((impactSpeed - hardSpeed) / span));
        }

        // ---------------- Obstáculos (Dynamic Parkour System) ----------------

        /// <summary>
        /// Classifica o obstáculo pela altura do topo (relativa aos pés) e pela espessura.
        /// Até o degrau o CharacterController já sobe sozinho; baixo e fino passa por cima (vault);
        /// mais alto ou largo, sobe em cima (mantle); acima do alcance das mãos, nada.
        /// </summary>
        public static LedgeKind ClassifyLedge(float height, float depth, float stepOffset,
            float vaultMaxHeight, float mantleMaxHeight, float thinDepth)
        {
            if (height <= stepOffset || height > mantleMaxHeight) return LedgeKind.None;
            if (height <= vaultMaxHeight && depth <= thinDepth) return LedgeKind.Vault;
            return LedgeKind.Mantle;
        }

        /// <summary>
        /// Trajetória da escalada em duas fases que se sobrepõem: primeiro sobe (mãos na beirada),
        /// depois avança por cima. Devolve o progresso vertical e horizontal (0..1) no instante t.
        /// </summary>
        public static void MantleProgress(float t, float riseShare, out float up01, out float forward01)
        {
            t = Clamp01(t);
            float rise = Clamp(riseShare, 0.1f, 0.9f);
            up01 = SmoothStep(t / rise);
            float fwdStart = rise * 0.6f;
            forward01 = SmoothStep((t - fwdStart) / (1f - fwdStart));
        }

        /// <summary>Calombo do vault: 0 nas pontas, 1 no meio (parábola).</summary>
        public static float Arc(float t)
        {
            t = Clamp01(t);
            return 4f * t * (1f - t);
        }

        // ---------------- Deslize ----------------

        /// <summary>Deslize de joelhos: começa rápido e o atrito freia em linha reta.</summary>
        public static float SlideSpeed(float startSpeed, float friction, float elapsed) =>
            MathF.Max(0f, startSpeed - MathF.Max(0f, friction) * MathF.Max(0f, elapsed));

        /// <summary>Só desliza quem já vem correndo, no chão.</summary>
        public static bool CanStartSlide(bool grounded, float speed, float minSpeed) => grounded && speed >= minSpeed;

        /// <summary>Centro da cápsula para manter os pés no mesmo lugar ao mudar a altura (agachar).</summary>
        public static float CapsuleCenterY(float standCenterY, float standHeight, float height) =>
            standCenterY - (standHeight - height) * 0.5f;

        // ---------------- utilidades ----------------

        public static float SmoothStep(float t)
        {
            t = Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        private static float Lerp(float a, float b, float t) => a + (b - a) * t;
        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
        private static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;
    }
}
