using NUnit.Framework;

public class CombatReviewTests
{
    private static Combatant Unit(bool hero, int speed, params Ability[] abilities)
        => new Combatant("u", hero, new Stats { maxHp = 100, speed = speed, accuracy = 100, damageMin = 8, damageMax = 8 }, abilities);

    [Test]
    public void ElGritoDuraDosAccionesDeCadaHeroeAunqueLoLanceElMasLento()
    {
        var golpe = new Ability { target = TargetKind.OneEnemy };
        var grito = new Ability { target = TargetKind.AllAllies, damageMultiplier = 0f, effect = EffectKind.Buff, amount = 25, duration = 2 };
        var fast = Unit(true, 9);
        var slow = Unit(true, 1);
        var enemy = Unit(false, 5);
        var c = new Combat(new[] { fast, slow }, new[] { enemy }, () => 0.5f);

        c.NextActor();
        c.NextActor();
        c.NextActor();
        c.Use(slow, grito, slow);

        foreach (var hero in new[] { fast, slow })
        {
            Assert.AreEqual(10, c.Use(hero, golpe, enemy)[0].Damage, "primera");
            c.NextActor();
            c.NextActor();
            c.NextActor();
            Assert.AreEqual(10, c.Use(hero, golpe, enemy)[0].Damage, "segunda");
            Assert.AreEqual(8, c.Use(hero, golpe, enemy)[0].Damage, "tercera");
        }
    }

    [Test]
    public void ElTurnoPerdidoPorAturdimientoSeAvisa()
    {
        var aplastar = new Ability { target = TargetKind.OneEnemy, effect = EffectKind.Stun, duration = 1 };
        var hero = Unit(true, 9);
        var enemy = Unit(false, 5);
        var c = new Combat(new[] { hero }, new[] { enemy }, () => 0.5f);
        Combatant skipped = null;
        c.TurnSkipped += who => skipped = who;

        c.NextActor();
        c.Use(hero, aplastar, enemy);
        c.NextActor();

        Assert.AreSame(enemy, skipped);
    }
}
