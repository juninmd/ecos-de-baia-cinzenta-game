using UnityEngine;

namespace Ecos.Effects
{
    /// <summary>
    /// "Soco" de FOV: abre um pouco no tiro forte e fecha no susto (bala raspando, explosão perto).
    /// Roda depois do Cinemachine; se o cérebro não reescrever a lente num quadro, desconta o que
    /// este componente somou no anterior — nunca acumula.
    /// </summary>
    [DefaultExecutionOrder(20001)]
    public class CameraFovPunch : MonoBehaviour
    {
        public static CameraFovPunch Instance { get; private set; }

        private Camera _camera;
        private float _offset, _velocity, _lastWritten = -1f, _lastOffset;

        private void Awake()
        {
            Instance = this;
            _camera = GetComponent<Camera>();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Graus a somar no FOV (positivo abre, negativo fecha). Volta sozinho em mola.</summary>
        public static void Punch(float degrees)
        {
            if (Instance == null) return;
            Instance._velocity += degrees * 28f * EffectsSettings.ShakeScale;
        }

        private void LateUpdate()
        {
            if (_camera == null) return;
            float dt = Time.unscaledDeltaTime;
            // Mola criticamente amortecida: sobe rápido e volta sem quicar demais.
            const float k = 220f, damping = 24f;
            _velocity += (-k * _offset - damping * _velocity) * dt;
            _offset += _velocity * dt;

            float current = _camera.fieldOfView;
            float baseFov = Mathf.Approximately(current, _lastWritten) ? current - _lastOffset : current;
            if (Mathf.Abs(_offset) < 0.01f && Mathf.Abs(_velocity) < 0.05f)
            {
                _offset = _velocity = 0f;
                if (!Mathf.Approximately(_lastOffset, 0f)) _camera.fieldOfView = baseFov;
                _lastOffset = 0f;
                _lastWritten = _camera.fieldOfView;
                return;
            }
            float next = Mathf.Clamp(baseFov + _offset, 20f, 100f);
            _camera.fieldOfView = next;
            _lastOffset = next - baseFov;
            _lastWritten = next;
        }
    }
}
