using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Herramienta para balancear: simula el recorrido (pelea 1, altar, pelea 2, fogata, jefe) con un
/// jugador de criterio razonable y muestra cuánto gana el grupo. Los héroes salen de los assets reales;
/// los enemigos se pueden probar con variantes escritas en un archivo de texto.
/// Formato de cada línea: nombre|P|stats|habilidades|B|stats|habilidades
///   stats: vida,velocidad,precisión,crítico,dañoMin,dañoMax,protección[,resisteVeneno,resisteAturdir,resisteMarca]
///   habilidades (separadas por ;): id:objetivo:multiplicador:efecto:cantidad:duración:recarga:precisión
/// </summary>
public static class BalanceSimulator
{
    private static System.Random _rng;
    private static float Roll() => Mathf.Min((float)_rng.NextDouble(), 0.999999f);

    [MenuItem("Herramientas/Balance/Simular variantes del archivo…")]
    private static void FromMenu()
    {
        string path = EditorUtility.OpenFilePanel("Archivo de variantes", "", "txt");
        if (string.IsNullOrEmpty(path)) return;
        Debug.Log(RunFile(path, 2000));
    }

    /// <summary>Simula cada línea del archivo y devuelve una línea de resultados por variante.</summary>
    public static string RunFile(string path, int runs)
    {
        var text = new StringBuilder();
        foreach (var line in File.ReadAllLines(path).Where(l => l.Trim().Length > 0))
        {
            var f = line.Split('|');
            text.AppendLine(Simulate(f[0], f[2], f[3], f[5], f[6], runs));
        }
        return text.ToString();
    }

    private static Combatant Make(string name, string stats, string abilities)
    {
        var s = stats.Split(',').Select(int.Parse).ToArray();
        var list = new List<Ability>();
        foreach (var raw in abilities.Split(';'))
        {
            var f = raw.Split(':');
            list.Add(new Ability
            {
                id = f[0], displayName = f[0],
                target = (TargetKind)Enum.Parse(typeof(TargetKind), f[1]),
                damageMultiplier = float.Parse(f[2], CultureInfo.InvariantCulture),
                effect = (EffectKind)Enum.Parse(typeof(EffectKind), f[3]),
                amount = int.Parse(f[4]), duration = int.Parse(f[5]), cooldown = int.Parse(f[6]),
                accuracyModifier = int.Parse(f[7]),
            });
        }
        return new Combatant(name, false, new Stats
        {
            maxHp = s[0], speed = s[1], accuracy = s[2], crit = s[3],
            damageMin = s[4], damageMax = s[5], protection = s[6],
            poisonResist = s.Length > 7 ? s[7] : 0, stunResist = s.Length > 8 ? s[8] : 0, markResist = s.Length > 9 ? s[9] : 0,
        }, list);
    }

    // Criterio de un jugador razonable: cura al que está bajo, usa mejoras y aturdimientos, ataca al más débil.
    private static (Ability, Combatant) HeroChoice(Combat c, Combatant h)
    {
        var foes = c.Enemies.Where(e => e.IsAlive).ToList();
        var allies = c.Heroes.Where(x => x.IsAlive).ToList();
        var usable = h.Abilities.Where(a => c.CanUse(h, a)).ToList();
        var lowFoe = foes.OrderBy(e => e.Hp).First();
        var bigFoe = foes.OrderByDescending(e => e.Hp).First();

        foreach (var a in usable.Where(x => x.effect == EffectKind.Heal))
        {
            var candidates = a.target == TargetKind.Self ? new List<Combatant> { h } : allies;
            var low = candidates.OrderBy(x => (float)x.Hp / x.Stats.maxHp).First();
            if ((float)low.Hp / low.Stats.maxHp < 0.45f) return (a, low);
        }
        var buff = usable.FirstOrDefault(x => x.effect == EffectKind.Buff);
        if (buff != null && foes.Sum(f => f.Hp) > 40) return (buff, h);
        var stun = usable.FirstOrDefault(x => x.effect == EffectKind.Stun);
        if (stun != null && bigFoe.StunTurns == 0 && bigFoe.Hp > 20) return (stun, bigFoe);
        var aoe = usable.FirstOrDefault(x => x.target == TargetKind.AllEnemies);
        if (aoe != null && foes.Count >= 2) return (aoe, null);
        var mark = usable.FirstOrDefault(x => x.effect == EffectKind.Mark);
        if (mark != null && bigFoe.MarkRounds == 0 && bigFoe.Hp > 40) return (mark, bigFoe);
        var poison = usable.FirstOrDefault(x => x.effect == EffectKind.Poison);
        if (poison != null && bigFoe.PoisonTurns == 0 && bigFoe.Hp > 40) return (poison, bigFoe);
        var harpoon = usable.FirstOrDefault(x => x.id == "arpon");
        if (harpoon != null) return (harpoon, lowFoe);
        var basic = usable.Where(x => x.target == TargetKind.OneEnemy && x.damageMultiplier >= 1f)
            .OrderByDescending(x => x.damageMultiplier).First();
        return (basic, lowFoe);
    }

