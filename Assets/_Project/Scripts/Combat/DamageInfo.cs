using UnityEngine;

namespace Ecos.Combat
{
    public enum Team { Player, Enemy }

    public enum AttackKind { Light, Heavy, Counter, Unblockable, Ranged }

    public struct DamageInfo
    {
        public float Amount;
        public AttackKind Kind;
        public GameObject Source;
        public Vector3 Direction;
        /// <summary>Onde o golpe acertou (mundo). Vector3.zero = desconhecido (usa o tronco).</summary>
        public Vector3 Point;

        public DamageInfo(float amount, AttackKind kind, GameObject source, Vector3 direction)
        {
            Amount = amount;
            Kind = kind;
            Source = source;
            Direction = direction;
            Point = Vector3.zero;
        }
    }
}
