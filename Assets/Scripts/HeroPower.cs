using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

// Aba "Heróis" da loja: ver, comprar, equipar e evoluir os heróis.
// Os números (preços, níveis, efeitos) ficam em Herois.cs.
//
// Para a aba ficar igual à de Flechas de Poder, a caixa de informação, os botões
// de comprar/equipar e as linhas de upgrade são copiados de lá (ArrowPower) na
// primeira vez que a aba abre. Na cena só ficam os 6 botões de herói.
public class HeroPower : MonoBehaviour
{
    [Tooltip("Aba Flechas de Poder: de onde o visual é copiado")]
    [SerializeField] private ArrowPower _modeloFlechas;

    [Header("Botões dos heróis")]
    [SerializeField] private float _tamanhoBotao = 120f;
    [SerializeField] private Vector2 _espacoGrade = new Vector2(22f, 16f);
    [Tooltip("Espaço entre a grade, a caixa de informação e os upgrades")]
    [SerializeField] private float _espacoSecoes = 14f;
    [SerializeField] private float _tamanhoIconeUpgrade = 120f;
    [SerializeField] private Color _corEquipado = new Color(0.45f, 1f, 0.35f, 1f);
    [SerializeField] private Color _corBloqueada = new Color(0.45f, 0.45f, 0.45f, 1f);
    [SerializeField] private Color _corEmBreve = new Color(0.25f, 0.25f, 0.25f, 1f);
    [SerializeField] private float _escalaSelecionada = 1.12f;

    // Ordem na tela: os 3 do lançamento em cima, os "em breve" embaixo
    private static readonly string[] NomesBotoes = { "Btn_Boitata", "Btn_Iara", "Btn_Curupira", "Btn_Saci", "Btn_Caipora", "Btn_Anhanga" };
    private static readonly TipoHeroi[] Ordem = { TipoHeroi.Boitata, TipoHeroi.Iara, TipoHeroi.Curupira, TipoHeroi.Saci, TipoHeroi.Caipora, TipoHeroi.Anhanga };

    private readonly Button[] _botoes = new Button[6];
    private readonly Image[] _fundos = new Image[6];
    private readonly Image[] _icones = new Image[6];
    private readonly Vector3[] _escalas = new Vector3[6];

    private Image _imagemInfo;
    private TMP_Text _textoInfo;
    private GameObject _comprar;
    private Button _btnComprar;
    private TMP_Text _precoComprar;
    private GameObject _equipar;
    private Button _btnEquipar;
    private TMP_Text _textoEquipar;
    private GameObject _upgrades;
    private Image _imagemUpgrade;
    private readonly GameObject[] _linhas = new GameObject[3];
    private readonly TMP_Text[] _textoLinha = new TMP_Text[3];
    private readonly TMP_Text[] _precoLinha = new TMP_Text[3];
    private readonly Button[] _btnLinha = new Button[3];

    private TipoHeroi _selecionado = TipoHeroi.Boitata;
    private bool _montado;

    private void Awake()
    {
        Montar();
    }

    private void OnEnable()
    {
        TipoHeroi equipado = Herois.Equipado();
        _selecionado = equipado != TipoHeroi.Nenhum ? equipado : TipoHeroi.Boitata;
        Atualizar();
        LocalizationManager.OnLanguageChanged += Atualizar;
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= Atualizar;
    }

    // ---------- Montagem (uma vez) ----------