    private static bool Fight(List<Combatant> heroes, List<Combatant> enemies)
    {
        var combat = new Combat(heroes, enemies, Roll, 1f);
        for (int i = 0; i < 400; i++)
        {
            var actor = combat.NextActor();
            if (actor == null) break;
            var (ability, target) = actor.IsHero ? HeroChoice(combat, actor) : EnemyAI.Choose(combat, actor);
            combat.Use(actor, ability, target);
        }
        foreach (var h in heroes) h.EndBattle();
        return combat.Outcome == CombatOutcome.Victory;
    }

    private static string Simulate(string name, string plañideraStats, string plañideraAbilities,
        string bossStats, string bossAbilities, int runs)
    {
        var heroData = new[] { "HeroeArpon", "HeroeMangual" }
            .Select(n => AssetDatabase.LoadAssetAtPath<CombatantData>($"Assets/_Project/Data/Combatants/{n}.asset")).ToArray();
        List<Combatant> NewHeroes() => heroData.Select(d => CombatController.CreateCombatant(d, true)).ToList();
        Combatant deer() => Make("Ciervo", "45,5,80,5,5,9,0", "zarpazo:OneEnemy:1:None:0:0:0:0");
        Combatant wailer() => Make("Plañidera", plañideraStats, plañideraAbilities);
        Combatant boss() => Make("Jefe", bossStats, bossAbilities);

        _rng = new System.Random(777);
        int whole = 0, fight1 = 0, fight2 = 0, down2 = 0;
        double hp2 = 0;
        for (int i = 0; i < runs; i++)
        {
            var heroes = NewHeroes();
            if (!Fight(heroes, new List<Combatant> { deer() })) continue;
            fight1++;
            PartyEffects.Altar(heroes, Roll());
            if (!Fight(heroes, new List<Combatant> { deer(), wailer() })) continue;
            fight2++;
            hp2 += heroes.Sum(x => x.Hp) / 95.0;
            if (heroes.Any(x => !x.IsAlive)) down2++;
            PartyEffects.LeaveZone(heroes);
            PartyEffects.Bonfire(heroes);
            if (Fight(heroes, new List<Combatant> { boss() })) whole++;
        }

        int bossWins = 0, fight2Fresh = 0, bossDown = 0;
        double bossHp = 0;
        for (int i = 0; i < runs; i++)
        {
            var heroes = NewHeroes();
            if (Fight(heroes, new List<Combatant> { boss() }))
            {
                bossWins++;
                bossHp += heroes.Sum(x => x.Hp) / 95.0;
                if (heroes.Any(x => !x.IsAlive)) bossDown++;
            }
            if (Fight(NewHeroes(), new List<Combatant> { deer(), wailer() })) fight2Fresh++;
        }

        string P(double x) => (x * 100).ToString("0") + "%";
        return $"{name}: recorrido completo={P((double)whole / runs)}"
            + $" | pelea 2 tras pelea 1 y altar: gana={P(fight1 > 0 ? (double)fight2 / fight1 : 0)}"
            + $" vida final={P(fight2 > 0 ? hp2 / fight2 : 0)} algún caído={P(fight2 > 0 ? (double)down2 / fight2 : 0)}"
            + $" | pelea 2 con vida plena: gana={P((double)fight2Fresh / runs)}"
            + $" | jefe con vida plena: gana={P((double)bossWins / runs)}"
            + $" vida final={P(bossWins > 0 ? bossHp / bossWins : 0)} algún caído={P(bossWins > 0 ? (double)bossDown / bossWins : 0)}";
    }
}
