using Ecos.Combat;
using Ecos.Weapons;
using UnityEditor;
using UnityEngine;

namespace Ecos.Editor
{
    /// <summary>
    /// Armas do capítulo além das três iniciais: mecânica nova das três (calibre, modos, agulha, modelos),
    /// quatro armas de fogo achadas no cenário e oito armas brancas. Modelos CC0: Quaternius
    /// "Ultimate Gun Pack" (FBX) e Poly Haven (faca, facão, pé de cabra, pistola de serviço).
    /// </summary>
    public static partial class PrototypeSceneBuilder
    {
        private const string GunsDir = Root + "/Art/Models/Quaternius_Guns";

        private static GameObject Gun(string file) => AssetDatabase.LoadAssetAtPath<GameObject>($"{GunsDir}/{file}.fbx");
        private static GameObject PolyHaven(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{PropsDir}/{name}/{name}_1k.gltf");

        /// <summary>Liga as mecânicas novas nas três armas iniciais (o gerador é a fonte da verdade).</summary>
        private static void ConfigureStarterWeapons(WeaponData pistol, WeaponData shotgun, WeaponData smg)
        {
            pistol.weaponId = "pistola45";
            pistol.action = ActionType.SemiAuto;
            pistol.fireModes = FireModeFlags.Semi;
            pistol.caliber = ".45";
            pistol.chamberRound = true;
            pistol.emptyReloadPenalty = 1.3f;
            pistol.drawSeconds = 0.2f;
            pistol.headMultiplier = 2.2f;
            pistol.penetration = 0.06f;
            pistol.model = PolyHaven("service_pistol");
            pistol.modelLength = 0f; // o glTF já vem em metros, como antes
            pistol.modelEuler = new Vector3(0f, 90f, 0f);

            shotgun.weaponId = "escopeta";
            shotgun.action = ActionType.Pump;
            shotgun.fireModes = FireModeFlags.Semi;
            shotgun.caliber = "calibre 12";
            shotgun.reloadPerShell = true;
            shotgun.perShellSeconds = 0.42f;
            shotgun.drawSeconds = 0.45f;
            shotgun.headMultiplier = 1.5f;
            shotgun.firstShotAccurate = false;
            shotgun.recoilPattern = false;
            shotgun.model = Gun("Shotgun_1");
            shotgun.modelLength = 0.95f;

            smg.weaponId = "submetralhadora";
            smg.action = ActionType.Automatic;
            smg.fireModes = FireModeFlags.Auto | FireModeFlags.Burst | FireModeFlags.Semi;
            smg.burstSize = 3;
            smg.caliber = ".45";
            smg.chamberRound = true;
            smg.emptyReloadPenalty = 1.25f;
            smg.drawSeconds = 0.35f;
            smg.headMultiplier = 1.8f;
            smg.penetration = 0.05f;
            smg.jamChance = 0.004f;           // a velha "máquina de escrever" emperra de vez em quando
            smg.startCondition = 0.8f;
            smg.recoilReturn = 0.45f;
            smg.model = Gun("SubmachineGun_1");
            smg.modelLength = 0.7f;
        }

        /// <summary>Armas de fogo achadas no capítulo (entram nos números 4 a 7).</summary>
        private static WeaponData[] EnsureExtraWeapons()
        {
            var revolver = WeaponAsset("Revolver38", w =>
            {
                w.displayName = "Revólver .38"; w.shortName = "REV"; w.weaponId = "revolver38";
                w.damage = 40f; w.pellets = 1; w.range = 55f; w.roundsPerMinute = 150f;
                w.automatic = false; w.magazineSize = 6; w.reloadSeconds = 2.1f; w.startReserve = 0;
                w.baseSpreadDegrees = 0.5f; w.spreadPerShot = 1.4f; w.maxSpreadDegrees = 6f;
                w.spreadRecoveryPerSecond = 6f; w.recoilPitch = 2.6f; w.recoilYaw = 0.5f;
                w.impactForce = 8f; w.shake = 0.06f;
                w.falloffStart = 20f; w.falloffEnd = 50f; w.falloffFloor = 0.7f;
                w.action = ActionType.Revolver; w.fireModes = FireModeFlags.Semi; w.caliber = ".38";
                w.chamberRound = false; w.reloadPerShell = false; w.drawSeconds = 0.25f;
                w.headMultiplier = 2.5f; w.penetration = 0.1f;
                w.model = Gun("Revolver_1"); w.modelLength = 0.28f;
            });

            var burstPistol = WeaponAsset("PistolaRajada", w =>
            {
                w.displayName = "Pistola automática"; w.shortName = "AUT"; w.weaponId = "pistola-rajada";
                w.damage = 17f; w.pellets = 1; w.range = 45f; w.roundsPerMinute = 900f;
                w.automatic = false; w.magazineSize = 18; w.reloadSeconds = 1.5f; w.startReserve = 0;
                w.baseSpreadDegrees = 1.1f; w.spreadPerShot = 0.7f; w.maxSpreadDegrees = 7f;
                w.spreadRecoveryPerSecond = 8f; w.recoilPitch = 1.1f; w.recoilYaw = 0.5f;
                w.impactForce = 3f; w.shake = 0.035f;
                w.falloffStart = 12f; w.falloffEnd = 35f; w.falloffFloor = 0.5f;
                w.action = ActionType.SemiAuto; w.fireModes = FireModeFlags.Burst | FireModeFlags.Semi;
                w.burstSize = 3; w.burstCooldown = 0.3f; w.caliber = "9mm"; w.chamberRound = true;
                w.emptyReloadPenalty = 1.3f; w.drawSeconds = 0.2f; w.headMultiplier = 2f;
                w.model = Gun("Pistol_3"); w.modelLength = 0.24f;
            });

            var sawedOff = WeaponAsset("CanoSerrado", w =>
            {
                w.displayName = "Escopeta de cano serrado"; w.shortName = "SER"; w.weaponId = "cano-serrado";
                w.damage = 19f; w.pellets = 10; w.range = 16f; w.roundsPerMinute = 240f;
                w.automatic = false; w.magazineSize = 2; w.reloadSeconds = 1.6f; w.startReserve = 0;
                w.baseSpreadDegrees = 5.5f; w.spreadPerShot = 1f; w.maxSpreadDegrees = 9f;
                w.spreadRecoveryPerSecond = 5f; w.recoilPitch = 6f; w.recoilYaw = 1.6f;
                w.impactForce = 20f; w.shake = 0.12f;
                w.falloffStart = 4f; w.falloffEnd = 13f; w.falloffFloor = 0.15f;
                w.action = ActionType.BreakAction; w.fireModes = FireModeFlags.Semi; w.caliber = "calibre 12";
                w.drawSeconds = 0.35f; w.headMultiplier = 1.4f; w.firstShotAccurate = false; w.recoilPattern = false;
                w.model = Gun("Shotgun_SawedOff"); w.modelLength = 0.6f;
            });

            var rifle = WeaponAsset("FuzilFerrolho", w =>
            {
                w.displayName = "Fuzil de ferrolho"; w.shortName = "FZL"; w.weaponId = "fuzil-ferrolho";
                w.damage = 75f; w.pellets = 1; w.range = 120f; w.roundsPerMinute = 45f;
                w.automatic = false; w.magazineSize = 5; w.reloadSeconds = 0.6f; w.startReserve = 0;
                w.baseSpreadDegrees = 0.15f; w.spreadPerShot = 2.5f; w.maxSpreadDegrees = 5f;
                w.spreadRecoveryPerSecond = 3f; w.recoilPitch = 5f; w.recoilYaw = 0.8f;
                w.impactForce = 18f; w.shake = 0.1f;
                w.falloffStart = 60f; w.falloffEnd = 120f; w.falloffFloor = 0.85f;
                w.action = ActionType.Bolt; w.fireModes = FireModeFlags.Semi; w.caliber = ".30-06";
                w.reloadPerShell = true; w.perShellSeconds = 0.5f; w.drawSeconds = 0.6f;
                w.headMultiplier = 3f; w.penetration = 0.35f;
                w.model = Gun("SniperRifle_1"); w.modelLength = 1.15f;
            });

            return new[] { revolver, burstPistol, sawedOff, rifle };
        }

        /// <summary>Armas brancas: multiplicador, alcance, ritmo e golpes até quebrar.</summary>
        private static MeleeWeaponData[] EnsureMeleeWeapons()
        {
            return new[]
            {
                Melee("Cano", "Cano de ferro", 1.8f, 0.5f, 1.15f, 22, false, null, MeleeShape.Pipe, 0.8f, new Color(0.32f, 0.33f, 0.35f)),
                Melee("Taco", "Taco de beisebol", 2.1f, 0.6f, 1.25f, 14, false, null, MeleeShape.Bat, 0.85f, new Color(0.55f, 0.38f, 0.22f)),
                Melee("Garrafa", "Garrafa", 1.6f, 0.2f, 0.9f, 1, false, null, MeleeShape.Bottle, 0.3f, new Color(0.12f, 0.3f, 0.16f)),
                Melee("SocoIngles", "Soco-inglês", 1.4f, 0f, 0.8f, 0, false, null, MeleeShape.Knuckles, 0.1f, new Color(0.6f, 0.58f, 0.52f)),
                Melee("Tabua", "Tábua com prego", 1.7f, 0.5f, 1.2f, 8, true, null, MeleeShape.Plank, 0.9f, new Color(0.45f, 0.33f, 0.2f)),
                Melee("Faca", "Faca de peixeiro", 1.5f, 0.1f, 0.75f, 0, true, PolyHaven("fish_knife"), MeleeShape.Model, 0.3f, Color.white),
                Melee("Facao", "Facão", 2.0f, 0.4f, 1.05f, 30, true, PolyHaven("machete"), MeleeShape.Model, 0.6f, Color.white),
                Melee("PeDeCabra", "Pé de cabra", 1.9f, 0.45f, 1.1f, 40, false, PolyHaven("crowbar_01"), MeleeShape.Model, 0.7f, Color.white),
            };
        }

        private static MeleeWeaponData Melee(string file, string name, float damage, float reach, float windup,
            int durability, bool edged, GameObject model, MeleeShape shape, float length, Color tint)
        {
            string dir = Root + "/Data/Weapons/Melee";
            EnsureFolder(dir);
            string path = $"{dir}/{file}.asset";
            var data = AssetDatabase.LoadAssetAtPath<MeleeWeaponData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<MeleeWeaponData>();
                AssetDatabase.CreateAsset(data, path);
            }
            data.displayName = name;
            data.damageMultiplier = damage;
            data.reachBonus = reach;
            data.windupMultiplier = windup;
            data.durability = durability;
            data.edged = edged;
            data.model = model;
            data.shape = model != null ? MeleeShape.Model : shape;
            data.modelLength = length;
            data.tint = tint;
            data.modelEuler = new Vector3(0f, 0f, 90f);
            EditorUtility.SetDirty(data);
            return data;
        }

