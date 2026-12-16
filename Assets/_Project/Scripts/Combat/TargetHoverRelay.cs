using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Avisa cuando el mouse entra o sale de una zona de clic de objetivo. CombatHUD lo agrega solo.</summary>
public class TargetHoverRelay : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public event Action<bool> Hovered;

    /// <summary>Se hizo clic, aunque el botón esté desactivado (el Button no avisa en ese caso).</summary>
    public event Action Clicked;

    public void OnPointerClick(PointerEventData eventData) => Clicked?.Invoke();

    /// <summary>¿El mouse está encima ahora?</summary>
    public bool IsHovered { get; private set; }

    public void OnPointerEnter(PointerEventData eventData)
    {
        IsHovered = true;
        Hovered?.Invoke(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        IsHovered = false;
        Hovered?.Invoke(false);
    }

    private void OnDisable()
    {
        if (!IsHovered) return;
        IsHovered = false;
        Hovered?.Invoke(false);
    }
}
