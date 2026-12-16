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

    [Header("Casillas sin descubrir")]
    [Tooltip("Color de la casilla mientras el grupo no llegó (se ve el «?»).")]
    [SerializeField] private Color _unknownColor = new Color(0.1f, 0.09f, 0.09f, 1f);
    [SerializeField] private Color _questionColor = new Color(0.82f, 0.68f, 0.38f, 1f);
    [Tooltip("Cuánto antes de llegar a la casilla se descubre, en unidades del mundo.")]
    [SerializeField] private float _revealMargin = 3f;

    private Coroutine _messageRoutine;
    private Image[] _slotImages;
    private Color[] _slotColors;
    private TMP_Text[] _slotQuestions;
    private bool[] _slotRevealed;

    public event Action Interact;

    private void Awake()
    {
        _interact.onClick.AddListener(() => Interact?.Invoke());
        BuildQuestionMarks();
    }

    // A cada casilla se le agrega un «?» por código; el arte de la casilla queda como está.
    private void BuildQuestionMarks()
    {
        if (_mapSlots == null || _mapSlots.Length == 0) return;
        int n = _mapSlots.Length;
        _slotImages = new Image[n];
        _slotColors = new Color[n];
        _slotQuestions = new TMP_Text[n];
        _slotRevealed = new bool[n];
        for (int i = 0; i < n; i++) _slotRevealed[i] = true;   // fuerza el primer repintado
        for (int i = 0; i < n; i++)
        {
            if (_mapSlots[i] == null) continue;
            _slotImages[i] = _mapSlots[i].GetComponent<Image>();
            if (_slotImages[i] != null) _slotColors[i] = _slotImages[i].color;

            var go = new GameObject("Incognita", typeof(RectTransform));
            go.transform.SetParent(_mapSlots[i], false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var text = go.AddComponent<TextMeshProUGUI>();
            text.text = "?";
            text.alignment = TextAlignmentOptions.Center;
            text.fontStyle = FontStyles.Bold;
            text.enableAutoSizing = true;
            text.fontSizeMin = 10;
            text.fontSizeMax = 70;
            text.color = _questionColor;
            text.raycastTarget = false;
            _slotQuestions[i] = text;
        }
    }

    /// <summary>Qué casillas ya se descubrieron según lo más lejos que llegó el grupo.</summary>
    private void UpdateSlots(float furthest)
    {
        if (_slotQuestions == null) return;
        for (int i = 0; i < _mapSlots.Length && i < _mapSlotX.Length; i++)
        {
            bool known = furthest >= _mapSlotX[i] - _revealMargin;
            if (_slotRevealed[i] == known && _slotQuestions[i] != null && _slotQuestions[i].gameObject.activeSelf == !known) continue;
            _slotRevealed[i] = known;
            if (_slotQuestions[i] != null) _slotQuestions[i].gameObject.SetActive(!known);
            if (_slotImages[i] != null) _slotImages[i].color = known ? _slotColors[i] : _unknownColor;
        }
    }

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
        UpdateSlots(progress.Furthest);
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
