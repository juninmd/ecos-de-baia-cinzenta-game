using System;
using UnityEngine;

namespace Ecos.AI
{
    /// <summary>Faz barulho de tiro quando o Gabo dispara (assina o evento do arsenal, sem mexer nele).</summary>
    public class PlayerGunNoise : MonoBehaviour
    {
        [SerializeField] private float gunshotRadius = 28f;
        private Ecos.Combat.Arsenal _arsenal;

        private void OnEnable()
        {
            _arsenal = GetComponent<Ecos.Combat.Arsenal>();
            if (_arsenal != null) _arsenal.Shot += OnShot;
        }

        private void OnDisable()
        {
            if (_arsenal != null) _arsenal.Shot -= OnShot;
        }

        private void OnShot(Vector3 point, bool hit) =>
            NoiseSystem.Emit(transform.position, gunshotRadius, NoiseKind.Gunshot, gameObject);
    }
}
