using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>Revisa que las fichas apunten a estados que existen y que los clips generados cumplan el ritmo del combate.</summary>
public class AnimationDataTests
{
    private static readonly string[] Combatants = { "HeroeArpon", "HeroeMangual", "Demonio", "Planidera", "EnemigoBosque" };

    // Estado → clip, de todos los controllers del proyecto.
    private static Dictionary<string, List<AnimationClip>> States()
    {
        var map = new Dictionary<string, List<AnimationClip>>();
        foreach (var guid in AssetDatabase.FindAssets("t:AnimatorController", new[] { "Assets/_Project" }))
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(AssetDatabase.GUIDToAssetPath(guid));
            foreach (var child in controller.layers[0].stateMachine.states)
            {
                if (!map.ContainsKey(child.state.name)) map[child.state.name] = new List<AnimationClip>();
                if (child.state.motion is AnimationClip clip) map[child.state.name].Add(clip);
            }
        }
        return map;
    }

    private static CombatantData Load(string name)
        => AssetDatabase.LoadAssetAtPath<CombatantData>($"Assets/_Project/Data/Combatants/{name}.asset");

    [Test]
    public void TodaHabilidadApuntaAUnEstadoQueExiste()
    {
        var states = States();
        foreach (var name in Combatants)
            foreach (var ability in Load(name).abilities)
                Assert.IsTrue(states.ContainsKey(ability.animationState),
                    $"{name}: «{ability.ability.displayName}» usa el estado «{ability.animationState}», que no está en ningún controller");
    }

    [Test]
    public void LasHabilidadesDeUnMismoPersonajeNoRepitenAnimacion()
    {
        foreach (var name in new[] { "HeroeArpon", "HeroeMangual", "Demonio", "Planidera" })
        {
            var used = Load(name).abilities.Select(a => a.animationState).ToList();
            CollectionAssert.AllItemsAreUnique(used, $"{name} repite animación entre habilidades");
        }
    }

    [Test]
    public void LosHeroesTienenCaminarDanioYMuerte()
    {
        var states = States();
        foreach (var name in new[] { "HeroeArpon", "HeroeMangual" })
        {
            var data = Load(name);
            Assert.IsTrue(states.ContainsKey(data.walkState), $"{name}: falta {data.walkState}");
            Assert.IsTrue(states.ContainsKey(data.hurtState), $"{name}: falta {data.hurtState}");
            Assert.IsTrue(states.ContainsKey(data.deathState), $"{name}: falta {data.deathState}");
        }
    }

    [Test]
    public void LosClipsGeneradosDeAtaqueDuranEntre05Y1SegundoYNoRepiten()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:AnimationClip", new[] { "Assets/_Project/Animaciones/Generadas" }))
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AssetDatabase.GUIDToAssetPath(guid));
            bool ability = clip.name.StartsWith("Arpon_") && !clip.name.EndsWith("Caminar") && !clip.name.EndsWith("Danio") && !clip.name.EndsWith("Muerte")
                || clip.name.StartsWith("Mangual_") && !clip.name.EndsWith("Caminar") && !clip.name.EndsWith("Danio") && !clip.name.EndsWith("Muerte")
                || clip.name.StartsWith("Demonio_") && !clip.name.EndsWith("Danio") && !clip.name.EndsWith("Muerte")
                || clip.name.StartsWith("Planidera_");
            bool walk = clip.name.EndsWith("Caminar");
            Assert.AreEqual(walk, clip.isLooping, $"{clip.name}: solo caminar se repite");
            if (ability)
            {
                Assert.GreaterOrEqual(clip.length, 0.5f, clip.name);
                Assert.LessOrEqual(clip.length, 1f, clip.name);
            }
        }
    }
}
