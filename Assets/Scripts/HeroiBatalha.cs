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
// estar na cena. Os efeitos são provisórios (desenhados por código) até a arte
// final chegar.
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
    private int _camada;
    private int _ordem;

    private void Montar(SkillButton modelo, TipoHeroi heroi)
    {
        _heroi = heroi;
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
            case TipoHeroi.Iara: Iara(); break;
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

    private const float BoitataTempo = 1.3f;
    private const int BoitataPontosCauda = 14;

    private IEnumerator Boitata()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX(AudioManager.Instance.lightningClip);
        if (CameraShakeManager.Instance != null) CameraShakeManager.Instance.Shake(BoitataTempo, 0.12f);

        float topo = _levelManager != null ? _levelManager.ScreenTopY + 1f : 6f;
        float fundo = _levelManager != null ? _levelManager.LinhaDeDefesaY - 0.5f : -3f;
        int dano = Herois.BoitataDano();

        LineRenderer brilho = NovaLinha("Boitata_Brilho", 0);
        LineRenderer corpo = NovaLinha("Boitata_Corpo", 1);
        AnimationCurve largura = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.25f, 0.8f), new Keyframe(1f, 0.05f));
        brilho.widthCurve = largura; brilho.widthMultiplier = 1.1f;
        corpo.widthCurve = largura; corpo.widthMultiplier = 0.55f;
        brilho.colorGradient = Degrade(new Color(1f, 0.45f, 0.05f, 0.55f), new Color(0.8f, 0.1f, 0f, 0f));
        corpo.colorGradient = Degrade(new Color(1f, 0.95f, 0.5f, 1f), new Color(1f, 0.35f, 0f, 0.2f));

        List<Vector3> cauda = new List<Vector3>();
        Projectile[] machados = FindObjectsByType<Projectile>(FindObjectsSortMode.None);
        _atingidos.Clear();

        float t = 0f;
        while (t < BoitataTempo + 0.35f)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / BoitataTempo);
            float y = Mathf.Lerp(topo, fundo, k);
            float x = Mathf.Sin(k * Mathf.PI * 3f) * 2.6f; // ziguezague pelas 3 trilhas
            Vector3 cabeca = new Vector3(x, y, 0f);

            if (k < 1f) cauda.Insert(0, cabeca);
            else if (cauda.Count > 0) cauda.RemoveAt(cauda.Count - 1); // a cauda some no fim
            while (cauda.Count > BoitataPontosCauda) cauda.RemoveAt(cauda.Count - 1);
            AplicarPontos(brilho, cauda);
            AplicarPontos(corpo, cauda);

            // Queima quem a cabeça já passou (lenhadores e machados no ar)
            if (k < 1f)
            {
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
            }
            yield return null;
        }

        Destroy(brilho.gameObject);
        Destroy(corpo.gameObject);
        ComecarRecarga();
    }

    // ---------- Iara: cura a árvore e os arqueiros ----------

    private void Iara()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlaySFX(AudioManager.Instance.buyUpgradeClip);
        float cura = Herois.IaraCura();
        Color agua = new Color(0.45f, 0.85f, 1f, 0.9f);

        if (_levelManager != null && _levelManager.Arvore != null)
        {
            _levelManager.Arvore.Curar(cura);
            StartCoroutine(Anel(_levelManager.Arvore.transform.position + Vector3.up * 0.5f, 3.2f, agua, 0.8f));
        }

        bool reviveu = !Herois.IaraRevive();
        if (_levelManager != null)
        {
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
                StartCoroutine(Anel(s.transform.position, 1.1f, agua, 0.6f));
            }
        }
        ComecarRecarga();
    }

    // ---------- Curupira: lanças de fogo na trilha do Pajé ----------

    private const float CurupiraIntervalo = 0.5f;
    private const float CurupiraVelocidadeLanca = 16f;

    private IEnumerator Curupira()
    {
        float laneX = ShieldController.Instance != null ? ShieldController.Instance.CurrentLaneX : 0f;
        float baseY = ShieldController.Instance != null ? ShieldController.Instance.transform.position.y + 1.1f : -2f;
        Vector3 origem = new Vector3(laneX, baseY, 0f);
        float duracao = Herois.CurupiraDuracao();
        int dano = Herois.CurupiraDano();

        // Marca provisória do Curupira: chama laranja pulsando na trilha
        LineRenderer marca = NovaLinha("Curupira", 1);
        marca.loop = true;
        marca.widthMultiplier = 0.12f;
        marca.colorGradient = Degrade(new Color(1f, 0.55f, 0.1f, 1f), new Color(1f, 0.2f, 0f, 1f));
        if (DamagePopupManager.Instance != null)
            DamagePopupManager.Instance.ShowText(LocalizationManager.Get("hero_curupira_call"), origem + Vector3.up * 0.5f);

        float t = 0f, proximaLanca = 0f;
        while (t < duracao)
        {
            t += Time.deltaTime;
            Circulo(marca, origem, 0.4f + Mathf.Sin(t * 8f) * 0.05f, 20);

            proximaLanca -= Time.deltaTime;
            if (proximaLanca <= 0f && _levelManager != null)
            {
                _levelManager.GetVisibleEnemiesInLane(laneX, _inimigos);
                Enemy alvo = null;
                foreach (Enemy e in _inimigos)
                    if (e != null && e.transform.position.y > origem.y) { alvo = e; break; } // o mais perto
                if (alvo != null)
                {
                    StartCoroutine(Lanca(origem, alvo, dano));
                    proximaLanca = CurupiraIntervalo;
                }
            }
            yield return null;
        }

        Destroy(marca.gameObject);
        ComecarRecarga();
    }

    private IEnumerator Lanca(Vector3 origem, Enemy alvo, int dano)
    {
        LineRenderer lanca = NovaLinha("Lanca", 2);
        lanca.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.3f));
        lanca.widthMultiplier = 0.14f;
        lanca.colorGradient = Degrade(new Color(1f, 0.95f, 0.6f, 1f), new Color(1f, 0.3f, 0f, 0.6f));

        Vector3 ponta = origem;
        while (alvo != null && alvo.gameObject.activeInHierarchy)
        {
            Vector3 destino = alvo.transform.position;
            ponta = Vector3.MoveTowards(ponta, destino, CurupiraVelocidadeLanca * Time.deltaTime);
            Vector3 dir = (destino - origem).normalized;
            lanca.positionCount = 2;
            lanca.SetPosition(0, ponta);
            lanca.SetPosition(1, ponta - dir * 0.7f);
            if ((ponta - destino).sqrMagnitude < 0.01f)
            {
                alvo.TakeDamage(dano);
                break;
            }
            yield return null;
        }
        Destroy(lanca.gameObject);
    }

    // ---------- Desenho provisório ----------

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

    private LineRenderer NovaLinha(string nome, int ordemExtra)
    {
        GameObject go = new GameObject(nome);
        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.numCapVertices = 4;
        lr.numCornerVertices = 4;
        lr.positionCount = 0;
        if (_material != null) lr.sharedMaterial = _material;
        lr.sortingLayerID = _camada;
        lr.sortingOrder = _ordem + ordemExtra;
        return lr;
    }

    private static void AplicarPontos(LineRenderer lr, List<Vector3> pontos)
    {
        lr.positionCount = pontos.Count;
        for (int i = 0; i < pontos.Count; i++) lr.SetPosition(i, pontos[i]);
    }

    private static void Circulo(LineRenderer lr, Vector3 centro, float raio, int segmentos)
    {
        lr.positionCount = segmentos;
        for (int i = 0; i < segmentos; i++)
        {
            float a = i * Mathf.PI * 2f / segmentos;
            lr.SetPosition(i, centro + new Vector3(Mathf.Cos(a) * raio, Mathf.Sin(a) * raio, 0f));
        }
    }

    // Anel de água que cresce e some
    private IEnumerator Anel(Vector3 centro, float raioFinal, Color cor, float tempo)
    {
        LineRenderer lr = NovaLinha("Anel", 0);
        lr.loop = true;
        float t = 0f;
        while (t < tempo)
        {
            t += Time.deltaTime;
            float k = t / tempo;
            lr.widthMultiplier = Mathf.Lerp(0.25f, 0.04f, k);
            Color c = cor;
            c.a = cor.a * (1f - k);
            lr.startColor = lr.endColor = c;
            Circulo(lr, centro, Mathf.Lerp(0.2f, raioFinal, k), 32);
            yield return null;
        }
        Destroy(lr.gameObject);
    }

    private static Gradient Degrade(Color inicio, Color fim)
    {
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(inicio, 0f), new GradientColorKey(fim, 1f) },
            new[] { new GradientAlphaKey(inicio.a, 0f), new GradientAlphaKey(fim.a, 1f) });
        return g;
    }
}
