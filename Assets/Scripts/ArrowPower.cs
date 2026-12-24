using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

// Aba "Flechas de Poder" da loja: ver, comprar, equipar e evoluir as flechas.
// Os números (preços, níveis, efeitos) ficam em FlechasDePoder.cs.
public class ArrowPower : MonoBehaviour
{
    [Header("Botões de Poder (ordem: Fogo, Raio, Veneno, Gelo)")]
    [SerializeField] private GameObject[] _powerButtons;

    [Header("Infos")]
    [SerializeField] private Image _imagemInfo;
    [SerializeField] private TextMeshProUGUI _textInfo;
    [Tooltip("Botão de comprar a flecha (mostra o preço)")]
    [SerializeField] private GameObject _storeButton;
    [Tooltip("Botão de equipar a flecha")]
    [SerializeField] private GameObject _selectButton;
    [SerializeField] private TextMeshProUGUI _textSelect;

    [Header("Imagens")]
    [SerializeField] private Sprite _imagemFlechaFogo;
    [SerializeField] private Sprite _imagemFlechaRaio;
    [SerializeField] private Sprite _imagemFlechaVeneno;
    [SerializeField] private Sprite _imagemFlechaGelo;

    [Header("Upgrades")]
    [SerializeField] private GameObject _upgrades;
    [SerializeField] private Image _imagemUpgrade;
    [Tooltip("Linhas de upgrade, na ordem: Poder (dano), Duração, Recarga")]
    [SerializeField] private RectTransform[] _linhasUpgrade = new RectTransform[3];

    [Header("Cores dos botões de flecha")]
    [SerializeField] private Color _corBloqueada = new Color(0.45f, 0.45f, 0.45f, 1f);
    [SerializeField] private float _escalaSelecionada = 1.12f;

    private static readonly TipoFlecha[] OrdemBotoes = { TipoFlecha.Fogo, TipoFlecha.Raio, TipoFlecha.Veneno, TipoFlecha.Gelo };

    // A aba Heróis copia o visual desta aba (caixa de informação, botões de comprar e
    // equipar, linhas de upgrade) para as duas ficarem iguais. Ver HeroPower.cs.
    public Transform ModeloInfo => _storeButton != null ? _storeButton.transform.parent : null;
    public GameObject ModeloUpgrades => _upgrades;
    public GameObject ModeloComprar => _storeButton;
    public GameObject ModeloEquipar => _selectButton;
    public TextMeshProUGUI ModeloTextoEquipar => _textSelect;
    public Image ModeloImagemInfo => _imagemInfo;
    public TextMeshProUGUI ModeloTextoInfo => _textInfo;
    public Image ModeloImagemUpgrade => _imagemUpgrade;
    public RectTransform[] ModeloLinhas => _linhasUpgrade;

    private TipoFlecha _selecionada = TipoFlecha.Fogo;
    private bool _ligado;

    // Componentes achados nas linhas e botões (por nome, pois vêm de prefabs)
    private Button _btnComprar;
    private TMP_Text _precoComprar;
    private Button _btnEquipar;
    private readonly TMP_Text[] _textoLinha = new TMP_Text[3];
    private readonly TMP_Text[] _precoLinha = new TMP_Text[3];
    private readonly Button[] _btnLinha = new Button[3];
    private Vector3[] _escalaBotao;

    private void Awake()
    {
        LigarComponentes();
    }

    private void OnEnable()
    {
        TipoFlecha equipada = FlechasDePoder.Equipada();
        _selecionada = equipada != TipoFlecha.Normal ? equipada : TipoFlecha.Fogo;
        Atualizar();
        LocalizationManager.OnLanguageChanged += Atualizar;
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= Atualizar;
    }

