using System.Linq;

/// <summary>Efectos al empezar un turno y al terminar una ronda.</summary>
public partial class Combat
{
    // Devuelve false si el turno se pierde.
    private bool BeginTurn(Combatant actor)
    {
        // La guardia dura hasta que le vuelve a tocar a quien la puso.
        actor.Guarding = false;

        foreach (var ability in actor.Cooldowns.Keys.ToList())
            if (actor.Cooldowns[ability] > 0) actor.Cooldowns[ability]--;

        if (actor.PoisonTurns > 0)
        {
            actor.PoisonTurns--;
            actor.TakeDamage(actor.PoisonDamage);
            PoisonTicked?.Invoke(actor, actor.PoisonDamage);
            if (!actor.IsAlive) return false;
        }

        if (actor.StunTurns > 0)
        {
            actor.StunTurns--;
            TurnSkipped?.Invoke(actor);
            return false;
        }
        return true;
    }

    private void EndRound()
    {
        foreach (var group in new[] { Heroes, Enemies })
        {
            foreach (var c in group)
            {
                if (c.MarkRounds > 0) c.MarkRounds--;
            }
        }
    }
}
