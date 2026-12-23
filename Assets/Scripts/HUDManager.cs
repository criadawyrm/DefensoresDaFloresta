using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement; // Necessário para reiniciar a fase
using TMPro;
using DG.Tweening;

public class HUDManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Tree _tree;
    [SerializeField] private TMP_Text _hpText;

    [Header("Wave Info")]
    [SerializeField] private TMP_Text _waveText;
    [SerializeField] private TMP_Text _timerText;
    [SerializeField] private TMP_Text _waveText2;
    [SerializeField] private TMP_Text _timerText2;
    [SerializeField] private LevelManager _levelManager;

    [Header("Game Over")]
    [SerializeField] private GameObject _gameOverPanel;
    [SerializeField] private TMP_Text _gameOverTitle;
    [Tooltip("Tela de fim de partida animada (no GameOverPanel).")]
    [SerializeField] private GameOverScreen _gameOverScreen;

    [Header("Economy UI")]
    [SerializeField] private TMP_Text _coinText;
    [SerializeField] private EconomyManager _economyManager;

    [Header("Testes")]
    [SerializeField] private TMP_Text _enemyDamage;
    [SerializeField] private TMP_Text _enemySpeed;
    [SerializeField] private TMP_Text _enemyFireRate;

    private Enums.Statusjogo _statusJogo;

    // Valores que já estão na tela. O relógio chama UpdateTimerUI a cada quadro,
    // e montar textos novos a cada quadro enche a memória de lixo (o celular
    // engasga quando limpa). Agora o texto só é refeito quando o valor muda.
    private int _ultimoSegundo = int.MinValue;
    private float _ultimoDano = float.NaN;
    private float _ultimaVelocidade = float.NaN;
    private float _ultimaCadencia = float.NaN;

    // Idioma trocado no meio da partida: força refazer os textos
    private void EsquecerTextos()
    {
        _ultimoSegundo = int.MinValue;
        _ultimoDano = _ultimaVelocidade = _ultimaCadencia = float.NaN;
    }

    private void Start()
    {
        // Garante que a tela de Game Over comece escondida
        _gameOverPanel.SetActive(false);

        // Textos de acompanhamento (dano, velocidade e cadência dos lenhadores):
        // só aparecem com o MODO TESTE ligado
        bool modoTeste = SaveManager.Instance != null && SaveManager.Instance.dados.modoTeste;
        foreach (TMP_Text t in new[] { _enemyDamage, _enemySpeed, _enemyFireRate })
            if (t != null) t.gameObject.SetActive(modoTeste);

        // Contador de combo do Pajé (usa o texto de aviso de onda como modelo)
        ComboManager.Criar(_waveText2);

        // Exemplo de como atualizar a onda (Você chamará isso do seu LevelManager depois)
        UpdateWave(1);
    }

    public void JogoIniciado()
    {
        _statusJogo = Enums.Statusjogo.JogoIniciado;
    }

    public void OndaIniciada()
    {
        _statusJogo = Enums.Statusjogo.OndaIniciada;
    }

    // Ondas contínuas: mostra "Onda X" por alguns segundos sem parar o jogo
    private float _waveBannerUntil;

    public void MostrarAvisoOnda(float duracao)
    {
        _waveBannerUntil = Time.time + duracao;
        if (_waveText2 != null) _waveText2.enabled = true;
        if (_timerText2 != null) _timerText2.enabled = false;
    }

    public void OndaFinalizada()
    {
        _statusJogo = Enums.Statusjogo.OndaFinalizada;
    }

    public void GameOver()
    {
        _statusJogo = Enums.Statusjogo.GameOver;
    }

    public void JogoPausado()
    {
        _statusJogo = Enums.Statusjogo.Pausado;
    }

    private void OnEnable()
    {
        // Rede de segurança: acha a árvore se ela não foi ligada no Inspector
        if (_tree == null)
            _tree = FindFirstObjectByType<Tree>();

        if (_tree != null)
        {
            _tree.OnHealthChanged += UpdateHealthUI;
            _tree.OnDied += TriggerGameOver;
        }

        if (_levelManager != null)
        {
            _levelManager.OnWaveChanged += UpdateWave;
            _levelManager.OnTimerUpdated += UpdateTimerUI;
            _levelManager.OnEnemiesRemainingChanged += UpdateEnemiesRemainingUI;
        }

        if (_economyManager != null)
        {
            _economyManager.OnCoinsChanged += UpdateCoinUI;
        }

        LocalizationManager.OnLanguageChanged += EsquecerTextos;
    }

    private void OnDisable()
    {
        if (_tree != null)
        {
            _tree.OnHealthChanged -= UpdateHealthUI;
            _tree.OnDied -= TriggerGameOver;
        }

        if (_levelManager != null)
        {
            _levelManager.OnWaveChanged -= UpdateWave;
            _levelManager.OnTimerUpdated -= UpdateTimerUI;
            _levelManager.OnEnemiesRemainingChanged -= UpdateEnemiesRemainingUI;
        }

        LocalizationManager.OnLanguageChanged -= EsquecerTextos;

        if (_economyManager != null)
        {
            _economyManager.OnCoinsChanged -= UpdateCoinUI;
        }
    }

    private void UpdateCoinUI(int currentCoins)
    {
        _coinText.text = currentCoins.ToString();
    }

    // Recebe o tempo restante em Float (ex: 29.5342s)
    private void UpdateTimerUI(float timeRemaining)
    {
        // Mathf.CeilToInt arredonda sempre para cima (29.1 vira 30) para o relógio ficar bonito
        int seconds = Mathf.CeilToInt(timeRemaining);

        // Textos de teste: só refaz quando o valor muda
        DadosDoJogador dados = SaveManager.Instance.dados;
        if (dados.EnemyDamage != _ultimoDano)
        {
            _ultimoDano = dados.EnemyDamage;
            _enemyDamage.text = LocalizationManager.Get("debug_enemy_damage") + _ultimoDano.ToString();
        }
        if (dados.EnemySpeed != _ultimaVelocidade)
        {
            _ultimaVelocidade = dados.EnemySpeed;
            _enemySpeed.text = LocalizationManager.Get("debug_enemy_speed") + _ultimaVelocidade.ToString();
        }
        if (dados.EnemyFireRate != _ultimaCadencia)
        {
            _ultimaCadencia = dados.EnemyFireRate;
            _enemyFireRate.text = LocalizationManager.Get("debug_enemy_fire_rate") + _ultimaCadencia.ToString();
        }

        if (_statusJogo == Enums.Statusjogo.JogoIniciado || _statusJogo == Enums.Statusjogo.OndaFinalizada)
        {
            if (!_timerText2.enabled)
                _timerText2.enabled = true;

            if (!_waveText2.enabled)
                _waveText2.enabled = true;

            // Só refaz o texto quando o segundo mostrado muda
            if (_timerText2.enabled && seconds != _ultimoSegundo)
            {
                _ultimoSegundo = seconds;
                _timerText2.text = $"{LocalizationManager.Get("get_ready_wave")}{seconds.ToString().PadLeft(2, '0')}s";
            }
        }
        else if (_statusJogo == Enums.Statusjogo.OndaIniciada)
        {
            if (_timerText2.enabled)
                _timerText2.enabled = false;

            // O aviso "Onda X" fica visível até o tempo dele acabar
            if (_waveText2.enabled && Time.time >= _waveBannerUntil)
                _waveText2.enabled = false;

            // Durante a luta, _timerText mostra quantos lenhadores faltam
            // (UpdateEnemiesRemainingUI), e não mais um relógio
        }
    }

    // Quantos lenhadores ainda vão entrar antes da próxima onda
    private void UpdateEnemiesRemainingUI(int remaining)
    {
        _timerText.text = $"{LocalizationManager.Get("next_wave_in")}{remaining}";
    }
    private void UpdateHealthUI(int currentHp, int maxHp)
    {
        _hpText.text = currentHp.ToString();
    }

    public void UpdateWave(int waveNumber)
    {
        // Busca a tradução e junta com o número
        SaveManager.Instance.dados.ActualWave = waveNumber;
        SaveManager.Instance.SalvarJogo();

        _waveText.text = LocalizationManager.Get("wave_prefix") + waveNumber;
        _waveText2.text = LocalizationManager.Get("wave_prefix") + waveNumber;
    }

    private void TriggerGameOver()
    {
        // Para o relógio do LevelManager (salva diamantes e recorde)
        if (_levelManager != null) _levelManager.StopGame();

        if (_gameOverScreen != null && _levelManager != null)
        {
            int diamantes = _economyManager != null ? _economyManager.CurrentCoins : 0;
            _gameOverScreen.Show(_levelManager.WaveReached, _levelManager.BestWaveBefore, diamantes);
        }
        else
        {
            _gameOverPanel.SetActive(true);
            _gameOverTitle.text = LocalizationManager.Get("game_over");
        }

        // NOVO: Congela o tempo da engine! Nada mais se move ou atira.
        Time.timeScale = 0f;
    }

    // --- PAUSA AUTOMÁTICA ---
    // Se o app sai da tela (ligação, notificação, troca de app) no meio da batalha,
    // abre o menu de pausa para o jogador não perder a partida.
    private SettingsUI _pausePanel;

    private void OnApplicationPause(bool pausado)
    {
        if (pausado) PausarSozinho();
    }

    private void OnApplicationFocus(bool temFoco)
    {
#if !UNITY_EDITOR
        // No editor, clicar fora da aba Game também tira o foco: lá só vale o OnApplicationPause
        if (!temFoco) PausarSozinho();
#endif
    }

    private void PausarSozinho()
    {
        if (Time.timeScale == 0f) return;                                  // já pausado, tutorial ou game over
        if (_gameOverPanel != null && _gameOverPanel.activeSelf) return;

        if (_pausePanel == null)
            _pausePanel = FindFirstObjectByType<SettingsUI>(FindObjectsInactive.Include);

        if (_pausePanel != null) _pausePanel.gameObject.SetActive(true);  // o painel congela o tempo
        else Time.timeScale = 0f;
    }

    // Método que será chamado pelo Botão na tela
    public void RestartGame()
    {
        Time.timeScale = 1f;

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}