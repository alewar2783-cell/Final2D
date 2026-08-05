// [MOCKUP] Simplified PlayerDeathHandler — PlayerController3D and namespace removed.
// This version compiles cleanly without any external dependencies.
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(HealthComponent))]
public sealed class PlayerDeathHandler : MonoBehaviour
{
    private HealthComponent _health;
    private Animator _animator;

    private void Awake()
    {
        _health   = GetComponent<HealthComponent>();
        _animator = GetComponentInChildren<Animator>();
    }

    private void OnEnable()  => _health.OnDied += HandlePlayerDied;
    private void OnDisable() => _health.OnDied -= HandlePlayerDied;

    private void HandlePlayerDied()
    {
        Debug.Log("[PlayerDeathHandler] Jugador muerto. Iniciando secuencia...");

        if (_animator != null)
            _animator.SetTrigger("Death");

        StartCoroutine(DeathSequenceRoutine());
    }

    private IEnumerator DeathSequenceRoutine()
    {
        // Optional: fade screen to black before showing Game Over.
        // if (UI_ScreenFader.Instance != null) UI_ScreenFader.Instance.FadeTo(1f, 1.5f);

        yield return new WaitForSeconds(2f);

        if (GameManager.Instance != null)
            GameManager.Instance.ChangeState(GameManager.GameState.GameOver);
    }
}