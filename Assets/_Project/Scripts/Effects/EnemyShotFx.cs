using Ecos.Combat;
using UnityEngine;

namespace Ecos.Effects
{
    /// <summary>
    /// Tiro inimigo: clarão e cápsula no cano de quem atira, e — o mais importante para a tensão —
    /// a bala que passa raspando no Gabo: estalo supersônico, zunido, FOV fechando e tremor curto.
    /// Chamado pela <see cref="Ballistics.Shot"/> (uma linha só).
    /// </summary>
    public static class EnemyShotFx
    {
        private const float NearMissRadius = 1.6f;

        public static void Shot(Vector3 origin, Vector3 end, GameObject source)
        {
            Vector3 dir = end - origin;
            if (dir.sqrMagnitude < 0.0001f) return;
            dir.Normalize();

            MuzzleFx.Flash(origin, dir, 0.9f, true);
            if (source != null)
            {
                var t = source.transform;
                ShellCasings.Eject(origin - dir * 0.15f, t.right, t.up, false);
            }
            SlowBullets.Fire(origin, end);

            var player = Player();
            if (player == null) return;
            Vector3 ear = player.position + Vector3.up * 1.5f;
            Vector3 closest = ClosestPointOnSegment(origin, end, ear);
            float miss = Vector3.Distance(closest, ear);
            // Acertou o Gabo (o fim do traço é nele) não é "raspão": o dano já fala por si.
            bool endsOnPlayer = Vector3.Distance(end, ear) < 1.1f;
            if (miss > NearMissRadius || endsOnPlayer) return;

            float closeness = 1f - miss / NearMissRadius;
            SynthBank.PlayAt(SynthSound.BulletCrack, closest, 0.5f + 0.4f * closeness, 0.1f, 25f);
            SynthBank.PlayAt(SynthSound.BulletWhiz, closest, 0.4f + 0.5f * closeness, 0.12f, 20f);
            CameraFovPunch.Punch(-0.6f * closeness);
            Ecos.Fx.CameraShake.Shake(0.03f * closeness * EffectsSettings.ShakeScale, 0.12f);
        }

        private static Transform _player;

        private static Transform Player()
        {
            if (_player == null)
            {
                var go = GameObject.FindWithTag("Player");
                _player = go != null ? go.transform : null;
            }
            return _player;
        }

        /// <summary>Ponto do segmento AB mais perto de P.</summary>
        public static Vector3 ClosestPointOnSegment(Vector3 a, Vector3 b, Vector3 p)
        {
            Vector3 ab = b - a;
            float len = ab.sqrMagnitude;
            if (len < 1e-6f) return a;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / len);
            return a + ab * t;
        }
    }
}
