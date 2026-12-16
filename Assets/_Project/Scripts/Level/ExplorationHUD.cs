using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Interfaz del recorrido: zona, antorcha, mapa, vida del grupo y objeto cercano.</summary>
public class ExplorationHUD : MonoBehaviour
{
    [Header("Objeto cercano")]
    [SerializeField] private Button _interact;
    [SerializeField] private TMP_Text _interactLabel;

    [Header("Estado")]
    [SerializeField] private TMP_Text _zone;
    [SerializeField] private TMP_Text _torch;
    [SerializeField] private RectTransform _torchBar;
    [SerializeField] private TMP_Text _party;
    [SerializeField] private TMP_Text _message;

    [Header("Mapa (una posición por zona)")]
    [SerializeField] private RectTransform _mapMarker;
    [SerializeField] private Vector2[] _mapPositions;

    [Header("Mapa por casillas (opcional: si está, reemplaza las posiciones por zona)")]
    [Tooltip("Casillas del minimapa, en el orden del recorrido.")]
    [SerializeField] private RectTransform[] _mapSlots;
    [Tooltip("Posición en el mundo (x) de cada casilla.")]
    [SerializeField] private float[] _mapSlotX;
    [Tooltip("Si está, la antorcha muestra solo el número.")]
    [SerializeField] private bool _torchNumberOnly;

    private Coroutine _messageRoutine;

    public event Action Interact;

    private void Awake() => _interact.onClick.AddListener(() => Interact?.Invoke());

    // Al pausar se corta la corrutina: el mensaje no debe quedar colgado.
    private void OnDisable() => _message.text = string.Empty;

    public static string ZoneName(int zone) => zone == 0 ? "Bosque" : zone == 1 ? "Bosque Profundo" : "Cripta";

    public void Show(LevelProgress progress, LevelPoint usable, IReadOnlyList<Combatant> heroes)
    {
        SetExploring(true);
        _zone.text = ZoneName(progress.Zone);
        _torch.text = _torchNumberOnly ? $"{Mathf.CeilToInt(progress.Torch)}" : $"Antorcha {Mathf.CeilToInt(progress.Torch)}";
        _torchBar.localScale = new Vector3(progress.Torch / 100f, 1f, 1f);
        if (_mapSlots != null && _mapSlots.Length > 1 && _mapSlotX != null && _mapSlotX.Length == _mapSlots.Length)
            _mapMarker.localPosition = MapPosition(progress.Position);
        else
            _mapMarker.anchoredPosition = _mapPositions[progress.Zone];
        _party.text = string.Join("     ", heroes.Select(h =>
            h.IsAlive ? $"{h.Name} {h.Hp}/{h.Stats.maxHp}" : $"{h.Name} caído"));

        _interact.gameObject.SetActive(usable != null);
        if (usable != null)
            _interactLabel.text = "E · " + (usable.kind == PointKind.Chest ? "Abrir cofre"
                : usable.kind == PointKind.Altar ? "Usar altar" : "Encender fogata");
    }

    /// <summary>Ubica el marcador entre las casillas según cuánto avanzó el grupo.</summary>
    private Vector2 MapPosition(float x)
    {
        // Posición local: las casillas y el marcador comparten el mismo padre.
        Vector2 P(int i) => _mapSlots[i].localPosition;
        // Antes de la primera casilla: entra desde el pasillo de la izquierda.
        if (x <= _mapSlotX[0])
        {
            Vector2 start = P(0) - (P(1) - P(0)) * 0.5f;
            return Vector2.Lerp(start, P(0), _mapSlotX[0] > 0f ? x / _mapSlotX[0] : 1f);
        }
        for (int i = 1; i < _mapSlots.Length; i++)
            if (x <= _mapSlotX[i])
                return Vector2.Lerp(P(i - 1), P(i), Mathf.InverseLerp(_mapSlotX[i - 1], _mapSlotX[i], x));
        return P(_mapSlots.Length - 1);
    }

    /// <summary>Oculta lo que no va durante una pelea.</summary>
    public void SetExploring(bool exploring)
    {
        _party.gameObject.SetActive(exploring);
        _zone.gameObject.SetActive(exploring);
        if (!exploring) _interact.gameObject.SetActive(false);
    }

    public void Announce(string text)
    {
        if (_messageRoutine != null) StopCoroutine(_messageRoutine);
        _messageRoutine = StartCoroutine(Message(text));
    }

    private IEnumerator Message(string text)
    {
        _message.text = text;
        yield return new WaitForSeconds(2.5f);
        _message.text = string.Empty;
    }
}
