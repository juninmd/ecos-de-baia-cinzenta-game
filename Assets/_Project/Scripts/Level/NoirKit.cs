using UnityEngine;

namespace Ecos.Level
{
    /// <summary>
    /// Peças prontas de cidade noir para montar qualquer nível: fachadas, escada de incêndio, postes,
    /// lixeiras, pilhas de caixote, canos, fiação. Convenção: a frente olha para +Z local e a origem fica
    /// no chão, encostada na parede; <c>yaw</c> 90 encosta na parede oeste e -90 na leste.
    /// </summary>
    public static class NoirKit
    {
        public const float Bay = 3f; // largura e altura de cada módulo de fachada

        private const string Factory = "modular_factory_facade";
        private const string Apartments = "modular_urban_apartments_facade";
        private const string FireEscapeKit = "modular_fire_escape";
        private const string Fence = "modular_chainlink_fence";
        private const string Pipes = "modular_pipes";

        public static readonly Color Sodium = new(1f, 0.6f, 0.28f);
        public static readonly Color Moonlight = new(0.5f, 0.66f, 1f);
        public static readonly Color Tungsten = new(1f, 0.74f, 0.45f);

        public static readonly Finish DarkSteel = new() { Name = "Aço escuro", Color = new Color(0.13f, 0.14f, 0.15f), Smoothness = 0.45f };
        public static readonly Finish Cable = new() { Name = "Fiação", Color = new Color(0.02f, 0.02f, 0.025f), Smoothness = 0.35f };
        public static readonly Finish WarmPane = new() { Name = "Janela quente", Color = new Color(1f, 0.72f, 0.38f), Smoothness = 0.1f, Emission = new Color(1.1f, 0.5f, 0.15f) };
        public static readonly Finish ColdPane = new() { Name = "Janela fria", Color = new Color(0.55f, 0.8f, 1f), Smoothness = 0.1f, Emission = new Color(0.16f, 0.42f, 0.75f) };
        public static readonly Finish LampGlow = new() { Name = "Lâmpada de poste", Color = new Color(1f, 0.8f, 0.5f), Smoothness = 0.1f, Emission = new Color(6f, 3.2f, 1.2f) };
        /// <summary>Tijolo escuro liso: laterais e fundos que ficam na sombra.</summary>
        public static readonly Finish SootWall = new() { Name = "Parede de fuligem", Color = new Color(0.2f, 0.15f, 0.13f), Smoothness = 0.12f };
        /// <summary>Arranha-céu distante: a textura já é só janela acesa no preto.</summary>
        public static readonly Finish Skyline = new() { Name = "Skyline", Texture = "Facade016", Tiling = new Vector2Tiling(1f, 2f), Color = new Color(0.02f, 0.02f, 0.03f), Smoothness = 0.1f, Glow = 5f };

        // Janelas do kit de fábrica: sufixo da peça, X do centro e largura do vão, por andar 1 e 2.
        private static readonly (string id, float x, float width)[] FactoryWindows =
            { ("large", 1.5f, 2.1f), ("medium", 5.5f, 1.5f), ("double", 13.5f, 2.4f) };

        /// <summary>
        /// Fachada de tijolo com janelas, <paramref name="bays"/> vãos por <paramref name="floors"/> andares.
        /// <paramref name="lit"/> é a fração de janelas acesas; a mesma semente dá sempre o mesmo prédio.
        /// </summary>
        public static void BrickFacade(LevelBlueprint bp, Vector3 origin, float yaw, int bays, int floors, int seed, float lit = 0.18f)
        {
            var rng = new System.Random(seed);
            int style = rng.Next(FactoryWindows.Length);
            for (int f = 0; f < floors; f++)
            {
                for (int b = 0; b < bays; b++)
                {
                    float x = (b - (bays - 1) * 0.5f) * Bay;
                    // Colunas alternam dois tipos de janela: ritmo de prédio de verdade, não sorteio por vão.
                    var w = FactoryWindows[(style + (b % 3 == 1 ? 1 : 0)) % FactoryWindows.Length];
                    string floor = f == 0 ? "01" : "02";
                    float baseY = f == 0 ? 4f : 8f;
                    bp.Module(Factory, new Vector3(w.x, baseY, 0f), Turn.Apply(origin, yaw, x, f * Bay, 0f), yaw, false,
                        $"wall_window_centered_{w.id}_{floor}", $"window_centered_{w.id}_{floor}");
                    Pane(bp, Turn.Apply(origin, yaw, x, f * Bay + 1.4f, -0.152f), yaw, w.width - 0.12f, 1.5f, rng, lit);
                }
            }
            Cornice(bp, Factory, "crown_standard_standard_01", new Vector3(-18.5f, 7f, 0f), origin, yaw, bays, floors * Bay);
        }

