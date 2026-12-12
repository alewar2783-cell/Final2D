using NUnit.Framework;

public class MenuNavigationTests
{
    [TestCase(GameManager.GameState.Playing,  false, EscAction.Pause)]
    [TestCase(GameManager.GameState.Pause,    false, EscAction.Resume)]
    [TestCase(GameManager.GameState.Pause,    true,  EscAction.CloseOverlay)]
    [TestCase(GameManager.GameState.MainMenu, true,  EscAction.CloseOverlay)]
    [TestCase(GameManager.GameState.MainMenu, false, EscAction.None)]
    [TestCase(GameManager.GameState.GameOver, false, EscAction.None)]
    [TestCase(GameManager.GameState.Victory,  false, EscAction.None)]
    public void Resolve_DevuelveLaAccion(GameManager.GameState state, bool overlay, EscAction expected)
        => Assert.AreEqual(expected, MenuNavigation.Resolve(state, overlay));
}
