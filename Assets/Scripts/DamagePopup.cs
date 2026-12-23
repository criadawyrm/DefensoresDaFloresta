using UnityEngine;
using TMPro;
using DG.Tweening;
using UnityEngine.Pool;

public class DamagePopup : MonoBehaviour
{
    [SerializeField] private TextMeshPro _textMesh; // Atenção: É o TextMeshPro normal, não o de UI!
    private IObjectPool<DamagePopup> _pool;

    public void SetText(string texto)
    {
        _textMesh.text = texto;
    }

    public void Setup(int damageAmount, Vector3 spawnPosition, IObjectPool<DamagePopup> pool, bool isCritical = false)
    {
        _pool = pool;

        // JEITO MAIS SEGURO: O próprio TextMeshPro gerencia a camada dele para ficar na frente!
        _textMesh.sortingOrder = 100;

        // CORREÇÃO DO Z: Colocamos -2f no final para puxar o texto em direção à câmera
        Vector3 randomOffset = new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(-0.3f, 0.3f), -2f);
        transform.position = spawnPosition + randomOffset;

        // Define o texto com o valor do dano
        _textMesh.text = damageAmount.ToString();

        // Reseta a cor e a transparência (alfa) caso tenha vindo do pool apagado
        _textMesh.alpha = 1f;

        // Bônus: Se o dano for 2 ou mais (Parry), a cor fica Amarela e o número maior!
        if (isCritical)
        {
            _textMesh.color = Color.yellow;
            transform.localScale = Vector3.one * 1.5f;
        }
        else
        {
            _textMesh.color = Color.white;
            transform.localScale = Vector3.one;
        }

        AnimatePopup();
    }

    private void AnimatePopup()
    {
        // 1. O texto sobe um pouco no eixo Y
        transform.DOMoveY(transform.position.y + 1.2f, 0.6f).SetEase(Ease.OutQuint);

        // 2. O texto vai ficando transparente e, quando terminar, volta pro Pool
        _textMesh.DOFade(0f, 0.6f).SetEase(Ease.InExpo).OnComplete(() =>
        {
            _pool.Release(this);
        });
    }

    private void OnDestroy()
    {
        // Segurança padrão do DOTween para evitar erros se a cena fechar no meio da animação
        transform.DOKill();
        _textMesh.DOKill();
    }
}