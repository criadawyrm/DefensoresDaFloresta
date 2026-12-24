using UnityEngine;
using UnityEngine.Pool;

public class Projectile : MonoBehaviour
{
    [SerializeField] private Rigidbody2D _rb;
    [SerializeField] private ProjectileVisuals _visuals;

    private float _speed;
    private Vector2 _direction;
    private IObjectPool<Projectile> _pool;

    private bool _hasHit;
    private bool _isReflected;

    private int _originalLayer;
    private static int _layerAliado = -1; // procurado uma vez só (antes era a cada reflexo)

    // NOVA VARIÁVEL: Guarda o dano que veio do Shooter
    private int _damage;

    private void Awake()
    {
        _originalLayer = gameObject.layer;
    }

    // Flecha de Poder deste disparo (Normal para flecha comum e machado)
    private TipoFlecha _poder;
    public TipoFlecha Poder => _poder;

    // Machado inimigo ainda caindo (não refletido pelo Pajé)
    public bool EhMachadoCaindo => gameObject.activeInHierarchy && !_hasHit && !_isReflected && _direction.y < 0f;

    // Boitatá: o machado queima no ar e volta para o estoque
    public void Queimar()
    {
        if (_hasHit) return;
        _hasHit = true;
        ReturnToPool();
    }

    public void Init(Vector2 position, Vector2 direction, float speed, IObjectPool<Projectile> pool, int damage, TipoFlecha poder = TipoFlecha.Normal)
    {
        transform.position = position;
        _direction = direction;
        _speed = speed;
        _pool = pool;

        _poder = poder;
        _damage = FlechasDePoder.DanoDoDisparo(poder, damage);

        _hasHit = false;
        _isReflected = false;
        gameObject.layer = _originalLayer;

        gameObject.SetActive(true);

        // --- A MÁGICA VISUAL ---
        // Pede para o ProjectileVisuals alterar a aparência baseado no tipo de tiro
        if (_visuals != null)
        {
            _visuals.OnSpawn(poder);
        }
    }

    private void FixedUpdate()
    {
        Vector2 newPos = _rb.position + _direction * _speed * Time.fixedDeltaTime;
        _rb.MovePosition(newPos);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (_hasHit) return;

        // 1. SE O MACHADO BATER NO ESCUDO (E AINDA NÃO FOI REFLETIDO)
        if (!_isReflected && collision.CompareTag("Player"))
        {
            _hasHit = true;
            if (collision.TryGetComponent(out ShieldController shield))
                shield.PlayBlockFeedback();

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(AudioManager.Instance.parryClip);

            ReflectProjectile();
            if (ComboManager.Instance != null) ComboManager.Instance.RegistrarReflexo();
            return;
        }

        // 2. COMPORTAMENTO SE JÁ FOI REFLETIDO (Parry)
        if (_isReflected)
        {
            if (collision.CompareTag("Enemy"))
            {
                _hasHit = true;
                if (collision.TryGetComponent(out Enemy enemy))
                    enemy.TakeReflectedDamage(_damage * 2); // Dano Duplo; também quebra o escudo
                ReturnToPool();
            }
            else if (collision.CompareTag("Boundary"))
            {
                _hasHit = true;
                ReturnToPool();
            }
        }
        // 3. COMPORTAMENTO NORMAL (Flecha aliada ou Machado inimigo)
        else
        {
            if (collision.CompareTag("Tree"))
            {
                _hasHit = true;
                if (collision.TryGetComponent(out Tree tree))
                    tree.TakeDamage(_damage); // Aplica o dano na árvore
                if (ComboManager.Instance != null) ComboManager.Instance.QuebrarCombo(); // machado passou
                ReturnToPool();
            }
            else if (collision.CompareTag("Ally"))
            {
                _hasHit = true;
                if (collision.TryGetComponent(out Ally ally))
                    ally.TakeDamage(_damage); // Aplica o dano no Aliado
                if (ComboManager.Instance != null) ComboManager.Instance.QuebrarCombo(); // machado passou
                ReturnToPool();
            }
            else if (collision.CompareTag("Enemy"))
            {
                _hasHit = true;
                if (collision.TryGetComponent(out Enemy enemy) && _poder == TipoFlecha.Raio)
                {
                    // Raio: atinge todos os lenhadores da trilha que estão na tela
                    RaioEfeito.Disparar(enemy, transform.position, _damage);
                }
                else if (enemy != null)
                {
                    // Gelo: deixa lento antes do dano, para o piscar vermelho voltar ao azul
                    if (_poder == TipoFlecha.Gelo)
                        enemy.ApplySlow(1f - FlechasDePoder.GeloLentidao(), FlechasDePoder.GeloTempoNoInimigo());
                    else if (_poder == TipoFlecha.Veneno)
                        enemy.ApplyPoison(FlechasDePoder.VenenoDanoPorTique(), FlechasDePoder.VenenoIntervaloTique(), FlechasDePoder.VenenoTempoNoInimigo());
                    enemy.TakeDamage(_damage); // dano do upgrade (e da flecha de poder)
                }
                ReturnToPool();
            }
            else if (collision.CompareTag("Boundary"))
            {
                _hasHit = true;
                ReturnToPool();
            }
        }
    }

    private void ReflectProjectile()
    {
        _isReflected = true;
        _direction = Vector2.up;
        _hasHit = false;

        if (_layerAliado < 0) _layerAliado = LayerMask.NameToLayer("Ally");
        gameObject.layer = _layerAliado;
    }

    private void ReturnToPool()
    {
        // Para as animações (ex.: giro do machado) enquanto o projétil espera na reserva
        if (_visuals != null) _visuals.OnDespawn();
        _pool.Release(this);
    }
}