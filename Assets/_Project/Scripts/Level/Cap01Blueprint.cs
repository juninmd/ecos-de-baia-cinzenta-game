using UnityEngine;

namespace Ecos.Level
{
    /// <summary>
    /// Planta da Vila da Ferrugem (Capítulo 1): rua alagada, beco e o Galpão 7. Só cenário, luz e clima;
    /// gente, pistas, itens e roteiro continuam no gerador da cena.
    /// </summary>
    public static class Cap01Blueprint
    {
        /// <summary>Orelhão no fundo do galpão (a pista final). O modelo fica preso num poste, a 1 m do chão.</summary>
        public static readonly Vector3 Payphone = new(-9.2f, 0f, 42f);

        private static Finish Tex(string texture, float tx, float ty, Color color, float smooth = 0.3f, bool wet = false) =>
            new() { Name = texture, Texture = texture, Tiling = new Vector2Tiling(tx, ty), Color = color, Smoothness = smooth, Wet = wet };

        private static Finish Flat(string name, Color color, float smooth) => new() { Name = name, Color = color, Smoothness = smooth };

        public static LevelBlueprint Build()
        {
            var bp = new LevelBlueprint("Cap01 · Vila da Ferrugem")
            {
                BaseMood = Mood.Street, Spawn = new Vector3(0f, 1f, -9f)
            };
            Street(bp);
            Village(bp);
            Warehouse(bp);
            StreetProps(bp);
            WarehouseProps(bp);
            Lighting(bp);
            Climate(bp);

            bp.Path.Add(new Vector3(0f, 0f, -9f));
            bp.Path.Add(new Vector3(0.3f, 0f, -1.5f));
            bp.Path.Add(new Vector3(1.2f, 0f, 9.4f));
            bp.Path.Add(new Vector3(0f, 0f, 14f));
            bp.Path.Add(new Vector3(0f, 0f, 30.5f));
            bp.Path.Add(new Vector3(0f, 0f, 39f));
            bp.Path.Add(new Vector3(-6.6f, 0f, 42.2f));
            return bp;
        }

        // ---------------------------------------------------------------- Rua

        private static void Street(LevelBlueprint bp)
        {
            var asphalt = Tex("Asphalt013", 2f, 2f, new Color(0.1f, 0.1f, 0.12f), 0.8f, true);
            NoirKit.Ground(bp, "Rua (asfalto molhado)", new Vector3(0f, 0f, 20f), 32f, 88f, 8f, asphalt);

            var concrete = Tex("Concrete022", 1f, 3f, new Color(0.32f, 0.32f, 0.34f));
            var curb = Flat("Guia de calçada", new Color(0.42f, 0.42f, 0.44f), 0.35f);
            for (int i = 0; i < 6; i++)
            {
                float z = -24f + 52f / 6f * (i + 0.5f), len = 52f / 6f;
                bp.Block("Calçada Leste", new Vector3(9.4f, 0.06f, z), new Vector3(2.8f, 0.12f, len), concrete);
                bp.Block("Calçada Oeste", new Vector3(-9.4f, 0.06f, z), new Vector3(2.8f, 0.12f, len), concrete);
            }
            bp.Block("Guia Leste", new Vector3(8.05f, 0.07f, 2f), new Vector3(0.16f, 0.14f, 52f), curb);
            bp.Block("Guia Oeste", new Vector3(-8.05f, 0.07f, 2f), new Vector3(0.16f, 0.14f, 52f), curb);

            // Poças: planos lisos que pegam o neon e os postes como espelho sujo.
            var puddle = Flat("Poça d'água", new Color(0.05f, 0.06f, 0.075f), 0.95f);
            Puddle(bp, -4.4f, -3.2f, 3.2f, 1.8f, puddle);
            Puddle(bp, 3.4f, 2.4f, 2.4f, 1.2f, puddle);
            Puddle(bp, -1.2f, 13.4f, 4.4f, 2.2f, puddle);
            Puddle(bp, 4.6f, 23.6f, 2.6f, 1.6f, puddle);
            Puddle(bp, -6.2f, 25.6f, 2.8f, 1.8f, puddle);
        }

