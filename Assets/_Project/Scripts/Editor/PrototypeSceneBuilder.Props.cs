using Ecos.Items;
using UnityEditor;
using UnityEngine;

namespace Ecos.Editor
{
    /// <summary>Props CC0 (Poly Haven) espalhados pela rua, pelo beco e pelo galpão.</summary>
    public static partial class PrototypeSceneBuilder
    {
        private static void BuildProps()
        {
            var root = new GameObject("Props (Poly Haven)").transform;

            // Entrada: viatura coberta, lixo, caixas.
            Prop(root, "covered_car", new Vector3(-6.4f, 0f, 0.8f), 12f);
            Prop(root, "wooden_crate_01", new Vector3(3.1f, 0f, 4.4f), 24f, true, true);
            Prop(root, "Barrel_01", new Vector3(7.3f, 0f, 0.6f), 0f);
            Prop(root, "Barrel_01", new Vector3(7.5f, 0f, 1.6f), 40f);
            Prop(root, "metal_trash_can", new Vector3(-7.6f, 0f, 8.6f), 20f);
            Prop(root, "trashbag", new Vector3(-7.1f, 0f, 9.6f), 70f);
            Prop(root, "trashbag", new Vector3(7.4f, 0f, 3.4f), 10f);
            Prop(root, "cardboard_box_01", new Vector3(-7.7f, 0f, 5.2f), 15f);
            Prop(root, "water_manhole_cover", new Vector3(0.6f, 0.01f, 8f), 0f, false);
            Prop(root, "water_manhole_cover", new Vector3(-2.8f, 0.01f, 25.2f), 20f, false);

            // Postes e a fiação que rouba a luz.
            Prop(root, "street_lamp_02", new Vector3(-7.9f, 0f, -4f), 90f);
            Prop(root, "street_lamp_02", new Vector3(7.9f, 0f, 16f), -90f);
            Prop(root, "street_lamp_01", new Vector3(-7.9f, 0f, 26f), 90f);
            PointLight("Poste 1", new Vector3(-7.4f, 4.6f, -4f), new Color(1f, 0.62f, 0.3f), 3f, 11f);
            PointLight("Poste 2", new Vector3(7.4f, 4.6f, 16f), new Color(1f, 0.62f, 0.3f), 3f, 11f);
            PointLight("Poste 3", new Vector3(-7.4f, 4.6f, 26f), new Color(1f, 0.62f, 0.3f), 2.6f, 10f);

            // Paredes: quem está olhando?
            Prop(root, "security_camera_01", new Vector3(10.08f, 3.1f, 9.2f), -90f, false);
            Prop(root, "exterior_aircon_unit", new Vector3(10.05f, 2.2f, -1f), -90f, false);
            Prop(root, "power_box_01", new Vector3(-10.05f, 1.2f, 26f), 90f, false);
            Prop(root, "utility_box_01", new Vector3(10.05f, 1f, 24f), -90f, false);
            Prop(root, "industrial_wall_lamp", new Vector3(-10.05f, 2.8f, 13f), 90f, false);
            Prop(root, "security_light", new Vector3(10.05f, 3.4f, 6f), -90f, false);
            Prop(root, "modular_pipes", new Vector3(10.05f, 2.2f, 20f), -90f, false);
            Prop(root, "modular_electric_cables", new Vector3(-10.05f, 3.2f, 4f), 90f, false);
            Prop(root, "modular_metal_gutter", new Vector3(10.05f, 3.4f, -3f), -90f, false);
            Prop(root, "modular_fire_escape", new Vector3(-10f, 2.4f, 10f), 90f, false);
            Prop(root, "modular_chainlink_fence", new Vector3(-10f, 1.2f, 22f), 90f, false);
            Prop(root, "modular_chainlink_fence", new Vector3(10f, 1.2f, 22f), -90f, false);
            Prop(root, "rollershutter_door", new Vector3(-10.05f, 0f, 14f), 90f, false);
            Prop(root, "rollershutter_window_01", new Vector3(10.05f, 2f, 6f), -90f, false);

            // Beco e galpão: mesa do vigia, prateleiras, caixas e o cenário da luta.
            Prop(root, "metal_office_desk", new Vector3(-7.2f, 0f, 36f), 90f);
            Prop(root, "drawer_cabinet", new Vector3(-9.3f, 0f, 38.2f), 90f);
            Prop(root, "desk_lamp_arm_01", new Vector3(-7.2f, 0.8f, 36f), 90f, false);
            Prop(root, "magnifying_glass_01", new Vector3(-7f, 0.82f, 36.3f), 15f, false);
            Prop(root, "Camera_01", new Vector3(-7.4f, 0.84f, 36f), -20f, false);
            Prop(root, "crowbar_01", new Vector3(-6.85f, 0.86f, 35.7f), 40f, false);
            Prop(root, "service_pistol", new Vector3(-7.55f, 0.82f, 36.2f), -70f, false);
            Prop(root, "vintage_flashlight", new Vector3(-7f, 0.82f, 35.9f), 80f, false);
            Prop(root, "steel_frame_shelves_01", new Vector3(9.4f, 0f, 41f), -90f);
            Prop(root, "steel_frame_shelves_01", new Vector3(9.4f, 0f, 45f), -90f);
            Prop(root, "wooden_crate_01", new Vector3(4.4f, 0f, 16.6f), 8f);
            Prop(root, "wooden_crate_01", new Vector3(-4.6f, 0f, 22.4f), -12f);
            Prop(root, "wooden_crate_01", new Vector3(4.6f, 0f, 32.8f), 15f, true, true);
            Prop(root, "wooden_crate_01", new Vector3(-4.6f, 0f, 37.5f), -20f, true, true);
            Prop(root, "wooden_crate_01", new Vector3(3.6f, 0f, 44.6f), 10f);
            Prop(root, "plastic_crate_01", new Vector3(-9f, 0f, 43.5f), 0f);
            Prop(root, "plastic_crate_01", new Vector3(9f, 0f, 33.2f), 30f, true, true);
            Prop(root, "propane_tank", new Vector3(-9.6f, 0f, 45.8f), 0f);
            // O pivô da old_tyre é o centro (y -0,30..+0,30): em y=0 metade do pneu some no piso.
            Prop(root, "old_tyre", new Vector3(4.2f, 0.3f, 34.2f), 30f);
            Prop(root, "old_tyre", new Vector3(4.2f, 0.5f, 35f), 60f);
            Prop(root, "plastic_monobloc_chair_01", new Vector3(-6.4f, 0f, 40.5f), 160f);
            Prop(root, "hanging_industrial_lamp", new Vector3(0f, 5.05f, 34f), 0f, false);
            Prop(root, "hanging_industrial_lamp", new Vector3(-4f, 5.05f, 42f), 0f, false);
            Prop(root, "mounted_fluorescent_lights", new Vector3(0f, 4.55f, 38f), 0f, false);
            Prop(root, "korean_public_payphone_01", PayphonePos, 90f);
            Prop(root, "concrete_road_barrier", new Vector3(-4f, 0f, 33.5f), 0f);
            Prop(root, "concrete_road_barrier", new Vector3(4f, 0f, 36.5f), 0f);
            Prop(root, "Barrel_01", new Vector3(6.2f, 0f, 36.8f), 10f, true, true);
            Prop(root, "Barrel_01", new Vector3(6.4f, 0f, 37.6f), 55f);
            PointLight("Luz da mesa", new Vector3(-7.2f, 1.4f, 36f), new Color(1f, 0.72f, 0.4f), 1.2f, 4f);
        }

