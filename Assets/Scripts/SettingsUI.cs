using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SettingsUI : MonoBehaviour
{
    [Header("Sliders de Volume")]
    [SerializeField] private Slider _musicSlider;
    [SerializeField] private Slider _sfxSlider;

    [Header("Wave Info")]
    [SerializeField] private TMP_Text _sliderMusicText;
    [SerializeField] private TMP_Text _sliderSfxText;

    [Header("Buttons")]
    [SerializeField] private TMP_Text _restartButtonText;
    [SerializeField] private TMP_Text _menuButtonText;

    [Header("Botões de Batalha (Opcional)")]
    [Tooltip("Coloque aqui o objeto pai que segura os botões 'Reiniciar' e 'Desistir'")]
    [SerializeField] private GameObject _battleButtonsContainer;

    [Header("Idioma")]
    [SerializeField] private TMP_Dropdown _languageDropdown;

    [Header("Vibração")]
    [Tooltip("Opcional: se ficar vazio, o botão é criado sozinho abaixo do volume dos efeitos")]
    [SerializeField] private Button _vibrationButton;
    [SerializeField] private TMP_Text _vibrationText;
    [SerializeField] private Vector2 _vibrationButtonPosition = new Vector2(0f, -150f);

    // O nome exato da sua cena de menu
    private string _menuSceneName = "MenuScene";

    // O OnEnable roda toda vez que o painel é ativado (quando o jogador clica para abrir)
    private void Awake()
    {
        CriarBotaoVibracao();
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= AtualizarTextoVibracao;

        // Grava o volume que o jogador acabou de ajustar
        if (AudioManager.Instance != null) AudioManager.Instance.SalvarVolumeAgora();
    }

    private void OnEnable()
    {
        AtualizarTextoVibracao();
        LocalizationManager.OnLanguageChanged += AtualizarTextoVibracao;
        // 1. Congela o jogo se estivermos na batalha
        Time.timeScale = 0f;

        // 2. Atualiza a posição das barrinhas para o valor salvo
        if (_musicSlider != null)
            _musicSlider.value = SaveManager.Instance.dados.volumeMusic;

        if (_sfxSlider != null)
            _sfxSlider.value = SaveManager.Instance.dados.volumeSFX;
        
        if (_sliderMusicText != null)
            _sliderMusicText.text = LocalizationManager.Get("slider_music");

        if (_sliderSfxText != null)
            _sliderSfxText.text = LocalizationManager.Get("slider_sfx");

        if (_restartButtonText != null)
            _restartButtonText.text = LocalizationManager.Get("settings_restart_btn");

        if (_menuButtonText != null)
            _menuButtonText.text = LocalizationManager.Get("settings_give_up_btn");

        // 3. Verifica em qual cena estamos. Se for Menu, esconde os botões de Reiniciar/Desistir
        if (_battleButtonsContainer != null)
        {
            bool isBattle = SceneManager.GetActiveScene().name != _menuSceneName;
            _battleButtonsContainer.SetActive(isBattle);
        }

        if (_languageDropdown != null)
        {
            string savedLang = SaveManager.Instance.dados.GameLanguage;

            // Se for Português, mostra a opção 0. Se for Inglês, mostra a opção 1.
            if (savedLang == "pt-BR")
                _languageDropdown.value = 0;
            else if (savedLang == "en-US")
                _languageDropdown.value = 1;
        }
    }

    // --- CONTROLES DOS SLIDERS ---

    public void OnMusicVolumeChanged(float volume)
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.SetMusicVolume(volume);
    }

    public void OnSFXVolumeChanged(float volume)
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.SetSFXVolume(volume);
    }

    // --- CONTROLES DE FLUXO (BOTÕES) ---

    public void ClosePanel()
    {
        // Descongela o tempo e fecha o painel
        Time.timeScale = 1f;
        gameObject.SetActive(false);
    }

    public void RestartLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
    public void QuitToMenu()
    {
        Time.timeScale = 1f;

        // 1. Procura o LevelManager na cena atual (se estivermos na batalha)
        LevelManager levelManager = FindFirstObjectByType<LevelManager>();

        // 2. Se achar, manda ele salvar as moedas e as ondas antes de sair!
        if (levelManager != null)
        {
            levelManager.StopGame();
        }

        // 3. Agora sim, com tudo salvo, voltamos para o menu em paz
        SceneManager.LoadScene(_menuSceneName);
    }

    // --- VIBRAÇÃO ---

    public void OnVibrationClicked()
    {
        DadosDoJogador d = SaveManager.Instance.dados;
        d.vibracaoLigada = !d.vibracaoLigada;
        SaveManager.Instance.SalvarJogo();
        AtualizarTextoVibracao();
        Vibracao.Curta(); // ao ligar, já dá para sentir
    }

    private void AtualizarTextoVibracao()
    {
        if (_vibrationText == null || SaveManager.Instance == null) return;
        _vibrationText.text = LocalizationManager.Get(SaveManager.Instance.dados.vibracaoLigada ? "settings_vibration_on" : "settings_vibration_off");
    }

    // Cria o botão com o mesmo visual do seletor de idioma e o texto dos sliders
    private void CriarBotaoVibracao()
    {
        if (_vibrationButton == null && _languageDropdown != null && _sliderSfxText != null)
        {
            Image modeloFundo = _languageDropdown.GetComponent<Image>();
            RectTransform pai = _languageDropdown.transform.parent as RectTransform;

            GameObject go = new GameObject("VibrationButton", typeof(RectTransform), typeof(Image), typeof(Button));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(pai, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(520f, 90f);
            rt.anchoredPosition = _vibrationButtonPosition;

            Image fundo = go.GetComponent<Image>();
            if (modeloFundo != null)
            {
                fundo.sprite = modeloFundo.sprite;
                fundo.type = modeloFundo.type;
                fundo.color = modeloFundo.color;
                fundo.pixelsPerUnitMultiplier = modeloFundo.pixelsPerUnitMultiplier;
            }

            GameObject textoGo = Instantiate(_sliderSfxText.gameObject, rt);
            textoGo.name = "VibrationText";
            foreach (LocalizedText lt in textoGo.GetComponentsInChildren<LocalizedText>(true)) Destroy(lt);
            RectTransform trt = textoGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.pivot = new Vector2(0.5f, 0.5f);
            // Fica dentro da moldura (sem encostar na borda), como o texto do idioma
            trt.offsetMin = new Vector2(45f, 12f);
            trt.offsetMax = new Vector2(-45f, -12f);

            _vibrationButton = go.GetComponent<Button>();
            _vibrationButton.targetGraphic = fundo;
            _vibrationText = textoGo.GetComponent<TMP_Text>();
            _vibrationText.alignment = TextAlignmentOptions.Center;
            _vibrationText.enableAutoSizing = true; // frase maior (inglês) diminui em vez de vazar
            _vibrationText.fontSizeMin = 14f;
            _vibrationText.overflowMode = TextOverflowModes.Truncate;
            _vibrationText.raycastTarget = false;
        }

        if (_vibrationButton != null)
            _vibrationButton.onClick.AddListener(OnVibrationClicked);
    }

    public void OnLanguageDropdownChanged(int index)
    {
        switch (index)
        {
            case 0:
                LocalizationManager.SetLanguage("pt-BR");
                break;
            case 1:
                LocalizationManager.SetLanguage("en-US");
                break;
                // case 2: LocalizationManager.SetLanguage("es-ES"); // Futuro!
        }
    }
}