        private static void Puddle(LevelBlueprint bp, float x, float z, float w, float l, Finish f) =>
            bp.Puddle(new Vector3(x, 0.015f, z), w * 1.35f, l * 1.35f, f);

        // ---------------------------------------------------------------- Contêineres-casa e prédios

        private static void Village(LevelBlueprint bp)
        {
            var mats = new[]
            {
                Tex("CorrugatedSteel007C", 2f, 1f, new Color(0.32f, 0.22f, 0.18f)),
                Tex("Rust004", 2f, 1f, new Color(0.35f, 0.2f, 0.12f)),
                Tex("CorrugatedSteel005", 2f, 1f, new Color(0.25f, 0.27f, 0.3f)),
                Tex("CorrugatedSteel007B", 2f, 1f, new Color(0.2f, 0.3f, 0.28f)),
            };
            for (int i = 0; i < 5; i++)
            {
                float z = -8f + i * 8f;
                bp.Block($"Contêiner E{i}", new Vector3(-12.2f, 1.5f, z), new Vector3(4f, 3f, 7.6f), mats[i % 4]);
                bp.Block($"Contêiner D{i}", new Vector3(12.2f, 1.5f, z), new Vector3(4f, 3f, 7.6f), mats[(i + 1) % 4]);
                if (i % 2 == 0) bp.Block($"Contêiner E{i} (alto)", new Vector3(-12.5f, 4.5f, z + 1f), new Vector3(4f, 3f, 7f), mats[(i + 2) % 4]);
                if (i % 3 != 1) bp.Block($"Contêiner D{i} (alto)", new Vector3(12.5f, 4.5f, z - 1f), new Vector3(4f, 3f, 7f), mats[(i + 3) % 4]);
            }

            // Prédios de tijolo atrás da vila: fecham o cânion com janelas de verdade.
            var brick = NoirKit.SootWall;
            for (int i = 0; i < 7; i++)
            {
                float z = -18f + i * 12f;
                float he = i % 3 == 1 ? 18f : i % 3 == 2 ? 14f : 16f, hw = i % 3 == 0 ? 18f : i % 3 == 1 ? 14f : 16f;
                bp.Block("Prédio Leste (parede)", new Vector3(18.5f, he * 0.5f, z), new Vector3(7f, he, 12f), brick);
                bp.Block("Prédio Oeste (parede)", new Vector3(-18.5f, hw * 0.5f, z), new Vector3(7f, hw, 12f), brick);
            }
            for (int i = 0; i < 4; i++)
            {
                float z = -6f + i * 12f;
                NoirKit.BrickFacade(bp, new Vector3(-14.7f, 3f, z), 90f, 4, 4, 100 + i, 0.2f);
                NoirKit.BrickFacade(bp, new Vector3(14.7f, 3f, z), -90f, 4, 4, 200 + i, 0.2f);
            }
            // Cidade alta ao norte, por cima do galpão: só janelas acesas na névoa.
            bp.Block("Arranha-céu 1", new Vector3(-9f, 17f, 62f), new Vector3(9f, 34f, 9f), NoirKit.Skyline, 0f, false);
            bp.Block("Arranha-céu 2", new Vector3(4f, 23f, 66f), new Vector3(11f, 46f, 9f), NoirKit.Skyline, 0f, false);
            bp.Block("Arranha-céu 3", new Vector3(14f, 14f, 60f), new Vector3(7f, 28f, 8f), NoirKit.Skyline, 0f, false);
            NoirKit.WaterTank(bp, new Vector3(-17f, 16f, 30f), 15f);
            NoirKit.WaterTank(bp, new Vector3(17.2f, 18f, 30f), -10f);

            var towerWall = Tex("Concrete022", 1f, 1f, new Color(0.26f, 0.27f, 0.3f));
            bp.Block("Muro da entrada", new Vector3(0f, 2f, -12f), new Vector3(24f, 4f, 1f), towerWall);
            bp.Block("Muro lateral E", new Vector3(-11.4f, 2f, -11f), new Vector3(1.2f, 4f, 6f), towerWall);
            bp.Block("Muro lateral D", new Vector3(11.4f, 2f, -11f), new Vector3(1.2f, 4f, 6f), towerWall);

            // Fiação cruzando a rua: recorta o céu e puxa o olho para o galpão.
            NoirKit.OverheadCable(bp, new Vector3(-10.5f, 6.1f, -2f), new Vector3(10.5f, 5.8f, 1.5f), 0.7f);
            NoirKit.OverheadCable(bp, new Vector3(-10.4f, 5.9f, 9f), new Vector3(10.4f, 6.2f, 7f), 0.8f);
            NoirKit.OverheadCable(bp, new Vector3(-10.4f, 6.1f, 17f), new Vector3(10.4f, 5.9f, 20f), 0.6f);
            NoirKit.OverheadCable(bp, new Vector3(-10.4f, 6.1f, 17.3f), new Vector3(6f, 5.2f, 27.6f), 0.5f);
        }

