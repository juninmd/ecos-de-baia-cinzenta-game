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

        public bool TryFire()
        {
            if (Reloading || loaded <= 0) return false;
            loaded--;
            return true;
        }

        public bool BeginReload()
        {
            if (Reloading || loaded >= size) return false;
            _reloadLeft = reloadSeconds;
            return true;
        }

        public void Tick(float delta)
        {
            if (_reloadLeft <= 0f) return;
            _reloadLeft -= Mathf.Max(0f, delta);
            if (_reloadLeft > 0f) return;
            _reloadLeft = 0f;
            loaded = size;
        }

        public void Refill()
        {
            loaded = size;
            _reloadLeft = 0f;
        }
    }
}
