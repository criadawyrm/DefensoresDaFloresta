using UnityEngine;
using System;
using DG.Tweening;

[RequireComponent(typeof(BoxCollider2D))]
public class Enemy : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private int _maxHp = 3;

    [Header("References")]
    [SerializeField] private SpriteRenderer _spriteRenderer; // Arraste o Visuals > Sprite aqui
    
    [Header("Efeitos Visuais")]
    [SerializeField] private ParticleSystem _deathVFXPrefab;
    [SerializeField] private HealthDisplay _healthDisplay;

    [Header("Variações Visuais (Lenhadores)")]
    [SerializeField] private Sprite[] _lumberjackSprites;

    public event Action<Enemy> OnDied;
    public event Action<int, int> OnHealthChanged;
    public int CoinReward { get; private set; } = 2;

    // Cache de componente: evita GetComponent/TryGetComponent repetido no
    // LevelManager toda vez que um Shooter precisa ser encontrado neste inimigo.
    public Shooter Shooter { get; private set; }

    private int _currentHp;

    private void Awake()
    {
        Shooter = GetComponent<Shooter>();
    }

    private void OnEnable()
    {
        // 1. Verifica se você lembrou de colocar as imagens na lista
        if (_lumberjackSprites.Length > 0 && _spriteRenderer != null)
        {
            // 2. Sorteia um número de 0 até o tamanho da lista (ex: de 0 a 2)
            int randomIndex = UnityEngine.Random.Range(0, _lumberjackSprites.Length);

            // 3. Veste o inimigo com a imagem sorteada!
            _spriteRenderer.sprite = _lumberjackSprites[randomIndex];
        }

        // ... resto do seu código de OnEnable (se houver) ...
    }

    // Chamado pelo LevelManager quando uma onda começar
    public void Spawn(int currentWave)
    {
        _spriteRenderer.transform.DOKill();
        _spriteRenderer.transform.localScale = Vector3.one;
        _spriteRenderer.color = Color.white;

        int baseHp = 3;
        _maxHp = baseHp + ((currentWave - 1) * 2);
        _currentHp = _maxHp;

        // Escalonamento de recompensa! (Onda 1 = 2, Onda 2 = 4, Onda 3 = 6...)
        CoinReward = 2 + ((currentWave - 1) * 2);

        OnHealthChanged?.Invoke(_currentHp, _maxHp);
        if (_healthDisplay != null)
        {
            _healthDisplay.UpdateHealth(_currentHp);
        }
    }

    public void TakeDamage(int damage)
    {
        if (_currentHp <= 0) return;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.enemyHitClip);

        // Para a animação de escala anterior se ele tomar muitos danos rápidos
        _spriteRenderer.transform.DOComplete();

        if (DamagePopupManager.Instance != null)
        {
            DamagePopupManager.Instance.ShowDamage(damage, transform.position, damage >= 2);
        }

        _currentHp -= damage;

        // CORREÇÃO: estava chamando sem null-check aqui (diferente do Spawn()),
        // quebrava com NullReferenceException se _healthDisplay não fosse
        // atribuído no inspector.
        if (_healthDisplay != null)
        {
            _healthDisplay.UpdateHealth(_currentHp);
        }

        // Avisa a barra que tomou dano!
        OnHealthChanged?.Invoke(_currentHp, _maxHp);

        // Juice: pisca vermelho ao tomar dano
        _spriteRenderer.DOComplete();
        _spriteRenderer.DOColor(Color.red, 0.1f).SetLoops(2, LoopType.Yoyo).ChangeStartValue(Color.white);

        if (_currentHp <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        // Tenta matar a animação do Shooter (se ele tiver um)
        if (Shooter != null)
        {
            // Se você puder expor o transform visuals ou matar direto no transform dele:
            // Vamos garantir matando todos os tweens filhos do objeto do inimigo:
            transform.DOKill();
        }

        _spriteRenderer.transform.DOKill();

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.enemyDeathClip);

        if (_deathVFXPrefab != null)
            Instantiate(_deathVFXPrefab, transform.position, Quaternion.identity);

        gameObject.SetActive(false);
        OnDied?.Invoke(this);
    }
}