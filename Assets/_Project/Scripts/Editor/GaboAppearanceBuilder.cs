using System.Collections.Generic;
using System.IO;
using System.Linq;
using Ecos.Characters;
using UnityEditor;
using UnityEngine;

namespace Ecos.Editor
{
    /// <summary>
    /// Monta a aparência canônica de Gabriel "Gabo" Moretti sobre o rig Quaternius UAL1,
    /// fiel à ficha oficial e retratos de <c>juninmd/ecos-de-baia-cinzenta</c>:
    /// - Sem fedora: cabelo escuro desgrenhado e oleoso com fios grisalhos (malha procedural orgânica).
    /// - Barba cheia mal aparada + bigode + costeletas grisalhas (malha procedural orgânica).
    /// - Rosto cansado: olheiras severas, olhos castanhos profundos, sobrancelhas densas e cicatriz
    ///   vertical acima da sobrancelha esquerda.
    /// - Sobretudo bege manchado de fuligem, aberto na frente, com lapelas dobradas, gola de tempestade,
    ///   dragonas nos ombros, botões escuros, faixa traseira na cintura e fivelas nos punhos.
    /// - Camisa social branca amarrotada e desabotoada no colarinho, com o brilho discreto do Colar de Sol.
    /// - Distintivo policial DPBC em couro marrom pendurado no peito por corrente prateada.
    /// - Calça jeans azul-índigo gasta, botas escuras voltadas para frente, mãos nuas e coldre à direita.
    /// - Altura proporcional canônica de 1,75 m (<see cref="GaboAppearanceSpec.VisualHeightScale"/>).
    /// </summary>
    public static class GaboAppearanceBuilder
    {
        private const string MatDir = "Assets/_Project/Materials/Characters";
        private const string TexDir = "Assets/_Project/Art/Textures/Characters";
        private const string MeshDir = "Assets/_Project/Art/Generated";

        /// <summary>Marcador gravado como filho vazio do prefab para regenerar automaticamente prefabs antigos.</summary>
        public const string MarkerName = "Gabo_Canonico_v2";

