using System.Collections.Generic;
using System.Linq;
using Ecos.Atmosphere;
using Ecos.Audio;
using Ecos.Effects;
using Ecos.Level;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ecos.Editor
{
    /// <summary>
    /// Monta na Unity a planta de um nível (<see cref="LevelBlueprint"/>): blocos, pisos, poças, modelos,
    /// partes de kits, luzes, letreiros, zonas de clima e fumaça. O desenho do lugar mora em Scripts/Level;
    /// aqui só existe a tradução para GameObjects.
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        private const int IgnoreRaycastLayer = 2;

        /// <summary>Kits já abertos nesta geração, para copiar as partes sem instanciar o arquivo toda vez.</summary>
        private static readonly Dictionary<string, GameObject> Kits = new();

        private static Transform WriteBlueprint(LevelBlueprint bp)
        {
            foreach (var error in BlueprintRules.Check(bp)) Debug.LogWarning($"[Ecos] {bp.Name}: {error}");

            var root = new GameObject($"Cenário · {bp.Name}").transform;
            var shell = Child(root, "Estrutura");
            var props = Child(root, "Props (Poly Haven)");
            var lights = Child(root, "Luzes");
            var climate = Child(root, "Clima");

            foreach (var p in bp.Pieces)
            {
                GameObject go = p.Kind switch
                {
                    PieceKind.Block => WriteBlock(p),
                    PieceKind.Floor => WriteFloor(p),
                    PieceKind.Puddle => WritePuddle(p),
                    PieceKind.Model => WriteModel(p),
                    _ => WriteModule(p)
                };
                if (go != null) go.transform.SetParent(p.Kind is PieceKind.Model or PieceKind.Module ? props : shell, true);
            }
            foreach (var kit in Kits.Values) if (kit != null) Object.DestroyImmediate(kit);
            Kits.Clear();

            foreach (var l in bp.Lights) WriteLight(l).transform.SetParent(lights, true);
            foreach (var s in bp.Signs) Sign(s.Name, s.Text, s.Position, s.Yaw, s.Color, s.Size);
            foreach (var z in bp.Zones) WriteZone(climate, z);
            foreach (var a in bp.Ambient)
                Ambient(climate, a.Name, a.Position, a.Kind switch
                {
                    AmbientKind.Steam => AmbientVfx.Kind.ManholeSteam,
                    AmbientKind.Dust => AmbientVfx.Kind.DustMotes,
                    _ => AmbientVfx.Kind.GroundMist
                }, a.Area);
            return root;
        }

        private static Transform Child(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        // ---------------------------------------------------------------- Peças

        private static GameObject WriteBlock(Piece p)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = p.Name;
            go.transform.SetPositionAndRotation(p.Position, Quaternion.Euler(p.Pitch, p.Yaw, 0f));
            go.transform.localScale = p.Size;
            go.GetComponent<Renderer>().sharedMaterial = FinishMat(p.Finish);
            if (!p.Solid) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.isStatic = true;
            return go;
        }

        private static GameObject WriteFloor(Piece p)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Plane); // 10 × 10 m
            go.name = p.Name;
            go.transform.SetPositionAndRotation(p.Position, Quaternion.Euler(0f, p.Yaw, 0f));
            go.transform.localScale = new Vector3(p.Size.x * 0.1f, 1f, p.Size.z * 0.1f);
            go.GetComponent<Renderer>().sharedMaterial = FinishMat(p.Finish);
            if (!p.Solid) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.isStatic = true;
            return go;
        }

        /// <summary>Leque de triângulos em volta do centro, virado para cima.</summary>
        private static GameObject WritePuddle(Piece p)
        {
            int n = p.Outline.Length;
            var vertices = new Vector3[n + 1];
            var normals = new Vector3[n + 1];
            var uv = new Vector2[n + 1];
            var triangles = new int[n * 3];
            normals[n] = Vector3.up;
            for (int i = 0; i < n; i++)
            {
                vertices[i] = p.Outline[i];
                normals[i] = Vector3.up;
                uv[i] = new Vector2(p.Outline[i].x, p.Outline[i].z);
                triangles[i * 3] = n;
                triangles[i * 3 + 1] = (i + 1) % n;
                triangles[i * 3 + 2] = i;
            }
            var mesh = new Mesh { name = "Poça", vertices = vertices, normals = normals, uv = uv, triangles = triangles };
            mesh.RecalculateBounds();

            var go = new GameObject(p.Name);
            go.transform.position = p.Position;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = FinishMat(p.Finish);
            r.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        private static GameObject LoadModel(string model)
        {
            string path = $"{PropsDir}/{model}/{model}_1k.gltf";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) Debug.LogWarning($"[Ecos] Modelo {path} não encontrado; peça ignorada.");
            return asset;
        }

        private static GameObject WriteModel(Piece p)
        {
            var asset = LoadModel(p.Model);
            if (asset == null) return null;
            // Alguns arquivos trazem escala e altura na própria raiz: ela fica num filho, intacta.
            var holder = new GameObject(p.Model);
            var visual = PrefabUtility.InstantiatePrefab(asset) as GameObject ?? Object.Instantiate(asset);
            visual.transform.SetParent(holder.transform, false);
            if (p.Solid) AddBoundsCollider(holder);
            holder.transform.SetPositionAndRotation(p.Position, Quaternion.Euler(p.Pitch, p.Yaw, 0f));
            holder.transform.localScale = p.Size;
            if (p.Physics) MakePhysics(holder);
            return holder;
        }

        private static GameObject WriteModule(Piece p)
        {
            if (!Kits.TryGetValue(p.Model, out var kit))
            {
                var asset = LoadModel(p.Model);
                kit = asset != null ? Object.Instantiate(asset) : null;
                Kits[p.Model] = kit;
            }
            if (kit == null) return null;

            var holder = new GameObject(p.Name);
            // A planta usa as coordenadas do arquivo glTF; o importador espelha o X.
            var pivot = new Vector3(-p.Pivot.x, p.Pivot.y, p.Pivot.z);
            var parts = kit.GetComponentsInChildren<Transform>(true);
            foreach (string node in p.Nodes)
            {
                var source = parts.FirstOrDefault(t => t.name == node);
                if (source == null)
                {
                    Debug.LogWarning($"[Ecos] {p.Model} não tem a parte {node}.");
                    continue;
                }
                var part = Object.Instantiate(source.gameObject, source.position - pivot, source.rotation, holder.transform);
                part.name = node;
            }
            if (p.Solid) AddBoundsCollider(holder);
            holder.transform.SetPositionAndRotation(p.Position, Quaternion.Euler(p.Pitch, p.Yaw, 0f));
            holder.transform.localScale = p.Size;
            return holder;
        }

        private static Material FinishMat(Finish f)
        {
            if (f.Texture == null)
            {
                bool glows = f.Emission.maxColorComponent > 0f;
                return glows ? Emissive(f.Name, f.Color, f.Emission) : Mat(f.Name, f.Color, f.Smoothness);
            }
            var tiling = new Vector2(f.Tiling.X, f.Tiling.Y);
            if (f.Glow <= 0f) return TiledMat(f.Texture, tiling, f.Color, f.Wet);

            // Prédio distante: a própria foto da fachada acende as janelas.
            var glow = Emissive($"{f.Texture}_aceso", new Color(0.05f, 0.05f, 0.05f), new Color(f.Glow, f.Glow, f.Glow));
            var source = TiledMat(f.Texture, tiling, f.Color);
            var map = source.GetTexture("_BaseMap");
            glow.SetTexture("_BaseMap", map);
            glow.SetTexture("_EmissionMap", map);
            glow.SetTextureScale("_BaseMap", tiling);
            EditorUtility.SetDirty(glow);
            return glow;
        }

        // ---------------------------------------------------------------- Luz e clima

        private static Light WriteLight(LightSpec l)
        {
            Light light;
            if (l.Spot)
            {
                light = Spot(l.Name, l.Position, Quaternion.Euler(l.Pitch, l.Yaw, 0f), l.Color, l.Intensity, l.Range, l.Angle);
                light.shadowNearPlane = 0.9f; // a própria luminária não tapa o facho
                if (l.Range <= 6f) light.shadows = LightShadows.None; // arandela: sombra custa mais do que mostra
            }
            else light = PointLight(l.Name, l.Position, l.Color, l.Intensity, l.Range);
            if (l.Flicker) Flicker(light);
            return light;
        }

        private static void WriteZone(Transform parent, ZoneSpec z)
        {
            var go = new GameObject($"Zona - {z.Name}") { layer = IgnoreRaycastLayer };
            go.transform.SetParent(parent, false);
            go.transform.position = z.Center;
            go.AddComponent<AtmosphereZone>().Configure(z.Mood, z.Size, z.Falloff, z.Roofed);
            if (!z.Roofed) return;
            var box = go.AddComponent<BoxCollider>(); // onde a chuva morre
            box.isTrigger = true;
            box.size = z.Size;
        }

        /// <summary>Liga o clima por zona, a trilha e a cidade ao fundo. Depois de <c>BuildEffects</c> (usa o relâmpago).</summary>
        private static void BuildClimate(GameObject systems, LevelBlueprint bp)
        {
            var moon = GameObject.Find("Luz da Lua");
            var interior = GameObject.Find("Pós · Interior");
            systems.AddComponent<AtmosphereDirector>().Configure(bp.BaseMood,
                moon != null ? moon.GetComponent<Light>() : null,
                systems.GetComponent<LightningStorm>(),
                interior != null ? interior.GetComponent<Volume>() : null,
                Loop("Chuva (som)"), Loop("Chuva no telhado"), Loop("Vento e trovão"),
                new[] { "Chuva", "Respingos da chuva" }
                    .Select(GameObject.Find).Where(g => g != null)
                    .Select(g => g.GetComponent<ParticleSystem>()).Where(ps => ps != null).ToArray());
            systems.AddComponent<NoirScore>();
            systems.AddComponent<CityAmbience>();
        }

        private static AudioSource Loop(string name)
        {
            var go = GameObject.Find(name);
            return go != null ? go.GetComponent<AudioSource>() : null;
        }
    }
}