    private void Montar()
    {
        if (_montado) return;
        _montado = true;

        // Caixa de informação antiga da cena: substituída pela cópia da aba de flechas
        Transform infoAntiga = transform.Find("Info");
        if (infoAntiga != null) infoAntiga.gameObject.SetActive(false);

        MontarBotoes();

        if (_modeloFlechas == null)
        {
            Debug.LogWarning("[HeroPower] Ligue a aba Flechas de Poder no campo Modelo Flechas.");
            return;
        }

        // Espaçamento próprio: a aba de flechas usa espaço negativo (os botões
        // dela não ocupam a faixa toda), que aqui jogava a caixa em cima dos heróis
        VerticalLayoutGroup meu = GetComponent<VerticalLayoutGroup>();
        VerticalLayoutGroup modelo = _modeloFlechas.GetComponent<VerticalLayoutGroup>();
        if (meu != null)
        {
            meu.spacing = _espacoSecoes;
            if (modelo != null) meu.padding = new RectOffset(modelo.padding.left, modelo.padding.right, modelo.padding.top, modelo.padding.bottom);
            meu.childAlignment = TextAnchor.UpperCenter;
        }

        // Caixa de informação + comprar/equipar
        Transform mInfo = _modeloFlechas.ModeloInfo;
        if (mInfo != null)
        {
            GameObject info = Instantiate(mInfo.gameObject, transform);
            info.name = "InfoHeroi";
            info.SetActive(true);
            info.transform.SetSiblingIndex(1);
            Transform ri = info.transform;

            _imagemInfo = Copia<Image>(mInfo, ri, _modeloFlechas.ModeloImagemInfo);
            _textoInfo = Copia<TMP_Text>(mInfo, ri, _modeloFlechas.ModeloTextoInfo);
            _comprar = CopiaGO(mInfo, ri, _modeloFlechas.ModeloComprar);
            _equipar = CopiaGO(mInfo, ri, _modeloFlechas.ModeloEquipar);
            _textoEquipar = Copia<TMP_Text>(mInfo, ri, _modeloFlechas.ModeloTextoEquipar);

            if (_comprar != null)
            {
                _btnComprar = NovoClique(_comprar.GetComponentInChildren<Button>(true), Comprar);
                _precoComprar = AcharTexto(_comprar.transform, "CurrentPrice");
            }
            if (_equipar != null)
                _btnEquipar = NovoClique(_equipar.GetComponentInChildren<Button>(true), Equipar);
        }

        // Linhas de upgrade
        GameObject mUp = _modeloFlechas.ModeloUpgrades;
        if (mUp != null)
        {
            _upgrades = Instantiate(mUp, transform);
            _upgrades.name = "UpgradesHeroi";
            _upgrades.transform.SetSiblingIndex(2);
            Transform ru = _upgrades.transform;
            _imagemUpgrade = Copia<Image>(mUp.transform, ru, _modeloFlechas.ModeloImagemUpgrade);
            AjustarIconeUpgrade();

            RectTransform[] mLinhas = _modeloFlechas.ModeloLinhas;
            for (int i = 0; i < 3 && mLinhas != null && i < mLinhas.Length; i++)
            {
                _linhas[i] = CopiaGO(mUp.transform, ru, mLinhas[i] != null ? mLinhas[i].gameObject : null);
                if (_linhas[i] == null) continue;
                _textoLinha[i] = AcharTexto(_linhas[i].transform, "TextInfo");
                _precoLinha[i] = AcharTexto(_linhas[i].transform, "CurrentPrice");
                AtributoFlecha atributo = (AtributoFlecha)i;
                _btnLinha[i] = NovoClique(_linhas[i].GetComponentInChildren<Button>(true), () => Evoluir(atributo));
            }
        }
    }

    // Na aba de flechas essa imagem é um enfeite esticado e inclinado (a flecha
    // "espetada" na linha). Para o herói: quadrada, reta e do tamanho do ícone.
    private void AjustarIconeUpgrade()
    {
        if (_imagemUpgrade == null) return;
        RectTransform r = _imagemUpgrade.rectTransform;
        r.localRotation = Quaternion.identity;
        r.localScale = Vector3.one;
        r.anchorMin = r.anchorMax = new Vector2(0f, 0.5f);
        r.pivot = new Vector2(0.5f, 0.5f);
        r.sizeDelta = Vector2.one * _tamanhoIconeUpgrade;
        r.anchoredPosition = Vector2.zero; // centrado na borda esquerda da linha, como o enfeite da flecha
        _imagemUpgrade.preserveAspect = true;
    }