        public static void ApplyCanonicalLook(GameObject root)
        {
            Directory.CreateDirectory(MatDir);

            // Texturas PBR procedurais geradas para o Gabo (Art/Textures/Characters).
            var coatTex = LoadTex("Gabo_Coat_Color");
            var coatNormal = LoadTex("Gabo_Coat_NormalGL");
            var shirtTex = LoadTex("Gabo_Shirt_Color");
            var jeansTex = LoadTex("Gabo_Jeans_Color");
            var jeansNormal = LoadTex("Gabo_Jeans_NormalGL");
            var hairTex = LoadTex("Gabo_HairBeard_Color");
            var skinTex = LoadTex("Gabo_Skin_Color");
            var badgeTex = LoadTex("Gabo_Badge_Color");

            // Materiais canônicos
            var skinMat = Mat("Gabo_Pele", Col(GaboAppearanceSpec.SkinWeathered), 0.16f, 0f, skinTex);
            var coatMat = Mat("Gabo_Sobretudo", Color.white, 0.18f, 0f, coatTex, coatNormal, coatTex == null ? Col(GaboAppearanceSpec.CoatBeige) : Color.white);
            var lapelMat = Mat("Gabo_Lapela", coatTex != null ? new Color(0.95f, 0.94f, 0.92f) : Col(GaboAppearanceSpec.CoatLapel), 0.16f, 0f, coatTex, coatNormal);
            var liningMat = Mat("Gabo_Forro", Col(GaboAppearanceSpec.CoatLining), 0.12f);
            var buttonMat = Mat("Gabo_Botao", Col(GaboAppearanceSpec.CoatButton), 0.35f);
            var shirtMat = Mat("Gabo_Camisa", Color.white, 0.08f, 0f, shirtTex, null, shirtTex == null ? Col(GaboAppearanceSpec.ShirtWhite) : Color.white);
            var jeansMat = Mat("Gabo_Jeans", Color.white, 0.12f, 0f, jeansTex, jeansNormal, jeansTex == null ? Col(GaboAppearanceSpec.JeansIndigo) : Color.white);
            var hairMat = Mat("Gabo_CabeloBarba", Color.white, 0.26f, 0f, hairTex, null, hairTex == null ? Col(GaboAppearanceSpec.HairBeardDark) : Color.white);
            var beardMat = Mat("Gabo_Barba", Color.white, 0.14f, 0f, hairTex, null, hairTex == null ? Col(GaboAppearanceSpec.HairBeardDark) : Color.white);
            var circleMat = Mat("Gabo_Olheira", Col(GaboAppearanceSpec.UnderEyeCircle), 0.12f);
            var eyeMat = Mat("Gabo_Olho", Col(GaboAppearanceSpec.EyeDarkBrown), 0.72f);
            var scleraMat = Mat("Gabo_Esclera", new Color(0.82f, 0.80f, 0.76f), 0.45f);
            var scarMat = Mat("Gabo_Cicatriz", Col(GaboAppearanceSpec.BrowScar), 0.22f);
            var leatherMat = Mat("Coldre_Couro", Col(GaboAppearanceSpec.LeatherBrown), 0.28f);
            var badgeMat = Mat("Gabo_Distintivo", Color.white, 0.48f, 0.42f, badgeTex, null, badgeTex == null ? Col(GaboAppearanceSpec.BadgeGold) : Color.white);
            var chainMat = Mat("Gabo_Corrente", Col(GaboAppearanceSpec.ChainSilver), 0.65f, 0.85f);
            var sunGoldMat = Mat("Gabo_ColarDeSol", Col(GaboAppearanceSpec.BadgeGold), 0.6f, 0.75f);
            var bootMat = Mat("Bota", Col(GaboAppearanceSpec.BootDark), 0.26f);

            // Base do manequim com pele natural cansada (mãos nuas, rosto e pescoço visíveis).
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterials = Enumerable.Repeat(skinMat, r.sharedMaterials.Length).ToArray();

            // 1. Calça jeans índigo gasta + botas escuras voltadas para frente (-Z em bind pose).
            BuildJeansAndBoots(root, jeansMat, bootMat);

            // 2. Camisa social branca amarrotada sob o sobretudo + colarinho aberto + Colar de Sol.
            SkinnedCoat.BuildOpenCollarShirt(root, shirtMat);
            BuildShirtCollarAndNecklace(root, shirtMat, sunGoldMat);

            // 3. Sobretudo bege manchado de fuligem, aberto na frente, com forro escuro e detalhes de corte.
            SkinnedCoat.BuildOpenTrench(root, coatMat, liningMat);
            BuildTrenchDetails(root, coatMat, lapelMat, buttonMat, leatherMat, shirtMat);

            // 4. Distintivo policial DPBC em corrente prateada sobre a camisa aberta.
            BuildDetectiveBadge(root, badgeMat, leatherMat, chainMat);

            // 5. Coldre de couro da Glock no quadril direito (-X em bind pose).
            BuildRightHipHolster(root, leatherMat);

            // 6. Rosto canônico, cabelo escuro desgrenhado e barba cheia com fios grisalhos (SEM fedora).
            BuildHeadFaceHairBeard(root, hairMat, beardMat, skinMat, circleMat, eyeMat, scleraMat, scarMat);

            // 7. Marcador de versão e altura canônica de 1,75 m.
            var marker = new GameObject(MarkerName);
            marker.transform.SetParent(root.transform, false);
            root.transform.localScale = Vector3.one * GaboAppearanceSpec.VisualHeightScale;
        }

        // ---------- Calça jeans e botas ----------

        private static void BuildJeansAndBoots(GameObject root, Material jeansMat, Material bootMat)
        {
            // Quadril coberto pela calça jeans (evita fresta de pele sob o sobretudo aberto).
            var pelvis = Bone(root, "pelvis");
            if (pelvis != null)
            {
                WorldPart(pelvis, PrimitiveType.Cylinder, "Jeans - quadril",
                    new Vector3(0f, -0.01f, -0.02f), new Vector3(0.34f, 0.11f, 0.24f), jeansMat);
            }

            // Coxas e canelas afuniladas com folga sobre o UAL1 (sem pele vazando nos joelhos/panturrilhas).
            Limb(root, "thigh_l", "calf_l", 0.106f, jeansMat, "Jeans L");
            Limb(root, "thigh_r", "calf_r", 0.106f, jeansMat, "Jeans R");
            Limb(root, "calf_l", "foot_l", 0.095f, jeansMat, "Jeans L2");
            Limb(root, "calf_r", "foot_r", 0.095f, jeansMat, "Jeans R2");

            // Botas escuras voltadas para frente (corrige orientação antiga que apontava para o calcanhar).
            BuildForwardBoot(root, "foot_l", "Bota L", bootMat);
            BuildForwardBoot(root, "foot_r", "Bota R", bootMat);
        }

