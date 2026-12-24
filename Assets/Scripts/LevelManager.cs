using DG.Tweening;
using System; // Necessário para os Events (Action)
using System.Collections.Generic;
using System.Diagnostics;
using System.Xml;
using TMPro;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

public enum GameState { Tutorial, Resting, Fighting, GameOver }

public class LevelManager : MonoBehaviour
{
    [Header("Dependencies")]
    [SerializeField] private Enemy _minotaurPrefab;
    [SerializeField] private Tree _tree;
    [SerializeField] private Shooter[] _allyArchers = new Shooter[3];
    [SerializeField] private EconomyManager _economyManager;
    [SerializeField] private HUDManager _HUDManager;

    [Header("Grid & Wave Settings")]
    [Tooltip("Altura onde os lenhadores nascem, se não houver câmera para calcular o topo da tela.")]
    [SerializeField] private float _spawnStartY = 4f;
    [Tooltip("Distância entre as trilhas (as 3 trilhas ficam em -X, 0 e +X).")]
    [SerializeField] private float _spacingX = 2.5f;
    [Tooltip("Quanto os lenhadores das trilhas da ponta andam para dentro, para ficarem no meio da trilha de terra. 0 = alinhados com arqueiros e Pajé.")]
    [SerializeField] private float _enemySideLaneInset = 0.3f;

    [Header("Aparição em Fileiras (1 lenhador por trilha)")]
    [Tooltip("Distância vertical entre uma fileira e a próxima na onda 1. Use pelo menos a altura de um lenhador, para não se sobreporem.")]
    [SerializeField] private float _rowSpacing = 1.8f;
    [Tooltip("Quanto a distância entre fileiras diminui a cada onda.")]
    [SerializeField] private float _rowSpacingReductionPerWave = 0.05f;
    [Tooltip("Distância mínima entre fileiras.")]
    [SerializeField] private float _minRowSpacing = 1.7f;
    [Tooltip("Quanto acima do topo da tela o lenhador nasce (para entrar andando).")]
    [SerializeField] private float _spawnAboveScreen = 1.2f;
    [Tooltip("Enquanto o lenhador ainda não apareceu inteiro na tela, anda X vezes mais rápido (entrada rápida).")]
    [SerializeField] private float _entrySpeedMultiplier = 8f;
    [Tooltip("Quanto abaixo do topo da tela o centro do lenhador precisa estar para contar como 'visível' (mais ou menos metade da altura dele).")]
    [SerializeField] private float _visibleMargin = 1.2f;
    [Tooltip("Linha de defesa: quando um lenhador chega aqui, a árvore toma dano. Calculada no Start a partir da posição do Pajé.")]
    [SerializeField] private float _criticalYThreshold = -2f;

    [Header("Lenhadores andando")]
    [Tooltip("Velocidade de caminhada dos lenhadores (unidades por segundo). O downgrade da loja reduz esse valor.")]
    [SerializeField] private float _enemyWalkSpeed = 0.25f;
    [Tooltip("Distância acima do centro do Pajé em que o lenhador 'encosta' nele.")]
    [SerializeField] private float _defenseLineOffset = 0.5f;

    [Tooltip("Dano na árvore quando um lenhador passa pela defesa e chega lá embaixo. Valor fixo, para o upgrade Vida da Árvore ajudar a resistir.")]
    [SerializeField] private int _enemyReachTreeDamage = 2;

    [Header("Wave Tactics")]
    [SerializeField] private int _totalEnemiesPerWave = 18;
    [SerializeField] private float _initialRestDuration = 3f; // Tempo antes da Onda 1

    [Header("Fluxo Contínuo")]
    [Tooltip("Ligado: cada trilha recebe lenhadores no seu próprio ritmo, desencontrados das outras, formando uma fila contínua. Desligado: fileiras de 3 lado a lado.")]
    [SerializeField] private bool _fluxoContinuo = true;
    [Tooltip("Variação aleatória do intervalo em cada trilha (0,15 = ±15%), para o fluxo não ficar mecânico.")]
    [Range(0f, 0.4f)]
    [SerializeField] private float _variacaoIntervalo = 0.15f;

