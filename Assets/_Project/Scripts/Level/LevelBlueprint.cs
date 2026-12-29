using System.Collections.Generic;
using UnityEngine;

namespace Ecos.Level
{
    /// <summary>Clima de um trecho do cenário (ver <see cref="Ecos.Atmosphere.Moods"/>).</summary>
    public enum Mood { Street, Alley, Warehouse, Office, Rooftop }

    public enum PieceKind { Block, Floor, Puddle, Model, Module }

    /// <summary>Acabamento de uma superfície: textura ambientCG repetida, ou cor lisa se não houver.</summary>
    public sealed class Finish
    {
        public string Name;
        /// <summary>Pasta em Art/Textures/ambientCG/Materials; nulo = só a cor.</summary>
        public string Texture;
        public Vector2Tiling Tiling = new(1f, 1f);
        public Color Color = new(0.3f, 0.3f, 0.3f);
        public float Smoothness = 0.3f;
        /// <summary>Emissão (HDR). Preto = não emite.</summary>
        public Color Emission = new(0f, 0f, 0f);
        public bool Wet;
        /// <summary>Quanto a própria textura brilha (janelas acesas de prédio distante). 0 = não brilha.</summary>
        public float Glow;
    }

    /// <summary>Repetição da textura (metros já resolvidos em "quantas vezes").</summary>
    public readonly struct Vector2Tiling
    {
        public readonly float X, Y;
        public Vector2Tiling(float x, float y) { X = x; Y = y; }
    }

    /// <summary>Uma peça do cenário. Posição e giro em coordenadas da Unity (X direita, Z norte).</summary>
    public sealed class Piece
    {
        public string Name;
        public PieceKind Kind;
        public Vector3 Position;
        public float Yaw;
        public float Pitch;
        /// <summary>Tamanho em metros (bloco, piso e poça) ou escala (modelo e módulo).</summary>
        public Vector3 Size = new(1f, 1f, 1f);
        public Finish Finish;
        /// <summary>Pasta do modelo Poly Haven.</summary>
        public string Model;
        /// <summary>Partes do kit a usar (nomes dos nós do glTF). Só para <see cref="PieceKind.Module"/>.</summary>
        public string[] Nodes;
        /// <summary>Ponto do kit, em coordenadas do glTF, que vai parar em <see cref="Position"/>.</summary>
        public Vector3 Pivot;
        /// <summary>Contorno no plano XZ, em volta do centro. Só para <see cref="PieceKind.Puddle"/>.</summary>
        public Vector3[] Outline;
        public bool Solid;
        public bool Physics;
    }

    public sealed class LightSpec
    {
        public string Name;
        public bool Spot;
        public Vector3 Position;
        public float Pitch, Yaw;
        public Color Color;
        public float Intensity;
        public float Range;
        public float Angle = 60f;
        public bool Flicker;
    }

    public sealed class SignSpec
    {
        public string Name, Text;
        public Vector3 Position;
        public float Yaw;
        public Color Color;
        public float Size;
    }

    /// <summary>Volume com clima próprio. Coberto = a chuva morre na borda e o som dela abafa.</summary>
    public sealed class ZoneSpec
    {
        public string Name;
        public Mood Mood;
        public Vector3 Center, Size;
        /// <summary>Metros de transição para fora da caixa.</summary>
        public float Falloff = 3f;
        public bool Roofed;
    }

    public enum AmbientKind { Steam, Dust, Mist }

    public sealed class AmbientSpec
    {
        public string Name;
        public AmbientKind Kind;
        public Vector3 Position;
        public Vector3 Area = new(1f, 1f, 1f);
    }

    /// <summary>
    /// Planta de um nível: cenário, luzes, letreiros, zonas de clima e o caminho que tem de ficar livre.
    /// É só dado (sem MonoBehaviour): o gerador da cena monta na Unity, os testes conferem no CI e
    /// <c>tools/preview</c> desenha no navegador sem abrir o editor.
    /// </summary>
    public sealed class LevelBlueprint
    {
        public string Name;
        public Mood BaseMood = Mood.Street;
        public Vector3 Spawn = new(0f, 1f, 0f);
        public float SpawnYaw;
        public readonly List<Piece> Pieces = new();
        public readonly List<LightSpec> Lights = new();
        public readonly List<SignSpec> Signs = new();
        public readonly List<ZoneSpec> Zones = new();
        public readonly List<AmbientSpec> Ambient = new();
        /// <summary>Por onde o jogador precisa conseguir passar (pontos no chão, em ordem).</summary>
        public readonly List<Vector3> Path = new();

