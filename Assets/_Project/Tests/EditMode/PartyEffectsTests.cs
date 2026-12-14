using NUnit.Framework;

public class PartyEffectsTests
{
    private static Combatant Unit(bool hero, int speed = 5)
        => new Combatant("u", hero, new Stats { maxHp = 100, speed = speed, accuracy = 100, damageMin = 8, damageMax = 8 }, new Ability[0]);

    private readonly Ability _golpe = new Ability { target = TargetKind.OneEnemy };

    private int Damage(Combatant actor, Combatant target, float enemyMultiplier = 1f)
    {
        var hero = actor.IsHero ? actor : target;
        var enemy = actor.IsHero ? target : actor;
        var c = new Combat(new[] { hero }, new[] { enemy }, () => 0.5f, enemyMultiplier);
        return c.Use(actor, _golpe, target)[0].Damage;
    }

    [Test]
    public void ElCofreCuraUnCuartoYNoRevive()
    {
        var alive = Unit(true);
        var down = Unit(true);
        alive.TakeDamage(60);
        down.TakeDamage(500);
        PartyEffects.Chest(new[] { alive, down });
        Assert.AreEqual(65, alive.Hp);
        Assert.IsFalse(down.IsAlive);
    }

    [Test]
    public void ElAltarBendiceHastaSalirDeLaZona()
    {
        var hero = Unit(true);
        Assert.IsTrue(PartyEffects.Altar(new[] { hero }, 0.1f));
        Assert.AreEqual(10, Damage(hero, Unit(false)));
        PartyEffects.LeaveZone(new[] { hero });
        Assert.AreEqual(8, Damage(hero, Unit(false)));
    }

    [Test]
    public void ElAltarMalditoQuitaVidaSinMatar()
    {
        var healthy = Unit(true);
        var dying = Unit(true);
        dying.TakeDamage(90);
        Assert.IsFalse(PartyEffects.Altar(new[] { healthy, dying }, 0.9f));
        Assert.AreEqual(80, healthy.Hp);
        Assert.AreEqual(1, dying.Hp);
    }

    [Test]
    public void LaFogataReviveYLlena()
    {
        var down = Unit(true);
        down.TakeDamage(500);
        PartyEffects.Bonfire(new[] { down });
        Assert.AreEqual(100, down.Hp);
    }

    [Test]
    public void AlTerminarLaPeleaSeBorranEstadosPeroNoLaVida()
    {
        var hero = Unit(true);
        var enemy = Unit(false);
        var poison = new Ability { target = TargetKind.OneEnemy, effect = EffectKind.Poison, amount = 4, duration = 3, cooldown = 2 };
        var c = new Combat(new[] { hero }, new[] { enemy }, () => 0.5f);
        c.Use(enemy, poison, hero);
        c.Use(hero, poison, enemy);
        int hp = hero.Hp;

        hero.EndBattle();

        Assert.AreEqual(hp, hero.Hp);
        Assert.AreEqual(0, hero.PoisonTurns);
        Assert.IsTrue(c.CanUse(hero, poison));
    }

    [Test]
    public void ConPocaAntorchaLosEnemigosPeganMas()
    {
        Assert.AreEqual(10, Damage(Unit(false), Unit(true), 1.30f));
        Assert.AreEqual(8, Damage(Unit(true), Unit(false), 1.30f));
    }
}