    // Ligado no OnClick dos 4 botões de flecha (0 Fogo, 1 Raio, 2 Veneno, 3 Gelo)
    public void SelectPower(int buttonIndex)
    {
        if (buttonIndex < 0 || buttonIndex >= OrdemBotoes.Length) return;
        _selecionada = OrdemBotoes[buttonIndex];
        Atualizar();

        if (buttonIndex < _powerButtons.Length && _powerButtons[buttonIndex] != null)
        {
            Transform t = _powerButtons[buttonIndex].transform;
            t.DOKill();
            t.localScale = _escalaBotao[buttonIndex] * _escalaSelecionada;
            t.DOPunchScale(Vector3.one * 0.08f, 0.2f, 6, 1f).SetUpdate(true);
        }
    }

    private void LigarComponentes()
    {
        if (_ligado) return;
        _ligado = true;

        _escalaBotao = new Vector3[_powerButtons.Length];
        for (int i = 0; i < _powerButtons.Length; i++)
            _escalaBotao[i] = _powerButtons[i] != null ? _powerButtons[i].transform.localScale : Vector3.one;

        if (_storeButton != null)
        {
            _btnComprar = _storeButton.GetComponentInChildren<Button>(true);
            _precoComprar = AcharTexto(_storeButton.transform, "CurrentPrice");
            if (_btnComprar != null) _btnComprar.onClick.AddListener(Comprar);
        }

        if (_selectButton != null)
        {
            _btnEquipar = _selectButton.GetComponentInChildren<Button>(true);
            if (_btnEquipar != null) _btnEquipar.onClick.AddListener(Equipar);
        }

        for (int i = 0; i < _linhasUpgrade.Length && i < 3; i++)
        {
            RectTransform linha = _linhasUpgrade[i];
            if (linha == null) continue;
            _textoLinha[i] = AcharTexto(linha, "TextInfo");
            _precoLinha[i] = AcharTexto(linha, "CurrentPrice");
            _btnLinha[i] = linha.GetComponentInChildren<Button>(true);
            AtributoFlecha atributo = (AtributoFlecha)i;
            if (_btnLinha[i] != null) _btnLinha[i].onClick.AddListener(() => Evoluir(atributo));
        }
    }

    private static TMP_Text AcharTexto(Transform raiz, string comecaCom)
    {
        foreach (TMP_Text t in raiz.GetComponentsInChildren<TMP_Text>(true))
            if (t.name.StartsWith(comecaCom)) return t;
        return null;
    }

    // ---------- Ações ----------

    private void Comprar()
    {
        if (FlechasDePoder.Comprar(_selecionada)) Comprou();
        else Negado(_btnComprar);
    }

    private void Equipar()
    {
        FlechasDePoder.Equipar(_selecionada);
        Atualizar();
        if (_btnEquipar != null) _btnEquipar.transform.DOPunchScale(Vector3.one * 0.1f, 0.2f, 6, 1f).SetUpdate(true);
    }

    private void Evoluir(AtributoFlecha atributo)
    {
        if (FlechasDePoder.Evoluir(_selecionada, atributo)) Comprou();
        else Negado(_btnLinha[(int)atributo]);
    }

