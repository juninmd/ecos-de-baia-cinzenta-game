using Ecos.Combat;
using Ecos.Core;
using Ecos.Player;
using Ecos.UI;
using UnityEngine;

namespace Ecos.Chapter
{
    /// <summary>
    /// Escuta a luta e pede a dica certa na primeira vez: fogo inimigo → mergulho; aviso de golpe →
    /// contra-ataque; medidor cheio → bullet time; vida baixa → primeiros socorros.
    /// Só lê estado: não manda no combate nem no HUD além da dica.
    /// </summary>
    public class HintDirector : MonoBehaviour
    {
        [SerializeField] private Health player;
        [SerializeField] private FocusAbility focus;
        [SerializeField] private PlayerCover cover;

        private bool _tookRangedHit;
        private bool _sawTelegraph;

        public void Configure(Health playerHealth, FocusAbility focusAbility, PlayerCover playerCover = null)
        {
            if (player != null) player.Damaged -= OnDamaged;
            player = playerHealth;
            focus = focusAbility;
            cover = playerCover;
            if (player != null) player.Damaged += OnDamaged;
        }

        private void Awake()
        {
            if (player != null) player.Damaged += OnDamaged;
        }

        private void OnDestroy()
        {
            if (player != null) player.Damaged -= OnDamaged;
        }

        private void OnDamaged(DamageInfo info, float dealt)
        {
            if (info.Kind == AttackKind.Ranged) _tookRangedHit = true;
        }

        private void Update()
        {
            var hints = TutorialHints.Instance;
            if (hints == null) return;
            // Pausa e cutscene não desenham o HUD: a dica queimava o "uma vez só" sem aparecer.
            if (GameManager.Instance != null && GameManager.Instance.WorldFrozen) return;

            if (!_sawTelegraph) _sawTelegraph = AnyTelegraph();
            if (_tookRangedHit) hints.Once("mergulho", "SOB FOGO: SHIFT + botão direito — o Gabo mergulha mirando");
            if (cover != null && cover.CoverNearby)
                hints.Once("cobertura", "X: cobertura — A/D desliza e o clique atira às cegas");
            if (_sawTelegraph) hints.Once("contra", "ELE AVISA ANTES: V contra-ataca · SHIFT esquiva");
            if (focus != null && focus.Meter.Normalized > 0.99f)
                hints.Once("foco", "CAPS: bullet time — o mundo desacelera, a mira não");
            if (player != null && !player.IsDead && player.Pool.Normalized < 0.35f)
                hints.Once("socorros", "C analgésico (cura aos poucos) · B curativo (estanca o sangramento)");
        }

        private static bool AnyTelegraph()
        {
            foreach (var c in Combatant.All)
                if (c.Alive && c.IsTelegraphing) return true;
            return false;
        }
    }
}
