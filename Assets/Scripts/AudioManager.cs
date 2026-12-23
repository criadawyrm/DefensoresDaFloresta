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
        // Lê os volumes salvos direto do nosso Gerenciador Central (JSON)!
        // Importante: Lemos isso no Start() para garantir que o SaveManager
        // já teve tempo de puxar o arquivo JSON no Awake() dele.
        // Só aplica: não precisa gravar de novo o que acabou de ser lido.
        _musicSource.volume = SaveManager.Instance.dados.volumeMusic;
        _sfxSource.volume = SaveManager.Instance.dados.volumeSFX;
    }

    // O volume muda na hora, mas só é gravado no celular quando o jogador para
    // de mexer na barrinha (meio segundo parado), fecha a configuração ou tira
    // o jogo da tela. Antes gravava a cada movimento da barrinha: dezenas de
    // gravações por segundo enquanto arrastava.
    private const float AtrasoParaSalvarVolume = 0.5f;
    private bool _volumePendente;
    private float _salvarVolumeEm;

    public void SetMusicVolume(float volume)
    {
        _musicSource.volume = volume;

        DadosDoJogador dados = SaveManager.Instance.dados;
        if (Mathf.Approximately(dados.volumeMusic, volume)) return;
        dados.volumeMusic = volume;
        MarcarVolumeParaSalvar();
    }

    public void SetSFXVolume(float volume)
    {
        _sfxSource.volume = volume;

        DadosDoJogador dados = SaveManager.Instance.dados;
        if (Mathf.Approximately(dados.volumeSFX, volume)) return;
        dados.volumeSFX = volume;
        MarcarVolumeParaSalvar();
    }

    private void MarcarVolumeParaSalvar()
    {
        _volumePendente = true;
        _salvarVolumeEm = Time.unscaledTime + AtrasoParaSalvarVolume; // funciona com o jogo pausado
    }

    private void Update()
    {
        if (_volumePendente && Time.unscaledTime >= _salvarVolumeEm)
            SalvarVolumeAgora();
    }

    // Grava já o volume que ainda não foi salvo (ao fechar a configuração)
    public void SalvarVolumeAgora()
    {
        if (!_volumePendente) return;
        _volumePendente = false;
        if (SaveManager.Instance != null) SaveManager.Instance.SalvarJogo();
    }

    private void OnApplicationPause(bool pausado)
    {
        if (pausado) SalvarVolumeAgora(); // jogador saiu do jogo / trocou de app
    }

    private void OnApplicationQuit()
    {
        SalvarVolumeAgora();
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