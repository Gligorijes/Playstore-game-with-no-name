using System;
using UnityEngine;

namespace BoomChain.View
{
    /// <summary>
    /// All sounds are synthesised at startup: no audio assets are shipped. Every hit ticks, every
    /// burst is a little thump-pop whose pitch climbs with each cascade wave (and with each burst
    /// inside a level), so a chain reaction is audible as a rising run.
    /// </summary>
    public sealed class ProcAudio
    {
        private const int Rate = 44100;
        private readonly AudioSource _source;
        private readonly AudioSource _musicPad;
        private readonly AudioSource _musicSpark;
        private readonly AudioClip _tick, _burst, _chain, _win, _fail, _hint, _pad, _spark;
        private float _padTarget = 0.075f;
        private float _sparkTarget;
        private float _sparkPitch = 1f;
        private int _streak;

        /// <summary>When muted every Play call is ignored and the current one-shot is stopped.</summary>
        public bool Muted { get; private set; }
        public bool MusicActive { get { return !Muted && _musicPad != null && _musicPad.isPlaying; } }
        public float StreakLayerTarget { get { return _sparkTarget; } }
        public int Streak { get { return _streak; } }

        public ProcAudio(GameObject host)
        {
            _source = host.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.loop = false;
            _source.spatialBlend = 0f;
            _source.volume = 0.9f;

            _musicPad = host.AddComponent<AudioSource>();
            _musicPad.playOnAwake = false;
            _musicPad.loop = true;
            _musicPad.spatialBlend = 0f;
            _musicPad.volume = 0f;

            _musicSpark = host.AddComponent<AudioSource>();
            _musicSpark.playOnAwake = false;
            _musicSpark.loop = true;
            _musicSpark.spatialBlend = 0f;
            _musicSpark.volume = 0f;

            _tick = Make("bc_tick", 0.050f, TickWave);
            _burst = Make("bc_burst", 0.280f, BurstWave);
            _chain = Make("bc_chain", 0.320f, ChainWave);
            _win = Make("bc_win", 0.640f, WinWave);
            _fail = Make("bc_fail", 0.420f, FailWave);
            _hint = Make("bc_hint", 0.200f, HintWave);

            // Seamless 8-second procedural loops: a quiet chord pad and a higher arpeggio layer that
            // fades in while a STREAK is running (so a hot run sounds different from a fresh board).
            _pad = MakeLoop("bc_pad", 8f, PadWave);
            _spark = MakeLoop("bc_spark", 8f, SparkLayerWave);
        }

        /// <summary>
        /// Updates the streak music layer: silent without a streak, a brighter and slightly faster
        /// arpeggio layer as the streak grows (and the pad a touch louder from ×4 on).
        /// </summary>
        public void SetStreak(int streak)
        {
            _streak = Mathf.Max(0, streak);
            _sparkTarget = _streak <= 0 ? 0f : Mathf.Lerp(0.040f, 0.105f, Mathf.Clamp01((_streak - 1) / 4f));
            _sparkPitch = 1f + 0.025f * Mathf.Min(_streak, 6);
            _padTarget = _streak >= 3 ? 0.095f : 0.075f;
        }

        /// <summary>Fades the music layers smoothly; called every frame by the app (unscaled time).</summary>
        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            if (!Muted && _musicPad != null && !_musicPad.isPlaying) StartMusic();
            if (_musicPad != null)
            {
                _musicPad.volume = Mathf.MoveTowards(_musicPad.volume, Muted ? 0f : _padTarget, dt * 0.10f);
            }
            if (_musicSpark != null)
            {
                _musicSpark.volume = Mathf.MoveTowards(_musicSpark.volume, Muted ? 0f : _sparkTarget, dt * 0.08f);
                _musicSpark.pitch = Mathf.MoveTowards(_musicSpark.pitch, _sparkPitch, dt * 0.25f);
            }
        }

        private void StartMusic()
        {
            if (Muted) return;
            if (_musicPad != null && _pad != null && !_musicPad.isPlaying)
            {
                _musicPad.clip = _pad;
                _musicPad.loop = true;
                _musicPad.volume = 0f;
                _musicPad.Play();
            }
            if (_musicSpark != null && _spark != null && !_musicSpark.isPlaying)
            {
                _musicSpark.clip = _spark;
                _musicSpark.loop = true;
                _musicSpark.volume = 0f;
                _musicSpark.pitch = 1f;
                _musicSpark.Play();
            }
        }

