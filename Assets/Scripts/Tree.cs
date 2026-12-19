using UnityEngine;
using System;

public class Tree : MonoBehaviour
{
    [SerializeField] private int _maxHp;
    private int _currentHp;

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

        // Dispara o evento no Start para a UI se configurar
        OnHealthChanged?.Invoke(_currentHp, _maxHp);
    }

    public void TakeDamage(int damage)
    {
        if (_currentHp <= 0) return;

        _currentHp -= damage;

        // Avisa a HUD que tomamos dano!
        OnHealthChanged?.Invoke(_currentHp, _maxHp);

        // Tremor forte quando a Árvore sofre dano!
        if (CameraShakeManager.Instance != null)
            CameraShakeManager.Instance.TreeDamageShake();

        // NOVA LINHA: Toca o som de impacto na pedra/madeira da árvore!
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.treeHitClip);

        if (_currentHp <= 0)
        {
            OnTreeDestroyed?.Invoke();
            Die();
        }
    }
    private void Die()
    {
        // 1. Avisa o HUDManager para exibir a tela de Game Over
        OnDied?.Invoke();

        // 2. (Opcional) Desativa o objeto da árvore ou toca uma animação de poeira
        // gameObject.SetActive(false); 
    }
}