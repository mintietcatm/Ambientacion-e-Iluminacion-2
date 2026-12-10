using System;
using System.Collections.Generic;
using Ambientacion.Pasillos;
using UnityEditor;
using UnityEngine;

namespace Ambientacion.EditorPasillos
{
    public sealed class GeneradorPasillosWindow : EditorWindow
    {
        [SerializeField] string nombre = "Pasillo generado";
        [SerializeField] Vector3 origen = new Vector3(35, 0, 0);
        [SerializeField] float angulo;
        [SerializeField] List<PiezaPasillo> recorrido = new List<PiezaPasillo> {
            PiezaPasillo.Recto, PiezaPasillo.Recto, PiezaPasillo.Derecha,
            PiezaPasillo.Recto, PiezaPasillo.Recto, PiezaPasillo.Izquierda, PiezaPasillo.Recto };
        [SerializeField] PasilloGenerado ultimo;
        [SerializeField] bool mostrarGuias = true;
        Vector2 scroll;
        string informe = "Configura el recorrido. Cada giro agrega una esquina completa del kit.";
        MessageType tipo = MessageType.Info;

        [MenuItem("Tools/Pasillos/Generador de pasillos", false, 10)]
        public static void Abrir()
        {
            var ventana = GetWindow<GeneradorPasillosWindow>("Generador de pasillos");
            ventana.minSize = new Vector2(480, 800);
            ventana.Show();
        }

        void OnEnable() { minSize = new Vector2(480, 800); SceneView.duringSceneGui += DibujarEscena; }
        void OnDisable() { SceneView.duringSceneGui -= DibujarEscena; SceneView.RepaintAll(); }
        void OnSelectionChange() { Repaint(); }

        void OnGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            GUILayout.Label("GENERADOR DE PASILLOS", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Sci-Fi Construction Kit · rectos y esquinas de 90°", EditorStyles.miniLabel);
            EditorGUILayout.Space();
            nombre = EditorGUILayout.TextField("Nombre del grupo", nombre);
            origen = EditorGUILayout.Vector3Field("Entrada del pasillo", origen);
            angulo = EditorGUILayout.FloatField("Dirección Y (grados)", angulo);
            EditorGUILayout.LabelField("0° = +Z   ·   90° = +X   ·   escala original del kit", EditorStyles.miniLabel);
            if (GUILayout.Button("Usar posición del objeto seleccionado") && Selection.activeTransform != null)
                origen = Selection.activeTransform.position;
            EditorGUILayout.Space();
            GUILayout.Label("Recorrido (en orden desde la entrada)", EditorStyles.boldLabel);
            int quitar = -1;
            for (int i = 0; i < recorrido.Count; i++)
            {
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label((i + 1).ToString("00"), GUILayout.Width(26));
                recorrido[i] = (PiezaPasillo)EditorGUILayout.EnumPopup(recorrido[i]);
                if (GUILayout.Button("↑", GUILayout.Width(28)) && i > 0)
                    (recorrido[i - 1], recorrido[i]) = (recorrido[i], recorrido[i - 1]);
                if (GUILayout.Button("↓", GUILayout.Width(28)) && i < recorrido.Count - 1)
                    (recorrido[i + 1], recorrido[i]) = (recorrido[i], recorrido[i + 1]);
                if (GUILayout.Button("−", GUILayout.Width(28))) quitar = i;
                EditorGUILayout.EndHorizontal();
            }
            if (quitar >= 0) recorrido.RemoveAt(quitar);
            using (new EditorGUI.DisabledScope(recorrido.Count >= 100))
            {
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("+ Recto")) recorrido.Add(PiezaPasillo.Recto);
                if (GUILayout.Button("+ Izquierda")) recorrido.Add(PiezaPasillo.Izquierda);
                if (GUILayout.Button("+ Derecha")) recorrido.Add(PiezaPasillo.Derecha);
                EditorGUILayout.EndHorizontal();
            }
            mostrarGuias = EditorGUILayout.Toggle("Guías en Scene", mostrarGuias);
            List<GeneradorPasillos.Colocacion> plan = null;
            string problema = null;
            try { plan = GeneradorPasillos.Planificar(recorrido); }
            catch (Exception e) { problema = e.Message; }
            DibujarMapa(plan);
            if (problema != null) EditorGUILayout.HelpBox(problema, MessageType.Warning);
            using (new EditorGUI.DisabledScope(problema != null || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling))
            {
                if (GUILayout.Button("GENERAR PASILLO", GUILayout.Height(34)))
                {
                    try
                    {
                        ultimo = GeneradorPasillos.Generar(nombre, origen, angulo, recorrido);
                        informe = GeneradorPasillos.Revisar(ultimo, out bool ok);
                        tipo = ok ? MessageType.Info : MessageType.Error;
                        SceneView.lastActiveSceneView?.FrameSelected();
                        Debug.Log("[Pasillos] " + informe, ultimo);
                    }
                    catch (Exception e) { informe = e.Message; tipo = MessageType.Error; Debug.LogError("[Pasillos] " + e.Message); }
                }
            }
            var seleccionado = Selection.activeGameObject != null ? Selection.activeGameObject.GetComponentInParent<PasilloGenerado>() : null;
            var objetivo = seleccionado != null ? seleccionado : ultimo;
            using (new EditorGUI.DisabledScope(objetivo == null))
            {
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("Revisar resultado"))
                {
                    informe = GeneradorPasillos.Revisar(objetivo, out bool ok);
                    tipo = ok ? MessageType.Info : MessageType.Error;
                    Debug.Log("[Pasillos] " + informe, objetivo);
                }
                if (GUILayout.Button("Enfocar resultado"))
                {
                    Selection.activeGameObject = objetivo.gameObject;
                    SceneView.lastActiveSceneView?.FrameSelected();
                }
                if (GUILayout.Button("Cargar receta"))
                {
                    recorrido = new List<PiezaPasillo>(objetivo.recorrido);
                    nombre = objetivo.name; origen = objetivo.transform.position; angulo = objetivo.transform.eulerAngles.y;
                }
                EditorGUILayout.EndHorizontal();
                if (GUILayout.Button("Vista de revisión (solo Scene)"))
                {
                    var vista = SceneView.lastActiveSceneView;
                    if (vista != null)
                    {
                        var bounds = new Bounds(objetivo.transform.position, Vector3.zero);
                        foreach (var renderer in objetivo.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(renderer.bounds);
                        vista.sceneLighting = false;
                        vista.sceneViewState.showFog = false;
                        vista.sceneViewState.showImageEffects = false;
                        vista.drawGizmos = false;
                        vista.LookAt(bounds.center, Quaternion.Euler(50, -40, 0), bounds.extents.magnitude * .8f, false);
                    }
                }
            }
            EditorGUILayout.HelpBox(informe, tipo);
            EditorGUILayout.LabelField("Crea un grupo nuevo. Ctrl+Z deshace la generación. Ctrl+S guarda la escena.", EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.EndScrollView();
            if (GUI.changed) SceneView.RepaintAll();
        }

