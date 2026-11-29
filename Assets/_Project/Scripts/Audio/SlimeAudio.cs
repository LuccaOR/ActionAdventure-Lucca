using System.Collections.Generic;
using UnityEngine;
using static SlimeHunter.Audio.Synth;

namespace SlimeHunter.Audio
{
    /// <summary>
    /// Efeitos sonoros sintetizados (gosmentos): SlimeAudio.Play(SlimeAudio.Sfx.Jump, posição).
    /// Sem posição = som "do próprio jogador" (2D). Cada som é gerado uma vez e reaproveitado.
    /// </summary>
    public static class SlimeAudio
    {
        public enum Sfx
        {
            Hop, Jump, DoubleJump, Land, Dash, Shoot, ShootCharged, Hurt, EnemyHit, Splat, Absorb, Slam,
            Explosion, Pickup, Save, Portal, Door, Confirm, Roar, Spit, LifeLost, Count
        }

        public static float Volume = 0.8f;

        static AudioClip[] clips;
        static AudioSource[] pool;
        static int next;
        static GameObject host;
        static readonly Dictionary<Sfx, float> lastPlayed = new Dictionary<Sfx, float>();

        /// <summary>Quantos sons tocaram (testes).</summary>
        public static int Played { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { pool = null; host = null; next = 0; Played = 0; lastPlayed.Clear(); }

        public static void Play(Sfx s, Vector3? position = null, float volume = 1f, float pitch = 1f)
        {
            if (!Application.isPlaying) return;
            // Mesmo som duas vezes no mesmo instante (ex.: 7 projéteis do Rei) soa como um só.
            if (lastPlayed.TryGetValue(s, out float t) && Time.unscaledTime - t < 0.03f) return;
            lastPlayed[s] = Time.unscaledTime;

            EnsurePool();
            var src = pool[next];
            next = (next + 1) % pool.Length;
            src.transform.position = position ?? Vector3.zero;
            src.spatialBlend = position.HasValue ? 1f : 0f;
            src.pitch = pitch * Random.Range(0.94f, 1.06f);
            src.volume = volume * Volume;
            src.clip = Clip(s);
            src.Play();
            Played++;
        }

        static void EnsurePool()
        {
            if (host != null) return;
            host = new GameObject("SlimeAudio (efeitos)");
            Object.DontDestroyOnLoad(host);
            pool = new AudioSource[20];
            for (int i = 0; i < pool.Length; i++)
            {
                var go = new GameObject("Voz " + i);
                go.transform.SetParent(host.transform, false);
                var a = go.AddComponent<AudioSource>();
                a.playOnAwake = false;
                a.rolloffMode = AudioRolloffMode.Linear;
                a.minDistance = 3f;
                a.maxDistance = 45f;
                a.dopplerLevel = 0f;
                pool[i] = a;
            }
        }

        static AudioClip Clip(Sfx s)
        {
            if (clips == null) clips = new AudioClip[(int)Sfx.Count];
            int i = (int)s;
            if (clips[i] == null)
            {
                var data = Make(s);
                clips[i] = AudioClip.Create("Sfx_" + s, data.Length, 1, Rate, false);
                clips[i].SetData(data, 0);
            }
            return clips[i];
        }

        /// <summary>A "receita" de cada som.</summary>
        public static float[] Make(Sfx s)
        {
            float[] b;
            switch (s)
            {
                case Sfx.Hop:
                    b = Buffer(0.1f); Tone(b, 0, 0.09f, 260, 470, Wave.Sine, 0.6f); return Finish(b, 0.35f);
                case Sfx.Jump:
                    b = Buffer(0.2f); Tone(b, 0, 0.18f, 240, 680, Wave.Sine, 0.8f, 0.005f, 30f, 0.04f);
                    Tone(b, 0, 0.12f, 480, 1300, Wave.Triangle, 0.2f); return Finish(b, 0.6f);
                case Sfx.DoubleJump:
                    b = Buffer(0.25f); Tone(b, 0, 0.1f, 450, 900, Wave.Sine, 0.7f); Tone(b, 0.08f, 0.14f, 600, 1300, Wave.Sine, 0.7f);
                    return Finish(b, 0.6f);
                case Sfx.Land:
                    b = Buffer(0.2f); Tone(b, 0, 0.16f, 160, 60, Wave.Sine, 1f); Noise(b, 0, 0.1f, 0.5f, 0.15f, 0.05f);
                    return Finish(b, 0.6f);
                case Sfx.Dash:
                    b = Buffer(0.3f); Noise(b, 0, 0.28f, 1f, 0.05f, 0.5f, 0.04f); Tone(b, 0, 0.2f, 300, 900, Wave.Sine, 0.25f);
                    return Finish(b, 0.55f);
                case Sfx.Shoot:
                    b = Buffer(0.14f); Tone(b, 0, 0.12f, 820, 260, Wave.Sine, 0.9f); Tone(b, 0, 0.05f, 1600, 600, Wave.Square, 0.15f);
                    return Finish(b, 0.5f);
                case Sfx.ShootCharged:
                    b = Buffer(0.4f); Tone(b, 0, 0.35f, 520, 120, Wave.Sine, 1f, 0.005f, 18f, 0.06f); Noise(b, 0, 0.25f, 0.6f, 0.3f, 0.05f);
                    return Finish(b, 0.75f);
                case Sfx.Hurt:
                    b = Buffer(0.3f); Tone(b, 0, 0.26f, 320, 170, Wave.Square, 0.6f, 0.005f, 22f, 0.08f, 0.35f); Noise(b, 0, 0.1f, 0.4f, 0.4f, 0.1f);
                    return Finish(b, 0.7f);
                case Sfx.EnemyHit:
                    b = Buffer(0.16f); Noise(b, 0, 0.12f, 0.7f, 0.5f, 0.1f); Tone(b, 0, 0.12f, 520, 260, Wave.Sine, 0.6f);
                    return Finish(b, 0.5f);
                case Sfx.Splat:
                    b = Buffer(0.45f); Noise(b, 0, 0.4f, 1f, 0.35f, 0.03f); Tone(b, 0, 0.3f, 240, 70, Wave.Sine, 0.8f, 0.002f, 25f, 0.1f);
                    return Finish(b, 0.75f);
                case Sfx.Absorb:
                    b = Buffer(0.7f); Tone(b, 0, 0.65f, 180, 900, Wave.Sine, 0.9f, 0.05f, 16f, 0.12f); Noise(b, 0, 0.6f, 0.25f, 0.05f, 0.3f, 0.1f);
                    return Finish(b, 0.6f);
                case Sfx.Slam:
                    b = Buffer(0.7f); Tone(b, 0, 0.6f, 110, 38, Wave.Sine, 1f); Noise(b, 0, 0.4f, 0.8f, 0.2f, 0.02f);
                    Tone(b, 0.02f, 0.25f, 400, 120, Wave.Sine, 0.4f, 0.002f, 20f, 0.1f); return Finish(b, 0.9f);
                case Sfx.Explosion:
                    b = Buffer(1.1f); Noise(b, 0, 1.05f, 1f, 0.3f, 0.01f); Tone(b, 0, 0.8f, 90, 30, Wave.Sine, 1f);
                    Tone(b, 0.05f, 0.5f, 300, 90, Wave.Sine, 0.5f, 0.002f, 15f, 0.15f); return Finish(b, 0.95f);
                case Sfx.Pickup:
                    b = Buffer(0.5f); float[] arp = { 72, 76, 79, 84 };
                    for (int k = 0; k < arp.Length; k++) Tone(b, k * 0.07f, 0.25f, Midi(arp[k]), Midi(arp[k]), Wave.Triangle, 0.6f);
                    return Finish(b, 0.6f);
                case Sfx.Save:
                    b = Buffer(1.1f); float[] up = { 67, 71, 74, 79, 83 };
                    for (int k = 0; k < up.Length; k++) Tone(b, k * 0.09f, 0.7f, Midi(up[k]), Midi(up[k]), Wave.Sine, 0.5f, 0.01f, 5f, 0.01f);
                    return Finish(b, 0.6f);
                case Sfx.Portal:
                    b = Buffer(0.9f); Tone(b, 0, 0.85f, 200, 1100, Wave.Sine, 0.8f, 0.05f, 9f, 0.08f); Noise(b, 0, 0.8f, 0.3f, 0.02f, 0.4f, 0.2f);
                    return Finish(b, 0.65f);
                case Sfx.Door:
                    b = Buffer(0.8f); Noise(b, 0, 0.75f, 1f, 0.04f, 0.02f, 0.05f); Tone(b, 0, 0.7f, 75, 55, Wave.Triangle, 0.6f, 0.05f);
                    return Finish(b, 0.6f);
                case Sfx.Confirm:
                    b = Buffer(0.35f); Tone(b, 0, 0.15f, Midi(72), Midi(72), Wave.Triangle, 0.6f); Tone(b, 0.1f, 0.22f, Midi(79), Midi(79), Wave.Triangle, 0.6f);
                    return Finish(b, 0.55f);
                case Sfx.Roar:
                    b = Buffer(1.3f); Tone(b, 0, 1.25f, 120, 70, Wave.Saw, 0.8f, 0.08f, 7f, 0.12f, 0.15f); Noise(b, 0, 1.1f, 0.5f, 0.08f, 0.03f, 0.1f);
                    Tone(b, 0, 1.2f, 61, 40, Wave.Sine, 0.7f, 0.08f); return Finish(b, 0.9f);
                case Sfx.Spit:
                    b = Buffer(0.25f); Noise(b, 0, 0.12f, 0.8f, 0.6f, 0.2f); Tone(b, 0.02f, 0.18f, 650, 220, Wave.Sine, 0.7f);
                    return Finish(b, 0.6f);
                case Sfx.LifeLost:
                    b = Buffer(0.9f); float[] down = { 67, 63, 60, 55 };
                    for (int k = 0; k < down.Length; k++) Tone(b, k * 0.15f, 0.3f, Midi(down[k]), Midi(down[k]) * 0.97f, Wave.Square, 0.4f, 0.005f, 6f, 0.02f, 0.3f);
                    return Finish(b, 0.65f);
                default:
                    return Buffer(0.05f);
            }
        }
    }
}
