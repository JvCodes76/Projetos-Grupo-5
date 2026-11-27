using System;
using Roguelike.Events;
using Roguelike.Movement;
using Roguelike.MovementPhysics;
using Roguelike.Run;
using Roguelike.Simulation;
using UnityEngine;

/// <summary>
/// Adaptador do <see cref="PlayerMotor"/> (SPEC §2.1, §3, §13): liga o núcleo ao Unity. A cada tick do
/// SimulationRunner lê o input, roda o motor, publica os eventos (ordem da §9.2), escreve a pose de simulação no
/// root, varre os triggers de tick (EndGoal) e repassa o pedido de freeze. No LateUpdate interpola o VisualRoot.
/// Não tem regra de gameplay. Stats: kit de dev até o primeiro PlayerStatsChanged (a run os reemite depois de
/// cada PlayerSpawned, ADR-16). O root fica nos pés, com escala 1 (DS-04).
/// </summary>
[DefaultExecutionOrder(-40)]
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public sealed class PlayerController : MonoBehaviour, ITickable, IPlayerSimulationProbe
{
    [Header("Dados")]
    [Tooltip("Perfil de movimento (todas as constantes de feel).")]
    [SerializeField] private MovementProfile profile;
    [Tooltip("Kit usado até a run mandar PlayerStatsChanged (gym e Play direto). Vazio = kit base do perfil.")]
    [SerializeField] private MovementKit devKit;

    [Header("Hierarquia visual")]
    [Tooltip("Filho que recebe o offset de interpolação (SPEC §3.3).")]
    [SerializeField] private Transform visualRoot;

    [Header("Eventos")]
    [Tooltip("Publica em eventos C# locais (LocalMovementEvents) em vez do EventBus.")]
    [SerializeField] private bool useLocalEvents;

    [Header("Morte")]
    [Tooltip("Depois da morte o corpo (só o visual) segue o embalo de antes, com gravidade e colisão, por este tempo de jogo (s). 0 = congela no lugar.")]
    [Min(0f)] [SerializeField] private float deathDriftSeconds = 0.6f;
    [Tooltip("Freio horizontal do embalo da morte (1/s).")]
    [Min(0f)] [SerializeField] private float deathDriftDamping = 4f;

    private PlayerMotor motor;
    private Physics2DCollisionWorld world;
    private InputSampler sampler;
    private IMovementEvents events;
    private IInputSource inputOverride;
    private InputRecording recording;
    private IMovementStatInput statSource;
    private readonly TickTriggerScanner triggerScanner = new TickTriggerScanner();
    private Rigidbody2D body;
    private Vector2 lastWrittenPosition;
    private bool reportedThisLevel;

    // Embalo visual da morte (o motor já parou; só o VisualRoot e a RenderPosition andam).
    private Vector2 lastAliveVelocity;
    private Vector2 deathDriftVelocity;
    private Vector2 deathDriftOffset;
    private float deathDriftTimeLeft;

    public MovementProfile Profile => profile;

    public PlayerMotor Motor => motor;

    public long CurrentTick => motor != null ? motor.CurrentTick : 0;

    /// <summary>Leitura do último tick para views e câmera.</summary>
    public PlayerSnapshot Snapshot { get; private set; }

    /// <summary>Pés interpolados no render (o que a tela mostra).</summary>
    public Vector2 RenderPosition { get; private set; }

    /// <summary>Fonte de input real (overlay e gravação).</summary>
    public InputSampler Sampler => sampler;

    public int TickOrder => 0;

    public bool IsDead => motor != null && motor.IsDead;

    /// <summary>Morto, mas o corpo (visual) ainda segue o embalo de antes da morte.</summary>
    public bool IsDeathDrifting => IsDead && deathDriftTimeLeft > 0f;

    public bool IsGrappling => motor != null && motor.State.GrapplePhase != GrapplePhase.None;

    /// <summary>Disparado depois de cada tick (views que precisam do tick, overlay, gravação).</summary>
    public event Action<PlayerController> Ticked;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.useFullKinematicContacts = true;
        body.interpolation = RigidbodyInterpolation2D.None;
        body.gravityScale = 0f;
        body.freezeRotation = true;

        if (profile == null)
        {
            Debug.LogWarning("[Movement] - MovementProfile não atribuído no PlayerController; usando os valores padrão.");
            profile = ScriptableObject.CreateInstance<MovementProfile>();
        }

        world = new Physics2DCollisionWorld();
        sampler = new InputSampler(profile.StickDeadzone);
        statSource = devKit != null ? devKit.CreateInput(profile) : new KitStatInput(profile);
        MovementStats stats = ResolveStats();

        Vector2 spawn = transform.position;
        motor = new PlayerMotor(profile, world, stats, spawn);
        motor.QueueLevelReset(spawn, CurrentKillPlane());
        lastWrittenPosition = spawn;
        Snapshot = motor.CreateSnapshot();
        RenderPosition = spawn;

        if (useLocalEvents)
        {
            var local = GetComponent<LocalMovementEvents>();
            events = local != null ? local : gameObject.AddComponent<LocalMovementEvents>();
        }
        else
        {
            events = new EventBusMovementEvents();
        }
    }

    private void OnEnable()
    {
        SimulationRunner.Register(this);
        EventBus<PlayerStatsChanged>.Subscribe(HandleStatsChanged);
        EventBus<PlayerSpawned>.Subscribe(HandlePlayerSpawned);
        EventBus<LevelStarted>.Subscribe(HandleLevelStarted);
        EventBus<LevelTimeExpired>.Subscribe(HandleLevelTimeExpired);
        EventBus<LevelGoalReached>.Subscribe(HandleLevelGoalReached);
        MovementProfile.Changed += HandleProfileChanged;
        DevCheats.StatsChanged += HandleCheatsChanged; // [DEBUG]
        GameInput.Enable();
    }

    private void OnDisable()
    {
        SimulationRunner.Unregister(this);
        EventBus<PlayerStatsChanged>.Unsubscribe(HandleStatsChanged);
        EventBus<PlayerSpawned>.Unsubscribe(HandlePlayerSpawned);
        EventBus<LevelStarted>.Unsubscribe(HandleLevelStarted);
        EventBus<LevelTimeExpired>.Unsubscribe(HandleLevelTimeExpired);
        EventBus<LevelGoalReached>.Unsubscribe(HandleLevelGoalReached);
        MovementProfile.Changed -= HandleProfileChanged;
        DevCheats.StatsChanged -= HandleCheatsChanged; // [DEBUG]
    }

    // ───────────────────────────── ITickable ─────────────────────────────

    public void OnFrameStart()
    {
        // Teleporte externo (SPEC §5.6): algum script moveu o transform (spawner legado, cutscene). Vira comando.
        Vector2 current = transform.position;
        if ((current - lastWrittenPosition).sqrMagnitude > 1e-6f)
        {
            MovementLog.Warn($"Teleporte externo detectado para ({current.x:0.00}, {current.y:0.00})");
            motor.QueueTeleport(current, false, RespawnReason.FellOut);
            lastWrittenPosition = current;
        }

        if (inputOverride == null)
        {
            // A mira só é lida com o gancho/teia liberado (sem a ferramenta o motor a ignora).
            Vector2 aim = motor.Stats.HasGrappleTool
                ? PlayerAimReader.Read(RenderPosition + new Vector2(0f, profile.BodySize.y * 0.5f), profile.StickDeadzone)
                : Vector2.zero;
            sampler.PushFrame(PlayerInputReader.Read(aim));
        }
    }

    public void Tick(in TickContext ctx)
    {
        TickInput input = inputOverride != null ? inputOverride.NextTick() : sampler.NextTick();
        recording?.Append(input);

        motor.Tick(input, ctx.Tick);
        ref readonly MotorState s = ref motor.State;

        // Pose de simulação no root (física e triggers veem esta pose; o render é interpolado no LateUpdate).
        transform.position = new Vector3(s.Position.x, s.Position.y, transform.position.z);
        lastWrittenPosition = s.Position;
        Snapshot = motor.CreateSnapshot();

        if (motor.FreezeRequestTicks > 0) SimulationRunner.RequestFreeze(motor.FreezeRequestTicks);

        MovementEventPublisher.Publish(motor.Events, events);
        if (motor.Events.Has(MovementEventFlags.Died))
        {
            ReportMovementStats();
            BeginDeathDrift();
        }
        else if (s.State != MotorStateId.Dead)
        {
            // A morte zera a velocidade no próprio tick: o embalo usa a do último tick vivo.
            lastAliveVelocity = s.Velocity;
        }

        if (s.State == MotorStateId.Normal || s.State == MotorStateId.Dash || s.State == MotorStateId.Grapple)
        {
            triggerScanner.Scan(this, motor.BodyCenter, profile.BodySize, ctx.Tick);
        }

        Ticked?.Invoke(this);
    }

    public void OnResume()
    {
        sampler.Rearm(PlayerInputReader.HeldButtons());
    }

    private void LateUpdate()
    {
        ref readonly MotorState s = ref motor.State;
        Vector2 render = Vector2.LerpUnclamped(s.PrevPosition, s.Position, SimulationRunner.Alpha);
        if (s.State == MotorStateId.Dead)
        {
            StepDeathDrift(Time.deltaTime);
            render += deathDriftOffset;
        }

        RenderPosition = render;
        if (visualRoot != null) visualRoot.localPosition = render - s.Position;
    }

    // ───────────────────────────── Embalo da morte (só visual) ─────────────────────────────

    private void BeginDeathDrift()
    {
        deathDriftOffset = Vector2.zero;
        deathDriftVelocity = lastAliveVelocity;
        deathDriftTimeLeft = deathDriftSeconds;
    }

    private void ResetDeathDrift()
    {
        deathDriftOffset = Vector2.zero;
        deathDriftVelocity = Vector2.zero;
        deathDriftTimeLeft = 0f;
        lastAliveVelocity = Vector2.zero;
    }

    // Tempo escalado: com a câmera lenta da morte (RunManager) o corpo cai devagar. Colide com os sólidos por eixo,
    // como o motor, para não atravessar chão nem parede; termina sozinho para não cair para sempre num poço.
    private void StepDeathDrift(float dt)
    {
        if (deathDriftTimeLeft <= 0f || dt <= 0f) return;

        dt = Mathf.Min(dt, deathDriftTimeLeft);
        deathDriftTimeLeft -= dt;

        deathDriftVelocity.x *= Mathf.Exp(-deathDriftDamping * dt);
        deathDriftVelocity.y = Mathf.Max(deathDriftVelocity.y - profile.Gravity * dt, -profile.MaxFall);

        Vector2 size = profile.BodySize * 0.95f;
        Vector2 center = motor.BodyCenter + deathDriftOffset;
        deathDriftOffset.x += DriftAxis(center, size, new Vector2(Mathf.Sign(deathDriftVelocity.x), 0f), Mathf.Abs(deathDriftVelocity.x * dt), ref deathDriftVelocity.x);
        center = motor.BodyCenter + deathDriftOffset;
        deathDriftOffset.y += DriftAxis(center, size, new Vector2(0f, Mathf.Sign(deathDriftVelocity.y)), Mathf.Abs(deathDriftVelocity.y * dt), ref deathDriftVelocity.y);
    }

    private float DriftAxis(Vector2 center, Vector2 size, Vector2 dir, float distance, ref float velocity)
    {
        if (distance <= 0f) return 0f;

        float sign = dir.x != 0f ? dir.x : dir.y;
        if (world.CastBox(center, size, dir, distance, QueryLayer.Solids, out BoxHit hit))
        {
            velocity = 0f;
            return sign * Mathf.Max(0f, hit.Distance - 0.01f);
        }

        return sign * distance;
    }

    // ───────────────────────────── Eventos da run ─────────────────────────────

    private void HandleStatsChanged(PlayerStatsChanged evt)
    {
        if (!evt.Stats.IsValid) return;
        statSource = new PlayerStatsMovementInput(evt.Stats);
        motor.QueueStats(ResolveStats());
    }

    private void HandlePlayerSpawned(PlayerSpawned evt)
    {
        if (evt.Player != gameObject) return;
        ResetForLevel();
    }

    private void HandleLevelStarted(LevelStarted evt)
    {
        ResetForLevel();
    }

    private void HandleLevelTimeExpired(LevelTimeExpired evt)
    {
        // ADR-10: trava como a morte, sem PlayerDied.
        motor.QueueTimeUp();
        ReportMovementStats();
    }

    private void HandleLevelGoalReached(LevelGoalReached evt)
    {
        motor.QueueDisabled(true); // DS-20
        ReportMovementStats();
    }

    private void HandleProfileChanged(MovementProfile changed)
    {
        if (changed != profile) return;
        sampler.Deadzone = profile.StickDeadzone;
        motor.QueueStats(ResolveStats());
    }

    // [DEBUG] Habilidades/cargas forçadas pelo ModMenu mudaram: vale no próximo tick.
    private void HandleCheatsChanged()
    {
        motor.QueueStats(ResolveStats());
    }

    // Stats efetivos: perfil + fonte atual (run ou kit de dev) + cheats do ModMenu por cima (sem cheats, a própria fonte).
    private MovementStats ResolveStats()
    {
        return MovementStatsResolver.Resolve(profile, DevCheats.Wrap(statSource));
    }

    private void ResetForLevel()
    {
        Vector2 spawn = transform.position;
        motor.QueueLevelReset(spawn, CurrentKillPlane());
        sampler.Rearm(PlayerInputReader.HeldButtons());
        triggerScanner.Clear();
        reportedThisLevel = false;
        ResetDeathDrift();
    }

    private void ReportMovementStats()
    {
        if (reportedThisLevel) return;
        reportedThisLevel = true;
        ref readonly MotorState s = ref motor.State;
        EventBus<MovementStatsReported>.Raise(new MovementStatsReported(s.JumpsFromBuffer, s.BufferExpired, s.EatenInputs,
            s.CoyoteJumps, s.CornerCorrections, s.ActionsDenied, s.FellOuts, s.TicksInLevel));
    }

    private static float CurrentKillPlane()
    {
        CameraBoundary boundary = CameraBoundary.Current;
        return boundary != null ? boundary.KillPlaneY : float.NegativeInfinity;
    }

    // ───────────────────────────── Comandos (fachada characterMovement) ─────────────────────────────

    public void Die(DeathCause cause)
    {
        // [DEBUG] Invencibilidade do ModMenu: inimigos, tiros e perigos não matam (queda continua sendo respawn).
        if (DevCheats.Invincible) return;
        motor.QueueDie(cause);
    }

    public void DisableMovement() => motor.QueueDisabled(true);

    public void EnableMovement() => motor.QueueDisabled(false);

    /// <summary>"Voltar ao spawn" (fachada): teleporte com regras de respawn (Q11: o timer continua).</summary>
    public void ResetToSpawnPoint() => motor.QueueTeleport(motor.State.SpawnFeet, true, RespawnReason.ReturnToSpawn);

    /// <summary>Teleporte sem rastro de interpolação (spawner, ferramentas).</summary>
    public void Teleport(Vector2 feet)
    {
        transform.position = new Vector3(feet.x, feet.y, transform.position.z);
        lastWrittenPosition = feet;
        motor.QueueTeleport(feet, false, RespawnReason.FellOut);
    }

    /// <summary>Troca a fonte de stats (overlay de debug, gym). Vale no próximo tick.</summary>
    public void SetStatSource(IMovementStatInput source)
    {
        statSource = source ?? new KitStatInput(profile);
        motor.QueueStats(ResolveStats());
    }

    public MovementKit DevKit => devKit;

    // ───────────────────────────── Gravação e testes ─────────────────────────────

    public void SetInputOverride(IInputSource source)
    {
        inputOverride = source;
        if (source == null) sampler.Rearm(PlayerInputReader.HeldButtons());
    }

    public void StartRecording(InputRecording target)
    {
        recording = target;
        if (recording != null)
        {
            recording.Clear();
            recording.StartFeet = motor.State.Position;
        }
    }

    public InputRecording StopRecording()
    {
        InputRecording result = recording;
        if (result != null) result.FinalHash = motor.ComputeHash();
        recording = null;
        return result;
    }
}
