using System;

namespace Ecos.Gameplay
{
    /// <summary>
    /// Fôlego do Gabo: correr, esquivar e golpe forte gastam; recupera parado depois de uma pausa.
    /// Zerou: fica "sem fôlego" até voltar a um mínimo (não dá para correr picotando no zero).
    /// </summary>
    public class StaminaPool
    {
        public float Max { get; }
        public float Current { get; private set; }
        public float RegenPerSecond = 22f;
        public float RegenDelay = 0.8f;
        public float RecoverAt = 0.3f; // fração para sair do "sem fôlego"
        public bool Exhausted { get; private set; }
        private float _sinceSpent;

        public StaminaPool(float max) { Max = Math.Max(1f, max); Current = Max; _sinceSpent = 99f; }

        public float Normalized => Current / Max;

        /// <summary>Gasta de uma vez (esquiva, golpe forte). Falso se não havia o bastante.</summary>
        public bool TrySpend(float amount)
        {
            if (Exhausted || amount > Current) return false;
            Current -= amount;
            _sinceSpent = 0f;
            if (Current <= 0.01f) { Current = 0f; Exhausted = true; }
            return true;
        }

        /// <summary>Gasto contínuo (correr). Falso se acabou.</summary>
        public bool Drain(float perSecond, float dt)
        {
            if (Exhausted) return false;
            Current = Math.Max(0f, Current - perSecond * dt);
            _sinceSpent = 0f;
            if (Current <= 0f) { Exhausted = true; return false; }
            return true;
        }

        public void Tick(float dt)
        {
            float before = _sinceSpent;
            _sinceSpent += dt;
            // Só o pedaço do quadro depois da pausa conta (quadro longo não "pula" a espera).
            float regenTime = _sinceSpent - Math.Max(before, RegenDelay);
            if (regenTime <= 0f) return;
            Current = Math.Min(Max, Current + RegenPerSecond * regenTime);
            if (Exhausted && Current >= Max * RecoverAt) Exhausted = false;
        }

        public void Refill() { Current = Max; Exhausted = false; }
    }

    /// <summary>
    /// Postura (poise) do inimigo: cada golpe enche, defender enche mais; cheia, a guarda quebra
    /// e ele fica atordoado, aberto para uma execução. Esvazia sozinha se o Gabo der folga.
    /// </summary>
    public class PoiseMeter
    {
        public float Max { get; }
        public float Current { get; private set; }
        public float DecayPerSecond = 12f;
        public float DecayDelay = 1.5f;
        public float StunSeconds = 2.5f;
        public bool Broken => _stunLeft > 0f;
        private float _stunLeft, _since;

        public event Action GuardBroken;

        public PoiseMeter(float max) => Max = Math.Max(1f, max);

        public float Normalized => Current / Max;

        public void Add(float amount)
        {
            if (Broken || amount <= 0f) return;
            Current = Math.Min(Max, Current + amount);
            _since = 0f;
            if (Current >= Max)
            {
                _stunLeft = StunSeconds;
                GuardBroken?.Invoke();
            }
        }

        public void Tick(float dt)
        {
            if (Broken)
            {
                _stunLeft -= dt;
                if (_stunLeft <= 0f) { _stunLeft = 0f; Current = 0f; }
                return;
            }
            float before = _since;
            _since += dt;
            float decayTime = _since - Math.Max(before, DecayDelay);
            if (decayTime > 0f) Current = Math.Max(0f, Current - DecayPerSecond * decayTime);
        }

        /// <summary>A execução consome o atordoamento.</summary>
        public void Consume() { _stunLeft = 0f; Current = 0f; }

        /// <summary>Quanto de postura um golpe tira, por tipo (contra-ataque e forte pesam).</summary>
        public static float PoiseDamage(Ecos.Combat.AttackKind kind, float damage) => kind switch
        {
            Ecos.Combat.AttackKind.Heavy => damage * 1.6f,
            Ecos.Combat.AttackKind.Counter => damage * 2.2f,
            Ecos.Combat.AttackKind.Ranged => damage * 0.4f,
            _ => damage,
        };
    }

