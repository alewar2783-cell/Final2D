using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Herramienta: lista la jerarquía de la escena con los sprites de cada Image/SpriteRenderer (para integrar arte).
public static class VolcarEscena
{
    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        var sb = new StringBuilder();
        foreach (var root in scene.GetRootGameObjects()) Dump(root.transform, sb, 0);
        System.IO.File.WriteAllText("Logs/escena.txt", sb.ToString());
    }

    static void Dump(Transform t, StringBuilder sb, int d)
    {
        var parts = t.GetComponents<Component>().Where(c => c != null && !(c is Transform)).Select(c =>
        {
            string n = c.GetType().Name;
            if (c is Image im) n += "(" + (im.sprite ? im.sprite.name : "-") + (im.color != Color.white ? " " + ColorUtility.ToHtmlStringRGBA(im.color) : "") + ")";
            if (c is SpriteRenderer sr) n += "(" + (sr.sprite ? sr.sprite.name : "-") + ")";
            if (c is TMPro.TMP_Text tx) n += "(\"" + tx.text.Replace("\n", " ").Substring(0, System.Math.Min(30, tx.text.Length)) + "\")";
            return n;
        });
        var rt = t as RectTransform;
        string size = rt != null ? $" {rt.rect.width:F0}x{rt.rect.height:F0}" : $" pos={t.position}";
        sb.AppendLine($"{new string(' ', d * 2)}{t.name}{(t.gameObject.activeSelf ? "" : " [off]")}{size} [{string.Join(",", parts)}]");
        foreach (Transform c in t) Dump(c, sb, d + 1);
    }
}
