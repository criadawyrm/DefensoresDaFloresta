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

    // O nome exato da sua cena de menu
    private string _menuSceneName = "MenuScene";

    // O OnEnable roda toda vez que o painel é ativado (quando o jogador clica para abrir)
    private void OnEnable()
    {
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