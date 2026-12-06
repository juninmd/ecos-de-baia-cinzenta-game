using System.Collections.Generic;
using Ecos.Audio;
using Ecos.Fx;
using Ecos.Weapons;
using UnityEngine;

namespace Ecos.Combat
{
    /// <summary>
    /// Partes do <see cref="Arsenal"/> que vieram com o sistema de armas: coronhada mirando (F / RB),
    /// armas achadas no cenário, skins e a contagem de baixas que libera skins.
    /// </summary>
    public partial class Arsenal
    {
        private const float WhipDamage = 18f;
        private const float WhipReach = 1.5f;
        private const float WhipCooldown = 0.75f;
        private float _nextWhip;

        /// <summary>
        /// Coronhada: mirando, o golpe forte bate com a arma em quem está colado. Não gasta bala,
        /// atordoa (golpe pesado) e resolve o capanga que corre para cima de quem está mirando.
        /// </summary>
        public void PistolWhip()
        {
            if (Time.time < _nextWhip || Current == null) return;
            _nextWhip = Time.time + WhipCooldown;
            _anim.Trigger("Heavy");
            SfxBank.Swing();

            Vector3 center = transform.position + Vector3.up + transform.forward * (WhipReach * 0.6f);
            var hits = Physics.OverlapSphere(center, WhipReach * 0.55f, ~0, QueryTriggerInteraction.Ignore);
            var done = new HashSet<Health>();
            foreach (var h in hits)
            {
                var hp = h.GetComponentInParent<Health>();
                if (hp == null || hp == _health || hp.Team == _health.Team || hp.IsDead || !done.Add(hp)) continue;
                Vector3 dir = Vector3.ProjectOnPlane(hp.transform.position - transform.position, Vector3.up).normalized;
                // Arma pesada bate mais forte: escopeta e fuzil valem 1,5×.
                float damage = WhipDamage * (Current.modelLength > 0.5f ? 1.5f : 1f);
                bool wasAlive = !hp.IsDead;
                hp.TakeDamage(new DamageInfo(damage, AttackKind.Heavy, gameObject, dir)
                    { Point = hp.transform.position + Vector3.up * 1.5f - dir * 0.2f });
                SfxBank.Impact();
                CameraShake.Shake(0.05f, 0.12f);
                if (wasAlive && hp.IsDead) OnKill(Current);
            }
        }

        /// <summary>Já tem esta arma? Devolve o slot ou -1.</summary>
        public int SlotOf(WeaponData weapon)
        {
            if (weapon == null) return -1;
            for (int i = 0; i < _weapons.Count; i++)
                if (_weapons[i] == weapon || _weapons[i].Id == weapon.Id) return i;
            return -1;
        }

        /// <summary>
        /// Arma achada no chão: entra no arsenal com o pente cheio e <paramref name="rounds"/> na reserva.
        /// Se já tinha, vira munição. Devolve o slot.
        /// </summary>
        public int AddWeapon(WeaponData weapon, int rounds)
        {
            if (weapon == null) return -1;
            int existing = SlotOf(weapon);
            if (existing >= 0)
            {
                AddAmmo(existing, Mathf.Max(rounds, weapon.magazineSize));
                Notice?.Invoke($"+{Mathf.Max(rounds, weapon.magazineSize)} balas ({weapon.shortName})");
                return existing;
            }
            int slot = Register(weapon, Mathf.Max(0, rounds));
            Notice?.Invoke($"Pegou: {weapon.displayName} [{slot + 1}]");
            return slot;
        }

        /// <summary>Próxima skin liberada para a arma na mão (K, fora da mira).</summary>
        public void CycleSkin()
        {
            if (Current == null) return;
            var skin = WeaponSkinStore.Cycle(Current.Id);
            _visuals.RefreshSkin();
            SfxBank.Ui();
            Notice?.Invoke($"Skin: {skin.DisplayName} · {SkinMath.WearTier(WeaponSkinStore.Wear(Current.Id, skin))}");
        }

        /// <summary>Baixa feita com a arma: conta para liberar skins.</summary>
        private void OnKill(WeaponData weapon)
        {
            if (weapon == null) return;
            var unlocked = WeaponSkinStore.AddKill(weapon.Id);
            if (unlocked.HasValue) Notice?.Invoke($"Skin liberada para {weapon.displayName}: {unlocked.Value.DisplayName} (K)");
        }
    }
}