        // ---------------------------------------------------------------- Galpão 7

        private static void Warehouse(LevelBlueprint bp)
        {
            var facade = Tex("CorrugatedSteel009", 2f, 2f, new Color(0.3f, 0.3f, 0.32f));
            var wall = Tex("CorrugatedSteel009", 3f, 2f, new Color(0.3f, 0.25f, 0.2f));
            var beam = Tex("Rust007", 1f, 1f, new Color(0.22f, 0.15f, 0.11f));
            var roof = Tex("Rust004", 3f, 3f, new Color(0.16f, 0.12f, 0.1f));

            bp.Block("Fachada do galpão E", new Vector3(-6.8f, 3.05f, 28f), new Vector3(6.8f, 6.1f, 0.8f), facade);
            bp.Block("Fachada do galpão D", new Vector3(6.8f, 3.05f, 28f), new Vector3(6.8f, 6.1f, 0.8f), facade);
            bp.Block("Viga da porta", new Vector3(0f, 4.75f, 28f), new Vector3(6.8f, 2.7f, 0.8f), facade);
            for (int i = 0; i < 2; i++)
            {
                bp.Block("Parede do galpão E", new Vector3(-11f, 3.05f, 33f + i * 10f), new Vector3(1.6f, 6.1f, 10f), wall);
                bp.Block("Parede do galpão D", new Vector3(11f, 3.05f, 33f + i * 10f), new Vector3(1.6f, 6.1f, 10f), wall);
            }
            bp.Block("Fundo do galpão", new Vector3(0f, 3.05f, 48.4f), new Vector3(23.6f, 6.1f, 1f), wall);

            // Telhado com lanternim no meio: dentro não chove e a luz fria entra só pelo vão.
            for (int i = 0; i < 2; i++)
            {
                float z = 33.3f + i * 10.4f;
                bp.Block("Telhado do galpão (metal)", new Vector3(-6.6f, 6.2f, z), new Vector3(10.4f, 0.2f, 10.4f), roof);
                bp.Block("Telhado do galpão (metal)", new Vector3(6.6f, 6.2f, z), new Vector3(10.4f, 0.2f, 10.4f), roof);
            }
            var skylight = new Finish { Name = "Lanternim", Color = new Color(0.3f, 0.42f, 0.6f), Smoothness = 0.6f, Emission = new Color(0.05f, 0.09f, 0.17f) };
            bp.Block("Lanternim (vidro)", new Vector3(0f, 6.24f, 38.5f), new Vector3(2.8f, 0.06f, 20.8f), skylight);
            for (int i = 0; i < 8; i++)
                bp.Block("Caixilho do lanternim (metal)", new Vector3(0f, 6.16f, 29.4f + i * 2.6f), new Vector3(2.9f, 0.1f, 0.08f), beam);
            for (int i = 0; i < 4; i++)
                bp.Block("Viga do teto (metal)", new Vector3(0f, 5.92f, 31f + i * 5f), new Vector3(20.4f, 0.36f, 0.22f), beam);

            foreach (float x in new[] { -7f, 7f })
                foreach (float z in new[] { 33.5f, 43f })
                    bp.Block("Coluna (metal)", new Vector3(x, 2.95f, z), new Vector3(0.42f, 5.9f, 0.42f), beam);

            // Passarela e rampa.
            var steel = Tex("MetalWalkway002", 2f, 6f, new Color(0.3f, 0.32f, 0.34f));
            var rail = Flat("Corrimão", new Color(0.32f, 0.34f, 0.36f), 0.5f);
            bp.Block("Passarela", new Vector3(8.3f, 2.55f, 39f), new Vector3(3.6f, 0.2f, 12f), steel);
            bp.Block("Rampa da passarela", new Vector3(8.3f, 1.3f, 31.35f), new Vector3(2.4f, 0.2f, 5.9f), steel, -26.6f);
            for (int i = 0; i <= 5; i++)
                bp.Block($"Poste do corrimão {i}", new Vector3(6.55f, 3.2f, 33.2f + i * 2.3f), new Vector3(0.08f, 1.2f, 0.08f), rail);
            bp.Block("Corrimão", new Vector3(6.55f, 3.78f, 39.1f), new Vector3(0.08f, 0.08f, 12f), rail);
            bp.Block("Rodapé do corrimão", new Vector3(6.55f, 2.8f, 39.1f), new Vector3(0.06f, 0.06f, 12f), rail);

            NoirKit.Ground(bp, "Chão do galpão (concreto)", new Vector3(0f, 0.005f, 38.2f), 20.4f, 19.6f, 6.6f,
                Tex("Concrete015", 2f, 2f, new Color(0.3f, 0.3f, 0.32f), 0.35f));
        }

