using NUnit.Framework;

public class UITutorialTests
{
    [TestCase(-1, 3, 0)]
    [TestCase(1, 3, 1)]
    [TestCase(3, 3, 2)]
    [TestCase(0, 0, 0)]
    public void ClampPage_QuedaDentroDelRango(int page, int count, int expected)
        => Assert.AreEqual(expected, UI_Tutorial.ClampPage(page, count));
}
