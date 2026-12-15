using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Animation;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.U2D;

/// <summary>
/// Arma el rig del Ciervo Hueco a partir de su PSB: modo personaje, un hueso por parte (peso completo, como los
/// personajes de Alejo), clips de reposo / ataque / daño, Animator, prefab y ficha del enemigo del Bosque.
/// Se puede volver a correr: menú Herramientas → Rig del Ciervo Hueco, o en batch con -executeMethod CiervoRig.Build.
/// </summary>
public static class CiervoRig
{
    const string Psb = "Assets/_Project/Sprites/CiervoHueco.psb";
    const string AnimDir = "Assets/_Project/Animaciones/CiervoHueco";
    const string PrefabPath = "Assets/_Project/Prefabs/Enemies/CiervoHueco.prefab";
    const string DataPath = "Assets/_Project/Data/Combatants/EnemigoBosque.asset";
    const string AbilityPath = "Assets/_Project/Data/Abilities/zarpazo.asset";
    const float DocHeight = 880f; // alto del lienzo del PSB, en píxeles

    // Hueso: nombre, padre, inicio y fin en coordenadas de Photoshop (y hacia abajo), parte que mueve.
    struct Hueso { public string name, parent, part; public Vector2 a, b; }
    static readonly Hueso[] Huesos =
    {
        H("H_Cadera", null, 430, 480, 430, 450, null),
        H("H_Torso", "H_Cadera", 430, 470, 340, 290, "Torso"),
        H("H_Cuello", "H_Torso", 345, 300, 290, 232, "Cuello"),
        H("H_Cabeza", "H_Cuello", 290, 232, 150, 280, "Cabeza"),
        H("H_Cornamenta", "H_Cabeza", 300, 180, 300, 60, "Cornamenta"),
        H("H_Brazo_Der", "H_Torso", 340, 290, 286, 394, "Brazo-Der"),
        H("H_Antebrazo_Der", "H_Brazo_Der", 286, 394, 216, 540, "Antebrazo-Der"),
        H("H_Brazo_Izq", "H_Torso", 395, 292, 404, 414, "Brazo-Izq"),
        H("H_Antebrazo_Izq", "H_Brazo_Izq", 404, 414, 348, 556, "Antebrazo-Izq"),
        H("H_Muslo_Der", "H_Cadera", 379, 448, 347, 570, "Muslo-Der"),
        H("H_Pata_Der", "H_Muslo_Der", 347, 570, 369, 740, "Pata-Der"),
        H("H_Muslo_Izq", "H_Cadera", 448, 440, 448, 566, "Muslo-Izq"),
        H("H_Pata_Izq", "H_Muslo_Izq", 448, 566, 466, 740, "Pata-Izq"),
    };

    static Hueso H(string n, string p, float ax, float ay, float bx, float by, string part)
        => new Hueso { name = n, parent = p, part = part, a = new Vector2(ax, DocHeight - ay), b = new Vector2(bx, DocHeight - by) };

    [MenuItem("Herramientas/Rig del Ciervo Hueco")]
    public static void Build()
    {
        ConfigurarImportador();
        ArmarHuesos();
        var controller = CrearAnimaciones();
        CrearPrefabYFicha(controller);
        AssetDatabase.SaveAssets();
        Debug.Log("CiervoRig listo");
    }

    static void ConfigurarImportador()
    {
        AssetDatabase.ImportAsset(Psb, ImportAssetOptions.ForceUpdate);
        var importer = AssetImporter.GetAtPath(Psb);
        var so = new SerializedObject(importer);
        so.FindProperty("m_CharacterMode").boolValue = true;
        so.FindProperty("m_MosaicLayers").boolValue = true;
        so.FindProperty("m_DocumentPivot").vector2Value = new Vector2(0.5f, 0f);
        so.FindProperty("m_DocumentAlignment").intValue = (int)SpriteAlignment.BottomCenter;
        so.FindProperty("m_TextureImporterSettings.m_SpritePixelsToUnits").floatValue = 100f;
        so.ApplyModifiedPropertiesWithoutUndo();
        importer.SaveAndReimport();
    }

