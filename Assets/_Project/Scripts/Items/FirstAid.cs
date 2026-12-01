using Ecos.Combat;
using UnityEngine;

namespace Ecos.Items
{
    public enum FirstAidItem { Painkiller, Bandage }

    /// <summary>O que aconteceu ao pegar ou usar um item (o HUD traduz em aviso).</summary>
    public enum FirstAidResult { Collected, Used, Full, Empty, NotNeeded }

    /// <summary>
    /// Regras de cura e sangramento sem MonoBehaviour (testável).
    /// Analgésico: devolve vida aos poucos. Curativo: estanca o sangramento e cura um pouco.
    /// </summary>
    public class FirstAid
    {
        public const int MaxPainkillers = 8;
        public const int MaxBandages = 5;
        public const float PainkillerHeal = 35f;
        public const float HealPerSecond = 9f;
        public const float BandageHeal = 10f;
        public const float BleedPerSecond = 1.5f;
        public const float BleedSeconds = 10f;
        public const float BleedThreshold = 18f;
        /// <summary>Sangrar nunca leva a vida abaixo disto: quem mata é o golpe, não o relógio.</summary>
        public const float BleedFloor = 12f;

        public FirstAid(int painkillers, int bandages)
        {
            Painkillers = Mathf.Clamp(painkillers, 0, MaxPainkillers);
            Bandages = Mathf.Clamp(bandages, 0, MaxBandages);
        }

        public int Painkillers { get; private set; }
        public int Bandages { get; private set; }
        /// <summary>Vida que o analgésico ainda vai devolver.</summary>
        public float PendingHeal { get; private set; }
        /// <summary>Segundos de sangramento que faltam.</summary>
        public float BleedLeft { get; private set; }
        public bool Bleeding => BleedLeft > 0f;

        public int Count(FirstAidItem item) => item == FirstAidItem.Painkiller ? Painkillers : Bandages;
        public static int Max(FirstAidItem item) => item == FirstAidItem.Painkiller ? MaxPainkillers : MaxBandages;

        /// <summary>Guarda itens até o limite do bolso; devolve quantos couberam.</summary>
        public int Add(FirstAidItem item, int amount)
        {
            int taken = Mathf.Clamp(amount, 0, Max(item) - Count(item));
            if (item == FirstAidItem.Painkiller) Painkillers += taken;
            else Bandages += taken;
            return taken;
        }

        /// <summary>Usa um item. Não gasta nada se ele não fizer diferença agora.</summary>
        public FirstAidResult Use(FirstAidItem item, HealthPool pool)
        {
            if (pool == null || pool.IsDead) return FirstAidResult.NotNeeded;
            if (Count(item) <= 0) return FirstAidResult.Empty;

            if (item == FirstAidItem.Painkiller)
            {
                if (pool.Current + PendingHeal >= pool.Max) return FirstAidResult.NotNeeded;
                Painkillers--;
                PendingHeal += PainkillerHeal;
                return FirstAidResult.Used;
            }

            if (!Bleeding && pool.Current >= pool.Max) return FirstAidResult.NotNeeded;
            Bandages--;
            BleedLeft = 0f;
            pool.Heal(BandageHeal);
            return FirstAidResult.Used;
        }

        /// <summary>
        /// Gasta um analgésico sem o efeito gradual: o Último Recurso devolve a vida de uma vez.
        /// </summary>
        public bool TrySpendPainkiller()
        {
            if (Painkillers <= 0) return false;
            Painkillers--;
            return true;
        }

        /// <summary>
        /// Abre sangramento o golpe que não dá para defender (forte, imbloqueável) ou o que
        /// tira muita vida de uma vez. Golpe leve, defendido ou não, só machuca.
        /// </summary>
        public static bool CausesBleeding(AttackKind kind, float dealt) =>
            dealt > 0f && ((kind is AttackKind.Heavy or AttackKind.Unblockable) || dealt >= BleedThreshold);

        public void StartBleeding() => BleedLeft = BleedSeconds;

        /// <summary>Avança o tempo: primeiro o sangramento, depois o analgésico.</summary>
        public void Tick(HealthPool pool, float delta)
        {
            if (pool == null || delta <= 0f) return;
            if (pool.IsDead) { Clear(); return; }

            if (Bleeding)
            {
                float seconds = Mathf.Min(delta, BleedLeft);
                float loss = Mathf.Min(BleedPerSecond * seconds, Mathf.Max(0f, pool.Current - BleedFloor));
                pool.Damage(loss);
                BleedLeft = Mathf.Max(0f, BleedLeft - delta);
            }

            if (PendingHeal <= 0f) return;
            float heal = Mathf.Min(PendingHeal, HealPerSecond * delta);
            pool.Heal(heal);
            PendingHeal -= heal;
            if (pool.Current >= pool.Max) PendingHeal = 0f; // vida cheia: o resto do comprimido se perde
        }

        /// <summary>Zera sangramento e cura em andamento (queda, volta ao checkpoint).</summary>
        public void Clear()
        {
            PendingHeal = 0f;
            BleedLeft = 0f;
        }
    }
}
