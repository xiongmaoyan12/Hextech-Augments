using System;
using UnityEngine;

namespace DeepSpaceHextech
{
    public enum HextechSfx
    {
        OfferOpen,
        CardRefresh,
        CardSelect,
        SynergyActivate,
        PandoraJackpot,
        PandoraGain,
        PandoraLoss,
        PandoraScrap,
        ToastPing
    }

    /// <summary>
    /// 程序化复古赛博芯片音效引擎：零外部音频文件依赖，打包发布极度清爽。
    /// </summary>
    internal static class HextechAudio
    {
        private static AudioSource source;
        private static AudioClip[] clips;

        public static bool Enabled
        {
            get
            {
                DeepSpaceHextechPlugin p = DeepSpaceHextechPlugin.Instance;
                return p == null || p.Settings == null || p.Settings.EnableSoundEffects.Value;
            }
        }

        public static float Volume
        {
            get
            {
                DeepSpaceHextechPlugin p = DeepSpaceHextechPlugin.Instance;
                return (p == null || p.Settings == null) ? 0.55f : Mathf.Clamp01(p.Settings.SoundVolume.Value);
            }
        }

        public static void Play(HextechSfx sfx)
        {
            try
            {
                if (!Enabled || Volume <= 0.01f) return;
                EnsureInitialized();
                if (source == null || clips == null) return;
                AudioClip clip = clips[(int)sfx];
                if (clip != null) source.PlayOneShot(clip, Volume);
            }
            catch (Exception ex)
            {
                HextechLog.Error("HextechAudio.Play failed safely.", ex);
            }
        }

        private static void EnsureInitialized()
        {
            if (source == null && DeepSpaceHextechPlugin.Instance != null)
            {
                source = DeepSpaceHextechPlugin.Instance.gameObject.GetComponent<AudioSource>();
                if (source == null) source = DeepSpaceHextechPlugin.Instance.gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
            }
            if (clips != null) return;

            clips = new AudioClip[Enum.GetValues(typeof(HextechSfx)).Length];
            // 1. 三选一展开：清脆赛博上升三音
            clips[(int)HextechSfx.OfferOpen] = BuildSequence("Hextech_OfferOpen", new[] { 440f, 554.37f, 659.25f }, 0.065f, 0.28f, true);
            // 2. 刷新卡片：快速机械咔哒扫频
            clips[(int)HextechSfx.CardRefresh] = BuildSweep("Hextech_Refresh", 620f, 980f, 0.09f, 0.22f, true);
            // 3. 确认植入：高质感霓虹确认双和弦
            clips[(int)HextechSfx.CardSelect] = BuildSequence("Hextech_Select", new[] { 523.25f, 659.25f, 1046.5f }, 0.075f, 0.34f, false);
            // 4. 羁绊激活：史诗赛博四音爬升
            clips[(int)HextechSfx.SynergyActivate] = BuildSequence("Hextech_Synergy", new[] { 392f, 523.25f, 659.25f, 783.99f, 1046.5f }, 0.07f, 0.36f, false);
            // 5. 潘多拉大爆（20%/25%）：华丽金色分解和弦连击 C5-E5-G5-B5-C6!
            clips[(int)HextechSfx.PandoraJackpot] = BuildSequence("Hextech_PandoraJackpot", new[] { 523.25f, 659.25f, 783.99f, 987.77f, 1046.5f, 1318.5f }, 0.075f, 0.42f, false);
            // 6. 潘多拉小赚：轻快双音叮咚
            clips[(int)HextechSfx.PandoraGain] = BuildSequence("Hextech_PandoraGain", new[] { 587.33f, 880f }, 0.09f, 0.30f, false);
            // 7. 潘多拉小亏：低沉短促下降双音
            clips[(int)HextechSfx.PandoraLoss] = BuildSequence("Hextech_PandoraLoss", new[] { 311.13f, 246.94f }, 0.12f, 0.28f, true);
            // 8. 潘多拉炼成废铁：复古 8-bit 滑音坠落“噗嗤”
            clips[(int)HextechSfx.PandoraScrap] = BuildSweep("Hextech_PandoraScrap", 360f, 85f, 0.34f, 0.32f, true);
            // 9. 实时播报轻提示音
            clips[(int)HextechSfx.ToastPing] = BuildSequence("Hextech_ToastPing", new[] { 783.99f, 1046.5f }, 0.045f, 0.16f, false);
        }

        private static AudioClip BuildSequence(string name, float[] notes, float noteSec, float amp, bool squareWave)
        {
            const int sampleRate = 22050;
            int samplesPerNote = Mathf.Max(1, Mathf.RoundToInt(sampleRate * noteSec));
            int total = samplesPerNote * notes.Length;
            float[] data = new float[total];
            for (int n = 0; n < notes.Length; n++)
            {
                float freq = notes[n];
                for (int i = 0; i < samplesPerNote; i++)
                {
                    float t = i / (float)sampleRate;
                    float env = Mathf.Sin((i / (float)samplesPerNote) * Mathf.PI);
                    float wave = Mathf.Sin(2f * Mathf.PI * freq * t);
                    if (squareWave) wave = Mathf.Sign(wave) * 0.65f + wave * 0.35f;
                    else wave = wave * 0.75f + Mathf.Sin(4f * Mathf.PI * freq * t) * 0.25f;
                    data[n * samplesPerNote + i] = wave * env * amp;
                }
            }
            AudioClip clip = AudioClip.Create(name, total, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildSweep(string name, float startFreq, float endFreq, float durationSec, float amp, bool retro)
        {
            const int sampleRate = 22050;
            int total = Mathf.Max(1, Mathf.RoundToInt(sampleRate * durationSec));
            float[] data = new float[total];
            float phase = 0f;
            for (int i = 0; i < total; i++)
            {
                float u = i / (float)total;
                float freq = Mathf.Lerp(startFreq, endFreq, u);
                phase += 2f * Mathf.PI * freq / sampleRate;
                float env = 1f - u * 0.85f;
                float wave = Mathf.Sin(phase);
                if (retro) wave = Mathf.Sign(wave) * 0.55f + wave * 0.45f;
                data[i] = wave * env * amp;
            }
            AudioClip clip = AudioClip.Create(name, total, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
