using NUnit.Framework;

public class CombatInputTests
{
    [TestCase(GameManager.GameState.Playing, true, true)]
    [TestCase(GameManager.GameState.Playing, false, false)]
    [TestCase(GameManager.GameState.Pause, true, false)]
    [TestCase(GameManager.GameState.MainMenu, true, false)]
    [TestCase(GameManager.GameState.Victory, true, false)]
    public void AcceptsInput_SoloJugandoYEsperandoAlJugador(GameManager.GameState state, bool waiting, bool expected)
        => Assert.AreEqual(expected, CombatController.AcceptsInput(state, waiting));
}
