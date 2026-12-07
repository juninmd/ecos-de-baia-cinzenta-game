using Ecos.Fx;
using UnityEngine;

namespace Ecos.Combat
{
    /// <summary>
    /// Tiro de quem não é o jogador (capanga armado, chefe na fase de tiro): linha de visão de
    /// verdade, erro no ponto mirado e traçante. Vive fora dos cérebros para os dois usarem as
    /// mesmas regras — bala que para em caixote e traçante visível em todo mundo.
    /// </summary>
    public static class Ballistics
    {
        /// <summary>Vê o alvo? A linha de tiro não pode parar em caixa, coluna ou parede.</summary>
        public static bool LineOfSight(Vector3 eye, Vector3 target, Team targetTeam)
        {
            if (!Physics.Linecast(eye, target, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore)) return true;
            return hit.collider.GetComponentInParent<Health>() is { } health && health.Team == targetTeam;
        }

        /// <summary>Ponto mirado com erro: um círculo perpendicular à linha, do tamanho do erro.</summary>
        public static Vector3 Scatter(Vector3 origin, Vector3 aimPoint, float radius)
        {
            Vector3 forward = (aimPoint - origin).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            if (right.sqrMagnitude < 0.0001f) right = Vector3.right;
            right.Normalize();
            Vector3 up = Vector3.Cross(forward, right);
            Vector2 offset = Random.insideUnitCircle * Mathf.Max(0f, radius);
            return aimPoint + right * offset.x + up * offset.y;
        }

        /// <summary>
        /// Dispara de <paramref name="origin"/> para <paramref name="aim"/>, machuca quem estiver do
        /// outro time, faísca onde bater e desenha o traçante. Devolve o ponto final.
        /// </summary>
        public static Vector3 Shot(Vector3 origin, Vector3 aim, float damage, GameObject source, Team shooterTeam)
        {
            Vector3 direction = (aim - origin).normalized;
            Vector3 end = aim;
            Ecos.Effects.SurfaceImpacts.ShotDirection = direction;
            if (Physics.Linecast(origin, aim, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore))
            {
                end = hit.point;
                if (hit.collider.GetComponentInParent<Health>() is { } target && target.Team != shooterTeam)
                    target.TakeDamage(new DamageInfo(damage, AttackKind.Ranged, source, direction) { Point = hit.point });
                Impacts.Play(hit.point, hit.normal);
                BulletHoles.Place(hit);
            }
            Ecos.Effects.SurfaceImpacts.ShotDirection = Vector3.zero;
            Tracers.Draw(origin, end);
            Ecos.Effects.EnemyShotFx.Shot(origin, end, source);
            return end;
        }
    }
}