    private void MontarBotoes()
    {
        Transform grade = transform.Find("Heroes");
        if (grade == null) return;

        // 3 colunas x 2 linhas (lançamento em cima, "em breve" embaixo)
        GridLayoutGroup g = grade.GetComponent<GridLayoutGroup>();
        if (g != null)
        {
            g.cellSize = new Vector2(_tamanhoBotao, _tamanhoBotao);
            g.spacing = _espacoGrade;
            g.padding = new RectOffset(0, 0, 0, 0);
            g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            g.constraintCount = 3;
            g.childAlignment = TextAnchor.UpperCenter;
        }
        RectTransform rg = grade as RectTransform;
        // Folga em volta para o botão selecionado (que cresce) não invadir a caixa de baixo
        float folga = _tamanhoBotao * (_escalaSelecionada - 1f);
        if (rg != null) rg.sizeDelta = new Vector2(_tamanhoBotao * 3f + _espacoGrade.x * 2f + folga * 2f,
                                                   _tamanhoBotao * 2f + _espacoGrade.y + folga * 2f);
        if (g != null) g.padding = new RectOffset(0, 0, Mathf.RoundToInt(folga), Mathf.RoundToInt(folga));
        grade.SetSiblingIndex(0);

        for (int i = 0; i < NomesBotoes.Length; i++)
        {
            Transform t = grade.Find(NomesBotoes[i]);
            if (t == null) continue;
            t.SetSiblingIndex(i);
            _escalas[i] = t.localScale;
            _fundos[i] = t.GetComponent<Image>();
            Transform ic = t.Find("Img_Heroi");
            if (ic != null)
            {
                _icones[i] = ic.GetComponent<Image>();
                // Ícone um pouco maior que antes, porque o botão ficou menor
                RectTransform ri = ic as RectTransform;
                ri.anchoredPosition = Vector2.zero;
                ri.sizeDelta = Vector2.one * (_tamanhoBotao * 0.7f);
                _icones[i].preserveAspect = true;
            }

            int indice = i;
            _botoes[i] = NovoClique(t.GetComponent<Button>(), () => Selecionar(indice));

            if (!Herois.Disponivel(Ordem[i])) CriarSeloEmBreve(t);
        }
    }

    // Faixa "EM BREVE" inclinada por cima do botão
    private void CriarSeloEmBreve(Transform botao)
    {
        GameObject go = new GameObject("EmBreve", typeof(RectTransform));
        go.transform.SetParent(botao, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(_tamanhoBotao * 0.85f, _tamanhoBotao * 0.3f);
        rt.localEulerAngles = new Vector3(0f, 0f, 15f);

        TextMeshProUGUI t = go.AddComponent<TextMeshProUGUI>();
        TMP_Text modelo = _modeloFlechas != null ? _modeloFlechas.ModeloTextoInfo : null;
        if (modelo != null)
        {
            t.font = modelo.font;
            t.fontSharedMaterial = modelo.fontSharedMaterial;
        }
        t.alignment = TextAlignmentOptions.Center;
        t.enableAutoSizing = true;
        t.fontSizeMin = 12f;
        t.fontSizeMax = 36f;
        t.overflowMode = TextOverflowModes.Truncate;
        t.color = new Color(1f, 0.85f, 0.3f, 1f);
        t.fontStyle = FontStyles.Bold;
        t.raycastTarget = false;
        LocalizedTextLeve(t, "hero_coming_soon");
    }

    // Texto que acompanha a troca de idioma (sem depender do LocalizedText)
    private readonly List<KeyValuePair<TMP_Text, string>> _textosFixos = new List<KeyValuePair<TMP_Text, string>>();
    private void LocalizedTextLeve(TMP_Text t, string chave)
    {
        t.text = LocalizationManager.Get(chave);
        _textosFixos.Add(new KeyValuePair<TMP_Text, string>(t, chave));
    }

    // ---------- Ações ----------

    private void Selecionar(int indice)
    {
        _selecionado = Ordem[indice];
        Atualizar();
        if (_botoes[indice] != null)
        {
            Transform t = _botoes[indice].transform;
            t.DOKill();
            t.localScale = _escalas[indice] * _escalaSelecionada;
            t.DOPunchScale(Vector3.one * 0.08f, 0.2f, 6, 1f).SetUpdate(true);
        }
    }

    private void Comprar()
    {
        if (Herois.Comprar(_selecionado)) Comprou();
        else Negado(_btnComprar);
    }

    private void Equipar()
    {
        Herois.Equipar(_selecionado);
        Atualizar();
        if (_btnEquipar != null) _btnEquipar.transform.DOPunchScale(Vector3.one * 0.1f, 0.2f, 6, 1f).SetUpdate(true);
    }

    private void Evoluir(AtributoFlecha atributo)
    {
        if (Herois.Evoluir(_selecionado, atributo)) Comprou();
        else Negado(_btnLinha[(int)atributo]);
    }

    private void Comprou()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.buyUpgradeClip);
        Atualizar();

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
        Montar();
        foreach (var par in _textosFixos)
            if (par.Key != null) par.Key.text = LocalizationManager.Get(par.Value);

