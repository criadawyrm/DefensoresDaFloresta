using System;
using UnityEngine;

public class EconomyManager : MonoBehaviour
{
    [Header("Configurações")]
    [SerializeField] private int _startingCoins = 0; // Dinheiro para a primeira onda

    public int CurrentCoins { get; private set; }

    // Evento para avisar a HUD
    public event Action<int> OnCoinsChanged;

    private void Start()
    {
        CurrentCoins = _startingCoins;

        // Dispara o evento no início para a tela já mostrar os 100
        OnCoinsChanged?.Invoke(CurrentCoins);
    }
    public void AddCoins(int amount)
    {
        CurrentCoins += amount;
        OnCoinsChanged?.Invoke(CurrentCoins);
    }

    // NOVO: Chamaremos isso no Game Over ou na Tela de Vitória
    public void SaveCoinsToBank()
    {
        SaveManager.Instance.dados.moedas += CurrentCoins;
        SaveManager.Instance.SalvarJogo();
    }
}