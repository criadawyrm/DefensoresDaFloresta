using UnityEngine;
using DG.Tweening;

[RequireComponent(typeof(BoxCollider2D))]
public class Ally : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private int _maxHp = 100;

    [Header("References (Auto-buscados no filho 'Visuals' se vazios)")]
    [SerializeField] private SpriteRenderer _spriteRenderer;
    [SerializeField] private HealthDisplay _healthDisplay;

    private Animator _animator;
    private int _currentHp;

    private void Awake()
    {
        // Busca automaticamente o SpriteRenderer e Animator no filho (Visuals)
        if (_spriteRenderer == null)
            _spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        _animator = GetComponentInChildren<Animator>();
    }

    private void Start()
    {
        // 1. Pega a vida atualizada do UpgradeManager ou faz fallback seguro no SaveManager
        if (UpgradeManager.Instance != null)
        {
            _maxHp = UpgradeManager.Instance.GetArcherMaxHp();
        }
        else if (SaveManager.Instance != null)
        {
            // Fallback caso abra uma cena de teste sem o UpgradeManager
            _maxHp = 100 + (SaveManager.Instance.dados.nivelDano * 10);
        }

        _currentHp = _maxHp;

        if (_healthDisplay != null)
        {
            _healthDisplay.UpdateHealth(_currentHp);
        }
    }

    public void TakeDamage(int damage)
    {
        if (_currentHp <= 0) return;

        // Toca o som de impacto
        if (AudioManager.Instance != null && AudioManager.Instance.allyHitClip != null)
        {
            AudioManager.Instance.PlaySFX(AudioManager.Instance.allyHitClip);
        }

        _currentHp -= damage;

        if (_healthDisplay != null)
        {
            _healthDisplay.UpdateHealth(_currentHp);
        }

        // Pisca em vermelho no SpriteRenderer que está dentro de Visuals
        if (_spriteRenderer != null)
        {
            _spriteRenderer.DOComplete();
            _spriteRenderer.DOColor(Color.red, 0.1f)
                           .SetLoops(2, LoopType.Yoyo)
                           .ChangeStartValue(Color.white);
        }

        if (_currentHp <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        if (_spriteRenderer != null)
            _spriteRenderer.DOComplete();

        if (AudioManager.Instance != null && AudioManager.Instance.allyDeathClip != null)
        {
            AudioManager.Instance.PlaySFX(AudioManager.Instance.allyDeathClip);
        }

        // Sai da partida. Só desliga (não destrói) para a Iara poder reviver.
        gameObject.SetActive(false);
    }

    public bool Vivo => _currentHp > 0;

    // Iara: cura uma fração da vida máxima (só quem está vivo)
    public void Curar(float fracao)
    {
        if (_currentHp <= 0) return;
        int antes = _currentHp;
        _currentHp = Mathf.Min(_maxHp, _currentHp + Mathf.Max(1, Mathf.RoundToInt(_maxHp * fracao)));
        if (_healthDisplay != null) _healthDisplay.UpdateHealth(_currentHp);
        BrilhoDeCura();
        MostrarCura(_currentHp - antes);
    }

    // Iara no nível máximo: volta para a partida com uma fração da vida
    public void Reviver(float fracao)
    {
        if (_currentHp > 0) return;
        _currentHp = Mathf.Max(1, Mathf.RoundToInt(_maxHp * fracao));
        gameObject.SetActive(true);
        if (_healthDisplay != null) _healthDisplay.UpdateHealth(_currentHp);
        transform.DOComplete();
        transform.DOPunchScale(Vector3.one * 0.25f, 0.4f, 6, 0.6f);
        BrilhoDeCura();
        MostrarCura(_currentHp);
    }

    private void BrilhoDeCura()
    {
        if (_spriteRenderer == null) return;
        _spriteRenderer.DOComplete();
        _spriteRenderer.DOColor(new Color(0.55f, 0.9f, 1f, 1f), 0.25f)
                       .SetLoops(2, LoopType.Yoyo)
                       .ChangeStartValue(Color.white);
    }

    private void MostrarCura(int quanto)
    {
        if (quanto > 0 && DamagePopupManager.Instance != null)
            DamagePopupManager.Instance.ShowText("+" + quanto, transform.position + Vector3.up * 0.6f);
    }
}