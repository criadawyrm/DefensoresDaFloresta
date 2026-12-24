using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

// Tela do login diário, montada por código com a arte que já existe no projeto.
// Aparece sozinha no menu principal quando há prêmio para pegar.
public class LoginDiarioUI : MonoBehaviour
{
    [Header("Arte (reaproveitada)")]
    [SerializeField] private Sprite _fundo;          // moldura de madeira dos menus
    [SerializeField] private Sprite _quadroDia;      // quadro de botão vazio
    [SerializeField] private Sprite _diamante;
    [Tooltip("Opcional: arte especial para o 7º dia (ex.: baú). Sem ela, usa o diamante maior.")]
    [SerializeField] private Sprite _premioDia7;
    [Tooltip("Texto usado como modelo de fonte")]
    [SerializeField] private TMP_Text _modeloTexto;

    private static readonly Color CorTitulo = new Color(1f, 0.85f, 0.35f, 1f);
    private static readonly Color CorHoje = new Color(1f, 0.9f, 0.45f, 1f);
    private static readonly Color CorColetado = new Color(0.45f, 0.45f, 0.45f, 1f);
    private static readonly Color CorVerde = new Color(0.55f, 1f, 0.45f, 1f);

    private GameObject _raiz;
    private RectTransform _quadroHoje;
    private TMP_Text _textoBotao;
    private Button _botao;
    private TMP_Text _textoPegoHoje;
    private bool _coletou;

    public bool Aberta => _raiz != null && _raiz.activeSelf;

    public void MostrarSeDisponivel(Transform canvas)
    {
        if (canvas == null || Aberta || !LoginDiario.PodeColetar()) return;
        Montar(canvas);
    }

    private void Montar(Transform canvas)
    {
        _coletou = false;
        if (_raiz != null) Destroy(_raiz);

        // Fundo escuro que bloqueia o menu
        _raiz = NovoObjeto("LoginDiario", canvas);
        Esticar(_raiz.GetComponent<RectTransform>());
        Image escuro = _raiz.AddComponent<Image>();
        escuro.color = new Color(0f, 0f, 0f, 0.75f);
        _raiz.transform.SetAsLastSibling();

        // Moldura
        RectTransform quadro = NovaImagem("Quadro", _raiz.transform, _fundo, new Vector2(860f, 1500f), Vector2.zero);

        // Título e subtítulo
        NovoTexto("Titulo", quadro, LocalizationManager.Get("daily_title"), 64f, CorTitulo, new Vector2(760f, 110f), new Vector2(0f, 600f));
        NovoTexto("Sub", quadro, LocalizationManager.Get("daily_subtitle"), 32f, Color.white, new Vector2(620f, 100f), new Vector2(0f, 455f));

        // Dias 1–6 em 2 linhas de 3, dia 7 largo embaixo
        int diaHoje = LoginDiario.DiaDeHoje();
        int coletados = LoginDiario.DiasColetadosNaSequencia();
        Vector2 tam = new Vector2(200f, 230f);
        for (int i = 0; i < 6; i++)
        {
            int col = i % 3, lin = i / 3;
            Vector2 pos = new Vector2((col - 1) * 225f, 250f - lin * 255f);
            CriarDia(quadro, i + 1, diaHoje, coletados, tam, pos, false);
        }
        CriarDia(quadro, 7, diaHoje, coletados, new Vector2(650f, 230f), new Vector2(0f, -275f), true);

        // Botão PEGAR
        RectTransform rtBotao = NovaImagem("BotaoPegar", quadro, _quadroDia, new Vector2(420f, 130f), new Vector2(0f, -540f));
        _botao = rtBotao.gameObject.AddComponent<Button>();
        _botao.targetGraphic = rtBotao.GetComponent<Image>();
        _botao.onClick.AddListener(AoTocarBotao);
        _textoBotao = NovoTexto("Texto", rtBotao, LocalizationManager.Get("daily_claim"), 48f, Color.white, Interior(rtBotao.sizeDelta), Vector2.zero);
        rtBotao.DOScale(1.06f, 0.6f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine);

        // Entrada
        quadro.localScale = Vector3.one * 0.8f;
        quadro.DOScale(1f, 0.3f).SetEase(Ease.OutBack);
        escuro.color = new Color(0f, 0f, 0f, 0f);
        escuro.DOFade(0.75f, 0.25f);
    }