        // ---------------------------------------------------------------- Objetos

        private static void StreetProps(LevelBlueprint bp)
        {
            bp.Model("covered_car", new Vector3(-6.4f, 0f, 0.8f), 12f, true, false, 1.15f);
            bp.Model("wooden_crate_01", new Vector3(3.1f, 0f, 4.4f), 24f, true, true, 1.6f);
            bp.Model("Barrel_01", new Vector3(7.3f, 0f, 0.6f), 0f);
            bp.Model("Barrel_01", new Vector3(7.5f, 0f, 1.6f), 40f);
            bp.Model("metal_trash_can", new Vector3(-7.4f, 0f, 7.4f), 20f);
            bp.Model("trashbag", new Vector3(-7.1f, 0f, 8.4f), 70f, true, false, 1.2f);
            bp.Model("trashbag", new Vector3(7.4f, 0f, 3.4f), 10f, true, false, 1.2f);
            bp.Model("cardboard_box_01", new Vector3(-7.7f, 0f, 5.2f), 15f, true, false, 1.4f);
            bp.Model("water_manhole_cover", new Vector3(0.6f, 0.01f, 8f), 0f, false);
            bp.Model("water_manhole_cover", new Vector3(-2.8f, 0.01f, 25.2f), 20f, false);

            NoirKit.StreetLamp(bp, "Poste 1", new Vector3(-7.7f, 0f, -4f), 90f);
            NoirKit.StreetLamp(bp, "Poste 2", new Vector3(7.7f, 0f, 14.6f), -90f, true);
            NoirKit.StreetLamp(bp, "Poste 3", new Vector3(-7.7f, 0f, 22.4f), 90f, false, 0.8f);

            // Paredes: quem está olhando?
            const float w = -10.2f, e = 10.2f;
            bp.Model("security_camera_01", new Vector3(9.95f, 2.7f, 9.2f), -90f, false, false, 1.3f);
            bp.Model("exterior_aircon_unit", new Vector3(9.98f, 2.2f, -1f), -90f, false);
            bp.Model("power_box_01", new Vector3(-10.15f, 1.5f, 21.9f), 90f, false, false, 1.6f);
            bp.Model("utility_box_01", new Vector3(9.9f, 0.12f, 24f), -90f, true);
            NoirKit.WallLamp(bp, "Arandela da porta de enrolar", new Vector3(w, 0f, 14f), 90f, 2.75f, NoirKit.Tungsten);
            NoirKit.WallLamp(bp, "Arandela da janela", new Vector3(e, 0f, 6f), -90f, 2.8f, NoirKit.Tungsten, 0.8f);
            bp.Module("rollershutter_door", new Vector3(2f, 0f, 0f), new Vector3(w, 0.12f, 14f), 90f, false, "rollershutter_door_graffiti");
            bp.Module("rollershutter_window_01", new Vector3(3f, 0f, 0f), new Vector3(e, 0.75f, 6f), -90f, false, "rollershutter_window_01_graffiti");
            NoirKit.PipeRun(bp, new Vector3(e, 0f, 21f), -90f, 1f, 2f);
            NoirKit.PipeRun(bp, new Vector3(w, 0f, 6.6f), 90f, 0.2f, 4f);
            NoirKit.FireEscape(bp, new Vector3(-10.4f, 0f, 10f), 90f, 3.1f, 1);
            NoirKit.Dumpster(bp, new Vector3(e, 0f, 26.2f), -90f);

            // Cobertura do beco.
            NoirKit.CrateStack(bp, new Vector3(4.6f, 0f, 16.6f), 8f);
            NoirKit.CrateStack(bp, new Vector3(-4.6f, 0f, 22.4f), -12f);
        }