        /// <summary>Small tick for a hit; `remaining` 1..3, lower remaining = a little higher.</summary>
        public void Tick(int remaining) { Play(_tick, 0.40f, 1f + 0.10f * (3 - Mathf.Clamp(remaining, 1, 3))); }
        public void Click() { Play(_tick, 0.35f, 0.9f); }

        /// <summary>Burst of a cascade wave: wave 0 is the tapped gem, each further wave is higher.</summary>
        public void Burst(int wave, int burstsInWave, bool bomb = false)
        {
            float volume = Mathf.Min(0.88f, 0.58f + 0.05f * burstsInWave + (bomb ? 0.12f : 0f));
            float pitch = 1f + 0.075f * Mathf.Min(wave, 9) - (bomb ? 0.14f : 0f);
            Play(_burst, volume, pitch);
        }

        public void Chain() { Play(_chain, 0.70f, 1f); }
        public void Win() { Play(_win, 0.72f, 1f); }
        public void Fail() { Play(_fail, 0.68f, 1f); }
        public void Hint() { Play(_hint, 0.48f, 1f); }

        public void SetMuted(bool muted)
        {
            Muted = muted;
            if (muted)
            {
                if (_source != null) _source.Stop();
                if (_musicPad != null) _musicPad.Stop();
                if (_musicSpark != null) _musicSpark.Stop();
                return;
            }
            StartMusic();
        }

        private void Play(AudioClip clip, float volume, float pitch)
        {
            if (Muted || clip == null || _source == null) return;
            _source.pitch = Mathf.Clamp(pitch, 0.5f, 2.6f);
            _source.PlayOneShot(clip, volume);
        }

        private static AudioClip Make(string name, float seconds, Func<float, float> wave)
        {
            int n = Mathf.Max(1, (int)(seconds * Rate));
            float[] data = new float[n];
            float peak = 0.0001f;
            for (int i = 0; i < n; i++)
            {
                float v = wave((float)i / Rate);
                data[i] = v;
                float a = Mathf.Abs(v);
                if (a > peak) peak = a;
            }
            float gain = 0.82f / peak;
            int edge = Mathf.Min(96, n / 4);
            for (int i = 0; i < n; i++)
            {
                float fade = 1f;
                if (i < edge) fade = (float)i / edge;
                else if (i > n - 1 - edge) fade = (float)(n - 1 - i) / edge;
                data[i] *= gain * fade;
            }
            AudioClip clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // 0.05 s: bright little "tk" for a hit.
        private static float TickWave(float t)
        {
            float p = 2f * Mathf.PI * (1500f * t - 6000f * t * t);
            float env = Mathf.Exp(-t * 62f);
            return env * (Mathf.Sin(p) + 0.35f * Mathf.Sin(2f * p));
        }

        // 0.28 s: low thump + rising pop + a breath of noise = a small explosion.
        private static float BurstWave(float t)
        {
            float thumpPhase = 2f * Mathf.PI * (150f * t - 140f * t * t);
            float thump = Mathf.Sin(thumpPhase) * Mathf.Exp(-t * 19f);

            float popPhase = 2f * Mathf.PI * (430f * t + 1100f * t * t);
            float popEnv = (1f - Mathf.Exp(-t * 320f)) * Mathf.Exp(-t * 13f);
            float pop = popEnv * (Mathf.Sin(popPhase) + 0.3f * Mathf.Sin(2f * popPhase));

            float crackle = Noise((int)(t * Rate)) * Mathf.Exp(-t * 48f) * 0.30f;
            return 0.85f * thump + 0.55f * pop + crackle;
        }

        // 0.32 s: quick rising three-note sparkle for a chain banner (3+ gems in one tap).
        private static float ChainWave(float t)
        {
            float[] notes = { 659.25f, 830.61f, 987.77f };
            float v = 0f;
            for (int k = 0; k < notes.Length; k++)
            {
                float local = t - k * 0.065f;
                if (local < 0f) continue;
                float env = (1f - Mathf.Exp(-local * 340f)) * Mathf.Exp(-local * 11f);
                float p = 2f * Mathf.PI * notes[k] * local;
                v += env * (Mathf.Sin(p) + 0.3f * Mathf.Sin(2f * p));
            }
            return v * 0.4f;
        }

        // 0.64 s: four-note arpeggio when a level is cleared.
        private static float WinWave(float t)
        {
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.50f };
            float v = 0f;
            for (int k = 0; k < notes.Length; k++)
            {
                float local = t - k * 0.105f;
                if (local < 0f) continue;
                float env = (1f - Mathf.Exp(-local * 320f)) * Mathf.Exp(-local * 9.5f);
                float p = 2f * Mathf.PI * notes[k] * local;
                v += env * (Mathf.Sin(p) + 0.28f * Mathf.Sin(2f * p));
            }
            return v * 0.35f;
        }