    private void CriarDia(RectTransform pai, int dia, int diaHoje, int coletados, Vector2 tam, Vector2 pos, bool largo)
    {
        RectTransform q = NovaImagem("Dia" + dia, pai, _quadroDia, tam, pos);
        Image img = q.GetComponent<Image>();

        bool jaColetado = dia <= coletados;
        bool ehHoje = dia == diaHoje && !jaColetado;

        string nome = string.Format(LocalizationManager.Get("daily_day"), dia);
        NovoTexto("Nome", q, nome, 34f, ehHoje ? CorHoje : Color.white, new Vector2(Interior(tam).x, 46f), new Vector2(0f, tam.y / 2f - 58f));

        Sprite icone = largo && _premioDia7 != null ? _premioDia7 : _diamante;
        float lado = largo ? 110f : 70f;
        NovaImagem("Icone", q, icone, new Vector2(lado, lado * 1.3f), new Vector2(largo ? -90f : 0f, largo ? -10f : 0f));
        NovoTexto("Valor", q, LoginDiario.PremioDoDia(dia).ToString(), largo ? 54f : 38f, Color.white,
                  new Vector2(largo ? 220f : Interior(tam).x, 56f), largo ? new Vector2(90f, -10f) : new Vector2(0f, -tam.y / 2f + 58f));

        if (jaColetado)
        {
            foreach (Graphic g in q.GetComponentsInChildren<Graphic>()) g.color *= CorColetado;
            TMP_Text pego = NovoTexto("Pego", q, LocalizationManager.Get("daily_claimed"), 34f, CorVerde, new Vector2(Interior(tam).x, 60f), Vector2.zero);
            pego.transform.localRotation = Quaternion.Euler(0f, 0f, 15f);
        }
        if (ehHoje)
        {
            _quadroHoje = q;
            img.color = CorHoje;
            q.DOScale(1.08f, 0.5f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine);
        }
    }

    private void AoTocarBotao()
    {
        if (_coletou)
        {
            Fechar();
            return;
        }

        int ganho = LoginDiario.Coletar();
        _coletou = true;
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX(AudioManager.Instance.buyUpgradeClip);

        if (_quadroHoje != null)
        {
            _quadroHoje.DOKill();
            _quadroHoje.localScale = Vector3.one;
            _quadroHoje.DOPunchScale(Vector3.one * 0.25f, 0.4f, 8, 1f);
            foreach (Graphic g in _quadroHoje.GetComponentsInChildren<Graphic>()) g.color *= CorColetado;
            TMP_Text pego = NovoTexto("Pego", _quadroHoje, LocalizationManager.Get("daily_claimed"), 34f, CorVerde, new Vector2(Interior(_quadroHoje.sizeDelta).x, 60f), Vector2.zero);
            pego.transform.localRotation = Quaternion.Euler(0f, 0f, 15f);
        }

        _botao.transform.DOKill();
        _botao.transform.localScale = Vector3.one;
        _textoBotao.text = $"+{ganho}  " + LocalizationManager.Get("daily_close");
    }

    private void Fechar()
    {
        if (_raiz == null) return;
        GameObject r = _raiz;
        _raiz = null;
        r.transform.DOKill();
        foreach (Transform t in r.GetComponentsInChildren<Transform>()) t.DOKill();
        Destroy(r);
    }

    // ---------- Construção ----------

    private static GameObject NovoObjeto(string nome, Transform pai)
    {
        GameObject go = new GameObject(nome, typeof(RectTransform));
        go.transform.SetParent(pai, false);
        go.layer = 5; // UI
        return go;
    }

    private static void Esticar(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    private RectTransform NovaImagem(string nome, Transform pai, Sprite sprite, Vector2 tamanho, Vector2 pos)
    {
        GameObject go = NovoObjeto(nome, pai);
        Image img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = false;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = tamanho;
        rt.anchoredPosition = pos;
        return rt;
    }

    // Área de dentro da moldura de madeira (sem a borda): a borda ocupa ~15% de
    // cada lado na largura e ~17% em cima e embaixo. Os textos ficam só aqui
    // dentro e diminuem sozinhos (auto-size) quando a frase é maior, como em inglês.
    private static Vector2 Interior(Vector2 moldura)
    {
        return new Vector2(moldura.x * 0.70f, moldura.y * 0.66f);
    }

    private TMP_Text NovoTexto(string nome, Transform pai, string texto, float tamanho, Color cor, Vector2 caixa, Vector2 pos)
    {
        GameObject go = NovoObjeto(nome, pai);
        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        if (_modeloTexto != null)
        {
            t.font = _modeloTexto.font;
            t.fontSharedMaterial = _modeloTexto.fontSharedMaterial;
        }
        t.text = texto;
        t.fontSize = tamanho;
        t.enableAutoSizing = true;
        t.fontSizeMin = 14f;
        t.fontSizeMax = tamanho;
        t.color = cor;
        t.alignment = TextAlignmentOptions.Center;
        t.overflowMode = TextOverflowModes.Truncate; // nunca passa da caixa
        t.raycastTarget = false;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = caixa;
        rt.anchoredPosition = pos;
        return t;
    }
}
