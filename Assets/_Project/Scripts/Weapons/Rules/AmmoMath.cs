using System;
using System.Collections.Generic;

namespace Ecos.Weapons
{
    /// <summary>
    /// Reserva de munição por calibre, sem MonoBehaviour. A pistola .45 e a submetralhadora .45
    /// puxam da mesma caixa, como nos anos 40. Arma sem calibre ganha uma reserva só dela.
    /// </summary>
    public class AmmoLedger
    {
        private readonly Dictionary<string, int> _rounds = new();

        public static string Key(string caliber, int slot) =>
            string.IsNullOrWhiteSpace(caliber) ? "#slot" + slot : caliber.Trim();

        public int Get(string key) => key != null && _rounds.TryGetValue(key, out int n) ? n : 0;

        public int Add(string key, int rounds)
        {
            if (key == null || rounds <= 0) return 0;
            _rounds[key] = Get(key) + rounds;
            return rounds;
        }

        /// <summary>Tira até <paramref name="wanted"/> balas. Devolve quantas saíram de fato.</summary>
        public int Take(string key, int wanted)
        {
            int have = Get(key);
            int taken = Math.Max(0, Math.Min(have, wanted));
            if (taken > 0) _rounds[key] = have - taken;
            return taken;
        }

        public IEnumerable<KeyValuePair<string, int>> All => _rounds;
    }

    /// <summary>
    /// Recarga, sem MonoBehaviour. Com bala na agulha, a recarga tática (ainda com balas) fica com
    /// pente + 1 e é mais rápida; a recarga a seco só enche o pente e demora mais (tem de soltar o ferrolho).
    /// </summary>
    public static class ReloadMath
    {
        /// <summary>Capacidade com a bala na agulha.</summary>
        public static int Capacity(int magazineSize, bool chamber) => Math.Max(1, magazineSize) + (chamber ? 1 : 0);

        /// <summary>Balas no fim da recarga e quantas saíram da reserva.</summary>
        public static (int loaded, int taken) Fill(int loadedAtStart, int magazineSize, bool chamber, int reserve)
        {
            int start = Math.Max(0, loadedAtStart);
            int target = start > 0 ? Capacity(magazineSize, chamber) : Math.Max(1, magazineSize);
            int missing = Math.Max(0, target - start);
            int taken = Math.Max(0, Math.Min(missing, reserve));
            return (start + taken, taken);
        }

        /// <summary>Tempo de recarga: a seco custa <paramref name="emptyPenalty"/> vezes o tático.</summary>
        public static float Duration(float tacticalSeconds, int loadedAtStart, float emptyPenalty) =>
            Math.Max(0.05f, tacticalSeconds) * (loadedAtStart <= 0 ? Math.Max(1f, emptyPenalty) : 1f);
    }

    /// <summary>
    /// Recarga cartucho a cartucho (escopeta de bomba, revólver sem carregador rápido), sem MonoBehaviour.
    /// Atirar interrompe na hora com o que já entrou.
    /// </summary>
    public class ShellReload
    {
        private float _untilNext;
        private int _toInsert;

        public bool Active => _toInsert > 0;
        public int Remaining => _toInsert;
        public float PerShell { get; private set; }

        /// <summary>Começa. Devolve falso se não há o que pôr ou não há reserva.</summary>
        public bool Start(int loaded, int capacity, int reserve, float perShell, float firstDelay)
        {
            int missing = Math.Max(0, capacity - loaded);
            _toInsert = Math.Min(missing, Math.Max(0, reserve));
            PerShell = Math.Max(0.05f, perShell);
            _untilNext = Math.Max(0f, firstDelay) + PerShell;
            return _toInsert > 0;
        }

        /// <summary>Avança o tempo. Devolve quantos cartuchos entraram neste passo.</summary>
        public int Tick(float delta)
        {
            if (_toInsert <= 0) return 0;
            _untilNext -= Math.Max(0f, delta);
            int inserted = 0;
            while (_untilNext <= 0f && _toInsert > 0)
            {
                inserted++;
                _toInsert--;
                _untilNext += PerShell;
            }
            return inserted;
        }

        public void Interrupt()
        {
            _toInsert = 0;
            _untilNext = 0f;
        }
    }

    /// <summary>
    /// Arma velha emperra, sem MonoBehaviour. A chance cresce com o desgaste; R destrava.
    /// O sorteio vem de fora (0..1) para o teste ser determinístico.
    /// </summary>
    public static class JamMath
    {
        public static float Chance(float baseChance, float condition01) =>
            Math.Max(0f, baseChance) * (1f + 3f * (1f - Math.Max(0f, Math.Min(1f, condition01))));

        public static bool Jams(float baseChance, float condition01, float roll01) =>
            baseChance > 0f && roll01 < Chance(baseChance, condition01);

        public static float Wear(float condition01, float wearPerShot) =>
            Math.Max(0f, Math.Min(1f, condition01) - Math.Max(0f, wearPerShot));
    }

    /// <summary>
    /// Durabilidade de arma branca, sem MonoBehaviour. Golpe forte gasta 2; durabilidade 0 = eterna (faca).
    /// </summary>
    public static class DurabilityMath
    {
        public static bool Unbreakable(int maxHits) => maxHits <= 0;

        public static int AfterHit(int hitsLeft, int maxHits, bool heavy)
        {
            if (Unbreakable(maxHits)) return hitsLeft;
            return Math.Max(0, hitsLeft - (heavy ? 2 : 1));
        }

        public static bool Broken(int hitsLeft, int maxHits) => !Unbreakable(maxHits) && hitsLeft <= 0;

        public static float Fraction(int hitsLeft, int maxHits) =>
            Unbreakable(maxHits) ? 1f : Math.Max(0f, Math.Min(1f, hitsLeft / (float)maxHits));
    }

    /// <summary>Balanço da arma na mão ao andar e respirar, sem MonoBehaviour.</summary>
    public static class SwayMath
    {
        /// <summary>Deslocamento (x, y) em metros: figura de oito ao andar, respiração parado.</summary>
        public static (float x, float y) Bob(float time, float speed01, float amplitude)
        {
            float s = Math.Max(0f, Math.Min(1f, speed01));
            float walk = amplitude * s;
            float breathe = amplitude * 0.25f * (1f - s);
            float t = time * (6f + 4f * s);
            float x = (float)Math.Sin(t * 0.5f) * walk;
            float y = (float)Math.Sin(t) * walk * 0.6f + (float)Math.Sin(time * 1.6f) * breathe;
            return (x, y);
        }

        /// <summary>Volta da arma depois do coice: decai exponencialmente até zero.</summary>
        public static float KickDecay(float kick, float sharpness, float delta) =>
            kick * (float)Math.Exp(-Math.Max(0f, sharpness) * Math.Max(0f, delta));
    }
}
