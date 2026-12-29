using System;

namespace Ecos.Effects
{
    /// <summary>Os sons que o jogo sintetiza sozinho (sem arquivo, sem licença de terceiros).</summary>
    public enum SynthSound
    {
        CasingTink, ShellThud, Ricochet, BulletWhiz, BulletCrack, GlassShatter, Heartbeat, Tinnitus,
        ImpactConcrete, ImpactMetal, ImpactWood, ImpactFlesh, ImpactWater, ImpactSoft, ElectricCrackle,
        SteamHiss, Thunder, GunTail, FocusIn, FocusOut, KillThump, DryClick, WaterDrip, BodyFall,
        FogHorn, DistantSiren, TrainRumble, MetalGroan
    }

    /// <summary>
    /// Síntese procedural (pura, testável): ruído filtrado, senos com queda de tom e envelopes.
    /// Gera amostras mono em -1..1. A ideia é a mesma dos geradores "sfxr"/"jsfxr" (domínio público
    /// / MIT): receitas curtas de oscilador + ruído + envelope; o código aqui é próprio.
    /// </summary>
    public static class SfxSynth
    {
        public const int Rate = 44100;

        public static float Seconds(SynthSound sound) => sound switch
        {
            SynthSound.CasingTink => 0.35f,
            SynthSound.ShellThud => 0.25f,
            SynthSound.Ricochet => 0.55f,
            SynthSound.BulletWhiz => 0.32f,
            SynthSound.BulletCrack => 0.12f,
            SynthSound.GlassShatter => 0.9f,
            SynthSound.Heartbeat => 0.5f,
            SynthSound.Tinnitus => 3.2f,
            SynthSound.ImpactConcrete => 0.22f,
            SynthSound.ImpactMetal => 0.45f,
            SynthSound.ImpactWood => 0.25f,
            SynthSound.ImpactFlesh => 0.2f,
            SynthSound.ImpactWater => 0.35f,
            SynthSound.ImpactSoft => 0.15f,
            SynthSound.ElectricCrackle => 0.8f,
            SynthSound.SteamHiss => 1.5f,
            SynthSound.Thunder => 4.5f,
            SynthSound.GunTail => 1.1f,
            SynthSound.FocusIn => 0.7f,
            SynthSound.FocusOut => 0.6f,
            SynthSound.KillThump => 0.45f,
            SynthSound.DryClick => 0.08f,
            SynthSound.WaterDrip => 0.18f,
            SynthSound.BodyFall => 0.4f,
            SynthSound.FogHorn => 5f,
            SynthSound.DistantSiren => 7f,
            SynthSound.TrainRumble => 8f,
            SynthSound.MetalGroan => 3f,
            _ => 0.3f
        };

