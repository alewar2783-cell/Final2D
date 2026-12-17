using System;

/// <summary>Estadísticas base de un combatiente.</summary>
[Serializable]
public class Stats
{
    public int maxHp = 1;
    public int speed;
    public int accuracy = 100;
    public int crit;
    public int damageMin;
    public int damageMax;
    public int protection;

    [UnityEngine.Tooltip("Probabilidad (0 a 100) de resistir el veneno.")]
    public int poisonResist;
    [UnityEngine.Tooltip("Probabilidad (0 a 100) de resistir el aturdimiento.")]
    public int stunResist;
    [UnityEngine.Tooltip("Probabilidad (0 a 100) de resistir la marca.")]
    public int markResist;
}
