using System.IO;
using NUnit.Framework;

public class SaveSystemTests
{
    private string _original;
    private string _path;

    private readonly LevelPoint _chest = new LevelPoint { id = "cofre", kind = PointKind.Chest, x = 25 };

    [SetUp]
    public void UsarRutaTemporal()
    {
        _original = SaveSystem.FilePath;
        _path = Path.Combine(Path.GetTempPath(), "partida_test.json");
        SaveSystem.FilePath = _path;
        File.Delete(_path);
    }

    [TearDown]
    public void Restaurar()
    {
        File.Delete(_path);
        SaveSystem.FilePath = _original;
    }

    private LevelProgress Progress() => new LevelProgress(new[] { _chest }, 140f, new[] { 0f, 40f, 100f });

    private static Combatant Hero()
        => new Combatant("h", true, new Stats { maxHp = 40 }, new Ability[0]);

    private static SaveFile File1() => new SaveFile
    {
        current = new LevelSnapshot { position = 55, furthest = 60, torch = 70, resolved = new[] { "cofre" }, heroHp = new[] { 12, 0 } },
        checkpoint = new LevelSnapshot { position = 40, furthest = 40, torch = 80, resolved = new string[0], heroHp = new[] { 40, 55 } },
    };

    [Test]
    public void GuardarYCargarDevuelveLoMismo()
    {
        SaveSystem.Write(File1());
        var loaded = SaveSystem.Load();
        Assert.AreEqual(55f, loaded.current.position);
        CollectionAssert.AreEqual(new[] { 12, 0 }, loaded.current.heroHp);
        Assert.AreEqual(40f, loaded.checkpoint.position);
    }

    [Test]
    public void GuardarEncimaReemplazaLaPartida()
    {
        SaveSystem.Write(File1());
        var second = File1();
        second.current.position = 90;
        SaveSystem.Write(second);
        Assert.AreEqual(90f, SaveSystem.Load().current.position);
    }

    [Test]
    public void SinArchivoDevuelveNull() => Assert.IsNull(SaveSystem.Load());

    [TestCase("")]
    [TestCase("{ roto")]
    [TestCase("{}")]
    public void ArchivoDanadoDevuelveNull(string text)
    {
        File.WriteAllText(_path, text);
        Assert.IsNull(SaveSystem.Load());
    }

    [Test]
    public void EscribirEnRutaImposibleNoRompe()
    {
        File.WriteAllText(_path, "x");
        SaveSystem.FilePath = Path.Combine(_path, "dentro_de_un_archivo.json");
        Assert.DoesNotThrow(() => SaveSystem.Write(File1()));
    }

    [Test]
    public void BorrarSinArchivoNoRompe() => Assert.DoesNotThrow(SaveSystem.Delete);

    [Test]
    public void RestaurarRecuperaElRecorrido()
    {
        var heroes = new[] { Hero(), Hero() };
        var progress = Progress();
        progress.Restore(File1().current, heroes);

        Assert.AreEqual(55f, progress.Position);
        Assert.AreEqual(70f, progress.Torch);
        Assert.IsTrue(progress.IsResolved(_chest));
        Assert.AreEqual(12, heroes[0].Hp);
        Assert.IsFalse(heroes[1].IsAlive);

        // Volver a pisar terreno conocido no gasta antorcha.
        progress.Move(5);
        Assert.AreEqual(70f, progress.Torch);
    }

    [Test]
    public void CapturarYRestaurarIncluyeElAltar()
    {
        var heroes = new[] { Hero() };
        PartyEffects.Altar(heroes, 0f);
        var snapshot = Progress().Capture(heroes);

        var restored = new[] { Hero() };
        Progress().Restore(snapshot, restored);

        Assert.AreEqual(20, restored[0].DamageBonusPercent);
    }

    [Test]
    public void UnPuntoDesconocidoSeIgnora()
    {
        var snapshot = File1().current;
        snapshot.resolved = new[] { "ya_no_existe" };
        var progress = Progress();
        Assert.DoesNotThrow(() => progress.Restore(snapshot, new[] { Hero() }));
        Assert.IsFalse(progress.IsResolved(_chest));
    }
}
