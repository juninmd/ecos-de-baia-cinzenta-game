using UnityEngine;

namespace Ecos.Fx
{
    /// <summary>
    /// Tremor de câmera aditivo. O Cinemachine escreve a posição no LateUpdate; este componente
    /// roda depois e aplica só a diferença do deslocamento, sem acumular erro na câmera.
    /// </summary>
    [DefaultExecutionOrder(20000)]
    public class CameraShake : MonoBehaviour
    {
        public static CameraShake Instance { get; private set; }

        private float _amplitude;
        private float _decay; // unidades por segundo

        private void Awake() => Instance = this;

        private void OnDisable() => RemoveOffset();

        /// <summary>Amplitude em metros (0.05 sutil, 0.2 forte) e duração em segundos.</summary>
        public static void Shake(float amplitude, float duration)
        {
            if (Instance != null) Instance.Add(amplitude, duration);
        }

        private void Add(float amplitude, float duration)
        {
            if (amplitude <= 0f || duration <= 0f) return;
            _amplitude = Mathf.Max(_amplitude, amplitude);
            // A queda é do amplitude ATUAL no prazo pedido: guardar a maior de todas fazia o
            // tremor seguinte morrer em dois quadros depois do primeiro susto grande.
            _decay = Mathf.Max(0.01f, _amplitude / duration);
        }

        private void LateUpdate()
        {
            if (_amplitude <= 0.0001f) { RemoveOffset(); return; }

            _amplitude = Mathf.MoveTowards(_amplitude, 0f, _decay * Time.unscaledDeltaTime);
            Vector3 next = Random.insideUnitSphere * _amplitude;
            next.z *= 0.4f;
            next.y *= 0.7f;
            // O Cinemachine reescreve a pose inteira no LateUpdate dele (ordem 0), antes deste
            // componente: somar o deslocamento novo sobre a pose limpa é o certo. Subtrair o do
            // quadro anterior batia no que já não estava lá e dobrava o tremor.
            transform.position += next;
        }

        private void RemoveOffset()
        {
            _amplitude = 0f;
        }
    }
}
