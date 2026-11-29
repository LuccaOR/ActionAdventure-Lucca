using System;

namespace SlimeHunter.Audio
{
    /// <summary>
    /// Sintetizador simples (só matemática, pode rodar fora da thread principal): gera os sons e as músicas do jogo
    /// direto em amostras float — o projeto não tem nenhum arquivo de áudio.
    /// </summary>
    public static class Synth
    {
        public const int Rate = 22050;
        const float TwoPi = (float)(Math.PI * 2.0);

        public enum Wave { Sine, Triangle, Square, Saw, Noise }

        public static float[] Buffer(float seconds) => new float[Math.Max(1, (int)(seconds * Rate))];

        public static float Osc(Wave w, float phase, Random rng)
        {
            float p = phase - (float)Math.Floor(phase);
            switch (w)
            {
                case Wave.Sine: return (float)Math.Sin(p * TwoPi);
                case Wave.Triangle: return 1f - 4f * Math.Abs(p - 0.5f);
                case Wave.Square: return p < 0.5f ? 0.6f : -0.6f;
                case Wave.Saw: return (2f * p - 1f) * 0.7f;
                default: return (float)(rng.NextDouble() * 2.0 - 1.0);
            }
        }

        /// <summary>
        /// Tom com glissando (f0→f1), envelope attack/decay exponencial, vibrato opcional e filtro passa-baixa simples.
        /// </summary>
        public static void Tone(float[] buf, float start, float dur, float f0, float f1, Wave w, float vol,
                                float attack = 0.005f, float vibratoHz = 0f, float vibratoDepth = 0f, float lowpass = 1f, int seed = 1)
        {
            var rng = new Random(seed);
            int s0 = (int)(start * Rate), n = (int)(dur * Rate);
            double phase = 0;
            float lp = 0f;
            for (int i = 0; i < n && s0 + i < buf.Length; i++)
            {
                if (s0 + i < 0) continue;
                float t = i / (float)Rate, k = i / (float)n;
                float f = f0 * (float)Math.Pow(f1 / f0, k);
                if (vibratoHz > 0f) f *= 1f + (float)Math.Sin(t * vibratoHz * TwoPi) * vibratoDepth;
                phase += f / Rate;
                float env = (t < attack ? t / attack : 1f) * (float)Math.Pow(1f - k, 1.6);
                float v = Osc(w, (float)phase, rng) * env * vol;
                lp += (v - lp) * lowpass;
                buf[s0 + i] += lp;
            }
        }

        /// <summary>Ruído com passa-baixa que pode varrer (cut0→cut1, 0..1) e envelope decrescente.</summary>
        public static void Noise(float[] buf, float start, float dur, float vol, float cut0, float cut1, float attack = 0.005f, int seed = 7)
        {
            var rng = new Random(seed);
            int s0 = (int)(start * Rate), n = (int)(dur * Rate);
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < n && s0 + i < buf.Length; i++)
            {
                float t = i / (float)Rate, k = i / (float)n;
                float cut = cut0 + (cut1 - cut0) * k;
                float x = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (x - lp) * cut;
                lp2 += (lp - lp2) * cut;
                float env = (t < attack ? t / attack : 1f) * (float)Math.Pow(1f - k, 2);
                buf[s0 + i] += lp2 * env * vol * 2f;
            }
        }

        /// <summary>Normaliza para o pico pedido e passa um tanh leve (evita estourar).</summary>
        public static float[] Finish(float[] buf, float peak = 0.9f, bool fadeEdges = true)
        {
            float max = 0.0001f;
            foreach (var v in buf) max = Math.Max(max, Math.Abs(v));
            float g = peak / max;
            for (int i = 0; i < buf.Length; i++) buf[i] = (float)Math.Tanh(buf[i] * g * 1.2f) / (float)Math.Tanh(1.2f) * 0.98f;
            if (!fadeEdges) return buf; // músicas em loop: a ponta casa com o começo
            // Fade nas pontas (sem clique).
            int f = Math.Min(64, buf.Length / 4);
            for (int i = 0; i < f; i++) { float a = i / (float)f; buf[i] *= a; buf[buf.Length - 1 - i] *= a; }
            return buf;
        }

        public static float Midi(float note) => 440f * (float)Math.Pow(2.0, (note - 69.0) / 12.0);
    }
}
