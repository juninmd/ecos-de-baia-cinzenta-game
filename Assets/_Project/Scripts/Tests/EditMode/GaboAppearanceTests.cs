using System;
using Ecos.Characters;
using NUnit.Framework;

namespace Ecos.Tests
{
    public class GaboAppearanceTests
    {
        [Test]
        public void Gabo_AlturaCanonicaEEscalaConsistente()
        {
            Assert.AreEqual(1.75f, GaboAppearanceSpec.CanonicalHeightMeters, 1e-4f);
            float scale = GaboAppearanceSpec.VisualHeightScale;
            Assert.Greater(scale, 0.94f);
            Assert.Less(scale, 0.97f);
            Assert.AreEqual(1.75f, GaboAppearanceSpec.BaseRigHeightMeters * scale, 1e-3f);
        }

        [Test]
        public void Gabo_SemFedora_MaosNuas_ColdreADireita_BotasParaFrente()
        {
            Assert.IsFalse(GaboAppearanceSpec.WearsFedora, "Gabo nunca usa chapéu/fedora no cânone");
            Assert.IsFalse(GaboAppearanceSpec.WearsGlovesByDefault, "Gabo anda de mãos nuas fora da perícia");
            Assert.IsTrue(GaboAppearanceSpec.HolsterOnRightHip, "Gabo é destro e saca a Glock da direita");
            Assert.Less(GaboAppearanceSpec.BootForwardOffsetWorldZ, 0f,
                "Em bind pose UAL1 os dedos ficam em -Z; a bota precisa apontar para frente (-Z)");
        }

        [Test]
        public void Gabo_PaletaCanonica_SobretudoBege_CamisaBranca_JeansEscuro_CabeloEscuro()
        {
            var coat = GaboAppearanceSpec.CoatBeige;
            Assert.Greater(coat.R, coat.G, "Sobretudo bege puxa para o cáqui quente");
            Assert.Greater(coat.G, coat.B, "Sobretudo bege não é cinza nem preto");
            Assert.Greater(coat.Luminance, 0.45f, "Sobretudo é bege, não preto");

            var shirt = GaboAppearanceSpec.ShirtWhite;
            Assert.Greater(shirt.Luminance, coat.Luminance, "Camisa social branca é mais clara que o sobretudo");

            var jeans = GaboAppearanceSpec.JeansIndigo;
            Assert.Greater(jeans.B, jeans.R, "Calça jeans é azul índigo");
            Assert.Less(jeans.Luminance, 0.30f, "Jeans escuro gasto");

            Assert.Less(GaboAppearanceSpec.HairBeardDark.Luminance, 0.20f, "Cabelo e barba são escuros");
            Assert.Less(GaboAppearanceSpec.EyeDarkBrown.Luminance, 0.12f, "Olhos castanhos profundos quase pretos");
            Assert.Less(GaboAppearanceSpec.UnderEyeCircle.Luminance, GaboAppearanceSpec.SkinWeathered.Luminance,
                "Olheiras são visivelmente mais escuras que a pele");
        }

        [Test]
        public void SobretudoAberto_DeixaFrenteAbertaECobreOmbrosEBarra()
        {
            GaboAppearanceSpec.CoatRingProfile(0f, out float hemRx, out float hemRy, out _, out float hemGap);
            GaboAppearanceSpec.CoatRingProfile(0.64f, out float waistRx, out _, out _, out _);
            GaboAppearanceSpec.CoatRingProfile(1f, out float shRx, out _, out _, out float chestGap);

            Assert.Greater(hemRx, waistRx, "A barra do sobretudo abre mais que a cintura");
            Assert.Greater(shRx, waistRx, "Os ombros são mais largos que a cintura");
            Assert.Greater(hemRy, 0.18f, "A saia do sobretudo envolve as pernas com folga");
            Assert.Greater(chestGap, 0.2f, "A frente fica aberta no peito para mostrar camisa e distintivo");
            Assert.Greater(hemGap, chestGap, "A abertura alarga ligeiramente em direção à barra");
        }

        [Test]
        public void SobretudoAberto_ArcoContornaCostasEDeixaFrenteEmMenosY()
        {
            const int steps = 22;
            GaboAppearanceSpec.CoatRingProfile(0.84f, out float rx, out float ry, out float cy, out float gap);

            float startAngle = GaboAppearanceSpec.OpenArcAngle(0, steps, gap);
            float midAngle = GaboAppearanceSpec.OpenArcAngle(steps / 2, steps, gap);
            float endAngle = GaboAppearanceSpec.OpenArcAngle(steps, steps, gap);

            GaboAppearanceSpec.CoatRingPoint(startAngle, rx, ry, cy, 0.84f, out float sx, out float sy, out float snx, out float sny);
            GaboAppearanceSpec.CoatRingPoint(midAngle, rx, ry, cy, 0.84f, out float mx, out float my, out float mnx, out float mny);
            GaboAppearanceSpec.CoatRingPoint(endAngle, rx, ry, cy, 0.84f, out float ex, out float ey, out _, out _);

            // Borda direita (+X) e borda esquerda (-X) na frente (-Y), costas no centro (+Y).
            Assert.Greater(sx, 0.05f, "Borda direita do sobretudo fica em +X");
            Assert.Less(ex, -0.05f, "Borda esquerda do sobretudo fica em -X");
            Assert.Less(sy, 0f, "Borda direita abre na frente (-Y)");
            Assert.Less(ey, 0f, "Borda esquerda abre na frente (-Y)");
            Assert.AreEqual(0f, mx, 1e-3f, "Centro do arco fica no meio das costas");
            Assert.Greater(my, 0.1f, "Costas ficam em +Y");

            // Normais são unitárias e apontam para fora.
            Assert.AreEqual(1f, MathF.Sqrt(snx * snx + sny * sny), 1e-4f);
            Assert.AreEqual(1f, MathF.Sqrt(mnx * mnx + mny * mny), 1e-4f);
            Assert.Greater(mnx * mx + mny * (my - cy), 0f, "Normal das costas aponta para fora");
        }
    }
}
