using System;
using System.Collections.Generic;
using System.Text;
using Ambientacion.Pasillos;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ambientacion.EditorPasillos
{
    public static class GeneradorPasillos
    {
        public const string Carpeta = "Assets/SciFi Warehouse Kit/Prefabs/Structures/Corridors/";
        public const string Recto = Carpeta + "Corridor Passthrough Lights.prefab";
        public const string Esquina = Carpeta + "Corridor Corner Lights.prefab";
        public struct Colocacion
        {
            public PiezaPasillo pieza;
            public Vector3 posicion, entrada, codo, salida;
            public Quaternion rotacion;
        }

        // Puertos medidos en las mallas del kit, en coordenadas del prefab.
        // El recto ocupa 6x6; la esquina ocupa tres celdas de 6x6 en L.
        public static List<Colocacion> Planificar(IList<PiezaPasillo> receta)
        {
            if (receta == null || receta.Count == 0 || receta.Count > 100)
                throw new ArgumentException("Usa entre 1 y 100 piezas.");
            var resultado = new List<Colocacion>();
            var celdas = new List<Vector3>();
            var cursor = Vector3.zero;
            float rumbo = 0;
            foreach (var pieza in receta)
            {
                if (!Enum.IsDefined(typeof(PiezaPasillo), pieza)) throw new ArgumentException("Pieza desconocida.");
                bool recta = pieza == PiezaPasillo.Recto;
                bool derecha = pieza == PiezaPasillo.Derecha;
                var giro = Quaternion.Euler(0, rumbo + (recta ? 0 : derecha ? 180 : -90), 0);
                var entrada = recta ? new Vector3(3, 0, 0) : derecha ? new Vector3(3, 0, 6) : new Vector3(-6, 0, -3);
                var salida = recta ? new Vector3(3, 0, 6) : derecha ? new Vector3(-6, 0, -3) : new Vector3(3, 0, 6);
                var posicion = cursor - giro * entrada;
                var nuevas = recta ? new[] { new Vector3(3, 0, 3) } : new[] {
                    new Vector3(3, 0, 3), new Vector3(3, 0, -3), new Vector3(-3, 0, -3) };
                foreach (var local in nuevas)
                {
                    var centro = posicion + giro * local;
                    foreach (var anterior in celdas)
                        if (Mathf.Abs(centro.x - anterior.x) < 5.99f && Mathf.Abs(centro.z - anterior.z) < 5.99f)
                            throw new ArgumentException("El recorrido se cruza consigo mismo en la pieza " + (resultado.Count + 1) + ". Cambia los giros.");
                    celdas.Add(centro);
                }
                resultado.Add(new Colocacion { pieza = pieza, posicion = posicion, rotacion = giro,
                    entrada = cursor, codo = recta ? cursor : posicion + giro * new Vector3(3, 0, -3),
                    salida = posicion + giro * salida });
                cursor = posicion + giro * salida;
                if (!recta) rumbo += derecha ? 90 : -90;
            }
            return resultado;
        }

        public static GameObject Cargar(PiezaPasillo pieza)
        {
            string ruta = pieza == PiezaPasillo.Recto ? Recto : Esquina;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            if (prefab == null) throw new InvalidOperationException("Falta el prefab: " + ruta + ". Importa Sci-Fi Construction Kit conservando sus .meta.");
            foreach (var mesh in prefab.GetComponentsInChildren<MeshFilter>(true))
                if (mesh.sharedMesh == null) throw new InvalidOperationException("Falta una malla en " + ruta + ": " + mesh.name);
            return prefab;
        }

        public static PasilloGenerado Generar(string nombre, Vector3 origen, float angulo, IList<PiezaPasillo> receta)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("Genera en modo edición y espera a que termine la compilación.");
            if (PrefabStageUtility.GetCurrentPrefabStage() != null)
                throw new InvalidOperationException("Sal del modo Prefab y abre la escena del juego.");
            var escena = SceneManager.GetActiveScene();
            if (!escena.IsValid() || !escena.isLoaded) throw new InvalidOperationException("Abre una escena primero.");
            var plan = Planificar(receta);
            foreach (var paso in plan) Cargar(paso.pieza);
            Undo.IncrementCurrentGroup();
            int grupo = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Generar pasillo");
            try
            {
                var root = new GameObject(string.IsNullOrWhiteSpace(nombre) ? "Pasillo generado" : nombre.Trim());
                SceneManager.MoveGameObjectToScene(root, escena);
                Undo.RegisterCreatedObjectUndo(root, "Generar pasillo");
                Undo.RecordObject(root.transform, "Posicionar entrada");
                root.transform.SetPositionAndRotation(origen, Quaternion.Euler(0, angulo, 0));
                var datos = Undo.AddComponent<PasilloGenerado>(root);
                var creados = new List<GameObject>();
                for (int i = 0; i < plan.Count; i++)
                {
                    var paso = plan[i];
                    var modulo = (GameObject)PrefabUtility.InstantiatePrefab(Cargar(paso.pieza), root.transform);
                    Undo.RegisterCreatedObjectUndo(modulo, "Crear módulo");
                    Undo.RecordObject(modulo, "Nombrar módulo");
                    Undo.RecordObject(modulo.transform, "Conectar módulo");
                    modulo.name = (i + 1).ToString("00") + " " + paso.pieza;
                    modulo.transform.localPosition = paso.posicion;
                    modulo.transform.localRotation = paso.rotacion;
                    modulo.transform.localScale = Vector3.one;
                    // Las esquinas del paquete no traen colliders. Completar únicamente
                    // las superficies estructurales de la instancia, sin editar el asset.
                    foreach (var mesh in modulo.GetComponentsInChildren<MeshFilter>(true))
                    {
                        if (!(mesh.name.Contains("Floor") || mesh.name.Contains("Walls") || mesh.name.Contains("Ceiling"))) continue;
                        if (mesh.GetComponent<Collider>() != null) continue;
                        var collider = Undo.AddComponent<MeshCollider>(mesh.gameObject);
                        Undo.RecordObject(collider, "Asignar malla de colisión");
                        collider.sharedMesh = mesh.sharedMesh;
                        PrefabUtility.RecordPrefabInstancePropertyModifications(collider);
                    }
                    PrefabUtility.RecordPrefabInstancePropertyModifications(modulo.transform);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(modulo);
                    creados.Add(modulo);
                }
                // Registrar al final: RegisterCreatedObjectUndo vacía los registros
                // pendientes; una lista escrita durante el bucle quedaría incompleta al rehacer.
                Undo.RecordObject(datos, "Guardar receta");
                datos.recorrido = new List<PiezaPasillo>(receta);
                datos.modulos = creados;
                EditorUtility.SetDirty(datos);
                Undo.FlushUndoRecordObjects();
                EditorSceneManager.MarkSceneDirty(escena);
                Undo.CollapseUndoOperations(grupo);
                Selection.activeGameObject = root;
                return datos;
            }
            catch { Undo.RevertAllDownToGroup(grupo); throw; }
        }

        public static string Revisar(PasilloGenerado datos, out bool correcto)
        {
            correcto = false;
            if (datos == null) return "Selecciona el grupo que creó el generador.";
            var errores = new StringBuilder();
            List<Colocacion> plan;
            try { plan = Planificar(datos.recorrido); }
            catch (Exception e) { return e.Message; }
            if (datos.version != 1) errores.AppendLine("Versión de receta no compatible.");
            if (datos.transform.localScale != Vector3.one) errores.AppendLine("La escala del grupo debe ser 1,1,1.");
            if (datos.transform.parent != null) errores.AppendLine("El grupo debe permanecer en la raíz de la escena.");
            if (datos.modulos.Count != plan.Count || datos.transform.childCount != plan.Count)
                errores.AppendLine("La cantidad de módulos no coincide con la receta.");
            int colisionadores = 0;
            for (int i = 0; i < plan.Count; i++)
            {
                var modulo = i < datos.modulos.Count ? datos.modulos[i] : null;
                if (modulo == null) { errores.AppendLine("Falta el módulo " + (i + 1)); continue; }
                var paso = plan[i];
                if (modulo.transform.parent != datos.transform || Vector3.Distance(modulo.transform.localPosition, paso.posicion) > .001f ||
                    Quaternion.Angle(modulo.transform.localRotation, paso.rotacion) > .01f || modulo.transform.localScale != Vector3.one)
                    errores.AppendLine("Transformación o unión incorrecta: " + modulo.name);
                if (!modulo.activeSelf) errores.AppendLine("Módulo desactivado: " + modulo.name);
                string esperado = paso.pieza == PiezaPasillo.Recto ? Recto : Esquina;
                if (PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(modulo) != esperado)
                    errores.AppendLine("Referencia al prefab incorrecta: " + modulo.name);
                foreach (var t in modulo.GetComponentsInChildren<Transform>(true))
                    if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0)
                        errores.AppendLine("Script faltante: " + t.name);
                foreach (var m in modulo.GetComponentsInChildren<MeshFilter>(true))
                    if (m.sharedMesh == null) errores.AppendLine("Malla faltante: " + m.name);
                foreach (var r in modulo.GetComponentsInChildren<Renderer>(true))
                    foreach (var m in r.sharedMaterials)
                        if (m == null || m.shader == null || !m.shader.isSupported || m.shader.name == "Hidden/InternalErrorShader")
                            errores.AppendLine("Material o shader inválido: " + r.name);
                int activos = 0;
                foreach (var c in modulo.GetComponentsInChildren<Collider>(true))
                {
                    if (c.enabled && c.gameObject.activeInHierarchy && !c.isTrigger) activos++;
                    if (c is MeshCollider mc && mc.sharedMesh == null) errores.AppendLine("MeshCollider sin malla: " + c.name);
                }
                colisionadores += activos;
                if (activos == 0) errores.AppendLine("Sin colisión sólida: " + modulo.name);
            }
            correcto = errores.Length == 0;
            return correcto ? "Revisión correcta: " + plan.Count + " módulos conectados, " + colisionadores +
                " colliders sólidos; prefabs, mallas y materiales válidos.\nRevisa visualmente las uniones y la separación del escenario existente antes de guardar." : errores.ToString();
        }
    }
}