        /// <summary>Bota voltada para frente (-Z em bind pose, onde ficam ball_l/ball_r).</summary>
        public static void BuildForwardBoot(GameObject root, string boneName, string name, Material mat)
        {
            var foot = Bone(root, boneName);
            if (foot == null) return;
            // Cano no tornozelo + biqueira apontando para -Z (frente real do rig UAL1).
            WorldPart(foot, PrimitiveType.Cylinder, name + " (cano)",
                new Vector3(0f, 0.02f, 0.0f), new Vector3(0.115f, 0.075f, 0.115f), mat);
            WorldPart(foot, PrimitiveType.Cube, name,
                new Vector3(0f, -0.048f, GaboAppearanceSpec.BootForwardOffsetWorldZ),
                new Vector3(0.115f, 0.095f, 0.255f), mat);
        }

        // ---------- Camisa, colarinho e Colar de Sol ----------

        private static void BuildShirtCollarAndNecklace(GameObject root, Material shirtMat, Material goldMat)
        {
            var neck = Bone(root, "neck_01");
            var chest = Bone(root, "spine_03");
            if (neck != null)
            {
                // Duas abas do colarinho branco desabotoado nas laterais do pescoço (frente em +Z local do osso).
                LocalPart(neck, PrimitiveType.Cube, "Colarinho L",
                    new Vector3(-0.068f, 0.015f, 0.042f), Quaternion.Euler(14f, -28f, -18f),
                    new Vector3(0.055f, 0.065f, 0.012f), shirtMat);
                LocalPart(neck, PrimitiveType.Cube, "Colarinho R",
                    new Vector3(0.068f, 0.015f, 0.042f), Quaternion.Euler(14f, 28f, 18f),
                    new Vector3(0.055f, 0.065f, 0.012f), shirtMat);
                // Parte de trás do colarinho branco.
                LocalPart(neck, PrimitiveType.Cylinder, "Colarinho nuca",
                    new Vector3(0f, 0.018f, -0.022f), Quaternion.identity,
                    new Vector3(0.135f, 0.032f, 0.11f), shirtMat);
            }
            if (chest != null)
            {
                // Brilho discreto do Colar de Sol de Helena no decote da camisa.
                LocalPart(chest, PrimitiveType.Cylinder, "Colar de Sol",
                    new Vector3(0.0f, 0.095f, 0.118f), Quaternion.Euler(84f, 0f, 0f),
                    new Vector3(0.022f, 0.003f, 0.022f), goldMat);
            }
        }

        // ---------- Detalhes do sobretudo bege (lapelas, gola, dragonas, mangas, botões, faixa) ----------

