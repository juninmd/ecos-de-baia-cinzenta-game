using System;
using UnityEngine;

namespace Ecos.Combat
{
    /// <summary>
    /// Carregador da pistola: balas, recarga e o tempo de recarga. Sem MonoBehaviour,
    /// testável fora do Play Mode.
    /// </summary>
    public class Magazine
    {
        [SerializeField] private int size;
        [SerializeField] private int loaded;
        [SerializeField] private float reloadSeconds;

        private float _reloadLeft;

        public Magazine(int size, float reloadSeconds)
        {
            this.size = Mathf.Max(1, size);
            this.reloadSeconds = Mathf.Max(0.05f, reloadSeconds);
            loaded = this.size;
        }

        public int Size => size;
        public int Loaded => loaded;
        public bool Reloading => _reloadLeft > 0f;
        public float ReloadLeft => _reloadLeft;

        /// <summary>Balas que estavam no carregador quando a recarga começou.</summary>
        public int LoadedAtReloadStart { get; private set; }

        public bool TryFire()
        {
            if (Reloading || loaded <= 0) return false;
            loaded--;
            return true;
        }

        public bool BeginReload() => BeginReload(reloadSeconds);

        /// <summary>Recarga com tempo próprio (a seco demora mais que a tática).</summary>
        public bool BeginReload(float seconds)
        {
            if (Reloading || loaded >= size) return false;
            LoadedAtReloadStart = loaded;
            _reloadLeft = Mathf.Max(0.05f, seconds);
            return true;
        }

        /// <summary>Cancela a recarga em andamento sem mexer nas balas.</summary>
        public void CancelReload() => _reloadLeft = 0f;

        /// <summary>Avança a recarga. Devolve verdadeiro no quadro em que ela terminou.</summary>
        public bool Tick(float delta)
        {
            if (_reloadLeft <= 0f) return false;
            _reloadLeft -= Mathf.Max(0f, delta);
            if (_reloadLeft > 0f) return false;
            _reloadLeft = 0f;
            loaded = size;
            return true;
        }

        /// <summary>
        /// Define as balas no carregador. No jogo quem manda é a reserva da arma: a recarga pode
        /// ter terminado com menos balas do que caberiam.
        /// </summary>
        public void SetLoaded(int rounds) => loaded = Mathf.Clamp(rounds, 0, size);

        public void Refill()
        {
            loaded = size;
            _reloadLeft = 0f;
        }
    }
}
