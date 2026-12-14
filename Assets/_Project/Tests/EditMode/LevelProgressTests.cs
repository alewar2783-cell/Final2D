using NUnit.Framework;

public class LevelProgressTests
{
    private readonly LevelPoint _chest = new LevelPoint { id = "cofre", kind = PointKind.Chest, x = 25 };
    private readonly LevelPoint _fight = new LevelPoint { id = "pelea", kind = PointKind.Fight, x = 55 };

    private LevelProgress New() => new LevelProgress(new[] { _chest, _fight }, 140f, new[] { 0f, 40f, 100f });

    [Test]
    public void NoPasaDelInicioNiDelFinal()
    {
        var p = new LevelProgress(new LevelPoint[0], 140f, new[] { 0f });
        p.Move(-10);
        Assert.AreEqual(0f, p.Position);
        p.Move(500);
        Assert.AreEqual(140f, p.Position);
    }

    [Test]
    public void LaPeleaFrenaEnSuPuntoYResueltaYaNo()
    {
        var p = New();
        Assert.AreSame(_fight, p.Move(60));
        Assert.AreEqual(55f, p.Position);

        p.Resolve(_fight);
        Assert.IsNull(p.Move(5));
        Assert.AreEqual(60f, p.Position);
    }

    [Test]
    public void LaAntorchaSoloBajaEnTerrenoNuevo()
    {
        var p = New();
        p.Move(20);
        Assert.AreEqual(90f, p.Torch);
        p.Move(-20);
        p.Move(20);
        Assert.AreEqual(90f, p.Torch);
    }

    [TestCase(-40, 1f)]
    [TestCase(-51, 1.15f)]
    [TestCase(-76, 1.30f)]
    public void MultiplicadorPorAntorcha(int change, float expected)
    {
        var p = New();
        p.AddTorch(change);
        Assert.AreEqual(expected, p.EnemyDamageMultiplier);
    }

    [Test]
    public void LaAntorchaNoPasaDeCien()
    {
        var p = New();
        p.AddTorch(25);
        Assert.AreEqual(100f, p.Torch);
    }

    [Test]
    public void ZonaSegunPosicion()
    {
        var p = new LevelProgress(new LevelPoint[0], 140f, new[] { 0f, 40f, 100f });
        p.Move(39);
        Assert.AreEqual(0, p.Zone);
        p.Move(1);
        Assert.AreEqual(1, p.Zone);
        p.Move(60);
        Assert.AreEqual(2, p.Zone);
    }

    [Test]
    public void UsableSoloCercaYSinResolver()
    {
        var p = New();
        p.Move(21);
        Assert.IsNull(p.Usable(3));
        p.Move(2);
        Assert.AreSame(_chest, p.Usable(3));
        p.Resolve(_chest);
        Assert.IsNull(p.Usable(3));
    }
}