    [Header("Ondas Contínuas")]
    [Tooltip("Quando uma onda termina de entrar, a próxima começa sem pausa. Este é o alívio: quantas fileiras de intervalo extra antes da primeira fileira da nova onda.")]
    [SerializeField] private float _waveBreatherRows = 0f;
    [Tooltip("Quanto tempo o aviso 'Onda X' fica na tela (segundos).")]
    [SerializeField] private float _waveBannerDuration = 2f;

    [Header("Combat Timers")]
    [SerializeField] private float _allyFireRate = 1.2f;
    [SerializeField] private float _enemyFireRate = 0.8f;

    [Header("Wave Info")]
    [SerializeField] private TMP_Text _waveText2;
    [SerializeField] private TMP_Text _timerText2;

    // Eventos para o HUDManager atualizar a tela
    public event Action<int> OnWaveChanged;
    public event Action<float> OnTimerUpdated;
    // Quantos lenhadores ainda vão entrar antes da próxima onda começar
    public event Action<int> OnEnemiesRemainingChanged;

    public int EnemiesRemaining => _totalEnemiesPerWave - _spawnedThisWave;

    private IObjectPool<Enemy> _enemyPool;
    private List<Enemy> _activeEnemies = new List<Enemy>();

    public GameState CurrentState { get; private set; } = GameState.Resting;
    private int _waveCount = 1;
    private int _spawnedThisWave = 0;

    private float _stateTimer; // Respiro: tempo até a onda. Luta: tempo até o último lenhador entrar
    private float _spawnTimer; // Tempo até a próxima fileira aparecer
    private readonly float[] _laneTimers = new float[LaneCount]; // Fluxo contínuo: tempo até o próximo lenhador de cada trilha

    // Para a tela de game over
    public int WaveReached => _waveCount;
    public int BestWaveBefore { get; private set; }
    private float _allyTimer;
    private float _enemyTimer;

    private float _spawnY;        // Um pouco acima do topo da tela
    private float _screenTopY;    // Topo visível: lenhador acima disso ainda não arremessa
    private const int LaneCount = 3;
    private static readonly List<int> _laneBuffer = new List<int>(LaneCount);

    string _menuSceneName = "MenuScene";

    private void Awake()
    {
        // Rede de segurança: se a árvore não foi arrastada no Inspector, acha
        // sozinha. (Na cena ela estava vazia, e por isso a árvore nunca tomava
        // dano quando um lenhador chegava ao Pajé.)
        if (_tree == null)
            _tree = FindFirstObjectByType<Tree>();

        _enemyPool = new ObjectPool<Enemy>(
            createFunc: () => {
                Enemy enemy = Instantiate(_minotaurPrefab, transform);
                enemy.OnDied += HandleEnemyDeath;
                return enemy;
            },
            actionOnGet: enemy => enemy.gameObject.SetActive(true),
            actionOnRelease: enemy => enemy.gameObject.SetActive(false),
            actionOnDestroy: enemy => Destroy(enemy.gameObject),
            defaultCapacity: 18, // Aumentado para suportar a onda
            maxSize: 30);
    }

    private void Start()
    {
        _HUDManager.JogoIniciado();

        // Recomeça uma onda antes do recorde, para o jogador aquecer antes
        // de chegar de novo onde parou (nunca abaixo da onda 1)
        BestWaveBefore = SaveManager.Instance.dados.MaxWave;
        _waveCount = Mathf.Max(1, BestWaveBefore - 1);
        SaveManager.Instance.dados.ActualWave = _waveCount;
        SaveManager.Instance.SalvarJogo();

        OnWaveChanged?.Invoke(_waveCount);

        CalculateSpawnHeight();

        // A linha de defesa é onde o Pajé está: lenhador que chega nele furou a
        // defesa. (Antes era logo acima da árvore, bem abaixo do Pajé, então os
        // lenhadores passavam pelo Pajé e nada acontecia.)
        if (ShieldController.Instance != null)
            _criticalYThreshold = ShieldController.Instance.transform.position.y + _defenseLineOffset;
        else if (_tree != null)
            _criticalYThreshold = _tree.transform.position.y + 1f;

        // Verifica se o tutorial já foi feito
        if (SaveManager.Instance.dados.TutorialCompleted == 0)
        {
            _waveText2.enabled = false;
            _timerText2.enabled = false;

            CurrentState = GameState.Tutorial;
            // O TutorialManager vai assumir a partir daqui!
            if (TutorialManager.Instance != null)
                TutorialManager.Instance.StartTutorialSequence();
        }
        else
        {
            // Fluxo normal de quem já sabe jogar
            StartRestPeriod(_initialRestDuration);
        }
    }