        private static void WarehouseProps(LevelBlueprint bp)
        {
            bp.Model("metal_office_desk", new Vector3(-7.2f, 0f, 36f), 90f);
            bp.Model("drawer_cabinet", new Vector3(-9.9f, 0f, 38.2f), 90f);
            bp.Model("desk_lamp_arm_01", new Vector3(-7.3f, 0.88f, 36.6f), 90f, false);
            Lying(bp, "magnifying_glass_01", new Vector3(-7f, 0.8f, 36.2f), 15f);
            bp.Model("Camera_01", new Vector3(-7.4f, 0.79f, 36f), -20f, false);
            Lying(bp, "crowbar_01", new Vector3(-6.95f, 0.82f, 35.6f), 40f);
            Lying(bp, "service_pistol", new Vector3(-7.45f, 0.82f, 35.6f), -70f);
            bp.Model("vintage_flashlight", new Vector3(-7f, 0.79f, 35.3f), 80f, false);
            // A estante do arquivo tem 21 m de altura: a 1:10 vira uma estante de galpão.
            bp.Model("steel_frame_shelves_01", new Vector3(-9.85f, 0f, 46.6f), 90f, true, false, 0.1f);
            bp.Model("steel_frame_shelves_01", new Vector3(-9.85f, 0f, 45.3f), 90f, true, false, 0.1f);
            bp.Model("steel_frame_shelves_01", new Vector3(-3.5f, 0f, 47.5f), 180f, true, false, 0.12f);

            // Cobertura da luta.
            NoirKit.CrateStack(bp, new Vector3(4.6f, 0f, 32.7f), 15f);
            NoirKit.CrateStack(bp, new Vector3(-4.6f, 0f, 37.3f), -20f);
            bp.Model("wooden_crate_01", new Vector3(3.6f, 0f, 44.6f), 10f, true, true, 1.6f);
            bp.Model("plastic_crate_01", new Vector3(-9.4f, 0f, 43.8f), 0f, true, false, 1.6f);
            bp.Model("plastic_crate_01", new Vector3(5.4f, 0f, 43.2f), 30f, true, true, 1.6f);
            bp.Model("propane_tank", new Vector3(-6.2f, 0f, 47.2f), 0f, true, false, 1.6f);
            bp.Model("old_tyre", new Vector3(9.4f, 0.1f, 37.2f), 30f).Pitch = 90f;
            bp.Model("old_tyre", new Vector3(9.45f, 0.27f, 37.25f), 60f).Pitch = 90f;
            bp.Model("plastic_monobloc_chair_01", new Vector3(-6f, 0f, 36.4f), 80f);
            bp.Model("concrete_road_barrier", new Vector3(-4f, 0f, 33.5f), 0f, true, false, 1.35f);
            bp.Model("concrete_road_barrier", new Vector3(4f, 0f, 36.5f), 0f, true, false, 1.35f);
            bp.Model("Barrel_01", new Vector3(5.7f, 0f, 36.6f), 10f, true, true);
            bp.Model("Barrel_01", new Vector3(5.9f, 0f, 37.5f), 55f);

            bp.Model("hanging_industrial_lamp", new Vector3(0f, 5.75f, 36f), 0f, false, false, 1.3f);
            bp.Model("hanging_industrial_lamp", new Vector3(-4f, 5.75f, 43.5f), 0f, false, false, 1.3f);
            bp.Module("mounted_fluorescent_lights", new Vector3(0f, 0f, 0.3f), new Vector3(8.6f, 2.44f, 41.5f), 90f, false, "mounted_fluorescent_lights_a");

            // Orelhão preso num poste de concreto (o modelo é só o aparelho, de 74 cm).
            var post = Tex("Concrete022", 1f, 1f, new Color(0.3f, 0.3f, 0.32f));
            bp.Block("Coluna do orelhão (concreto)", Payphone + new Vector3(-0.32f, 1.15f, 0f), new Vector3(0.24f, 2.3f, 0.6f), post);
            bp.Model("korean_public_payphone_01", Payphone + new Vector3(-0.09f, 1f, -0.06f), 90f, false);
        }

