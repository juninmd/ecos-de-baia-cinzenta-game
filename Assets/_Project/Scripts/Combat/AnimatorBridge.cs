using System.Collections.Generic;
using UnityEngine;

namespace Ecos.Combat
{
    /// <summary>
    /// Ponte opcional com o Animator: só envia parâmetros que existem no controller.
    /// Assim os sistemas funcionam com a cápsula de teste e com o modelo animado.
    /// Parâmetros esperados: Speed (float), Block (bool), Attack, Heavy, Counter, Dodge, Hit, Die (triggers).
    /// </summary>
    public class AnimatorBridge
    {
        private readonly Animator _animator;
        private readonly HashSet<int> _params = new();

        public AnimatorBridge(Animator animator)
        {
            _animator = animator;
            if (_animator == null || _animator.runtimeAnimatorController == null) return;
            foreach (var p in _animator.parameters) _params.Add(p.nameHash);
        }

        public void Trigger(string name)
        {
            int h = Animator.StringToHash(name);
            if (_params.Contains(h)) _animator.SetTrigger(h);
        }

        public void Bool(string name, bool value)
        {
            int h = Animator.StringToHash(name);
            if (_params.Contains(h)) _animator.SetBool(h, value);
        }

        public void Float(string name, float value)
        {
            int h = Animator.StringToHash(name);
            if (_params.Contains(h)) _animator.SetFloat(h, value);
        }
    }
}
