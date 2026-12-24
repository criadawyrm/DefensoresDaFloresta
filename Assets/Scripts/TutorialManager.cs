using UnityEngine;
using DG.Tweening;
using TMPro;
using UnityEngine.UI;

public class TutorialManager : MonoBehaviour
{
    public static TutorialManager Instance { get; private set; }

    [Header("UI do Tutorial")]
    [SerializeField] private GameObject _tutorialPanel;
    [SerializeField] private TextMeshProUGUI _dialogText;
    [SerializeField] private Image _dialogImage;
    [SerializeField] private Sprite _dialogSpritesPaje;
    [SerializeField] private Sprite _dialogSpritesArqueiro;
    [SerializeField] private GameObject _nextButton;

    [Header("Animações")]
    [Tooltip("Letras por segundo no efeito de digitação.")]
    [SerializeField] private float _lettersPerSecond = 45f;
    [Tooltip("Cor do nome de quem está falando.")]
    [SerializeField] private Color _speakerNameColor = new Color(1f, 0.8f, 0.3f);

    [Header("Dependências")]
    [SerializeField] private LevelManager _levelManager;

    private int _tutorialStep = 0;
    private Tween _typingTween;
    private Tween _nextPulseTween;
    private Sprite _lastSpeaker;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void OnEnable()
    {
        ShieldController.OnShieldMovedToLane += HandleShieldMove;
        LocalizationManager.OnLanguageChanged += AoTrocarIdioma;
    }

    private void OnDisable()
    {
        ShieldController.OnShieldMovedToLane -= HandleShieldMove;
        LocalizationManager.OnLanguageChanged -= AoTrocarIdioma;
    }

    // Idioma trocado na pausa durante o tutorial: reescreve a fala atual já completa
    private void AoTrocarIdioma()
    {
        if (_lastSpeaker == null || _dialogText == null || !_dialogText.gameObject.activeInHierarchy) return;
        _typingTween?.Kill();
        _dialogText.text = TextoDaFala(_lastSpeaker);
        _dialogText.maxVisibleCharacters = 99999;
    }

    private string TextoDaFala(Sprite speaker)
    {
        string nameKey = speaker == _dialogSpritesPaje ? "tutorial_speaker_paje" : "tutorial_speaker_archer";
        string color = ColorUtility.ToHtmlStringRGB(_speakerNameColor);
        return $"<b><color=#{color}>{LocalizationManager.Get(nameKey)}</color></b>\n"
             + LocalizationManager.Get($"tutorial_conversation{_tutorialStep}");
    }

    public void StartTutorialSequence()
    {
        // Garante a trava assim que a tela abre
        if (ShieldController.Instance != null)
        {
            ShieldController.Instance.IsLocked = true;
            ShieldController.Instance.AllowedLane = -1;
        }

        _tutorialPanel.SetActive(true);

        // Painel "salta" ao abrir
        Transform panel = _tutorialPanel.transform;
        panel.DOKill();
        panel.localScale = Vector3.one * 0.8f;
        panel.DOScale(1f, 0.35f).SetEase(Ease.OutBack);

        // Botão de avançar pulsa de leve para chamar atenção
        if (_nextButton != null)
        {
            _nextPulseTween?.Kill();
            _nextButton.transform.localScale = Vector3.one;
            _nextPulseTween = _nextButton.transform
                .DOScale(1.08f, 0.6f).SetEase(Ease.InOutSine).SetLoops(-1, LoopType.Yoyo);
        }

        _lastSpeaker = null;
        _tutorialStep = 0;
        ShowCurrentStep();
    }

    // Ligado ao botão de avançar: se o texto ainda está sendo "digitado",
    // o primeiro toque mostra o texto inteiro; o segundo avança.
    public void OnNextButton()
    {
        if (_typingTween != null && _typingTween.IsActive() && _typingTween.IsPlaying())
        {
            _typingTween.Complete();
            return;
        }
        NextStep();
    }

    public void NextStep()
    {
        _tutorialStep++;
        ShowCurrentStep();
    }