    // Método que o TutorialManager chama para liberar o jogo
    public void FinishTutorialAndStartGame()
    {
        StartRestPeriod(_initialRestDuration);
    }

    private void Update()
    {
        // Tutorial e GameOver não rodam o timer/combate da onda
        if (CurrentState == GameState.GameOver || CurrentState == GameState.Tutorial) return;

        HandleTimers();

        // Só andam e atiram se o jogo estiver rodando (não no respiro)
        if (CurrentState == GameState.Fighting)
        {
            MoveEnemies();
            if (CurrentState != GameState.Fighting) return; // onda acabou ou game over
            HandleShooting();
        }
    }

    private void SaveHighestWave()
    {
        // Lê o recorde atual (se não existir, o padrão é 1)
        
        int savedMaxWave = SaveManager.Instance.dados.MaxWave;

        // Se o jogador chegou mais longe do que o recorde anterior, atualiza o cofre
        if (_waveCount > savedMaxWave)
        {
            SaveManager.Instance.dados.MaxWave = _waveCount;
            SaveManager.Instance.SalvarJogo();
        }
    }

    private void HandleTimers()
    {
        _stateTimer -= Time.deltaTime;

        // O relógio atualiza na tela o tempo todo, em qualquer estado ativo
        OnTimerUpdated?.Invoke(_stateTimer);

        if (CurrentState == GameState.Resting)
        {
            if (_stateTimer <= 0f)
            {
                _HUDManager.OndaIniciada();

                StartSpawningWave();
            }
        }
        else if (CurrentState == GameState.Fighting)
        {
            // Fileiras: um lenhador em cada trilha, descendo lado a lado.
            // Ondas contínuas: quando a onda termina de entrar, a próxima
            // começa na hora, sem esperar a tela ficar vazia.
            if (_fluxoContinuo)
            {
                // Cada trilha tem o seu relógio. Os relógios começam
                // desencontrados, então sempre tem alguém entrando em alguma
                // trilha: a fila desce sem buracos.
                for (int lane = 0; lane < LaneCount; lane++)
                {
                    _laneTimers[lane] -= Time.deltaTime;
                    if (_laneTimers[lane] > 0f) continue;

                    SpawnEnemyInLane(lane);
                    _laneTimers[lane] += CurrentRowInterval *
                        UnityEngine.Random.Range(1f - _variacaoIntervalo, 1f + _variacaoIntervalo);
                    if (_laneTimers[lane] < 0f) _laneTimers[lane] = 0f;

                    if (_spawnedThisWave >= _totalEnemiesPerWave)
                        AdvanceWave();
                }
            }
            else
            {
                _spawnTimer -= Time.deltaTime;
                if (_spawnTimer <= 0f)
                {
                    SpawnRow();
                    _spawnTimer = CurrentRowInterval;

                    if (_spawnedThisWave >= _totalEnemiesPerWave)
                        AdvanceWave();
                }
            }
        }
    }

    // O intervalo sai da distância entre fileiras dividida pela velocidade de
    // caminhada. Assim o espaçamento na tela fica igual mesmo quando a
    // velocidade muda (ex.: downgrade comprado na loja).
    private float CurrentRowSpacing =>
        Mathf.Max(_minRowSpacing, _rowSpacing - (_waveCount - 1) * _rowSpacingReductionPerWave);

    private float CurrentRowInterval =>
        CurrentRowSpacing / Mathf.Max(0.01f, CurrentEnemyWalkSpeed);

