using System;
using System.Collections.Generic;
using System.Linq;

public enum CombatOutcome { Ongoing, Victory, Defeat }

/// <summary>Reglas de una pelea por rondas. El azar se inyecta para poder probarlo.</summary>
public partial class Combat
{
    private readonly Func<float> _random;
    private readonly Queue<Combatant> _turns = new Queue<Combatant>();

    public IReadOnlyList<Combatant> Heroes { get; }
    public IReadOnlyList<Combatant> Enemies { get; }
    public int Round { get; private set; }

    public CombatOutcome Outcome =>
        !Heroes.Any(h => h.IsAlive) ? CombatOutcome.Defeat :
        !Enemies.Any(e => e.IsAlive) ? CombatOutcome.Victory :
        CombatOutcome.Ongoing;

    private readonly float _enemyDamageMultiplier;

    public Combat(IReadOnlyList<Combatant> heroes, IReadOnlyList<Combatant> enemies, Func<float> random,
        float enemyDamageMultiplier = 1f)
    {
        _enemyDamageMultiplier = enemyDamageMultiplier;
        Heroes = heroes;
        Enemies = enemies;
        _random = random;
        StartRound();
    }

    internal float Roll() => _random();

    /// <summary>Devuelve a quién le toca actuar, o null si la pelea terminó.</summary>
    public Combatant NextActor()
    {
        while (Outcome == CombatOutcome.Ongoing)
        {
            if (_turns.Count == 0)
            {
                EndRound();
                StartRound();
            }

            var actor = _turns.Dequeue();
            if (actor.IsAlive && BeginTurn(actor)) return actor;
        }
        return null;
    }

    private void StartRound()
    {
        Round++;
        // OrderBy es estable: con igual velocidad y bando se respeta el orden de la lista.
        var order = Heroes.Concat(Enemies)
            .Where(c => c.IsAlive)
            .OrderByDescending(c => c.Stats.speed)
            .ThenBy(c => c.IsHero ? 0 : 1);

        foreach (var c in order) _turns.Enqueue(c);
    }
}