        /// <summary>Instancia um modelo glTF do Poly Haven (se existir) e, se pedido, um colisor do tamanho dele.</summary>
        private static GameObject Prop(Transform parent, string name, Vector3 pos, float yaw,
            bool collider = true, bool physics = false)
        {
            string path = $"{PropsDir}/{name}/{name}_1k.gltf";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null)
            {
                Debug.LogWarning($"[Ecos] Modelo {path} não encontrado; prop ignorado.");
                return null;
            }
            var go = PrefabUtility.InstantiatePrefab(asset) as GameObject ?? Object.Instantiate(asset);
            go.name = name;
            go.transform.SetParent(parent, true);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            if (collider) AddBoundsCollider(go);
            if (physics) MakePhysics(go);
            return go;
        }

        /// <summary>Caixote/ barril que o tiro e o empurrão do corpo movem de verdade.</summary>
        private static void MakePhysics(GameObject go)
        {
            var body = go.AddComponent<Rigidbody>();
            body.mass = 16f;
            body.linearDamping = 0.35f;
            body.angularDamping = 0.55f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        private static void AddBoundsCollider(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return;
            // O BoxCollider é local: medir o AABB com o objeto girado e converter o tamanho como se
            // fosse vetor deformava caixa em prop com yaw (a 45° a largura virava zero).
            var rot = go.transform.rotation;
            go.transform.rotation = Quaternion.identity;
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            var box = go.AddComponent<BoxCollider>();
            box.center = b.center - go.transform.position;
            box.size = b.size;
            go.transform.rotation = rot;
        }

        /// <summary>
        /// Analgésico (caixa de remédios) ou curativo (rolo de esparadrapo) no chão, com os modelos
        /// do Poly Haven; sem eles, um frasco e uma caixinha de formas simples. O brilho é verde
        /// para não se confundir com o âmbar das pistas.
        /// </summary>
        private static GameObject CreatePickup(FirstAidItem item, int amount, Vector3 pos)
        {
            bool pills = item == FirstAidItem.Painkiller;
            var go = new GameObject(pills ? "Item - Analgésico" : "Item - Curativo");
            go.transform.position = pos;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, 0.8f, 0f);
            box.size = new Vector3(1.2f, 1.6f, 1.2f);
            go.AddComponent<Pickup>().Configure(item, amount);

            string model = pills ? "medical_box" : "medical_tape";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>($"{PropsDir}/{model}/{model}_1k.gltf");
            GameObject visual;
            if (asset != null)
            {
                visual = PrefabUtility.InstantiatePrefab(asset) as GameObject ?? Object.Instantiate(asset);
                visual.transform.SetParent(go.transform, false);
                // A caixa tem 52 cm e o rolo 4,5 cm: aproxima os dois de um tamanho que se vê no chão.
                visual.transform.localScale = Vector3.one * (pills ? 0.6f : 3f);
                visual.transform.localPosition = new Vector3(0f, pills ? 0f : 0.04f, 0f);
            }
            else
            {
                visual = GameObject.CreatePrimitive(pills ? PrimitiveType.Cylinder : PrimitiveType.Cube);
                Object.DestroyImmediate(visual.GetComponent<Collider>());
                visual.transform.SetParent(go.transform, false);
                visual.transform.localScale = pills ? new Vector3(0.09f, 0.08f, 0.09f) : new Vector3(0.2f, 0.06f, 0.14f);
                visual.transform.localPosition = new Vector3(0f, pills ? 0.08f : 0.03f, 0f);
                visual.GetComponent<Renderer>().sharedMaterial = pills
                    ? Mat("Frasco de analgésico", new Color(0.85f, 0.45f, 0.12f), 0.6f)
                    : Mat("Caixa de curativo", new Color(0.86f, 0.86f, 0.82f), 0.2f);
            }
            visual.name = "Visual";

            var glow = PointLight("Brilho do item", pos + Vector3.up * 0.35f, new Color(0.55f, 0.88f, 0.66f), 0.7f, 2f);
            glow.transform.SetParent(go.transform, true);
            return go;
        }

