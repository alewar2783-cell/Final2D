using UnityEngine;

/// <summary>Ficha editable de un héroe o enemigo.</summary>
[CreateAssetMenu(menuName = "Combate/Combatiente")]
public class CombatantData : ScriptableObject
{
    public string displayName;
    public Stats stats = new Stats();
    public AbilityData[] abilities;

    [Tooltip("Cómo se ve al aparecer en una pelea (solo enemigos).")]
    public CombatantView prefab;

    [Tooltip("Estado de reposo del Animator.")]
    public string idleState;

    [Tooltip("Estado del Animator al recibir daño. Si el rig no lo tiene, retrocede por código.")]
    public string hurtState = "Danio";

    [Tooltip("Estado del Animator al caer. Si el rig no lo tiene, se queda quieto en la última pose.")]
    public string deathState = "Muerte";
}