        /// <summary>Prédio de apartamentos com térreo: portas em <paramref name="doorBay"/> e janelas nos andares.</summary>
        public static void Apartments3m(LevelBlueprint bp, Vector3 origin, float yaw, int bays, int floors, int seed, int doorBay, float lit = 0.2f)
        {
            var rng = new System.Random(seed);
            for (int b = 0; b < bays; b++)
            {
                float x = (b - (bays - 1) * 0.5f) * Bay;
                Vector3 ground = Turn.Apply(origin, yaw, x, 0f, 0f);
                if (b == doorBay)
                    bp.Module(Apartments, new Vector3(9.5f, 0f, 0f), ground, yaw, false,
                        "wall_door_centered_large_01", "door_centered_large_01");
                else
                    bp.Module(Apartments, new Vector3(-1.5f, 0f, 0f), ground, yaw, false, "wall_standard_standard_01");
                bp.Module(Apartments, new Vector3(b == doorBay ? 9.5f : -1.5f, -1f, 0f), ground, yaw, false,
                    b == doorBay ? "dado_door_centered_large_01" : "dado_standard_standard_01");

                for (int f = 1; f < floors; f++)
                {
                    bool wide = b % 2 == 0;
                    string kind = wide ? "double" : "large";
                    string floor = f == 1 ? "01" : "02";
                    float px = wide ? 17.5f : 9.5f, py = f == 1 ? 4f : 8f;
                    bp.Module(Apartments, new Vector3(px, py, 0f), Turn.Apply(origin, yaw, x, f * Bay, 0f), yaw, false,
                        $"wall_window_centered_{kind}_{floor}", $"window_centered_{kind}_{floor}");
                    Pane(bp, Turn.Apply(origin, yaw, x, f * Bay + 1.3f, -0.072f), yaw, wide ? 2.14f : 1.64f, 1.46f, rng, lit);
                }
            }
            Cornice(bp, Apartments, "cornice_standard_standard_01", new Vector3(-1.5f, 3.4f, 0f), origin, yaw, bays, Bay - 0.1f);
            Cornice(bp, Apartments, "crown_standard_standard_01", new Vector3(-1.5f, 4f, 0f), origin, yaw, bays, floors * Bay);
        }

        /// <summary>Parede de tijolo sem janela (beco, empena).</summary>
        public static void BrickWall(LevelBlueprint bp, Vector3 origin, float yaw, int bays, int floors)
        {
            for (int f = 0; f < floors; f++)
                for (int b = 0; b < bays; b++)
                    bp.Module(Factory, new Vector3(-18.5f, 0f, 0f), Turn.Apply(origin, yaw, (b - (bays - 1) * 0.5f) * Bay, f * Bay, 0f), yaw, false, "wall_standard_standard_01");
        }

        private static void Pane(LevelBlueprint bp, Vector3 center, float yaw, float width, float height, System.Random rng, float lit)
        {
            // O vidro do kit é opaco: janela apagada é só ele; a acesa ganha uma lâmina de luz logo à frente.
            double roll = rng.NextDouble(), tone = rng.NextDouble();
            if (roll >= lit) return;
            bp.Block("Janela acesa", center, new Vector3(width, height, 0.01f), tone < 0.72 ? WarmPane : ColdPane, 0f, false).Yaw = yaw;
        }

        private static void Cornice(LevelBlueprint bp, string kit, string node, Vector3 pivot, Vector3 origin, float yaw, int bays, float y)
        {
            for (int b = 0; b < bays; b++)
                bp.Module(kit, pivot, Turn.Apply(origin, yaw, (b - (bays - 1) * 0.5f) * Bay, y, 0f), yaw, false, node);
        }

