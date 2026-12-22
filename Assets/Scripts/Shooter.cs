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
    [Tooltip("Velocidade base da animação de ataque, sem upgrades. O upgrade Velocidade da Flecha multiplica este valor.")]
    [SerializeField] private float _animationSpeed = 1f;
    [Tooltip("Parâmetro Float do Animator usado como Speed Multiplier do estado de ataque. Se não existir, usa Animator.speed.")]
    [SerializeField] private string _attackSpeedParameter = "AttackSpeed";

    private Animator _animator;
    private Vector3 _visualsBaseScale = Vector3.one;
    private int _waveCount = 1;
    private TipoFlecha _poderAtivo = TipoFlecha.Normal;

    private void Awake()
    {
        if (_characterVisuals != null)
        {
            _animator = _characterVisuals.GetComponent<Animator>();
            _visualsBaseScale = _characterVisuals.localScale;
        }

        if (_animator == null)
        {
            _animator = GetComponentInChildren<Animator>();
        }
    }

    private void Start()
    {
        ApplyAttackAnimationSpeed();
    }

    // A animação acelera na MESMA proporção que a cadência de tiro. Como a flecha
    // nasce pelo Animation Event, ela continua saindo no quadro exato da corda
    // solta, e a animação sempre termina antes do próximo disparo.
    public void ApplyAttackAnimationSpeed()
    {
        if (_isEnemy || _animator == null) return;

        float speed = _animationSpeed;
        if (UpgradeManager.Instance != null)
            speed *= UpgradeManager.Instance.GetArcherAttackSpeedMultiplier();

        if (HasFloatParameter(_attackSpeedParameter))
        {
            // Acelera só o estado de ataque (o idle continua no ritmo normal)
            _animator.SetFloat(_attackSpeedParameter, speed);
        }
        else
        {
            // Fallback: controller sem o parâmetro, acelera o Animator inteiro
            _animator.speed = speed;
        }
    }

    private bool HasFloatParameter(string parameterName)
    {
        if (string.IsNullOrEmpty(parameterName)) return false;

        foreach (AnimatorControllerParameter p in _animator.parameters)
        {
            if (p.type == AnimatorControllerParameterType.Float && p.name == parameterName)
                return true;
        }
        return false;
    }

    public void SetWave(int wave)
    {
        _waveCount = wave;
    }

    // Enquanto a Flecha de Poder estiver ativa, todos os tiros saem com ela.
    // O SkillButton volta para Normal quando a duração acaba.
    public void SetPower(TipoFlecha poder)
    {
        if (!_isEnemy)
            _poderAtivo = poder;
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
            // Tranco ao soltar: proporcional ao tamanho do personagem. Antes era
            // -0,2 fixo, e com o arqueiro em escala 0,15 a escala ficava negativa
            // por um instante (o sprite sumia/virava: parecia piscar).
            _characterVisuals.DOComplete();
            _characterVisuals.localScale = _visualsBaseScale;
            _characterVisuals.DOPunchScale(Vector3.Scale(_visualsBaseScale, new Vector3(-0.12f, -0.12f, 0f)), 0.2f, 4, 1f)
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

        Projectile proj = pool.Get();
        proj.Init(_firePoint.position, direction, finalSpeed, pool, finalDamage, _isEnemy ? TipoFlecha.Normal : _poderAtivo);
    }
}