        // 0.42 s: soft falling tone when the taps run out.
        private static float FailWave(float t)
        {
            float p = 2f * Mathf.PI * (330f * t - 150f * t * t);
            float env = (1f - Mathf.Exp(-t * 220f)) * Mathf.Exp(-t * 6.5f);
            return env * (0.62f * Mathf.Sin(p) + 0.22f * Mathf.Sin(2f * p) + 0.10f * Mathf.Sin(3f * p));
        }

        // 0.20 s: two quiet notes for the hint.
        private static float HintWave(float t)
        {
            float f = t < 0.08f ? 880f : 1174.66f;
            float local = t < 0.08f ? t : t - 0.08f;
            float env = (1f - Mathf.Exp(-local * 420f)) * Mathf.Exp(-local * 30f);
            return env * Mathf.Sin(2f * Mathf.PI * f * local);
        }

        /// <summary>Builds a clip that loops seamlessly: no edge fades, exact whole number of samples.</summary>
        private static AudioClip MakeLoop(string name, float seconds, Func<float, float> wave)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(seconds * Rate));
            float[] data = new float[n];
            float peak = 0.0001f;
            for (int i = 0; i < n; i++)
            {
                float v = wave((float)i / Rate);
                data[i] = v;
                float a = Mathf.Abs(v);
                if (a > peak) peak = a;
            }
            float gain = 0.82f / peak;
            for (int i = 0; i < n; i++) data[i] *= gain;
            AudioClip clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // 8 s seamless pad: A2 + E3 + A3 + C#4 + E4 with slow, loop-locked amplitude swells.
        private static float PadWave(float t)
        {
            const float W = 2f * Mathf.PI;
            float lfo1 = 0.5f + 0.5f * Mathf.Sin(W * 0.125f * t);          // 1 cycle / 8 s
            float lfo2 = 0.5f + 0.5f * Mathf.Sin(W * 0.25f * t + 1.3f);    // 2 cycles / 8 s
            float a = Mathf.Sin(W * 110f * t) * 0.50f;
            float b = Mathf.Sin(W * 165f * t) * (0.22f + 0.10f * lfo1);
            float c = Mathf.Sin(W * 220f * t + 0.7f * Mathf.Sin(W * 0.125f * t)) * 0.20f;
            float d = Mathf.Sin(W * 275f * t) * 0.10f * lfo2;
            float e = Mathf.Sin(W * 330f * t) * 0.08f * (0.5f + 0.5f * Mathf.Sin(W * 0.25f * t));
            float f = Mathf.Sin(W * 440f * t) * 0.05f * lfo2;
            return (a + b + c + d + e + f) * 0.55f;
        }

        // 8 s seamless sparkle layer: a soft plucked note every 0.5 s (all pitches multiples of 55 Hz
        // so every 8 s loop lines up; each pluck starts and ends at zero so the seam is silent).
        private static float SparkLayerWave(float t)
        {
            float[] notes = { 440f, 550f, 660f, 880f, 550f, 440f, 825f, 660f };
            const float slot = 0.5f;
            int idx = Mathf.FloorToInt(t / slot);
            float local = t - idx * slot;
            float f = notes[((idx % notes.Length) + notes.Length) % notes.Length];
            float env = Mathf.Exp(-local * 7.5f) * (1f - Mathf.Exp(-local * 180f));
            float v = env * (Mathf.Sin(2f * Mathf.PI * f * local) + 0.25f * Mathf.Sin(4f * Mathf.PI * f * local));
            float tail = Mathf.Clamp01((slot - local) / 0.06f);
            return v * tail * 0.6f;
        }

        private static float Noise(int i)
        {
            uint x = (uint)i * 747796405u + 2891336453u;
            x = ((x >> (int)((x >> 28) + 4u)) ^ x) * 277803737u;
            x = (x >> 22) ^ x;
            return (x / 4294967295f) * 2f - 1f;
        }
    }
}