    private void StartSpawningWave()
    {
        CurrentState = GameState.Fighting;
        _spawnTimer = 0f; // a primeira fileira já entra

        // Fluxo contínuo: a primeira trilha (sorteada) entra na hora e as
        // outras em seguida, espaçadas em 1/3 do intervalo
        _laneBuffer.Clear();
        for (int lane = 0; lane < LaneCount; lane++) _laneBuffer.Add(lane);
        for (int k = 0; k < LaneCount; k++)
        {
            int pick = UnityEngine.Random.Range(0, _laneBuffer.Count);
            _laneTimers[_laneBuffer[pick]] = CurrentRowInterval * k / LaneCount;
            _laneBuffer.RemoveAt(pick);
        }
        OnEnemiesRemainingChanged?.Invoke(EnemiesRemaining);
    }

    // Começa a próxima onda sem pausa: sobe a dificuldade, mostra o aviso
    // "Onda X" e dá um pequeno alívio antes da primeira fileira nova.
    private void AdvanceWave()
    {
        _waveCount++;
        _spawnedThisWave = 0;
        _chefeNestaOnda = false;
        _spawnTimer += CurrentRowInterval * _waveBreatherRows;
        for (int lane = 0; lane < LaneCount; lane++)
            _laneTimers[lane] += CurrentRowInterval * _waveBreatherRows;

        OnWaveChanged?.Invoke(_waveCount);
        if (_HUDManager != null) _HUDManager.MostrarAvisoOnda(_waveBannerDuration);
        OnEnemiesRemainingChanged?.Invoke(EnemiesRemaining);
    }

    private void CheckWaveProgress()
    {
        // RECOMPENSA: limpou a tela! A próxima fileira já entra, para manter
        // o ritmo.
        if (CurrentState == GameState.Fighting && _activeEnemies.Count == 0)
        {
            _spawnTimer = 0f;

            // Fluxo contínuo: adianta todos os relógios por igual, para o
            // próximo entrar já sem perder o desencontro entre as trilhas
            float menor = Mathf.Min(_laneTimers);
            for (int lane = 0; lane < LaneCount; lane++)
                _laneTimers[lane] -= menor;
        }
    }

    private void StartRestPeriod(float timeToRest)
    {
        CurrentState = GameState.Resting;
        _stateTimer = timeToRest; // Usa o tempo que foi passado para ele
        _spawnedThisWave = 0;
        _chefeNestaOnda = false;

        // Mostra quantos lenhadores a primeira onda vai ter
        OnEnemiesRemainingChanged?.Invoke(EnemiesRemaining);
    }

    // Calcula onde os lenhadores nascem: logo acima do topo da tela, para
    // entrarem andando. Sem câmera ortográfica, usa _spawnStartY.
    private void CalculateSpawnHeight()
    {
        Camera cam = Camera.main;
        if (cam != null && cam.orthographic)
        {
            _screenTopY = cam.transform.position.y + cam.orthographicSize;
            _spawnY = _screenTopY + _spawnAboveScreen;
        }
        else
        {
            _screenTopY = _spawnStartY;
            _spawnY = _spawnStartY;
        }
    }

    // Faz uma fileira aparecer: um lenhador em cada trilha. Se faltar menos de
    // 3 para fechar a onda, sorteia quais trilhas recebem os últimos.
    private void SpawnRow()
    {
        int toSpawn = Mathf.Min(LaneCount, _totalEnemiesPerWave - _spawnedThisWave);

        _laneBuffer.Clear();
        for (int lane = 0; lane < LaneCount; lane++) _laneBuffer.Add(lane);
        while (_laneBuffer.Count > toSpawn)
            _laneBuffer.RemoveAt(UnityEngine.Random.Range(0, _laneBuffer.Count));

        foreach (int lane in _laneBuffer)
            SpawnEnemyInLane(lane);

        LogDebug($"Fileira com {toSpawn} — {_spawnedThisWave}/{_totalEnemiesPerWave}");
    }

    // Chefe: 1 por onda nas ondas múltiplas de 5, quando metade da onda já entrou
    private bool _chefeNestaOnda;

    private TipoLenhador EscolherTipo()
    {
        if (TiposDeLenhador.OndaDeChefe(_waveCount) && !_chefeNestaOnda && _spawnedThisWave >= _totalEnemiesPerWave / 2)
        {
            _chefeNestaOnda = true;
            return TipoLenhador.Chefe;
        }
        return TiposDeLenhador.Sortear(_waveCount);
    }

