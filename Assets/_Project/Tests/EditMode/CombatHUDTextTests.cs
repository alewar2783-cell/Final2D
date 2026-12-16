using System.Collections.Generic;
using System.Linq;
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

public class CombatHUDFeedbackTests
{
    private static Combatant Unit(bool hero = true, int resist = 0)
        => new Combatant("Bicho", hero, new Stats { maxHp = 30, stunResist = resist }, new List<Ability>
        {
            new Ability { id = "a", displayName = "Uno", target = TargetKind.OneEnemy, cooldown = 2 },
            new Ability { id = "b", displayName = "Dos", target = TargetKind.OneEnemy },
        });

    [Test]
    public void LosEstadosSonEnlacesParaPoderMostrarSuAyuda()
    {
        var c = Unit();
        c.StunTurns = 1;
        StringAssert.Contains("<link=\"Stun\">", CombatHUD.StatusLine(c));
    }

    [Test]
    public void LaAyudaDeCadaEstadoDiceQueHaceYCuantoDura()
    {
        var c = Unit();
        c.PoisonTurns = 3; c.PoisonDamage = 4;
        c.MarkRounds = 2;
        c.BuffRounds = 1; c.BuffPercent = 25;
        StringAssert.Contains("4 de vida", CombatHUD.StatusTooltip(c, "Poison"));
        StringAssert.Contains("3 turnos", CombatHUD.StatusTooltip(c, "Poison"));
        StringAssert.Contains("25%", CombatHUD.StatusTooltip(c, "Mark"));
        StringAssert.Contains("2 rondas", CombatHUD.StatusTooltip(c, "Mark"));
        StringAssert.Contains("+25%", CombatHUD.StatusTooltip(c, "Buff"));
        StringAssert.Contains("1 acción", CombatHUD.StatusTooltip(c, "Buff"));
        Assert.AreEqual(string.Empty, CombatHUD.StatusTooltip(c, "Inexistente"));
    }

    [Test]
    public void LaRecargaDiceCuantoFaltaOQueEstaLista()
    {
        var c = Unit();
        var skill = c.Abilities[0];
        StringAssert.Contains("Lista para usar", CombatHUD.CooldownLine(c, skill));

        c.Cooldowns[skill] = 2;
        StringAssert.Contains("faltan 2 turnos", CombatHUD.CooldownLine(c, skill));
        c.Cooldowns[skill] = 1;
        StringAssert.Contains("falta 1 turno", CombatHUD.CooldownLine(c, skill));

        StringAssert.Contains("no tiene recarga", CombatHUD.CooldownLine(c, c.Abilities[1]));
    }

    [Test]
    public void LaFichaDelEnemigoMuestraSoloLasHabilidadesQueYaUso()
    {
        Bestiary.Clear();
        var enemy = Unit(false, 40);
        string before = CombatHUD.InspectBody(enemy);
        StringAssert.Contains("???", before);
        StringAssert.DoesNotContain("Uno", before);
        StringAssert.Contains("Aturdir 40%", before);

        Bestiary.Learn("Bicho", "a");
        string after = CombatHUD.InspectBody(enemy);
        StringAssert.Contains("Uno", after);
        StringAssert.Contains("???", after);   // «Dos» todavía no la usó
        Bestiary.Clear();
    }

    [Test]
    public void NuevaPartidaOlvidaLoQueSeVio()
    {
        Bestiary.Learn("Bicho", "a");
        Bestiary.Clear();
        Assert.IsFalse(Bestiary.Knows("Bicho", "a"));
    }
}

public class ResistTests
{
    private static Combat Fight(int stunResist, float roll)
    {
        var stun = new Ability { id = "s", displayName = "Aturdir", target = TargetKind.OneEnemy, damageMultiplier = 1f, effect = EffectKind.Stun, duration = 1 };
        var hero = new Combatant("H", true, new Stats { maxHp = 50, accuracy = 100, damageMin = 1, damageMax = 1 }, new List<Ability> { stun });
        var enemy = new Combatant("E", false, new Stats { maxHp = 50, stunResist = stunResist, damageMin = 1, damageMax = 1 }, new List<Ability> { stun });
        var queue = new Queue<float>(new[] { 0f, 0f, 0.99f, roll });
        return new Combat(new[] { hero }, new[] { enemy }, () => queue.Count > 0 ? queue.Dequeue() : 0.5f);
    }

    [Test]
    public void SinResistenciaElEstadoSiempreEntra()
    {
        var combat = Fight(0, 0f);
        var hit = combat.Use(combat.Heroes[0], combat.Heroes[0].Abilities[0], combat.Enemies[0]).Single();
        Assert.IsFalse(hit.Resisted);
        Assert.AreEqual(1, combat.Enemies[0].StunTurns);
    }

    [Test]
    public void ConResistenciaYTiradaBajaElEstadoNoEntraPeroElDanioSi()
    {
        var combat = Fight(100, 0.0f);
        var hit = combat.Use(combat.Heroes[0], combat.Heroes[0].Abilities[0], combat.Enemies[0]).Single();
        Assert.IsTrue(hit.Resisted);
        Assert.AreEqual(0, combat.Enemies[0].StunTurns);
        Assert.Greater(hit.Damage, 0);
    }
}