        /// <summary>Espalha as armas achadas pelo capítulo: brancas no começo, de fogo onde a luta aperta.</summary>
        private static void PlaceWeaponPickups()
        {
            var guns = EnsureExtraWeapons();
            var melee = EnsureMeleeWeapons();
            AssetDatabase.SaveAssets();

            var root = new GameObject("Armas no chão").transform;
            Vector3[] meleeSpots =
            {
                new(-1.6f, 0f, 9.5f), new(-4.6f, 0f, 14.2f), new(2.2f, 0f, 12.4f), new(0.6f, 0f, 26.2f),
                new(-2.2f, 0f, 17.4f), new(5.0f, 0f, 20.5f), new(4.4f, 0f, 31.2f), new(-3.0f, 0f, 30.4f),
            };
            for (int i = 0; i < melee.Length && i < meleeSpots.Length; i++)
            {
                var go = new GameObject($"Arma branca: {melee[i].displayName}");
                go.transform.SetParent(root, false);
                go.transform.position = meleeSpots[i];
                AddPickupTrigger(go);
                go.AddComponent<MeleeWeaponPickup>().Configure(melee[i]);
            }

            (Vector3 pos, int rounds)[] gunSpots =
            {
                (new Vector3(-4.8f, 0f, 11f), 12),   // revólver
                (new Vector3(4.2f, 0f, 24.5f), 36),  // pistola automática
                (new Vector3(-5.6f, 0f, 31f), 8),    // cano serrado
                (new Vector3(5.8f, 0f, 42f), 10),    // fuzil
            };
            for (int i = 0; i < guns.Length && i < gunSpots.Length; i++)
            {
                var go = new GameObject($"Arma: {guns[i].displayName}");
                go.transform.SetParent(root, false);
                go.transform.position = gunSpots[i].pos;
                AddPickupTrigger(go);
                go.AddComponent<WeaponPickup>().Configure(guns[i], gunSpots[i].rounds);
            }
        }

        private static void AddPickupTrigger(GameObject go)
        {
            var trigger = go.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.4f, 0f);
            trigger.size = new Vector3(1.2f, 1f, 1.2f);
        }
    }
}
