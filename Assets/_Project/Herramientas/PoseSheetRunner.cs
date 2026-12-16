#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEngine;

/// <summary>
/// Herramienta de edición (no va en el juego): dibuja al personaje solo, sobre un fondo liso, y arma tiras de cuadros.
/// Los huesos solo deforman el dibujo en Play, por eso se usa ahí.
/// Se agrega a un objeto durante el Play para sacar tiras de cuadros de un clip o de cada hueso girado.
/// Avisa que terminó dejando <see cref="Done"/> en verdadero.
/// </summary>
public class PoseSheetRunner : MonoBehaviour
{
    public bool Done { get; private set; }

    /// <summary>Un cuadro por tiempo (en segundos) del estado <paramref name="state"/>.</summary>
    public void Sheet(GameObject character, string state, float length, float[] times, string png, int size = 360)
    {
        Done = false;
        StartCoroutine(SheetRoutine(character, state, length, times, png, size));
    }

    /// <summary>Varias tiras seguidas (una por estado): prefijo + estado + .png</summary>
    public void SheetSet(GameObject character, string[] states, float[] lengths, float[][] times, string prefix, int size = 330)
    {
        Done = false;
        StartCoroutine(SetRoutine(character, states, lengths, times, prefix, size));
    }

    private IEnumerator SetRoutine(GameObject character, string[] states, float[] lengths, float[][] times, string prefix, int size)
    {
        for (int i = 0; i < states.Length; i++)
        {
            yield return SheetRoutine(character, states[i], lengths[i], times[i], prefix + states[i] + ".png", size);
        }
        Done = true;
    }

    /// <summary>El reposo y después un cuadro por hueso girado <paramref name="degrees"/>.</summary>
    public void Probe(GameObject character, string[] bones, float degrees, string png, int size = 300)
    {
        Done = false;
        StartCoroutine(ProbeRoutine(character, bones, degrees, png, size));
    }

    private IEnumerator SheetRoutine(GameObject character, string state, float length, float[] times, string png, int size)
    {
        var animators = character.GetComponentsInChildren<Animator>(true).Where(a => a.runtimeAnimatorController != null).ToList();
        var frames = new List<Texture2D>();
        foreach (float t in times)
        {
            foreach (var a in animators)
            {
                if (!a.HasState(0, Animator.StringToHash(state))) continue;
                a.enabled = true;
                a.speed = 0f;
                a.Play(state, 0, Mathf.Clamp01(t / length));
                a.Update(0f);
            }
            yield return new WaitForEndOfFrame();
            frames.Add(Render(character, size));
        }
        Write(frames, png, size);
        Done = true;
    }

    private IEnumerator ProbeRoutine(GameObject character, string[] bones, float degrees, string png, int size)
    {
        foreach (var a in character.GetComponentsInChildren<Animator>(true)) a.enabled = false;
        yield return new WaitForEndOfFrame();
        var frames = new List<Texture2D> { Render(character, size) };
        foreach (string path in bones)
        {
            var bone = path.Length == 0 ? character.transform : character.transform.Find(path);
            var rest = bone.localRotation;
            bone.localRotation = rest * Quaternion.Euler(0f, 0f, degrees);
            yield return new WaitForEndOfFrame();
            frames.Add(Render(character, size));
            bone.localRotation = rest;
        }
        Write(frames, png, size);
        Done = true;
    }

    private static Texture2D Render(GameObject character, int size)
    {
        var main = Camera.main;
        var all = Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var mine = new HashSet<SpriteRenderer>(character.GetComponentsInChildren<SpriteRenderer>());
        var hidden = all.Where(r => r.enabled && !mine.Contains(r)).ToList();
        foreach (var r in hidden) r.enabled = false;

        var bounds = mine.First(r => r.enabled).bounds;
        foreach (var r in mine) if (r.enabled) bounds.Encapsulate(r.bounds);

        var cameraObject = Object.Instantiate(main.gameObject);
        foreach (var shake in cameraObject.GetComponents<CameraShake>()) Object.DestroyImmediate(shake);
        var cam = cameraObject.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.28f, 0.3f, 0.33f);
        float distance = Mathf.Abs(main.transform.position.z - bounds.center.z);
        float half = Mathf.Max(bounds.extents.x, bounds.extents.y) * 1.15f;
        cam.fieldOfView = 2f * Mathf.Atan(half / distance) * Mathf.Rad2Deg;
        cam.transform.position = new Vector3(bounds.center.x, bounds.center.y, main.transform.position.z);
        cam.transform.rotation = Quaternion.identity;
        var rt = RenderTexture.GetTemporary(size, size, 24);
        cam.targetTexture = rt;
        cam.Render();

        var previous = RenderTexture.active;
        RenderTexture.active = rt;
        var texture = new Texture2D(size, size, TextureFormat.RGB24, false);
        texture.ReadPixels(new Rect(0, 0, size, size), 0, 0);
        texture.Apply();
        RenderTexture.active = previous;
        cam.targetTexture = null;
        RenderTexture.ReleaseTemporary(rt);
        Object.DestroyImmediate(cameraObject);
        foreach (var r in hidden) r.enabled = true;
        return texture;
    }

    private static void Write(List<Texture2D> frames, string pngPath, int size)
    {
        int columns = Mathf.Min(frames.Count, 6);
        int rows = Mathf.CeilToInt(frames.Count / (float)columns);
        var sheet = new Texture2D(columns * size, rows * size, TextureFormat.RGB24, false);
        for (int i = 0; i < frames.Count; i++)
        {
            int x = (i % columns) * size;
            int y = (rows - 1 - i / columns) * size;
            sheet.SetPixels(x, y, size, size, frames[i].GetPixels());
            Object.DestroyImmediate(frames[i]);
        }
        File.WriteAllBytes(pngPath, sheet.EncodeToPNG());
        Object.DestroyImmediate(sheet);
    }
}
#endif