        /// <summary>Escada de incêndio: patamares, lances e a escada de mão recolhida embaixo.</summary>
        public static void FireEscape(LevelBlueprint bp, Vector3 origin, float yaw, float firstLanding, int landings)
        {
            for (int i = 0; i < landings; i++)
            {
                float y = firstLanding + i * 4f;
                Vector3 at = Turn.Apply(origin, yaw, 0f, y, 0f);
                bp.Module(FireEscapeKit, new Vector3(0f, 4.02f, -0.78f), at, yaw, false, "modular_fire_escape_platform_middle");
                bp.Module(FireEscapeKit, new Vector3(0f, 5.1f, -0.78f), at, yaw, false, "modular_fire_escape_railing_middle");
                if (i < landings - 1)
                    bp.Module(FireEscapeKit, new Vector3(0f, -0.9f, -0.78f), at, yaw, false, "modular_fire_escape_stairs");
            }
        }

        /// <summary>Poste com luminária: facho de sódio no chão e um brilho em volta da lâmpada.</summary>
        public static void StreetLamp(LevelBlueprint bp, string name, Vector3 pos, float yaw, bool flicker = false, float power = 1f)
        {
            bp.Model("street_lamp_01", pos, yaw, true, false, 1.15f);
            Vector3 head = pos + new Vector3(0f, 4.05f, 0f);
            bp.Block($"{name} (lâmpada)", pos + new Vector3(0f, 3.92f, 0f), new Vector3(0.12f, 0.2f, 0.12f), LampGlow, 0f, false);
            bp.Cone($"{name} (facho)", head, 90f, 0f, Sodium, 130f * power, 12f, 128f);
            bp.Point(name, head + new Vector3(0f, 0.1f, 0f), Sodium, 7f * power, 9f, flicker);
        }

        /// <summary>Arandela sobre porta: ilumina a parede e um pedaço da calçada.</summary>
        public static void WallLamp(LevelBlueprint bp, string name, Vector3 origin, float yaw, float height, Color color, float power = 1f)
        {
            bp.Model("industrial_wall_lamp", Turn.Apply(origin, yaw, 0f, height, 0f), yaw, false, false, 1.5f);
            bp.Cone(name, Turn.Apply(origin, yaw, 0f, height - 0.1f, 0.35f), 78f, yaw, color, 26f * power, 6f, 110f);
        }

        /// <summary>Caçamba de lixo com tampa entreaberta e sacos em volta. Serve de cobertura (1,25 m).</summary>
        public static void Dumpster(LevelBlueprint bp, Vector3 origin, float yaw)
        {
            var paint = new Finish { Name = "Caçamba", Texture = "PaintedMetal006", Tiling = new Vector2Tiling(1f, 1f), Color = new Color(0.12f, 0.2f, 0.17f), Smoothness = 0.4f };
            var body = bp.Block("Caçamba de metal", Turn.Apply(origin, yaw, 0f, 0.65f, 0.62f), new Vector3(2f, 1.1f, 1.1f), paint);
            body.Yaw = yaw;
            var lid = bp.Block("Tampa da caçamba de metal", Turn.Apply(origin, yaw, 0f, 1.3f, 0.6f), new Vector3(2.06f, 0.06f, 1.2f), DarkSteel, -8f, false);
            lid.Yaw = yaw;
            bp.Model("trashbag", Turn.Apply(origin, yaw, 1.4f, 0f, 0.5f), yaw + 40f, false, false, 1.2f);
            bp.Model("trashbag", Turn.Apply(origin, yaw, 1.5f, 0f, 1f), yaw + 110f, false);
            bp.Model("cardboard_box_01", Turn.Apply(origin, yaw, -1.35f, 0f, 0.55f), yaw + 15f, false, false, 1.4f);
        }

        /// <summary>Pilha de três caixotes, cada um meio torto: cobertura para quem está de pé (1,75 m).</summary>
        public static void CrateStack(LevelBlueprint bp, Vector3 pos, float yaw)
        {
            const float s = 1.7f; // o caixote do arquivo tem só 34 cm de altura
            for (int i = 0; i < 3; i++)
                bp.Model("wooden_crate_01", Turn.Apply(pos, yaw, i == 1 ? 0.1f : 0f, i * 0.585f, i == 2 ? 0.05f : 0f), yaw + (i == 1 ? 7f : i * -3f), true, false, s);
        }

