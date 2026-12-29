using System;

namespace Ecos.Audio
{
    public enum ScoreLayer { Pad, Piano, Pulse }

    /// <summary>
    /// Trilha original do jogo, composta e tocada em código (sem arquivo nem licença de terceiros): oito
    /// compassos lentos em ré menor, em três camadas do mesmo tamanho que tocam juntas e emendam sem corte.
    /// </summary>
    public static class NoirScoreSynth
    {
        public const int Rate = 22050;
        public const int Bars = 8;
        public const float BarSeconds = 4f; // 60 bpm, 4/4
        public const int Samples = (int)(Rate * BarSeconds) * Bars;

        // Um acorde a cada dois compassos: Dm(add9), Bb(maj7), Gm(add9), A7(b9). Notas em MIDI.
        private static readonly int[][] Chords =
        {
            new[] { 38, 50, 57, 64, 65 },
            new[] { 34, 50, 53, 57, 65 },
            new[] { 31, 50, 55, 57, 62 },
            new[] { 33, 49, 55, 58, 64 },
        };

        // Frases soltas do piano: (tempo em segundos, nota MIDI, força). Silêncio também é nota.
        private static readonly (float at, int note, float force)[] Melody =
        {
            (0f, 74, 0.8f), (1.5f, 77, 0.5f), (2f, 76, 0.65f), (5f, 69, 0.55f),
            (8f, 74, 0.7f), (9.5f, 72, 0.5f), (10f, 70, 0.65f), (13f, 65, 0.5f), (14f, 69, 0.4f),
            (16f, 70, 0.75f), (17.5f, 69, 0.5f), (18f, 67, 0.65f), (21f, 62, 0.55f),
            (24f, 73, 0.75f), (25.5f, 70, 0.5f), (26f, 69, 0.65f), (29f, 64, 0.5f), (30f, 61, 0.45f),
        };

        public static float[] Generate(ScoreLayer layer)
        {
            var data = new float[Samples];
            switch (layer)
            {
                case ScoreLayer.Pad: Pad(data); break;
                case ScoreLayer.Piano: Piano(data); break;
                default: Pulse(data); break;
            }
            Normalize(data, 0.8f);
            return data;
        }

        /// <summary>Frequência da nota MIDI (69 = lá 440).</summary>
        public static double Pitch(int midi) => 440.0 * Math.Pow(2.0, (midi - 69) / 12.0);

        // Cordas graves: cada nota são dois osciladores quase afinados, com entrada e saída de 2 s.
        private static void Pad(float[] data)
        {
            float length = BarSeconds * 2f + 2f; // sobra sobre o acorde seguinte
            for (int c = 0; c < Chords.Length; c++)
                for (int n = 0; n < Chords[c].Length; n++)
                {
                    double f = Pitch(Chords[c][n]);
                    float gain = n == 0 ? 0.5f : 0.22f;
                    Note(data, c * BarSeconds * 2f, length, f * 0.9985, gain, 2f, 2f, 0f, 0.35f, 0.16f);
                    Note(data, c * BarSeconds * 2f, length, f * 1.0017, gain, 2f, 2f, 0f, 0.3f, 0.1f);
                }
        }

        // Piano de bar fechado: ataque curto, queda longa, com eco do salão vazio.
        private static void Piano(float[] data)
        {
            foreach (var (at, note, force) in Melody)
            {
                double f = Pitch(note);
                for (int echo = 0; echo < 4; echo++)
                {
                    float k = force * (float)Math.Pow(0.42, echo);
                    Note(data, at + echo * 0.38f, 4.5f, f, k * 0.6f, 0.006f, 1f, 1.3f + echo * 0.3f, 0.4f / (1 + echo), 0.18f / (1 + echo));
                }
            }
            for (int c = 0; c < Chords.Length; c++) // mão esquerda, só a fundamental
                Note(data, c * BarSeconds * 2f, 6f, Pitch(Chords[c][0] + 12), 0.4f, 0.008f, 1f, 0.8f, 0.45f, 0.2f);
        }

        // Perigo: baque de coração em cada tempo e contrabaixo em colcheias na fundamental.
        private static void Pulse(float[] data)
        {
            int beats = Bars * 4;
            for (int b = 0; b < beats; b++)
            {
                int root = Chords[b / 8][0] + (Chords[b / 8][0] < 34 ? 12 : 0);
                Thump(data, b, 0.95f);
                Thump(data, b + 0.27f, 0.45f);
                for (int e = 0; e < 2; e++)
                {
                    int note = root + (b % 8 == 7 && e == 1 ? 1 : 0); // meio-tom acima antes da virada
                    Note(data, b + e * 0.5f, 0.42f, Pitch(note), e == 0 ? 0.4f : 0.28f, 0.01f, 0.08f, 4f, 0.5f, 0.28f);
                }
            }
        }

        /// <summary>
        /// Soma uma nota com 2.º e 3.º harmônicos. O que passar do fim volta no começo: é isso que faz o laço
        /// emendar sem estalo.
        /// </summary>
        private static void Note(float[] data, float start, float length, double frequency, float gain,
            float attack, float release, float decay, float second, float third)
        {
            int from = (int)(start * Rate), count = (int)(length * Rate);
            double w = 2 * Math.PI * frequency / Rate;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                float env = Math.Min(1f, Math.Min(t / attack, (length - t) / release));
                if (env <= 0f) continue;
                env = env * env * (3f - 2f * env) * (decay > 0f ? (float)Math.Exp(-t * decay) : 1f);
                double p = w * i;
                data[(from + i) % data.Length] += gain * env *
                    (float)(Math.Sin(p) + second * Math.Sin(2 * p) + third * Math.Sin(3 * p));
            }
        }

        private static void Thump(float[] data, float start, float gain)
        {
            int from = (int)(start * Rate), count = Rate / 3;
            double phase = 0;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                phase += 2 * Math.PI * (44.0 + 46.0 * Math.Exp(-t * 28.0)) / Rate;
                data[(from + i) % data.Length] += gain * (float)(Math.Sin(phase) * Math.Exp(-t * 13.0)) * Math.Min(1f, (count - i) / 400f);
            }
        }

        private static void Normalize(float[] data, float peak)
        {
            float max = 1e-6f;
            foreach (float v in data) max = Math.Max(max, Math.Abs(v));
            for (int i = 0; i < data.Length; i++) data[i] *= peak / max;
        }
    }
}
