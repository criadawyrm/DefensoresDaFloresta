using UnityEngine;
using UnityEngine.UI;

public class SkillButton : MonoBehaviour
{
    [Header("Configurações UI")]
    [SerializeField] private Button _button;
    [Tooltip("Uma imagem preta com transparência (Alpha) que fica por cima do botão. O 'Image Type' dela deve ser 'Filled'.")]
    [SerializeField] private Image _cooldownOverlay;

    [Header("Atributos da Habilidade")]
    [SerializeField] private float _baseCooldownTime = 15f; // 15 segundos para carregar

    private float _currentCooldown = 0f;
    private bool _isReady = true;

    private void Start()
    {
        // Garante que o botão já comece pronto para usar
        _cooldownOverlay.fillAmount = 0f;
        _isReady = true;
    }

    private void Update()
    {
        if (!_isReady)
        {
            // Diminui o tempo
            _currentCooldown -= Time.deltaTime;

            // Atualiza a "tampinha" preta do botão descendo/subindo
            _cooldownOverlay.fillAmount = _currentCooldown / _baseCooldownTime;

            if (_currentCooldown <= 0f)
            {
                _isReady = true;
                _button.interactable = true;
            }
        }
    }

    // Função que será chamada no OnClick() do botão na Unity
    public void OnSkillClicked()
    {
        if (!_isReady) return;

        // 1. Inicia o Cooldown
        _isReady = false;
        _currentCooldown = _baseCooldownTime;
        _button.interactable = false;
        _cooldownOverlay.fillAmount = 1f;

        // 2. Avisa o LevelManager que o próximo tiro será de fogo!
        LevelManager levelManager = FindFirstObjectByType<LevelManager>();
        if (levelManager != null)
        {
            levelManager.ActivateFireArrow();
        }

        // Toca um sonzinho de ativação (se quiser)
        // AudioManager.Instance.PlaySFX(AudioManager.Instance.skillActivateClip);
    }
}