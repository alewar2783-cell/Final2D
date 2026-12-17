using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

/// <summary>
/// Lleva el arte de Photoshop (exportado a PNG en Sprites/UI y Sprites/Objetos) a la escena:
/// HUD de combate y de exploración, menú, pausa, opciones, victoria, derrota y objetos del nivel.
/// Las posiciones salen de los PSD (lienzo de 1920×1080). Se puede correr varias veces.
/// </summary>
public static class IntegrarArte
{
    const string SPR = "Assets/_Project/Sprites/";
    const string FUENTES = "Assets/_Project/Fuentes/";
    const float W = 1920f, H = 1080f;

    static readonly Color Crema = new Color32(0xF0, 0xDB, 0xAE, 0xFF);
    static readonly Color Texto = new Color32(0xE2, 0xD8, 0xC8, 0xFF);
    static readonly Color Gris = new Color32(0xA8, 0x9C, 0x8C, 0xFF);
    static readonly Color Rojo = new Color32(0xE8, 0x4A, 0x3C, 0xFF);

    static TMP_FontAsset _cinzel, _lora;
    static Material _cinzelContorno, _loraContorno, _cinzelDanio;

    [MenuItem("Herramientas/Integrar arte de Photoshop")]
    public static void Build()
    {
        Importar();
        Fuentes();
        Datos();
        Escena();
        AssetDatabase.SaveAssets();
        Debug.Log("IntegrarArte listo");
    }