        /// <summary>Gera as amostras. <paramref name="variant"/> muda a semente (variações do mesmo som).</summary>
        public static float[] Generate(SynthSound sound, int variant = 0)
        {
            int count = Math.Max(1, (int)Math.Ceiling(Rate * Seconds(sound)));
            var data = new float[count];
            var rng = new Random(1000 + (int)sound * 97 + variant * 13);
            float low = 0f, band = 0f, prev = 0f;
            double phase = 0;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float s;
                switch (sound)
                {
                    case SynthSound.CasingTink:
                    {
                        // Latão: dois parciais agudos inarmônicos, queda rápida, com 2 quiques.
                        float f = 3900f + variant * 170f;
                        float e = Hit(t, 0f, 18f) + 0.45f * Hit(t, 0.11f, 26f) + 0.2f * Hit(t, 0.19f, 34f);
                        s = (Sin(f, t) * 0.6f + Sin(f * 2.76f, t) * 0.3f + noise * 0.1f) * e;
                        break;
                    }
                    case SynthSound.ShellThud:
                    {
                        // Cartucho de plástico: oco, mais grave.
                        float e = Hit(t, 0f, 22f) + 0.35f * Hit(t, 0.09f, 30f);
                        low += (noise - low) * 0.12f;
                        s = (Sin(820f, t) * 0.5f + low * 1.3f) * e;
                        break;
                    }
                    case SynthSound.Ricochet:
                    {
                        // "Píuuu": seno que cai de tom com vibrato e um estalo no começo.
                        float f = 2600f - t * 2400f + (float)Math.Sin(t * 70f) * 60f;
                        phase += 2 * Math.PI * Math.Max(300f, f) / Rate;
                        s = (float)Math.Sin(phase) * Env(t, 0.005f, 5.5f) * 0.7f + noise * Hit(t, 0f, 60f) * 0.6f;
                        break;
                    }
                    case SynthSound.BulletWhiz:
                    {
                        // Passagem rente: ruído em banda com efeito Doppler (sobe e desce).
                        float center = 0.12f;
                        float shape = (float)Math.Exp(-Math.Pow((t - center) / 0.06f, 2));
                        float k = 0.18f + 0.25f * shape;
                        band += (noise - band) * k;
                        float hp = band - low;
                        low += (band - low) * 0.05f;
                        s = hp * shape * 1.8f;
                        break;
                    }
                    case SynthSound.BulletCrack:
                    {
                        // Estalo supersônico: pulso seco + ruído agudo curtíssimo.
                        float hp = noise - prev;
                        prev = noise;
                        s = hp * Hit(t, 0f, 90f) * 0.9f + (t < 0.002f ? 0.9f : 0f);
                        break;
                    }
                    case SynthSound.GlassShatter:
                    {
                        // Muitos "tins" aleatórios sobre um chiado agudo que decai.
                        float hp = noise - prev;
                        prev = noise;
                        float shards = 0f;
                        for (int k = 0; k < 6; k++)
                        {
                            float start = k * 0.07f + (float)((k * 0.37 + variant * 0.11) % 0.05);
                            float f = 2800f + k * 830f + variant * 90f;
                            shards += Sin(f, t) * Hit(t, start, 28f + k * 3f) * 0.25f;
                        }
                        s = hp * Env(t, 0.002f, 6f) * 0.55f + shards;
                        break;
                    }
                    case SynthSound.Heartbeat:
                    {
                        // "Tum-tum": dois baques graves.
                        float e = Hit(t, 0f, 16f) + 0.7f * Hit(t, 0.17f, 18f);
                        s = (Sin(52f, t) + Sin(78f, t) * 0.4f) * e * 0.9f;
                        break;
                    }
                    case SynthSound.Tinnitus:
                    {
                        // Zumbido no ouvido depois do estouro: seno agudo puro, entra e some devagar.
                        float e = Env(t, 0.05f, 0.9f);
                        s = (Sin(4200f, t) * 0.25f + Sin(4210f, t) * 0.12f) * e;
                        break;
                    }
                    case SynthSound.ImpactConcrete:
                    {
                        low += (noise - low) * 0.25f;
                        s = (low * 1.4f + Sin(180f, t) * 0.3f) * Hit(t, 0f, 28f);
                        break;
                    }
                    case SynthSound.ImpactMetal:
                    {
                        // Plim metálico: parciais inarmônicos com batimento.
                        float f = 1150f + variant * 140f;
                        float e = Hit(t, 0f, 9f);
                        s = (Sin(f, t) * 0.4f + Sin(f * 2.41f, t) * 0.25f + Sin(f * 3.89f, t) * 0.15f) * e
                            + noise * Hit(t, 0f, 70f) * 0.5f;
                        break;
                    }
                    case SynthSound.ImpactWood:
                    {
                        // Toc seco: seno médio com queda + estalo.
                        float f = 420f - t * 500f;
                        phase += 2 * Math.PI * Math.Max(150f, f) / Rate;
                        s = (float)Math.Sin(phase) * Hit(t, 0f, 24f) * 0.7f + noise * Hit(t, 0f, 80f) * 0.45f;
                        break;
                    }
                    case SynthSound.ImpactFlesh:
                    {
                        // Baque úmido e abafado.
                        low += (noise - low) * 0.08f;
                        s = (low * 2.2f + Sin(95f, t) * 0.5f) * Hit(t, 0f, 22f);
                        break;
                    }
                    case SynthSound.ImpactWater:
                    {
                        // "Ploc": bolha (seno que sobe) + chiado do respingo.
                        float f = 600f + t * 2600f;
                        phase += 2 * Math.PI * f / Rate;
                        band += (noise - band) * 0.35f;
                        s = (float)Math.Sin(phase) * Hit(t, 0.01f, 30f) * 0.45f + band * Env(t, 0.004f, 9f) * 0.6f;
                        break;
                    }
                    case SynthSound.ImpactSoft:
                    {
                        low += (noise - low) * 0.15f;
                        s = low * Hit(t, 0f, 35f) * 1.4f;
                        break;
                    }
                    case SynthSound.ElectricCrackle:
                    {
                        // Estalos em rajada (curto-circuito) com zumbido de 120 Hz.
                        bool pop = rng.NextDouble() < 0.0025 + 0.004 * Math.Exp(-t * 3);
                        if (pop) band = 1f;
                        band *= 0.985f;
                        s = noise * band * 0.8f + Saw(120f, t) * 0.12f * Env(t, 0.01f, 2.5f);
                        break;
                    }
                    case SynthSound.SteamHiss:
                    {
                        float hp = noise - prev;
                        prev = noise;
                        s = hp * 0.35f * Env(t, 0.05f, 1.6f);
                        break;
                    }
                    case SynthSound.Thunder:
                    {
                        // Trovão: estalo inicial + ronco grave com "rolagens".
                        low += (noise - low) * 0.02f;
                        band += (noise - band) * 0.2f;
                        float roll = 0.6f + 0.4f * (float)Math.Sin(t * 5.3f + variant) * (float)Math.Sin(t * 1.7f);
                        s = low * 5f * Env(t, 0.15f, 0.9f) * roll + band * Hit(t, 0f, 12f) * 0.5f;
                        break;
                    }
                    case SynthSound.GunTail:
                    {
                        // Cauda do tiro no beco: ecos discretos do estalo, cada vez mais graves e baixos.
                        low += (noise - low) * 0.06f;
                        float echo = 0f;
                        for (int k = 1; k <= 4; k++) echo += Hit(t, k * 0.13f, 20f) * (float)Math.Pow(0.55, k);
                        s = low * 2.4f * (echo + Env(t, 0.02f, 3f) * 0.4f);
                        break;
                    }
                    case SynthSound.FocusIn:
                    {
                        // Entrada no Foco: sopro que desce de tom + baque.
                        float f = 900f - t * 1100f;
                        phase += 2 * Math.PI * Math.Max(60f, f) / Rate;
                        low += (noise - low) * 0.1f;
                        s = ((float)Math.Sin(phase) * 0.3f + low * 1.2f) * Env(t, 0.08f, 4f) + Sin(45f, t) * Hit(t, 0.05f, 9f) * 0.6f;
                        break;
                    }
                    case SynthSound.FocusOut:
                    {
                        // Saída do Foco: sopro que sobe (o mundo "volta").
                        float f = 120f + t * 1400f;
                        phase += 2 * Math.PI * f / Rate;
                        low += (noise - low) * 0.12f;
                        s = ((float)Math.Sin(phase) * 0.22f + low * 1.1f) * Env(t, 0.25f, 6f);
                        break;
                    }
                    case SynthSound.KillThump:
                    {
                        // Confirmação de abate: baque grave curto.
                        float f = 110f - t * 120f;
                        phase += 2 * Math.PI * Math.Max(35f, f) / Rate;
                        s = (float)Math.Sin(phase) * Hit(t, 0f, 9f) * 0.9f;
                        break;
                    }
                    case SynthSound.DryClick:
                    {
                        s = (noise * 0.4f + Sin(2400f, t) * 0.5f) * Hit(t, 0f, 160f);
                        break;
                    }
                    case SynthSound.WaterDrip:
                    {
                        float f = 900f + t * 5000f;
                        phase += 2 * Math.PI * f / Rate;
                        s = (float)Math.Sin(phase) * Hit(t, 0f, 35f) * 0.5f;
                        break;
                    }
                    case SynthSound.BodyFall:
                    {
                        low += (noise - low) * 0.05f;
                        float e = Hit(t, 0f, 14f) + 0.5f * Hit(t, 0.12f, 18f);
                        s = (low * 2.5f + Sin(60f, t) * 0.5f) * e;
                        break;
                    }
                    case SynthSound.FogHorn:
                    {
                        // Buzina de navio no porto: duas notas graves com sopro, entra e sai devagar.
                        float f = 73.4f - variant * 4f;
                        low += (noise - low) * 0.03f;
                        float e = Swell(t, 5f, 0.5f, 1.6f);
                        s = (Sin(f, t) * 0.5f + Sin(f * 1.498f, t) * 0.25f + Sin(f * 2.003f, t) * 0.22f
                             + Sin(f * 3.01f, t) * 0.1f + low * 0.7f) * e;
                        break;
                    }
                    case SynthSound.DistantSiren:
                    {
                        // Sirene a quarteirões daqui: sobe e desce, passa e vai embora.
                        float f = 560f + 210f * (float)Math.Sin(2 * Math.PI * (0.28f + variant * 0.05f) * t - 1.2f);
                        phase += 2 * Math.PI * f / Rate;
                        s = ((float)Math.Sin(phase) * 0.7f + (float)Math.Sin(phase * 2) * 0.12f) * Swell(t, 7f, 2.4f, 3f);
                        break;
                    }
                    case SynthSound.TrainRumble:
                    {
                        // Trem elevado: ronco grave com a batida dupla dos trilhos.
                        low += (noise - low) * 0.012f;
                        band += (noise - band) * 0.09f;
                        float beat = (t * (1.5f + variant * 0.1f)) % 1f;
                        float clack = Hit(beat, 0f, 22f) + 0.7f * Hit(beat, 0.2f, 22f);
                        s = (low * 5.5f + band * clack * 0.8f) * Swell(t, 8f, 2.6f, 3.2f);
                        break;
                    }
                    case SynthSound.MetalGroan:
                    {
                        // Chapa e viga cedendo no vento: parciais graves que escorregam de tom.
                        float f = 96f + variant * 13f + 9f * (float)Math.Sin(t * 1.9f);
                        phase += 2 * Math.PI * f / Rate;
                        low += (noise - low) * 0.05f;
                        s = ((float)Math.Sin(phase) * 0.45f + (float)Math.Sin(phase * 2.71) * 0.3f
                             + (float)Math.Sin(phase * 4.13) * 0.14f + low * 0.5f) * Swell(t, 3f, 0.7f, 1.3f);
                        break;
                    }
                    default:
                        s = 0f;
                        break;
                }

                // Rampa de 3 ms no fim: corta sem estalo.
                float tail = (count - i) / (Rate * 0.003f);
                if (tail < 1f) s *= tail;
                data[i] = Clamp(s);
            }
            Normalize(data, 0.92f);
            return data;
        }

