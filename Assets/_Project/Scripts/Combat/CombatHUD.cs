using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Pantalla de la pelea: habilidades, vidas, turno y selección de objetivo.</summary>
public class CombatHUD : MonoBehaviour
{
    [Header("Habilidades")]
    [SerializeField] private Button[] _skillButtons;

    [Header("Ficha del que actúa")]
    [SerializeField] private TMP_Text _name;
    [SerializeField] private TMP_Text _hp;
    [SerializeField] private TMP_Text _stats;
    [SerializeField] private TMP_Text _info;
    [SerializeField] private TMP_Text _round;

    [Header("Sobre cada personaje (héroes y después enemigos)")]
    [SerializeField] private RectTransform[] _bars;
    [SerializeField] private RectTransform[] _barFills;
    [SerializeField] private TMP_Text[] _barTexts;
    [SerializeField] private Button[] _targets;
    [SerializeField] private RectTransform _turnMarker;

    private readonly List<Combatant> _combatants = new List<Combatant>();
    private readonly List<CombatantView> _views = new List<CombatantView>();
    private readonly List<Bounds> _bounds = new List<Bounds>();
    private Camera _camera;
    private Vector3 _screen;
    private int _turnIndex = -1;

    public event Action<int> SkillChosen;
    public event Action<Combatant> TargetChosen;

    /// <summary>El mouse entró (true) o salió (false) de la zona de un personaje.</summary>
    public event Action<Combatant, bool> TargetHovered;

    private TargetHoverRelay[] _hoverRelays;

    private void Awake()
    {
        for (int i = 0; i < _skillButtons.Length; i++)
        {
            int index = i;
            _skillButtons[i].onClick.AddListener(() => SkillChosen?.Invoke(index));
        }

        _hoverRelays = new TargetHoverRelay[_targets.Length];
        for (int i = 0; i < _targets.Length; i++)
        {
            int index = i;
            _targets[i].onClick.AddListener(() =>
            {
                if (index < _combatants.Count) TargetChosen?.Invoke(_combatants[index]);
            });

            // Se agrega por código si la zona de clic no lo tiene.
            var relay = _targets[i].GetComponent<TargetHoverRelay>();
            if (relay == null) relay = _targets[i].gameObject.AddComponent<TargetHoverRelay>();
            relay.Hovered += on =>
            {
                if (index < _combatants.Count) TargetHovered?.Invoke(_combatants[index], on);
            };
            _hoverRelays[i] = relay;
        }
    }

    /// <summary>Muestra u oculta todo lo que es propio de la pelea.</summary>
    public void SetFighting(bool fighting)
    {
        foreach (var button in _skillButtons) button.gameObject.SetActive(fighting);
        foreach (var item in new Component[] { _name, _hp, _stats, _info, _round })
            item.gameObject.SetActive(fighting);

        if (fighting) return;
        foreach (var bar in _bars) bar.gameObject.SetActive(false);
        foreach (var target in _targets) target.gameObject.SetActive(false);
        _turnMarker.gameObject.SetActive(false);
        _camera = null;
        _turnIndex = -1;
    }

    /// <summary>Coloca barras y zonas de clic sobre cada personaje.</summary>
    public void Bind(IReadOnlyList<CombatantView> views, IReadOnlyList<Combatant> combatants, Camera camera)
    {
        _views.Clear();
        _views.AddRange(views);
        _combatants.Clear();
        _combatants.AddRange(combatants);

        // Se guardan en el mundo, en reposo, para poder reubicar si cambia la ventana.
        _camera = camera;
        _bounds.Clear();
        foreach (var view in _views) _bounds.Add(view.WorldBounds());

        Layout();
        Highlight(null);
    }

    // Ancho, alto y escala del canvas: cambia al alternar pantalla completa.
    private Vector3 ScreenKey =>
        new Vector3(Screen.width, Screen.height, GetComponentInParent<Canvas>().rootCanvas.scaleFactor);

    private void LateUpdate()
    {
        if (_camera != null && ScreenKey != _screen) Layout();
    }

    private void Layout()
    {
        _screen = ScreenKey;
        for (int i = 0; i < _targets.Length; i++)
        {
            bool used = i < _views.Count;
            _targets[i].gameObject.SetActive(used);
            _bars[i].gameObject.SetActive(used);
            if (!used) continue;

            Rect rect = ScreenRect(_bounds[i], _camera);
            var target = (RectTransform)_targets[i].transform;
            Place(target, rect.center);
            target.sizeDelta = ToCanvas(rect.size);
            Place(_bars[i], new Vector2(rect.center.x, rect.yMin));
            _bars[i].anchoredPosition += Vector2.down * 14f;
        }
        PlaceMarker();
    }

