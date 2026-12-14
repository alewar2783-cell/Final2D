using UnityEngine;

/// <summary>Ficha editable de una habilidad.</summary>
[CreateAssetMenu(menuName = "Combate/Habilidad")]
public class AbilityData : ScriptableObject
{
    [Header("Reglas")]
    public Ability ability = new Ability();

    [Header("Presentación")]
    public Sprite icon;
    [Tooltip("Estado del Animator que se reproduce al usarla. Si no existe, no cambia de clip.")]
    public string animationState;
}
