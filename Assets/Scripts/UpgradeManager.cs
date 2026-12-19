using UnityEngine;
using System;

public class UpgradeManager : MonoBehaviour
{
    public static UpgradeManager Instance { get; private set; }

    [Header("Configuração de Custos Iniciais")]
    [SerializeField] private int _costBaseArcherHp = 25;
    [SerializeField] private float _costMultiplierArcherHp = 1.5f;
    [SerializeField] private int _costBaseArcherDamage = 50;
    [SerializeField] private float _costMultiplierArcherDamage = 1.7f;
    [SerializeField] private int _costBaseArrowSpeed = 30;
    [SerializeField] private float _costMultiplierArrowSpeed = 1.5f;
    [SerializeField] private int _costBaseTreeHp = 20;
    [SerializeField] private float _costMultiplierTreeHp = 1.4f;
    [SerializeField] private int _costBaseAxeSpeed = 20;
    [SerializeField] private float _costMultiplierAxeSpeed = 1.4f;
    [SerializeField] private int _costBaseLumberjackSpeed = 20;
    [SerializeField] private float _costMultiplierLumberjackSpeed = 1.4f;

    // Propriedades para acessar os níveis atuais de fora
    public int ArcherHpLevel { get; private set; }
    public int ArcherDamageLevel { get; private set; }
    public int ArrowSpeedLevel { get; private set; }
    public int TreeHpLevel { get; private set; }
    public int AxeSpeedLevel { get; private set; }
    public int LumberjackSpeedLevel { get; private set; }

    public event Action OnUpgradesChanged;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject); // Mantém vivo entre as cenas
            
            if (SaveManager.Instance != null)
            {
                LoadUpgrades();

            }
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void LoadUpgrades()
    {
        ArcherHpLevel = SaveManager.Instance.dados.Up_ArcherHp;
        ArcherDamageLevel = SaveManager.Instance.dados.Up_ArcherDmg;
        ArrowSpeedLevel = SaveManager.Instance.dados.Up_ArrowSpeed;
        TreeHpLevel = SaveManager.Instance.dados.Up_TreeHp;
        AxeSpeedLevel = SaveManager.Instance.dados.Down_AxeSpeed;
        LumberjackSpeedLevel = SaveManager.Instance.dados.Down_LumberjackSpeed;
    }

    // Calcula o preço com base no nível atual (ex: nível 1 custa 50, nível 2 custa 75...)
    public int GetUpgradeCostArcherHp(int currentLevel)
    {
        return Mathf.RoundToInt(_costBaseArcherHp * Mathf.Pow(_costMultiplierArcherHp, currentLevel - 1));
    }
    public int GetUpgradeCostArcherDamage(int currentLevel)
    {
        return Mathf.RoundToInt(_costBaseArcherDamage * Mathf.Pow(_costMultiplierArcherDamage, currentLevel - 1));
    }
    public int GetUpgradeCostArrowSpeed(int currentLevel)
    {
        return Mathf.RoundToInt(_costBaseArrowSpeed* Mathf.Pow(_costMultiplierArrowSpeed, currentLevel - 1));
    }
    public int GetUpgradeCostTreeHp(int currentLevel)
    {
        return Mathf.RoundToInt(_costBaseTreeHp * Mathf.Pow(_costMultiplierTreeHp, currentLevel - 1));
    }
    public int GetDowngradeCostAxeSpeed(int currentLevel)
    {
        return Mathf.RoundToInt(_costBaseAxeSpeed* Mathf.Pow(_costMultiplierAxeSpeed, currentLevel - 1));
    }
    public int GetDowngradeCostLumberjackSpeed(int currentLevel)
    {
        return Mathf.RoundToInt(_costBaseLumberjackSpeed* Mathf.Pow(_costMultiplierLumberjackSpeed, currentLevel - 1));
    }

    public void BuyUpgrade(string upgradeType)
    {
        int totalCoins = SaveManager.Instance.dados.moedas;
        int cost = 0;

        switch (upgradeType)
        {
            case "ArcherHp": cost = GetUpgradeCostArcherHp(ArcherHpLevel); break;
            case "ArcherDamage": cost = GetUpgradeCostArcherDamage(ArcherDamageLevel); break;
            case "ArrowSpeed": cost = GetUpgradeCostArrowSpeed(ArrowSpeedLevel); break;
            case "TreeHp": cost = GetUpgradeCostTreeHp(TreeHpLevel); break;
            case "AxeSpeedDown": cost = GetDowngradeCostAxeSpeed(AxeSpeedLevel); break;
            case "LumberjackSpeedDown": cost = GetDowngradeCostLumberjackSpeed(LumberjackSpeedLevel); break;
        }

        // Verifica se tem dinheiro suficiente
        if (totalCoins >= cost)
        {
            // Deduz as moedas do cofre principal
            totalCoins -= cost;
            SaveManager.Instance.dados.moedas = totalCoins;
            SaveManager.Instance.SalvarJogo();

            // Aumenta o nível do upgrade escolhido e salva
            switch (upgradeType)
            {
                case "ArcherHp": ArcherHpLevel++; SaveManager.Instance.dados.Up_ArcherHp = ArcherHpLevel; break;
                case "ArcherDamage": ArcherDamageLevel++; SaveManager.Instance.dados.Up_ArcherDmg = ArcherDamageLevel; break;
                case "ArrowSpeed": ArrowSpeedLevel++; SaveManager.Instance.dados.Up_ArrowSpeed = ArrowSpeedLevel; break;
                case "TreeHp": TreeHpLevel++; SaveManager.Instance.dados.Up_TreeHp = TreeHpLevel; break;
            }            
            SaveManager.Instance.SalvarJogo();
            OnUpgradesChanged?.Invoke();

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlaySFX(AudioManager.Instance.buyUpgradeClip);
        }
        else
        {
            Debug.Log("Moedas insuficientes!");
        }
    }
    // Ex: Começa com 10 de vida, ganha +5 por nível
    public int GetTreeMaxHp()
    {
        return 3 + ((TreeHpLevel - 1) * 2);
    }

    // Ex: Começa com 5 de vida, ganha +2 por nível (caso seus arqueiros tomem dano)
    public int GetArcherMaxHp()
    {
        return 2 + ((ArcherHpLevel - 1) * 1);
    }

    // Ex: Começa dando 1 de dano, ganha +1 por nível
    public int GetArcherDamage()
    {
        return 1 + ((ArcherDamageLevel - 1) * 1);
    }

    // Ex: Flecha começa com velocidade 5, ganha +1.5 por nível
    public float GetArrowSpeed()
    {
        return 5f + ((ArrowSpeedLevel - 1) * 1);
    }
    public void ResetData()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();

        LoadUpgrades(); // Como apagamos tudo, isso vai carregar tudo no Nível 1

        OnUpgradesChanged?.Invoke(); // Avisa a tela da loja para se atualizar
    }
}