    static void ArmarHuesos()
    {
        var importer = AssetImporter.GetAtPath(Psb);
        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var dp = factory.GetSpriteEditorDataProviderFromObject(importer);
        dp.InitSpriteEditorDataProvider();

        var rects = dp.GetSpriteRects();
        var characterProvider = dp.GetDataProvider<ICharacterDataProvider>();
        var meshProvider = dp.GetDataProvider<ISpriteMeshDataProvider>();
        var boneProvider = dp.GetDataProvider<ISpriteBoneDataProvider>();
        var cd = characterProvider.GetCharacterData();

        // Huesos del personaje: posición y giro relativos al padre.
        var index = new Dictionary<string, int>();
        var bones = new List<SpriteBone>();
        for (int i = 0; i < Huesos.Length; i++)
        {
            var h = Huesos[i];
            index[h.name] = i;
            float ang = Angle(h.a, h.b);
            int parent = h.parent == null ? -1 : index[h.parent];
            Vector2 pos = h.a;
            float rot = ang;
            if (parent >= 0)
            {
                var p = Huesos[parent];
                float pang = Angle(p.a, p.b);
                pos = Quaternion.Euler(0, 0, -pang) * (h.a - p.a);
                rot = ang - pang;
            }
            bones.Add(new SpriteBone
            {
                name = h.name,
                guid = GUID.Generate().ToString(),
                position = pos,
                rotation = Quaternion.Euler(0, 0, rot),
                length = Vector2.Distance(h.a, h.b),
                parentId = parent,
                color = new Color32(255, 200, 80, 255),
            });
        }
        cd.bones = bones.ToArray();

        // Cada parte va pegada a un solo hueso, con peso completo (como Jugador2 y EnemigoDJ).
        for (int i = 0; i < cd.parts.Length; i++)
        {
            var part = cd.parts[i];
            var rect = rects.First(r => r.spriteID.ToString() == part.spriteId);
            int b = System.Array.FindIndex(Huesos, h => h.part == rect.name);
            if (b < 0) { Debug.LogWarning("Parte sin hueso: " + rect.name); continue; }
            part.bones = new[] { b };
            cd.parts[i] = part;

            float w = rect.rect.width, hgt = rect.rect.height;
            var weight = new BoneWeight { weight0 = 1f, boneIndex0 = 0 };
            meshProvider.SetVertices(rect.spriteID, new[]
            {
                new Vertex2DMetaData { position = new Vector2(0, 0), boneWeight = weight },
                new Vertex2DMetaData { position = new Vector2(w, 0), boneWeight = weight },
                new Vertex2DMetaData { position = new Vector2(w, hgt), boneWeight = weight },
                new Vertex2DMetaData { position = new Vector2(0, hgt), boneWeight = weight },
            });
            meshProvider.SetIndices(rect.spriteID, new[] { 0, 1, 2, 0, 2, 3 });
            meshProvider.SetEdges(rect.spriteID, new[] { new Vector2Int(0, 1), new Vector2Int(1, 2), new Vector2Int(2, 3), new Vector2Int(3, 0) });

            // Hueso visto desde el sprite: posición dentro del rectángulo de la parte, giro absoluto.
            var h = Huesos[b];
            var local = bones[b];
            local.position = h.a - new Vector2(part.spritePosition.x, part.spritePosition.y);
            local.rotation = Quaternion.Euler(0, 0, Angle(h.a, h.b));
            local.parentId = -1;
            boneProvider.SetBones(rect.spriteID, new List<SpriteBone> { local });
        }
        characterProvider.SetCharacterData(cd);
        dp.Apply();
        importer.SaveAndReimport();
    }

    static float Angle(Vector2 a, Vector2 b) => Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;

    // ---------- Animaciones ----------

