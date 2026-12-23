using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class StoreUI : MonoBehaviour
{

    [Header("Painéis")]
    [SerializeField] private GameObject _storePanel;

    [Header("Escondidos enquanto a loja está aberta")]
    [Tooltip("Botões do menu que ficariam por cima ou por trás da loja (ex.: Configurações)")]
    [SerializeField] private GameObject[] _ocultarComLojaAberta;

    [Header("UI de Moedas")]
    [SerializeField] private TMP_Text _totalCoinsText;

    [Header("UI dos Níveis")]
    [SerializeField] private TMP_Text _archerHpValueText;
    [SerializeField] private TMP_Text _archerDamageValueText;
    [SerializeField] private TMP_Text _arrowSpeedValueText;
    [SerializeField] private TMP_Text _treeHpValueText;
    [SerializeField] private TMP_Text _axeSpeedValueText;
    [SerializeField] private TMP_Text _lumberjackSpeedValueText;

    [Header("UI dos Preços")]
    [SerializeField] private TMP_Text _archerHpPriceText;
    [SerializeField] private TMP_Text _archerDamagePriceText;
    [SerializeField] private TMP_Text _arrowSpeedPriceText;
    [SerializeField] private TMP_Text _treeHpPriceText;
    [SerializeField] private TMP_Text _axeSpeedPriceText;
    [SerializeField] private TMP_Text _lumberjackSpeedPriceText;

    [Header("Botões de Compra")]
    [SerializeField] private Button _btnArcherHp;
    [SerializeField] private Button _btnArcherDamage;
    [SerializeField] private Button _btnArrowSpeed;
    [SerializeField] private Button _btnTreeHp;
    [SerializeField] private Button _btnAxeSpeed;
    [SerializeField] private Button _btnLumberjackSpeed;

    private void OnEnable()
    {
        MostrarBotoesDoMenu(false);
        UpdateStoreDisplay();
        if (UpgradeManager.Instance != null)
        {
            UpgradeManager.Instance.OnUpgradesChanged += UpdateStoreDisplay;
        }
    }

    private void OnDisable()
    {
        MostrarBotoesDoMenu(true);
        if (UpgradeManager.Instance != null)
        {
            UpgradeManager.Instance.OnUpgradesChanged -= UpdateStoreDisplay;
        }
    }



    private void MostrarBotoesDoMenu(bool mostrar)
    {
        if (_ocultarComLojaAberta == null) return;
        foreach (GameObject go in _ocultarComLojaAberta)
            if (go != null) go.SetActive(mostrar);
    }

    public void UpdateStoreDisplay()
    {
        // 2. Atualiza o saldo de moedas no cofre
        int totalCoins = SaveManager.Instance.dados.moedas;
        if (_totalCoinsText != null)
        {
            _totalCoinsText.text = totalCoins.ToString();
        }

        if (UpgradeManager.Instance == null) return;

        string lvText = LocalizationManager.Get("level_prefix");
        string priceText = LocalizationManager.Get("price_prefix");

        // 3. Atualiza os textos de nível e preço usando as chaves traduzidas
        _archerHpValueText.text = $"{LocalizationManager.Get("up_archer_hp")}\n{lvText}{UpgradeManager.Instance.GetArcherMaxHp()}";
        _archerHpPriceText.text = UpgradeManager.Instance.GetUpgradeCostArcherHp(UpgradeManager.Instance.ArcherHpLevel).ToString();
        _btnArcherHp.interactable = totalCoins >= UpgradeManager.Instance.GetUpgradeCostArcherHp(UpgradeManager.Instance.ArcherHpLevel);

        _archerDamageValueText.text = $"{LocalizationManager.Get("up_archer_dmg")}\n{lvText}{UpgradeManager.Instance.GetArcherDamage()}";
        _archerDamagePriceText.text = UpgradeManager.Instance.GetUpgradeCostArcherDamage(UpgradeManager.Instance.ArcherDamageLevel).ToString();
        _btnArcherDamage.interactable = totalCoins >= UpgradeManager.Instance.GetUpgradeCostArcherDamage(UpgradeManager.Instance.ArcherDamageLevel);

        _arrowSpeedValueText.text = $"{LocalizationManager.Get("up_arrow_speed")}\n{lvText}{UpgradeManager.Instance.GetArrowSpeed()}";
        _arrowSpeedPriceText.text = UpgradeManager.Instance.GetUpgradeCostArrowSpeed(UpgradeManager.Instance.ArrowSpeedLevel).ToString();
        _btnArrowSpeed.interactable = totalCoins >= UpgradeManager.Instance.GetUpgradeCostArrowSpeed(UpgradeManager.Instance.ArrowSpeedLevel);

        _treeHpValueText.text = $"{LocalizationManager.Get("up_tree_hp")}\n{lvText}{UpgradeManager.Instance.GetTreeMaxHp()}";
        _treeHpPriceText.text = UpgradeManager.Instance.GetUpgradeCostTreeHp(UpgradeManager.Instance.TreeHpLevel).ToString();
        _btnTreeHp.interactable = totalCoins >= UpgradeManager.Instance.GetUpgradeCostTreeHp(UpgradeManager.Instance.TreeHpLevel);

        // Downgrades: mostram quanto da velocidade já foi reduzida (ex: "-15%")
        UpgradeManager up = UpgradeManager.Instance;

        int axeCost = up.GetDowngradeCostAxeSpeed(up.AxeSpeedLevel);
        _axeSpeedValueText.text = $"{LocalizationManager.Get("down_axe_speed")}\n-{up.GetAxeSpeedReductionPercent()}%";
        _axeSpeedPriceText.text = up.IsAxeSpeedMaxed ? LocalizationManager.Get("max_level") : axeCost.ToString();
        _btnAxeSpeed.interactable = !up.IsAxeSpeedMaxed && totalCoins >= axeCost;

        int lumberjackCost = up.GetDowngradeCostLumberjackSpeed(up.LumberjackSpeedLevel);
        _lumberjackSpeedValueText.text = $"{LocalizationManager.Get("down_lumberjack_speed")}\n-{up.GetLumberjackSpeedReductionPercent()}%";
        _lumberjackSpeedPriceText.text = up.IsLumberjackSpeedMaxed ? LocalizationManager.Get("max_level") : lumberjackCost.ToString();
        _btnLumberjackSpeed.interactable = !up.IsLumberjackSpeedMaxed && totalCoins >= lumberjackCost;



    }
    public void ResetGameData()
    {
        // 1. Apaga o progresso no disco E na memória (mantém volume e idioma)
        if (UpgradeManager.Instance != null)
        {
            UpgradeManager.Instance.ResetData();
        }
        else if (SaveManager.Instance != null)
        {
            SaveManager.Instance.ResetarProgresso();
        }

        // 2. Recarrega a cena para garantir que tudo no menu reinicie certinho
        UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }
    public void ClosePanel()
    {
        // Volta para o menu principal. Vindo do Game Over, o menu principal
        // não estava ligado e, ao fechar a loja, sobrava só o fundo azul da câmera.
        MenuManager menu = FindFirstObjectByType<MenuManager>();
        if (menu != null)
            menu.OnBackButtonClicked();
        else
            _storePanel.SetActive(false);
    }

    public void BuyArcherHp() { UpgradeManager.Instance.BuyUpgrade("ArcherHp"); }
    public void BuyArcherDamage() { UpgradeManager.Instance.BuyUpgrade("ArcherDamage"); }
    public void BuyArrowSpeed() { UpgradeManager.Instance.BuyUpgrade("ArrowSpeed"); }
    public void BuyTreeHp() { UpgradeManager.Instance.BuyUpgrade("TreeHp"); }
    public void BuyAxeSpeedDown() { UpgradeManager.Instance.BuyUpgrade("AxeSpeedDown"); }
    public void BuyLumberjackSpeedDown() { UpgradeManager.Instance.BuyUpgrade("LumberjackSpeedDown"); }
}