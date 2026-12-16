using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>Resultado de una habilidad sobre un objetivo.</summary>
public readonly struct Hit
{
    public readonly Combatant Target;
    public readonly int Damage;
    public readonly int Healed;
    public readonly bool Missed;
    public readonly bool Crit;

    /// <summary>El objetivo resistió el estado (veneno, aturdimiento o marca) que traía la habilidad.</summary>
    public readonly bool Resisted;

    public Hit(Combatant target, int damage = 0, int healed = 0, bool missed = false, bool crit = false, bool resisted = false)
    {
        Resisted = resisted;
        Target = target;
        Damage = damage;
        Healed = healed;
        Missed = missed;
        Crit = crit;
    }
}

public partial class Combat
{
    /// <summary>Se dispara cuando el veneno daña a alguien al empezar su turno.</summary>
    public event Action<Combatant, int> PoisonTicked;

    /// <summary>Se dispara cuando alguien pierde su turno por aturdimiento.</summary>
    public event Action<Combatant> TurnSkipped;

    public bool CanUse(Combatant actor, Ability ability)
        => actor.IsAlive && (!actor.Cooldowns.TryGetValue(ability, out int left) || left == 0);

    public IReadOnlyList<Combatant> ValidTargets(Combatant actor, Ability ability)
    {
        var allies = actor.IsHero ? Heroes : Enemies;
        var foes = actor.IsHero ? Enemies : Heroes;

        if (ability.target == TargetKind.Self) return new[] { actor };
        return (ability.IsHostile ? foes : allies).Where(c => c.IsAlive).ToList();
    }

    public IReadOnlyList<Hit> Use(Combatant actor, Ability ability, Combatant target)
    {
        IEnumerable<Combatant> targets;
        if (ability.target == TargetKind.AllEnemies || ability.target == TargetKind.AllAllies)
            targets = ValidTargets(actor, ability);
        else if (ability.target == TargetKind.Self)
            targets = new[] { actor };
        else
            targets = new[] { Redirect(actor, ability, target) };

        bool boosted = actor.BuffRounds > 0;
        var hits = targets.Select(t => Apply(actor, ability, t)).ToList();

        // La mejora se gasta con las acciones de quien la tiene, no con las rondas.
        if (boosted && ability.effect != EffectKind.Buff && --actor.BuffRounds == 0) actor.BuffPercent = 0;

        if (ability.cooldown > 0) actor.Cooldowns[ability] = ability.cooldown + 1;
        return hits;
    }

    // Un ataque enemigo de un solo objetivo va a quien está en guardia.
    private Combatant Redirect(Combatant actor, Ability ability, Combatant target)
    {
        if (actor.IsHero || ability.target != TargetKind.OneEnemy) return target;
        return Heroes.FirstOrDefault(h => h.IsAlive && h.Guarding) ?? target;
    }

    private Hit Apply(Combatant actor, Ability ability, Combatant target)
    {
        int damage = 0, healed = 0;
        bool crit = false, resisted = false;

        if (ability.IsHostile && ability.damageMultiplier > 0f)
        {
            int chance = Math.Max(5, Math.Min(100, actor.Stats.accuracy + ability.accuracyModifier));
            if (Roll() >= chance / 100f) return new Hit(target, missed: true);
            damage = RollDamage(actor, ability, target, out crit);
            target.TakeDamage(damage);
        }

        if (Resists(target, ability.effect))
        {
            resisted = true;
            return new Hit(target, damage, healed, crit: crit, resisted: true);
        }

        switch (ability.effect)
        {
            case EffectKind.Poison:
                target.PoisonDamage = ability.amount;
                target.PoisonTurns = ability.duration;
                break;
            case EffectKind.Stun: target.StunTurns = ability.duration; break;
            case EffectKind.Mark: target.MarkRounds = ability.duration; break;
            case EffectKind.Buff:
                target.BuffPercent = ability.amount;
                target.BuffRounds = ability.duration;
                break;
            case EffectKind.Guard: target.Guarding = true; break;
            case EffectKind.Heal:
                healed = target.Heal((int)Math.Round(target.Stats.maxHp * ability.amount / 100.0, MidpointRounding.AwayFromZero));
                break;
        }

        return new Hit(target, damage, healed, crit: crit, resisted: resisted);
    }

    // Solo tira el dado si el objetivo tiene alguna resistencia: sin ella nada cambia.
    private bool Resists(Combatant target, EffectKind effect)
    {
        int resist = effect switch
        {
            EffectKind.Poison => target.Stats.poisonResist,
            EffectKind.Stun => target.Stats.stunResist,
            EffectKind.Mark => target.Stats.markResist,
            _ => 0,
        };
        return resist > 0 && Roll() < resist / 100f;
    }

    private int RollDamage(Combatant actor, Ability ability, Combatant target, out bool crit)
    {
        int range = actor.Stats.damageMax - actor.Stats.damageMin + 1;
        int roll = actor.Stats.damageMin + Math.Min(range - 1, (int)(Roll() * range));
        crit = Roll() < actor.Stats.crit / 100f;

        double value = roll * (double)ability.damageMultiplier * (1 + (actor.BuffPercent + actor.DamageBonusPercent) / 100.0);
        if (!actor.IsHero) value *= _enemyDamageMultiplier;
        if (crit) value *= 1.5;
        if (target.MarkRounds > 0) value *= 1.25;
        if (target.Guarding) value *= 0.5;
        value *= 1 - target.Stats.protection / 100.0;

        return Math.Max(1, (int)Math.Round(value, MidpointRounding.AwayFromZero));
    }
}
