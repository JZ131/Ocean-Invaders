using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Muzyka w tle (zapętlona) + krótkie efekty dźwiękowe.
/// Wstaw jeden obiekt z tym skryptem na scenę i przypisz muzykę. Przetrwa zmianę sceny,
/// więc muzyka gra dalej. Jeśli na innej scenie jest AudioManager z inną muzyką, zostanie ona przełączona.
/// Efekty puszcza się z dowolnego skryptu: AudioManager.PlaySfx(clip);
/// </summary>
public class AudioManager : MonoBehaviour
{
    private static AudioManager instance;
    private static bool quitting;

    [Header("Muzyka")]
    [SerializeField] private AudioClip music;
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.5f;

    [Header("Efekty")]
    [SerializeField, Range(0f, 1f)] private float sfxVolume = 1f;
    [Tooltip("Losowa zmiana wysokości dźwięku, żeby powtarzane efekty nie brzmiały identycznie.")]
    [SerializeField, Range(0f, 0.3f)] private float pitchVariation = 0.08f;
    [Tooltip("Ten sam efekt nie zagra częściej niż co tyle sekund (np. gdy cała fala strzela naraz).")]
    [SerializeField] private float sameClipMinInterval = 0.05f;
    [Tooltip("Ile efektów może grać jednocześnie.")]
    [SerializeField, Range(1, 32)] private int voices = 12;

    private AudioSource musicSource;
    private AudioSource[] sfxSources;
    private int nextSource;
    private readonly Dictionary<AudioClip, float> lastPlayed = new Dictionary<AudioClip, float>();

    public static AudioManager Instance
    {
        get
        {
            if (instance == null && !quitting)
            {
                instance = FindAnyObjectByType<AudioManager>();
                if (instance == null)   // brak na scenie - efekty i tak zadziałają, tylko bez muzyki
                    instance = new GameObject("AudioManager").AddComponent<AudioManager>();
            }
            return instance;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        quitting = false;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            // AudioManager z innej sceny: przejmij jego muzykę i usuń duplikat
            if (music != null) instance.PlayMusic(music, musicVolume);
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        CreateSources();

        if (music != null) PlayMusic(music, musicVolume);
    }

    private void OnApplicationQuit() => quitting = true;

    private void CreateSources()
    {
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.loop = true;
        musicSource.playOnAwake = false;
        musicSource.spatialBlend = 0f;   // 2D

        sfxSources = new AudioSource[voices];
        for (int i = 0; i < voices; i++)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            sfxSources[i] = src;
        }
    }

    // ---------- muzyka ----------

    public void PlayMusic(AudioClip clip, float volume)
    {
        if (clip == null) return;
        musicVolume = volume;
        musicSource.volume = volume;

        if (musicSource.clip == clip && musicSource.isPlaying) return;   // ta sama muzyka - nie zaczynaj od nowa
        musicSource.clip = clip;
        musicSource.Play();
    }

    public void StopMusic() => musicSource.Stop();

    public void SetMusicVolume(float volume)
    {
        musicVolume = Mathf.Clamp01(volume);
        musicSource.volume = musicVolume;
    }

    public void SetSfxVolume(float volume) => sfxVolume = Mathf.Clamp01(volume);

    // ---------- efekty ----------

    /// <summary>Puść efekt dźwiękowy. Pusty clip = nic się nie dzieje.</summary>
    public static void PlaySfx(AudioClip clip, float volume = 1f)
    {
        if (clip == null) return;
        AudioManager am = Instance;
        if (am != null) am.Play(clip, volume);
    }

    private void Play(AudioClip clip, float volume)
    {
        float now = Time.unscaledTime;
        if (lastPlayed.TryGetValue(clip, out float last) && now - last < sameClipMinInterval) return;
        lastPlayed[clip] = now;

        // kolejne źródło po kolei; przy braku wolnych przerywa najstarszy efekt
        AudioSource src = sfxSources[nextSource];
        nextSource = (nextSource + 1) % sfxSources.Length;

        src.Stop();
        src.clip = clip;
        src.volume = sfxVolume * volume;
        src.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
        src.Play();
    }
}