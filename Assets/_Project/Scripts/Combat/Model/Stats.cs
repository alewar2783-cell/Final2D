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
}
