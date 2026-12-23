using UnityEngine;
using System;
using System.Collections.Generic;
using DG.Tweening;

[RequireComponent(typeof(BoxCollider2D))]
public class Enemy : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private int _maxHp = 3;

    [Header("References")]
    [SerializeField] private SpriteRenderer _spriteRenderer; // Arraste o Visuals > Sprite aqui
    
    [Header("Efeitos Visuais")]
    [SerializeField] private ParticleSystem _deathVFXPrefab;
    [SerializeField] private HealthDisplay _healthDisplay;

    [Header("Variações Visuais e Caminhada (Lenhadores)")]
    [Tooltip("Todos os quadros, tipo por tipo: os primeiros N são do 1º lenhador, os N seguintes do 2º, e assim por diante.")]
    [SerializeField] private Sprite[] _lumberjackSprites;
    [Tooltip("Quantos quadros de caminhada cada tipo de lenhador tem (N). Use 1 se a lista tiver só imagens paradas.")]
    [SerializeField] private int _framesPerLumberjack = 6;
    [Tooltip("Quadros por segundo da caminhada na velocidade base. Acompanha o downgrade de velocidade.")]
    [SerializeField] private float _walkFps = 8f;

    [Header("Tipos especiais (arte opcional)")]
    [Tooltip("Quadros de caminhada do lenhador com motosserra. Vazio = lenhador comum pintado (provisório).")]
    [SerializeField] private Sprite[] _spritesMotosserra;
    [SerializeField] private Sprite[] _spritesEscudo;
    [SerializeField] private Sprite[] _spritesChefe;
    [Tooltip("Cores provisórias enquanto os tipos não têm arte própria")]
    [SerializeField] private Color _corMotosserra = new Color(1f, 0.65f, 0.5f, 1f);
    [SerializeField] private Color _corEscudo = new Color(0.65f, 0.75f, 0.95f, 1f);
    [SerializeField] private Color _corChefe = new Color(0.85f, 0.55f, 0.55f, 1f);

    public event Action<Enemy> OnDied;
    public event Action<int, int> OnHealthChanged;
    public int CoinReward { get; private set; } = 2;

    // Cache de componente: evita GetComponent/TryGetComponent repetido no
    // LevelManager toda vez que um Shooter precisa ser encontrado neste inimigo.
    public Shooter Shooter { get; private set; }

    private int _currentHp;

    // Tipo do lenhador (comum, motosserra, escudo, chefe)
    public TipoLenhador Tipo { get; private set; } = TipoLenhador.Comum;
    public bool Arremessa => Tipo != TipoLenhador.Motosserra; // motosserra só corre
    public bool EscudoAtivo { get; private set; }
    private float _velocidadeTipo = 1f;
    private Color _corTipo = Color.white;
    private Vector3 _rootBaseScale = Vector3.one;
    private float _proximoAvisoBloqueio;

    // Caminhada: qual tipo de lenhador foi sorteado e em que ponto da animação está
    private Sprite[] _quadros;
    private int _variantFirstFrame;
    private int _variantFrameCount;
    private float _walkAnimTime;
    private int _quadroAtual = -1; // evita trocar o sprite quando o quadro não mudou

    // Flecha de Gelo: lentidão temporária
    private static readonly Color CorCongelado = new Color(0.55f, 0.8f, 1f, 1f);
    private float _slowTimer;
    private float _slowFactor = 1f;

    // Multiplicador de velocidade deste lenhador (1 = normal). O LevelManager
    // usa para mover, e a caminhada anima no mesmo ritmo.
    public float SpeedMultiplier => (_slowTimer > 0f ? _slowFactor : 1f) * _velocidadeTipo;
    // Flecha de Veneno: dano contínuo
    private static readonly Color CorEnvenenado = new Color(0.6f, 1f, 0.45f, 1f);
    private float _poisonTimer;
    private float _poisonTickTimer;
    private float _poisonTickInterval = 1f;
    private int _poisonDamage;

    // Cor de fundo do lenhador: gelo tem prioridade, depois veneno
    private Color CorBase => _slowTimer > 0f ? CorCongelado : (_poisonTimer > 0f ? CorEnvenenado : _corTipo);

    // Escala do Visuals definida no prefab (para o tamanho ajustado no editor valer no jogo)
    private Vector3 _visualsBaseScale = Vector3.one;

    private void Awake()
    {
        Shooter = GetComponent<Shooter>();

        if (_spriteRenderer != null)
            _visualsBaseScale = _spriteRenderer.transform.localScale;
        _rootBaseScale = transform.localScale;
    }

    private void OnEnable()
    {
        if (_lumberjackSprites == null || _lumberjackSprites.Length == 0 || _spriteRenderer == null)
        {
            _variantFrameCount = 0;
            return;
        }

        // Sorteia um dos tipos de lenhador (cada tipo = um bloco de N quadros)
        int frames = Mathf.Clamp(_framesPerLumberjack, 1, _lumberjackSprites.Length);
        int variants = _lumberjackSprites.Length / frames;
        int variant = UnityEngine.Random.Range(0, variants);

        _quadros = _lumberjackSprites;
        _variantFirstFrame = variant * frames;
        _variantFrameCount = frames;

        // Cada lenhador começa num quadro diferente, para não andarem todos sincronizados
        _walkAnimTime = UnityEngine.Random.Range(0f, frames);
        _slowTimer = 0f;
        _poisonTimer = 0f;
        _quadroAtual = _variantFirstFrame + (int)_walkAnimTime;
        _spriteRenderer.sprite = _quadros[_quadroAtual];
    }

    private void Update()
    {
        if (_slowTimer > 0f)
        {
            _slowTimer -= Time.deltaTime;
            if (_slowTimer <= 0f)
            {
                _spriteRenderer.DOComplete();
                _spriteRenderer.DOColor(CorBase, 0.25f); // descongela
            }
        }

        if (_poisonTimer > 0f && _currentHp > 0)
        {
            _poisonTimer -= Time.deltaTime;
            _poisonTickTimer -= Time.deltaTime;

            if (_poisonTickTimer <= 0f)
            {
                _poisonTickTimer += _poisonTickInterval;
                TakeDamage(_poisonDamage);
                if (_currentHp <= 0) return; // morreu envenenado
            }

            if (_poisonTimer <= 0f)
            {
                _spriteRenderer.DOComplete();
                _spriteRenderer.DOColor(CorBase, 0.25f); // veneno passou
            }
        }

        if (_variantFrameCount <= 1) return;

        // A animação acompanha a velocidade de caminhada (downgrade da loja),
        // para os pés não "patinarem" no chão
        float speedFactor = 1f;
        if (UpgradeManager.Instance != null)
            speedFactor = UpgradeManager.Instance.GetLumberjackSpeedMultiplier();
        speedFactor *= SpeedMultiplier;

        _walkAnimTime += Time.deltaTime * _walkFps * speedFactor;
        if (_walkAnimTime >= _variantFrameCount) _walkAnimTime -= _variantFrameCount;

        int frame = _variantFirstFrame + Mathf.Min((int)_walkAnimTime, _variantFrameCount - 1);
        if (frame != _quadroAtual)
        {
            _quadroAtual = frame;
            _spriteRenderer.sprite = _quadros[frame];
        }
    }

    // Chamado pelo LevelManager quando uma onda começar
    public void Spawn(int currentWave, TipoLenhador tipo = TipoLenhador.Comum)
    {
        _spriteRenderer.transform.DOKill();
        _spriteRenderer.DOKill(); // piscar de cor que sobrou de quando ele morreu
        // Volta ao tamanho do prefab (antes forçava 1 e desfazia o ajuste de tamanho)
        _spriteRenderer.transform.localScale = _visualsBaseScale;
        _slowTimer = 0f;
        _poisonTimer = 0f;

        int baseHp = 3;
        _maxHp = baseHp + ((currentWave - 1) * 2);

        // Escalonamento de recompensa! (Onda 1 = 2, Onda 2 = 4, Onda 3 = 6...)
        CoinReward = 2 + ((currentWave - 1) * 2);

        AplicarTipo(tipo);
        _currentHp = _maxHp;
        _spriteRenderer.color = _corTipo;

        OnHealthChanged?.Invoke(_currentHp, _maxHp);
        if (_healthDisplay != null)
        {
            _healthDisplay.UpdateHealth(_currentHp);
        }
    }

    private void AplicarTipo(TipoLenhador tipo)
    {
        Tipo = tipo;
        EscudoAtivo = tipo == TipoLenhador.Escudo;
        _velocidadeTipo = 1f;
        transform.localScale = _rootBaseScale;
        Sprite[] arte = null;
        Color provisoria = Color.white;

        switch (tipo)
        {
            case TipoLenhador.Motosserra:
                _maxHp = Mathf.Max(1, Mathf.RoundToInt(_maxHp * TiposDeLenhador.MotosserraVida));
                CoinReward = Mathf.RoundToInt(CoinReward * TiposDeLenhador.MotosserraDiamantes);
                _velocidadeTipo = TiposDeLenhador.MotosserraVelocidade;
                arte = _spritesMotosserra; provisoria = _corMotosserra;
                break;
            case TipoLenhador.Escudo:
                CoinReward = Mathf.RoundToInt(CoinReward * TiposDeLenhador.EscudoDiamantes);
                arte = _spritesEscudo; provisoria = _corEscudo;
                break;
            case TipoLenhador.Chefe:
                _maxHp = Mathf.RoundToInt(_maxHp * TiposDeLenhador.ChefeVida);
                CoinReward = Mathf.RoundToInt(CoinReward * TiposDeLenhador.ChefeDiamantes);
                _velocidadeTipo = TiposDeLenhador.ChefeVelocidade;
                transform.localScale = _rootBaseScale * TiposDeLenhador.ChefeTamanho;
                arte = _spritesChefe; provisoria = _corChefe;
                break;
        }

        // Com arte própria usa os quadros dela, sem cor; sem arte, lenhador comum pintado
        bool temArte = arte != null && arte.Length > 0;
        _corTipo = temArte || tipo == TipoLenhador.Comum ? Color.white : provisoria;
        if (temArte)
        {
            _quadros = arte;
            _variantFirstFrame = 0;
            _variantFrameCount = arte.Length;
            _walkAnimTime = UnityEngine.Random.Range(0f, arte.Length);
            _quadroAtual = (int)_walkAnimTime;
            _spriteRenderer.sprite = _quadros[_quadroAtual];
        }
    }

    // Escudo: o machado refletido pelo Pajé quebra o escudo (e causa o dano dele)
    public void TakeReflectedDamage(int damage)
    {
        if (EscudoAtivo)
        {
            EscudoAtivo = false;
            // Sem arte: some o azul provisório. Com arte: fica acinzentado (escudo rachado)
            bool temArte = _spritesEscudo != null && _spritesEscudo.Length > 0;
            _corTipo = temArte ? new Color(0.7f, 0.7f, 0.7f, 1f) : Color.white;
            if (DamagePopupManager.Instance != null)
                DamagePopupManager.Instance.ShowText(LocalizationManager.Get("shield_broken"), transform.position + Vector3.up * 0.4f);
            if (CameraShakeManager.Instance != null)
                CameraShakeManager.Instance.ParryShake();
        }
        TakeDamage(damage);
    }

    // Escudo ativo: flecha não passa
    private void Bloquear()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.parryClip);

        _spriteRenderer.transform.DOComplete();
        _spriteRenderer.transform.DOPunchPosition(new Vector3(0f, 0.08f, 0f), 0.15f, 6, 0.5f);

        // Evita encher a tela de "BLOQUEADO" quando várias flechas batem seguidas
        if (Time.time >= _proximoAvisoBloqueio && DamagePopupManager.Instance != null)
        {
            _proximoAvisoBloqueio = Time.time + 0.6f;
            DamagePopupManager.Instance.ShowText(LocalizationManager.Get("shield_blocked"), transform.position);
        }
    }

    // Flecha de Gelo. velocidade: fração da velocidade que sobra (0,6 = 40% mais lento).
    // Um novo acerto renova o tempo; não acumula lentidão.
    public void ApplySlow(float velocidade, float duracao)
    {
        if (_currentHp <= 0 || EscudoAtivo) return;

        _slowFactor = Mathf.Clamp(velocidade, 0.05f, 1f);
        _slowTimer = Mathf.Max(_slowTimer, duracao);

        _spriteRenderer.DOComplete();
        _spriteRenderer.color = CorCongelado;
    }

    // Flecha de Veneno: tira 'dano' a cada 'intervalo' segundos durante 'duracao'.
    // Um novo acerto renova o tempo; não acumula dano.
    public void ApplyPoison(int dano, float intervalo, float duracao)
    {
        if (_currentHp <= 0 || EscudoAtivo) return;

        bool jaEnvenenado = _poisonTimer > 0f;
        _poisonDamage = Mathf.Max(1, dano);
        _poisonTickInterval = Mathf.Max(0.1f, intervalo);
        _poisonTimer = Mathf.Max(_poisonTimer, duracao);
        if (!jaEnvenenado) _poisonTickTimer = _poisonTickInterval; // 1º tique 1 s depois do acerto

        _spriteRenderer.DOComplete();
        _spriteRenderer.color = CorBase;
    }

    // Flecha de Raio: dano com um "choque" lilás no lugar do piscar vermelho
    public void TakeLightningDamage(int damage)
    {
        if (EscudoAtivo) { Bloquear(); return; }
        TakeDamage(damage);
        if (_currentHp <= 0) return;

        _spriteRenderer.DOComplete();
        _spriteRenderer.DOColor(new Color(0.85f, 0.7f, 1f, 1f), 0.05f).SetLoops(4, LoopType.Yoyo).ChangeStartValue(CorBase);
    }

    public SpriteRenderer SpriteVisual => _spriteRenderer;

    public void TakeDamage(int damage)
    {
        if (_currentHp <= 0) return;
        if (EscudoAtivo) { Bloquear(); return; }

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.enemyHitClip);

        // Para a animação de escala anterior se ele tomar muitos danos rápidos
        _spriteRenderer.transform.DOComplete();

        if (DamagePopupManager.Instance != null)
        {
            DamagePopupManager.Instance.ShowDamage(damage, transform.position, damage >= 2);
        }

        _currentHp -= damage;

        // CORREÇÃO: estava chamando sem null-check aqui (diferente do Spawn()),
        // quebrava com NullReferenceException se _healthDisplay não fosse
        // atribuído no inspector.
        if (_healthDisplay != null)
        {
            _healthDisplay.UpdateHealth(_currentHp);
        }

        // Avisa a barra que tomou dano!
        OnHealthChanged?.Invoke(_currentHp, _maxHp);

        // Juice: pisca vermelho ao tomar dano
        // (volta para a cor base: branco, ou azul se estiver congelado)
        _spriteRenderer.DOComplete();
        _spriteRenderer.DOColor(Color.red, 0.1f).SetLoops(2, LoopType.Yoyo).ChangeStartValue(CorBase);

        if (_currentHp <= 0)
        {
            Die();
        }
    }

    // Efeito de morte reaproveitado: antes criava e destruía um sistema de
    // partículas a cada lenhador derrotado (pesado no celular). Agora cada efeito
    // se desliga sozinho quando termina e volta a ser usado na próxima morte.
    // Separado por prefab, caso algum tipo de lenhador ganhe um efeito próprio.
    private static readonly Dictionary<ParticleSystem, List<ParticleSystem>> _efeitosDeMorte =
        new Dictionary<ParticleSystem, List<ParticleSystem>>();

    private void TocarEfeitoDeMorte()
    {
        if (_deathVFXPrefab == null) return;

        List<ParticleSystem> lista;
        if (!_efeitosDeMorte.TryGetValue(_deathVFXPrefab, out lista))
        {
            lista = new List<ParticleSystem>();
            _efeitosDeMorte[_deathVFXPrefab] = lista;
        }

        ParticleSystem efeito = null;
        for (int i = lista.Count - 1; i >= 0; i--)
        {
            ParticleSystem p = lista[i];
            if (p == null) { lista.RemoveAt(i); continue; } // a cena foi trocada
            if (!p.gameObject.activeSelf) { efeito = p; break; }
        }

        if (efeito == null)
        {
            efeito = Instantiate(_deathVFXPrefab, transform.position, Quaternion.identity);
            ParticleSystem.MainModule main = efeito.main;
            main.stopAction = ParticleSystemStopAction.Disable; // desliga em vez de destruir
            lista.Add(efeito);
            return; // o recém-criado já toca sozinho (Play On Awake)
        }

        efeito.transform.position = transform.position;
        efeito.gameObject.SetActive(true);
        efeito.Clear(true);
        efeito.Play(true);
    }

    private void Die()
    {
        // Tenta matar a animação do Shooter (se ele tiver um)
        if (Shooter != null)
        {
            // Se você puder expor o transform visuals ou matar direto no transform dele:
            // Vamos garantir matando todos os tweens filhos do objeto do inimigo:
            transform.DOKill();
        }

        _spriteRenderer.transform.DOKill();

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(AudioManager.Instance.enemyDeathClip);

        TocarEfeitoDeMorte();

        gameObject.SetActive(false);
        OnDied?.Invoke(this);
    }
}