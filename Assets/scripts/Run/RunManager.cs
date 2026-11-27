using System;
using System.Collections.Generic;
using System.Globalization;
using Roguelike.Events;
using Roguelike.Levels;
using Roguelike.Run;
using Roguelike.Upgrades;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Adaptador DDOL do <see cref="RunFlow"/> (tarefa 3.1; substitui o SceneController). Ouve os fatos do bus, chama os
/// comandos do RunFlow, carrega as cenas (SceneLoader), instancia o jogador de cada fase e emite os eventos da run
/// na ordem do ARQUITETURA.md §7. É o dono do RunState/PlayerStats (ADR-02): emite PlayerStatsChanged depois de
/// RunStarted, de UpgradeSelected e de cada PlayerSpawned (ADR-16).
/// Comando do RunFlow que retorna false (evento fora de fase) só é logado; exceção de comando é bug e não é
/// capturada (ADR-15).
/// </summary>
public class RunManager : MonoBehaviour
{
    /// <summary>Instância ativa (a primeira criada). Leitura para ferramentas; as views não usam.</summary>
    public static RunManager Instance { get; private set; }

    [Header("Dados")]
    [SerializeField] private RunConfig runConfig;
    [Tooltip("Prefab do jogador (Cyborg.prefab). Cada fase instancia o seu; não é DDOL.")]
    [SerializeField] private GameObject playerPrefab;

    [Header("Dependências")]
    [SerializeField] private SceneLoader sceneLoader;

    [Header("Cenas")]
    [SerializeField] private string menuSceneName = "MainMenu";
    [SerializeField] private string spawnPointTag = "SpawnPoint";

    [Header("Fluxo")]
    [Tooltip("Pausa o jogo (timeScale = 0) ao concluir a fase, enquanto o resultado e as ofertas estão na tela.")]
    [SerializeField] private bool pauseOnLevelResult = true;

    [Header("Morte")]
    [Tooltip("Escala de tempo da câmera lenta depois da morte (1 = sem câmera lenta).")]
    [Range(0.05f, 1f)] [SerializeField] private float deathSlowScale = 0.3f;
    [Tooltip("Duração da câmera lenta (s, tempo real). Use o mesmo valor do 'Defeat Show Delay' da RunEndView: o tempo volta ao normal quando a tela de fim aparece.")]
    [Min(0f)] [SerializeField] private float deathSlowSeconds = 1.2f;
    [Tooltip("Tempo (s, tempo real) para o jogo desacelerar até a escala da câmera lenta.")]
    [Min(0f)] [SerializeField] private float deathSlowEaseSeconds = 0.15f;

    [Header("Debug")]
    [Tooltip("Liga EventBusRegistry.LogRaises: loga todo Raise do bus.")]
    [SerializeField] private bool logEventBus; // [DEBUG]

    private RunFlow flow;

    // Tempo oficial da fase: último LevelTimeChanged.ElapsedSeconds (ADR-13).
    private float lastElapsedSeconds;

    // O próximo carregamento do menu foi pedido por este RunManager (não é abandono da run).
    private bool menuLoadRequested;

    // [DEBUG] Cópia do RunConfig criada pelo ModMenu para começar a run numa fase do meio (null fora disso).
    private RunConfig debugConfig;

    // Câmera lenta da morte em andamento (null fora dela) e a última escala que ela aplicou.
    private Coroutine deathSlowMotion;
    private float deathSlowApplied;

    /// <summary>Fase atual da run. Leitura para ferramentas e para o smoke test da 4.2; as views não usam.</summary>
    public RunPhase Phase => flow != null ? flow.Phase : RunPhase.Menu;

    /// <summary>Estado da run ativa; null em Menu. Leitura para ferramentas; as views não usam.</summary>
    public RunState State => flow?.State;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            // SetActive(false) dispara o OnDisable das views filhas agora, antes de ficarem inscritas por um frame.
            gameObject.SetActive(false);
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        flow = new RunFlow(new UpgradeOfferGenerator());

        if (logEventBus) // [DEBUG]
        {
            EventBusRegistry.LogRaises = true; // [DEBUG]
        }

