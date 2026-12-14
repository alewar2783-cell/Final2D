using System.IO;
using NUnit.Framework;
using UnityEngine;

public class ContinueTests
{
    private string _original;
    private string _path;
    private GameObject _go;
    private GameManager _manager;

    [SetUp]
    public void Preparar()
    {
        _original = SaveSystem.FilePath;
        _path = Path.Combine(Path.GetTempPath(), "partida_continuar_test.json");
        SaveSystem.FilePath = _path;
        File.Delete(_path);
        _go = new GameObject("gm");
        _manager = _go.AddComponent<GameManager>();
    }

    [TearDown]
    public void Limpiar()
    {
        Object.DestroyImmediate(_go);
        File.Delete(_path);
        SaveSystem.FilePath = _original;
    }

    [Test]
    public void SinNadaNoHayProgreso() => Assert.IsFalse(_manager.HasProgress);

    [Test]
    public void HayProgresoConPartidaGuardada()
    {
        var snapshot = new LevelSnapshot { heroHp = new[] { 1 } };
        SaveSystem.Write(new SaveFile { current = snapshot, checkpoint = snapshot });
        Assert.IsTrue(_manager.HasProgress);
    }

    [Test]
    public void ArchivoDanadoNoCuentaComoProgreso()
    {
        File.WriteAllText(_path, "{ roto");
        Assert.IsFalse(_manager.HasProgress);
    }
}
