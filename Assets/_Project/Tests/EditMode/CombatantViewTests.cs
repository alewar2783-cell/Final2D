using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public class CombatantViewTests
{
    [Test]
    public void LaPosicionMandaSobreLosClipsQueMuevenLaRaiz()
    {
        var go = new GameObject("heroe");
        var view = go.AddComponent<CombatantView>();
        view.Position = new Vector3(1f, 2f, 3f);

        // Lo que hace un clip con la posición de la raíz grabada.
        go.transform.localPosition = new Vector3(-9f, -5f, 7f);
        typeof(CombatantView).GetMethod("LateUpdate", BindingFlags.NonPublic | BindingFlags.Instance)
            ?.Invoke(view, null);

        Assert.AreEqual(new Vector3(1f, 2f, 3f), go.transform.localPosition);
        Object.DestroyImmediate(go);
    }
}
