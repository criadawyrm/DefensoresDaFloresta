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
    [SerializeField] private float _spawnStartY = 4f;
    [SerializeField] private float _spacingX = 2.5f;
    [SerializeField] private float _spacingY = 1.2f;
    [SerializeField] private float _moveDownDistance = 2.4f;
    [SerializeField] private float _criticalYThreshold = -2f;

    [Tooltip("Dano na árvore quando um lenhador passa pela defesa e chega lá embaixo. Valor fixo, para o upgrade Vida da Árvore ajudar a resistir.")]
    [SerializeField] private int _enemyReachTreeDamage = 2;

    [Header("Wave Tactics")]
    [SerializeField] private int _totalEnemiesPerWave = 18;
    [SerializeField] private float _initialRestDuration = 3f; // Tempo antes da Onda 1
    [SerializeField] private float _restDuration = 5f;        // Respiro entre as próximas ondas
    [SerializeField] private float _batchTimeLimit = 15f;

    [Header("Combat Timers")]
    [SerializeField] private float _allyFireRate = 1.2f;
    [SerializeField] private float _enemyFireRate = 0.8f;

    [Header("Wave Info")]
    [SerializeField] private TMP_Text _waveText2;
    [SerializeField] private TMP_Text _timerText2;

    // Eventos para o HUDManager atualizar a tela
    public event Action<int> OnWaveChanged;
    public event Action<float> OnTimerUpdated;

    private IObjectPool<Enemy> _enemyPool;
    private List<Enemy> _activeEnemies = new List<Enemy>();

    public GameState CurrentState { get; private set; } = GameState.Resting;
    private int _waveCount = 1;
    private int _spawnedThisWave = 0;

    private float _stateTimer; // Usado para o Respiro e para o limite do Lote
    private float _allyTimer;
    private float _enemyTimer;

    string _menuSceneName = "MenuScene";

    private void Awake()
    {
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

        if (_tree != null)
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

        // Só atiram se o jogo estiver rodando (não no respiro)
        if (CurrentState == GameState.Fighting)
        {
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
            if (_stateTimer <= 0f)
            {
                MoveEnemiesDown();
                if (CurrentState != GameState.Fighting) return;

                if (_spawnedThisWave < _totalEnemiesPerWave)
                {
                    LogDebug($"Spawn próximo lote — spawnados: {_spawnedThisWave}/{_totalEnemiesPerWave}");
                    SpawnNextBatch();
                }
                _stateTimer = _batchTimeLimit;
            }
        }
    }

    private void StartSpawningWave()
    {
        CurrentState = GameState.Fighting;
        SpawnNextBatch();
    }

    private void CheckWaveProgress()
    {
        // Se a tela estiver 100% limpa...
        if (_activeEnemies.Count == 0)
        {
            if (_spawnedThisWave < _totalEnemiesPerWave)
            {
                // RECOMPENSA: matou todos antes do tempo acabar!
                // Manda o próximo lote imediatamente para manter o ritmo frenético.
                SpawnNextBatch();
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
    }

    private void SpawnNextBatch()
    {
        _stateTimer = _batchTimeLimit; // Reinicia o tempo que o jogador tem para matar esse lote

        // Spawna 2 fileiras de 3 (6 inimigos)
        for (int row = 0; row < 2; row++)
        {
            for (int col = 0; col < 3; col++)
            {
                // Se já spawnou os _totalEnemiesPerWave, para de spawnar
                if (_spawnedThisWave >= _totalEnemiesPerWave) return;

                Enemy enemy = _enemyPool.Get();

                float posX = (col - 1) * _spacingX;
                float posY = _spawnStartY - (row * _spacingY);

                enemy.transform.position = new Vector2(posX, posY);

                // Manda a onda atual para o lenhador saber o quão forte deve ficar
                enemy.Spawn(_waveCount);

                // Sem isso o Shooter ficava sempre na onda 1 e a velocidade
                // do machado nunca aumentava
                if (enemy.Shooter != null)
                    enemy.Shooter.SetWave(_waveCount);

                _activeEnemies.Add(enemy);
                _spawnedThisWave++;
            }
        }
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

    private void MoveEnemiesDown()
    {
        if (_activeEnemies.Count == 0) return;

        // Downgrade "Velocidade do Lenhador" comprado na loja: encurta o passo.
        // (Quando os lenhadores passarem a andar continuamente, o mesmo
        // multiplicador vai reduzir a velocidade de caminhada.)
        float moveDistance = _moveDownDistance;
        if (UpgradeManager.Instance != null)
            moveDistance *= UpgradeManager.Instance.GetLumberjackSpeedMultiplier();

        for (int i = _activeEnemies.Count - 1; i >= 0; i--)
        {
            Enemy enemy = _activeEnemies[i];
            float newY = enemy.transform.position.y - moveDistance;

            if (newY <= _criticalYThreshold)
            {
                // Lenhador furou a defesa: dano forte na árvore (um machado tira 1)
                if (_tree != null) _tree.TakeDamage(_enemyReachTreeDamage);

                // Cancela qualquer animação rodando neste inimigo
                enemy.transform.DOKill();

                RemoveActiveEnemyAt(i);
                _enemyPool.Release(enemy);

                // ATENÇÃO: isso pode mudar CurrentState (fim de onda) — ver
                // comentário em HandleTimers() sobre o motivo do guard-clause lá.
                CheckWaveProgress();
            }
            else
            {
                // Só inicia o Tween se ele não for removido no bloco acima
                enemy.transform.DOMoveY(newY, 0.5f)
                     .SetEase(Ease.OutBounce)
                     .SetLink(enemy.gameObject);
            }
        }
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
            _allyTimer = 0f;
            foreach (var archer in _allyArchers)
            {
                if (archer != null) archer.Fire();
            }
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

            // Escolhe um lenhador vivo aleatório
            int randomIndex = UnityEngine.Random.Range(0, _activeEnemies.Count);

            Shooter shooter = _activeEnemies[randomIndex].Shooter;
            if (shooter != null)
            {
                shooter.Fire();
            }
        }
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