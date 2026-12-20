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
            transform.SetParent(null); // DontDestroyOnLoad exige objeto na raiz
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
        // Downgrade já no limite: não cobra nada
        if ((upgradeType == "AxeSpeedDown" && IsAxeSpeedMaxed) ||
            (upgradeType == "LumberjackSpeedDown" && IsLumberjackSpeedMaxed))
            return;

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

            // Aumenta o nível do upgrade escolhido
            switch (upgradeType)
            {
                case "ArcherHp": ArcherHpLevel++; SaveManager.Instance.dados.Up_ArcherHp = ArcherHpLevel; break;
                case "ArcherDamage": ArcherDamageLevel++; SaveManager.Instance.dados.Up_ArcherDmg = ArcherDamageLevel; break;
                case "ArrowSpeed": ArrowSpeedLevel++; SaveManager.Instance.dados.Up_ArrowSpeed = ArrowSpeedLevel; break;
                case "TreeHp": TreeHpLevel++; SaveManager.Instance.dados.Up_TreeHp = TreeHpLevel; break;
                case "AxeSpeedDown": AxeSpeedLevel++; SaveManager.Instance.dados.Down_AxeSpeed = AxeSpeedLevel; break;
                case "LumberjackSpeedDown": LumberjackSpeedLevel++; SaveManager.Instance.dados.Down_LumberjackSpeed = LumberjackSpeedLevel; break;
            }

            // Salva uma vez só, com moedas e nível já atualizados juntos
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

    // --- CADÊNCIA DE TIRO (também vem do upgrade Velocidade da Flecha) ---
    // Cada nível deixa o intervalo entre tiros 7% menor, até no mínimo 40%
    // do intervalo base. Ex. com base 1.2s: nível 2 = 1.12s, nível 5 = 0.90s,
    // nível 10 = 0.62s, limite = 0.48s.
    private const float FireIntervalFactorPerLevel = 0.93f;
    private const float MinFireIntervalMultiplier = 0.4f;

    // Multiplica o intervalo base entre tiros (1 = sem upgrade, menor = mais rápido)
    public float GetArcherFireIntervalMultiplier()
    {
        return Mathf.Max(MinFireIntervalMultiplier, Mathf.Pow(FireIntervalFactorPerLevel, ArrowSpeedLevel - 1));
    }

    // Quantas vezes mais rápido o arqueiro atira (usado para acelerar a animação)
    public float GetArcherAttackSpeedMultiplier()
    {
        return 1f / GetArcherFireIntervalMultiplier();
    }
    // --- DOWNGRADES (efeito nos inimigos) ---
    // Cada nível de downgrade reduz 5% da velocidade, até no máximo 50% de redução.
    // Nível 1 = 100% (sem redução), nível 2 = 95%, nível 3 = 90%...
    private const float DowngradeReductionPerLevel = 0.05f;
    private const float DowngradeMinMultiplier = 0.5f;

    public float GetAxeSpeedMultiplier()
    {
        return Mathf.Max(DowngradeMinMultiplier, 1f - ((AxeSpeedLevel - 1) * DowngradeReductionPerLevel));
    }

    public float GetLumberjackSpeedMultiplier()
    {
        return Mathf.Max(DowngradeMinMultiplier, 1f - ((LumberjackSpeedLevel - 1) * DowngradeReductionPerLevel));
    }

    // Quanto da velocidade foi reduzida, em % (para mostrar na loja)
    public int GetAxeSpeedReductionPercent()
    {
        return Mathf.RoundToInt((1f - GetAxeSpeedMultiplier()) * 100f);
    }

    public int GetLumberjackSpeedReductionPercent()
    {
        return Mathf.RoundToInt((1f - GetLumberjackSpeedMultiplier()) * 100f);
    }

    // Depois do limite de redução, comprar mais não teria efeito
    public bool IsAxeSpeedMaxed => GetAxeSpeedMultiplier() <= DowngradeMinMultiplier;
    public bool IsLumberjackSpeedMaxed => GetLumberjackSpeedMultiplier() <= DowngradeMinMultiplier;

    public void ResetData()
    {
        // Antes: PlayerPrefs.DeleteAll() apagava o disco, mas os dados em memória
        // continuavam iguais e eram salvos de volta logo depois.
        if (SaveManager.Instance != null)
            SaveManager.Instance.ResetarProgresso();

        LoadUpgrades(); // Como apagamos tudo, isso vai carregar tudo no Nível 1

        OnUpgradesChanged?.Invoke(); // Avisa a tela da loja para se atualizar
    }
}