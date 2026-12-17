using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Decisión del enemigo: si tiene habilidades especiales listas usa una el 60% de las veces;
/// si no, su ataque básico a un héroe al azar.
/// </summary>
public static class EnemyAI
{
    private const float SpecialChance = 0.6f;

    public static (Ability ability, Combatant target) Choose(Combat combat, Combatant actor)
    {
        var specials = actor.Abilities
            .Where(a => a.cooldown > 0 && combat.CanUse(actor, a) && TargetsFor(combat, actor, a).Count > 0)
            .ToList();

        if (specials.Count > 0 && combat.Roll() < SpecialChance)
        {
            var special = specials[Pick(combat, specials.Count)];
            return (special, PickTarget(combat, actor, special));
        }

        var attack = actor.Abilities.FirstOrDefault(a => a.target == TargetKind.OneEnemy && a.cooldown == 0)
                     ?? actor.Abilities.First(a => a.target == TargetKind.OneEnemy);
        return (attack, PickTarget(combat, actor, attack));
    }

    private static int Pick(Combat combat, int count) => Math.Min(count - 1, (int)(combat.Roll() * count));

    private static Combatant PickTarget(Combat combat, Combatant actor, Ability ability)
    {
        // Las habilidades de varios objetivos o de sí mismo no necesitan elegir.
        if (ability.target != TargetKind.OneEnemy && ability.target != TargetKind.OneAlly) return null;
        var targets = TargetsFor(combat, actor, ability);
        // Si todos ya tienen el estado y es su único ataque, igual ataca a alguien.
        if (targets.Count == 0) targets = combat.ValidTargets(actor, ability);
        return targets.Count == 0 ? null : targets[Pick(combat, targets.Count)];
    }

    // No malgasta un estado en quien ya lo tiene, salvo que no quede otro.
    private static IReadOnlyList<Combatant> TargetsFor(Combat combat, Combatant actor, Ability ability)
    {
        var valid = combat.ValidTargets(actor, ability);
        if (ability.target != TargetKind.OneEnemy) return valid;

        var fresh = valid.Where(t => !AlreadyAffected(t, ability)).ToList();
        return fresh.Count > 0 ? fresh : (ability.effect == EffectKind.None ? valid : new List<Combatant>());
    }

    private static bool AlreadyAffected(Combatant target, Ability ability) => ability.effect switch
    {
        EffectKind.Stun => target.StunTurns > 0,
        EffectKind.Mark => target.MarkRounds > 0,
        EffectKind.Poison => target.PoisonTurns > 0,
        _ => false,
    };
}
