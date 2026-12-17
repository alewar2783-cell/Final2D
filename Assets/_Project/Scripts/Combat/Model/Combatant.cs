using System;
using System.Collections.Generic;

/// <summary>Estado de un combatiente durante una pelea. Sin dependencias de escena.</summary>
public class Combatant
{
    public string Name { get; }
    public bool IsHero { get; }
    public Stats Stats { get; }
    public IReadOnlyList<Ability> Abilities { get; }
    public int Hp { get; private set; }
    public bool IsAlive => Hp > 0;

    public int PoisonTurns { get; internal set; }
    public int PoisonDamage { get; internal set; }
    public int StunTurns { get; internal set; }
    public int MarkRounds { get; internal set; }
    public int BuffRounds { get; internal set; }
    public int BuffPercent { get; internal set; }
    public bool Guarding { get; internal set; }

    /// <summary>Bonificación que dura fuera de la pelea (altar).</summary>
    public int DamageBonusPercent { get; internal set; }

    internal readonly Dictionary<Ability, int> Cooldowns = new Dictionary<Ability, int>();

    public Combatant(string name, bool isHero, Stats stats, IReadOnlyList<Ability> abilities)
    {
        Name = name;
        IsHero = isHero;
        Stats = stats;
        Abilities = abilities;
        Hp = stats.maxHp;
    }

    /// <summary>Turnos propios que faltan para volver a poder usar la habilidad (0 = lista).</summary>
    public int CooldownLeft(Ability ability) => Cooldowns.TryGetValue(ability, out int left) ? left : 0;

    /// <summary>Fija la vida al cargar una partida.</summary>
    public void SetHp(int hp) => Hp = Math.Max(0, Math.Min(Stats.maxHp, hp));

    /// <summary>Revive y cura todo.</summary>
    public void Restore() => Hp = Stats.maxHp;

    /// <summary>Borra lo que solo dura una pelea. La vida se conserva.</summary>
    public void EndBattle()
    {
        PoisonTurns = StunTurns = MarkRounds = BuffRounds = BuffPercent = 0;
        Guarding = false;
        Cooldowns.Clear();
    }

    public void TakeDamage(int amount) => Hp = Math.Max(0, Hp - Math.Max(0, amount));

    /// <summary>Cura y devuelve lo curado. No revive.</summary>
    public int Heal(int amount)
    {
        if (!IsAlive) return 0;
        int before = Hp;
        Hp = Math.Min(Stats.maxHp, Hp + Math.Max(0, amount));
        return Hp - before;
    }
}
