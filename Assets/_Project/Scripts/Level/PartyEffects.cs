using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>Efectos de los objetos del nivel sobre el grupo.</summary>
public static class PartyEffects
{
    private static int Percent(Combatant c, int percent)
        => (int)Math.Round(c.Stats.maxHp * percent / 100.0, MidpointRounding.AwayFromZero);

    public static void Chest(IEnumerable<Combatant> heroes)
    {
        foreach (var hero in heroes.Where(h => h.IsAlive)) hero.Heal(Percent(hero, 25));
    }

    /// <summary>Devuelve true si el altar bendice (70% de las veces).</summary>
    public static bool Altar(IEnumerable<Combatant> heroes, float roll)
    {
        bool blessed = roll < 0.7f;
        foreach (var hero in heroes.Where(h => h.IsAlive))
        {
            if (blessed) hero.DamageBonusPercent = 20;
            else hero.TakeDamage(Math.Min(Percent(hero, 20), hero.Hp - 1));
        }
        return blessed;
    }

    public static void Bonfire(IEnumerable<Combatant> heroes)
    {
        foreach (var hero in heroes) hero.Restore();
    }

    public static void LeaveZone(IEnumerable<Combatant> heroes)
    {
        foreach (var hero in heroes) hero.DamageBonusPercent = 0;
    }
}