        static List<Vector3> Puntos(List<GeneradorPasillos.Colocacion> plan)
        {
            var puntos = new List<Vector3> { Vector3.zero };
            foreach (var p in plan)
            {
                if (p.pieza != PiezaPasillo.Recto) puntos.Add(p.codo);
                puntos.Add(p.salida);
            }
            return puntos;
        }

        void DibujarMapa(List<GeneradorPasillos.Colocacion> plan)
        {
            var rect = GUILayoutUtility.GetRect(100, 145, GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(rect, new Color(.10f, .12f, .15f));
            if (plan == null) return;
            var puntos = Puntos(plan);
            var bounds = new Bounds(Vector3.zero, Vector3.zero);
            foreach (var p in puntos) bounds.Encapsulate(p);
            float escala = Mathf.Min((rect.width - 65) / Mathf.Max(bounds.size.x, 6), (rect.height - 40) / Mathf.Max(bounds.size.z, 6));
            Vector3 Convertir(Vector3 p) => new Vector3(rect.center.x + (p.x - bounds.center.x) * escala,
                rect.center.y - (p.z - bounds.center.z) * escala, 0);
            Handles.BeginGUI();
            Handles.color = new Color(.25f, .85f, .75f);
            var linea = new Vector3[puntos.Count];
            for (int i = 0; i < puntos.Count; i++) linea[i] = Convertir(puntos[i]);
            Handles.DrawAAPolyLine(4, linea);
            Handles.EndGUI();
            GUI.Label(new Rect(Convertir(Vector3.zero).x + 6, Convertir(Vector3.zero).y - 8, 60, 20), "Entrada", EditorStyles.whiteMiniLabel);
            GUI.Label(new Rect(rect.x + 8, rect.y + 5, 260, 20), "Vista superior · " + plan.Count + " piezas", EditorStyles.whiteMiniLabel);
        }

        void DibujarEscena(SceneView vista)
        {
            if (!mostrarGuias) return;
            List<GeneradorPasillos.Colocacion> plan;
            try { plan = GeneradorPasillos.Planificar(recorrido); } catch { return; }
            var matriz = Matrix4x4.TRS(origen, Quaternion.Euler(0, angulo, 0), Vector3.one);
            var puntos = Puntos(plan);
            for (int i = 0; i < puntos.Count; i++) puntos[i] = matriz.MultiplyPoint3x4(puntos[i] + Vector3.up * .15f);
            using (new Handles.DrawingScope(new Color(.25f, .85f, .75f)))
            {
                Handles.DrawAAPolyLine(4, puntos.ToArray());
                Handles.Label(puntos[0], "Entrada del pasillo");
                for (int i = 0; i < plan.Count; i++)
                    Handles.Label(matriz.MultiplyPoint3x4((plan[i].entrada + plan[i].salida) * .5f + Vector3.up), (i + 1) + " " + plan[i].pieza);
            }
        }
    }
}