        /// <summary>Objeto fino que o arquivo traz de pé: deita na mesa.</summary>
        private static void Lying(LevelBlueprint bp, string model, Vector3 pos, float yaw) =>
            bp.Model(model, pos, yaw, false).Pitch = 90f;

        // ---------------------------------------------------------------- Luz

        private static void Lighting(LevelBlueprint bp)
        {
            // Regra do noir: poças de luz quente no escuro frio. Cada luz tem dono visível na cena.
            bp.Point("Neon Aeterna", new Vector3(8.9f, 4.5f, 6f), new Color(1f, 0.16f, 0.5f), 16f, 12f, true);
            bp.Point("Neon do penhor", new Vector3(-9.1f, 4.1f, 20f), new Color(0.14f, 0.85f, 1f), 13f, 11f, true);
            bp.Point("Neon do galpão", new Vector3(0f, 4.6f, 26.6f), new Color(1f, 0.36f, 0.1f), 9f, 9f, true);
            bp.Point("Luz da viatura (azul)", new Vector3(-5.8f, 2f, 1.4f), new Color(0.15f, 0.3f, 1f), 9f, 8f);
            bp.Point("Luz da viatura (vermelha)", new Vector3(-6.8f, 2f, -0.4f), new Color(1f, 0.08f, 0.08f), 7f, 7f);

            // Refletores da perícia na cena do crime.
            bp.Cone("Foco da cena do crime", new Vector3(2.6f, 5.4f, 4.4f), 58f, 55f, new Color(1f, 0.86f, 0.68f), 95f, 14f, 58f);
            bp.Cone("Contraluz do beco", new Vector3(0f, 5.6f, 24.5f), 42f, 180f, NoirKit.Moonlight, 80f, 18f, 62f);

            // Galpão: uma lâmpada sobre a arena, luar pelo lanternim, a mesa do vigia e o orelhão.
            bp.Cone("Foco do galpão", new Vector3(0f, 4.1f, 36f), 90f, 0f, NoirKit.Tungsten, 95f, 10f, 125f);
            bp.Cone("Foco do fundo do galpão", new Vector3(-4f, 4.1f, 43.5f), 90f, 0f, NoirKit.Tungsten, 45f, 9f, 115f);
            bp.Cone("Luar do lanternim", new Vector3(0f, 6f, 40.5f), 68f, 180f, NoirKit.Moonlight, 60f, 14f, 70f);
            bp.Cone("Luz da porta do galpão", new Vector3(0f, 5.2f, 29.2f), 65f, 0f, new Color(0.45f, 0.58f, 0.9f), 40f, 11f, 80f);
            bp.Point("Fluorescente da passarela", new Vector3(8.6f, 2.2f, 41.5f), new Color(0.62f, 0.95f, 0.8f), 5f, 6f, true);
            bp.Point("Luz da mesa", new Vector3(-7f, 1.5f, 36.3f), NoirKit.Tungsten, 2.6f, 4.5f);
            bp.Point("Luz da cabine", Payphone + new Vector3(0.6f, 2.3f, 0f), new Color(0.7f, 0.9f, 1f), 5f, 5f);

            bp.Sign("Letreiro COMPRE AETERNA", "COMPRE FELICIDADE\nCOMPRE AETERNA", new Vector3(10.12f, 4.7f, 6f), 90f, new Color(1f, 0.3f, 0.7f));
            bp.Sign("Letreiro penhores", "PENHORES 24H", new Vector3(-10.12f, 4.2f, 20f), -90f, new Color(0.3f, 0.95f, 1f));
            bp.Block("Fundo do letreiro do galpão", new Vector3(0f, 4.7f, 27.55f), new Vector3(3.8f, 0.95f, 0.06f),
                Flat("Chapa do letreiro", new Color(0.03f, 0.03f, 0.035f), 0.3f));
            bp.Sign("Letreiro galpão", "GALPÃO 7", new Vector3(0f, 4.7f, 27.45f), 0f, new Color(1f, 0.45f, 0.15f));
            bp.Sign("Letreiro da torre", "AETERNA CORP", new Vector3(14.35f, 10.4f, 25.5f), 90f, new Color(0.95f, 0.25f, 0.5f), 0.14f);
            bp.Sign("Letreiro do beco", "SEM SAÍDA", new Vector3(-10.12f, 5.1f, 24.5f), -90f, new Color(0.55f, 0.2f, 1f), 0.05f);
            bp.Sign("Placa da cabine", "SÓ MOEDAS", Payphone + new Vector3(-0.18f, 2.1f, 0f), -90f, new Color(0.75f, 0.9f, 1f), 0.018f);
        }

