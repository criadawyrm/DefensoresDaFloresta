using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Herói na batalha: botão no canto esquerdo (espelho do botão da Flecha de Poder).
// Pronto → (toque) → poder → Recarga → Pronto
//
// Criado sozinho quando a batalha abre e há um herói equipado: não precisa
// estar na cena. A arte dos heróis fica no SkillButton da cena da batalha.
public class HeroiBatalha : MonoBehaviour
{
    private enum Estado { Pronto, Ativo, Recarga }

    // ---------- Criação automática ----------

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Registrar()
    {
        SceneManager.sceneLoaded -= AoCarregarCena;
        SceneManager.sceneLoaded += AoCarregarCena;
    }

    // Roda depois do Awake e antes do Start dos objetos da cena
    private static void AoCarregarCena(Scene cena, LoadSceneMode modo)
    {
        TipoHeroi heroi = Herois.Equipado();
        if (heroi == TipoHeroi.Nenhum) return;

        SkillButton modelo = FindFirstObjectByType<SkillButton>(FindObjectsInactive.Include);
        if (modelo == null) return; // não é a batalha

        GameObject go = Instantiate(modelo.gameObject, modelo.transform.parent);
        go.name = "Btn_Heroi";
        go.SetActive(true);

        // Tira o script da flecha da cópia (antes do Start dela rodar)
        DestroyImmediate(go.GetComponent<SkillButton>());

        HeroiBatalha hb = go.AddComponent<HeroiBatalha>();
        hb.Montar(modelo, heroi);
    }

    // ---------- Botão ----------

    private TipoHeroi _heroi;
    private Button _botao;
    private Image _overlay;
    private Estado _estado = Estado.Pronto;
    private float _tempo;
    private float _tempoTotal;
    private Vector3 _escalaBase;
    private Tween _pulso;
    private LevelManager _levelManager;
    private bool _podeUsar;

    private readonly List<Enemy> _inimigos = new List<Enemy>();
    private readonly HashSet<Enemy> _atingidos = new HashSet<Enemy>();
    private Material _material;
    private SkillButton _arte; // guarda os sprites dos heróis
    private int _camada;
    private int _ordem;

    private void Montar(SkillButton modelo, TipoHeroi heroi)
    {
        _heroi = heroi;
        _arte = modelo;
        Transform raizModelo = modelo.transform;

        Transform t = HeroPower.Correspondente(raizModelo, transform, modelo.Botao != null ? modelo.Botao.transform : null);
        _botao = t != null ? t.GetComponent<Button>() : GetComponent<Button>();
        t = HeroPower.Correspondente(raizModelo, transform, modelo.Overlay != null ? modelo.Overlay.transform : null);
        _overlay = t != null ? t.GetComponent<Image>() : null;
        t = HeroPower.Correspondente(raizModelo, transform, modelo.Icone != null ? modelo.Icone.transform : null);
        Image icone = t != null ? t.GetComponent<Image>() : null;

        Sprite sprite = modelo.IconeHeroi(heroi);
        if (icone != null && sprite != null)
        {
            icone.sprite = sprite;
            icone.preserveAspect = true;
        }

        if (_botao != null)
        {
            _botao.onClick = new Button.ButtonClickedEvent();
            _botao.onClick.AddListener(AoTocar);
        }

        // Espelha a posição: o botão da flecha fica à direita, o do herói à esquerda
        RectTransform rm = modelo.transform as RectTransform;
        RectTransform rt = transform as RectTransform;
        rt.anchorMin = new Vector2(1f - rm.anchorMin.x, rm.anchorMin.y);
        rt.anchorMax = new Vector2(1f - rm.anchorMax.x, rm.anchorMax.y);
        rt.anchoredPosition = new Vector2(-rm.anchoredPosition.x, rm.anchoredPosition.y);

        // Canvas próprio: a barra de recarga não redesenha a interface inteira
        if (GetComponent<Canvas>() == null)
        {
            gameObject.AddComponent<Canvas>();
            gameObject.AddComponent<GraphicRaycaster>();
        }
    }

    private void Start()
    {
        _levelManager = FindFirstObjectByType<LevelManager>();
        _escalaBase = transform.localScale;
        if (_overlay != null) _overlay.fillAmount = 0f;
        _estado = Estado.Pronto;
        AtualizarInteragivel(true);
    }

