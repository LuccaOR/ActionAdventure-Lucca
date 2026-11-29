using System;
using static SlimeHunter.Audio.Synth;

namespace SlimeHunter.Audio
{
    public enum MusicTrack { None, Title, Hub, Cave, Forest, Ruins, Lake, Boss, Ending }
    public enum Ambience { None, Wind, Forest, Cave, Water }

    /// <summary>
    /// Compõe as músicas (loops de 8 compassos) e os sons de ambiente. Cada área tem tom, andamento, progressão
    /// de acordes e "instrumentos" próprios. Puro C#: roda numa thread de fundo.
    /// </summary>
    public static class Composer
    {
        struct Spec
        {
            public float bpm; public int root; public (int deg, bool minor)[] prog; public bool minorScale;
            public float pad, bass, arp, lead, drums; public bool fastBass; public Wave padWave, leadWave; public int seed;
        }

        static Spec SpecFor(MusicTrack t)
        {
            switch (t)
            {
                case MusicTrack.Title: return new Spec { bpm = 84, root = 60, prog = new[] { (0, false), (7, false), (9, true), (5, false) }, pad = 0.5f, bass = 0.4f, arp = 0.6f, lead = 0.3f, drums = 0f, padWave = Wave.Triangle, leadWave = Wave.Sine, seed = 3 };
                case MusicTrack.Hub: return new Spec { bpm = 104, root = 55, prog = new[] { (0, false), (5, false), (0, false), (7, false) }, pad = 0.35f, bass = 0.6f, arp = 0.55f, lead = 0.45f, drums = 0.5f, padWave = Wave.Triangle, leadWave = Wave.Triangle, seed = 11 };
                case MusicTrack.Cave: return new Spec { bpm = 72, root = 57, minorScale = true, prog = new[] { (0, true), (8, false), (3, false), (10, false) }, pad = 0.6f, bass = 0.35f, arp = 0.3f, lead = 0.15f, drums = 0f, padWave = Wave.Sine, leadWave = Wave.Sine, seed = 21 };
                case MusicTrack.Forest: return new Spec { bpm = 92, root = 62, minorScale = true, prog = new[] { (0, true), (5, false), (0, true), (10, false) }, pad = 0.4f, bass = 0.5f, arp = 0.6f, lead = 0.35f, drums = 0.3f, padWave = Wave.Triangle, leadWave = Wave.Sine, seed = 31 };
                case MusicTrack.Ruins: return new Spec { bpm = 88, root = 52, minorScale = true, prog = new[] { (0, true), (1, false), (0, true), (10, false) }, pad = 0.5f, bass = 0.55f, arp = 0.4f, lead = 0.3f, drums = 0.4f, padWave = Wave.Saw, leadWave = Wave.Triangle, seed = 41 };
                case MusicTrack.Lake: return new Spec { bpm = 70, root = 65, prog = new[] { (0, false), (2, false), (9, true), (0, false) }, pad = 0.6f, bass = 0.3f, arp = 0.5f, lead = 0.2f, drums = 0f, padWave = Wave.Sine, leadWave = Wave.Sine, seed = 51 };
                case MusicTrack.Boss: return new Spec { bpm = 140, root = 48, minorScale = true, prog = new[] { (0, true), (8, false), (10, false), (7, false) }, pad = 0.35f, bass = 0.8f, arp = 0.7f, lead = 0.5f, drums = 0.9f, fastBass = true, padWave = Wave.Saw, leadWave = Wave.Square, seed = 61 };
                case MusicTrack.Ending: return new Spec { bpm = 96, root = 60, prog = new[] { (0, false), (7, false), (9, true), (5, false) }, pad = 0.5f, bass = 0.6f, arp = 0.6f, lead = 0.6f, drums = 0.6f, padWave = Wave.Saw, leadWave = Wave.Triangle, seed = 71 };
                default: return new Spec { bpm = 90, root = 60, prog = new[] { (0, false) }, seed = 1 };
            }
        }

