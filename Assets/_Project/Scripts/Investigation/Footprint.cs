using System.Collections.Generic;
using Ecos.Audio;
using Ecos.Gameplay;
using Ecos.UI;
using UnityEngine;

namespace Ecos.Investigation
{
    /// <summary>Pegada de uma trilha: quase invisível; o modo detetive revela por alguns segundos.</summary>
    public class Footprint : MonoBehaviour
    {
        private Renderer _r;
        private float _until;

        private void Awake() { _r = GetComponentInChildren<Renderer>(); if (_r) _r.enabled = false; }

        public void Reveal(float seconds) { _until = Time.time + seconds; if (_r) _r.enabled = true; }

        private void Update() { if (_r && _r.enabled && Time.time > _until) _r.enabled = false; }
    }
}