    private void ShowCurrentStep()
    {
        switch (_tutorialStep)
        {
            case 0:
                // Passo 0: TOTALMENTE TRAVADO
                if (ShieldController.Instance != null) ShieldController.Instance.IsLocked = true;

                ShowDialog(_dialogSpritesArqueiro);
                _nextButton.SetActive(true);
                break;
            case 1:
                // Passo 1: TOTALMENTE TRAVADO
                if (ShieldController.Instance != null) ShieldController.Instance.IsLocked = true;

                ShowDialog(_dialogSpritesPaje);
                _nextButton.SetActive(true);
                break;
            case 2:
                // Passo 2: TOTALMENTE TRAVADO
                if (ShieldController.Instance != null) ShieldController.Instance.IsLocked = true;

                ShowDialog(_dialogSpritesPaje);
                _nextButton.SetActive(true);
                break;
            case 3:
                // Passo 3: TOTALMENTE TRAVADO
                if (ShieldController.Instance != null) ShieldController.Instance.IsLocked = true;

                ShowDialog(_dialogSpritesPaje);
                _nextButton.SetActive(true);
                break;

            case 4:
                // Passo 4: DESTRAVA, MAS SÓ DEIXA IR PARA A ESQUERDA (Trilha 0)
                ShowDialog(_dialogSpritesPaje);
                _nextButton.SetActive(false);

                if (ShieldController.Instance != null)
                {
                    ShieldController.Instance.IsLocked = false;
                    ShieldController.Instance.AllowedLane = 0;
                }
                break;

            case 5:
                // Passo 5: SÓ DEIXA IR PARA O CENTRO (Trilha 1)
                ShowDialog(_dialogSpritesPaje);
                if (ShieldController.Instance != null)
                    ShieldController.Instance.AllowedLane = 1;
                break;

            case 6:
                // Passo 6: SÓ DEIXA IR PARA A DIREITA (Trilha 2)
                ShowDialog(_dialogSpritesPaje);
                if (ShieldController.Instance != null)
                    ShieldController.Instance.AllowedLane = 2;
                break;

            case 7:
                // Passo 7: TRAVA DE NOVO PARA O REI TERMINAR DE FALAR
                ShowDialog(_dialogSpritesArqueiro);
                _nextButton.SetActive(true);

                if (ShieldController.Instance != null)
                {
                    ShieldController.Instance.IsLocked = true;
                    ShieldController.Instance.AllowedLane = -1;
                }
                break;

            case 8:
                CompleteTutorial();
                break;
        }
    }

    // Mostra a fala do passo atual: nome de quem fala em destaque, retrato
    // com um "pulo" quando troca de personagem e o texto sendo digitado.
    private void ShowDialog(Sprite speaker)
    {
        _dialogImage.sprite = speaker;
        _dialogImage.preserveAspect = true;

        if (speaker != _lastSpeaker)
        {
            Transform portrait = _dialogImage.transform;
            portrait.DOKill();
            portrait.localScale = Vector3.one;
            portrait.DOPunchScale(Vector3.one * 0.12f, 0.35f, 6, 0.6f);
            _lastSpeaker = speaker;
        }

        _dialogText.text = TextoDaFala(speaker);

        // Efeito de digitação
        _typingTween?.Kill();
        _dialogText.ForceMeshUpdate();
        int total = _dialogText.textInfo.characterCount;
        _dialogText.maxVisibleCharacters = 0;
        _typingTween = DOTween.To(() => _dialogText.maxVisibleCharacters,
                                  v => _dialogText.maxVisibleCharacters = v,
                                  total, total / Mathf.Max(1f, _lettersPerSecond))
                              .SetEase(Ease.Linear);
    }

    private void HandleShieldMove(int laneIndex)
    {
        if (_tutorialStep == 4 && laneIndex == 0) NextStep();
        else if (_tutorialStep == 5 && laneIndex == 1) NextStep();
        else if (_tutorialStep == 6 && laneIndex == 2) NextStep();
    }

    public void CompleteTutorial()
    {
        // FIM DO TUTORIAL: O ESCUDO GANHA LIBERDADE TOTAL!
        if (ShieldController.Instance != null)
        {
            ShieldController.Instance.IsLocked = false;
            ShieldController.Instance.AllowedLane = -1;
        }

        SaveManager.Instance.dados.TutorialCompleted = 1;
        SaveManager.Instance.SalvarJogo();

        _typingTween?.Kill();
        _nextPulseTween?.Kill();
        _tutorialPanel.SetActive(false);

        if (_levelManager != null)
            _levelManager.FinishTutorialAndStartGame();
    }
}