using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

public class CombatHUDPausedTests
{
    [Test]
    public void PrepararLaPeleaConElPanelOcultoNoFalla()
    {
        var root = new GameObject("canvas", typeof(Canvas));
        var panel = new GameObject("panel", typeof(RectTransform));
        panel.transform.SetParent(root.transform);
        var hud = new GameObject("hud", typeof(RectTransform)).AddComponent<CombatHUD>();
        hud.transform.SetParent(panel.transform);
        Set(hud, "_targets", new Button[0]);
        Set(hud, "_bars", new RectTransform[0]);
        panel.SetActive(false); // como en la pausa

        Assert.DoesNotThrow(() => hud.Bind(new List<CombatantView>(), new List<Combatant>(), null));
        Object.DestroyImmediate(root);
    }

    private static void Set(CombatHUD hud, string field, object value)
        => typeof(CombatHUD).GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(hud, value);
}
