using System.Collections.Generic;
using NUnit.Framework;

public class CombatHUDTextTests
{
    private static Combatant Hero(int hp = 20)
        => new Combatant("H", true, new Stats { maxHp = hp }, new List<Ability>());

    [Test]
    public void SinEstados_LineaVacia() => Assert.AreEqual(string.Empty, CombatHUD.StatusLine(Hero()));

    [Test]
    public void CaidoMuestraSoloCaido()
    {
        var hero = Hero(5);
        hero.TakeDamage(99);
        Assert.AreEqual("Caído", CombatHUD.StatusLine(hero));
    }

    [Test]
    public void DosEstados_VanSeparadosPorBarraVerticalYConColoresDistintos()
    {
        var hero = Hero();
        hero.PoisonTurns = 2;
        hero.StunTurns = 1;
        string line = CombatHUD.StatusLine(hero);

        StringAssert.Contains("|", line);
        StringAssert.Contains("<color=#8FD14F>Veneno</color>", line);
        StringAssert.Contains("<color=#F2D24B>Aturdido</color>", line);
        Assert.Less(line.IndexOf("Veneno"), line.IndexOf("Aturdido"));
    }

    [Test]
    public void UnSoloEstado_NoLlevaBarra() => Assert.IsFalse(
        CombatHUD.StatusLine(WithGuard()).Contains("|"));

    [Test]
    public void LaDescripcionDiceRecargaYNoEspera()
    {
        var ability = new Ability { target = TargetKind.OneEnemy, cooldown = 2 };
        StringAssert.Contains("Recarga 2", CombatHUD.Describe(ability));
        StringAssert.DoesNotContain("Espera", CombatHUD.Describe(ability));
        StringAssert.Contains("Sin recarga", CombatHUD.Describe(new Ability { target = TargetKind.OneEnemy }));
    }

    private static Combatant WithGuard()
    {
        var c = Hero();
        c.Guarding = true;
        return c;
    }
}
