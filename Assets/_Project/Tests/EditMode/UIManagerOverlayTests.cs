using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class UIManagerOverlayTests
{
    private GameObject _root;
    private UIManager _ui;
    private GameObject _pause;

    [SetUp]
    public void SetUp()
    {
        _root = new GameObject("ui");
        _ui = _root.AddComponent<UIManager>();
        _pause = Panel("pausePanel");
        Panel("tutorialPanel").SetActive(false);
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(_root);

    [Test]
    public void ConUnaVentanaAbierta_LosBotonesTapadosNoResponden()
    {
        _ui.OnTutorialClicked();
        Assert.IsFalse(_pause.GetComponent<CanvasGroup>().interactable);

        _ui.OnCloseTutorialClicked();
        Assert.IsTrue(_pause.GetComponent<CanvasGroup>().interactable);
    }

    private GameObject Panel(string field)
    {
        var panel = new GameObject(field);
        panel.transform.SetParent(_root.transform);
        typeof(UIManager).GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(_ui, panel);
        return panel;
    }
}