        public static float[] Music(MusicTrack track)
        {
            var s = SpecFor(track);
            var rng = new Random(s.seed);
            float beat = 60f / s.bpm, bar = beat * 4f;
            const int bars = 8;
            float total = bars * bar;
            var buf = Buffer(total + 2.5f); // cauda: dobrada de volta no começo (loop sem emenda)
            int[] scale = s.minorScale ? new[] { 0, 3, 5, 7, 10 } : new[] { 0, 2, 4, 7, 9 };

            // Melodia: um motivo de 2 compassos repetido com variação na segunda metade.
            var motif = new int[8];
            for (int i = 0; i < motif.Length; i++) motif[i] = rng.Next(-1, 6); // -1 = pausa

            for (int b = 0; b < bars; b++)
            {
                var (deg, minor) = s.prog[b % s.prog.Length];
                int chordRoot = s.root + deg;
                int[] chord = { 0, minor ? 3 : 4, 7 };
                float t0 = b * bar;

                // Pad: acorde sustentado com ataque lento.
                if (s.pad > 0f)
                    foreach (int c in chord)
                        Sustain(buf, t0, bar * 1.02f, Midi(chordRoot + c), s.padWave, s.pad * 0.16f, bar * 0.25f, bar * 0.3f, 0.08f);

                // Baixo.
                if (s.bass > 0f)
                {
                    int steps = s.fastBass ? 8 : 2;
                    for (int k = 0; k < steps; k++)
                    {
                        float bt = t0 + k * (bar / steps);
                        int n = chordRoot - 24 + (s.fastBass && k % 4 == 3 ? 7 : 0);
                        Tone(buf, bt, bar / steps * 0.95f, Midi(n), Midi(n), Wave.Triangle, s.bass * 0.55f, 0.004f, 0, 0, 0.5f);
                    }
                }

                // Arpejo "gosmento" (bloop): colcheias nas notas do acorde.
                if (s.arp > 0f)
                    for (int k = 0; k < 8; k++)
                    {
                        if (rng.NextDouble() > 0.35 + s.arp * 0.6) continue;
                        int n = chordRoot + 12 + chord[(k + b) % 3] + (k % 4 == 3 ? 12 : 0);
                        float f = Midi(n);
                        Tone(buf, t0 + k * beat * 0.5f, beat * 0.45f, f * 0.98f, f, Wave.Sine, s.arp * 0.22f, 0.003f, 0, 0, 0.6f, b * 8 + k);
                    }

                // Melodia (escala pentatônica).
                if (s.lead > 0f && b % 4 != 3)
                    for (int k = 0; k < 4; k++)
                    {
                        int m = motif[(b % 2) * 4 + k];
                        if (m < 0) continue;
                        if (b >= 4 && k == 3) m = (m + 2) % 6; // variação
                        int n = s.root + 12 + scale[m % 5] + (m >= 5 ? 12 : 0);
                        Tone(buf, t0 + k * beat, beat * 0.9f, Midi(n), Midi(n), s.leadWave, s.lead * 0.2f, 0.01f, 5.5f, 0.012f, 0.35f);
                    }

                // Bateria.
                if (s.drums > 0f)
                    for (int k = 0; k < 8; k++)
                    {
                        float dt = t0 + k * beat * 0.5f;
                        bool kick = k == 0 || k == 4 || (s.drums > 0.8f && (k == 2 || k == 6));
                        if (kick) Tone(buf, dt, 0.18f, 130, 45, Wave.Sine, s.drums * 0.9f);
                        if (k == 2 || k == 6) Noise(buf, dt, 0.14f, s.drums * 0.35f, 0.45f, 0.2f, 0.001f, b * 31 + k);
                        Noise(buf, dt, 0.035f, s.drums * 0.12f, 0.95f, 0.9f, 0.001f, b * 17 + k);
                    }
            }
            return Fold(buf, total);
        }

        public static float[] Ambient(Ambience a)
        {
            const float len = 12f;
            var buf = Buffer(len + 2f);
            var rng = new Random((int)a * 97 + 5);
            int n = (int)(len * Rate);
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < buf.Length; i++)
            {
                float t = i / (float)Rate;
                float x = (float)(rng.NextDouble() * 2 - 1);
                // Fase do vento casada com o loop (seno de período = len).
                float swell = 0.6f + 0.4f * (float)Math.Sin(t / len * Math.PI * 2 * 2);
                float cut = a == Ambience.Water ? 0.12f : a == Ambience.Cave ? 0.015f : 0.03f;
                lp += (x - lp) * cut; lp2 += (lp - lp2) * cut;
                float vol = a == Ambience.Cave ? 0.5f : a == Ambience.Forest ? 0.35f : a == Ambience.Water ? 0.3f : 0.6f;
                buf[i] += lp2 * swell * vol * 4f;
            }
            int events = a == Ambience.Forest ? 7 : a == Ambience.Cave ? 6 : a == Ambience.Water ? 10 : 0;
            for (int e = 0; e < events; e++)
            {
                float at = (float)rng.NextDouble() * len;
                if (a == Ambience.Forest)
                {   // passarinhos: dois ou três piados
                    float f = 2200 + (float)rng.NextDouble() * 1400;
                    for (int c = 0; c < 2 + rng.Next(2); c++) Tone(buf, at + c * 0.12f, 0.09f, f, f * 1.35f, Wave.Sine, 0.18f, 0.005f, 40f, 0.05f);
                }
                else if (a == Ambience.Cave)
                {   // gotas com eco
                    float f = 900 + (float)rng.NextDouble() * 700;
                    Tone(buf, at, 0.08f, f, f * 0.45f, Wave.Sine, 0.35f);
                    Tone(buf, at + 0.18f, 0.08f, f, f * 0.45f, Wave.Sine, 0.12f);
                }
                else if (a == Ambience.Water)
                {   // bolhas
                    float f = 280 + (float)rng.NextDouble() * 300;
                    Tone(buf, at, 0.07f, f, f * 2.2f, Wave.Sine, 0.18f);
                }
            }
            return Fold(buf, len);
        }

        /// <summary>Nota sustentada (pad) com ataque/release suaves e passa-baixa.</summary>
        static void Sustain(float[] buf, float start, float dur, float freq, Wave w, float vol, float attack, float release, float lowpass)
        {
            var rng = new Random(1);
            int s0 = (int)(start * Rate), n = (int)(dur * Rate);
            double phase = 0, phase2 = 0;
            float lp = 0f;
            for (int i = 0; i < n && s0 + i < buf.Length; i++)
            {
                float t = i / (float)Rate;
                float env = Math.Min(1f, t / attack) * Math.Min(1f, (dur - t) / release);
                phase += freq / Rate;
                phase2 += freq * 1.004f / Rate; // leve desafinação: coro
                float v = (Osc(w, (float)phase, rng) + Osc(w, (float)phase2, rng)) * 0.5f * env * vol;
                lp += (v - lp) * lowpass;
                buf[s0 + i] += lp;
            }
        }

        /// <summary>Soma a cauda (depois de 'loopSeconds') no começo: o loop fica sem emenda.</summary>
        static float[] Fold(float[] buf, float loopSeconds)
        {
            int n = (int)(loopSeconds * Rate);
            var outBuf = new float[n];
            Array.Copy(buf, outBuf, n);
            for (int i = n; i < buf.Length; i++) outBuf[(i - n) % n] += buf[i];
            return Finish(outBuf, 0.8f, false);
        }
    }
}