    private void Comprou()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.buyUpgradeClip);

        Atualizar();

        // Atualiza o saldo de diamantes no topo da loja
        StoreUI store = GetComponentInParent<StoreUI>(true);
        if (store == null) store = FindFirstObjectByType<StoreUI>();
        if (store != null) store.UpdateStoreDisplay();
    }

    private static void Negado(Button botao)
    {
        if (botao == null) return;
        botao.transform.DOComplete();
        botao.transform.DOShakePosition(0.25f, new Vector3(12f, 0f, 0f), 20, 0f).SetUpdate(true);
    }

    // ---------- Tela ----------

    private void Atualizar()
    {
        LigarComponentes();
        int moedas = SaveManager.Instance != null ? SaveManager.Instance.dados.moedas : 0;
        bool comprada = FlechasDePoder.Comprada(_selecionada);
        bool equipada = FlechasDePoder.Equipada() == _selecionada;

        // Botões das 4 flechas: cinza se ainda não comprou; a selecionada fica maior
        for (int i = 0; i < _powerButtons.Length && i < OrdemBotoes.Length; i++)
        {
            if (_powerButtons[i] == null) continue;
            Image img = _powerButtons[i].GetComponent<Image>();
            if (img != null) img.color = FlechasDePoder.Comprada(OrdemBotoes[i]) ? Color.white : _corBloqueada;
            _powerButtons[i].transform.DOKill();
            _powerButtons[i].transform.localScale = _escalaBotao[i] * (OrdemBotoes[i] == _selecionada ? _escalaSelecionada : 1f);
        }

        // Info
        Sprite icone = Icone(_selecionada);
        if (_imagemInfo != null) _imagemInfo.sprite = icone;
        if (_imagemUpgrade != null) _imagemUpgrade.sprite = icone;
        if (_textInfo != null) _textInfo.text = LocalizationManager.Get(ChaveInfo(_selecionada));

        // Comprar (ainda não tem) ou Equipar (já tem)
        if (_storeButton != null) _storeButton.SetActive(!comprada);
        if (_selectButton != null) _selectButton.SetActive(comprada);
        if (!comprada)
        {
            int custo = FlechasDePoder.CustoCompra(_selecionada);
            if (_precoComprar != null) _precoComprar.text = custo.ToString();
            if (_btnComprar != null) _btnComprar.interactable = moedas >= custo;
        }
        else
        {
            if (_textSelect != null) _textSelect.text = LocalizationManager.Get(equipada ? "txt_equipada" : "txt_equipar");
            if (_btnEquipar != null) _btnEquipar.interactable = !equipada;
        }

        // Upgrades: só aparecem depois de comprar
        if (_upgrades != null) _upgrades.SetActive(comprada);
        if (comprada)
        {
            for (int i = 0; i < 3; i++) AtualizarLinha((AtributoFlecha)i, moedas);
        }
    }

    private void AtualizarLinha(AtributoFlecha atributo, int moedas)
    {
        int i = (int)atributo;
        bool max = FlechasDePoder.NoMaximo(_selecionada, atributo);

        if (_textoLinha[i] != null)
        {
            string nome, valor;
            switch (atributo)
            {
                case AtributoFlecha.Dano:
                    nome = LocalizationManager.Get("arrow_up_damage");
                    valor = FlechasDePoder.TextoDano(_selecionada);
                    break;
                case AtributoFlecha.Duracao:
                    nome = LocalizationManager.Get("arrow_up_duration");
                    valor = FlechasDePoder.Duracao(_selecionada).ToString("0.#") + " s";
                    break;
                default:
                    nome = LocalizationManager.Get("arrow_up_cooldown");
                    valor = FlechasDePoder.Recarga(_selecionada).ToString("0.#") + " s";
                    break;
            }
            // Mesmo formato da aba Upgrades: "Nome\nAtual: valor"
            _textoLinha[i].text = $"{nome}\n{LocalizationManager.Get("level_prefix")}{valor}";
        }

        int custo = FlechasDePoder.CustoUpgrade(_selecionada, atributo);
        if (_precoLinha[i] != null) _precoLinha[i].text = max ? LocalizationManager.Get("max_level") : custo.ToString();
        if (_btnLinha[i] != null) _btnLinha[i].interactable = !max && moedas >= custo;
    }

    private Sprite Icone(TipoFlecha tipo)
    {
        switch (tipo)
        {
            case TipoFlecha.Fogo: return _imagemFlechaFogo;
            case TipoFlecha.Raio: return _imagemFlechaRaio;
            case TipoFlecha.Veneno: return _imagemFlechaVeneno;
            case TipoFlecha.Gelo: return _imagemFlechaGelo;
            default: return null;
        }
    }

    private static string ChaveInfo(TipoFlecha tipo)
    {
        switch (tipo)
        {
            case TipoFlecha.Raio: return "info_flecha_raio";
            case TipoFlecha.Veneno: return "info_flecha_veneno";
            case TipoFlecha.Gelo: return "info_flecha_gelo";
            default: return "info_flecha_fogo";
        }
    }
}