        /// <summary>Ajusta o pico para <paramref name="peak"/> (som silencioso fica silencioso).</summary>
        public static void Normalize(float[] data, float peak)
        {
            float max = 0f;
            foreach (var v in data) max = Math.Max(max, Math.Abs(v));
            if (max < 1e-5f) return;
            float k = peak / max;
            for (int i = 0; i < data.Length; i++) data[i] = Clamp(data[i] * k);
        }

        private static float Sin(float f, float t) => (float)Math.Sin(2 * Math.PI * f * t);
        /// <summary>Entra em <paramref name="attack"/> s, segura e some nos últimos <paramref name="release"/> s.</summary>
        private static float Swell(float t, float length, float attack, float release)
        {
            float k = Math.Min(1f, Math.Min(t / attack, (length - t) / release));
            return k <= 0f ? 0f : k * k * (3f - 2f * k);
        }

        private static float Saw(float f, float t) { double x = f * t; return (float)(2 * (x - Math.Floor(x + 0.5))); }
        private static float Env(float t, float attack, float decay) => EffectsMath.Envelope(t, attack, decay);
        private static float Hit(float t, float start, float decay) => t < start ? 0f : (float)Math.Exp(-(t - start) * decay);
        private static float Clamp(float v) => v < -1f ? -1f : v > 1f ? 1f : v;
    }
}