    private void Update()
    {
        // Só dá para usar com a batalha rolando (não no tutorial nem no game over)
        bool lutando = _levelManager != null && _levelManager.CurrentState == GameState.Fighting;
        if (lutando != _podeUsar) AtualizarInteragivel(lutando);

        if (_estado != Estado.Recarga) return;

        _tempo -= Time.deltaTime;
        if (_tempo <= 0f)
        {
            FicarPronto();
            return;
        }

        float fill = Mathf.Clamp01(_tempo / _tempoTotal);
        if (_overlay != null && Mathf.Abs(_overlay.fillAmount - fill) >= 0.005f)
            _overlay.fillAmount = fill;
    }

    private void AtualizarInteragivel(bool lutando)
    {
        _podeUsar = lutando;
        if (_botao != null) _botao.interactable = lutando && _estado == Estado.Pronto;
    }

    private void AoTocar()
    {
        if (_estado != Estado.Pronto || !_podeUsar) return;

        _estado = Estado.Ativo;
        if (_botao != null) _botao.interactable = false;
        if (_overlay != null) _overlay.fillAmount = 0f;

        _pulso?.Kill();
        transform.localScale = _escalaBase;
        _pulso = transform.DOScale(_escalaBase * 1.12f, 0.35f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetLink(gameObject);

        PrepararDesenho();
        switch (_heroi)
        {
            case TipoHeroi.Boitata: StartCoroutine(Boitata()); break;
            case TipoHeroi.Iara: StartCoroutine(Iara()); break;
            case TipoHeroi.Curupira: StartCoroutine(Curupira()); break;
            default: ComecarRecarga(); break;
        }
    }

    private void ComecarRecarga()
    {
        _pulso?.Kill();
        transform.localScale = _escalaBase;

        _estado = Estado.Recarga;
        _tempoTotal = _tempo = Herois.Recarga(_heroi);
        if (_overlay != null) _overlay.fillAmount = 1f;
    }

    private void FicarPronto()
    {
        _estado = Estado.Pronto;
        if (_overlay != null) _overlay.fillAmount = 0f;
        AtualizarInteragivel(_podeUsar);

        transform.DOComplete();
        transform.DOPunchScale(Vector3.one * 0.15f, 0.3f, 6, 1f).SetLink(gameObject);
    }

    private void OnDestroy()
    {
        _pulso?.Kill();
    }

    // ---------- Boitatá: serpente de fogo cruza a tela ----------

    private const float BoitataTempo = 1.5f;        // tempo da cabeça do topo até a linha de defesa
    private const float BoitataAlturaCabeca = 2.2f;
    private const float BoitataAlturaCorpo = 2.0f;
    private const float BoitataEspaco = 1.25f;      // distância entre os pedaços do corpo
    private const int BoitataPedacos = 7;
    private const float BoitataZigue = 2.5f;        // passa pelas 3 trilhas (x = -2,5 / 0 / 2,5)

    private IEnumerator Boitata()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX(AudioManager.Instance.lightningClip);
        if (CameraShakeManager.Instance != null) CameraShakeManager.Instance.Shake(BoitataTempo, 0.12f);

        float topo = (_levelManager != null ? _levelManager.ScreenTopY : 8f) + BoitataAlturaCabeca;
        float fundo = _levelManager != null ? _levelManager.LinhaDeDefesaY - 0.5f : -3f;
        int dano = Herois.BoitataDano();

        Sprite[] cabecas = _arte != null ? _arte.BoitataCabeca : null;
        Sprite[] corpos = _arte != null ? _arte.BoitataCorpo : null;
        SpriteRenderer cabeca = NovoSprite("Boitata_Cabeca", Quadro(cabecas, 0), BoitataAlturaCabeca, 20);
        SpriteRenderer[] corpo = new SpriteRenderer[BoitataPedacos];
        for (int i = 0; i < corpo.Length; i++)
            corpo[i] = NovoSprite("Boitata_Corpo", Quadro(corpos, i), BoitataAlturaCorpo, 19 - i);

        // Caminho já percorrido pela cabeça (o corpo segue por ele).
        // Começa com uma reta acima da tela, para o corpo já entrar inteiro.
        List<Vector3> caminho = new List<Vector3>();
        for (int i = BoitataPedacos + 2; i >= 1; i--) caminho.Add(new Vector3(0f, topo + i * BoitataEspaco, 0f));

        Projectile[] machados = FindObjectsByType<Projectile>(FindObjectsSortMode.None);
        _atingidos.Clear();

        float t = 0f;
        while (t < BoitataTempo)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / BoitataTempo);
            float y = Mathf.Lerp(topo, fundo, k);
            Vector3 posCabeca = new Vector3(Mathf.Sin(k * Mathf.PI * 3f) * BoitataZigue, y, 0f);
            caminho.Add(posCabeca);

