using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

// Render the shared material at the actual window pivots, with identical local
// views. Differences must come from the lookup, not camera angle or lighting.
public static class FakeInteriorVariationValidation
{
    const string Output = "Evidence/XP-40";

    [MenuItem("Tools/Fake Interior/Validar XP-40")]
    public static void Run()
    {
        Directory.CreateDirectory(Output);
        var report = new StringBuilder();
        var sharedGlass = AssetDatabase.LoadAssetAtPath<Material>(
            "Assets/MichelleRamirez_2doParcial/Shader Graphs_FakeInterior.mat");
        if (sharedGlass == null) throw new Exception("No se encontró el material de vidrio.");
        var windows = UnityEngine.Object.FindObjectsByType<MeshRenderer>(
            FindObjectsInactive.Include, FindObjectsSortMode.None)
            // Include loose Quads too: the object name does not define a window.
            .Where(r => r.sharedMaterial == sharedGlass)
            .OrderBy(r => r.transform.position.x).ThenBy(r => r.transform.position.z).ToArray();
        Mesh mesh = null;
        Texture2D sheet = null;
        bool asyncCompilation = ShaderUtil.allowAsyncCompilation;
        try
        {
            ShaderUtil.allowAsyncCompilation = false;
            if (windows.Length == 0) throw new Exception("Abre la escena con GalaxyWindow.");
            if (windows.Any(w => w.transform.Find("GalaxyBackdrop") == null))
                throw new Exception("Hay ventanas sin capa de fondo: " + string.Join(", ",
                    windows.Where(w => w.transform.Find("GalaxyBackdrop") == null).Select(w => w.name)));
            var material = windows[0].sharedMaterial;
            if (windows.Any(w => w.sharedMaterial != material || w.isPartOfStaticBatch))
                throw new Exception("Se espera el mismo material y un pivot por ventana sin static batching.");
            mesh = new Mesh();
            mesh.vertices = new[] { new Vector3(-1,-1,0), new Vector3(1,-1,0), new Vector3(1,1,0), new Vector3(-1,1,0) };
            mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            mesh.normals = Enumerable.Repeat(Vector3.back, 4).ToArray();
            mesh.tangents = Enumerable.Repeat(new Vector4(1,0,0,-1), 4).ToArray();
            mesh.triangles = new[] { 0,2,1,0,3,2 };
            mesh.RecalculateBounds();
            sheet = new Texture2D(6 * 256, ((windows.Length + 5) / 6) * 256, TextureFormat.RGB24, false);
            var captures = new Color[windows.Length][];
            for (int i = 0; i < windows.Length; i++)
            {
                var pivot = windows[i].transform.position;
                var image = Capture(mesh, material, pivot, 0);
                try
                {
                    captures[i] = image.GetPixels();
                    sheet.SetPixels((i % 6) * 256, sheet.height - (i / 6 + 1) * 256, 256, 256, captures[i]);
                    report.AppendLine(i + ": " + windows[i].name + " pivot=" + pivot.ToString("F3"));
                }
                finally { UnityEngine.Object.DestroyImmediate(image); }
            }
            float minimum = float.MaxValue;
            for (int i = 0; i < windows.Length; i++)
                for (int j = i + 1; j < windows.Length; j++)
                    minimum = Mathf.Min(minimum, Difference(captures[i], captures[j]));
            if (minimum < .005f) throw new Exception("Hay ventanas clonadas: diferencia=" + minimum);
            var repeat = Capture(mesh, material, windows[0].transform.position, 0);
            float repeatError;
            try { repeatError = Difference(captures[0], repeat.GetPixels()); }
            finally { UnityEngine.Object.DestroyImmediate(repeat); }
            if (repeatError > .002f) throw new Exception("El encuadre no es estable: " + repeatError);
            var angled = Capture(mesh, material, windows[0].transform.position, 25);
            float parallax;
            try { parallax = Difference(captures[0], angled.GetPixels()); }
            finally { UnityEngine.Object.DestroyImmediate(angled); }
            if (parallax < .005f) throw new Exception("No cambia la vista al mover la cámara.");
            var errors = ShaderUtil.GetShaderMessages(material.shader).Where(m => m.severity.ToString() == "Error").ToArray();
            if (errors.Length != 0) throw new Exception(string.Join("\n", errors.Select(e => e.message)));
            sheet.Apply();
            File.WriteAllBytes(Output + "/windows.png", sheet.EncodeToPNG());
            report.AppendLine("PASS: " + windows.Length + " ventanas, mismo material y cubemap; todos los pares tienen encuadres distintos.");
            report.AppendLine("Diferencia mínima entre pares=" + minimum + "; repetición=" + repeatError + "; cambio de ángulo=" + parallax);
        }
        catch (Exception ex) { report.AppendLine("FAIL: " + ex); Debug.LogException(ex); }
        finally
        {
            ShaderUtil.allowAsyncCompilation = asyncCompilation;
            if (mesh != null) UnityEngine.Object.DestroyImmediate(mesh);
            if (sheet != null) UnityEngine.Object.DestroyImmediate(sheet);
            File.WriteAllText(Output + "/validation.txt", report.ToString());
            Debug.Log("XP-40: " + report);
        }
    }

    static float Difference(Color[] a, Color[] b)
    {
        float difference = 0;
        int count = 0;
        // Interior only: ignore the unchanged frame and background.
        for (int y = 90; y < 166; y++)
            for (int x = 90; x < 166; x++)
            {
                var d = a[y * 256 + x] - b[y * 256 + x];
                difference += Mathf.Abs(d.r) + Mathf.Abs(d.g) + Mathf.Abs(d.b);
                count += 3;
            }
        return difference / count;
    }

    static Texture2D Capture(Mesh mesh, Material material, Vector3 pivot, float angle)
    {
        var preview = new PreviewRenderUtility();
        try
        {
            preview.camera.fieldOfView = 35;
            preview.camera.nearClipPlane = .01f;
            preview.camera.farClipPlane = 50;
            var hd = preview.camera.GetComponent<HDAdditionalCameraData>();
            if (hd == null) hd = preview.camera.gameObject.AddComponent<HDAdditionalCameraData>();
            hd.volumeLayerMask = 0;
            preview.camera.transform.position = pivot + Quaternion.Euler(0, angle, 0) * new Vector3(0,0,-4);
            preview.camera.transform.LookAt(pivot);
            preview.BeginStaticPreview(new Rect(0,0,256,256));
            // Match GalaxyWindow: opaque fake interior behind transparent glass.
            var backdrop = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/MichelleRamirez_2doParcial/GalaxyWindow_Backdrop.mat");
            if (backdrop != null)
                preview.DrawMesh(mesh, Matrix4x4.Translate(pivot), backdrop, 0);
            preview.DrawMesh(mesh, Matrix4x4.Translate(pivot), material, 0);
            preview.Render(true);
            return preview.EndStaticPreview();
        }
        finally { preview.Cleanup(); }
    }
}
