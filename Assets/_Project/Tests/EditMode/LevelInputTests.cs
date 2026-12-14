using NUnit.Framework;

public class LevelInputTests
{
    [TestCase(GameManager.GameState.Playing, false, true)]
    [TestCase(GameManager.GameState.Playing, true, false)]
    [TestCase(GameManager.GameState.Pause, false, false)]
    [TestCase(GameManager.GameState.MainMenu, false, false)]
    public void CanWalk_SoloJugandoYSinPelea(GameManager.GameState state, bool busy, bool expected)
        => Assert.AreEqual(expected, LevelController.CanWalk(state, busy));
}