        private static void BuildTrenchDetails(GameObject root, Material coatMat, Material lapelMat,
            Material buttonMat, Material leatherMat, Material shirtMat)
        {
            var chest = Bone(root, "spine_03");
            var spine2 = Bone(root, "spine_02");
            var spine1 = Bone(root, "spine_01");
            var neck = Bone(root, "neck_01");
            var clavL = Bone(root, "clavicle_l");
            var clavR = Bone(root, "clavicle_r");

            // Mangas do sobretudo + ombreiras contínuas + punhos com fivela + punho da camisa branca aparecendo.
            Limb(root, "upperarm_l", "lowerarm_l", 0.086f, coatMat, "Manga L");
            Limb(root, "upperarm_r", "lowerarm_r", 0.086f, coatMat, "Manga R");
            Limb(root, "lowerarm_l", "hand_l", 0.068f, coatMat, "Manga L2");
            Limb(root, "lowerarm_r", "hand_r", 0.068f, coatMat, "Manga R2");

            // Cobertura arredondada nos ombros (elimina fresta entre sobretudo e manga).
            var armL = Bone(root, "upperarm_l");
            var armR = Bone(root, "upperarm_r");
            if (armL != null) WorldPart(armL, PrimitiveType.Sphere, "Ombro L", new Vector3(-0.02f, 0.01f, -0.01f), new Vector3(0.19f, 0.18f, 0.19f), coatMat);
            if (armR != null) WorldPart(armR, PrimitiveType.Sphere, "Ombro R", new Vector3(0.02f, 0.01f, -0.01f), new Vector3(0.19f, 0.18f, 0.19f), coatMat);

            // Punhos com presilha e fivela + punho branco da camisa social aparecendo por baixo (como em gabo-arma.jpeg).
            AddWristCuff(root, "lowerarm_l", "hand_l", coatMat, leatherMat, shirtMat, "L");
            AddWristCuff(root, "lowerarm_r", "hand_r", coatMat, leatherMat, shirtMat, "R");

            // Dragonas (epaulettes) nos ombros com botão escuro.
            if (clavL != null)
            {
                WorldPart(clavL, PrimitiveType.Cube, "Dragona L",
                    new Vector3(0.11f, 0.055f, 0.05f), new Vector3(0.13f, 0.016f, 0.052f), lapelMat);
                WorldPart(clavL, PrimitiveType.Sphere, "Botão dragona L",
                    new Vector3(0.06f, 0.066f, 0.05f), new Vector3(0.016f, 0.010f, 0.016f), buttonMat);
            }
            if (clavR != null)
            {
                WorldPart(clavR, PrimitiveType.Cube, "Dragona R",
                    new Vector3(-0.11f, 0.055f, 0.05f), new Vector3(0.13f, 0.016f, 0.052f), lapelMat);
                WorldPart(clavR, PrimitiveType.Sphere, "Botão dragona R",
                    new Vector3(-0.06f, 0.066f, 0.05f), new Vector3(0.016f, 0.010f, 0.016f), buttonMat);
            }

            // Gola de tempestade do sobretudo (aberta na frente, alta atrás do pescoço).
            if (neck != null)
            {
                LocalPart(neck, PrimitiveType.Cube, "Gola sobretudo trás",
                    new Vector3(0f, 0.022f, -0.075f), Quaternion.Euler(-12f, 0f, 0f),
                    new Vector3(0.20f, 0.088f, 0.026f), lapelMat);
                LocalPart(neck, PrimitiveType.Cube, "Gola sobretudo L",
                    new Vector3(-0.105f, 0.015f, -0.010f), Quaternion.Euler(8f, -72f, -10f),
                    new Vector3(0.13f, 0.082f, 0.024f), lapelMat);
                LocalPart(neck, PrimitiveType.Cube, "Gola sobretudo R",
                    new Vector3(0.105f, 0.015f, -0.010f), Quaternion.Euler(8f, 72f, 10f),
                    new Vector3(0.13f, 0.082f, 0.024f), lapelMat);
            }

            // Lapelas largas dobradas (em V aberto no peito, característica central do trench coat).
            if (chest != null)
            {
                // Em spine_03 local: +Z é frente, +X é direita, -X é esquerda, +Y é cima.
                LocalPart(chest, PrimitiveType.Cube, "Lapela R",
                    new Vector3(0.122f, 0.035f, 0.162f), Quaternion.Euler(6f, 22f, 16f),
                    new Vector3(0.090f, 0.21f, 0.022f), lapelMat);
                LocalPart(chest, PrimitiveType.Cube, "Lapela L",
                    new Vector3(-0.122f, 0.035f, 0.162f), Quaternion.Euler(6f, -22f, -16f),
                    new Vector3(0.090f, 0.21f, 0.022f), lapelMat);
                // Aba corta-vento (gun flap) no peito direito.
                LocalPart(chest, PrimitiveType.Cube, "Aba peito R",
                    new Vector3(0.140f, 0.055f, 0.148f), Quaternion.Euler(4f, 18f, 0f),
                    new Vector3(0.108f, 0.11f, 0.016f), lapelMat);
                // Pala traseira (storm flap) + pala alta dos ombros nas costas — icônicas em 3ª pessoa.
                LocalPart(chest, PrimitiveType.Cube, "Pala costas",
                    new Vector3(0f, 0.055f, -0.186f), Quaternion.Euler(-4f, 0f, 0f),
                    new Vector3(0.36f, 0.22f, 0.028f), lapelMat);
                LocalPart(chest, PrimitiveType.Cylinder, "Pala ombros",
                    new Vector3(0f, 0.145f, -0.085f), Quaternion.Euler(0f, 0f, 90f),
                    new Vector3(0.15f, 0.21f, 0.13f), coatMat);

                // Botões escuros duplos no peito.
                AddButton(chest, "Botão peito R1", new Vector3(0.120f, -0.035f, 0.172f), buttonMat);
                AddButton(chest, "Botão peito L1", new Vector3(-0.120f, -0.035f, 0.172f), buttonMat);
            }

            if (spine2 != null)
            {
                AddButton(spine2, "Botão cintura R2", new Vector3(0.130f, 0.01f, 0.166f), buttonMat);
                AddButton(spine2, "Botão cintura L2", new Vector3(-0.130f, 0.01f, 0.166f), buttonMat);
            }

            if (spine1 != null)
            {
                AddButton(spine1, "Botão baixo R3", new Vector3(0.136f, -0.02f, 0.164f), buttonMat);
                AddButton(spine1, "Botão baixo L3", new Vector3(-0.136f, -0.02f, 0.164f), buttonMat);
                // Faixa/cinto traseiro do sobretudo amarrado nas costas (visível na câmera sobre o ombro).
                LocalPart(spine1, PrimitiveType.Cube, "Faixa costas",
                    new Vector3(0f, 0.01f, -0.182f), Quaternion.identity,
                    new Vector3(0.33f, 0.046f, 0.024f), lapelMat);
                LocalPart(spine1, PrimitiveType.Cube, "Fivela faixa",
                    new Vector3(0f, 0.01f, -0.194f), Quaternion.identity,
                    new Vector3(0.055f, 0.052f, 0.014f), leatherMat);
            }
        }

