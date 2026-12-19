using UnityEngine;
using UnityEngine.Pool;

public class ProjectilePoolManager : MonoBehaviour
{
    public static ProjectilePoolManager Instance { get; private set; }

    [Header("Prefabs")]
    [SerializeField] private Projectile _axePrefab;
    [SerializeField] private Projectile _arrowPrefab;

    [Header("Pool Configs")]
    [SerializeField] private int _defaultCapacity = 50;
    [SerializeField] private int _maxSize = 200;

    // Nossos dois pools independentes
    public IObjectPool<Projectile> AxePool { get; private set; }
    public IObjectPool<Projectile> ArrowPool { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Inicialização limpa usando lambdas para o ciclo de vida do objeto
        AxePool = new ObjectPool<Projectile>(
            createFunc: () => Instantiate(_axePrefab, transform),
            actionOnGet: proj => proj.gameObject.SetActive(true),
            actionOnRelease: proj => proj.gameObject.SetActive(false),
            actionOnDestroy: proj => Destroy(proj.gameObject),
            collectionCheck: false, // Desligado em produção para poupar CPU
            defaultCapacity: _defaultCapacity,
            maxSize: _maxSize);

        ArrowPool = new ObjectPool<Projectile>(
            createFunc: () => Instantiate(_arrowPrefab, transform),
            actionOnGet: proj => proj.gameObject.SetActive(true),
            actionOnRelease: proj => proj.gameObject.SetActive(false),
            actionOnDestroy: proj => Destroy(proj.gameObject),
            collectionCheck: false,
            defaultCapacity: _defaultCapacity,
            maxSize: _maxSize);
    }
}