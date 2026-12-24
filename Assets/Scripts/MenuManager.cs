using UnityEngine;
using UnityEngine.SceneManagement;
using DG.Tweening;
using TMPro;
using UnityEngine.UI;

public class MenuManager : MonoBehaviour
{
    [Header("Splash Screen")]
    [SerializeField] private CanvasGroup _splashCanvasGroup;
    [SerializeField] private float _splashDuration = 2f;

    [Header("Painéis")]
    [SerializeField] private GameObject _splashPanel;
    [SerializeField] private GameObject _mainMenuPanel;
    [SerializeField] private GameObject _storePanel;

    [Header("Login Diário")]
    [SerializeField] private LoginDiarioUI _loginDiario;

    // VARIÁVEL DE CONTROLE: Lembra se a logo já foi exibida nesta sessão do jogo
    private static bool _hasShownSplash = false;

    private void Start()
    {
        CriarBotaoModoTeste();
        _storePanel.SetActive(false);
        _splashPanel.SetActive(false);
        _mainMenuPanel.SetActive(false);

        // Se a logo JÁ foi exibida antes, pula direto para o Menu Principal!
        if (_hasShownSplash)
        {
            _splashPanel.SetActive(false);

            // Lê o bilhete. Se for igual a 1, significa que o jogador apertou o botão na tela de Game Over
            if (SaveManager.Instance.dados.OpenUpgradesOnLoad == 1)
            {
                // Bilhete usado: limpa para não abrir a loja de novo na próxima vez
                SaveManager.Instance.dados.OpenUpgradesOnLoad = 0;
                SaveManager.Instance.SalvarJogo();

                // O menu principal fica ligado por trás da loja, como quando a
                // loja é aberta pelo botão do menu (senão o fundo fica azul)
                _mainMenuPanel.SetActive(true);
                _storePanel.SetActive(true);
            }
            else
            {
                _mainMenuPanel.SetActive(true);
                MostrarLoginDiario();
            }
        }
        else
        {
            // É a primeira vez que o jogo abriu: mostra a logo e marca como true
            _hasShownSplash = true;

            _splashPanel.SetActive(true);
            _mainMenuPanel.SetActive(false);
            _splashCanvasGroup.alpha = 0f;
            PlaySplashSequence();
        }
    }

    private void PlaySplashSequence()
    {
        Sequence splashSeq = DOTween.Sequence();

        splashSeq.Append(_splashCanvasGroup.DOFade(1f, 1f))
                 .AppendInterval(_splashDuration)
                 .Append(_splashCanvasGroup.DOFade(0f, 1f))
                 .OnComplete(ShowMainMenu);
    }

    private void ShowMainMenu()
    {
        _splashPanel.SetActive(false);
        _mainMenuPanel.SetActive(true);
        MostrarLoginDiario();
    }

    // --- FUNÇÕES DOS BOTÕES ---

    public void OnPlayButtonClicked()
    {
        SceneManager.LoadScene("BattleScene");
    }

    public void OnStoreButtonClicked()
    {
        // TESTE: com o modo teste ligado, abrir a loja deixa 1000 diamantes
        if (SaveManager.Instance.dados.modoTeste)
        {
            SaveManager.Instance.dados.moedas = 1000;
            SaveManager.Instance.SalvarJogo();
        }

        _storePanel.SetActive(true);
    }

    // --- MODO TESTE ---
    // Botão criado ao lado do RESET (como filho dele, para sumir junto com a loja aberta)
    [Header("Testes")]
    [SerializeField] private Button _resetButton;
    private TMP_Text _modoTesteTexto;

    private void CriarBotaoModoTeste()
    {
        if (_resetButton == null)
        {
            GameObject reset = GameObject.Find("Btn_Reset");
            if (reset != null) _resetButton = reset.GetComponent<Button>();
        }
        if (_resetButton == null)
        {
            Debug.LogWarning("[Modo Teste] Btn_Reset não encontrado: botão de modo teste não foi criado.");
            return;
        }

        GameObject go = Instantiate(_resetButton.gameObject, _resetButton.transform);
        go.name = "Btn_ModoTeste";
        foreach (LocalizedText lt in go.GetComponentsInChildren<LocalizedText>(true)) Destroy(lt);

        RectTransform rt = go.GetComponent<RectTransform>();
        RectTransform pai = _resetButton.GetComponent<RectTransform>();
        // Logo abaixo do RESET (filho dele: some junto quando a loja abre)
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(0f, -10f);
        rt.sizeDelta = pai.sizeDelta;
        rt.localScale = Vector3.one;
        go.SetActive(true);

        // Azul, para não parecer um segundo RESET
        Image img = go.GetComponent<Image>();
        if (img != null) img.color = new Color(0.1f, 0.3f, 0.7f, 1f);

        Button btn = go.GetComponent<Button>();
        btn.onClick = new Button.ButtonClickedEvent(); // tira o RESET copiado
        btn.onClick.AddListener(AlternarModoTeste);

        _modoTesteTexto = go.GetComponentInChildren<TMP_Text>(true);
        if (_modoTesteTexto != null)
        {
            // "MODO TESTE: LIGADO" é maior que "RESET": diminui para caber no botão
            RectTransform trt = _modoTesteTexto.rectTransform;
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(20f, 12f); trt.offsetMax = new Vector2(-20f, -12f);
            _modoTesteTexto.enableAutoSizing = true;
            _modoTesteTexto.fontSizeMin = 12f;
            _modoTesteTexto.fontSizeMax = Mathf.Max(_modoTesteTexto.fontSize, 30f);
        }
        AtualizarBotaoModoTeste();
        LocalizationManager.OnLanguageChanged += AtualizarBotaoModoTeste; // troca de idioma com o botão na tela
#if UNITY_EDITOR
        Debug.Log("[Modo Teste] Botão criado abaixo do RESET. Modo teste: " + (SaveManager.Instance.dados.modoTeste ? "LIGADO" : "DESLIGADO"));
#endif
    }

    private void OnDestroy()
    {
        LocalizationManager.OnLanguageChanged -= AtualizarBotaoModoTeste;
    }

    private void AlternarModoTeste()
    {
        DadosDoJogador d = SaveManager.Instance.dados;
        d.modoTeste = !d.modoTeste;
        SaveManager.Instance.SalvarJogo();
        AtualizarBotaoModoTeste();
    }

    private void AtualizarBotaoModoTeste()
    {
        if (_modoTesteTexto == null) return;
        bool ligado = SaveManager.Instance.dados.modoTeste;
        _modoTesteTexto.text = LocalizationManager.Get(ligado ? "btn_test_mode_on" : "btn_test_mode_off");
        _modoTesteTexto.color = ligado ? new Color(0.55f, 1f, 0.45f, 1f) : Color.white;
    }

    private void MostrarLoginDiario()
    {
        if (_loginDiario == null) return;
        Canvas canvas = _mainMenuPanel.GetComponentInParent<Canvas>();
        if (canvas != null) _loginDiario.MostrarSeDisponivel(canvas.rootCanvas.transform);
    }

    public void OnBackButtonClicked()
    {
        _storePanel.SetActive(false);
        _mainMenuPanel.SetActive(true);
        MostrarLoginDiario();
    }
}