        private static void Climate(LevelBlueprint bp)
        {
            bp.Zone("Beco", Mood.Alley, new Vector3(0f, 4f, 19.6f), new Vector3(20.4f, 10f, 14f), 4f);
            bp.Zone("Galpão 7", Mood.Warehouse, new Vector3(0f, 3.05f, 38.1f), new Vector3(20.4f, 6.1f, 19.4f), 1.6f, true);
            bp.Zone("Guarita", Mood.Office, new Vector3(9.5f, 1.3f, -7.4f), new Vector3(2.2f, 2.6f, 2.5f), 0.5f, true);

            bp.Vfx("Vapor do bueiro 1", AmbientKind.Steam, new Vector3(0.6f, 0.05f, 8f), new Vector3(1f, 1f, 1f));
            bp.Vfx("Vapor do bueiro 2", AmbientKind.Steam, new Vector3(-2.8f, 0.05f, 25.2f), new Vector3(1f, 1f, 1f));
            bp.Vfx("Poeira no facho do galpão", AmbientKind.Dust, new Vector3(0f, 2.6f, 37f), new Vector3(6f, 4f, 7f));
            bp.Vfx("Névoa rasteira do beco", AmbientKind.Mist, new Vector3(0f, 0.25f, 19f), new Vector3(16f, 0.2f, 15f));
        }
    }
}
