using System;
using System.Collections.Generic;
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

    // Todo lo de abajo es opcional: si no está asignado, el HUD funciona como antes.
    [Header("Panel de abajo (arte del HUD)")]
    [SerializeField] private Image _portrait;
    [SerializeField] private TMP_Text _subtitle;
    [SerializeField] private RectTransform _hpFill;
    [SerializeField] private TMP_Text _status;
    [Tooltip("Daño, Precisión, Crítico, Protección y Velocidad, en ese orden.")]
    [SerializeField] private TMP_Text[] _statValues;
    [SerializeField] private TMP_Text _abilityName;
    [SerializeField] private TMP_Text _abilityTarget;
    [SerializeField] private Image _targetPortrait;
    [SerializeField] private Image[] _skillIcons;
    [SerializeField] private GameObject[] _skillSelected;
    [Tooltip("Arte que solo se ve en las peleas (placa de ronda, caja de estadísticas).")]
    [SerializeField] private GameObject[] _combatOnly;

    [Header("Aros bajo los personajes")]
    [Tooltip("Un aro por zona de clic: se ve cuando el personaje es un objetivo válido.")]
    [SerializeField] private GameObject[] _targetRings;
    [Tooltip("Cuánto más ancho que el personaje es el aro del turno.")]
    [SerializeField] private float _ringWidth = 1.15f;
    [Tooltip("Distancia de la barra de vida debajo de los pies, en píxeles del canvas.")]
    [SerializeField] private float _barGap = 14f;
    [Tooltip("Altura mínima de las barras de vida sobre el borde inferior, en píxeles del canvas (para que no tapen el panel). 0 = sin límite.")]
    [SerializeField] private float _barMinY = 0f;

    private Combatant _actor;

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
                if (index >= _combatants.Count) return;
                ShowTarget(on ? index : -1);
                TargetHovered?.Invoke(_combatants[index], on);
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
        foreach (var item in new Component[] { _portrait, _subtitle, _hpFill, _status, _abilityName, _abilityTarget, _targetPortrait })
            if (item != null) SetPanelPart(item, fighting);
        if (_statValues != null) foreach (var t in _statValues) if (t != null) t.gameObject.SetActive(fighting);
        if (_hpFill != null && _hpFill.parent != null) _hpFill.parent.gameObject.SetActive(fighting);
        if (_combatOnly != null) foreach (var go in _combatOnly) if (go != null) go.SetActive(fighting);

        if (fighting) return;
        foreach (var bar in _bars) bar.gameObject.SetActive(false);
        foreach (var target in _targets) target.gameObject.SetActive(false);
        _turnMarker.gameObject.SetActive(false);
        _camera = null;
        _turnIndex = -1;
        _actor = null;
    }

    // El retrato del objetivo solo se prende cuando hay un objetivo con retrato.
    private static void SetPanelPart(Component item, bool on)
    {
        if (item is Image image && item != null && image.sprite == null) on = false;
        item.gameObject.SetActive(on);
    }

    private CombatantData DataOf(Combatant c)
    {
        int i = _combatants.IndexOf(c);
        return i >= 0 && i < _views.Count && _views[i] != null ? _views[i].Data : null;
    }

    private void ShowTarget(int index)
    {
        if (_targetPortrait == null && _abilityTarget == null) return;
        var c = index >= 0 && index < _combatants.Count ? _combatants[index] : null;
        bool valid = c != null && _targets[index].interactable;
        if (_abilityTarget != null) _abilityTarget.text = valid ? $"Objetivo: {c.Name}" : string.Empty;
        if (_targetPortrait != null)
        {
            var sprite = valid ? DataOf(c)?.portrait : null;
            _targetPortrait.sprite = sprite;
            _targetPortrait.gameObject.SetActive(sprite != null);
        }
    }

    /// <summary>Texto corto de qué hace una habilidad, para el bloque de información.</summary>
    public static string Describe(Ability a)
    {
        string target = a.target switch
        {
            TargetKind.OneEnemy => "un enemigo",
            TargetKind.AllEnemies => "todos los enemigos",
            TargetKind.OneAlly => "un aliado",
            TargetKind.AllAllies => "todo el grupo",
            _ => "sí mismo",
        };
        var parts = new List<string>();
        if (a.IsHostile) parts.Add($"Daño a {target}" + (Math.Abs(a.damageMultiplier - 1f) > 0.01f ? $" (x{a.damageMultiplier:0.##})" : string.Empty));
        string effect = a.effect switch
        {
            EffectKind.Poison => $"Veneno {a.amount} por {a.duration} turnos",
            EffectKind.Stun => "Aturde",
            EffectKind.Buff => $"+{a.amount}% de daño por {a.duration} rondas",
            EffectKind.Guard => "Guardia: recibe los golpes del grupo",
            EffectKind.Mark => $"Marca la presa por {a.duration} rondas",
            EffectKind.Heal => $"Cura {a.amount} a {target}",
            _ => null,
        };
        if (effect != null) parts.Add(effect);
        if (a.accuracyModifier != 0) parts.Add($"Precisión {(a.accuracyModifier > 0 ? "+" : "")}{a.accuracyModifier}");
        parts.Add(a.cooldown > 0 ? $"Recarga {a.cooldown}" : "Sin recarga");
        return string.Join("  ·  ", parts);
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
            float minY = _barMinY * GetComponentInParent<Canvas>().rootCanvas.scaleFactor;
            Place(_bars[i], new Vector2(rect.center.x, Mathf.Max(rect.yMin, minY)));
            _bars[i].anchoredPosition += Vector2.down * _barGap;
        }
        PlaceMarker();
    }

    private void PlaceMarker()
    {
        if (_turnIndex < 0) return;
        var target = (RectTransform)_targets[_turnIndex].transform;
        if (_targetRings != null && _targetRings.Length > 0)
        {
            // Con arte de aros: el del turno va en el piso, bajo los pies.
            float w = target.sizeDelta.x * _ringWidth;
            _turnMarker.sizeDelta = new Vector2(w, w * 0.4f);
            _turnMarker.localPosition = target.localPosition + Vector3.down * (target.sizeDelta.y / 2f);
        }
        else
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
        _actor = actor;
        var data = DataOf(actor);
        ShowPanel(actor, data);

        for (int i = 0; i < _skillButtons.Length; i++)
        {
            bool exists = actor.IsHero && i < actor.Abilities.Count;
            _skillButtons[i].interactable = exists && combat.CanUse(actor, actor.Abilities[i]);

            var icon = _skillIcons != null && i < _skillIcons.Length ? _skillIcons[i] : null;
            Sprite sprite = exists && data != null && i < data.abilities.Length ? data.abilities[i].icon : null;
            if (icon != null)
            {
                icon.sprite = sprite;
                icon.enabled = sprite != null;
            }
            // Con icono basta el número de tecla; sin icono, el nombre como antes.
            _skillButtons[i].GetComponentInChildren<TMP_Text>().text = !exists ? string.Empty
                : sprite != null ? $"{i + 1}" : $"{i + 1}\n{actor.Abilities[i].displayName}";
            if (_skillSelected != null && i < _skillSelected.Length && _skillSelected[i] != null)
                _skillSelected[i].SetActive(false);
        }

        int index = _combatants.IndexOf(actor);
        _turnMarker.gameObject.SetActive(index >= 0);
        _turnIndex = index;
        PlaceMarker();
    }

    public void ShowSelection(Ability ability, IReadOnlyList<Combatant> targets)
    {
        if (_abilityName != null)
        {
            // Con el bloque de información, el nombre va arriba y la descripción debajo.
            _abilityName.text = ability.displayName;
            _info.text = Describe(ability);
            if (_abilityTarget != null) _abilityTarget.text = "Elegí un objetivo";
        }
        else
            _info.text = $"{ability.displayName}: elegí un objetivo";

        if (_skillSelected != null && _actor != null)
            for (int i = 0; i < _skillSelected.Length; i++)
                if (_skillSelected[i] != null)
                    _skillSelected[i].SetActive(i < _actor.Abilities.Count && _actor.Abilities[i] == ability);
        Highlight(targets);
    }

    // Retrato, nombre, vida y estadísticas del que actúa.
    private void ShowPanel(Combatant actor, CombatantData data)
    {
        if (_portrait != null)
        {
            _portrait.sprite = data != null ? data.portrait : null;
            _portrait.gameObject.SetActive(_portrait.sprite != null);
        }
        if (_subtitle != null) _subtitle.text = data != null && !string.IsNullOrEmpty(data.subtitle) ? data.subtitle
            : actor.IsHero ? "Héroe" : "Enemigo";
        if (_statValues != null && _statValues.Length >= 5)
        {
            var s = actor.Stats;
            _statValues[0].text = $"{s.damageMin} – {s.damageMax}";
            _statValues[1].text = $"{s.accuracy} %";
            _statValues[2].text = $"{s.crit} %";
            _statValues[3].text = $"{s.protection}";
            _statValues[4].text = $"{s.speed}";
        }
        if (_abilityName != null) _abilityName.text = actor.IsHero ? "Tu turno" : $"Turno de {actor.Name}";
        if (_abilityTarget != null) _abilityTarget.text = string.Empty;
        if (_targetPortrait != null) _targetPortrait.gameObject.SetActive(false);
        ShowHp(actor);
    }

    private void ShowHp(Combatant c)
    {
        if (_hpFill != null) _hpFill.anchorMax = new Vector2((float)c.Hp / c.Stats.maxHp, 1f);
        if (_status != null)
        {
            string st = StatusLine(c);
            _status.text = st.Length > 0 ? st : "Sin estados";
        }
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
            if (_targetRings != null && i < _targetRings.Length && _targetRings[i] != null)
                _targetRings[i].SetActive(on);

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
        if (_actor != null)
        {
            _hp.text = $"{_actor.Hp}/{_actor.Stats.maxHp}";
            ShowHp(_actor);
        }
    }

    public void ClearTurn()
    {
        foreach (var button in _skillButtons) button.interactable = false;
        _turnMarker.gameObject.SetActive(false);
        _info.text = string.Empty;
        if (_abilityTarget != null) _abilityTarget.text = string.Empty;
        if (_skillSelected != null) foreach (var s in _skillSelected) if (s != null) s.SetActive(false);
        Highlight(null);
    }

    // Cada estado con su color, separados por una barra vertical gris.
    private const string StatusSeparator = " <color=#8A8A8A>|</color> ";

    private static string Tag(string text, string hex) => $"<color=#{hex}>{text}</color>";

    /// <summary>Estados activos en una línea, cada uno de su color y separados por «|».</summary>
    public static string StatusLine(Combatant c)
    {
        if (!c.IsAlive) return "Caído";
        var parts = new List<string>();
        if (c.PoisonTurns > 0) parts.Add(Tag("Veneno", "8FD14F"));
        if (c.StunTurns > 0) parts.Add(Tag("Aturdido", "F2D24B"));
        if (c.MarkRounds > 0) parts.Add(Tag("Marcado", "E5584F"));
        if (c.BuffRounds > 0) parts.Add(Tag("Mejorado", "F29A3C"));
        if (c.Guarding) parts.Add(Tag("Guardia", "6FB7E9"));
        return string.Join(StatusSeparator, parts);
    }

    private static string Statuses(Combatant c)
    {
        string line = StatusLine(c);
        return line.Length > 0 ? "\n" + line : string.Empty;
    }
}
