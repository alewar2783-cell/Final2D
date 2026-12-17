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
    [Tooltip("Duración del fundido del marcador al pasar a otra casilla (sale y entra).")]
    [SerializeField] private float _markerFade = 0.2f;
    [Tooltip("Cuánto se agranda el marcador al aparecer en la casilla nueva.")]
    [SerializeField] private float _markerPop = 1.25f;
    [Tooltip("Respiración del marcador quieto: alfa mínimo.")]
    [SerializeField, Range(0f, 1f)] private float _markerPulseMin = 0.65f;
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
    private int _markerSlot = -1;
    private CanvasGroup _markerGroup;
    private Coroutine _markerRoutine;
    private bool _markerMoving;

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
    private void OnDisable()
    {
        _message.text = string.Empty;
        _markerMoving = false;
        _markerRoutine = null;
        if (_markerGroup != null && _markerSlot >= 0)
        {
            _mapMarker.localPosition = _mapSlots[_markerSlot].localPosition;
            _mapMarker.localScale = Vector3.one;
        }
    }

    public static string ZoneName(int zone) => zone == 0 ? "Bosque" : zone == 1 ? "Bosque Profundo" : "Cripta";

    public void Show(LevelProgress progress, LevelPoint usable, IReadOnlyList<Combatant> heroes)
    {
        SetExploring(true);
        _zone.text = ZoneName(progress.Zone);
        _torch.text = _torchNumberOnly ? $"{Mathf.CeilToInt(progress.Torch)}" : $"Antorcha {Mathf.CeilToInt(progress.Torch)}";
        _torchBar.localScale = new Vector3(progress.Torch / 100f, 1f, 1f);
        if (_mapSlots != null && _mapSlots.Length > 1 && _mapSlotX != null && _mapSlotX.Length == _mapSlots.Length)
            ShowMarkerAt(CurrentSlot(progress.Position));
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

    /// <summary>La casilla en la que está el grupo: la última a la que llegó.</summary>
    private int CurrentSlot(float x)
    {
        int slot = 0;
        for (int i = 0; i < _mapSlots.Length && i < _mapSlotX.Length; i++)
            if (x >= _mapSlotX[i] - _revealMargin) slot = i;
        return slot;
    }

    // El marcador no se desliza entre casillas: se apaga, cambia de casilla y aparece con un pequeño golpe.
    private void ShowMarkerAt(int slot)
    {
        if (slot == _markerSlot) return;
        if (_markerGroup == null)
        {
            _markerGroup = _mapMarker.GetComponent<CanvasGroup>();
            if (_markerGroup == null) _markerGroup = _mapMarker.gameObject.AddComponent<CanvasGroup>();
            _markerGroup.blocksRaycasts = false;
            _markerGroup.interactable = false;
        }
        bool first = _markerSlot < 0;
        _markerSlot = slot;
        if (_markerRoutine != null) StopCoroutine(_markerRoutine);
        if (!isActiveAndEnabled)
        {
            _mapMarker.localPosition = _mapSlots[slot].localPosition;
            _markerGroup.alpha = 1f;
            _mapMarker.localScale = Vector3.one;
            _markerMoving = false;
            return;
        }
        _markerRoutine = StartCoroutine(MoveMarker(_mapSlots[slot].localPosition, first));
    }

    private IEnumerator MoveMarker(Vector3 target, bool first)
    {
        _markerMoving = true;
        float fade = Mathf.Max(0.01f, _markerFade);
        if (!first)
        {
            float from = _markerGroup.alpha;
            for (float t = 0f; t < fade; t += Time.unscaledDeltaTime)
            {
                _markerGroup.alpha = Mathf.Lerp(from, 0f, t / fade);
                yield return null;
            }
        }
        _markerGroup.alpha = 0f;
        _mapMarker.localPosition = target;
        float inTime = fade * 1.6f;
        for (float t = 0f; t < inTime; t += Time.unscaledDeltaTime)
        {
            float k = t / inTime;
            _markerGroup.alpha = Mathf.SmoothStep(0f, 1f, k);
            // Arranca más grande y se asienta (ease out).
            float e = 1f - (1f - k) * (1f - k);
            _mapMarker.localScale = Vector3.one * Mathf.Lerp(_markerPop, 1f, e);
            yield return null;
        }
        _markerGroup.alpha = 1f;
        _mapMarker.localScale = Vector3.one;
        _markerMoving = false;
        _markerRoutine = null;
    }

    // Quieto, el marcador respira despacio para que se note sin distraer.
    private void Update()
    {
        if (_markerGroup == null || _markerMoving) return;
        float k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.4f);
        _markerGroup.alpha = Mathf.Lerp(_markerPulseMin, 1f, k);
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
