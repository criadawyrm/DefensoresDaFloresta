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

    [Header("Aparição Contínua")]
    [Tooltip("Segundos entre um lenhador e o próximo na onda 1.")]
    [SerializeField] private float _spawnInterval = 1.6f;
    [Tooltip("Quanto o intervalo diminui a cada onda (segundos).")]
    [SerializeField] private float _spawnIntervalReductionPerWave = 0.04f;
    [Tooltip("Intervalo mínimo entre lenhadores, para a tela não lotar.")]
    [SerializeField] private float _minSpawnInterval = 0.7f;
    [Tooltip("Quanto acima do topo da tela o lenhador nasce (para entrar andando).")]
    [SerializeField] private float _spawnAboveScreen = 1.2f;
    [Tooltip("Enquanto o lenhador ainda não apareceu inteiro na tela, anda X vezes mais rápido (entrada rápida).")]
    [SerializeField] private float _entrySpeedMultiplier = 8f;
    [Tooltip("Quanto abaixo do topo da tela o centro do lenhador precisa estar para contar como 'visível' (mais ou menos metade da altura dele).")]
    [SerializeField] private float _visibleMargin = 1.2f;
    [Tooltip("Distância vertical mínima entre dois lenhadores na mesma trilha.")]
    [SerializeField] private float _minGapSameLane = 1.6f;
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
    [SerializeField] private float _restDuration = 5f;        // Respiro entre as próximas ondas

    [Header("Combat Timers")]
    [SerializeField] private float _allyFireRate = 1.2f;
    [SerializeField] private float _enemyFireRate = 0.8f;

    [Header("Wave Info")]
    [SerializeField] private TMP_Text _waveText2;
    [SerializeField] private TMP_Text _timerText2;

    // Eventos para o HUDManager atualizar a tela
    public event Action<int> OnWaveChanged;
    public event Action<float> OnTimerUpdated;
    // Quantos lenhadores ainda faltam derrotar na onda (na tela + que ainda vão entrar)
    public event Action<int> OnEnemiesRemainingChanged;

    public int EnemiesRemaining => (_totalEnemiesPerWave - _spawnedThisWave) + _activeEnemies.Count;

    private IObjectPool<Enemy> _enemyPool;
    private List<Enemy> _activeEnemies = new List<Enemy>();

    public GameState CurrentState { get; private set; } = GameState.Resting;
    private int _waveCount = 1;
    private int _spawnedThisWave = 0;

    private float _stateTimer; // Respiro: tempo até a onda. Luta: tempo até o último lenhador entrar
    private float _spawnTimer; // Tempo até o próximo lenhador aparecer
    private float _allyTimer;
    private float _enemyTimer;

    private float _spawnY;        // Um pouco acima do topo da tela
    private float _screenTopY;    // Topo visível: lenhador acima disso ainda não arremessa
    private int _lastSpawnLane = -1;
    private static readonly int[] LaneOrder = { 0, 1, 2 };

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

        _waveCount = SaveManager.Instance.dados.MaxWave;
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
            // Aparição contínua: um lenhador por vez, descendo do topo da tela
            if (_spawnedThisWave < _totalEnemiesPerWave)
            {
                _spawnTimer -= Time.deltaTime;
                if (_spawnTimer <= 0f && TrySpawnEnemy())
                {
                    _spawnTimer = CurrentSpawnInterval;
                }
            }
        }
    }

    private float CurrentSpawnInterval =>
        Mathf.Max(_minSpawnInterval, _spawnInterval - (_waveCount - 1) * _spawnIntervalReductionPerWave);

    private void StartSpawningWave()
    {
        CurrentState = GameState.Fighting;
        _spawnTimer = 0f; // o primeiro lenhador já entra
        OnEnemiesRemainingChanged?.Invoke(EnemiesRemaining);
    }

    private void CheckWaveProgress()
    {
        // Se a tela estiver 100% limpa...
        if (_activeEnemies.Count == 0)
        {
            if (_spawnedThisWave < _totalEnemiesPerWave)
            {
                // RECOMPENSA: limpou a tela! O próximo lenhador já entra,
                // para manter o ritmo.
                _spawnTimer = 0f;
            }
            else
            {
                // Já nasceram todos e todos morreram. Fim da onda!
         
                _HUDManager.OndaFinalizada();

                _waveCount++;
                OnWaveChanged?.Invoke(_waveCount);
                StartRestPeriod(_restDuration);
            }
        }
    }

    private void StartRestPeriod(float timeToRest)
    {
        CurrentState = GameState.Resting;
        _stateTimer = timeToRest; // Usa o tempo que foi passado para ele
        _spawnedThisWave = 0;

        // Mostra quantos lenhadores a próxima onda vai ter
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

    // Faz UM lenhador aparecer numa trilha sorteada. Retorna false se todas as
    // trilhas estão ocupadas no topo (aí tenta de novo no próximo frame).
    private bool TrySpawnEnemy()
    {
        int lane = PickFreeLane();
        if (lane < 0) return false;

        Enemy enemy = _enemyPool.Get();
        enemy.transform.position = new Vector2((lane - 1) * _spacingX, _spawnY);

        // Manda a onda atual para o lenhador saber o quão forte deve ficar
        enemy.Spawn(_waveCount);

        // Sem isso o Shooter ficava sempre na onda 1 e a velocidade
        // do machado nunca aumentava
        if (enemy.Shooter != null)
            enemy.Shooter.SetWave(_waveCount);

        _activeEnemies.Add(enemy);
        OnEnemiesRemainingChanged?.Invoke(EnemiesRemaining);
        _spawnedThisWave++;
        _lastSpawnLane = lane;

        LogDebug($"Lenhador na trilha {lane} — {_spawnedThisWave}/{_totalEnemiesPerWave}");
        return true;
    }

    // Sorteia uma trilha livre, evitando repetir a última (fica mais variado)
    // e evitando nascer em cima de outro lenhador que acabou de entrar.
    private int PickFreeLane()
    {
        // Embaralha a ordem das trilhas
        for (int i = LaneOrder.Length - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (LaneOrder[i], LaneOrder[j]) = (LaneOrder[j], LaneOrder[i]);
        }

        int fallback = -1;
        foreach (int lane in LaneOrder)
        {
            if (!IsLaneFree(lane)) continue;
            if (lane != _lastSpawnLane) return lane;
            fallback = lane; // só a última trilha está livre: usa ela mesmo
        }
        return fallback;
    }

    private bool IsLaneFree(int lane)
    {
        float laneX = (lane - 1) * _spacingX;
        foreach (Enemy e in _activeEnemies)
        {
            Vector3 p = e.transform.position;
            if (Mathf.Abs(p.x - laneX) < 0.1f && _spawnY - p.y < _minGapSameLane)
                return false;
        }
        return true;
    }

    private void HandleEnemyDeath(Enemy deadEnemy)
    {
        if (_economyManager != null)
        {
            _economyManager.AddCoins(deadEnemy.CoinReward);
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
            pos.y -= pos.y > visibleY ? step * _entrySpeedMultiplier : step;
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

        // Morreu ou furou a defesa: um lenhador a menos na onda
        OnEnemiesRemainingChanged?.Invoke(EnemiesRemaining);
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
                if (archer == null) continue;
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

    private Enemy PickVisibleEnemy()
    {
        int count = _activeEnemies.Count;
        int start = UnityEngine.Random.Range(0, count);
        for (int k = 0; k < count; k++)
        {
            Enemy e = _activeEnemies[(start + k) % count];
            if (e.transform.position.y < _screenTopY - _visibleMargin) return e;
        }
        return null;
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

    public void ActivateFireArrow()
    {
        // Percorre todos os arqueiros aliados e diz a eles que o próximo tiro será de fogo
        foreach (var archer in _allyArchers)
        {
            if (archer != null)
            {
                archer.SetNextShotAsFire();
            }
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