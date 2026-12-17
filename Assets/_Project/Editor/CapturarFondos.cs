using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Renderiza la cámara principal (solo el mundo, sin UI) en varios puntos del nivel
/// y guarda PNG en Logs/fondos para revisar los fondos sin entrar en Play.
/// </summary>
public static class CapturarFondos
{
    public static void IntegrarYCapturar() { IntegrarArte.Build(); Capturar(); }

    [MenuItem("Herramientas/Capturar fondos")]
    public static void Capturar()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        var cam = Camera.main;
        var rig = cam.transform.parent;
        Vector3 inicio = rig.position;
        Directory.CreateDirectory("Logs/fondos");
        var rt = new RenderTexture(1920, 1080, 24);
        var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        foreach (float x in new[] { 0f, 20f, 36f, 40f, 44f, 60f, 80f, 96f, 100f, 104f })
        {
            rig.position = new Vector3(x, inicio.y, inicio.z);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            File.WriteAllBytes($"Logs/fondos/x{x:000}.png", tex.EncodeToPNG());
        }
        cam.targetTexture = null;
        RenderTexture.active = null;
        rig.position = inicio;
        Debug.Log("CapturarFondos listo");
    }
}
