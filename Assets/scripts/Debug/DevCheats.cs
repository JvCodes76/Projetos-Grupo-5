using System;
using Roguelike.Movement;
using Roguelike.Upgrades;
using UnityEngine;

/// <summary>
/// [DEBUG] Estado dos cheats do <see cref="ModMenu"/>: habilidades forçadas, pulos aéreos/dashes mínimos e o
/// congelamento do timer da fase. Estático para valer em todas as cenas e sobreviver ao respawn do jogador.
/// Quem lê: o PlayerController (embrulha a fonte de stats com <see cref="Wrap"/>) e o LevelTimer
/// (<see cref="LevelTimerFrozen"/>). Zera ao entrar no Play Mode.
/// </summary>
public static class DevCheats
{
    private static AbilityFlags forcedAbilities;
    private static int minAirJumps;
    private static int minDashes;

    /// <summary>Algum cheat de stats mudou: o PlayerController re-resolve os stats no próximo tick.</summary>
    public static event Action StatsChanged;

    /// <summary>Habilidades ligadas por cima das que o jogador já tem (upgrades da run ou kit de dev).</summary>
    public static AbilityFlags ForcedAbilities
    {
        get => forcedAbilities;
        set
        {
            if (forcedAbilities == value) return;
            forcedAbilities = value;
            StatsChanged?.Invoke();
        }
    }

    /// <summary>Pulos aéreos mínimos (0 = sem cheat; o valor final é o maior entre este e o do jogador).</summary>
    public static int MinAirJumps
    {
        get => minAirJumps;
        set
        {
            value = Mathf.Max(0, value);
            if (minAirJumps == value) return;
            minAirJumps = value;
            StatsChanged?.Invoke();
        }
    }

    /// <summary>Cargas de dash mínimas (0 = sem cheat; o valor final é o maior entre este e o do jogador).</summary>
    public static int MinDashes
    {
        get => minDashes;
        set
        {
            value = Mathf.Max(0, value);
            if (minDashes == value) return;
            minDashes = value;
            StatsChanged?.Invoke();
        }
    }

    /// <summary>O timer da fase não avança nem expira enquanto ligado.</summary>
    public static bool LevelTimerFrozen { get; set; }

    /// <summary>O jogador ignora pedidos de morte (PlayerController.Die). Queda no vazio continua sendo respawn.</summary>
    public static bool Invincible { get; set; }

    public static bool HasStatCheats => forcedAbilities != AbilityFlags.None || minAirJumps > 0 || minDashes > 0;

    /// <summary>Devolve <paramref name="source"/> com os cheats por cima (ou a própria fonte, sem cheats).</summary>
    public static IMovementStatInput Wrap(IMovementStatInput source)
    {
        return HasStatCheats && source != null ? new CheatStatInput(source) : source;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        forcedAbilities = AbilityFlags.None;
        minAirJumps = 0;
        minDashes = 0;
        LevelTimerFrozen = false;
        Invincible = false;
        StatsChanged = null;
    }

    /// <summary>Fonte de stats com os cheats aplicados por cima de outra (snapshot imutável dos cheats).</summary>
    private sealed class CheatStatInput : IMovementStatInput
    {
        private readonly IMovementStatInput inner;
        private readonly AbilityFlags flags;
        private readonly int airJumps;
        private readonly int dashes;

        public CheatStatInput(IMovementStatInput inner)
        {
            this.inner = inner;
            flags = forcedAbilities;
            airJumps = minAirJumps;
            dashes = minDashes;
        }

        public float Get(StatType stat)
        {
            float value = inner.Get(stat);
            if (stat == StatType.MaxAirJumps) return Mathf.Max(value, airJumps);
            if (stat == StatType.MaxDashes) return Mathf.Max(value, dashes);
            return value;
        }

        public bool Has(AbilityFlags flag)
        {
            return inner.Has(flag) || (flag != AbilityFlags.None && (flags & flag) == flag);
        }
    }
}
