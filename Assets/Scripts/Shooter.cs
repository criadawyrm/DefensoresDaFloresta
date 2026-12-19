using System;
using UnityEngine;
using UnityEngine.Pool;
using DG.Tweening;

public class Shooter : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private bool _isEnemy;
    [SerializeField] private float _projectileSpeed = 12f;
    [SerializeField] private int _baseDamage = 1;

    [Header("References")]
    [SerializeField] private Transform _firePoint;
    [SerializeField] private Transform _characterVisuals;

    [Header("Animation")]
    [SerializeField] private string _attackAnimationState = "AnimacaoArqueiro";
    [SerializeField] private bool _useAnimationEvent = true;
    [SerializeField] private float _animationSpeed = 1f;

    private Animator _animator;
    private int _waveCount = 1;
    private bool _isNextShotFire = false;

    private void Awake()
    {
        if (_characterVisuals != null)
        {
            _animator = _characterVisuals.GetComponent<Animator>();
        }

        if (_animator == null)
        {
            _animator = GetComponentInChildren<Animator>();
        }
    }

    public void SetWave(int wave)
    {
        _waveCount = wave;
    }

    public void SetNextShotAsFire()
    {
        if (!_isEnemy)
        {
            _isNextShotFire = true;
        }
    }

    // 1. Chamado pelo seu sistema de cadência de tiro: apenas inicia a animação
    public void Fire()
    {
        if (ProjectilePoolManager.Instance == null) return;

        if (_animator != null && !string.IsNullOrEmpty(_attackAnimationState))
        {
            _animator.Play(_attackAnimationState, 0, 0f);
        }

        // Se não usar evento de animação (ex: inimigos), dispara na hora como antes
        if (!_useAnimationEvent || _animator == null)
        {
            ReleaseProjectile();
        }
    }

    // 2. Chamado pelo Animation Event no quadro exato em que o arqueiro solta a corda
    public void ReleaseProjectile()
    {
        if (ProjectilePoolManager.Instance == null) return;

        if (_characterVisuals != null)
        {
            _characterVisuals.DOComplete();
            _characterVisuals.DOPunchScale(new Vector3(-0.2f, -0.2f, 0f), 0.2f, 5, 1f)
                             .SetLink(_characterVisuals.gameObject);
        }

        IObjectPool<Projectile> pool = _isEnemy ?
            ProjectilePoolManager.Instance.AxePool :
            ProjectilePoolManager.Instance.ArrowPool;

        Vector2 direction = _isEnemy ? Vector2.down : Vector2.up;

        float finalSpeed = _projectileSpeed;
        int finalDamage = _baseDamage;

        if (!_isEnemy && UpgradeManager.Instance != null)
        {
            finalSpeed = UpgradeManager.Instance.GetArrowSpeed();
            finalDamage = UpgradeManager.Instance.GetArcherDamage();
        }
        else if (_isEnemy)
        {
            float calculatedSpeed = finalSpeed + (_waveCount - 1) + (int)Math.Floor(_waveCount / 5.0);
            finalSpeed = Mathf.Min(calculatedSpeed, 30f);

            // Downgrade "Velocidade do Machado" comprado na loja
            if (UpgradeManager.Instance != null)
                finalSpeed *= UpgradeManager.Instance.GetAxeSpeedMultiplier();

            // Só atualiza em memória. Gravar em disco a cada machado travava o
            // jogo no celular; o LevelManager salva no fim da onda/partida.
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.dados.EnemySpeed = finalSpeed;
                SaveManager.Instance.dados.EnemyDamage = finalDamage;
            }
        }

        bool isSpecialAttack = _isNextShotFire;
        _isNextShotFire = false;

        Projectile proj = pool.Get();
        proj.Init(_firePoint.position, direction, finalSpeed, pool, finalDamage, isSpecialAttack);
    }
}