    private void SpawnEnemyInLane(int lane)
    {
        Enemy enemy = _enemyPool.Get();
        // Trilhas da ponta: um pouco para dentro (lane 0 → +inset, lane 2 → −inset)
        float x = (lane - 1) * (_spacingX - _enemySideLaneInset);
        enemy.transform.position = new Vector2(x, _spawnY);

        // Manda a onda atual para o lenhador saber o quão forte deve ficar
        enemy.Spawn(_waveCount, EscolherTipo());

        // Sem isso o Shooter ficava sempre na onda 1 e a velocidade
        // do machado nunca aumentava
        if (enemy.Shooter != null)
            enemy.Shooter.SetWave(_waveCount);

        _activeEnemies.Add(enemy);
        _spawnedThisWave++;
        OnEnemiesRemainingChanged?.Invoke(EnemiesRemaining);
    }

    private void HandleEnemyDeath(Enemy deadEnemy)
    {
        if (_economyManager != null)
        {
            // Combo do Pajé aumenta os diamantes (arredonda para cima: o bônus sempre aparece)
            _economyManager.AddCoins(Mathf.CeilToInt(deadEnemy.CoinReward * ComboManager.MultiplicadorDiamantes()));
        }

        // Cancela a animação se ele for abatido enquanto pula
        deadEnemy.transform.DOKill();

        RemoveActiveEnemy(deadEnemy);
        _enemyPool.Release(deadEnemy);

        CheckWaveProgress();
    }

    public void OnMainMenuClicked()
    {
        Time.timeScale = 1f;
        // Carrega o menu normalmente (vai abrir na tela inicial)
        SceneManager.LoadScene(_menuSceneName);
    }

    public void OnUpgradeClicked()
    {
        Time.timeScale = 1f;
        // Avisa que viemos do Game Over querendo a loja
        SaveManager.Instance.dados.OpenUpgradesOnLoad = 1;
        SaveManager.Instance.SalvarJogo();

        SceneManager.LoadScene(_menuSceneName);
    }

