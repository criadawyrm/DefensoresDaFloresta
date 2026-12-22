using DG.Tweening.Core.Easing;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Fontes de Áudio (Caixas de Som)")]
    [SerializeField] private AudioSource _sfxSource; // Para os efeitos rápidos
    [SerializeField] private AudioSource _musicSource; // Para a música de fundo

    [Header("Clipes de Áudio (Arquivos MP3/WAV)")]
    public AudioClip enemyHitClip;
    public AudioClip enemyDeathClip;
    public AudioClip allyHitClip;
    public AudioClip allyDeathClip;
    public AudioClip treeHitClip;
    public AudioClip parryClip;
    [Tooltip("Opcional: som do raio (Flecha de Raio). Sem ele, toca só o som de acerto.")]
    public AudioClip lightningClip;
    public AudioClip buyUpgradeClip;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Faz o AudioManager sobreviver à troca de cenas!
        transform.SetParent(null); // DontDestroyOnLoad exige objeto na raiz
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        // NOVO: Lê os volumes salvos direto do nosso Gerenciador Central (JSON)!
        // Importante: Lemos isso no Start() para garantir que o SaveManager 
        // já teve tempo de puxar o arquivo JSON no Awake() dele.
        SetMusicVolume(SaveManager.Instance.dados.volumeMusic);
        SetSFXVolume(SaveManager.Instance.dados.volumeSFX);
    }

    public void SetMusicVolume(float volume)
    {
        _musicSource.volume = volume;

        // NOVO: Salva a configuração atualizada direto na nossa classe global
        SaveManager.Instance.dados.volumeMusic = volume;
        SaveManager.Instance.SalvarJogo();
    }

    public void SetSFXVolume(float volume)
    {
        _sfxSource.volume = volume;

        // NOVO: Salva a configuração atualizada direto na nossa classe global
        SaveManager.Instance.dados.volumeSFX = volume;
        SaveManager.Instance.SalvarJogo();
    }

    public void PlayMusic(AudioClip newMusic)
    {
        if (newMusic == null) return;
        if (_musicSource.clip == newMusic) return;

        _musicSource.clip = newMusic;
        _musicSource.Play();
    }

    public void PlaySFX(AudioClip clip)
    {
        if (clip == null) return;
        _sfxSource.PlayOneShot(clip);
    }
}