        if (runConfig == null || playerPrefab == null || sceneLoader == null)
        {
            Debug.LogError("[RunManager] - RunConfig, prefab do jogador ou SceneLoader não atribuído; RunManager desligado");
            enabled = false;
        }
    }

    private void OnEnable()
    {
        EventBus<NewRunRequested>.Subscribe(HandleNewRunRequested);
        EventBus<LevelTimeChanged>.Subscribe(HandleLevelTimeChanged);
        EventBus<LevelGoalReached>.Subscribe(HandleLevelGoalReached);
        EventBus<LevelTimeExpired>.Subscribe(HandleLevelTimeExpired);
        EventBus<PlayerDied>.Subscribe(HandlePlayerDied);
        EventBus<LevelResultDismissed>.Subscribe(HandleLevelResultDismissed);
        EventBus<UpgradeSelected>.Subscribe(HandleUpgradeSelected);
        EventBus<RunEndDismissed>.Subscribe(HandleRunEndDismissed);
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        EventBus<NewRunRequested>.Unsubscribe(HandleNewRunRequested);
        EventBus<LevelTimeChanged>.Unsubscribe(HandleLevelTimeChanged);
        EventBus<LevelGoalReached>.Unsubscribe(HandleLevelGoalReached);
        EventBus<LevelTimeExpired>.Unsubscribe(HandleLevelTimeExpired);
        EventBus<PlayerDied>.Unsubscribe(HandlePlayerDied);
        EventBus<LevelResultDismissed>.Unsubscribe(HandleLevelResultDismissed);
        EventBus<UpgradeSelected>.Unsubscribe(HandleUpgradeSelected);
        EventBus<RunEndDismissed>.Unsubscribe(HandleRunEndDismissed);
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance != this) return;

        Instance = null;
        Time.timeScale = 1f;
        ReleaseDebugConfig();
    }

    // ───────────────────────────── Início da run e das fases ─────────────────────────────

    private void HandleNewRunRequested(NewRunRequested evt)
    {
        if (!StartRun(runConfig))
        {
            LogIgnored(nameof(NewRunRequested));
        }
    }

    private bool StartRun(RunConfig config)
    {
        int seed = config.UseFixedSeed ? config.FixedSeed : Environment.TickCount; // ADR-21

        if (!flow.StartRun(config, seed)) return false;

        StopDeathSlowMotion();

        RunState state = flow.State;
        Debug.Log($"[RunManager] - Run iniciada (seed {seed}, {state.LevelCount} fases)");

        EventBus<RunStarted>.Raise(new RunStarted(seed, config));
        EventBus<PlayerStatsChanged>.Raise(new PlayerStatsChanged(state.Stats.CreateSnapshot()));
        LoadCurrentLevel();
        return true;
    }

    // ───────────────────────────── Comandos de debug (ModMenu) ─────────────────────────────

    /// <summary>[DEBUG] Fases da run configurada, na ordem (o ModMenu mapeia cena → índice).</summary>
    public IReadOnlyList<LevelDefinition> ConfiguredLevels => runConfig != null ? runConfig.Levels : Array.Empty<LevelDefinition>();

    /// <summary>
    /// [DEBUG] Descarta a run atual (se houver) e começa uma run de teste direto na fase <paramref name="levelIndex"/>
    /// do RunConfig, com o kit base. Retorna false se o índice for inválido ou já houver uma cena carregando.
    /// </summary>
    public bool DebugStartRunAtLevel(int levelIndex)
    {
        if (!enabled || levelIndex < 0 || levelIndex >= runConfig.Levels.Count || sceneLoader.IsLoading) return false;

        DebugAbandonRun();
        ReleaseDebugConfig();
        RunConfig config = runConfig;
        if (levelIndex > 0)
        {
            debugConfig = runConfig.CreateDebugCopyStartingAt(levelIndex);
            config = debugConfig;
        }

        Debug.Log($"[RunManager] - [DEBUG] Run de teste a partir da fase {levelIndex + 1}");
        return StartRun(config);
    }

    /// <summary>[DEBUG] Descarta a run atual (views escondem, timer para). Sem run ativa, não faz nada.</summary>
    public void DebugAbandonRun()
    {
        if (flow.Phase == RunPhase.Menu) return;

        Debug.Log($"[RunManager] - [DEBUG] Run descartada pelo ModMenu (fase {flow.Phase})");
        AbandonRun();
    }

    private void ReleaseDebugConfig()
    {
        if (debugConfig == null) return;
        Destroy(debugConfig);
        debugConfig = null;
    }

    private void LoadCurrentLevel()
    {
        // O timeScale só volta a 1 quando a cena nova existe (OnLevelSceneLoaded): se voltasse aqui, a fase antiga
        // despausaria durante o carregamento assíncrono e um inimigo poderia matar o jogador parado na meta.
        lastElapsedSeconds = 0f;

        RunState state = flow.State;
        LevelDefinition level = state.CurrentLevel;
        Debug.Log($"[RunManager] - Carregando a fase {state.CurrentLevelIndex + 1}/{state.LevelCount} ('{level.SceneName}')");

        if (!sceneLoader.Load(level.SceneName, OnLevelSceneLoaded))
        {
            // Sem a cena da fase a run não tem como seguir: descarta e volta ao menu (senão fica presa em LoadingLevel).
            Debug.LogError($"[RunManager] - Não foi possível carregar a cena '{level.SceneName}'; run descartada, voltando ao menu");
            AbandonRun();
            LoadMenu();
        }
    }

    private void OnLevelSceneLoaded()
    {
        Time.timeScale = 1f;

        if (flow.Phase != RunPhase.LoadingLevel)
        {
            Debug.Log($"[RunManager] - Cena de fase carregada fora de LoadingLevel (fase {flow.Phase}); ignorada");
            return;
        }

        RunState state = flow.State;

        Vector3 position = Vector3.zero;
        Quaternion rotation = Quaternion.identity;
        GameObject spawnPoint = GameObject.FindWithTag(spawnPointTag);
        if (spawnPoint != null)
        {
            position = spawnPoint.transform.position;
            rotation = spawnPoint.transform.rotation;
        }
        else
        {
            Debug.LogWarning($"[RunManager] - Nenhum objeto com a tag '{spawnPointTag}' na cena '{SceneManager.GetActiveScene().name}'; jogador na origem");
        }

        // O jogador não é DDOL: cada fase instancia o seu e a cena antiga destrói o anterior.
        GameObject player = Instantiate(playerPrefab, position, rotation);
        EventBus<PlayerSpawned>.Raise(new PlayerSpawned(player));
        EventBus<PlayerStatsChanged>.Raise(new PlayerStatsChanged(state.Stats.CreateSnapshot())); // ADR-16

        if (!flow.StartLevel())
        {
            LogIgnored("StartLevel");
            return;
        }

        LevelDefinition level = state.CurrentLevel;
        float effectiveTimeLimit = state.EffectiveTimeLimit;
        Debug.Log($"[RunManager] - Fase {state.CurrentLevelIndex + 1} iniciada ('{level.DisplayName}', limite {FormatSeconds(effectiveTimeLimit)}s)");

        EventBus<LevelStarted>.Raise(new LevelStarted(state.CurrentLevelIndex, level, effectiveTimeLimit));
    }

    // ───────────────────────────── Durante a fase ─────────────────────────────

    private void HandleLevelTimeChanged(LevelTimeChanged evt)
    {
        lastElapsedSeconds = evt.ElapsedSeconds; // ADR-13
    }

    private void HandleLevelGoalReached(LevelGoalReached evt)
    {
        if (!flow.CompleteLevel(lastElapsedSeconds))
        {
            LogIgnored(nameof(LevelGoalReached));
            return;
        }

        if (pauseOnLevelResult)
        {
            Time.timeScale = 0f;
        }

        LevelResult result = flow.LastLevelResult;
        Debug.Log($"[RunManager] - Fase {result.LevelIndex + 1} concluída em {FormatSeconds(result.ElapsedSeconds)}s (nota {result.Grade})");

        EventBus<LevelCompleted>.Raise(new LevelCompleted(result));
    }

    private void HandleLevelTimeExpired(LevelTimeExpired evt)
    {
        if (!flow.FailByTimeout())
        {
            LogIgnored(nameof(LevelTimeExpired));
            return;
        }

        // Derrota não pausa: a animação de morte continua e a RunEndView aparece com atraso em tempo real.
        Debug.Log($"[RunManager] - Tempo esgotado na fase {flow.State.CurrentLevelIndex + 1}; fim da run");
        EventBus<RunEnded>.Raise(new RunEnded(flow.Summary));
    }

    private void HandlePlayerDied(PlayerDied evt)
    {
        if (!flow.FailByDeath(evt.Cause))
        {
            LogIgnored(nameof(PlayerDied));
            return;
        }

        Debug.Log($"[RunManager] - Jogador morreu ({evt.Cause}) na fase {flow.State.CurrentLevelIndex + 1}; fim da run");
        StartDeathSlowMotion();
        EventBus<RunEnded>.Raise(new RunEnded(flow.Summary));
    }

    // ───────────────────────────── Câmera lenta da morte ─────────────────────────────

    // Até a RunEndView aparecer (atraso em tempo real), o jogo desacelera em vez de parar de uma vez.
    private void StartDeathSlowMotion()
    {
        StopDeathSlowMotion();
        if (deathSlowScale >= 1f || deathSlowSeconds <= 0f) return;
        deathSlowMotion = StartCoroutine(DeathSlowMotion());
    }

    private System.Collections.IEnumerator DeathSlowMotion()
    {
        float elapsed = 0f;
        deathSlowApplied = Time.timeScale;
        while (elapsed < deathSlowSeconds)
        {
            // Alguém mudou o timeScale no meio (pausa, troca de fase): a câmera lenta desiste sem brigar.
            if (!Mathf.Approximately(Time.timeScale, deathSlowApplied))
            {
                deathSlowMotion = null;
                yield break;
            }

            float k = deathSlowEaseSeconds > 0f ? Mathf.Clamp01(elapsed / deathSlowEaseSeconds) : 1f;
            deathSlowApplied = Mathf.Lerp(1f, deathSlowScale, 1f - (1f - k) * (1f - k));
            Time.timeScale = deathSlowApplied;

            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }

        if (Mathf.Approximately(Time.timeScale, deathSlowApplied)) Time.timeScale = 1f;
        deathSlowMotion = null;
    }

    // Para a câmera lenta e devolve o tempo normal (só se o timeScale ainda for o dela).
    private void StopDeathSlowMotion()
    {
        if (deathSlowMotion == null) return;

        StopCoroutine(deathSlowMotion);
        deathSlowMotion = null;
        if (Mathf.Approximately(Time.timeScale, deathSlowApplied)) Time.timeScale = 1f;
    }

    // ───────────────────────────── Decisões do jogador ─────────────────────────────

    private void HandleLevelResultDismissed(LevelResultDismissed evt)
    {
        if (!flow.ContinueFromResult())
        {
            LogIgnored(nameof(LevelResultDismissed));
            return;
        }

        switch (flow.Phase)
        {
            case RunPhase.Victory:
                // O jogo continua pausado até o RunEndDismissed.
                Debug.Log($"[RunManager] - Vitória! Run concluída em {FormatSeconds(flow.Summary.TotalTimeSeconds)}s");
                EventBus<RunEnded>.Raise(new RunEnded(flow.Summary));
                break;

            case RunPhase.UpgradeSelection:
                EventBus<UpgradeOffersGenerated>.Raise(
                    new UpgradeOffersGenerated(flow.LastLevelResult.LevelIndex, flow.CurrentOffers));
                break;

            case RunPhase.LoadingLevel:
                Debug.Log("[RunManager] - Nenhuma oferta elegível; seguindo direto para a próxima fase");
                LoadCurrentLevel();
                break;

            default:
                Debug.LogError($"[RunManager] - Fase inesperada depois de ContinueFromResult: {flow.Phase}");
                break;
        }
    }

    private void HandleUpgradeSelected(UpgradeSelected evt)
    {
        if (!flow.SelectUpgrade(evt.Upgrade))
        {
            LogIgnored(nameof(UpgradeSelected));
            return;
        }

        Debug.Log($"[RunManager] - Upgrade '{evt.Upgrade.Id}' adquirido");
        EventBus<PlayerStatsChanged>.Raise(new PlayerStatsChanged(flow.State.Stats.CreateSnapshot()));
        LoadCurrentLevel();
    }

    private void HandleRunEndDismissed(RunEndDismissed evt)
    {
        if (!flow.ReturnToMenu())
        {
            LogIgnored(nameof(RunEndDismissed));
            return;
        }

        Debug.Log("[RunManager] - Voltando ao menu");
        LoadMenu();
    }

    private void LoadMenu()
    {
        // Como nas fases, o timeScale só volta a 1 com o menu carregado (a vitória fica pausada até lá).
        StopDeathSlowMotion();
        menuLoadRequested = true;
        if (!sceneLoader.Load(menuSceneName, OnMenuSceneLoaded))
        {
            menuLoadRequested = false;
            Time.timeScale = 1f;
            Debug.LogError($"[RunManager] - Não foi possível carregar o menu '{menuSceneName}'");
        }
    }

    private void OnMenuSceneLoaded()
    {
        Time.timeScale = 1f;
    }

    // ───────────────────────────── Abandono ─────────────────────────────

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != menuSceneName) return;

        if (menuLoadRequested)
        {
            menuLoadRequested = false;
            return;
        }

        if (flow.Phase == RunPhase.Menu) return;

        // Menu carregado por fora do fluxo (ex.: botão legado até a 4.1): a run é descartada e as views avisadas.
        Debug.LogWarning($"[RunManager] - Menu carregado fora do fluxo da run (fase {flow.Phase}); run descartada");
        AbandonRun();
    }

    /// <summary>Descarta a run atual (RunFlow volta a Menu) e emite RunAbandoned para as views se esconderem.</summary>
    private void AbandonRun()
    {
        StopDeathSlowMotion();
        flow = new RunFlow(new UpgradeOfferGenerator());
        lastElapsedSeconds = 0f;
        Time.timeScale = 1f;
        EventBus<RunAbandoned>.Raise(new RunAbandoned());
    }

    // ───────────────────────────── Utilitários ─────────────────────────────

    private void LogIgnored(string command)
    {
        Debug.Log($"[RunManager] - {command} ignorado na fase {flow.Phase}");
    }

    private static string FormatSeconds(float seconds) => seconds.ToString("0.0", CultureInfo.InvariantCulture);
}