    public void OnRestartClicked()
    {
        Time.timeScale = 1f;
        // Recarrega a cena atual (Batalha)
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // Velocidade atual de caminhada, já com o downgrade da loja
    public float CurrentEnemyWalkSpeed
    {
        get
        {
            float speed = _enemyWalkSpeed;
            if (UpgradeManager.Instance != null)
                speed *= UpgradeManager.Instance.GetLumberjackSpeedMultiplier();
            return speed;
        }
    }

    // Lenhadores descem andando sem parar, todo frame
    private void MoveEnemies()
    {
        if (_activeEnemies.Count == 0) return;

        float step = CurrentEnemyWalkSpeed * Time.deltaTime;
        float visibleY = _screenTopY - _visibleMargin;

        for (int i = _activeEnemies.Count - 1; i >= 0; i--)
        {
            // A lista pode encolher dentro do loop (fim de onda)
            if (i >= _activeEnemies.Count) continue;

            Enemy enemy = _activeEnemies[i];
            Vector3 pos = enemy.transform.position;
            // Entrada rápida: enquanto ainda está saindo do topo da tela, desce
            // bem mais rápido, para não demorar a aparecer
            float enemyStep = step * enemy.SpeedMultiplier; // Flecha de Gelo
            float novoY = pos.y - (pos.y > visibleY ? enemyStep * _entrySpeedMultiplier : enemyStep);

            // Sem ultrapassar: o mais rápido (motosserra) encosta em quem está à frente na trilha
            Enemy frente = EnemyAheadInLane(enemy, pos);
            if (frente != null)
            {
                float folga = 1.1f * Mathf.Max(enemy.transform.localScale.y, frente.transform.localScale.y);
                float limite = frente.transform.position.y + folga;
                if (pos.y >= limite) novoY = Mathf.Max(novoY, limite);
                else novoY = pos.y; // já está colado: espera
            }

            pos.y = novoY;
            enemy.transform.position = pos;

            if (pos.y <= _criticalYThreshold)
            {
                EnemyReachedDefenseLine(i);

                // Pode ter acabado a onda ou dado game over (árvore morreu)
                if (CurrentState != GameState.Fighting) return;
            }
        }
    }

    private void EnemyReachedDefenseLine(int index)
    {
        Enemy enemy = _activeEnemies[index];

        // Lenhador furou a defesa: dano forte na árvore (um machado tira 1)
        if (_tree != null) _tree.TakeDamage(_enemyReachTreeDamage);

        // Cancela qualquer animação rodando neste inimigo
        enemy.transform.DOKill();

        RemoveActiveEnemyAt(index);
        _enemyPool.Release(enemy);

        CheckWaveProgress();
    }

    // Remoção O(1): troca pelo último elemento em vez de fazer shift da lista
    // inteira (evita custo O(n) do List<T>.Remove ao escalar o tamanho da onda).
    private void RemoveActiveEnemy(Enemy enemy)
    {
        int index = _activeEnemies.IndexOf(enemy);
        if (index >= 0) RemoveActiveEnemyAt(index);
    }

    private void RemoveActiveEnemyAt(int index)
    {
        int lastIndex = _activeEnemies.Count - 1;
        _activeEnemies[index] = _activeEnemies[lastIndex];
        _activeEnemies.RemoveAt(lastIndex);
    }

    private void HandleShooting()
    {
        // Aliados atiram em sincronia. O intervalo base (_allyFireRate) diminui
        // com o upgrade Velocidade da Flecha.
        float allyFireInterval = _allyFireRate;
        if (UpgradeManager.Instance != null)
            allyFireInterval *= UpgradeManager.Instance.GetArcherFireIntervalMultiplier();

        _allyTimer += Time.deltaTime;
        if (_allyTimer >= allyFireInterval)
        {
            // Cada arqueiro só atira se houver um lenhador visível na trilha
            // dele (a flecha sobe reto). Sem alvo, fica pronto e atira assim
            // que um lenhador aparecer.
            bool anyFired = false;
            foreach (var archer in _allyArchers)
            {
                if (archer == null || !archer.gameObject.activeInHierarchy) continue; // caído (a Iara pode reviver)
                if (!HasVisibleEnemyInLane(archer.transform.position.x)) continue;

                archer.Fire();
                anyFired = true;
            }

            _allyTimer = anyFired ? 0f : allyFireInterval;
        }

        // Inimigos atiram aleatoriamente (gera a pressão)
        _enemyTimer += Time.deltaTime;

        // A cada onda, o tempo entre os tiros cai 0.02s.
        // Mathf.Max garante que o tempo nunca seja menor que 0.25s.
        float currentEnemyFireRate = Mathf.Max(0.25f, _enemyFireRate - ((_waveCount - 1) * 0.025f));

        // Só em memória: antes salvava em disco TODO frame, o que travava no celular.
        // O save acontece na troca de onda (HUDManager.UpdateWave) e no StopGame.
        SaveManager.Instance.dados.EnemyFireRate = currentEnemyFireRate;

        if (_enemyTimer >= currentEnemyFireRate && _activeEnemies.Count > 0)
        {
            _enemyTimer = 0f;

            // Escolhe um lenhador vivo aleatório que já esteja visível na tela
            // (quem ainda está entrando por cima não arremessa)
            Enemy thrower = PickVisibleEnemy();
            if (thrower != null && thrower.Shooter != null)
            {
                thrower.Shooter.Fire();
            }
        }
    }

    // Lenhador logo à frente (abaixo) na mesma trilha, ou null
    private Enemy EnemyAheadInLane(Enemy enemy, Vector3 pos)
    {
        Enemy melhor = null;
        float melhorY = float.MinValue;
        foreach (Enemy e in _activeEnemies)
        {
            if (e == enemy) continue;
            Vector3 p = e.transform.position;
            if (p.y < pos.y && p.y > melhorY && Mathf.Abs(p.x - pos.x) < 0.5f)
            {
                melhor = e;
                melhorY = p.y;
            }
        }
        return melhor;
    }

    private Enemy PickVisibleEnemy()
    {
        int count = _activeEnemies.Count;
        int start = UnityEngine.Random.Range(0, count);
        for (int k = 0; k < count; k++)
        {
            Enemy e = _activeEnemies[(start + k) % count];
            if (e.Arremessa && e.transform.position.y < _screenTopY - _visibleMargin) return e;
        }
        return null;
    }

    // Flecha de Raio: lenhadores na tela, na mesma trilha de laneX (de baixo para cima).
    // Quem ainda está entrando, acima da tela, fica de fora.
    public void GetVisibleEnemiesInLane(float laneX, List<Enemy> result)
    {
        result.Clear();
        float halfLane = _spacingX * 0.5f;
        float topLimit = _screenTopY - 0.2f;
        foreach (Enemy e in _activeEnemies)
        {
            if (e == null || !e.gameObject.activeInHierarchy) continue;
            Vector3 p = e.transform.position;
            if (p.y < topLimit && Mathf.Abs(p.x - laneX) < halfLane) result.Add(e);
        }
        result.Sort((a, b) => a.transform.position.y.CompareTo(b.transform.position.y));
    }

    private bool HasVisibleEnemyInLane(float laneX)
    {
        float visibleY = _screenTopY - _visibleMargin;
        float halfLane = _spacingX * 0.5f;
        foreach (Enemy e in _activeEnemies)
        {
            Vector3 p = e.transform.position;
            if (p.y < visibleY && Mathf.Abs(p.x - laneX) < halfLane) return true;
        }
        return false;
    }

    // Heróis: todos os lenhadores que já estão na tela
    public void GetVisibleEnemies(List<Enemy> result)
    {
        result.Clear();
        float topLimit = _screenTopY - 0.2f;
        foreach (Enemy e in _activeEnemies)
        {
            if (e == null || !e.gameObject.activeInHierarchy) continue;
            if (e.transform.position.y < topLimit) result.Add(e);
        }
    }

    public Shooter[] Arqueiros => _allyArchers;
    public Tree Arvore => _tree;
    public float ScreenTopY => _screenTopY;
    public float LinhaDeDefesaY => _criticalYThreshold;

    // Liga (ou desliga, com Normal) a Flecha de Poder nos 3 arqueiros
    public void SetArcherPower(TipoFlecha poder)
    {
        foreach (var archer in _allyArchers)
        {
            if (archer != null)
                archer.SetPower(poder);
        }
    }

    public void StopGame()
    {
        // A morte da árvore chama StopGame duas vezes (OnTreeDestroyed aqui e
        // OnDied → HUDManager.TriggerGameOver). Sem esta trava, os diamantes
        // da partida eram somados duas vezes no cofre.
        if (CurrentState == GameState.GameOver) return;

        SaveManager.Instance.dados.OpenUpgradesOnLoad = 0;
        SaveManager.Instance.SalvarJogo();

        CurrentState = GameState.GameOver;

        // Salva o dinheiro ganho na fase
        if (_economyManager != null)
        {
            _economyManager.SaveCoinsToBank();
        }

        // Salva a progressão do jogador no ranking
        SaveHighestWave();
    }

    private void OnDestroy()
    {
        foreach (var enemy in _activeEnemies)
        {
            if (enemy != null) enemy.OnDied -= HandleEnemyDeath;
        }

        DOTween.KillAll();
    }

    private void OnEnable()
    {
        if (_tree != null)
        {
            // Inscreve o LevelManager para escutar a morte da árvore
            _tree.OnTreeDestroyed += StopGame;
        }
    }

    private void OnDisable()
    {
        if (_tree != null)
        {
            // Sempre que nos inscrevemos em um evento, temos que desinscrever depois
            _tree.OnTreeDestroyed -= StopGame;
        }
    }

    // Wrapper condicional: o método inteiro (incluindo a avaliação da string
    // interpolada do chamador) é removido do build em release, já que
    // [Conditional("UNITY_EDITOR")] faz o compilador eliminar as CHAMADAS
    // a este método fora do Editor — zero alocação de string em produção.
    [Conditional("UNITY_EDITOR")]
    private static void LogDebug(string message)
    {
        Debug.Log(message);
    }
}