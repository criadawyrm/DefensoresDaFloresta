using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class StoreUI : MonoBehaviour
{

    [Header("Painéis")]
    [SerializeField] private GameObject _storePanel;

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
        UpdateStoreDisplay();
        if (UpgradeManager.Instance != null)
        {
            UpgradeManager.Instance.OnUpgradesChanged += UpdateStoreDisplay;
        }
    }

    private void OnDisable()
    {
        if (UpgradeManager.Instance != null)
        {
            UpgradeManager.Instance.OnUpgradesChanged -= UpdateStoreDisplay;
        }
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

        _axeSpeedValueText.text = $"{LocalizationManager.Get("down_axe_speed")}\n{lvText}{UpgradeManager.Instance.GetTreeMaxHp()}";
        _axeSpeedPriceText.text = UpgradeManager.Instance.GetUpgradeCostTreeHp(UpgradeManager.Instance.TreeHpLevel).ToString();
        _btnAxeSpeed.interactable = totalCoins >= UpgradeManager.Instance.GetUpgradeCostTreeHp(UpgradeManager.Instance.TreeHpLevel);

        _lumberjackSpeedValueText.text = $"{LocalizationManager.Get("down_lumberjack_speed")}\n{lvText}{UpgradeManager.Instance.GetTreeMaxHp()}";
        _lumberjackSpeedPriceText.text = UpgradeManager.Instance.GetUpgradeCostTreeHp(UpgradeManager.Instance.TreeHpLevel).ToString();
        _btnLumberjackSpeed.interactable = totalCoins >= UpgradeManager.Instance.GetUpgradeCostTreeHp(UpgradeManager.Instance.TreeHpLevel);




    }
    public void ResetGameData()
    {
        // 1. Pede para o Singleton apagar o disco E limpar a própria memória
        //if (UpgradeManager.Instance != null)
        //{
        //    UpgradeManager.Instance.ResetData();
        //}
        //else
        //{
        //    PlayerPrefs.DeleteAll();
        //    PlayerPrefs.SetInt("TutorialCompleted", 0);
        //    PlayerPrefs.Save();
        //}

        // 2. Recarrega a cena para garantir que tudo no menu reinicie certinho
        UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }
    public void ClosePanel()
    {
        _storePanel.SetActive(false);
    }

    public void BuyArcherHp() { UpgradeManager.Instance.BuyUpgrade("ArcherHp"); }
    public void BuyArcherDamage() { UpgradeManager.Instance.BuyUpgrade("ArcherDamage"); }
    public void BuyArrowSpeed() { UpgradeManager.Instance.BuyUpgrade("ArrowSpeed"); }
    public void BuyTreeHp() { UpgradeManager.Instance.BuyUpgrade("TreeHp"); }
    public void BuyAxeSpeedDown() { UpgradeManager.Instance.BuyUpgrade("AxeSpeedDown"); }
    public void BuyLumberjackSpeedDown() { UpgradeManager.Instance.BuyUpgrade("LumberjackSpeedDown"); }
}