    /// <summary>
    /// Defesa perfeita (parry): apertar defender pouco antes do golpe chegar anula o dano
    /// e desequilibra o atacante. Segurar a defesa o tempo todo não conta.
    /// </summary>
    public static class ParryRules
    {
        public const float DefaultWindow = 0.18f;

        /// <param name="secondsSinceBlockPressed">Quanto tempo faz que a defesa foi apertada.</param>
        public static bool IsPerfect(float secondsSinceBlockPressed, float window = DefaultWindow) =>
            secondsSinceBlockPressed >= 0f && secondsSinceBlockPressed <= window;

        /// <summary>Dano que passa: zero no parry, reduzido na defesa comum, cheio sem defesa.</summary>
        public static float Incoming(float damage, bool blocking, bool perfect, float blockReduction, bool unblockable)
        {
            if (unblockable) return damage;
            if (blocking && perfect) return 0f;
            if (blocking) return damage * (1f - Math.Clamp(blockReduction, 0f, 1f));
            return damage;
        }
    }

    /// <summary>
    /// Regras de abate silencioso e execução. Por trás e sem ser notado: abate silencioso.
    /// De qualquer lado com a guarda quebrada: execução.
    /// </summary>
    public static class TakedownRules
    {
        /// <param name="angleFromBehindDeg">Ângulo entre as costas do inimigo e a direção até o Gabo (0 = bem atrás).</param>
        public static bool CanStealthTakedown(float angleFromBehindDeg, float distance, bool enemyAware, float maxAngle = 70f, float maxDistance = 1.8f) =>
            !enemyAware && angleFromBehindDeg <= maxAngle && distance <= maxDistance;

        public static bool CanExecute(bool guardBroken, float distance, float maxDistance = 2.2f) =>
            guardBroken && distance <= maxDistance;

        /// <summary>Chefe não morre de abate: leva uma fração da vida máxima.</summary>
        public static float Damage(bool boss, float maxHealth, float current) =>
            boss ? Math.Min(current, maxHealth * 0.2f) : current;
    }

    /// <summary>
    /// Buffer de comandos: o botão apertado um pouco antes do fim do golpe atual não se perde,
    /// sai assim que der (deixa o combo fluido sem exigir quadro exato).
    /// </summary>
    public class InputBuffer<T>
    {
        private T _command;
        private float _left;
        public float Window;
        public InputBuffer(float window = 0.25f) => Window = window;

        public bool HasCommand => _left > 0f;

        public void Push(T command) { _command = command; _left = Window; }

        public void Tick(float dt) { if (_left > 0f) _left -= dt; }

        public bool TryConsume(out T command)
        {
            command = _command;
            if (_left <= 0f) return false;
            _left = 0f;
            return true;
        }
    }

    /// <summary>Empurrão do golpe: velocidade inicial que freia exponencialmente.</summary>
    public static class KnockbackMath
    {
        public static float Speed(float initial, float elapsed, float damping = 8f) =>
            initial * MathF.Exp(-damping * Math.Max(0f, elapsed));

        /// <summary>Distância total percorrida até parar (integral da velocidade).</summary>
        public static float TotalDistance(float initial, float damping = 8f) => damping <= 0f ? float.PositiveInfinity : initial / damping;
    }

    /// <summary>Durabilidade de arma improvisada (cano, taco, garrafa): quebra depois de N golpes.</summary>
    public class Durability
    {
        public int Max { get; }
        public int Left { get; private set; }
        public bool Broken => Left <= 0;
        public Durability(int hits) { Max = Math.Max(1, hits); Left = Max; }

        /// <summary>Gasta um uso. Devolve verdadeiro se quebrou agora.</summary>
        public bool Use()
        {
            if (Broken) return false;
            Left--;
            return Broken;
        }
    }
}
