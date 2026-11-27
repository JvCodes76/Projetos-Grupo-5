using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Roguelike.Events;
using Roguelike.Levels;
using Roguelike.Upgrades;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// [DEBUG] Mod menu de teste: F2 abre/fecha. Três seções:
/// - Habilidades: liga por cima do que o jogador tem (DevCheats) pulo duplo, dash e cada AbilityFlags.
/// - Timer: congela/descongela o tempo da fase (o LevelTimer não avança nem expira).
/// - Cenas: todas as cenas do Build Settings. Fase do RunConfig ⇒ run de teste começando nela (RunManager), para o
///   jogador, o timer e a HUD funcionarem; outra cena ⇒ descarta a run e carrega direto.
/// Criado sozinho (DDOL) no Editor e em Development Build; não existe na build final. Enquanto aberto, o mapa de
/// ações do jogador fica desligado (clicar no menu não atira o gancho).
/// </summary>
public sealed class ModMenu : MonoBehaviour
{
    private const float Width = 360f;

    private static readonly Ability[] Abilities =
    {
        new Ability(AbilityFlags.WallJump, "Salto de Parede"),
        new Ability(AbilityFlags.GrapplingHook, "Gancho"),
        new Ability(AbilityFlags.WebSwing, "Lançador de Teia"),
        new Ability(AbilityFlags.Glide, "Asa-Delta"),
        new Ability(AbilityFlags.GravityFlip, "Inversor de Gravidade"),
        new Ability(AbilityFlags.DashRefillOnWallJump, "Recarga na Parede"),
        new Ability(AbilityFlags.AirJumpRefillOnGrapple, "Âncora"),
    };

    private static ModMenu instance;

    private readonly List<string> sceneNames = new List<string>();
    private bool visible;
    private bool disabledPlayerInput;
    private Vector2 scroll;
    private float elapsedSeconds;
    private float timeLimit;
    private GUIStyle titleStyle;
    private GUIStyle onStyle;
    private GUIStyle offStyle;
    private GUIStyle rowStyle;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        if (!Debug.isDebugBuild || instance != null) return;

