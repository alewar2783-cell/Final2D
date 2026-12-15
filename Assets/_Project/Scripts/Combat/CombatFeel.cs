using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Cuentas puras de la sensación de golpe: retroceso, temblor, pausa de impacto y apilado de números.
/// No toca escena ni tiempo: así se puede probar en EditMode.
/// </summary>
public static class CombatFeel
{
    /// <summary>
    /// Forma del retroceso entre 0 y 1: sale rápido hasta 1 en <paramref name="outPart"/> del tiempo
    /// y vuelve suave a 0 al final.
    /// </summary>
    public static float Recoil(float t, float outPart = 0.18f)
    {
        t = Mathf.Clamp01(t);
        outPart = Mathf.Clamp(outPart, 0.01f, 0.99f);
        if (t < outPart)
        {
            float u = 1f - t / outPart;
            return 1f - u * u;
        }
        return 1f - Mathf.SmoothStep(0f, 1f, (t - outPart) / (1f - outPart));
    }

    /// <summary>Cuánto tiembla la cámara (trauma 0 a 1) según la parte de la vida que quitó el golpe.</summary>
    public static float ShakeTrauma(int damage, int maxHp, bool crit, bool kill,
        float min, float max, float critBonus, float killBonus)
    {
        if (damage <= 0) return 0f;
        // Un golpe que quita un tercio de la vida ya es el temblor máximo.
        float share = maxHp > 0 ? Mathf.Clamp01(damage / (maxHp * 0.35f)) : 1f;
        float trauma = Mathf.Lerp(min, max, share);
        if (crit) trauma += critBonus;
        if (kill) trauma += killBonus;
        return Mathf.Clamp01(trauma);
    }

    /// <summary>Duración de la pausa de impacto: más larga en críticos y golpes que matan.</summary>
    public static float HitStop(bool anyDamage, bool crit, bool kill,
        float baseTime, float critMultiplier, float killBonus)
    {
        if (!anyDamage) return 0f;
        float time = baseTime * (crit ? critMultiplier : 1f);
        if (kill) time += killBonus;
        return Mathf.Max(0f, time);
    }

    /// <summary>El primer lugar libre de la pila de números de un personaje (0, 1, 2…).</summary>
    public static int FirstFreeSlot(ICollection<int> used)
    {
        int slot = 0;
        while (used.Contains(slot)) slot++;
        return slot;
    }

    /// <summary>Desplazamiento en el canvas del número que ocupa el lugar <paramref name="slot"/>.</summary>
    public static Vector2 SlotOffset(int slot, float spacingY, float spacingX)
    {
        // Sube de a un renglón y alterna izquierda y derecha para no taparse.
        float side = slot == 0 ? 0f : (slot % 2 == 1 ? 1f : -1f);
        return new Vector2(side * spacingX, slot * spacingY);
    }

    /// <summary>
    /// Espera antes de la próxima acción: un poco más si alguien cayó, para que se vea la muerte.
    /// </summary>
    public static float PauseAfterAction(bool someoneDied, float baseDelay, float deathDelay)
        => Mathf.Max(0f, someoneDied ? Mathf.Max(baseDelay, deathDelay) : baseDelay);
}
