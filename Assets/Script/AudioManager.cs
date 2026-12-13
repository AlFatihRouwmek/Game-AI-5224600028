using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Centralized Audio Manager providing Background Music (BGM) and Sound Effects (SFX).
/// Persists across scenes with DontDestroyOnLoad and includes built-in procedural audio fallbacks.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Volume Controls")]
    [Range(0f, 1f)] [SerializeField] private float bgmVolume = 0.5f;
    [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.85f;

    [Header("Audio Clips")]
    [SerializeField] private AudioClip bgmClip;
    [SerializeField] private AudioClip jumpClip;
    [SerializeField] private AudioClip attackClip;
    [SerializeField] private AudioClip enemyDieClip;
    [SerializeField] private AudioClip stompClip;
    [SerializeField] private AudioClip playerHurtClip;
    [SerializeField] private AudioClip playerDieClip;
    [SerializeField] private AudioClip winClip;

    private AudioSource bgmSource;
    private AudioSource sfxSource;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Setup audio sources
        bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.loop = true;
        bgmSource.playOnAwake = false;
        bgmSource.volume = bgmVolume;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.loop = false;
        sfxSource.playOnAwake = false;
        sfxSource.volume = sfxVolume;

        // Ensure procedural fallbacks exist if clips weren't assigned in inspector
        EnsureProceduralClips();
    }

    private void Start()
    {
        PlayBGM();
    }

    public void PlayBGM(AudioClip clip = null)
    {
        if (clip != null)
        {
            bgmClip = clip;
        }

        if (bgmClip != null && bgmSource != null)
        {
            if (bgmSource.clip != bgmClip || !bgmSource.isPlaying)
            {
                bgmSource.clip = bgmClip;
                bgmSource.volume = bgmVolume;
                bgmSource.Play();
            }
        }
    }

    public void StopBGM()
    {
        if (bgmSource != null)
        {
            bgmSource.Stop();
        }
    }

    public void PlayJump()
    {
        PlaySFX(jumpClip, 0.75f);
    }

    public void PlayAttack()
    {
        PlaySFX(attackClip, 0.85f);
    }

    public void PlayEnemyDie()
    {
        PlaySFX(enemyDieClip, 0.9f);
    }

    public void PlayStomp()
    {
        PlaySFX(stompClip, 0.95f);
    }

    public void PlayPlayerHurt()
    {
        PlaySFX(playerHurtClip, 1.0f);
    }

    public void PlayPlayerDie()
    {
        PlaySFX(playerDieClip, 1.0f);
    }

    public void PlayWin()
    {
        PlaySFX(winClip, 1.0f);
    }

    public void PlaySFX(AudioClip clip, float volumeScale = 1.0f)
    {
        if (clip != null && sfxSource != null)
        {
            sfxSource.PlayOneShot(clip, sfxVolume * volumeScale);
        }
    }

    /// <summary>
    /// Generates lightweight procedural retro clips if asset references are missing.
    /// </summary>
    private void EnsureProceduralClips()
    {
        if (jumpClip == null) jumpClip = CreateSweepClip("Procedural_Jump", 180f, 540f, 0.15f);
        if (attackClip == null) attackClip = CreateNoiseClip("Procedural_Attack", 0.12f, 600f, 200f);
        if (enemyDieClip == null) enemyDieClip = CreatePopClip("Procedural_EnemyDie", 0.25f);
        if (stompClip == null) stompClip = CreateBoingClip("Procedural_Stomp", 0.18f);
        if (playerHurtClip == null) playerHurtClip = CreateCrunchClip("Procedural_PlayerHurt", 0.22f);
        if (playerDieClip == null) playerDieClip = CreateJingleClip("Procedural_PlayerDie", 0.75f);
        if (winClip == null) winClip = CreateFanfareClip("Procedural_Win", 1.4f);
    }

    private AudioClip CreateSweepClip(string name, float startFreq, float endFreq, float duration)
    {
        int sampleRate = 44100;
        int sampleCount = Mathf.RoundToInt(duration * sampleRate);
        float[] samples = new float[sampleCount];
        float phase = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float freq = Mathf.Lerp(startFreq, endFreq, t / duration);
            phase += freq / sampleRate;
            float env = 1f - (t / duration);
            samples[i] = ((phase % 1f) < 0.5f ? 1f : -1f) * env * 0.4f;
        }

        AudioClip clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private AudioClip CreateNoiseClip(string name, float duration, float startTone, float endTone)
    {
        int sampleRate = 44100;
        int sampleCount = Mathf.RoundToInt(duration * sampleRate);
        float[] samples = new float[sampleCount];
        float phase = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float freq = Mathf.Lerp(startTone, endTone, t / duration);
            phase += freq / sampleRate;
            float noise = Random.Range(-1f, 1f);
            float tone = Mathf.Sin(2f * Mathf.PI * phase);
            float env = Mathf.Pow(1f - (t / duration), 2f);
            samples[i] = (noise * 0.6f + tone * 0.4f) * env * 0.5f;
        }

        AudioClip clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private AudioClip CreatePopClip(string name, float duration)
    {
        int sampleRate = 44100;
        int sampleCount = Mathf.RoundToInt(duration * sampleRate);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float noise = Random.Range(-1f, 1f);
            float env = Mathf.Pow(1f - (t / duration), 2f);
            float bass = Mathf.Sin(2f * Mathf.PI * 120f * (1f - t / duration) * t);
            samples[i] = (noise * 0.6f + bass * 0.4f) * env * 0.6f;
        }

        AudioClip clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private AudioClip CreateBoingClip(string name, float duration)
    {
        int sampleRate = 44100;
        int sampleCount = Mathf.RoundToInt(duration * sampleRate);
        float[] samples = new float[sampleCount];
        float phase = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float freq = 200f + 300f * Mathf.Sin(t * 25f);
            phase += freq / sampleRate;
            float env = 1f - (t / duration);
            samples[i] = Mathf.Sin(2f * Mathf.PI * phase) * env * 0.5f;
        }

        AudioClip clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private AudioClip CreateCrunchClip(string name, float duration)
    {
        int sampleRate = 44100;
        int sampleCount = Mathf.RoundToInt(duration * sampleRate);
        float[] samples = new float[sampleCount];
        float phase = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            phase += 130f / sampleRate;
            float saw = 2f * (phase % 1f) - 1f;
            float noise = Random.Range(-1f, 1f);
            float env = Mathf.Pow(1f - (t / duration), 1.5f);
            samples[i] = (saw * 0.6f + noise * 0.4f) * env * 0.6f;
        }

        AudioClip clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private AudioClip CreateJingleClip(string name, float duration)
    {
        int sampleRate = 44100;
        int sampleCount = Mathf.RoundToInt(duration * sampleRate);
        float[] samples = new float[sampleCount];
        float[] notes = { 392f, 329.6f, 293.7f, 261.6f };
        float noteDur = duration / notes.Length;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            int noteIndex = Mathf.Clamp(Mathf.FloorToInt(t / noteDur), 0, notes.Length - 1);
            float freq = notes[noteIndex];
            float noteT = t - (noteIndex * noteDur);
            float env = 1f - (noteT / noteDur);
            float sq = Mathf.Sin(2f * Mathf.PI * freq * t) > 0f ? 1f : -1f;
            samples[i] = sq * env * 0.45f;
        }

        AudioClip clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private AudioClip CreateFanfareClip(string name, float duration)
    {
        int sampleRate = 44100;
        int sampleCount = Mathf.RoundToInt(duration * sampleRate);
        float[] samples = new float[sampleCount];
        float[] chord = { 261.6f, 329.6f, 392f, 523.25f, 659.25f };

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleRate;
            float mix = 0f;
            for (int k = 0; k < chord.Length; k++)
            {
                mix += Mathf.Sin(2f * Mathf.PI * chord[k] * t) * (1f / (k + 1));
            }
            float env = Mathf.Clamp01(1f - (t / duration));
            samples[i] = mix * env * 0.4f;
        }

        AudioClip clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
