using UnityEngine;

namespace Ecos.Level
{
    /// <summary>
    /// Quarteirão modelo: o ponto de partida para os próximos capítulos. Rua de prédios, beco com caçamba e
    /// escada de incêndio, e uma sala coberta no fundo. Copie, troque peças e crie a cena pelo gerador.
    /// </summary>
    public static class NoirBlockBlueprint
    {
        public static LevelBlueprint Build()
        {
            var bp = new LevelBlueprint("Quarteirão noir (modelo)") { BaseMood = Mood.Street, Spawn = new Vector3(0f, 1f, -14f) };

            var asphalt = new Finish { Name = "Asphalt013", Texture = "Asphalt013", Tiling = new Vector2Tiling(2f, 2f), Color = new Color(0.1f, 0.1f, 0.12f), Smoothness = 0.8f, Wet = true };
            var sidewalk = new Finish { Name = "Concrete022", Texture = "Concrete022", Tiling = new Vector2Tiling(1f, 2f), Color = new Color(0.32f, 0.32f, 0.34f) };
            var brick = NoirKit.SootWall;
            var plaster = new Finish { Name = "Concrete015", Texture = "Concrete015", Tiling = new Vector2Tiling(2f, 1f), Color = new Color(0.26f, 0.25f, 0.22f) };
            var puddle = new Finish { Name = "Poça d'água", Color = new Color(0.05f, 0.06f, 0.075f), Smoothness = 0.95f };

            // Chão: rua (sul → norte) e beco à frente.
            NoirKit.Ground(bp, "Rua (asfalto molhado)", new Vector3(0f, 0f, 4f), 24f, 48f, 8f, asphalt);
            for (int i = 0; i < 4; i++)
            {
                bp.Block("Calçada Leste", new Vector3(7f, 0.06f, -17f + i * 7f), new Vector3(3f, 0.12f, 7f), sidewalk);
                bp.Block("Calçada Oeste", new Vector3(-7f, 0.06f, -17f + i * 7f), new Vector3(3f, 0.12f, 7f), sidewalk);
            }
            bp.Puddle(new Vector3(-2.2f, 0.015f, -8f), 4.6f, 2.8f, puddle);
            bp.Puddle(new Vector3(1.4f, 0.015f, 3f), 3.4f, 2.2f, puddle);
            bp.Puddle(new Vector3(-0.8f, 0.015f, 13f), 3f, 4f, puddle);

            // Prédios da rua: volume sólido atrás, fachada na frente.
            for (int i = 0; i < 2; i++)
            {
                float z = -13.5f + i * 15f;
                bp.Block("Prédio Oeste (parede)", new Vector3(-12.2f, 6f, z), new Vector3(6.6f, 12f, 15f), brick);
                bp.Block("Prédio Leste (parede)", new Vector3(12.2f, 6f, z), new Vector3(6.6f, 12f, 15f), brick);
                NoirKit.Apartments3m(bp, new Vector3(-8.6f, 0.12f, z), 90f, 5, 4, 10 + i, 1 + i * 2);
                NoirKit.Apartments3m(bp, new Vector3(8.6f, 0.12f, z), -90f, 5, 4, 20 + i, 3 - i * 2);
            }
            bp.Block("Fundo da rua (parede)", new Vector3(0f, 6f, -21.6f), new Vector3(18f, 12f, 1f), brick);
            NoirKit.BrickFacade(bp, new Vector3(0f, 0f, -20.8f), 0f, 6, 4, 31);
            NoirKit.WaterTank(bp, new Vector3(-11f, 12f, 2f), 12f);

            // Beco: afunila de 17 m para 7 m.
            bp.Block("Prédio do beco Oeste (parede)", new Vector3(-8.2f, 6f, 15f), new Vector3(9.4f, 12f, 12f), brick);
            bp.Block("Prédio do beco Leste (parede)", new Vector3(8.2f, 6f, 15f), new Vector3(9.4f, 12f, 12f), brick);
            NoirKit.BrickFacade(bp, new Vector3(-6f, 0f, 8.7f), 180f, 2, 4, 41, 0.25f);
            NoirKit.BrickFacade(bp, new Vector3(6f, 0f, 8.7f), 180f, 2, 4, 42, 0.25f);
            NoirKit.BrickWall(bp, new Vector3(-3.45f, 0f, 15f), 90f, 4, 4);
            NoirKit.BrickWall(bp, new Vector3(3.45f, 0f, 15f), -90f, 4, 4);
            NoirKit.FireEscape(bp, new Vector3(-3.4f, 0f, 15.5f), 90f, 3.6f, 2);
            NoirKit.PipeRun(bp, new Vector3(3.4f, 0f, 11.5f), -90f, 0.2f, 6f);
            NoirKit.Dumpster(bp, new Vector3(3.4f, 0f, 14.6f), -90f);
            NoirKit.WallLamp(bp, "Arandela do beco", new Vector3(-3.4f, 0f, 11f), 90f, 3f, NoirKit.Tungsten);
            NoirKit.OverheadCable(bp, new Vector3(-3.5f, 7f, 12f), new Vector3(3.5f, 6.6f, 13.5f), 0.4f);
            NoirKit.OverheadCable(bp, new Vector3(-8.5f, 8f, -6f), new Vector3(8.5f, 7.6f, -3f), 0.9f);

            // Sala coberta no fim do beco.
            bp.Block("Fachada da sala E (parede)", new Vector3(-4.6f, 2f, 21f), new Vector3(6.4f, 4f, 0.4f), brick);
            bp.Block("Fachada da sala D (parede)", new Vector3(4.6f, 2f, 21f), new Vector3(6.4f, 4f, 0.4f), brick);
            bp.Block("Verga da sala (parede)", new Vector3(0f, 3.35f, 21f), new Vector3(2.8f, 1.3f, 0.4f), brick);
            bp.Block("Parede da sala E", new Vector3(-7.7f, 2f, 27f), new Vector3(0.4f, 4f, 12f), plaster);
            bp.Block("Parede da sala D", new Vector3(7.7f, 2f, 27f), new Vector3(0.4f, 4f, 12f), plaster);
            bp.Block("Parede do fundo da sala", new Vector3(0f, 2f, 33f), new Vector3(15.8f, 4f, 0.4f), plaster);
            bp.Block("Teto da sala (concreto)", new Vector3(0f, 4.1f, 27f), new Vector3(15.8f, 0.2f, 12.4f), plaster);
            NoirKit.Ground(bp, "Chão da sala (concreto)", new Vector3(0f, 0.01f, 27f), 15f, 12f, 6f,
                new Finish { Name = "Concrete022", Texture = "Concrete022", Tiling = new Vector2Tiling(2f, 2f), Color = new Color(0.25f, 0.25f, 0.26f) });
            bp.Model("metal_office_desk", new Vector3(4.6f, 0f, 29.5f), -90f);
            bp.Model("plastic_monobloc_chair_01", new Vector3(5.8f, 0f, 29.4f), -90f);
            bp.Model("drawer_cabinet", new Vector3(7.2f, 0f, 27f), -90f);
            bp.Model("desk_lamp_arm_01", new Vector3(4.7f, 0.88f, 30f), -90f, false);
            NoirKit.CrateStack(bp, new Vector3(-4.4f, 0f, 25f), 20f);
            NoirKit.CrateStack(bp, new Vector3(-5.6f, 0f, 30f), -15f);
            bp.Model("hanging_industrial_lamp", new Vector3(0f, 4f, 27f), 0f, false);

            // Luz.
            NoirKit.StreetLamp(bp, "Poste 1", new Vector3(-5.2f, 0f, -11f), 90f);
            NoirKit.StreetLamp(bp, "Poste 2", new Vector3(5.2f, 0f, -1f), -90f, true);
            bp.Point("Neon do bar", new Vector3(7.6f, 3.4f, -12f), new Color(1f, 0.16f, 0.3f), 12f, 10f, true);
            bp.Sign("Letreiro do bar", "BAR DO PORTO", new Vector3(8.2f, 3.3f, -12f), 90f, new Color(1f, 0.3f, 0.35f), 0.05f);
            bp.Cone("Contraluz do beco", new Vector3(0f, 7f, 19.5f), 45f, 180f, NoirKit.Moonlight, 150f, 20f, 60f);
            bp.Cone("Lâmpada da sala", new Vector3(0f, 2.8f, 27f), 90f, 0f, NoirKit.Tungsten, 45f, 9f, 130f);
            bp.Point("Luz da mesa", new Vector3(4.4f, 1.5f, 29.8f), NoirKit.Tungsten, 2.4f, 4f);

            // Clima.
            bp.Zone("Beco", Mood.Alley, new Vector3(0f, 6f, 14.8f), new Vector3(7f, 12f, 12f), 3f);
            bp.Zone("Sala", Mood.Office, new Vector3(0f, 2f, 27f), new Vector3(15f, 4f, 11.6f), 1.2f, true);
            bp.Vfx("Vapor do bueiro", AmbientKind.Steam, new Vector3(1.2f, 0.05f, -5f), new Vector3(1f, 1f, 1f));
            bp.Model("water_manhole_cover", new Vector3(1.2f, 0.01f, -5f), 0f, false);
            bp.Vfx("Névoa rasteira do beco", AmbientKind.Mist, new Vector3(0f, 0.25f, 14f), new Vector3(6f, 0.2f, 11f));
            bp.Vfx("Poeira da sala", AmbientKind.Dust, new Vector3(0f, 1.8f, 27f), new Vector3(5f, 3f, 5f));

            bp.Path.Add(new Vector3(0f, 0f, -14f));
            bp.Path.Add(new Vector3(0f, 0f, 8f));
            bp.Path.Add(new Vector3(0f, 0f, 21f));
            bp.Path.Add(new Vector3(0f, 0f, 30f));
            return bp;
        }
    }
}
