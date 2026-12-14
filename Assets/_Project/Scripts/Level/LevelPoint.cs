using System;

public enum PointKind { Fight, Chest, Altar, Bonfire, Boss }

/// <summary>Algo que pasa en una posición del nivel.</summary>
[Serializable]
public class LevelPoint
{
    public string id;
    public PointKind kind;
    public float x;
    public CombatantData[] enemies;

    public bool IsFight => kind == PointKind.Fight || kind == PointKind.Boss;
}