        /// <summary>Caixa de munição: caixote pequeno com faixa âmbar, para repor uma arma específica.</summary>
        private static GameObject CreateAmmo(string name, Vector3 pos, int slot, int rounds)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.5f, 0f);
            trigger.size = new Vector3(1.3f, 1.4f, 1.3f);
            go.AddComponent<AmmoPickup>().Configure(slot, rounds);

            var crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crate.name = "Visual";
            Object.DestroyImmediate(crate.GetComponent<Collider>());
            crate.transform.SetParent(go.transform, false);
            crate.transform.localPosition = new Vector3(0f, 0.16f, 0f);
            crate.transform.localScale = new Vector3(0.36f, 0.3f, 0.26f);
            crate.GetComponent<Renderer>().sharedMaterial = Mat("Caixa de munição", new Color(0.17f, 0.2f, 0.16f), 0.3f);

            var band = GameObject.CreatePrimitive(PrimitiveType.Cube);
            band.name = "Faixa";
            Object.DestroyImmediate(band.GetComponent<Collider>());
            band.transform.SetParent(crate.transform, false);
            band.transform.localScale = new Vector3(1.04f, 0.16f, 1.04f);
            band.GetComponent<Renderer>().sharedMaterial = Mat("Faixa de munição", new Color(0.92f, 0.66f, 0.2f), 0.4f);

            PointLight("Brilho da munição", pos + Vector3.up * 0.4f, new Color(0.95f, 0.72f, 0.3f), 0.55f, 1.8f)
                .transform.SetParent(go.transform, true);
            return go;
        }

        /// <summary>Bloqueios de concreto e fita da polícia fechando o beco até a cena ser investigada.</summary>
        private static GameObject BuildBarrier()
        {
            var root = new GameObject("Barreira do beco");
            root.transform.position = new Vector3(0f, 0f, BarrierZ);
            for (int i = 0; i < 6; i++)
                Prop(root.transform, "concrete_road_barrier", new Vector3(-8.5f + i * 3.4f, 0f, BarrierZ), i % 2 == 0 ? 0f : 4f, false);

            var tape = Mat("Fita da polícia", new Color(0.78f, 0.65f, 0.12f), 0.12f);
            for (int i = 0; i < 2; i++)
            {
                var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                strip.name = "Fita amarela";
                Object.DestroyImmediate(strip.GetComponent<Collider>());
                strip.transform.SetParent(root.transform, false);
                strip.transform.localPosition = new Vector3(0f, 1.1f + i * 0.35f, 0.1f);
                strip.transform.localScale = new Vector3(19f, 0.07f, 0.02f);
                strip.transform.localRotation = Quaternion.Euler(0f, 0f, i == 0 ? 1.2f : -0.8f);
                strip.GetComponent<Renderer>().sharedMaterial = tape;
            }
            var wall = root.AddComponent<BoxCollider>();
            wall.center = new Vector3(0f, 1.5f, 0f);
            wall.size = new Vector3(19.5f, 3f, 0.8f);
            return root;
        }
    }
}
