using UnityEngine;
using System;

public class Tree : MonoBehaviour
{
    [SerializeField] private int _maxHp;
    private int _currentHp;

    [Header("Visual por estado de vida")]
    [Tooltip("SpriteRenderer que mostra a árvore. Hoje é o fundo da batalha (Environment_Background), que troca a tela inteira.")]
    [SerializeField] private SpriteRenderer _visual;
    [SerializeField] private Sprite _spriteSaudavel;   // vida acima de 67%
    [SerializeField] private Sprite _spriteFerida;     // de 67% até 34%
    [SerializeField] private Sprite _spriteCritica;    // abaixo de 34%
    [SerializeField] private Sprite _spriteDerrubada;  // vida zerada
    [Tooltip("Acima desta fração da vida a árvore aparece saudável.")]
    [SerializeField, Range(0f, 1f)] private float _limiteFerida = 0.67f;
    [Tooltip("Abaixo ou igual a esta fração da vida a árvore aparece crítica.")]
    [SerializeField, Range(0f, 1f)] private float _limiteCritica = 0.34f;

    // Evento que envia a Vida Atual e a Vida Máxima
    public event Action<int, int> OnHealthChanged;
    public event Action OnTreeDestroyed;
    public event Action OnDied; // AQUI ESTÁ O EVENTO FALTANDO!

    private void Start()
    {
        // Se o UpgradeManager existir, puxamos a vida dele. Se não (testes), usamos um valor padrão.
        if (UpgradeManager.Instance != null)
        {
            _maxHp = UpgradeManager.Instance.GetTreeMaxHp();
        }
        else
        {
            _maxHp = 10; // Valor fallback
        }

        // A LINHA QUE FALTAVA: Preenche a vida atual com o valor máximo!
        _currentHp = _maxHp;
        UpdateVisualState();

        // Dispara o evento no Start para a UI se configurar
        OnHealthChanged?.Invoke(_currentHp, _maxHp);
    }

    // Iara: cura uma fração da vida máxima
    public void Curar(float fracao)
    {
        if (_currentHp <= 0 || _currentHp >= _maxHp) return;
        int antes = _currentHp;
        _currentHp = Mathf.Min(_maxHp, _currentHp + Mathf.Max(1, Mathf.RoundToInt(_maxHp * fracao)));
        UpdateVisualState();
        OnHealthChanged?.Invoke(_currentHp, _maxHp);
        if (DamagePopupManager.Instance != null)
            DamagePopupManager.Instance.ShowText("+" + (_currentHp - antes), transform.position + Vector3.up * 0.8f);
    }

    public void TakeDamage(int damage)
    {
        if (_currentHp <= 0) return;

        _currentHp = Mathf.Max(0, _currentHp - damage);
        UpdateVisualState();

        // Avisa a HUD que tomamos dano!
        OnHealthChanged?.Invoke(_currentHp, _maxHp);

        // Tremor forte quando a Árvore sofre dano!
        if (CameraShakeManager.Instance != null)
            CameraShakeManager.Instance.TreeDamageShake();
        Vibracao.Forte();

        // NOVA LINHA: Toca o som de impacto na pedra/madeira da árvore!
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.treeHitClip);

        if (_currentHp <= 0)
        {
            OnTreeDestroyed?.Invoke();
            Die();
        }
    }
    // Troca a imagem da árvore conforme a fração de vida restante.
    private void UpdateVisualState()
    {
        if (_visual == null) return;

        Sprite sprite;
        if (_currentHp <= 0)
            sprite = _spriteDerrubada;
        else
        {
            float fracao = _maxHp > 0 ? (float)_currentHp / _maxHp : 0f;
            if (fracao > _limiteFerida) sprite = _spriteSaudavel;
            else if (fracao > _limiteCritica) sprite = _spriteFerida;
            else sprite = _spriteCritica;
        }

        if (sprite != null) _visual.sprite = sprite;
    }

    private void Die()
    {
        // 1. Avisa o HUDManager para exibir a tela de Game Over
        OnDied?.Invoke();

        // 2. (Opcional) Desativa o objeto da árvore ou toca uma animação de poeira
        // gameObject.SetActive(false); 
    }
}