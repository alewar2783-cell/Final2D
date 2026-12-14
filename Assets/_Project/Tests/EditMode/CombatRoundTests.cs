using NUnit.Framework;

public class CombatRoundTests
{
    private static Combatant Unit(string name, bool hero, int speed)
        => new Combatant(name, hero, new Stats { maxHp = 20, speed = speed, accuracy = 100, damageMin = 5, damageMax = 5 }, new Ability[0]);

    private static Combat Fight(Combatant[] heroes, Combatant[] enemies) => new Combat(heroes, enemies, () => 0f);

    [Test]
    public void OrdenaPorVelocidad()
    {
        var arpon = Unit("arpon", true, 6);
        var mangual = Unit("mangual", true, 3);
        var demonio = Unit("demonio", false, 4);
        var c = Fight(new[] { mangual, arpon }, new[] { demonio });

        Assert.AreSame(arpon, c.NextActor());
        Assert.AreSame(demonio, c.NextActor());
        Assert.AreSame(mangual, c.NextActor());
    }

    [Test]
    public void EmpateVanPrimeroLosHeroes()
    {
        var hero = Unit("h", true, 4);
        var enemy = Unit("e", false, 4);
        var c = Fight(new[] { hero }, new[] { enemy });

        Assert.AreSame(hero, c.NextActor());
    }

    [Test]
    public void LosMuertosNoActuan()
    {
        var a = Unit("a", true, 6);
        var b = Unit("b", true, 3);
        var e = Unit("e", false, 4);
        var c = Fight(new[] { a, b }, new[] { e });
        a.TakeDamage(100);

        Assert.AreSame(e, c.NextActor());
        Assert.AreSame(b, c.NextActor());
        Assert.AreSame(e, c.NextActor());
    }

    [Test]
    public void AlTerminarLaRondaSubeElNumero()
    {
        var c = Fight(new[] { Unit("h", true, 5) }, new[] { Unit("e", false, 1) });
        c.NextActor();
        c.NextActor();
        Assert.AreEqual(1, c.Round);

        c.NextActor();
        Assert.AreEqual(2, c.Round);
    }

    [Test]
    public void SinEnemigosEsVictoria()
    {
        var e = Unit("e", false, 1);
        var c = Fight(new[] { Unit("h", true, 5) }, new[] { e });
        e.TakeDamage(100);

        Assert.AreEqual(CombatOutcome.Victory, c.Outcome);
        Assert.IsNull(c.NextActor());
    }

    [Test]
    public void SinHeroesEsDerrota()
    {
        var h = Unit("h", true, 5);
        var c = Fight(new[] { h }, new[] { Unit("e", false, 1) });
        h.TakeDamage(100);

        Assert.AreEqual(CombatOutcome.Defeat, c.Outcome);
        Assert.IsNull(c.NextActor());
    }
}
