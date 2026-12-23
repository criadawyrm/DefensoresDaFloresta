using UnityEngine;
using DG.Tweening;

public class ShieldVisuals : MonoBehaviour
{
    [Header("Transforms")]
    [SerializeField] private Transform _visualsRoot;

    [Header("Sprite")]
    [SerializeField] private SpriteRenderer _mainSpriteRenderer; // Referência direta ao Sprite do Soldado/Escudo

    [Header("Juice Settings")]
    [SerializeField] private float _tiltMultiplier = -2f;
    [SerializeField] private float _maxTiltAngle = 25f; // Reduzi um pouco, já que o corpo todo vai inclinar
    [SerializeField] private float _tiltLerpSpeed = 15f;

    private float _currentTiltAngle;

    // (Removido o DOTween.Init daqui: ele ligava a "reciclagem" de animações só
    // quando a batalha era aberta direto no editor. O jogo usa as configurações
    // do DOTween Utility Panel, iguais no editor e no celular.)

    public void UpdateMovementTilt(float velocityX)
    {
        float targetTilt = Mathf.Clamp(velocityX * _tiltMultiplier, -_maxTiltAngle, _maxTiltAngle);
        _currentTiltAngle = Mathf.Lerp(_currentTiltAngle, targetTilt, Time.fixedDeltaTime * _tiltLerpSpeed);

        _visualsRoot.localRotation = Quaternion.Euler(0, 0, _currentTiltAngle);
    }

    public void PlayBlockFeedback()
    {
        _visualsRoot.DOComplete();

        // Squash & Stretch focado no impacto de cima para baixo
        _visualsRoot.DOPunchScale(new Vector3(0.25f, -0.25f, 0f), 0.2f, vibrato: 6, elasticity: 1f);

        // Color Flash Branco (Hit Stop visual). Evitamos o vermelho aqui para não confundir com o exército aliado
        if (_mainSpriteRenderer != null)
        {
            _mainSpriteRenderer.DOComplete();
            _mainSpriteRenderer.DOColor(Color.white, 0.05f).SetLoops(2, LoopType.Yoyo).ChangeStartValue(new Color(2f, 2f, 2f)); // Usando overbright para um flash intenso
        }
    }
}