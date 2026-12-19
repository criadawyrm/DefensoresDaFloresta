using UnityEngine;
using DG.Tweening;

public class ProjectileVisuals : MonoBehaviour
{
    [Header("Animação")]
    [SerializeField] private Transform _visualsRoot;
    [SerializeField] private bool _spinContinuously;

    [Header("Troca de Sprites (Apenas para Aliados)")]
    [SerializeField] private SpriteRenderer _spriteRenderer;
    [SerializeField] private Sprite _normalSprite;
    [SerializeField] private Sprite _fireSprite;

    private Tween _spinTween;
    private Vector3 _baseScale;
    private Quaternion _baseRotation;

    // Guarda o sprite original caso seja o machado do inimigo e não tenha sprite normal configurado
    private Sprite _fallbackSprite;

    private void Awake()
    {
        if (_visualsRoot != null)
        {
            // Salva a escala e rotação exatas que você configurou lá no Inspector do Prefab
            _baseScale = _visualsRoot.localScale;
            _baseRotation = _visualsRoot.localRotation;
        }

        if (_spriteRenderer != null)
        {
            _fallbackSprite = _spriteRenderer.sprite;
        }
    }

    // MUDANÇA: Agora recebe o aviso se é um ataque especial!
    public void OnSpawn(bool isSpecialAttack = false)
    {
        if (_visualsRoot == null) return;

        // Limpa animações antigas
        _visualsRoot.DOComplete();

        // Reseta usando os SEUS valores do Inspector
        _visualsRoot.localScale = _baseScale;
        _visualsRoot.localRotation = _baseRotation;

        // --- MÁGICA DA TROCA DE SPRITE ---
        if (_spriteRenderer != null)
        {
            if (isSpecialAttack && _fireSprite != null)
            {
                _spriteRenderer.sprite = _fireSprite; // Pega fogo!
            }
            else if (_normalSprite != null)
            {
                _spriteRenderer.sprite = _normalSprite; // Flecha comum
            }
            else
            {
                _spriteRenderer.sprite = _fallbackSprite; // Prevenção para o machado do inimigo
            }
        }
        // ---------------------------------

        if (_spinContinuously)
        {
            _spinTween = _visualsRoot.DORotate(new Vector3(0, 0, 360), 0.5f, RotateMode.FastBeyond360)
                                     .SetLoops(-1, LoopType.Restart)
                                     .SetRelative()
                                     .SetEase(Ease.Linear);
        }
    }

    public void OnDespawn()
    {
        // Mata a animação atual para não rodar em background enquanto o objeto dorme no pool
        _spinTween?.Kill();
        _visualsRoot.DOComplete();
    }
}