            PosicionarSerpente(cabeca, corpo, caminho, cabecas, corpos, t);

            // Queima quem a cabeça já passou (lenhadores e machados no ar)
            if (_levelManager != null) _levelManager.GetVisibleEnemies(_inimigos);
            foreach (Enemy e in _inimigos.ToArray())
            {
                if (e == null || _atingidos.Contains(e) || e.transform.position.y < y) continue;
                _atingidos.Add(e);
                int d = e.Tipo == TipoLenhador.Chefe ? Mathf.Max(1, dano / 2) : dano;
                e.TakeReflectedDamage(d); // fogo também quebra o escudo
            }
            foreach (Projectile p in machados)
                if (p != null && p.EhMachadoCaindo && p.transform.position.y >= y) p.Queimar();
            yield return null;
        }

        // Some em chamas
        const float sumir = 0.35f;
        float f = 0f;
        while (f < sumir)
        {
            f += Time.deltaTime;
            float a = 1f - Mathf.Clamp01(f / sumir);
            DefinirAlfa(cabeca, a);
            foreach (SpriteRenderer sr in corpo) DefinirAlfa(sr, a);
            yield return null;
        }

        Destroy(cabeca.gameObject);
        foreach (SpriteRenderer sr in corpo) Destroy(sr.gameObject);
        ComecarRecarga();
    }

    private static void PosicionarSerpente(SpriteRenderer cabeca, SpriteRenderer[] corpo, List<Vector3> caminho,
                                           Sprite[] cabecas, Sprite[] corpos, float t)
    {
        Vector3 c = caminho[caminho.Count - 1];
        Vector3 dirCabeca = c - PontoAtras(caminho, 0.3f);
        cabeca.transform.position = c;
        cabeca.transform.rotation = Girar(dirCabeca);
        cabeca.sprite = Quadro(cabecas, (int)(t * 8f)); // abre a boca e cospe fogo

        for (int i = 0; i < corpo.Length; i++)
        {
            float dist = BoitataEspaco * (i + 0.8f);
            Vector3 p = PontoAtras(caminho, dist);
            Vector3 dir = PontoAtras(caminho, dist - 0.3f) - PontoAtras(caminho, dist + 0.3f);
            corpo[i].transform.position = p;
            corpo[i].transform.rotation = Girar(dir);
            corpo[i].sprite = Quadro(corpos, (int)(t * 10f) + i); // chamas tremulando, cada pedaço num quadro
        }
    }

    // Ponto do caminho a "distancia" atrás da cabeça
    private static Vector3 PontoAtras(List<Vector3> caminho, float distancia)
    {
        if (distancia <= 0f) return caminho[caminho.Count - 1];
        float resta = distancia;
        for (int i = caminho.Count - 1; i > 0; i--)
        {
            Vector3 a = caminho[i], b = caminho[i - 1];
            float seg = Vector3.Distance(a, b);
            if (seg >= resta && seg > 0f) return Vector3.Lerp(a, b, resta / seg);
            resta -= seg;
        }
        return caminho[0] + Vector3.up * resta;
    }

    // A arte aponta para baixo (a serpente desce): gira para seguir a direção do movimento
    private static Quaternion Girar(Vector3 direcao)
    {
        if (direcao.sqrMagnitude < 0.0001f) return Quaternion.identity;
        float ang = Mathf.Atan2(direcao.y, direcao.x) * Mathf.Rad2Deg + 90f;
        return Quaternion.Euler(0f, 0f, ang);
    }

    // ---------- Iara: surge, canta e cura a árvore e os arqueiros ----------

    private const float IaraAltura = 2.6f;

    private IEnumerator Iara()
    {
        Sprite[] q = _arte != null ? _arte.IaraQuadros : null;
        Vector3 arvore = _levelManager != null && _levelManager.Arvore != null ? _levelManager.Arvore.transform.position : new Vector3(0f, -5.4f, 0f);
        SpriteRenderer iara = NovoSprite("Iara", Quadro(q, 0), IaraAltura, 15);
        iara.transform.position = arvore + new Vector3(0f, -1.3f, 0f);
        DefinirAlfa(iara, 0f);

        // Surge da água
        float t = 0f;
        while (t < 0.25f) { t += Time.deltaTime; DefinirAlfa(iara, t / 0.25f); yield return null; }
        iara.sprite = Quadro(q, 1);
        yield return new WaitForSeconds(0.3f);

        // Canto: cura agora
        iara.sprite = Quadro(q, 2);
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX(AudioManager.Instance.buyUpgradeClip);
        Curar(arvore);
        yield return new WaitForSeconds(0.6f);

        iara.sprite = Quadro(q, 1);
        yield return new WaitForSeconds(0.25f);

        // Mergulha e some
        iara.sprite = Quadro(q, 3);
        t = 0f;
        while (t < 0.4f) { t += Time.deltaTime; DefinirAlfa(iara, 1f - t / 0.4f); yield return null; }
        Destroy(iara.gameObject);
        ComecarRecarga();
    }

    private void Curar(Vector3 arvore)
    {
        float cura = Herois.IaraCura();
        if (_levelManager != null && _levelManager.Arvore != null)
        {
            _levelManager.Arvore.Curar(cura);
            StartCoroutine(Onda(arvore + Vector3.up * 0.3f, 7f, 0.9f));
        }

        bool reviveu = !Herois.IaraRevive();
        if (_levelManager == null) return;
        foreach (Shooter s in _levelManager.Arqueiros)
        {
            if (s == null) continue;
            Ally a = s.GetComponent<Ally>();
            if (a == null) continue;
            if (a.Vivo) a.Curar(cura);
            else if (!reviveu)
            {
                a.Reviver(0.5f);
                reviveu = true;
            }
            else continue;
            StartCoroutine(Onda(s.transform.position, 2.6f, 0.7f));
        }
    }

    // Onda de água com notas: cresce, gira devagar e some
    private IEnumerator Onda(Vector3 centro, float larguraFinal, float tempo)
    {
        Sprite s = _arte != null ? _arte.IaraOnda : null;
        if (s == null) yield break;
        SpriteRenderer sr = NovoSprite("Iara_Onda", s, 1f, 14);
        sr.transform.position = centro;
        float largura = s.bounds.size.x;
        float t = 0f;
        while (t < tempo)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / tempo);
            float escala = Mathf.Lerp(0.3f, larguraFinal, 1f - (1f - k) * (1f - k)) / largura;
            sr.transform.localScale = new Vector3(escala, escala, 1f);
            sr.transform.rotation = Quaternion.Euler(0f, 0f, -40f * k);
            DefinirAlfa(sr, k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f);
            yield return null;
        }
        Destroy(sr.gameObject);
    }

    // ---------- Curupira: lanças de fogo na trilha do Pajé ----------

    private const float CurupiraIntervalo = 0.5f;
    private const float CurupiraVelocidadeLanca = 16f;
    private const float CurupiraAltura = 2.2f;
    private const float LancaAltura = 1.3f;

    private IEnumerator Curupira()
    {
        float laneX = ShieldController.Instance != null ? ShieldController.Instance.CurrentLaneX : 0f;
        float baseY = ShieldController.Instance != null ? ShieldController.Instance.transform.position.y + 1.1f : -2f;
        Vector3 origem = new Vector3(laneX, baseY, 0f);
        float duracao = Herois.CurupiraDuracao();
        int dano = Herois.CurupiraDano();

        Sprite[] q = _arte != null ? _arte.CurupiraQuadros : null;
        SpriteRenderer cur = NovoSprite("Curupira", Quadro(q, 0), CurupiraAltura, 12);
        cur.transform.position = origem;
        Vector3 escala = cur.transform.localScale;
        cur.transform.localScale = Vector3.zero;
        cur.transform.DOScale(escala, 0.25f).SetEase(Ease.OutBack).SetLink(cur.gameObject);

        if (DamagePopupManager.Instance != null)
            DamagePopupManager.Instance.ShowText(LocalizationManager.Get("hero_curupira_call"), origem + Vector3.up * (CurupiraAltura + 0.3f));

        float t = 0f, proximaLanca = 0.3f, arremesso = -1f;
        while (t < duracao)
        {
            t += Time.deltaTime;

            // Quadros: 0-1 parado | 2-3 prepara | 4 solta a lança | 5 braço esticado
            if (arremesso >= 0f)
            {
                arremesso += Time.deltaTime;
                int quadro = arremesso < 0.07f ? 2 : arremesso < 0.14f ? 3 : arremesso < 0.21f ? 4 : 5;
                cur.sprite = Quadro(q, quadro);
                if (arremesso >= 0.33f) arremesso = -1f;
            }
            else cur.sprite = Quadro(q, (int)(t * 4f) % 2);

            proximaLanca -= Time.deltaTime;
            if (proximaLanca <= 0f && _levelManager != null)
            {
                _levelManager.GetVisibleEnemiesInLane(laneX, _inimigos);
                Enemy alvo = null;
                foreach (Enemy e in _inimigos)
                    if (e != null && e.transform.position.y > origem.y) { alvo = e; break; } // o mais perto
                if (alvo != null)
                {
                    arremesso = 0f;
                    StartCoroutine(Lanca(origem + new Vector3(0.35f, CurupiraAltura * 0.75f, 0f), alvo, dano, 0.14f));
                    proximaLanca = CurupiraIntervalo;
                }
            }
            yield return null;
        }

        // Vai embora
        float f = 0f;
        while (f < 0.25f) { f += Time.deltaTime; DefinirAlfa(cur, 1f - f / 0.25f); yield return null; }
        Destroy(cur.gameObject);
        ComecarRecarga();
    }

    private IEnumerator Lanca(Vector3 origem, Enemy alvo, int dano, float espera)
    {
        yield return new WaitForSeconds(espera); // sai da mão no quadro em que ele solta
        if (alvo == null || !alvo.gameObject.activeInHierarchy) yield break;

        SpriteRenderer lanca = NovoSprite("Curupira_Lanca", _arte != null ? _arte.CurupiraLanca : null, LancaAltura, 13);
        Vector3 ponta = origem;
        lanca.transform.position = ponta;
        while (alvo != null && alvo.gameObject.activeInHierarchy)
        {
            Vector3 destino = alvo.transform.position;
            Vector3 dir = destino - ponta;
            ponta = Vector3.MoveTowards(ponta, destino, CurupiraVelocidadeLanca * Time.deltaTime);
            lanca.transform.position = ponta;
            if (dir.sqrMagnitude > 0.0001f) // a arte aponta para cima
                lanca.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f);
            if ((ponta - destino).sqrMagnitude < 0.01f)
            {
                alvo.TakeDamage(dano);
                break;
            }
            yield return null;
        }
        Destroy(lanca.gameObject);
    }

    // ---------- Desenho ----------

    // Usa o material e a camada dos sprites da batalha (funciona no URP 2D e no build)
    private void PrepararDesenho()
    {
        if (_material != null) return;
        SpriteRenderer referencia = ShieldController.Instance != null ? ShieldController.Instance.GetComponentInChildren<SpriteRenderer>() : null;
        if (referencia == null) referencia = FindFirstObjectByType<SpriteRenderer>();
        if (referencia == null) return;
        _material = referencia.sharedMaterial;
        _camada = referencia.sortingLayerID;
        _ordem = referencia.sortingOrder + 10;
    }

    // Cria um sprite do tamanho pedido (altura em unidades do mundo)
    private SpriteRenderer NovoSprite(string nome, Sprite sprite, float altura, int ordemExtra)
    {
        GameObject go = new GameObject(nome);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        if (_material != null) sr.sharedMaterial = _material;
        sr.sortingLayerID = _camada;
        sr.sortingOrder = _ordem + ordemExtra;
        if (sprite != null && sprite.bounds.size.y > 0f)
        {
            float e = altura / sprite.bounds.size.y;
            go.transform.localScale = new Vector3(e, e, 1f);
        }
        return sr;
    }

    private static Sprite Quadro(Sprite[] quadros, int indice)
    {
        if (quadros == null || quadros.Length == 0) return null;
        return quadros[((indice % quadros.Length) + quadros.Length) % quadros.Length];
    }

    private static void DefinirAlfa(SpriteRenderer sr, float alfa)
    {
        if (sr == null) return;
        Color c = sr.color;
        c.a = Mathf.Clamp01(alfa);
        sr.color = c;
    }
}