        int moedas = SaveManager.Instance != null ? SaveManager.Instance.dados.moedas : 0;
        bool disponivel = Herois.Disponivel(_selecionado);
        bool comprado = Herois.Comprado(_selecionado);
        bool equipado = Herois.Equipado() == _selecionado;

        Sprite icone = null;
        for (int i = 0; i < Ordem.Length; i++)
        {
            if (_botoes[i] == null) continue;
            Color cor = !Herois.Disponivel(Ordem[i]) ? _corEmBreve : (Herois.Comprado(Ordem[i]) ? Color.white : _corBloqueada);
            if (_fundos[i] != null) _fundos[i].color = cor;
            if (_icones[i] != null) _icones[i].color = cor;
            MarcarEquipado(i, Herois.Equipado() == Ordem[i]);
            Transform t = _botoes[i].transform;
            t.DOKill();
            t.localScale = _escalas[i] * (Ordem[i] == _selecionado ? _escalaSelecionada : 1f);
            if (Ordem[i] == _selecionado && _icones[i] != null) icone = _icones[i].sprite;
        }

        if (_imagemInfo != null)
        {
            _imagemInfo.sprite = icone;
            _imagemInfo.preserveAspect = true;
            _imagemInfo.color = disponivel ? Color.white : _corEmBreve;
        }
        if (_imagemUpgrade != null)
        {
            _imagemUpgrade.sprite = icone;
            _imagemUpgrade.preserveAspect = true;
        }
        if (_textoInfo != null) _textoInfo.text = LocalizationManager.Get(ChaveInfo(_selecionado));

        // Em breve: só a descrição
        if (_comprar != null) _comprar.SetActive(disponivel && !comprado);
        if (_equipar != null) _equipar.SetActive(disponivel && comprado);
        if (_upgrades != null) _upgrades.SetActive(disponivel && comprado);
        if (!disponivel) return;

        if (!comprado)
        {
            int custo = Herois.CustoCompra(_selecionado);
            if (_precoComprar != null) _precoComprar.text = custo.ToString();
            if (_btnComprar != null) _btnComprar.interactable = moedas >= custo;
            return;
        }

        if (_textoEquipar != null) _textoEquipar.text = LocalizationManager.Get(equipado ? "txt_equipado" : "txt_equipar");
        if (_btnEquipar != null) _btnEquipar.interactable = !equipado;

