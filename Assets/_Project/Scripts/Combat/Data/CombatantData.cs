using UnityEngine;

/// <summary>Ficha editable de un héroe o enemigo.</summary>
[CreateAssetMenu(menuName = "Combate/Combatiente")]
public class CombatantData : ScriptableObject
{
    public string displayName;
    public Stats stats = new Stats();
    public AbilityData[] abilities;

    [Tooltip("Estado de reposo del Animator.")]
    public string idleState;
}
