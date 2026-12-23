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
    [Tooltip("Opcional. Sem sprite próprio, a Flecha de Gelo usa a flecha comum pintada de azul.")]
    [SerializeField] private Sprite _iceSprite;
    [SerializeField] private Color _iceTint = new Color(0.55f, 0.85f, 1f, 1f);
    [Tooltip("Opcional. Sem sprite próprio, a Flecha de Veneno usa a flecha comum pintada de verde.")]
    [SerializeField] private Sprite _poisonSprite;
    [SerializeField] private Color _poisonTint = new Color(0.55f, 1f, 0.4f, 1f);
    [Tooltip("Opcional. Sem sprite próprio, a Flecha de Raio usa a flecha comum pintada de roxo.")]
    [SerializeField] private Sprite _lightningSprite;
    [SerializeField] private Color _lightningTint = new Color(0.8f, 0.6f, 1f, 1f);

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

    public void OnSpawn(TipoFlecha poder = TipoFlecha.Normal)
    {
        if (_visualsRoot == null) return;

        // Limpa animações antigas. O giro tem repetição infinita: DOComplete não
        // para esse tipo de animação, então ele precisa ser apagado à parte (antes,
        // cada arremesso deixava um giro rodando para sempre, e o jogo ia ficando
        // mais pesado ao longo da partida).
        _spinTween?.Kill();
        _spinTween = null;
        _visualsRoot.DOComplete();

        // Reseta usando os SEUS valores do Inspector
        _visualsRoot.localScale = _baseScale;
        _visualsRoot.localRotation = _baseRotation;

        // --- MÁGICA DA TROCA DE SPRITE ---
        if (_spriteRenderer != null)
        {
            _spriteRenderer.color = Color.white;

            if (poder == TipoFlecha.Fogo && _fireSprite != null)
            {
                _spriteRenderer.sprite = _fireSprite; // Pega fogo!
            }
            else if (poder == TipoFlecha.Gelo)
                AplicarVisual(_iceSprite, _iceTint);
            else if (poder == TipoFlecha.Veneno)
                AplicarVisual(_poisonSprite, _poisonTint);
            else if (poder == TipoFlecha.Raio)
                AplicarVisual(_lightningSprite, _lightningTint);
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

    // Usa o sprite próprio da flecha; sem ele, a flecha comum pintada da cor do poder
    private void AplicarVisual(Sprite proprio, Color tinta)
    {
        if (proprio != null)
        {
            _spriteRenderer.sprite = proprio;
            return;
        }
        _spriteRenderer.sprite = _normalSprite != null ? _normalSprite : _fallbackSprite;
        _spriteRenderer.color = tinta;
    }

    public void OnDespawn()
    {
        // Mata a animação atual para não rodar em background enquanto o objeto dorme no pool
        _spinTween?.Kill();
        _spinTween = null;
        if (_visualsRoot != null) _visualsRoot.DOComplete();
    }
}