        private static void AddWristCuff(GameObject root, string lowerName, string handName,
            Material coatMat, Material leatherMat, Material shirtMat, string side)
        {
            var lower = Bone(root, lowerName);
            var hand = Bone(root, handName);
            if (lower == null || hand == null) return;
            Vector3 dir = hand.position - lower.position;
            float len = dir.magnitude;
            if (len < 0.05f) return;
            Vector3 u = dir / len;
            Quaternion rot = Quaternion.FromToRotation(Vector3.up, u);

            // Tira do punho do sobretudo (5 cm antes do pulso).
            var strap = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            strap.name = $"Presilha punho {side}";
            Object.DestroyImmediate(strap.GetComponent<Collider>());
            strap.transform.SetParent(lower, true);
            strap.transform.position = hand.position - u * 0.055f;
            strap.transform.rotation = rot;
            strap.transform.localScale = new Vector3(0.145f, 0.016f, 0.145f);
            strap.GetComponent<Renderer>().sharedMaterial = leatherMat;

            // Punho branco da camisa social aparecendo 2 cm na ponta da manga.
            var cuff = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cuff.name = $"Punho camisa {side}";
            Object.DestroyImmediate(cuff.GetComponent<Collider>());
            cuff.transform.SetParent(lower, true);
            cuff.transform.position = hand.position - u * 0.015f;
            cuff.transform.rotation = rot;
            cuff.transform.localScale = new Vector3(0.118f, 0.024f, 0.118f);
            cuff.GetComponent<Renderer>().sharedMaterial = shirtMat;
        }

        private static void AddButton(Transform parent, string name, Vector3 localPos, Material mat) =>
            LocalPart(parent, PrimitiveType.Cylinder, name, localPos, Quaternion.Euler(90f, 0f, 0f),
                new Vector3(0.022f, 0.005f, 0.022f), mat);

        // ---------- Distintivo DPBC na corrente ----------

        private static void BuildDetectiveBadge(GameObject root, Material badgeMat, Material leatherMat, Material chainMat)
        {
            var chest = Bone(root, "spine_03");
            if (chest == null) return;

            // Corrente prateada em V descendo do pescoço até o distintivo no peito (+Z local de spine_03).
            LocalPart(chest, PrimitiveType.Cylinder, "Corrente L",
                new Vector3(-0.032f, 0.055f, 0.148f), Quaternion.Euler(6f, 0f, 16f),
                new Vector3(0.004f, 0.095f, 0.004f), chainMat);
            LocalPart(chest, PrimitiveType.Cylinder, "Corrente R",
                new Vector3(0.032f, 0.055f, 0.148f), Quaternion.Euler(6f, 0f, -16f),
                new Vector3(0.004f, 0.095f, 0.004f), chainMat);

            // Base de couro marrom do distintivo + escudo frontal texturizado (DPBC).
            LocalPart(chest, PrimitiveType.Cube, "Distintivo - couro",
                new Vector3(0f, -0.048f, 0.158f), Quaternion.Euler(4f, 0f, 0f),
                new Vector3(0.068f, 0.084f, 0.010f), leatherMat);
            LocalPart(chest, PrimitiveType.Quad, "Distintivo - escudo",
                new Vector3(0f, -0.048f, 0.164f), Quaternion.Euler(4f, 180f, 0f),
                new Vector3(0.062f, 0.076f, 1f), badgeMat);
        }

        // ---------- Coldre à direita ----------

        private static void BuildRightHipHolster(GameObject root, Material leatherMat)
        {
            var pelvis = Bone(root, "pelvis");
            if (pelvis == null) return;
            // Quadril direito fica em -X no bind pose (mão direita em -0,739).
            float sideX = GaboAppearanceSpec.HolsterOnRightHip ? -0.185f : 0.185f;
            WorldPart(pelvis, PrimitiveType.Cube, "Coldre",
                new Vector3(sideX, -0.02f, -0.015f), new Vector3(0.065f, 0.15f, 0.075f), leatherMat);
            WorldPart(pelvis, PrimitiveType.Cube, "Cinto coldre",
                new Vector3(sideX * 0.96f, 0.045f, -0.015f), new Vector3(0.025f, 0.04f, 0.09f), leatherMat);
        }

        // ---------- Cabeça, rosto cansado, cabelo desgrenhado e barba grisalha ----------

