using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Animation;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.U2D;

/// <summary>
/// Rig por partes para personajes exportados como PSB: modo personaje, un hueso por parte con peso completo
/// (como Jugador2 y EnemigoDJ de Alejo), clips por giros de hueso, Animator y prefab de combate.
/// Lo usan CiervoRig y PlanideraRig.
/// </summary>
public static class RigPorPartes
{
    /// <summary>Hueso: inicio y fin en coordenadas de Photoshop (y hacia abajo) y la capa que mueve.</summary>
    public struct Hueso { public string name, parent, part; public Vector2 a, b; }

    /// <summary>Clip: duración, si se repite, y por hueso los grados que suma al reposo en cada tramo.</summary>
    public struct ClipDef { public string state, file; public float length; public bool loop; public (string bone, float[] deltas)[] curves; }

    public static Hueso H(float docHeight, string n, string p, float ax, float ay, float bx, float by, string part)
        => new Hueso { name = n, parent = p, part = part, a = new Vector2(ax, docHeight - ay), b = new Vector2(bx, docHeight - by) };

    public static void ConfigurarImportador(string psb)
    {
        AssetDatabase.ImportAsset(psb, ImportAssetOptions.ForceUpdate);
        var importer = AssetImporter.GetAtPath(psb);
        var so = new SerializedObject(importer);
        so.FindProperty("m_CharacterMode").boolValue = true;
        so.FindProperty("m_MosaicLayers").boolValue = true;
        so.FindProperty("m_DocumentPivot").vector2Value = new Vector2(0.5f, 0f);
        so.FindProperty("m_DocumentAlignment").intValue = (int)SpriteAlignment.BottomCenter;
        so.FindProperty("m_TextureImporterSettings.m_SpritePixelsToUnits").floatValue = 100f;
        so.ApplyModifiedPropertiesWithoutUndo();
        importer.SaveAndReimport();
    }

    public static void ArmarHuesos(string psb, Hueso[] huesos)
    {
        var importer = AssetImporter.GetAtPath(psb);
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
        for (int i = 0; i < huesos.Length; i++)
        {
            var h = huesos[i];
            index[h.name] = i;
            float ang = Angle(h.a, h.b);
            int parent = h.parent == null ? -1 : index[h.parent];
            Vector2 pos = h.a;
            float rot = ang;
            if (parent >= 0)
            {
                var p = huesos[parent];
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

        // Cada parte va pegada a un solo hueso, con peso completo.
        for (int i = 0; i < cd.parts.Length; i++)
        {
            var part = cd.parts[i];
            var rect = rects.First(r => r.spriteID.ToString() == part.spriteId);
            int b = System.Array.FindIndex(huesos, h => h.part == rect.name);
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
            var h = huesos[b];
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

    /// <summary>Crea los clips y un Animator con el primero como reposo; los demás vuelven al reposo al terminar.</summary>
    public static AnimatorController CrearAnimaciones(string psb, string dir, string controllerName, ClipDef[] defs)
    {
        if (!AssetDatabase.IsValidFolder(dir))
        {
            int cut = dir.LastIndexOf('/');
            AssetDatabase.CreateFolder(dir.Substring(0, cut), dir.Substring(cut + 1));
        }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(psb));
        try
        {
            string path = dir + "/" + controllerName + ".controller";
            AssetDatabase.DeleteAsset(path);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            var sm = controller.layers[0].stateMachine;
            AnimatorState idle = null;
            foreach (var d in defs)
            {
                var clip = Clip(dir, d, go);
                var s = sm.AddState(d.state); s.motion = clip;
                if (idle == null) { idle = s; sm.defaultState = s; continue; }
                var t = s.AddTransition(idle);
                t.hasExitTime = true; t.exitTime = 1f; t.duration = 0.1f;
            }
            return controller;
        }
        finally { Object.DestroyImmediate(go); }
    }

    // Cada curva suma grados al giro de reposo del hueso, repartidos parejo en la duración.
    static AnimationClip Clip(string dir, ClipDef d, GameObject root)
    {
        var clip = new AnimationClip { name = d.file, frameRate = 30 };
        foreach (var (bone, deltas) in d.curves)
        {
            var t = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == bone);
            if (t == null) { Debug.LogWarning("Hueso no encontrado: " + bone); continue; }
            string path = AnimationUtility.CalculateTransformPath(t, root.transform);
            float baseZ = t.localEulerAngles.z;
            var keys = new Keyframe[deltas.Length];
            for (int i = 0; i < deltas.Length; i++)
                keys[i] = new Keyframe(d.length * i / (deltas.Length - 1), baseZ + deltas[i]);
            var curve = new AnimationCurve(keys);
            for (int i = 0; i < keys.Length; i++) curve.SmoothTangents(i, 0f);
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), "localEulerAnglesRaw.z"), curve);
        }
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = d.loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        string assetPath = dir + "/" + d.file + ".anim";
        AssetDatabase.DeleteAsset(assetPath);
        AssetDatabase.CreateAsset(clip, assetPath);
        return clip;
    }

    /// <summary>Prefab de combate: el personaje del PSB con Animator y CombatantView apuntando a su ficha.</summary>
    public static GameObject CrearPrefab(string psb, string prefabPath, string name, CombatantData data,
        AnimatorController controller, Vector3 position, float scale)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(psb));
        PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
        go.name = name;
        go.transform.localPosition = position;
        go.transform.localScale = new Vector3(scale, scale, 1f);
        // Los personajes se dibujan desde el orden 300, por delante del escenario (igual que los héroes).
        foreach (var sr in go.GetComponentsInChildren<SpriteRenderer>(true))
            if (sr.sortingOrder < 300) sr.sortingOrder += 300;

        var animator = go.AddComponent<Animator>();
        animator.runtimeAnimatorController = controller;
        var view = go.AddComponent<CombatantView>();
        var so = new SerializedObject(view);
        so.FindProperty("_data").objectReferenceValue = data;
        so.ApplyModifiedPropertiesWithoutUndo();

        var prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
        Object.DestroyImmediate(go);
        return prefab;
    }
}