        public LevelBlueprint(string name) => Name = name;

        public Piece Block(string name, Vector3 center, Vector3 size, Finish finish, float pitch = 0f, bool solid = true) =>
            Add(new Piece { Name = name, Kind = PieceKind.Block, Position = center, Size = size, Finish = finish, Pitch = pitch, Solid = solid });

        /// <summary>Piso ou lâmina horizontal: <paramref name="width"/> em X e <paramref name="length"/> em Z.</summary>
        public Piece Floor(string name, Vector3 center, float width, float length, Finish finish, bool solid = true) =>
            Add(new Piece { Name = name, Kind = PieceKind.Floor, Position = center, Size = new Vector3(width, 1f, length), Finish = finish, Solid = solid });

        /// <summary>Poça de contorno irregular (sem colisor). A semente sai da posição: a mesma poça é sempre igual.</summary>
        public Piece Puddle(Vector3 center, float width, float length, Finish finish)
        {
            const int points = 22;
            float seed = center.x * 1.7f + center.z * 2.3f;
            var outline = new Vector3[points];
            for (int i = 0; i < points; i++)
            {
                float a = i * 2f * Mathf.PI / points;
                float r = 0.5f * (0.82f + 0.11f * Mathf.Sin(a * 3f + seed) + 0.07f * Mathf.Sin(a * 5f - seed * 2f));
                outline[i] = new Vector3(Mathf.Cos(a) * r * width, 0f, Mathf.Sin(a) * r * length);
            }
            return Add(new Piece { Name = "Poça", Kind = PieceKind.Puddle, Position = center, Size = new Vector3(width, 1f, length), Finish = finish, Outline = outline });
        }

        /// <summary>Modelo Poly Haven inteiro. Para kit modular use <see cref="Module"/>: inteiro, ele vem com o catálogo todo.</summary>
        public Piece Model(string model, Vector3 pos, float yaw, bool solid = true, bool physics = false, float scale = 1f) =>
            Add(new Piece
            {
                Name = model, Kind = PieceKind.Model, Model = model, Position = pos, Yaw = yaw,
                Size = new Vector3(scale, scale, scale), Solid = solid, Physics = physics
            });

        /// <summary>Partes escolhidas de um kit modular, montadas em volta do pivô.</summary>
        public Piece Module(string model, Vector3 pivot, Vector3 pos, float yaw, bool solid, params string[] nodes) =>
            Add(new Piece
            {
                Name = nodes.Length > 0 ? nodes[0] : model, Kind = PieceKind.Module, Model = model, Pivot = pivot,
                Position = pos, Yaw = yaw, Solid = solid, Nodes = nodes
            });

        public LightSpec Point(string name, Vector3 pos, Color color, float intensity, float range, bool flicker = false)
        {
            var l = new LightSpec { Name = name, Position = pos, Color = color, Intensity = intensity, Range = range, Flicker = flicker };
            Lights.Add(l);
            return l;
        }

        public LightSpec Cone(string name, Vector3 pos, float pitch, float yaw, Color color, float intensity, float range, float angle)
        {
            var l = new LightSpec
            {
                Name = name, Spot = true, Position = pos, Pitch = pitch, Yaw = yaw, Color = color,
                Intensity = intensity, Range = range, Angle = angle
            };
            Lights.Add(l);
            return l;
        }

        public void Sign(string name, string text, Vector3 pos, float yaw, Color color, float size = 0.06f) =>
            Signs.Add(new SignSpec { Name = name, Text = text, Position = pos, Yaw = yaw, Color = color, Size = size });

        public void Zone(string name, Mood mood, Vector3 center, Vector3 size, float falloff = 3f, bool roofed = false) =>
            Zones.Add(new ZoneSpec { Name = name, Mood = mood, Center = center, Size = size, Falloff = falloff, Roofed = roofed });

        public void Vfx(string name, AmbientKind kind, Vector3 pos, Vector3 area) =>
            Ambient.Add(new AmbientSpec { Name = name, Kind = kind, Position = pos, Area = area });

        private Piece Add(Piece p) { Pieces.Add(p); return p; }
    }

    /// <summary>Giro em torno de Y no sentido da Unity (yaw 90 leva +Z para +X).</summary>
    public static class Turn
    {
        public static Vector3 Apply(Vector3 origin, float yaw, float x, float y, float z)
        {
            float r = yaw * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector3(origin.x + x * c + z * s, origin.y + y, origin.z - x * s + z * c);
        }
    }
}
