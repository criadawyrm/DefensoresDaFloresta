using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Placar da tela inicial: onda em que o jogador está e o melhor combo já feito.
// Fica no MainMenu_Panel e monta a própria interface (moldura + 2 textos).
// Os textos ficam na área interna da moldura (MolduraUI): centralizados e
// sem encostar na madeira.
public class RecordesMenu : MonoBehaviour
{
    [SerializeField] private Sprite _moldura;          // mesma moldura de madeira do login diário
    [Tooltip("Texto usado como modelo de fonte")]
    [SerializeField] private TMP_Text _modeloTexto;
    [SerializeField] private Vector2 _tamanho = new Vector2(600f, 230f);
    [SerializeField] private Vector2 _posicao = new Vector2(0f, 310f); // logo acima do botão Jogar
    [Tooltip("Maior = madeira mais fina (a borda do sprite é grossa para um painel baixo)")]
    [SerializeField] private float _finuraBorda = 1.6f;

    private static readonly Color CorOnda = new Color(1f, 0.86f, 0.35f, 1f);
    private static readonly Color CorCombo = new Color(1f, 0.95f, 0.85f, 1f);

    private TMP_Text _textoOnda;
    private TMP_Text _textoCombo;

    private void Awake()
    {
        Montar();
    }

    private void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += Atualizar;
        Atualizar();
    }

    // O save pode carregar depois do OnEnable na primeira abertura
    private void Start()
    {
        Atualizar();
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= Atualizar;
    }

    private void Montar()
    {
        GameObject go = new GameObject("Recordes", typeof(RectTransform));
        go.transform.SetParent(transform, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = _tamanho;
        rt.anchoredPosition = _posicao;

        Image img = go.AddComponent<Image>();
        img.sprite = _moldura;
        img.type = _moldura != null && _moldura.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
        img.pixelsPerUnitMultiplier = _finuraBorda;
        img.raycastTarget = false;

        RectTransform area = MolduraUI.AreaInterna(img);
        MolduraUI.Empilhar(area, 2f);
        _textoOnda = NovoTexto("Onda", area, 60f, CorOnda);
        _textoCombo = NovoTexto("Combo", area, 40f, CorCombo);
        // A onda ganha mais altura que o combo
        _textoOnda.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1.4f;
        _textoCombo.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
    }

    private void Atualizar()
    {
        if (_textoOnda == null) return;
        DadosDoJogador d = SaveManager.Instance != null ? SaveManager.Instance.dados : null;
        int onda = d != null ? Mathf.Max(1, d.MaxWave) : 1;
        int combo = d != null ? d.MelhorCombo : 0;
        _textoOnda.text = string.Format(LocalizationManager.Get("menu_wave"), onda);
        _textoCombo.text = string.Format(LocalizationManager.Get("menu_best_combo"), combo);
    }

    private TMP_Text NovoTexto(string nome, Transform pai, float tamanho, Color cor)
    {
        GameObject go = new GameObject(nome, typeof(RectTransform));
        go.transform.SetParent(pai, false);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        if (_modeloTexto != null)
        {
            t.font = _modeloTexto.font;
            t.fontSharedMaterial = _modeloTexto.fontSharedMaterial;
        }
        t.fontSize = tamanho;
        t.enableAutoSizing = true;   // textos longos (inglês) diminuem em vez de sair da moldura
        t.fontSizeMin = 14f;
        t.fontSizeMax = tamanho;
        t.color = cor;
        t.alignment = TextAlignmentOptions.Center; // centro nos dois sentidos
        t.enableWordWrapping = false;
        t.overflowMode = TextOverflowModes.Truncate;
        t.margin = Vector4.zero;
        t.raycastTarget = false;
        return t;
    }
}