        /// <summary>Canos descendo a parede, com emenda e registro.</summary>
        public static void PipeRun(LevelBlueprint bp, Vector3 origin, float yaw, float bottom, float height)
        {
            for (int k = 0; k < 2; k++)
            {
                float x = k * 0.28f;
                for (float y = 0f; y < height - 0.01f; y += 2f)
                    bp.Module(Pipes, new Vector3(0.7f, 0f, -0.1f), Turn.Apply(origin, yaw, x, bottom + y, 0f), yaw, false, "pipe_200cm_metal");
            }
            bp.Module(Pipes, new Vector3(1.2f, 1.4f, -0.1f), Turn.Apply(origin, yaw, 0f, bottom + 0.8f, 0f), yaw, false, "pipe_valve_large_metal");
        }

        /// <summary>Alambrado de painéis de 2 m, com um colisor só.</summary>
        public static void ChainFence(LevelBlueprint bp, Vector3 origin, float yaw, int panels)
        {
            for (int i = 0; i < panels; i++)
            {
                float x = (i - (panels - 1) * 0.5f) * 2f;
                bp.Module(Fence, new Vector3(-0.995f, 0f, 0f), Turn.Apply(origin, yaw, x, 0f, 0f), yaw, false, "modular_chainlink_fence_double");
                bp.Module(Fence, new Vector3(-1f, 0f, -1f), Turn.Apply(origin, yaw, x - 1f, 0f, 0f), yaw, false, "modular_chainlink_fence_post");
            }
            bp.Module(Fence, new Vector3(-1f, 0f, -1f), Turn.Apply(origin, yaw, panels, 0f, 0f), yaw, false, "modular_chainlink_fence_post");
        }

        /// <summary>Fio atravessando a rua, com barriga no meio.</summary>
        public static void OverheadCable(LevelBlueprint bp, Vector3 a, Vector3 b, float sag)
        {
            const int parts = 6;
            Vector3 prev = a;
            for (int i = 1; i <= parts; i++)
            {
                float t = i / (float)parts;
                Vector3 p = a + (b - a) * t + new Vector3(0f, -4f * sag * t * (1f - t), 0f);
                Vector3 d = p - prev;
                float flat = Mathf.Sqrt(d.x * d.x + d.z * d.z);
                var seg = bp.Block("Fio", (p + prev) * 0.5f, new Vector3(0.025f, 0.025f, d.magnitude), Cable,
                    -Mathf.Atan2(d.y, flat) * Mathf.Rad2Deg, false);
                seg.Yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                prev = p;
            }
        }

        /// <summary>Caixa d'água de telhado (silhueta contra o céu).</summary>
        public static void WaterTank(LevelBlueprint bp, Vector3 roof, float yaw)
        {
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? -0.8f : 0.8f, z = i < 2 ? -0.8f : 0.8f;
                var leg = bp.Block("Pé do reservatório (metal)", Turn.Apply(roof, yaw, x, 0.9f, z), new Vector3(0.14f, 1.8f, 0.14f), DarkSteel, 0f, false);
                leg.Yaw = yaw;
            }
            bp.Model("Barrel_01", roof + new Vector3(0f, 1.8f, 0f), yaw, false, false, 4.2f);
        }

        /// <summary>Rua com o chão em ladrilhos: cada pedaço recebe as próprias luzes (o URP limita luzes por objeto).</summary>
        public static void Ground(LevelBlueprint bp, string name, Vector3 center, float width, float length, float tile, Finish finish)
        {
            int nx = System.Math.Max(1, (int)System.Math.Round(width / tile)), nz = System.Math.Max(1, (int)System.Math.Round(length / tile));
            float w = width / nx, l = length / nz;
            for (int i = 0; i < nx; i++)
                for (int k = 0; k < nz; k++)
                    bp.Floor(name, new Vector3(center.x - width * 0.5f + (i + 0.5f) * w, center.y, center.z - length * 0.5f + (k + 0.5f) * l), w, l, finish);
        }
    }
}
