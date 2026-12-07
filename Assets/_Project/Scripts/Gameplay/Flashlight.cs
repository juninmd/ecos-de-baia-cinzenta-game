using System.Collections.Generic;
using Ecos.Audio;
using Ecos.Investigation;
using Ecos.UI;
using UnityEngine;

namespace Ecos.Gameplay
{
    /// <summary>Lanterna (T): ilumina e ajuda a achar pista, mas gasta bateria e denuncia o Gabo aos capangas.</summary>
    public class Flashlight : MonoBehaviour
    {
        [SerializeField] private float intensity = 6f;
        [SerializeField] private float range = 18f;
        [SerializeField] private float spotAngle = 48f;
        private Light _light;
        private readonly Battery _battery = new();
        public bool On { get; private set; }
        public Battery Battery => _battery;

        private void Start()
        {
            var go = new GameObject("Lanterna");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0.25f, 1.45f, 0.3f);
            _light = go.AddComponent<Light>();
            _light.type = LightType.Spot;
            _light.range = range;
            _light.spotAngle = spotAngle;
            _light.color = new Color(1f, 0.95f, 0.82f);
            _light.shadows = LightShadows.Soft;
            _light.enabled = false;
        }

        private void Update()
        {
            bool canAct = Ecos.Core.GameManager.Instance == null || Ecos.Core.GameManager.Instance.CanPlayerMove;
            if (canAct && GameplayInput.FlashlightPressed())
            {
                On = !On && !_battery.Empty;
                SfxBank.Ui();
            }
            if (PlayerInventory.Instance != null && _battery.Low && PlayerInventory.Instance.Items.Remove("bateria")) _battery.Add(1f);
            _battery.Tick(On, Time.deltaTime);
            if (_battery.Empty) On = false;
            if (_light == null) return;
            _light.enabled = On;
            _light.intensity = intensity * _battery.Intensity(Time.time);
            var cam = UnityEngine.Camera.main;
            if (cam != null) _light.transform.rotation = Quaternion.Slerp(_light.transform.rotation, cam.transform.rotation, Time.deltaTime * 12f);
        }
    }
}
