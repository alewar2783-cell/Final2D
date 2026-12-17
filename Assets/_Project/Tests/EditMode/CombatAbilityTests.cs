using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

public class CombatAbilityTests
{
    private readonly Queue<float> _rolls = new Queue<float>();
    private Ability _golpe, _garra;
    private Combatant _hero, _other, _enemy;

    private static Ability Skill(TargetKind target, float mult = 1f, EffectKind effect = EffectKind.None,
        int amount = 0, int duration = 0, int cooldown = 0)
        => new Ability { target = target, damageMultiplier = mult, effect = effect, amount = amount, duration = duration, cooldown = cooldown };

    private static Combatant Unit(bool hero, int speed, int protection = 0, params Ability[] abilities)
        => new Combatant("u", hero, new Stats { maxHp = 100, speed = speed, accuracy = 90, crit = 10,
            damageMin = 8, damageMax = 12, protection = protection }, abilities);

    [SetUp]
    public void SetUp()
    {
        _rolls.Clear();
        _golpe = Skill(TargetKind.OneEnemy);
        _garra = Skill(TargetKind.OneEnemy);
    }

    private Combat Fight(int enemyProtection = 0)
    {
        _hero = Unit(true, 6);
        _other = Unit(true, 5);
        _enemy = Unit(false, 4, enemyProtection, _garra);
        return new Combat(new[] { _hero, _other }, new[] { _enemy }, () => _rolls.Count > 0 ? _rolls.Dequeue() : 0.99f);
    }

    private void Rolls(params float[] values)
    {
        foreach (var v in values) _rolls.Enqueue(v);
    }

    [TestCase(0, 8)]
    [TestCase(10, 7)]
    public void DanoConProteccion(int protection, int expected)
    {
        var c = Fight(protection);
        Rolls(0f, 0f, 0.99f);
        var hit = c.Use(_hero, _golpe, _enemy).Single();
        Assert.AreEqual(expected, hit.Damage);
        Assert.AreEqual(100 - expected, _enemy.Hp);
    }

    [Test]
    public void CriticoMultiplicaPorUnoYMedio()
    {
        var c = Fight();
        Rolls(0f, 0.99f, 0f);
        var hit = c.Use(_hero, _golpe, _enemy).Single();
        Assert.IsTrue(hit.Crit);
        Assert.AreEqual(18, hit.Damage);
    }

    [Test]
    public void FallarNoHaceDano()
    {
        var c = Fight();
        Rolls(0.95f);
        var hit = c.Use(_hero, _golpe, _enemy).Single();
        Assert.IsTrue(hit.Missed);
        Assert.AreEqual(100, _enemy.Hp);
    }

    [Test]
    public void MarcadoRecibeUnCuartoMas()
    {
        var c = Fight();
        c.Use(_hero, Skill(TargetKind.OneEnemy, 0f, EffectKind.Mark, duration: 3), _enemy);
        Rolls(0f, 0f, 0.99f);
        Assert.AreEqual(10, c.Use(_other, _golpe, _enemy).Single().Damage);
    }

    [Test]
    public void EnGuardiaRecibeLaMitadYAtraeLaGarra()
    {
        var c = Fight();
        c.Use(_other, Skill(TargetKind.Self, effect: EffectKind.Guard, duration: 1), _other);
        Rolls(0f, 0f, 0.99f);
        var hit = c.Use(_enemy, _garra, _hero).Single();
        Assert.AreSame(_other, hit.Target);
        Assert.AreEqual(4, hit.Damage);
    }

    [Test]
    public void LaGuardiaDuraHastaElProximoTurnoDelGuardian()
    {
        var c = Fight();
        Assert.AreSame(_hero, c.NextActor());
        Assert.AreSame(_other, c.NextActor());
        c.Use(_other, Skill(TargetKind.Self, effect: EffectKind.Guard, duration: 1), _other);
        Assert.AreSame(_enemy, c.NextActor());
        Assert.IsTrue(_other.Guarding);
        c.NextActor();
        Assert.IsTrue(_other.Guarding, "sigue en la ronda siguiente");
        c.NextActor();
        Assert.IsFalse(_other.Guarding);
    }