        for (int i = 0; i < 3; i++) AtualizarLinha((AtributoFlecha)i, moedas);
    }

    private void AtualizarLinha(AtributoFlecha atributo, int moedas)
    {
        int i = (int)atributo;
        if (_linhas[i] == null) return;
        bool tem = Herois.TemAtributo(_selecionado, atributo);
        _linhas[i].SetActive(tem);
        if (!tem) return;

        bool max = Herois.NoMaximo(_selecionado, atributo);
        if (_textoLinha[i] != null)
        {
            string nome, valor;
            switch (atributo)
            {
                case AtributoFlecha.Dano:
                    nome = LocalizationManager.Get(_selecionado == TipoHeroi.Iara ? "hero_up_heal" : "arrow_up_damage");
                    valor = Herois.TextoPoder(_selecionado);
                    break;
                case AtributoFlecha.Duracao:
                    nome = LocalizationManager.Get("arrow_up_duration");
                    valor = Herois.CurupiraDuracao().ToString("0.#") + " s";
                    break;
                default:
                    nome = LocalizationManager.Get("arrow_up_cooldown");
                    valor = Herois.Recarga(_selecionado).ToString("0.#") + " s";
                    break;
            }
            _textoLinha[i].text = $"{nome}\n{LocalizationManager.Get("level_prefix")}{valor}";
        }

        int custo = Herois.CustoUpgrade(_selecionado, atributo);
        if (_precoLinha[i] != null) _precoLinha[i].text = max ? LocalizationManager.Get("max_level") : custo.ToString();
        if (_btnLinha[i] != null) _btnLinha[i].interactable = !max && moedas >= custo;
    }

    // Contorno verde no herói que vai para a batalha
    private void MarcarEquipado(int i, bool equipado)
    {
        if (_fundos[i] == null) return;
        Outline o = _fundos[i].GetComponent<Outline>();
        if (o == null)
        {
            if (!equipado) return;
            o = _fundos[i].gameObject.AddComponent<Outline>();
            o.effectDistance = new Vector2(5f, -5f);
            o.useGraphicAlpha = true;
        }
        o.effectColor = _corEquipado;
        o.enabled = equipado;
    }

    private static string ChaveInfo(TipoHeroi h)
    {
        switch (h)
        {
            case TipoHeroi.Boitata: return "info_heroi_boitata";
            case TipoHeroi.Iara: return "info_heroi_iara";
            case TipoHeroi.Curupira: return "info_heroi_curupira";
            case TipoHeroi.Saci: return "info_heroi_saci";
            case TipoHeroi.Caipora: return "info_heroi_caipora";
            default: return "info_heroi_anhanga";
        }
    }

    // ---------- Cópia do visual da aba de flechas ----------

    // Acha na cópia o mesmo objeto que "alvo" é no modelo (pelo caminho de posições)
    public static Transform Correspondente(Transform raizModelo, Transform raizCopia, Transform alvo)
    {
        if (alvo == null) return null;
        List<int> caminho = new List<int>();
        Transform t = alvo;
        while (t != null && t != raizModelo)
        {
            caminho.Add(t.GetSiblingIndex());
            t = t.parent;
        }
        if (t != raizModelo) return null; // não está dentro do modelo
        Transform r = raizCopia;
        for (int i = caminho.Count - 1; i >= 0; i--)
        {
            if (caminho[i] >= r.childCount) return null;
            r = r.GetChild(caminho[i]);
        }
        return r;
    }

    private static T Copia<T>(Transform raizModelo, Transform raizCopia, Component alvo) where T : Component
    {
        Transform t = Correspondente(raizModelo, raizCopia, alvo != null ? alvo.transform : null);
        return t != null ? t.GetComponent<T>() : null;
    }

    private static GameObject CopiaGO(Transform raizModelo, Transform raizCopia, GameObject alvo)
    {
        Transform t = Correspondente(raizModelo, raizCopia, alvo != null ? alvo.transform : null);
        return t != null ? t.gameObject : null;
    }

    // Tira os cliques que vieram do modelo e liga o novo
    private static Button NovoClique(Button b, UnityEngine.Events.UnityAction acao)
    {
        if (b == null) return null;
        b.onClick = new Button.ButtonClickedEvent();
        b.onClick.AddListener(acao);
        return b;
    }

    private static TMP_Text AcharTexto(Transform raiz, string comecaCom)
    {
        foreach (TMP_Text t in raiz.GetComponentsInChildren<TMP_Text>(true))
            if (t.name.StartsWith(comecaCom)) return t;
        return null;
    }
}
