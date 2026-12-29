using Ecos.Chapter;
using Ecos.Items;
using UnityEditor;
using UnityEngine;

namespace Ecos.Editor
{
    /// <summary>Objetos soltos do jogo: itens no chão, munição e a barreira do beco (o cenário vem da planta).</summary>
    public static partial class PrototypeSceneBuilder
    {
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

        /// <summary>Porta de enrolar do Galpão 7: tampa o vão da fachada até o roteiro abrir.</summary>
        private static ChapterGate BuildWarehouseGate()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Portão do galpão (metal)";
            go.transform.position = new Vector3(0f, 1.7f, 28f);
            go.transform.localScale = new Vector3(6.8f, 3.4f, 0.14f);
            go.GetComponent<Renderer>().sharedMaterial =
                TiledMat("CorrugatedSteel005", new Vector2(2f, 1f), new Color(0.25f, 0.27f, 0.3f));
            go.AddComponent<Rigidbody>().isKinematic = true;
            var gate = go.AddComponent<ChapterGate>();
            gate.Configure(3.3f); // some dentro da viga da porta
            return gate;
        }

        /// <summary>Bloqueios de concreto e fita da polícia fechando o beco até a cena ser investigada.</summary>
        private static GameObject BuildBarrier()
        {
            var root = new GameObject("Barreira do beco");
            root.transform.position = new Vector3(0f, 0f, BarrierZ);
            for (int i = 0; i < 7; i++)
            {
                var block = Prop(root.transform, "concrete_road_barrier", new Vector3(-8.4f + i * 2.8f, 0f, BarrierZ), i % 2 == 0 ? 0f : 4f, false);
                if (block != null) block.transform.localScale *= 1.35f; // 2,1 m: não sobra vão para passar
            }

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
