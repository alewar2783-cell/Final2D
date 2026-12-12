/// <summary>Qué hace la tecla Esc en cada momento.</summary>
public enum EscAction { None, CloseOverlay, Pause, Resume }

/// <summary>Lógica pura de navegación de menús, sin dependencias de escena.</summary>
public static class MenuNavigation
{
    public static EscAction Resolve(GameManager.GameState state, bool overlayOpen)
    {
        // Una ventana abierta siempre se cierra primero.
        if (overlayOpen) return EscAction.CloseOverlay;

        switch (state)
        {
            case GameManager.GameState.Playing: return EscAction.Pause;
            case GameManager.GameState.Pause:   return EscAction.Resume;
            default:                            return EscAction.None;
        }
    }
}
