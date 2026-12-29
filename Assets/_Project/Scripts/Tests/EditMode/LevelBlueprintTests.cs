using System.Collections.Generic;
using System.Linq;
using Ecos.Effects;
using Ecos.Level;
using NUnit.Framework;
using UnityEngine;

namespace Ecos.Tests
{
    /// <summary>As plantas dos níveis cumprem as regras, e as regras pegam os erros que já aconteceram.</summary>
    public class LevelBlueprintTests
    {
        private static IEnumerable<TestCaseData> Levels()
        {
            yield return new TestCaseData(Cap01Blueprint.Build()).SetArgDisplayNames("Cap01");
            yield return new TestCaseData(NoirBlockBlueprint.Build()).SetArgDisplayNames("Quarteirao");
        }

        [TestCaseSource(nameof(Levels))]
        public void Planta_SemErros(LevelBlueprint bp)
        {
            CollectionAssert.IsEmpty(BlueprintRules.Check(bp));
            Assert.IsTrue(bp.Zones.Any(z => z.Roofed), "toda planta modelo tem um lugar coberto");
        }

        [TestCaseSource(nameof(Levels))]
        public void SoPocaContaComoAgua(LevelBlueprint bp)
        {
            // O jogo acha as poças pelo nome: "caixa d'água" no telhado viraria poça e soltaria respingo.
            foreach (var p in bp.Pieces.Where(p => p.Kind != PieceKind.Puddle))
                Assert.AreNotEqual(SurfaceKind.Water, SurfaceMath.Classify(p.Name), p.Name);
        }

        [Test]
        public void Cap01_MantemOsNomesQueOGeradorProcura()
        {
            var lights = Cap01Blueprint.Build().Lights.Select(l => l.Name).ToList();
            CollectionAssert.Contains(lights, "Neon do penhor"); // a caixa de força apaga este neon
        }

        [Test]
        public void MesmaPlanta_SaiIgualTodaVez()
        {
            var a = Cap01Blueprint.Build();
            var b = Cap01Blueprint.Build();
            Assert.AreEqual(a.Pieces.Count, b.Pieces.Count);
            for (int i = 0; i < a.Pieces.Count; i++)
            {
                Assert.AreEqual(a.Pieces[i].Name, b.Pieces[i].Name);
                Assert.AreEqual(a.Pieces[i].Position.x, b.Pieces[i].Position.x);
            }
        }

        private static LevelBlueprint Corridor()
        {
            var bp = new LevelBlueprint("teste") { Spawn = new Vector3(0f, 1f, 0f) };
            bp.Path.Add(new Vector3(0f, 0f, 0f));
            bp.Path.Add(new Vector3(0f, 0f, 10f));
            bp.Point("Poste", new Vector3(0f, 4f, 5f), new Color(1f, 1f, 1f), 5f, 12f);
            return bp;
        }

        private static readonly Finish Wall = new() { Name = "Parede" };

        [Test]
        public void Corredor_Livre() => CollectionAssert.IsEmpty(BlueprintRules.Check(Corridor()));

        [Test]
        public void Acusa_KitModularInteiro()
        {
            var bp = Corridor();
            bp.Model("modular_pipes", new Vector3(5f, 0f, 5f), 0f);
            StringAssert.Contains("kit modular inteiro", BlueprintRules.Check(bp).Single());
        }

        [Test]
        public void Acusa_ModeloForaDeEscala()
        {
            var bp = Corridor();
            bp.Model("steel_frame_shelves_01", new Vector3(30f, 0f, 5f), 0f); // o arquivo tem 21 m
            StringAssert.Contains("fora de escala", BlueprintRules.Check(bp).Single());
        }

        [Test]
        public void Acusa_ModeloEnterrado()
        {
            var bp = Corridor();
            bp.Model("Barrel_01", new Vector3(5f, -0.4f, 5f), 0f);
            StringAssert.Contains("enterrado", BlueprintRules.Check(bp).Single());
        }

        [Test]
        public void Acusa_CaminhoBloqueado_MasNaoPorVerga()
        {
            var bp = Corridor();
            bp.Block("Verga", new Vector3(0f, 3f, 5f), new Vector3(4f, 1f, 0.4f), Wall);
            CollectionAssert.IsEmpty(BlueprintRules.Check(bp));
            bp.Block("Muro", new Vector3(0f, 1f, 5f), new Vector3(4f, 2f, 0.4f), Wall);
            StringAssert.Contains("Muro bloqueia", BlueprintRules.Check(bp).Single());
        }

        [Test]
        public void Bloqueio_RespeitaOGiroDaPeca()
        {
            var bp = Corridor();
            var wall = bp.Block("Muro", new Vector3(2f, 1f, 5f), new Vector3(6f, 2f, 0.2f), Wall);
            Assert.IsTrue(BlueprintRules.Blocks(wall, new Vector3(0f, 0f, 5f)));
            wall.Yaw = 90f; // agora corre junto do caminho
            Assert.IsFalse(BlueprintRules.Blocks(wall, new Vector3(0f, 0f, 5f)));
        }

        [Test]
        public void Acusa_TrechoNoBreu()
        {
            var bp = Corridor();
            bp.Path.Add(new Vector3(0f, 0f, 40f));
            StringAssert.Contains("sem luz", BlueprintRules.Check(bp).Single());
        }

        [Test]
        public void Giro_NoventaGrausLevaNorteParaLeste()
        {
            var p = Turn.Apply(new Vector3(1f, 0f, 1f), 90f, 0f, 0f, 2f);
            Assert.AreEqual(3f, p.x, 1e-4f);
            Assert.AreEqual(1f, p.z, 1e-4f);
        }
    }
}
