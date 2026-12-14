using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Recorre los turnos de la pelea y une las reglas con la pantalla.</summary>
public class CombatController : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private CombatHUD _hud;
    [SerializeField] private CombatFeedback _feedback;
    [SerializeField] private Camera _camera;

    [Header("Ritmo")]
    [SerializeField] private float _enemyDelay = 0.6f;

    private Combat _combat;
    private readonly Dictionary<Combatant, CombatantView> _views = new Dictionary<Combatant, CombatantView>();

    private Combatant _actor;
    private Ability _selected;
    private Combatant _target;
    private bool _waiting;

    public static bool AcceptsInput(GameManager.GameState state, bool waitingForPlayer)
        => waitingForPlayer && state == GameManager.GameState.Playing;

    private static bool IsPlaying =>
        GameManager.Instance != null && GameManager.Instance.CurrentState == GameManager.GameState.Playing;

    private bool CanAct =>
        GameManager.Instance != null && AcceptsInput(GameManager.Instance.CurrentState, _waiting);

    // Fuera de una pelea no se muestra nada de combate.
    private void Start() => _hud.SetFighting(false);

    private void OnEnable()
    {
        _hud.SkillChosen += SelectSkill;
        _hud.TargetChosen += SelectTarget;
    }

    private void OnDisable()
    {
        _hud.SkillChosen -= SelectSkill;
        _hud.TargetChosen -= SelectTarget;
    }

    public CombatOutcome LastOutcome { get; private set; }

    public static Combatant CreateCombatant(CombatantData data, bool isHero)
        => new Combatant(data.displayName, isHero, data.stats, data.abilities.Select(a => a.ability).ToList());

    /// <summary>Resuelve una pelea completa. No cambia el estado del juego.</summary>
    public IEnumerator Fight(IReadOnlyList<Combatant> heroes, IReadOnlyList<CombatantView> heroViews,
        IReadOnlyList<CombatantView> enemyViews, float enemyDamageMultiplier)
    {
        _views.Clear();
        for (int i = 0; i < heroes.Count; i++) _views[heroes[i]] = heroViews[i];

        var enemies = new List<Combatant>();
        foreach (var view in enemyViews)
        {
            var enemy = CreateCombatant(view.Data, false);
            enemies.Add(enemy);
            _views[enemy] = view;
        }

        _combat = new Combat(heroes, enemies, () => Mathf.Min(Random.value, 0.999999f), enemyDamageMultiplier);
        _combat.PoisonTicked += ShowPoison;
        _combat.TurnSkipped += ShowStunned;

        var all = heroes.Concat(enemies).ToList();
        _hud.SetFighting(true);
        _hud.Bind(all.Select(c => _views[c]).ToList(), all, _camera);
        _hud.ClearTurn();
        _hud.Refresh(_combat);

        yield return Run();

        LastOutcome = _combat.Outcome;
        _hud.SetFighting(false);
    }

    private IEnumerator Run()
    {
        while (true)
        {
            yield return new WaitUntil(() => IsPlaying);

            _actor = _combat.NextActor();
            SyncViews();
            if (_actor == null) break;

            _hud.ShowTurn(_actor, _combat);
            Ability ability;
            Combatant target;

            if (_actor.IsHero)
            {
                _selected = null;
                _target = null;
                _waiting = true;
                yield return new WaitUntil(() => _target != null);
                ability = _selected;
                target = _target;
            }
            else
            {
                yield return new WaitForSeconds(_enemyDelay);
                yield return new WaitUntil(() => IsPlaying);
                (ability, target) = EnemyAI.Choose(_combat, _actor);
            }

            var hits = _combat.Use(_actor, ability, target);
            _hud.ClearTurn();

            var targets = hits.Select(h => _views[h.Target]).ToList();
            yield return _feedback.Play(_views[_actor], targets, hits, StateFor(_actor, ability), _hud);
            SyncViews();
        }

        _hud.ClearTurn();
        yield return new WaitForSeconds(0.8f);
    }

    private string StateFor(Combatant actor, Ability ability)
        => _views[actor].Data.abilities.First(a => a.ability == ability).animationState;

    private void SyncViews()
    {
        foreach (var pair in _views) pair.Value.SetDown(!pair.Key.IsAlive);
        _hud.Refresh(_combat);
    }

    private void ShowPoison(Combatant target, int damage)
        => _feedback.ShowNumber(_views[target], _hud, damage.ToString(), new Color(0.6f, 0.9f, 0.2f), 50f);

    private void ShowStunned(Combatant target)
        => _feedback.ShowNumber(_views[target], _hud, "Aturdido", new Color(0.6f, 0.8f, 1f), 50f);

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null || !CanAct) return;

        var keys = new[] { keyboard.digit1Key, keyboard.digit2Key, keyboard.digit3Key,
                           keyboard.digit4Key, keyboard.digit5Key, keyboard.digit6Key };
        for (int i = 0; i < keys.Length; i++)
            if (keys[i].wasPressedThisFrame) SelectSkill(i);
    }

    private void SelectSkill(int index)
    {
        if (!CanAct || index >= _actor.Abilities.Count) return;
        var ability = _actor.Abilities[index];
        if (!_combat.CanUse(_actor, ability)) return;

        _selected = ability;
        _hud.ShowSelection(ability, _combat.ValidTargets(_actor, ability));
    }

    private void SelectTarget(Combatant target)
    {
        if (!CanAct || _selected == null) return;
        if (!_combat.ValidTargets(_actor, _selected).Contains(target)) return;

        _waiting = false;
        _target = target;
    }
}