    // ---------------------------------------------------------------- importación
    static void Importar()
    {
        foreach (var dir in new[] { "UI", "Objetos", "Fondos" })
        {
            if (!AssetDatabase.IsValidFolder(SPR + dir)) continue;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { SPR + dir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".png")) continue;
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.maxTextureSize = 2048;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.spritePixelsPerUnit = 100;
                var s = new TextureImporterSettings();
                ti.ReadTextureSettings(s);
                s.spriteMeshType = SpriteMeshType.FullRect;
                // Los objetos y los fondos se apoyan en el piso: pivote abajo al centro. Las salas de pelea se centran en la cámara.
                bool centro = dir == "UI" || Path.GetFileName(path).StartsWith("Sala_");
                s.spriteAlignment = (int)(centro ? SpriteAlignment.Center : SpriteAlignment.BottomCenter);
                ti.SetTextureSettings(s);
                string file = Path.GetFileNameWithoutExtension(path);
                if (dir == "Fondos") ti.wrapMode = TextureWrapMode.Clamp;
                ti.spriteBorder = file switch
                {
                    "Panel" when dir == "UI" && !path.Contains("/HUD/") => new Vector4(84, 84, 84, 84),
                    _ when file.StartsWith("Boton_") && !path.Contains("/HUD/") => new Vector4(64, 44, 64, 44),
                    "Boton_Chico" => new Vector4(30, 26, 30, 26),
                    "Barra_Marco" => new Vector4(26, 0, 26, 0),
                    "Barra_Relleno" => new Vector4(10, 0, 10, 0),
                    "Deslizador_Pista" => new Vector4(12, 0, 12, 0),
                    "Deslizador_Relleno" => new Vector4(8, 0, 8, 0),
                    _ => Vector4.zero,
                };
                ti.SaveAndReimport();
            }
        }
    }

    static Sprite S(string rel)
    {
        var sp = AssetDatabase.LoadAssetAtPath<Sprite>(SPR + rel + ".png");
        if (sp == null) Debug.LogWarning("Falta el sprite " + rel);
        return sp;
    }

    // ---------------------------------------------------------------- fuentes
    static void Fuentes()
    {
        _cinzel = Fuente("Cinzel-Variable.ttf", "Cinzel SDF");
        _lora = Fuente("Lora-Regular.ttf", "Lora SDF");
        _cinzelContorno = Contorno(_cinzel, "Cinzel SDF Contorno");
        _loraContorno = Contorno(_lora, "Lora SDF Contorno");
        _cinzelDanio = Danio(_cinzel, "Cinzel SDF Danio");
    }

    // Números de daño: contorno grueso marrón muy oscuro y sombra corrida, para que se lean sobre cualquier fondo.
    static Material Danio(TMP_FontAsset fa, string name)
    {
        string path = FUENTES + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(fa.material) { name = name };
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetFloat("_FaceDilate", 0.12f);
        m.SetFloat("_OutlineWidth", 0.32f);
        m.SetColor("_OutlineColor", new Color(0.12f, 0.03f, 0.02f, 1f));
        m.SetFloat("_OutlineSoftness", 0.02f);
        m.EnableKeyword("UNDERLAY_ON");
        m.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.85f));
        m.SetFloat("_UnderlayOffsetX", 0.9f);
        m.SetFloat("_UnderlayOffsetY", -0.9f);
        m.SetFloat("_UnderlayDilate", 0.35f);
        m.SetFloat("_UnderlaySoftness", 0.5f);
        // Brillo alrededor de las letras; el color lo pone cada número (el del golpe).
        m.EnableKeyword("GLOW_ON");
        m.SetColor("_GlowColor", new Color(1f, 0.5f, 0.1f, 0.5f));
        m.SetFloat("_GlowOffset", 0.1f);
        m.SetFloat("_GlowInner", 0.05f);
        m.SetFloat("_GlowOuter", 0.45f);
        m.SetFloat("_GlowPower", 0.7f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static TMP_FontAsset Fuente(string ttf, string name)
    {
        string path = FUENTES + name + ".asset";
        var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if (fa != null) return fa;
        var font = AssetDatabase.LoadAssetAtPath<Font>(FUENTES + ttf);
        fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
        fa.name = name;
        AssetDatabase.CreateAsset(fa, path);
        fa.atlasTextures[0].name = name + " Atlas";
        AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
        fa.material.name = name + " Material";
        AssetDatabase.AddObjectToAsset(fa.material, fa);
        // Si falta algún signo, que lo dibuje la fuente de TextMesh Pro.
        var lib = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        if (lib != null) fa.fallbackFontAssetTable = new List<TMP_FontAsset> { lib };
        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();
        return fa;
    }

    static Material Contorno(TMP_FontAsset fa, string name)
    {
        string path = FUENTES + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(fa.material) { name = name };
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetFloat("_OutlineWidth", 0.22f);
        m.SetColor("_OutlineColor", Color.black);
        m.EnableKeyword("UNDERLAY_ON");
        m.SetColor("_UnderlayColor", new Color(0, 0, 0, 0.8f));
        m.SetFloat("_UnderlayOffsetX", 0.6f);
        m.SetFloat("_UnderlayOffsetY", -0.6f);
        m.SetFloat("_UnderlaySoftness", 0.4f);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------------------------------------------------------------- datos
    static void Datos()
    {
        Heroe("HeroeArpon", "Héroe del arpón", "UI/Retratos/Arpon", "Arpon");
        Heroe("HeroeMangual", "Héroe del mangual", "UI/Retratos/Mangual", "Mangual");
        Heroe("Demonio", "Señor de la Cripta", "UI/Retratos/Jefe", null);
        Heroe("EnemigoBosque", "Bestia del Bosque Profundo", null, null);
        Heroe("Planidera", "Espectro del Bosque Profundo", "UI/Retratos/Planidera", null);
    }

    static void Heroe(string asset, string subtitle, string portrait, string icons)
    {
        var d = AssetDatabase.LoadAssetAtPath<CombatantData>("Assets/_Project/Data/Combatants/" + asset + ".asset");
        if (d == null) { Debug.LogWarning("Falta " + asset); return; }
        d.subtitle = subtitle;
        if (portrait != null) d.portrait = S(portrait);
        EditorUtility.SetDirty(d);
        if (icons == null) return;
        // El orden de las habilidades del héroe es el mismo que el de los iconos del kit.
        for (int i = 0; i < d.abilities.Length && i < 6; i++)
        {
            d.abilities[i].icon = S($"UI/Iconos/{icons}_{i + 1}");
            EditorUtility.SetDirty(d.abilities[i]);
            Debug.Log($"Icono {icons}_{i + 1} → {d.abilities[i].ability.displayName}");
        }
    }

    // ---------------------------------------------------------------- escena
    static void Escena()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        var canvas = Root(scene, "UI_Canvas").GetComponent<Canvas>();
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(W, H);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        var c = canvas.transform;

        Jugando(c.Find("Panel_Playing"));
        MenuPrincipal(c.Find("Panel_MainMenu"));
        Pausa(c.Find("Panel_Pause"));
        Opciones(c.Find("Panel_Options"));
        Caja(c.Find("Panel_Tutorial/Caja"));
        Caja(c.Find("Panel_ConfirmNewGame/Caja"));
        Derrota(c.Find("Panel_GameOver"));
        Victoria(c.Find("Panel_GameWin"));
        Numeros();
        Objetos(scene);
        OrdenEnemigos();
        Fondos(scene);
        SalaDePelea();

        // UI_Canvas es una instancia de prefab: sin esto, los cambios hechos por código no se guardan como overrides.
        foreach (var root in scene.GetRootGameObjects())
            foreach (var comp in root.GetComponentsInChildren<Component>(true))
                if (comp != null && PrefabUtility.IsPartOfPrefabInstance(comp))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(comp);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // Números de daño con la tipografía del juego.
    static void Numeros()
    {
        foreach (var fb in Object.FindObjectsByType<CombatFeedback>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var so = new SerializedObject(fb);
            so.FindProperty("_numberFont").objectReferenceValue = _cinzel;
            so.FindProperty("_numberMaterial").objectReferenceValue = _cinzelDanio;
            so.FindProperty("_numberSize").floatValue = 84f;
            so.FindProperty("_critNumberSize").floatValue = 128f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    static GameObject Root(Scene scene, string name) => scene.GetRootGameObjects().First(g => g.name == name);

    // Rectángulo en píxeles del PSD (izq, arriba, der, abajo) con anclas proporcionales al padre de pantalla completa.
    static RectTransform Px(Component comp, float l, float t, float r, float b)
    {
        var rt = (RectTransform)comp.transform;
        rt.anchorMin = new Vector2(l / W, 1f - b / H);
        rt.anchorMax = new Vector2(r / W, 1f - t / H);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
        return rt;
    }

    static RectTransform Fill(Component comp, Vector2 min = default, Vector2 max = default)
    {
        var rt = (RectTransform)comp.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = min;
        rt.offsetMax = max;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.localScale = Vector3.one;
        return rt;
    }

    static GameObject Hijo(Transform parent, string name)
    {
        var t = parent.Find(name);
        if (t != null) return t.gameObject;
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        go.transform.SetParent(parent, false);
        return go;
    }

    static Image Img(GameObject go, Sprite sprite, bool raycast = false, bool sliced = false, bool aspect = false)
    {
        var im = go.GetComponent<Image>();
        if (im == null) im = go.AddComponent<Image>();
        im.sprite = sprite;
        im.color = Color.white;
        im.raycastTarget = raycast;
        im.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
        im.preserveAspect = aspect;
        return im;
    }

    static TMP_Text Txt(GameObject go, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align,
        bool outline = false, FontStyles style = FontStyles.Normal, string text = null)
    {
        var t = go.GetComponent<TMP_Text>();
        if (t == null) t = go.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.fontSharedMaterial = outline ? (font == _cinzel ? _cinzelContorno : _loraContorno) : font.material;
        t.fontSize = size;
        t.enableAutoSizing = false;
        t.color = color;
        t.alignment = align;
        t.fontStyle = style;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.overflowMode = TextOverflowModes.Overflow;
        if (text != null) t.text = text;
        return t;
    }

    // Botón del kit: placa de cobre con estados por sprite y texto en Cinzel.
    static void Boton(Transform btn, string label, float size = 34f, string normal = "UI/Boton_normal")
    {
        if (btn == null) return;
        var im = Img(btn.gameObject, S(normal), true, true);
        // Los bordes del 9-slice se dibujan a tamaño real (la escena traía 0,5 y deformaba el estado iluminado).
        im.pixelsPerUnitMultiplier = 1f;
        var b = btn.GetComponent<Button>();
        if (b != null)
        {
            b.targetGraphic = im;
            if (normal == "UI/Boton_normal")
            {
                b.transition = Selectable.Transition.SpriteSwap;
                b.spriteState = new SpriteState
                {
                    highlightedSprite = S("UI/Boton_encima"),
                    selectedSprite = S("UI/Boton_encima"),
                    pressedSprite = S("UI/Boton_presionado"),
                    disabledSprite = S("UI/Boton_deshabilitado"),
                };
            }
            else
            {
                b.transition = Selectable.Transition.ColorTint;
                var cb = ColorBlock.defaultColorBlock;
                cb.highlightedColor = new Color(1f, 0.92f, 0.8f);
                b.colors = cb;
            }
        }
        var t = btn.GetComponentInChildren<TMP_Text>(true);
        if (t == null) t = Txt(Hijo(btn, "Texto"), _cinzel, size, Crema, TextAlignmentOptions.Center);
        Txt(t.gameObject, _cinzel, size, Crema, TextAlignmentOptions.Center, true, FontStyles.Bold, label);
        Fill(t, new Vector2(20, 8), new Vector2(-20, -4));
    }

    // Los botones del PSD se miden por el marco de cobre; el sprite trae 8 px de sombra alrededor.
    static void BotonPx(Transform btn, string label, float l, float t, float r, float b, float size = 34f)
    {
        if (btn == null) return;
        Px(btn, l - 8, t - 8, r + 8, b + 8);
        Boton(btn, label, size);
    }

    static void Transparente(Transform t)
    {
        var im = t != null ? t.GetComponent<Image>() : null;
        if (im == null) return;
        im.color = new Color(1, 1, 1, 0);
        im.raycastTarget = false;
    }

    // ---------------------------------------------------------------- HUD
    static void Jugando(Transform playing)
    {
        Transparente(playing);
        var arte = Hijo(playing, "HUD_Arte");
        arte.transform.SetSiblingIndex(0);
        Img(arte, S("UI/HUD/Panel"));
        Px(arte.transform, 0, 0, W, H);

        var pause = playing.Find("Btn_Pause");
        if (pause != null)
        {
            Px(pause, 1792, 20, 1900, 76);
            Boton(pause, "II", 30, "UI/HUD/Boton_Chico");
        }

        Combate(playing.Find("CombatHUD"));
        Exploracion(playing.Find("ExplorationHUD"));
    }

    static void Combate(Transform hud)
    {
        var old = hud.Find("Arte");
        if (old != null) old.gameObject.SetActive(false);
        var so = new SerializedObject(hud.GetComponent<CombatHUD>());

        // Placa de ronda y caja de estadísticas: solo en las peleas.
        var placa = Hijo(hud, "Placa_Ronda");
        Img(placa, S("UI/HUD/Ronda"));
        Px(placa.transform, 15, 15, 295, 115);
        var caja = Hijo(hud, "Caja_Estadisticas");
        Img(caja, S("UI/HUD/Estadisticas"));
        Px(caja.transform, 690, 718, 1002, 900);
        placa.transform.SetSiblingIndex(0);
        caja.transform.SetSiblingIndex(1);
        Lista(so, "_combatOnly", new Object[] { placa, caja });

        var round = hud.Find("Txt_Round");
        Px(round, 29, 23, 281, 95);
        Txt(round.gameObject, _cinzel, 38, Crema, TextAlignmentOptions.Center, true, FontStyles.Bold);

        // Retrato, nombre, clase, vida y estado del que actúa.
        var retrato = Hijo(hud, "Retrato");
        Img(retrato, null, false, false, true);
        Px(retrato.transform, 28, 702, 254, 928);
        so.FindProperty("_portrait").objectReferenceValue = retrato.GetComponent<Image>();

        var name = hud.Find("Txt_Name");
        Px(name, 261, 716, 680, 764);
        Txt(name.gameObject, _cinzel, 42, Crema, TextAlignmentOptions.Left, true, FontStyles.Bold);

        var clase = Hijo(hud, "Txt_Clase");
        Px(clase.transform, 263, 766, 680, 798);
        so.FindProperty("_subtitle").objectReferenceValue =
            Txt(clase, _lora, 23, Gris, TextAlignmentOptions.Left, false, FontStyles.Italic);

        var vida = Hijo(hud, "Vida_Panel");
        Img(vida, S("UI/Barra_Marco"), false, true);
        Px(vida.transform, 254, 800, 670, 856);
        var relleno = Hijo(vida.transform, "Relleno");
        Img(relleno, S("UI/Barra_Relleno"), false, true);
        Fill(relleno.transform, new Vector2(13, 16), new Vector2(-13, -10));
        so.FindProperty("_hpFill").objectReferenceValue = relleno.transform;

        var hp = hud.Find("Txt_Hp");
        Px(hp, 254, 800, 670, 852);
        hp.SetSiblingIndex(vida.transform.GetSiblingIndex() + 1);
        Txt(hp.gameObject, _cinzel, 26, Color.white, TextAlignmentOptions.Center, true, FontStyles.Bold);

        var estado = Hijo(hud, "Txt_Estado");
        Px(estado.transform, 264, 862, 680, 892);
        so.FindProperty("_status").objectReferenceValue = Txt(estado, _lora, 20, Gris, TextAlignmentOptions.Left);

        // Estadísticas: el texto viejo queda invisible y cada valor va en su renglón.
        var stats = hud.Find("Txt_Stats");
        Px(stats, 0, 0, 1, 1);
        stats.GetComponent<TMP_Text>().color = new Color(0, 0, 0, 0);
        float[] filas = { 748, 779, 810.5f, 847, 880 };
        var valores = new Object[5];
        for (int i = 0; i < 5; i++)
        {
            var v = Hijo(hud, "Valor_" + i);
            Px(v.transform, 840, filas[i] - 17, 986, filas[i] + 17);
            valores[i] = Txt(v, _lora, 25, Crema, TextAlignmentOptions.Right, false, FontStyles.Bold);
        }
        Lista(so, "_statValues", valores);

        // Bloque de información de la habilidad.
        var nombreHab = Hijo(hud, "Txt_Habilidad");
        Px(nombreHab.transform, 1067, 716, 1740, 760);
        so.FindProperty("_abilityName").objectReferenceValue =
            Txt(nombreHab, _cinzel, 36, Crema, TextAlignmentOptions.Left, true, FontStyles.Bold);
        var info = hud.Find("Txt_Info");
        Px(info, 1067, 764, 1745, 802);
        Txt(info.gameObject, _lora, 23, Texto, TextAlignmentOptions.Left);
        var objetivo = Hijo(hud, "Txt_Objetivo");
        Px(objetivo.transform, 1067, 802, 1745, 834);
        so.FindProperty("_abilityTarget").objectReferenceValue =
            Txt(objetivo, _lora, 22, Rojo, TextAlignmentOptions.Left, false, FontStyles.Italic);
        var retObj = Hijo(hud, "Retrato_Objetivo");
        Img(retObj, null, false, false, true);
        Px(retObj.transform, 1750, 706, 1882, 838);
        so.FindProperty("_targetPortrait").objectReferenceValue = retObj.GetComponent<Image>();

        // Habilidades: icono de foto con su marco, número de tecla y selección roja.
        float[] cx = { 108, 246, 384, 522, 660, 798 };
        var iconos = new Object[6];
        var selecciones = new Object[6];
        for (int i = 0; i < 6; i++)
        {
            var btn = hud.Find("Btn_Skill_" + (i + 1));
            Px(btn, cx[i] - 69, 911, cx[i] + 69, 1049);
            var fondo = btn.GetComponent<Image>();
            fondo.sprite = null;
            fondo.color = new Color(0, 0, 0, 0);
            fondo.raycastTarget = true;

            var ic = Hijo(btn, "Icono");
            var icImg = Img(ic, null, false, false, true);
            Fill(ic.transform);
            ic.transform.SetSiblingIndex(0);
            iconos[i] = icImg;

            var b = btn.GetComponent<Button>();
            b.targetGraphic = icImg;
            b.transition = Selectable.Transition.ColorTint;
            var cb = ColorBlock.defaultColorBlock;
            cb.highlightedColor = new Color(1f, 0.93f, 0.8f);
            cb.pressedColor = new Color(0.75f, 0.7f, 0.65f);
            cb.disabledColor = new Color(0.32f, 0.3f, 0.3f, 1f);
            cb.fadeDuration = 0.08f;
            b.colors = cb;

            var num = btn.Find("Txt");
            var nrt = (RectTransform)num;
            nrt.anchorMin = nrt.anchorMax = new Vector2(0, 1);
            nrt.pivot = new Vector2(0, 1);
            nrt.anchoredPosition = new Vector2(14, -10);
            nrt.sizeDelta = new Vector2(40, 34);
            Txt(num.gameObject, _cinzel, 26, Crema, TextAlignmentOptions.TopLeft, true, FontStyles.Bold);
            num.SetSiblingIndex(1);

            var sel = Hijo(btn, "Seleccion");
            Img(sel, S("UI/HUD/Habilidad_Seleccion"));
            var srt = (RectTransform)sel.transform;
            srt.anchorMin = srt.anchorMax = new Vector2(0.5f, 0.5f);
            srt.sizeDelta = new Vector2(162, 162);
            srt.anchoredPosition = Vector2.zero;
            sel.transform.SetAsLastSibling();
            sel.SetActive(false);
            selecciones[i] = sel;
        }
        Lista(so, "_skillIcons", iconos);
        Lista(so, "_skillSelected", selecciones);

        // Sobre cada personaje: barra de vida del kit y aro rojo de objetivo.
        var aros = new Object[4];
        for (int i = 0; i < 4; i++)
        {
            var bar = (RectTransform)hud.Find("Bar_" + i);
            Img(bar.gameObject, S("UI/Barra_Marco"), false, true);
            bar.sizeDelta = new Vector2(210, 34);
            var fill = bar.Find("Fill");
            Img(fill.gameObject, S("UI/Barra_Relleno"), false, true);
            Fill(fill, new Vector2(8, 10), new Vector2(-8, -8));
            var txt = (RectTransform)bar.Find("Txt");
            txt.anchorMin = txt.anchorMax = new Vector2(0.5f, 0f);
            txt.pivot = new Vector2(0.5f, 1f);
            txt.anchoredPosition = new Vector2(0, -2);
            txt.sizeDelta = new Vector2(280, 56);
            Txt(txt.gameObject, _cinzel, 21, Color.white, TextAlignmentOptions.Top, true, FontStyles.Bold);

            var target = hud.Find("Target_" + i);
            var tImg = target.GetComponent<Image>();
            tImg.color = new Color(1, 1, 1, 0);
            var aro = Hijo(target, "Aro");
            Img(aro, S("UI/Marcador_Objetivo"));
            var art = (RectTransform)aro.transform;
            art.anchorMin = new Vector2(-0.08f, 0f);
            art.anchorMax = new Vector2(1.08f, 0f);
            art.pivot = new Vector2(0.5f, 0.5f);
            art.anchoredPosition = Vector2.zero;
            art.sizeDelta = Vector2.zero;
            var fit = aro.GetComponent<AspectRatioFitter>() ?? aro.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight;
            fit.aspectRatio = 314f / 82f;
            aro.SetActive(false);
            aros[i] = aro;
        }
        Lista(so, "_targetRings", aros);
        so.FindProperty("_barGap").floatValue = 34f;
        so.FindProperty("_barMinY").floatValue = 480f;

        var marker = hud.Find("Turn_Marker");
        Img(marker.gameObject, S("UI/Marcador_Turno"));
        // Los aros van debajo de las barras y de las zonas de clic.
        marker.SetSiblingIndex(hud.Find("Target_0").GetSiblingIndex());

        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Lista(SerializedObject so, string field, Object[] items)
    {
        var p = so.FindProperty(field);
        p.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++)
            p.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
    }

    static void Exploracion(Transform hud)
    {
        var so = new SerializedObject(hud.GetComponent<ExplorationHUD>());

        var antorcha = Hijo(hud, "Antorcha_Arte");
        Img(antorcha, S("UI/HUD/Antorcha"));
        Px(antorcha.transform, 508, 0, 1412, 192);
        antorcha.transform.SetSiblingIndex(0);
        var nivel = Hijo(hud, "Antorcha_Nivel");
        Img(nivel, S("UI/HUD/Antorcha_Nivel"));
        var nrt = Px(nivel.transform, 649, 37, 1271, 69);
        nrt.pivot = new Vector2(0f, 0.5f);
        nivel.transform.SetSiblingIndex(1);
        so.FindProperty("_torchBar").objectReferenceValue = nrt;
        so.FindProperty("_torchNumberOnly").boolValue = true;
        var torch = hud.Find("Txt_Torch");
        Px(torch, 980, 10, 1100, 52);
        Txt(torch.gameObject, _cinzel, 30, Crema, TextAlignmentOptions.Center, true, FontStyles.Bold);

        // Minimapa: una casilla por punto del nivel, en el orden del recorrido.
        var nivelCtl = Object.FindObjectsByType<LevelController>(FindObjectsInactive.Include, FindObjectsSortMode.None).First();
        var puntos = new SerializedObject(nivelCtl).FindProperty("_points");
        var lista = new List<(float x, PointKind kind)>();
        for (int i = 0; i < puntos.arraySize; i++)
        {
            var p = puntos.GetArrayElementAtIndex(i);
            lista.Add((p.FindPropertyRelative("x").floatValue, (PointKind)p.FindPropertyRelative("kind").enumValueIndex));
        }
        lista = lista.OrderBy(p => p.x).Take(6).ToList();
        float[] mx = { 1118, 1257.5f, 1397, 1536.5f, 1676.5f, 1816 };
        var slots = new Object[lista.Count];
        var xs = so.FindProperty("_mapSlotX");
        xs.arraySize = lista.Count;
        for (int i = 0; i < lista.Count; i++)
        {
            var slot = Hijo(hud, "Casilla_" + i);
            string icon = lista[i].kind switch
            {
                PointKind.Chest => "Cofre",
                PointKind.Altar => "Altar",
                PointKind.Bonfire => "Fogata",
                PointKind.Boss => "Jefe",
                _ => "Pelea",
            };
            Img(slot, S("UI/Mapa/" + icon));
            Px(slot.transform, mx[i] - 44, 920, mx[i] + 44, 1008);
            slots[i] = slot.transform;
            xs.GetArrayElementAtIndex(i).floatValue = lista[i].x;
        }
        Lista(so, "_mapSlots", slots);
        var marker = hud.Find("Map_Marker");
        Img(marker.gameObject, S("UI/HUD/Mapa_Seleccion"));
        Px(marker, 1061, 907, 1175, 1021);
        marker.SetAsLastSibling();

        var zona = hud.Find("Txt_Zone");
        Px(zona, 1065, 866, 1600, 902);
        Txt(zona.gameObject, _cinzel, 26, Crema, TextAlignmentOptions.Left, true, FontStyles.Bold);

        var party = hud.Find("Txt_Party");
        Px(party, 60, 724, 1000, 790);
        Txt(party.gameObject, _cinzel, 30, Crema, TextAlignmentOptions.Left, true, FontStyles.Bold);

        var msg = hud.Find("Txt_Message");
        // Los anuncios (zona, cofre, altar) van como cartel arriba, debajo de la antorcha.
        Px(msg, 360, 104, 1560, 170);
        Txt(msg.gameObject, _cinzel, 36, Crema, TextAlignmentOptions.Center, true, FontStyles.Bold);

        var interact = hud.Find("Btn_Interact");
        Px(interact, 52, 918, 600, 1046);
        Boton(interact, null, 32);

        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------------------------------------------------------------- menús
    static void MenuPrincipal(Transform p)
    {
        // El panel queda negro y el fondo pasa a un hijo propio, para poder moverlo sin mover los botones.
        var im = Img(p.gameObject, null, true);
        im.color = Color.black;
        var fondo = Hijo(p, "Fondo");
        Img(fondo, S("UI/Pantallas/Menu_Fondo"));
        Px(fondo.transform, 0, 0, W, H);
        fondo.transform.SetSiblingIndex(0);
        var logo = Hijo(p, "Logo");
        Img(logo, S("UI/Logo"));
        Px(logo.transform, 0, 0, 1205, 807);
        logo.transform.SetSiblingIndex(1);
        BotonPx(p.Find("Btn_Continue"), "Continuar", 309, 519, 811, 631, 38);
        BotonPx(p.Find("Btn_Play"), "Nueva Partida", 309, 649, 811, 761, 38);
        BotonPx(p.Find("Btn_Options"), "Configuración", 309, 779, 811, 891, 38);
        BotonPx(p.Find("Btn_Exit"), "Salir", 309, 909, 811, 1021, 38);
        // Botones con halo, destello y chispas. Reemplazan la animación genérica de escala.
        foreach (var n in new[] { "Btn_Continue", "Btn_Play", "Btn_Options", "Btn_Exit" })
        {
            var b = p.Find(n);
            if (b == null) continue;
            var viejo = b.GetComponent<UIButtonAnimator>();
            if (viejo != null) viejo.enabled = false;   // es parte del prefab: no se puede borrar, se apaga
            if (b.GetComponent<BotonEpico>() == null) b.gameObject.AddComponent<BotonEpico>();
        }

        var pie = Hijo(p, "Pie");
        Px(pie.transform, 1000, 1024, 1890, 1066);
        var pieTxt = Txt(pie, _lora, 22, Crema, TextAlignmentOptions.Right, true, FontStyles.Italic,
            "Tamara · Alejo Warner   ·   Diseño y Animación 2D · UAI");

        // Vida del menú: entrada animada, brasas, niebla, luz de la puerta y selector.
        var vivo = p.GetComponent<MenuPrincipalVivo>();
        if (vivo == null) vivo = p.gameObject.AddComponent<MenuPrincipalVivo>();
        var so = new SerializedObject(vivo);
        so.FindProperty("_fondo").objectReferenceValue = fondo.transform;
        so.FindProperty("_logo").objectReferenceValue = logo.transform;
        so.FindProperty("_pie").objectReferenceValue = pieTxt;
        var botones = new[] { "Btn_Continue", "Btn_Play", "Btn_Options", "Btn_Exit" }
            .Select(n => p.Find(n)).Where(t => t != null).Select(t => (Object)t).ToArray();
        Lista(so, "_botones", botones);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Panel(GameObject go, float l, float t, float r, float b)
    {
        Img(go, S("UI/Panel"), true, true);
        Px(go.transform, l, t, r, b);
    }

    static void Pausa(Transform p)
    {
        var marco = Hijo(p, "Marco");
        Panel(marco, 286, 92, 934, 950);
        marco.transform.SetSiblingIndex(0);
        var titulo = Hijo(p, "Titulo");
        Px(titulo.transform, 286, 128, 934, 200);
        Txt(titulo, _cinzel, 52, Crema, TextAlignmentOptions.Center, true, FontStyles.Bold, "Pausa");
        BotonPx(p.Find("Btn_Resume"), "Volver al Juego", 359, 235, 861, 347);
        BotonPx(p.Find("Btn_Opciones"), "Opciones", 359, 367, 861, 479);
        BotonPx(p.Find("Btn_Tutorial"), "Tutorial", 359, 499, 861, 611);
        BotonPx(p.Find("Btn_Menu"), "Volver al Menú", 359, 631, 861, 743);
        BotonPx(p.Find("Btn_Exit"), "Salir al Escritorio", 359, 763, 861, 875);
    }

    static void Opciones(Transform p)
    {
        Panel(p.Find("Item_Background").gameObject, 1001, 161, 1679, 829);
        var t = p.Find("Item_Opciones");
        Px(t, 1060, 200, 1620, 262);
        Txt(t.gameObject, _cinzel, 46, Crema, TextAlignmentOptions.Center, true, FontStyles.Bold, "Opciones");

        var lm = p.Find("Item_Musica");
        Px(lm, 1079, 306, 1480, 346);
        Txt(lm.gameObject, _lora, 28, Texto, TextAlignmentOptions.Left, false, FontStyles.Normal, "Música");
        Deslizador(p.Find("Slider_Music"), 359, 401);
        var ls = p.Find("Item_SFX");
        Px(ls, 1079, 436, 1480, 476);
        Txt(ls.gameObject, _lora, 28, Texto, TextAlignmentOptions.Left, false, FontStyles.Normal, "Efectos");
        Deslizador(p.Find("Slider_SFX"), 489, 531);

        var tog = p.Find("Toggle_Fullscreen");
        Px(tog, 1079, 560, 1615, 620);
        var bg = (RectTransform)tog.Find("Background");
        Img(bg.gameObject, S("UI/Casilla_Vacia"), true);
        bg.anchorMin = bg.anchorMax = new Vector2(1f, 0.5f);
        bg.pivot = new Vector2(1f, 0.5f);
        bg.anchoredPosition = Vector2.zero;
        bg.sizeDelta = new Vector2(54, 54);
        var check = bg.Find("Checkmark");
        Img(check.gameObject, S("UI/Casilla_Marcada"));
        Fill(check);
        var lab = tog.Find("Label");
        Fill(lab, Vector2.zero, new Vector2(-70, 0));
        Txt(lab.gameObject, _lora, 28, Texto, TextAlignmentOptions.Left, false, FontStyles.Normal, "Pantalla completa");

        BotonPx(p.Find("Btn_Close"), "Volver", 1089, 667, 1591, 779);
    }

    static void Deslizador(Transform s, float top, float bottom)
    {
        Px(s, 1079, top, 1481, bottom);
        var bg = (RectTransform)s.Find("Background");
        Img(bg.gameObject, S("UI/Deslizador_Pista"), false, true);
        bg.anchorMin = new Vector2(0, 0.5f);
        bg.anchorMax = new Vector2(1, 0.5f);
        bg.sizeDelta = new Vector2(0, 18);
        bg.anchoredPosition = Vector2.zero;
        var area = (RectTransform)s.Find("Fill Area");
        area.anchorMin = new Vector2(0, 0.5f);
        area.anchorMax = new Vector2(1, 0.5f);
        area.sizeDelta = new Vector2(-6, 14);
        area.anchoredPosition = Vector2.zero;
        var fill = area.Find("Fill");
        Img(fill.gameObject, S("UI/Deslizador_Relleno"), false, true);
        ((RectTransform)fill).sizeDelta = new Vector2(0, 0);
        var hArea = (RectTransform)s.Find("Handle Slide Area");
        hArea.anchorMin = Vector2.zero;
        hArea.anchorMax = Vector2.one;
        hArea.sizeDelta = new Vector2(-26, 0);
        var handle = (RectTransform)hArea.Find("Handle");
        Img(handle.gameObject, S("UI/Deslizador_Manija"), true);
        handle.sizeDelta = new Vector2(28, 0);
    }

    static void Caja(Transform caja)
    {
        if (caja == null) return;
        Img(caja.gameObject, S("UI/Panel"), true, true);
        foreach (var t in caja.GetComponentsInChildren<TMP_Text>(true))
            if (t.GetComponentInParent<Button>() == null)
                Txt(t.gameObject, _lora, t.fontSize, Texto, t.alignment);
        foreach (var b in caja.GetComponentsInChildren<Button>(true))
        {
            var label = b.GetComponentInChildren<TMP_Text>(true);
            string txt = label != null ? Titulo(label.text) : null;
            Boton(b.transform, txt, 30);
        }
    }

    static string Titulo(string s) =>
        string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1).ToLowerInvariant();

    static void Derrota(Transform p)
    {
        Img(p.gameObject, S("UI/Pantallas/Derrota"), true);
        var perdiste = p.Find("PERDISTE");
        if (perdiste != null) perdiste.gameObject.SetActive(false);
        BotonPx(p.Find("Btn_Retry"), "Reintentar", 429, 759, 931, 871);
        BotonPx(p.Find("Btn_Menu"), "Volver al Menú", 989, 759, 1491, 871);
    }

    static void Victoria(Transform p)
    {
        Transparente(p);
        var fondo = p.Find("Fondo");
        Img(fondo.gameObject, S("UI/Pantallas/Victoria"), true);
        Px(fondo, 0, 0, W, H);
        var ganaste = p.Find("GANASTE!");
        if (ganaste != null) ganaste.gameObject.SetActive(false);
        BotonPx(p.Find("Btn_Menu"), "Volver al Menú", 709, 759, 1211, 871);
    }

    // Los enemigos riggeados por partes deben dibujarse delante del escenario, como los héroes (orden 300+).
    static void OrdenEnemigos()
    {
        foreach (var path in new[] { "Assets/_Project/Prefabs/Enemies/CiervoHueco.prefab", "Assets/_Project/Prefabs/Enemies/Planidera.prefab" })
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            bool changed = false;
            foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true))
                if (sr.sortingOrder < 300) { sr.sortingOrder += 300; changed = true; }
            if (changed) PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    // ---------------------------------------------------------------- fondos de las zonas
    // Cada zona del bosque es una tira por capa (Cielo, Medio, Suelo, Frente) con el sprite repetido
    // exactamente a lo largo de su tramo, así termina justo donde empieza la zona siguiente.
    // Se dibuja por encima de las baldosas de la cripta (que siguen debajo y solo se ven desde x=100).
    const float SUELO_Y = 1.46f;      // altura del piso de la cripta en el mundo
    const float SUELO_PSD = 488f;     // altura del piso en el lienzo de los fondos (desde arriba)

    static void Fondos(Scene scene)
    {
        var esc = Root(scene, "Escenario").transform;
        // [nombre del PNG, inicio, fin] en unidades del mundo (coinciden con _zoneStarts del LevelController).
        var zonas = new (string png, float desde, float hasta)[] { ("Bosque", -60f, 40f), ("BosqueProfundo", 40f, 100f), ("Cripta", 100f, 170f) };
        // Parallax: 1 = quieto respecto de la cámara (lejos), 0 = con el mundo (el piso), negativo = adelante.
        var capas = new (string nombre, int orden, float factor)[] { ("Cielo", 140, 0.9f), ("Medio", 150, 0.55f), ("Suelo", 160, 0f), ("Frente", 400, -0.25f) };
        for (int iz = 0; iz < zonas.Length; iz++)
        {
            var z = zonas[iz];
            var raiz = esc.Find("Zona_" + z.png);
            if (raiz == null) { raiz = new GameObject("Zona_" + z.png).transform; raiz.SetParent(esc, false); }
            foreach (var c in capas)
            {
                var sp = S("Fondos/" + z.png + "_" + c.nombre);
                var t = raiz.Find(c.nombre);
                if (sp == null) { if (t != null) t.gameObject.SetActive(false); continue; }
                if (t == null) { t = new GameObject(c.nombre, typeof(SpriteRenderer)).transform; t.SetParent(raiz, false); }
                t.gameObject.SetActive(true);
                var sr = t.GetComponent<SpriteRenderer>();
                sr.sprite = sp;
                sr.color = Color.white;
                // Cada zona un orden más arriba: al cruzar el borde, la siguiente se funde por encima.
                sr.sortingOrder = c.orden + iz;
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.tileMode = SpriteTileMode.Continuous;
                float alto = sp.bounds.size.y;
                sr.size = new Vector2(z.hasta - z.desde, alto);
                // Pivot abajo al centro: el piso del lienzo queda a la altura del piso de la cripta.
                float piso = (sp.rect.height - SUELO_PSD) / sp.pixelsPerUnit;
                t.position = new Vector3((z.desde + z.hasta) / 2f, SUELO_Y - piso, -0.73f);
                var px = t.GetComponent<ParallaxCapa>();
                if (px == null) px = t.gameObject.AddComponent<ParallaxCapa>();
                px.Configurar(c.factor, z.desde, z.hasta, 10f, c.nombre == "Cielo", iz == 0, iz == zonas.Length - 1);
                EditorUtility.SetDirty(px);
            }
        }
        // Fundido oscuro en cada cambio de zona, para que el corte entre fondos no sea seco.
        var fundido = S("Fondos/Transicion");
        foreach (float x in new[] { 40f, 100f })
        {
            string nombre = "Transicion_" + x.ToString("0");
            var t = esc.Find(nombre);
            if (t == null) { t = new GameObject(nombre, typeof(SpriteRenderer)).transform; t.SetParent(esc, false); }
            var sr = t.GetComponent<SpriteRenderer>();
            sr.sprite = fundido;
            sr.sortingOrder = 170;
            if (fundido == null) continue;
            var tam = fundido.bounds.size;
            t.localScale = new Vector3(7f / tam.x, 13f / tam.y, 1f);
            t.position = new Vector3(x, -5.5f, -0.73f);
        }
        // Las baldosas de la cripta traían tintes por zona; desde x=100 solo se ve la cripta, sin tinte.
        foreach (var sr in esc.GetComponentsInChildren<SpriteRenderer>(true))
            if (sr.transform.parent == esc && sr.name.Contains("_") && !sr.name.StartsWith("Transicion"))
            {
                sr.color = Color.white;
                // Con el collage de la Cripta, las baldosas del parcial quedan de más.
                sr.gameObject.SetActive(S("Fondos/Cripta_Cielo") == null);
            }
        // El grupo "UI" del parcial (HUD viejo y una copia de la cripta en x=0) ya no se usa.
        var viejo = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "UI");
        if (viejo != null) viejo.SetActive(false);
    }

    // ---------------------------------------------------------------- sala de pelea (RoomTransition de Alejo)
    // En el Bosque y el Bosque Profundo la pelea se ve sobre el collage de la zona: sin foto de sala.
    // En la Cripta va su sala (collage propio, o la foto provisoria si todavía no está), dibujada por encima de todo el recorrido (fondos hasta 170)
    // y por debajo de objetos (250) y personajes (300).
    static void SalaDePelea()
    {
        var sala = Object.FindObjectsByType<RoomTransition>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
        if (sala == null) return;
        var so = new SerializedObject(sala);
        var sprites = so.FindProperty("_roomSprites");
        for (int i = 0; i < sprites.arraySize && i < 2; i++) sprites.GetArrayElementAtIndex(i).objectReferenceValue = null;
        // Sala de la Cripta: el collage propio si ya está, si no queda la foto provisoria.
        var salaCripta = S("Fondos/Sala_Cripta");
        if (salaCripta != null && sprites.arraySize > 2) sprites.GetArrayElementAtIndex(2).objectReferenceValue = salaCripta;
        so.FindProperty("_roomSortingOrder").intValue = 200;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---------------------------------------------------------------- objetos del nivel
    static void Objetos(Scene scene)
    {
        var nivelCtl = Object.FindObjectsByType<LevelController>(FindObjectsInactive.Include, FindObjectsSortMode.None).First();
        var so = new SerializedObject(nivelCtl);
        var puntos = so.FindProperty("_points");
        var objs = so.FindProperty("_pointObjects");
        var usados = so.FindProperty("_usedSprites");
        usados.arraySize = objs.arraySize;
        for (int i = 0; i < objs.arraySize; i++)
        {
            usados.GetArrayElementAtIndex(i).objectReferenceValue = null;
            var sr = objs.GetArrayElementAtIndex(i).objectReferenceValue as SpriteRenderer;
            if (sr == null || i >= puntos.arraySize) continue;
            var kind = (PointKind)puntos.GetArrayElementAtIndex(i).FindPropertyRelative("kind").enumValueIndex;
            // Cofre: cerrado → abierto. Altar: activo → usado. Fogata: apagada → encendida.
            (string antes, string despues) = kind switch
            {
                PointKind.Chest => ("Cofre_1", "Cofre_2"),
                PointKind.Altar => ("Altar_1", "Altar_2"),
                PointKind.Bonfire => ("Fogata_2", "Fogata_1"),
                _ => (null, null),
            };
            if (antes == null) continue;
            sr.sprite = S("Objetos/" + antes);
            sr.color = Color.white;
            sr.sortingOrder = 250;
            sr.transform.localScale = Vector3.one * 0.85f;
            var pos = sr.transform.position;
            sr.transform.position = new Vector3(pos.x, -0.5f, pos.z);
            usados.GetArrayElementAtIndex(i).objectReferenceValue = S("Objetos/" + despues);
            EditorUtility.SetDirty(sr);
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
