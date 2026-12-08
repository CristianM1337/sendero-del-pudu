using UnityEngine;

public enum SfxType
{
    Jump,
    Hurt,
    Checkpoint,
    Collect,
    Stomp,
    Fall,
    GameOver,
    Respawn,
    Victory,
    UiClick
}

/// <summary>
/// Gestor de audio centralizado: música ambiental en bucle y efectos de sonido (SFX).
/// Cualquier script puede llamar a AudioManager.Play(SfxType.Jump).
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Fuentes de audio")]
    public AudioSource musicSource;
    public AudioSource sfxSource;

    [Header("Música")]
    public AudioClip music;
    [Range(0f, 1f)] public float musicVolume = 0.45f;

    [Header("Efectos de sonido")]
    public AudioClip jump;
    public AudioClip hurt;
    public AudioClip checkpoint;
    public AudioClip collect;
    public AudioClip stomp;
    public AudioClip fall;
    public AudioClip gameOver;
    public AudioClip respawn;
    public AudioClip victory;
    public AudioClip uiClick;
    [Range(0f, 1f)] public float sfxVolume = 0.8f;

    void Awake()
    {
        Instance = this;
        if (musicSource == null) musicSource = gameObject.AddComponent<AudioSource>();
        if (sfxSource == null) sfxSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        sfxSource.playOnAwake = false;
    }

    void Start()
    {
        PlayMusic();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void PlayMusic()
    {
        if (music == null || musicSource == null) return;
        musicSource.clip = music;
        musicSource.loop = true;
        musicSource.volume = musicVolume;
        musicSource.Play();
    }

    public void StopMusic()
    {
        if (musicSource != null) musicSource.Stop();
    }

    public static void Play(SfxType type)
    {
        if (Instance == null) return;
        Instance.PlaySfx(type);
    }

    public void PlaySfx(SfxType type)
    {
        AudioClip clip = type switch
        {
            SfxType.Jump => jump,
            SfxType.Hurt => hurt,
            SfxType.Checkpoint => checkpoint,
            SfxType.Collect => collect,
            SfxType.Stomp => stomp,
            SfxType.Fall => fall,
            SfxType.GameOver => gameOver,
            SfxType.Respawn => respawn,
            SfxType.Victory => victory,
            SfxType.UiClick => uiClick,
            _ => null
        };
        if (clip == null || sfxSource == null) return;

        // Variación leve de tono en sonidos repetitivos para que no suenen monótonos.
        bool vary = type == SfxType.Jump || type == SfxType.Collect || type == SfxType.Stomp;
        sfxSource.pitch = vary ? Random.Range(0.94f, 1.06f) : 1f;
        sfxSource.PlayOneShot(clip, sfxVolume);
    }
}