        var go = new GameObject("[ModMenu]");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<ModMenu>();
    }

    private void Awake()
    {
        int count = SceneManager.sceneCountInBuildSettings;
        for (int i = 0; i < count; i++)
        {
            sceneNames.Add(Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i)));
        }

        Debug.Log("[ModMenu] - Pronto (F2 abre o menu)");
    }

    private void OnEnable()
    {
        EventBus<LevelTimeChanged>.Subscribe(HandleLevelTimeChanged);
        EventBus<RunAbandoned>.Subscribe(HandleRunAbandoned);
    }

    private void OnDisable()
    {
        EventBus<LevelTimeChanged>.Unsubscribe(HandleLevelTimeChanged);
        EventBus<RunAbandoned>.Unsubscribe(HandleRunAbandoned);
        RestorePlayerInput();
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null && kb.f2Key.wasPressedThisFrame)
        {
            visible = !visible;
            if (!visible) RestorePlayerInput();
        }

        // Todo frame: um jogador novo (troca de cena) religa o mapa no OnEnable dele.
        if (visible && GameInput.Player.enabled)
        {
            GameInput.Disable();
            disabledPlayerInput = true;
        }
    }

    private void RestorePlayerInput()
    {
        if (!disabledPlayerInput) return;
        disabledPlayerInput = false;
        GameInput.Enable();
    }

    private void HandleLevelTimeChanged(LevelTimeChanged evt)
    {
        elapsedSeconds = evt.ElapsedSeconds;
        timeLimit = evt.EffectiveTimeLimit;
    }

    private void HandleRunAbandoned(RunAbandoned evt)
    {
        elapsedSeconds = 0f;
        timeLimit = 0f;
    }

    // ───────────────────────────── UI ─────────────────────────────

    private void OnGUI()
    {
        if (!visible) return;

        EnsureStyles();
        float height = Mathf.Min(Screen.height - 20f, 640f);
        GUILayout.BeginArea(new Rect(Screen.width - Width - 10f, 10f, Width, height), GUI.skin.box);
        GUILayout.Label("MOD MENU  (F2 fecha)", titleStyle);
        scroll = GUILayout.BeginScrollView(scroll);

        DrawInvincibility();
        GUILayout.Space(8f);
        DrawAbilities();
        GUILayout.Space(8f);
        DrawTimer();
        GUILayout.Space(8f);
        DrawScenes();

        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    private void DrawInvincibility()
    {
        if (Row("Invencibilidade", DevCheats.Invincible, "inimigos, tiros e perigos não matam"))
        {
            DevCheats.Invincible = !DevCheats.Invincible;
            Debug.Log($"[ModMenu] - Invencibilidade {(DevCheats.Invincible ? "ligada" : "desligada")}");
        }
    }

    private void DrawAbilities()
    {
        GUILayout.Label("Habilidades", titleStyle);

        PlayerController player = FindFirstObjectByType<PlayerController>();
        AbilityFlags owned = player != null && player.Motor != null ? player.Motor.Stats.Flags : AbilityFlags.None;
        if (player == null) GUILayout.Label("(sem jogador na cena: vale quando ele aparecer)");

        int airJumps = player != null && player.Motor != null ? player.Motor.Stats.MaxAirJumps : 0;
        int dashes = player != null && player.Motor != null ? player.Motor.Stats.MaxDashes : 0;

        if (Row("Pulo Duplo", DevCheats.MinAirJumps > 0, $"aéreos {airJumps}"))
        {
            DevCheats.MinAirJumps = DevCheats.MinAirJumps > 0 ? 0 : 1;
        }

        if (Row("Dash", DevCheats.MinDashes > 0, $"cargas {dashes}"))
        {
            DevCheats.MinDashes = DevCheats.MinDashes > 0 ? 0 : 1;
        }

        for (int i = 0; i < Abilities.Length; i++)
        {
            Ability ability = Abilities[i];
            bool forced = (DevCheats.ForcedAbilities & ability.Flag) != 0;
            bool active = (owned & ability.Flag) != 0;
            if (Row(ability.Label, forced, active ? "ativa" : "inativa"))
            {
                DevCheats.ForcedAbilities ^= ability.Flag;
            }
        }

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Ligar todas"))
        {
            AbilityFlags all = AbilityFlags.None;
            for (int i = 0; i < Abilities.Length; i++) all |= Abilities[i].Flag;
            DevCheats.ForcedAbilities = all;
            DevCheats.MinAirJumps = 1;
            DevCheats.MinDashes = 1;
        }

        if (GUILayout.Button("Desligar todas"))
        {
            DevCheats.ForcedAbilities = AbilityFlags.None;
            DevCheats.MinAirJumps = 0;
            DevCheats.MinDashes = 0;
        }
        GUILayout.EndHorizontal();
        GUILayout.Label("Desligar só tira o cheat: habilidades de upgrades continuam.");
    }

    private void DrawTimer()
    {
        GUILayout.Label("Tempo da fase", titleStyle);

        string time = timeLimit > 0f
            ? $"{Format(elapsedSeconds)}s / {Format(timeLimit)}s"
            : "sem fase em andamento";
        GUILayout.Label(time);

        bool frozen = DevCheats.LevelTimerFrozen;
        bool next = GUILayout.Toggle(!frozen, frozen ? "  Timer DESLIGADO (congelado)" : "  Timer LIGADO (contando)");
        if (next == frozen)
        {
            DevCheats.LevelTimerFrozen = !next;
            Debug.Log($"[ModMenu] - Timer da fase {(next ? "ligado" : "congelado")}");
        }
    }

    private void DrawScenes()
    {
        GUILayout.Label("Cenas", titleStyle);

        RunManager run = RunManager.Instance;
        IReadOnlyList<LevelDefinition> levels = run != null ? run.ConfiguredLevels : null;
        string active = SceneManager.GetActiveScene().name;

        for (int i = 0; i < sceneNames.Count; i++)
        {
            string scene = sceneNames[i];
            int levelIndex = IndexOfLevel(levels, scene);
            string label = levelIndex >= 0 ? $"Fase {levelIndex + 1}: {scene}" : scene;
            if (scene == active) label += "  (atual)";

            if (GUILayout.Button(label)) GoTo(scene, levelIndex);
        }

        if (run == null)
        {
            GUILayout.Label("Sem RunManager (entre pelo MainMenu): fases abrem sem run, timer e HUD.");
        }
    }

    private void GoTo(string scene, int levelIndex)
    {
        RunManager run = RunManager.Instance;
        Debug.Log($"[ModMenu] - Indo para '{scene}'");

        if (run != null && levelIndex >= 0)
        {
            if (!run.DebugStartRunAtLevel(levelIndex))
            {
                Debug.LogWarning($"[ModMenu] - Não deu para começar a run na fase {levelIndex + 1} (carregamento em andamento?)");
            }
            return;
        }

        if (run != null) run.DebugAbandonRun();
        Time.timeScale = 1f;
        LoadingScreen.Load(scene);
    }

    private bool Row(string label, bool forced, string status)
    {
        GUILayout.BeginHorizontal();
        bool clicked = GUILayout.Button(forced ? "ON" : "OFF", forced ? onStyle : offStyle, GUILayout.Width(52f));
        GUILayout.Label($"{label}  <color=#9aa>({status})</color>", rowStyle);
        GUILayout.EndHorizontal();
        return clicked;
    }

    private void EnsureStyles()
    {
        if (titleStyle != null) return;

        titleStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, richText = true };
        onStyle = new GUIStyle(GUI.skin.button) { fontStyle = FontStyle.Bold };
        onStyle.normal.textColor = onStyle.hover.textColor = new Color(0.4f, 1f, 0.5f);
        offStyle = new GUIStyle(GUI.skin.button);
        offStyle.normal.textColor = offStyle.hover.textColor = new Color(1f, 0.5f, 0.5f);
        rowStyle = new GUIStyle(GUI.skin.label) { richText = true };
    }

    private static int IndexOfLevel(IReadOnlyList<LevelDefinition> levels, string scene)
    {
        if (levels == null) return -1;
        for (int i = 0; i < levels.Count; i++)
        {
            if (levels[i] != null && levels[i].SceneName == scene) return i;
        }

        return -1;
    }

    private static string Format(float seconds) => seconds.ToString("0.0", CultureInfo.InvariantCulture);

    private readonly struct Ability
    {
        public Ability(AbilityFlags flag, string label)
        {
            Flag = flag;
            Label = label;
        }

        public AbilityFlags Flag { get; }

        public string Label { get; }
    }
}