    private void PlaceMarker()
    {
        if (_turnIndex < 0) return;
        var target = (RectTransform)_targets[_turnIndex].transform;
        _turnMarker.localPosition = target.localPosition + Vector3.up * (target.sizeDelta.y / 2f + 24f);
    }

    public Vector2 CanvasPosition(CombatantView view, Camera camera)
    {
        var target = (RectTransform)_targets[_views.IndexOf(view)].transform;
        return target.anchoredPosition;
    }

    private static Rect ScreenRect(Bounds b, Camera camera)
    {
        Vector2 min = camera.WorldToScreenPoint(b.min);
        Vector2 max = camera.WorldToScreenPoint(b.max);
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private Vector2 ToCanvas(Vector2 screen)
    {
        var canvas = GetComponentInParent<Canvas>().rootCanvas;
        return screen / canvas.scaleFactor;
    }

    private void Place(RectTransform item, Vector2 screenPoint)
    {
        var parent = (RectTransform)item.parent;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenPoint, null, out Vector2 local);
        item.localPosition = local;
    }

    public void ShowTurn(Combatant actor, Combat combat)
    {
        _name.text = actor.Name;
        _hp.text = $"{actor.Hp}/{actor.Stats.maxHp}";
        var s = actor.Stats;
        _stats.text = $"PREC {s.accuracy}\nCRIT {s.crit}%\nDAÑO {s.damageMin}-{s.damageMax}\nPROT {s.protection}%";
        _info.text = actor.IsHero ? "Elegí una habilidad (1 a 6)" : "Turno del enemigo";

        for (int i = 0; i < _skillButtons.Length; i++)
        {
            bool exists = actor.IsHero && i < actor.Abilities.Count;
            _skillButtons[i].interactable = exists && combat.CanUse(actor, actor.Abilities[i]);
            _skillButtons[i].GetComponentInChildren<TMP_Text>().text =
                exists ? $"{i + 1}\n{actor.Abilities[i].displayName}" : string.Empty;
        }

        int index = _combatants.IndexOf(actor);
        _turnMarker.gameObject.SetActive(index >= 0);
        _turnIndex = index;
        PlaceMarker();
    }

    public void ShowSelection(Ability ability, IReadOnlyList<Combatant> targets)
    {
        _info.text = $"{ability.displayName}: elegí un objetivo";
        Highlight(targets);
    }

    /// <summary>Deja clicables y marcados solo los objetivos válidos.</summary>
    public void Highlight(IReadOnlyList<Combatant> valid)
    {
        for (int i = 0; i < _combatants.Count; i++)
        {
            bool on = false;
            if (valid != null)
                foreach (var c in valid) on |= c == _combatants[i];

            _targets[i].interactable = on;
            _targets[i].targetGraphic.raycastTarget = on;
            _targets[i].targetGraphic.enabled = on;

            // Si el mouse ya estaba encima al elegir la habilidad, no llega un «entró»: se avisa acá.
            if (on && _hoverRelays != null && i < _hoverRelays.Length && _hoverRelays[i] != null && _hoverRelays[i].IsHovered)
                TargetHovered?.Invoke(_combatants[i], true);
        }
    }

    public void Refresh(Combat combat)
    {
        _round.text = $"Ronda {combat.Round}";
        for (int i = 0; i < _combatants.Count; i++)
        {
            var c = _combatants[i];
            _barFills[i].anchorMax = new Vector2((float)c.Hp / c.Stats.maxHp, 1f);
            _barTexts[i].text = $"{c.Hp}/{c.Stats.maxHp}{Statuses(c)}";
        }
    }

    public void ClearTurn()
    {
        foreach (var button in _skillButtons) button.interactable = false;
        _turnMarker.gameObject.SetActive(false);
        _info.text = string.Empty;
        Highlight(null);
    }

    private static string Statuses(Combatant c)
    {
        var text = new StringBuilder();
        if (!c.IsAlive) return "\nCaído";
        if (c.PoisonTurns > 0) text.Append(" Veneno");
        if (c.StunTurns > 0) text.Append(" Aturdido");
        if (c.MarkRounds > 0) text.Append(" Marcado");
        if (c.BuffRounds > 0) text.Append(" Mejorado");
        if (c.Guarding) text.Append(" Guardia");
        return text.Length > 0 ? "\n" + text.ToString().Trim() : string.Empty;
    }
}