    [Test]
    public void VenenoDanaTresTurnos()
    {
        var c = Fight();
        Rolls(0f, 0f, 0.99f);
        c.Use(_hero, Skill(TargetKind.OneEnemy, 0.3f, EffectKind.Poison, amount: 4, duration: 3), _enemy);
        int hp = _enemy.Hp;
        for (int i = 0; i < 30; i++) c.NextActor();
        Assert.AreEqual(hp - 12, _enemy.Hp);
    }

    [Test]
    public void AturdidoPierdeExactamenteUnTurno()
    {
        var c = Fight();
        Rolls(0f, 0f, 0.99f);
        c.Use(_hero, Skill(TargetKind.OneEnemy, 0.8f, EffectKind.Stun, duration: 1), _enemy);
        var order = Enumerable.Range(0, 5).Select(_ => c.NextActor()).ToArray();
        CollectionAssert.AreEqual(new[] { _hero, _other, _hero, _other, _enemy }, order);
    }

    [Test]
    public void LaEsperaBloqueaNTurnosPropios()
    {
        var c = Fight();
        var skill = Skill(TargetKind.Self, effect: EffectKind.Heal, amount: 10, cooldown: 2);
        Assert.AreSame(_hero, c.NextActor());
        c.Use(_hero, skill, _hero);
        var usable = new List<bool>();
        while (usable.Count < 3)
            if (c.NextActor() == _hero) usable.Add(c.CanUse(_hero, skill));
        CollectionAssert.AreEqual(new[] { false, false, true }, usable);
    }

    [Test]
    public void VendajeNoPasaElMaximoNiApuntaACaidos()
    {
        var c = Fight();
        var vendaje = Skill(TargetKind.OneAlly, effect: EffectKind.Heal, amount: 30);
        _other.TakeDamage(10);
        Assert.AreEqual(10, c.Use(_hero, vendaje, _other).Single().Healed);
        _other.TakeDamage(1000);
        CollectionAssert.DoesNotContain(c.ValidTargets(_hero, vendaje).ToList(), _other);
    }

    [Test]
    public void GritoSubeElDanoDeLosAliados()
    {
        var c = Fight();
        c.Use(_hero, Skill(TargetKind.AllAllies, effect: EffectKind.Buff, amount: 25, duration: 2), _hero);
        Rolls(0f, 0f, 0.99f);
        Assert.AreEqual(10, c.Use(_other, _golpe, _enemy).Single().Damage);
    }

    [Test]
    public void VenenoQueMataAlUltimoEnemigoEsVictoria()
    {
        var c = Fight();
        Rolls(0f, 0f, 0.99f);
        c.Use(_hero, Skill(TargetKind.OneEnemy, 0.3f, EffectKind.Poison, amount: 500, duration: 3), _enemy);
        for (int i = 0; i < 5 && c.NextActor() != null; i++) { }
        Assert.AreEqual(CombatOutcome.Victory, c.Outcome);
        Assert.IsNull(c.NextActor());
    }

    [Test]
    public void LaIAUsaElBarridoSoloSiEstaDisponibleYLaTiradaEsBaja()
    {
        var barrido = Skill(TargetKind.AllEnemies, 0.6f, cooldown: 2);
        var hero = Unit(true, 1);
        var demon = Unit(false, 9, 0, _garra, barrido);
        var c = new Combat(new[] { hero }, new[] { demon }, () => _rolls.Count > 0 ? _rolls.Dequeue() : 0.99f);

        Rolls(0.2f);
        Assert.AreSame(barrido, EnemyAI.Choose(c, demon).ability);
        Rolls(0.8f, 0f);
        var choice = EnemyAI.Choose(c, demon);
        Assert.AreSame(_garra, choice.ability);
        Assert.AreSame(hero, choice.target);
    }

    [Test]
    public void LaIAAtacaAunqueSuUnicoAtaqueAturdaYTodosYaEstenAturdidos()
    {
        var stunner = Skill(TargetKind.OneEnemy, 1f, EffectKind.Stun, duration: 1);
        var hero = Unit(true, 1);
        var foe = Unit(false, 9, 0, stunner);
        var c = new Combat(new[] { hero }, new[] { foe }, () => _rolls.Count > 0 ? _rolls.Dequeue() : 0.99f);
        c.Use(foe, stunner, hero);   // el héroe ya está aturdido

        var choice = EnemyAI.Choose(c, foe);
        Assert.AreSame(stunner, choice.ability);
        Assert.AreSame(hero, choice.target);
    }
}