    static AnimatorController CrearAnimaciones()
    {
        if (!AssetDatabase.IsValidFolder(AnimDir)) AssetDatabase.CreateFolder("Assets/_Project/Animaciones", "CiervoHueco");
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Psb));
        try
        {
            var idle = Clip("Ciervo_Idle", go, 2f, true, new (string, float[])[]
            {
                ("H_Torso", new[] { 0f, 2.5f, 0f }),
                ("H_Cuello", new[] { 0f, -3f, 0f }),
                ("H_Cabeza", new[] { 0f, 4f, 0f }),
                ("H_Cornamenta", new[] { 0f, -2f, 0f }),
                ("H_Brazo_Der", new[] { 0f, 5f, 0f }),
                ("H_Antebrazo_Der", new[] { 0f, 6f, 0f }),
                ("H_Brazo_Izq", new[] { 0f, -4f, 0f }),
                ("H_Antebrazo_Izq", new[] { 0f, 5f, 0f }),
            });
            // Ataque: se encoge, se lanza hacia adelante con un zarpazo del brazo delantero y vuelve.
            var ataque = Clip("Ciervo_Ataque", go, 0.8f, false, new (string, float[])[]
            {
                ("H_Torso", new[] { 0f, -8f, 14f, 10f, 0f }),
                ("H_Cabeza", new[] { 0f, 10f, -12f, -6f, 0f }),
                ("H_Brazo_Der", new[] { 0f, -70f, 55f, 40f, 0f }),
                ("H_Antebrazo_Der", new[] { 0f, -30f, 35f, 20f, 0f }),
                ("H_Brazo_Izq", new[] { 0f, -25f, 20f, 10f, 0f }),
                ("H_Muslo_Der", new[] { 0f, 6f, -10f, -6f, 0f }),
                ("H_Pata_Der", new[] { 0f, -6f, 8f, 4f, 0f }),
            });
            // Daño: retrocede de golpe y se recompone.
            var danio = Clip("Ciervo_Danio", go, 0.5f, false, new (string, float[])[]
            {
                ("H_Torso", new[] { 0f, -12f, -6f, 0f }),
                ("H_Cabeza", new[] { 0f, 14f, 6f, 0f }),
                ("H_Cornamenta", new[] { 0f, 8f, 3f, 0f }),
                ("H_Brazo_Der", new[] { 0f, 20f, 8f, 0f }),
                ("H_Brazo_Izq", new[] { 0f, 18f, 6f, 0f }),
            });

            string path = AnimDir + "/CiervoHueco.controller";
            AssetDatabase.DeleteAsset(path);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            var sm = controller.layers[0].stateMachine;
            var sIdle = sm.AddState("Idle"); sIdle.motion = idle;
            sm.defaultState = sIdle;
            foreach (var (name, clip) in new[] { ("Ataque", ataque), ("Danio", danio) })
            {
                var s = sm.AddState(name); s.motion = clip;
                var t = s.AddTransition(sIdle);
                t.hasExitTime = true; t.exitTime = 1f; t.duration = 0.1f;
            }
            return controller;
        }
        finally { Object.DestroyImmediate(go); }
    }

    // Cada curva suma grados al giro de reposo del hueso, repartidos parejo en la duración.
    static AnimationClip Clip(string name, GameObject root, float length, bool loop, (string bone, float[] deltas)[] curves)
    {
        var clip = new AnimationClip { name = name, frameRate = 30 };
        foreach (var (bone, deltas) in curves)
        {
            var t = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == bone);
            if (t == null) { Debug.LogWarning("Hueso no encontrado: " + bone); continue; }
            string path = AnimationUtility.CalculateTransformPath(t, root.transform);
            float baseZ = t.localEulerAngles.z;
            var keys = new Keyframe[deltas.Length];
            for (int i = 0; i < deltas.Length; i++)
                keys[i] = new Keyframe(length * i / (deltas.Length - 1), baseZ + deltas[i]);
            var curve = new AnimationCurve(keys);
            for (int i = 0; i < keys.Length; i++) curve.SmoothTangents(i, 0f);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), "localEulerAnglesRaw.z"), curve);
        }
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        string assetPath = AnimDir + "/" + name + ".anim";
        AssetDatabase.DeleteAsset(assetPath);
        AssetDatabase.CreateAsset(clip, assetPath);
        return clip;
    }

    // ---------- Prefab y ficha ----------

    static void CrearPrefabYFicha(AnimatorController controller)
    {
        var data = AssetDatabase.LoadAssetAtPath<CombatantData>(DataPath);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Psb));
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
        go.name = "CiervoHueco";
        // Misma posición que el enemigo provisorio; escala para quedar un poco más alto que los héroes.
        go.transform.localPosition = new Vector3(6f, -0.45f, 4f);
        go.transform.localScale = new Vector3(0.8f, 0.8f, 1f);

        var animator = go.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        var view = go.AddComponent<CombatantView>();
        var so = new SerializedObject(view);
        so.FindProperty("_data").objectReferenceValue = data;
        so.ApplyModifiedPropertiesWithoutUndo();

        var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
        Object.DestroyImmediate(go);

        data.displayName = "Ciervo Hueco";
        data.prefab = prefab.GetComponent<CombatantView>();
        data.idleState = "Idle";
        EditorUtility.SetDirty(data);

        var zarpazo = AssetDatabase.LoadAssetAtPath<AbilityData>(AbilityPath);
        if (zarpazo != null) { zarpazo.animationState = "Ataque"; EditorUtility.SetDirty(zarpazo); }
    }
}
