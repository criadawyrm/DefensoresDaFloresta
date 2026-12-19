using UnityEngine;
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

    [Header("Dependências")]
    [SerializeField] private LevelManager _levelManager;

    private int _tutorialStep = 0;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void OnEnable()
    {
        ShieldController.OnShieldMovedToLane += HandleShieldMove;
    }

    private void OnDisable()
    {
        ShieldController.OnShieldMovedToLane -= HandleShieldMove;
    }

    public void StartTutorialSequence()
    {
        Debug.Log("aqui1");

        // Garante a trava assim que a tela abre
        if (ShieldController.Instance != null)
        {
            ShieldController.Instance.IsLocked = true;
            ShieldController.Instance.AllowedLane = -1;
        }

        _tutorialPanel.SetActive(true);
        _tutorialStep = 0;
        ShowCurrentStep();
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

                _dialogImage.sprite = _dialogSpritesArqueiro;
                _dialogText.text = LocalizationManager.Get($"tutorial_conversation{_tutorialStep}");
                _nextButton.SetActive(true);
                break;
            case 1:
                // Passo 1: TOTALMENTE TRAVADO
                if (ShieldController.Instance != null) ShieldController.Instance.IsLocked = true;

                _dialogImage.sprite = _dialogSpritesPaje;
                _dialogText.text = LocalizationManager.Get($"tutorial_conversation{_tutorialStep}");
                _nextButton.SetActive(true);
                break;
            case 2:
                // Passo 2: TOTALMENTE TRAVADO
                if (ShieldController.Instance != null) ShieldController.Instance.IsLocked = true;

                _dialogImage.sprite = _dialogSpritesPaje;
                _dialogText.text = LocalizationManager.Get($"tutorial_conversation{_tutorialStep}");
                _nextButton.SetActive(true);
                break;
            case 3:
                // Passo 3: TOTALMENTE TRAVADO
                if (ShieldController.Instance != null) ShieldController.Instance.IsLocked = true;

                _dialogImage.sprite = _dialogSpritesPaje;
                _dialogText.text = LocalizationManager.Get($"tutorial_conversation{_tutorialStep}");
                _nextButton.SetActive(true);
                break;

            case 4:
                // Passo 4: DESTRAVA, MAS SÓ DEIXA IR PARA A ESQUERDA (Trilha 0)
                _dialogImage.sprite = _dialogSpritesPaje;
                _dialogText.text = LocalizationManager.Get($"tutorial_conversation{_tutorialStep}");
                _nextButton.SetActive(false);

                if (ShieldController.Instance != null)
                {
                    ShieldController.Instance.IsLocked = false;
                    ShieldController.Instance.AllowedLane = 0;
                }
                break;

            case 5:
                // Passo 5: SÓ DEIXA IR PARA O CENTRO (Trilha 1)
                _dialogImage.sprite = _dialogSpritesPaje;
                _dialogText.text = LocalizationManager.Get($"tutorial_conversation{_tutorialStep}");
                if (ShieldController.Instance != null)
                    ShieldController.Instance.AllowedLane = 1;
                break;

            case 6:
                // Passo 6: SÓ DEIXA IR PARA A DIREITA (Trilha 2)
                _dialogImage.sprite = _dialogSpritesPaje;
                _dialogText.text = LocalizationManager.Get($"tutorial_conversation{_tutorialStep}");
                if (ShieldController.Instance != null)
                    ShieldController.Instance.AllowedLane = 2;
                break;

            case 7:
                // Passo 7: TRAVA DE NOVO PARA O REI TERMINAR DE FALAR
                _dialogImage.sprite = _dialogSpritesArqueiro;
                _dialogText.text = LocalizationManager.Get($"tutorial_conversation{_tutorialStep}");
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

        _tutorialPanel.SetActive(false);

        if (_levelManager != null)
            _levelManager.FinishTutorialAndStartGame();
    }
}