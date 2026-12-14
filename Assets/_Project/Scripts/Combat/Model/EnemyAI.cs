using System.Linq;

/// <summary>Decisión del enemigo: barrido a veces, si no un ataque a un héroe al azar.</summary>
public static class EnemyAI
{
    public static (Ability ability, Combatant target) Choose(Combat combat, Combatant actor)
    {
        var sweep = actor.Abilities.FirstOrDefault(a => a.target == TargetKind.AllEnemies);
        if (sweep != null && combat.CanUse(actor, sweep) && combat.Roll() < 0.5f) return (sweep, null);

        var attack = actor.Abilities.First(a => a.target == TargetKind.OneEnemy);
        var targets = combat.ValidTargets(actor, attack);
        int index = System.Math.Min(targets.Count - 1, (int)(combat.Roll() * targets.Count));
        return (attack, targets[index]);
    }
}
