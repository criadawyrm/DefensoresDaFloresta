using UnityEngine;
using UnityEngine.Pool;

public class DamagePopupManager : MonoBehaviour
{
    public static DamagePopupManager Instance { get; private set; }

    [SerializeField] private DamagePopup _popupPrefab;
    private IObjectPool<DamagePopup> _pool;

    private void Awake()
    {
        Instance = this;

        // Configura o Pool de popups
        _pool = new ObjectPool<DamagePopup>(
            createFunc: () => Instantiate(_popupPrefab, transform),
            actionOnGet: popup => popup.gameObject.SetActive(true),
            actionOnRelease: popup => popup.gameObject.SetActive(false),
            actionOnDestroy: popup => Destroy(popup.gameObject),
            defaultCapacity: 20,
            maxSize: 50
        );
    }

    public void ShowDamage(int amount, Vector3 position, bool isCritical = false)
    {
        DamagePopup popup = _pool.Get();
        popup.Setup(amount, position, _pool, isCritical);
    }

    // Texto no lugar do número (ex.: "BLOQUEADO")
    public void ShowText(string texto, Vector3 position)
    {
        DamagePopup popup = _pool.Get();
        popup.Setup(0, position, _pool, false);
        popup.SetText(texto);
    }
}