        private static void BuildHeadFaceHairBeard(GameObject root, Material hairMat, Material beardMat,
            Material skinMat, Material circleMat, Material eyeMat, Material scleraMat, Material scarMat)
        {
            var head = Bone(root, "Head");
            if (head == null)
            {
                Debug.LogWarning("[Ecos] Osso Head não encontrado; detalhes do rosto do Gabo ignorados.");
                return;
            }

            // Em Head local: +Y = cima (0,02 queixo .. 0,26 topo), +Z = frente do rosto (+0,105),
            // +X = direita do personagem, -X = esquerda do personagem.

            // 1. Cabelo escuro desgrenhado e oleoso (malha procedural orgânica + mechas soltas).
            var hairMesh = BuildSculptedHairMesh();
            AttachMesh(head, "Cabelo - Gabo", hairMesh, hairMat, Vector3.zero, Quaternion.identity);

            // Mechas soltas penteadas para trás nas têmporas e nuca (sem pontas erguidas na testa).
            LocalPart(head, PrimitiveType.Capsule, "Mecha têmpora L",
                new Vector3(-0.088f, 0.185f, 0.025f), Quaternion.Euler(-55f, -18f, 12f),
                new Vector3(0.032f, 0.060f, 0.028f), hairMat);
            LocalPart(head, PrimitiveType.Capsule, "Mecha têmpora R",
                new Vector3(0.088f, 0.185f, 0.025f), Quaternion.Euler(-55f, 18f, -12f),
                new Vector3(0.032f, 0.060f, 0.028f), hairMat);
            LocalPart(head, PrimitiveType.Capsule, "Mecha topo",
                new Vector3(-0.015f, 0.252f, 0.020f), Quaternion.Euler(78f, 10f, -12f),
                new Vector3(0.055f, 0.072f, 0.032f), hairMat);
            LocalPart(head, PrimitiveType.Capsule, "Mecha nuca L",
                new Vector3(-0.052f, 0.065f, -0.098f), Quaternion.Euler(-16f, -10f, 14f),
                new Vector3(0.044f, 0.065f, 0.032f), hairMat);
            LocalPart(head, PrimitiveType.Capsule, "Mecha nuca R",
                new Vector3(0.052f, 0.065f, -0.098f), Quaternion.Euler(-16f, 10f, -14f),
                new Vector3(0.044f, 0.065f, 0.032f), hairMat);
            LocalPart(head, PrimitiveType.Capsule, "Mecha nuca C",
                new Vector3(0f, 0.058f, -0.106f), Quaternion.Euler(-18f, 0f, 0f),
                new Vector3(0.056f, 0.068f, 0.034f), hairMat);

            // 2. Barba cheia mal aparada + bigode + costeletas (malha procedural orgânica).
            var beardMesh = BuildSculptedBeardMesh();
            AttachMesh(head, "Barba - Gabo", beardMesh, beardMat, Vector3.zero, Quaternion.identity);

            // Bigode cheio e espesso sob o nariz.
            LocalPart(head, PrimitiveType.Capsule, "Bigode",
                new Vector3(0f, 0.086f, 0.114f), Quaternion.Euler(0f, 0f, 90f),
                new Vector3(0.028f, 0.048f, 0.024f), beardMat);
            // Volume de queixo (barba cheia terminando em ponta suave, como em gabo.jpg).
            LocalPart(head, PrimitiveType.Sphere, "Barba - queixo",
                new Vector3(0f, 0.026f, 0.096f), Quaternion.Euler(12f, 0f, 0f),
                new Vector3(0.118f, 0.095f, 0.088f), beardMat);
            // Costeletas ligando o cabelo à barba.
            LocalPart(head, PrimitiveType.Cube, "Costeleta L",
                new Vector3(-0.086f, 0.115f, 0.030f), Quaternion.Euler(0f, -10f, 4f),
                new Vector3(0.022f, 0.095f, 0.042f), beardMat);
            LocalPart(head, PrimitiveType.Cube, "Costeleta R",
                new Vector3(0.086f, 0.115f, 0.030f), Quaternion.Euler(0f, 10f, -4f),
                new Vector3(0.022f, 0.095f, 0.042f), beardMat);

            // 3. Traços faciais marcantes do Gabo (olheiras severas, olhos escuros, sobrancelhas, cicatriz, nariz).
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "L" : "R";
                float ex = side * 0.032f;

                // Olheira severa (sombra escura sob a pálpebra inferior, sem engolir a esclera).
                LocalPart(head, PrimitiveType.Sphere, $"Olheira {tag}",
                    new Vector3(ex, 0.135f, 0.099f), Quaternion.identity,
                    new Vector3(0.036f, 0.017f, 0.014f), circleMat);
                // Esclera visível + íris castanho quase preto.
                LocalPart(head, PrimitiveType.Sphere, $"Esclera {tag}",
                    new Vector3(ex, 0.145f, 0.104f), Quaternion.identity,
                    new Vector3(0.026f, 0.014f, 0.013f), scleraMat);
                LocalPart(head, PrimitiveType.Sphere, $"Olho {tag}",
                    new Vector3(ex, 0.145f, 0.109f), Quaternion.identity,
                    new Vector3(0.013f, 0.013f, 0.009f), eyeMat);
                // Sobrancelha densa levemente franzida.
                LocalPart(head, PrimitiveType.Cube, $"Sobrancelha {tag}",
                    new Vector3(side * 0.033f, 0.161f, 0.107f), Quaternion.Euler(0f, side * -12f, side * 9f),
                    new Vector3(0.038f, 0.011f, 0.015f), hairMat);
                // Orelhas discretas aparecendo sob o cabelo.
                LocalPart(head, PrimitiveType.Sphere, $"Orelha {tag}",
                    new Vector3(side * 0.089f, 0.132f, 0.002f), Quaternion.identity,
                    new Vector3(0.022f, 0.046f, 0.028f), skinMat);
            }

