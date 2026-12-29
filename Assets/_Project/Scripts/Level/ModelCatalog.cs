using System.Collections.Generic;
using UnityEngine;

namespace Ecos.Level
{
    /// <summary>
    /// Medidas reais (metros, na escala do arquivo) dos modelos usados nas plantas, lidas do glTF.
    /// Existe porque vários enganam: a estante tem 21 m, o orelhão 74 cm e os kits "modular_*" vêm com
    /// todas as peças espalhadas lado a lado. As regras de planta usam isto para pegar o erro no CI, e
    /// <c>tools/preview/check_catalog.py</c> confere os números contra os arquivos.
    /// </summary>
    public static class ModelCatalog
    {
        public readonly struct Box
        {
            public readonly Vector3 Min, Max;
            public Box(float x0, float y0, float z0, float x1, float y1, float z1)
            {
                Min = new Vector3(x0, y0, z0);
                Max = new Vector3(x1, y1, z1);
            }
            public Vector3 Size => Max - Min;
        }

        /// <summary>Kits: só entram por partes (<see cref="PieceKind.Module"/>).</summary>
        public static bool IsKit(string model) => model.StartsWith("modular_", System.StringComparison.Ordinal);

        public static bool TryGet(string model, out Box box) => Boxes.TryGetValue(model, out box);

        // Coordenadas do glTF (o importador espelha o X; para tamanho não muda nada).
        public static readonly Dictionary<string, Box> Boxes = new()
        {
            ["Barrel_01"] = new Box(-0.28f, -0.01f, -0.28f, 0.28f, 0.87f, 0.28f),
            ["Camera_01"] = new Box(-0.14f, 0.00f, -0.06f, 0.08f, 0.08f, 0.20f),
            ["cardboard_box_01"] = new Box(-0.19f, -0.01f, -0.23f, 0.19f, 0.34f, 0.29f),
            ["concrete_road_barrier"] = new Box(-0.77f, -0.01f, -0.29f, 0.77f, 0.82f, 0.34f),
            ["covered_car"] = new Box(-0.85f, 0.00f, -2.17f, 0.94f, 1.41f, 2.21f),
            ["crowbar_01"] = new Box(-0.02f, -0.30f, -0.03f, 0.02f, 0.26f, 0.09f),
            ["desk_lamp_arm_01"] = new Box(-0.12f, -0.09f, -0.30f, 0.08f, 0.80f, 0.32f),
            ["drawer_cabinet"] = new Box(-0.57f, 0.00f, -0.25f, 0.57f, 1.88f, 0.24f),
            ["exterior_aircon_unit"] = new Box(-0.89f, -0.32f, -0.22f, 0.91f, 0.61f, 0.16f),
            ["fish_knife"] = new Box(-0.01f, -0.11f, -0.01f, 0.01f, 0.11f, 0.01f),
            ["hanging_industrial_lamp"] = new Box(-0.27f, -1.34f, -0.27f, 0.27f, 0.02f, 0.27f),
            ["industrial_wall_lamp"] = new Box(-0.14f, -0.21f, 0.00f, 0.14f, 0.21f, 0.14f),
            ["korean_public_payphone_01"] = new Box(-0.26f, 0.00f, -0.11f, 0.14f, 0.74f, 0.19f),
            ["machete"] = new Box(-0.02f, -0.21f, -0.02f, 0.02f, 0.54f, 0.04f),
            ["magnifying_glass_01"] = new Box(-0.07f, 0.00f, -0.01f, 0.07f, 0.27f, 0.01f),
            ["medical_box"] = new Box(-0.26f, 0.00f, -0.17f, 0.26f, 0.10f, 0.18f),
            ["medical_tape"] = new Box(-0.02f, -0.01f, -0.02f, 0.02f, 0.01f, 0.02f),
            ["metal_office_desk"] = new Box(-1.00f, 0.00f, -0.47f, 1.00f, 0.79f, 0.48f),
            ["metal_trash_can"] = new Box(-1.02f, 0.00f, -0.28f, 0.83f, 0.91f, 0.28f),
            ["mounted_fluorescent_lights"] = new Box(-0.46f, -0.04f, -0.33f, 0.46f, 0.00f, 0.32f),
            ["old_tyre"] = new Box(-0.30f, -0.30f, -0.08f, 0.30f, 0.30f, 0.08f),
            ["plastic_crate_01"] = new Box(-0.15f, 0.00f, -0.20f, 0.15f, 0.26f, 0.20f),
            ["plastic_monobloc_chair_01"] = new Box(-0.32f, 0.00f, -0.34f, 0.32f, 0.88f, 0.29f),
            ["power_box_01"] = new Box(-0.29f, -0.25f, -0.05f, 0.18f, 0.25f, 0.35f),
            ["propane_tank"] = new Box(-0.17f, 0.00f, -0.17f, 0.17f, 0.55f, 0.17f),
            ["rollershutter_door"] = new Box(-0.54f, 0.00f, 0.00f, 2.54f, 2.40f, 0.30f),
            ["rollershutter_window_01"] = new Box(-1.05f, 0.00f, 0.00f, 4.05f, 1.85f, 0.30f),
            ["security_camera_01"] = new Box(-0.08f, -0.02f, -0.30f, 0.08f, 0.26f, 0.25f),
            ["security_light"] = new Box(-0.16f, -0.36f, -0.03f, 0.16f, 0.17f, 0.39f),
            ["service_pistol"] = new Box(-0.13f, -0.05f, -0.02f, 0.17f, 0.23f, 0.02f),
            ["steel_frame_shelves_01"] = new Box(-5.49f, -0.01f, -2.51f, 5.49f, 21.39f, 2.51f),
            ["street_lamp_01"] = new Box(-0.35f, 0.00f, -0.19f, 0.35f, 3.87f, 0.19f),
            ["street_lamp_02"] = new Box(-0.19f, -0.39f, 0.00f, 0.19f, 1.28f, 0.81f),
            ["trashbag"] = new Box(-0.26f, 0.00f, -0.24f, 0.27f, 0.57f, 0.22f),
            ["utility_box_01"] = new Box(-0.26f, 0.00f, -0.21f, 0.26f, 1.12f, 0.22f),
            ["vintage_flashlight"] = new Box(-0.05f, 0.00f, -0.15f, 0.05f, 0.14f, 0.15f),
            ["water_manhole_cover"] = new Box(-0.35f, -0.03f, -0.35f, 0.35f, 0.04f, 0.35f),
            ["wooden_crate_01"] = new Box(-0.41f, -0.01f, -0.20f, 0.41f, 0.34f, 0.21f),
        };
    }
}
