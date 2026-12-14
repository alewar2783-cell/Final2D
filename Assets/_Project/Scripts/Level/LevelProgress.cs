using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>Estado del recorrido: posición, lo resuelto, antorcha y zona.</summary>
public class LevelProgress
{
    private const float TORCH_PER_UNIT = 0.5f;

    private readonly IReadOnlyList<LevelPoint> _points;
    private readonly float _length;
    private readonly float[] _zoneStarts;
    private readonly HashSet<LevelPoint> _resolved = new HashSet<LevelPoint>();

    public float Position { get; private set; }
    public float Furthest { get; private set; }
    public float Torch { get; private set; } = 100f;

    public LevelProgress(IReadOnlyList<LevelPoint> points, float length, float[] zoneStarts)
    {
        _points = points;
        _length = length;
        _zoneStarts = zoneStarts;
    }

    public int Zone => ZoneAt(Position);

    public int ZoneAt(float x) => Math.Max(0, Array.FindLastIndex(_zoneStarts, start => x >= start));

    public float EnemyDamageMultiplier => Torch < 25f ? 1.30f : Torch < 50f ? 1.15f : 1f;

    public bool IsResolved(LevelPoint point) => _resolved.Contains(point);

    public void Resolve(LevelPoint point) => _resolved.Add(point);

    public void AddTorch(float amount) => Torch = Math.Max(0f, Math.Min(100f, Torch + amount));

    /// <summary>Avanza o retrocede. Devuelve la pelea que frena el paso, si hay.</summary>
    public LevelPoint Move(float delta)
    {
        float target = Math.Max(0f, Math.Min(_length, Position + delta));
        LevelPoint fight = null;

        if (delta > 0f)
        {
            fight = _points
                .Where(p => p.IsFight && !_resolved.Contains(p) && p.x >= Position && p.x <= target)
                .OrderBy(p => p.x)
                .FirstOrDefault();
            if (fight != null) target = fight.x;
        }

        // La antorcha solo baja al pisar terreno nuevo.
        if (target > Furthest)
        {
            AddTorch(-(target - Furthest) * TORCH_PER_UNIT);
            Furthest = target;
        }

        Position = target;
        return fight;
    }

    public LevelSnapshot Capture(IReadOnlyList<Combatant> heroes) => new LevelSnapshot
    {
        position = Position,
        furthest = Furthest,
        torch = Torch,
        resolved = _resolved.Select(p => p.id).ToArray(),
        heroHp = heroes.Select(h => h.Hp).ToArray(),
        damageBonus = heroes.Count > 0 ? heroes.Max(h => h.DamageBonusPercent) : 0,
    };

    public void Restore(LevelSnapshot snapshot, IReadOnlyList<Combatant> heroes)
    {
        Position = Math.Max(0f, Math.Min(_length, snapshot.position));
        Furthest = Math.Max(Position, Math.Min(_length, snapshot.furthest));
        Torch = Math.Max(0f, Math.Min(100f, snapshot.torch));

        _resolved.Clear();
        var ids = snapshot.resolved ?? new string[0];
        foreach (var point in _points.Where(p => ids.Contains(p.id))) _resolved.Add(point);

        for (int i = 0; i < heroes.Count && i < snapshot.heroHp.Length; i++)
        {
            heroes[i].SetHp(snapshot.heroHp[i]);
            heroes[i].DamageBonusPercent = snapshot.damageBonus;
        }
    }

    /// <summary>Objeto sin usar al alcance, o null.</summary>
    public LevelPoint Usable(float range) => _points.FirstOrDefault(p =>
        !p.IsFight && !_resolved.Contains(p) && Math.Abs(p.x - Position) <= range);
}
