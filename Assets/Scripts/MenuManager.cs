using UnityEngine;
using UnityEngine.SceneManagement;
using DG.Tweening;
using TMPro;

public class MenuManager : MonoBehaviour
{
    [Header("Splash Screen")]
    [SerializeField] private CanvasGroup _splashCanvasGroup;
    [SerializeField] private float _splashDuration = 2f;

    [Header("Painéis")]
    [SerializeField] private GameObject _splashPanel;
    [SerializeField] private GameObject _mainMenuPanel;
    [SerializeField] private GameObject _storePanel;

    // VARIÁVEL DE CONTROLE: Lembra se a logo já foi exibida nesta sessão do jogo
    private static bool _hasShownSplash = false;

    private void Start()
    {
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
    }

    // --- FUNÇÕES DOS BOTÕES ---

    public void OnPlayButtonClicked()
    {
        SceneManager.LoadScene("BattleScene");
    }

    public void OnStoreButtonClicked()
    {
        //TESTES
        SaveManager.Instance.dados.moedas = 1000;
        SaveManager.Instance.SalvarJogo();

        _storePanel.SetActive(true);
    }

    public void OnBackButtonClicked()
    {
        _storePanel.SetActive(false);
        _mainMenuPanel.SetActive(true);
    }
}