            // Cicatriz vertical fina acima da sobrancelha esquerda (-X, visível em gabo.jpg e gabo-cansado.jpeg).
            LocalPart(head, PrimitiveType.Cube, "Cicatriz sobrancelha",
                new Vector3(-0.038f, 0.175f, 0.105f), Quaternion.Euler(0f, 14f, -14f),
                new Vector3(0.005f, 0.028f, 0.008f), scarMat);

            // Ponte e ponta do nariz.
            LocalPart(head, PrimitiveType.Cube, "Nariz",
                new Vector3(0f, 0.124f, 0.114f), Quaternion.Euler(-12f, 0f, 0f),
                new Vector3(0.022f, 0.048f, 0.028f), skinMat);
        }

        /// <summary>
        /// Malha orgânica de cabelo escuro desgrenhado no espaço local do osso Head:
        /// cobre topo, laterais atrás das têmporas e nuca (deixa a testa e o rosto descobertos).
        /// </summary>
        private static Mesh BuildSculptedHairMesh()
        {
            const int rings = 12;
            const int segs = 22;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // Centro do crânio em Head local: (0, 0.145, -0.005)
            var center = new Vector3(0f, 0.148f, -0.006f);
            for (int r = 0; r <= rings; r++)
            {
                float v = r / (float)rings; // 0 = topo da coroa, 1 = linha do cabelo / nuca
                float phi = v * Mathf.PI * 0.78f; // cobre do topo até bem abaixo da nuca
                float sp = Mathf.Sin(phi);
                float cp = Mathf.Cos(phi);

                for (int s = 0; s <= segs; s++)
                {
                    float u = s / (float)segs;
                    float theta = u * Mathf.PI * 2f; // 0 = +Z (testa), π/2 = +X, π = -Z (nuca)
                    float ct = Mathf.Cos(theta);
                    float st = Mathf.Sin(theta);

                    // Na frente (ct > 0 = testa), sobe a linha do cabelo para deixar rosto e sobrancelhas livres.
                    float frontMask = Mathf.Clamp01((ct - 0.15f) / 0.85f);
                    float effectivePhi = phi * Mathf.Lerp(1.0f, 0.50f, frontMask);
                    float esp = Mathf.Sin(effectivePhi);
                    float ecp = Mathf.Cos(effectivePhi);

                    // Volume desgrenhado determinístico (ondulação de mechas grossas).
                    float tussle = 0.012f * Mathf.Sin(theta * 5f + v * 3.5f)
                                 + 0.007f * Mathf.Cos(theta * 9f - v * 6.0f);
                    // Mais volume no topo e atrás (cabelo médio penteado para trás com volume).
                    float backVolume = Mathf.Clamp01(-ct * 0.5f + 0.5f);
                    float rx = 0.104f + 0.012f * v + tussle;
                    float ry = 0.132f + 0.012f * (1f - v) + tussle * 0.6f;
                    float rz = 0.118f + 0.022f * backVolume * v + tussle;

                    var p = new Vector3(
                        center.x + st * esp * rx,
                        center.y + ecp * ry,
                        center.z + ct * esp * rz
                    );
                    verts.Add(p);
                    uvs.Add(new Vector2(u * 2f, v));
                }
            }

            int cols = segs + 1;
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int a = r * cols + s;
                    int b = a + 1;
                    int c = (r + 1) * cols + s;
                    int d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                    tris.Add(b); tris.Add(c); tris.Add(a);
                    tris.Add(d); tris.Add(c); tris.Add(b);
                }
            }

            return SaveStaticMesh("Gabo_Cabelo", verts, uvs, tris);
        }

        /// <summary>
        /// Malha orgânica da barba cheia de Gabo envolvendo mandíbula, bochechas e queixo em Head local (+Z = frente).
        /// </summary>
        private static Mesh BuildSculptedBeardMesh()
        {
            const int rings = 8;
            const int segs = 16;
            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int r = 0; r <= rings; r++)
            {
                float v = r / (float)rings; // 0 = base sob o queixo (y=0.005), 1 = linha das bochechas (y=0.118)
                float y = Mathf.Lerp(0.002f, 0.115f, v);
                // Afina levemente no queixo e alarga na linha da mandíbula.
                float rx = Mathf.Lerp(0.055f, 0.095f, Mathf.Sin(v * Mathf.PI * 0.72f + 0.35f));
                float rz = Mathf.Lerp(0.095f, 0.114f, Mathf.Sin(v * Mathf.PI * 0.65f + 0.45f));

                for (int s = 0; s <= segs; s++)
                {
                    float u = s / (float)segs;
                    // Arco em U cobrindo frente (+Z) de orelha esquerda (-100°) até orelha direita (+100°).
                    float theta = Mathf.Lerp(-1.72f, 1.72f, u);
                    float st = Mathf.Sin(theta);
                    float ct = Mathf.Cos(theta);

                    float rough = 0.006f * Mathf.Sin(theta * 7f + v * 5f) + 0.004f * Mathf.Cos(theta * 11f);
                    // Rebaixa a linha da barba sob o lábio inferior / maçãs do rosto para não cobrir olhos/nariz.
                    float cheekDip = (1f - Mathf.Abs(st)) * 0.026f * v;
                    float zOffset = 0.012f * (1f - v) * Mathf.Clamp01(ct); // projeção natural do queixo

                    var p = new Vector3(
                        st * (rx + rough),
                        y - cheekDip,
                        ct * (rz + rough) + zOffset
                    );
                    verts.Add(p);
                    uvs.Add(new Vector2(u * 1.5f, v));
                }
            }

            int cols = segs + 1;
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int a = r * cols + s;
                    int b = a + 1;
                    int c = (r + 1) * cols + s;
                    int d = c + 1;
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }

            return SaveStaticMesh("Gabo_Barba", verts, uvs, tris);
        }

        // ---------- Utilidades ----------

        private static Mesh SaveStaticMesh(string name, List<Vector3> verts, List<Vector2> uvs, List<int> tris)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();

            if (!AssetDatabase.IsValidFolder(MeshDir)) AssetDatabase.CreateFolder("Assets/_Project/Art", "Generated");
            string path = $"{MeshDir}/{name}.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static void AttachMesh(Transform parent, string name, Mesh mesh, Material mat, Vector3 localPos, Quaternion localRot)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }

        private static GameObject Limb(GameObject root, string fromName, string toName, float radius, Material mat, string name)
        {
            var from = Bone(root, fromName);
            var to = Bone(root, toName);
            if (from == null || to == null) return null;

            Vector3 direction = to.position - from.position;
            float length = direction.magnitude;
            if (length < 0.01f) return null;

            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(from, true);
            go.transform.position = from.position + direction * 0.5f;
            go.transform.rotation = Quaternion.FromToRotation(Vector3.up, direction.normalized);
            go.transform.localScale = new Vector3(radius * 2f, length * 0.52f, radius * 2f);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject WorldPart(Transform bone, PrimitiveType type, string name,
            Vector3 worldOffset, Vector3 scale, Material mat)
        {
            if (bone == null) return null;
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(bone, true);
            go.transform.position = bone.position + worldOffset;
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject LocalPart(Transform bone, PrimitiveType type, string name,
            Vector3 localPos, Quaternion localRot, Vector3 localScale, Material mat)
        {
            if (bone == null) return null;
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(bone, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static Transform Bone(GameObject root, string name) =>
            root.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t => t.name.Equals(name, System.StringComparison.OrdinalIgnoreCase));

        private static Texture2D LoadTex(string name) =>
            AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexDir}/{name}.png");

        private static Color Col(GaboAppearanceSpec.Rgb c) => new(c.R, c.G, c.B);

        private static Material Mat(string name, Color color, float smoothness, float metallic = 0f,
            Texture2D baseMap = null, Texture2D normalMap = null, Color? fallbackColor = null)
        {
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", baseMap != null ? color : (fallbackColor ?? color));
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            mat.SetTexture("_BaseMap", baseMap);
            if (normalMap != null)
            {
                mat.SetTexture("_BumpMap", normalMap);
                mat.SetFloat("_BumpScale", 0.7f);
                mat.EnableKeyword("_NORMALMAP");
            }
            else
            {
                mat.SetTexture("_BumpMap", null);
                mat.DisableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
