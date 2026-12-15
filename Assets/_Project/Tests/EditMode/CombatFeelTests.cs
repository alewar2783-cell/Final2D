using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class CombatFeelTests
{
    [Test]
    public void ElRetrocesoSaleLlegaAlTopeYVuelve()
    {
        Assert.AreEqual(0f, CombatFeel.Recoil(0f), 1e-4f);
        Assert.AreEqual(1f, CombatFeel.Recoil(0.18f), 1e-4f);
        Assert.AreEqual(0f, CombatFeel.Recoil(1f), 1e-4f);
        Assert.Greater(CombatFeel.Recoil(0.1f), 0.5f, "sale rápido");
    }

    [Test]
    public void ElTemblorCreceConElDanioYConCriticoOMuerte()
    {
        float chico = CombatFeel.ShakeTrauma(2, 100, false, false, 0.25f, 0.65f, 0.25f, 0.15f);
        float grande = CombatFeel.ShakeTrauma(30, 100, false, false, 0.25f, 0.65f, 0.25f, 0.15f);
        float critico = CombatFeel.ShakeTrauma(30, 100, true, false, 0.25f, 0.65f, 0.25f, 0.15f);
        float mortal = CombatFeel.ShakeTrauma(30, 100, true, true, 0.25f, 0.65f, 0.25f, 0.15f);

        Assert.Less(chico, grande);
        Assert.Less(grande, critico);
        Assert.LessOrEqual(critico, mortal);
        Assert.LessOrEqual(mortal, 1f);
        Assert.AreEqual(0f, CombatFeel.ShakeTrauma(0, 100, true, true, 0.25f, 0.65f, 0.25f, 0.15f));
    }

    [Test]
    public void LaPausaDeImpactoEsMasLargaEnCriticoYNoHayEnUnFallo()
    {
        float normal = CombatFeel.HitStop(true, false, false, 0.09f, 2f, 0.06f);
        float critico = CombatFeel.HitStop(true, true, false, 0.09f, 2f, 0.06f);
        float mortal = CombatFeel.HitStop(true, true, true, 0.09f, 2f, 0.06f);

        Assert.AreEqual(0.09f, normal, 1e-5f);
        Assert.AreEqual(0.18f, critico, 1e-5f);
        Assert.AreEqual(0.24f, mortal, 1e-5f);
        Assert.AreEqual(0f, CombatFeel.HitStop(false, true, true, 0.09f, 2f, 0.06f));
    }

    [Test]
    public void LosNumerosOcupanElPrimerLugarLibreDeLaPila()
    {
        var used = new HashSet<int>();
        Assert.AreEqual(0, CombatFeel.FirstFreeSlot(used));
        used.Add(0);
        used.Add(1);
        Assert.AreEqual(2, CombatFeel.FirstFreeSlot(used));
        used.Remove(0);
        Assert.AreEqual(0, CombatFeel.FirstFreeSlot(used));
    }

    [Test]
    public void LosNumerosApiladosNoSeSuperponen()
    {
        var a = CombatFeel.SlotOffset(0, 58f, 45f);
        var b = CombatFeel.SlotOffset(1, 58f, 45f);
        var c = CombatFeel.SlotOffset(2, 58f, 45f);

        Assert.AreEqual(Vector2.zero, a);
        Assert.Greater(b.y, a.y);
        Assert.Greater(c.y, b.y);
        Assert.AreEqual(-b.x, c.x, 1e-5f, "alternan de lado");
    }

    [Test]
    public void SiAlguienCayoLaPausaEsMasLarga()
    {
        Assert.AreEqual(0.35f, CombatFeel.PauseAfterAction(false, 0.35f, 0.9f), 1e-5f);
        Assert.AreEqual(0.9f, CombatFeel.PauseAfterAction(true, 0.35f, 0.9f), 1e-5f);
    }
}
