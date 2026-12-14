using System;

public enum TargetKind { OneEnemy, AllEnemies, OneAlly, Self, AllAllies }

public enum EffectKind { None, Poison, Stun, Buff, Guard, Mark, Heal }

/// <summary>Reglas de una habilidad. "Enemigos" y "aliados" son relativos a quien la usa.</summary>
[Serializable]
public class Ability
{
    public string id;
    public string displayName;
    public TargetKind target;
    public float damageMultiplier = 1f;
    public int accuracyModifier;
    public EffectKind effect;
    public int amount;
    public int duration;
    public int cooldown;

    public bool IsHostile => target == TargetKind.OneEnemy || target == TargetKind.AllEnemies;
}
