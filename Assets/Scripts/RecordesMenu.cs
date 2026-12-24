using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Placar da tela inicial: onda em que o jogador está e o melhor combo já feito.
// Fica no MainMenu_Panel e monta a própria interface (moldura + 2 textos).
public class RecordesMenu : MonoBehaviour
{
    [SerializeField] private Sprite _moldura;          // mesma moldura de madeira do login diário
    [Tooltip("Texto usado como modelo de fonte")]
    [SerializeField] private TMP_Text _modeloTexto;
    [SerializeField] private Vector2 _tamanho = new Vector2(560f, 200f);
    [SerializeField] private Vector2 _posicao = new Vector2(0f, 300f); // logo acima do botão Jogar

    private static readonly Color CorOnda = new Color(1f, 0.86f, 0.35f, 1f);
    private static readonly Color CorCombo = new Color(1f, 0.62f, 0.2f, 1f);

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

        if (_moldura != null)
        {
            Image img = go.AddComponent<Image>();
            img.sprite = _moldura;
            img.type = _moldura.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            img.raycastTarget = false;
        }

        // Área de dentro da moldura (as bordas de madeira ficam livres)
        Vector2 interior = new Vector2(_tamanho.x - 110f, (_tamanho.y - 70f) / 2f);
        _textoOnda = NovoTexto("Onda", rt, 58f, CorOnda, interior, new Vector2(0f, interior.y / 2f));
        _textoCombo = NovoTexto("Combo", rt, 40f, CorCombo, interior, new Vector2(0f, -interior.y / 2f));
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

    private TMP_Text NovoTexto(string nome, Transform pai, float tamanho, Color cor, Vector2 caixa, Vector2 pos)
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
        t.alignment = TextAlignmentOptions.Center;
        t.overflowMode = TextOverflowModes.Truncate;
        t.raycastTarget = false;
        RectTransform rt = (RectTransform)go.transform;
        rt.sizeDelta = caixa;
        rt.anchoredPosition = pos;
        return t;
    }
}
