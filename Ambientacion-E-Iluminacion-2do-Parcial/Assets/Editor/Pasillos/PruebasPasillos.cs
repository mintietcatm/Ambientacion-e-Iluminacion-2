using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Ambientacion.Pasillos;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ambientacion.EditorPasillos
{
    public static class PruebasPasillos
    {
        [MenuItem("Tools/Pasillos/Probar generador %#&g", false, 30)]
        public static void Ejecutar()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage() != null)
                throw new InvalidOperationException("Ejecuta la prueba en modo edición, fuera de Prefab Mode.");
            var anterior = SceneManager.GetActiveScene();
            var seleccion = Selection.objects;
            var temporal = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            int grupo = -1;
            var informe = new StringBuilder("Pruebas del generador de pasillos\n");
            try
            {
                SceneManager.SetActiveScene(temporal);
                var receta = new List<PiezaPasillo> { PiezaPasillo.Recto, PiezaPasillo.Derecha,
                    PiezaPasillo.Recto, PiezaPasillo.Izquierda, PiezaPasillo.Recto };
                var datos = GeneradorPasillos.Generar("Prueba temporal", new Vector3(17, 2, -11), 90, receta);
                grupo = Undo.GetCurrentGroup();
                string revision = GeneradorPasillos.Revisar(datos, out bool correcto);
                Exigir(correcto, revision);
                informe.AppendLine("OK: instancias reales, materiales, mallas, colliders, transformaciones y ambos giros.");
                var plan = GeneradorPasillos.Planificar(receta);
                for (int i = 0; i < plan.Count - 1; i++)
                    Exigir(Vector3.Distance(plan[i].salida, plan[i + 1].entrada) < .001f, "Unión abierta.");
                // Puntos conocidos, independientes de la posición de los prefabs de muestra.
                Exigir(Vector3.Distance(plan[1].salida, new Vector3(9, 0, 15)) < .001f, "Salida del giro derecho.");
                Exigir(Vector3.Distance(plan[3].salida, new Vector3(24, 0, 24)) < .001f, "Salida del giro izquierdo.");
                informe.AppendLine("OK: puertos contiguos y coordenadas de salida esperadas.");
                Physics.SyncTransforms();
                foreach (var paso in plan)
                {
                    var local = paso.pieza == PiezaPasillo.Recto ? (paso.entrada + paso.salida) * .5f : paso.codo;
                    var origen = datos.transform.TransformPoint(local + Vector3.up * 2);
                    bool suelo = false;
                    foreach (var hit in Physics.RaycastAll(origen, Vector3.down, 3))
                        if (hit.collider.transform.IsChildOf(datos.transform)) suelo = true;
                    Exigir(suelo, "No hay suelo sólido bajo el recorrido.");
                }
                informe.AppendLine("OK: raycasts contra el suelo de todos los módulos (grupo trasladado y girado).");
                var puntos = new List<Vector3> { Vector3.zero };
                foreach (var paso in plan)
                {
                    if (paso.pieza != PiezaPasillo.Recto) puntos.Add(paso.codo);
                    puntos.Add(paso.salida);
                }
                for (int i = 0; i < puntos.Count - 1; i++)
                {
                    var inicio = datos.transform.TransformPoint(puntos[i] + Vector3.up * 1.8f);
                    var fin = datos.transform.TransformPoint(puntos[i + 1] + Vector3.up * 1.8f);
                    var direccion = (fin - inicio).normalized;
                    foreach (var hit in Physics.RaycastAll(inicio + direccion * .02f, direccion, Vector3.Distance(inicio, fin) - .04f))
                        Exigir(!hit.collider.transform.IsChildOf(datos.transform), "El recorrido está bloqueado por " + hit.collider.name);
                }
                informe.AppendLine("OK: paso libre por el centro, ambos codos y las uniones entre módulos.");
                datos.modulos[1].transform.localPosition += Vector3.right;
                GeneradorPasillos.Revisar(datos, out correcto);
                Exigir(!correcto, "La revisión no detectó una esquina desplazada.");
                datos.modulos[1].transform.localPosition = plan[1].posicion;
                informe.AppendLine("OK: la revisión detecta uniones alteradas.");
                bool rechazado = false;
                try { GeneradorPasillos.Planificar(new List<PiezaPasillo> { PiezaPasillo.Derecha,
                    PiezaPasillo.Derecha, PiezaPasillo.Derecha, PiezaPasillo.Derecha, PiezaPasillo.Derecha }); }
                catch (ArgumentException) { rechazado = true; }
                Exigir(rechazado, "No se rechazó un recorrido superpuesto.");
                informe.AppendLine("OK: se rechaza un recorrido que vuelve sobre sí mismo.");
                Undo.FlushUndoRecordObjects();
                Undo.PerformUndo();
                Exigir(temporal.rootCount == 0, "Deshacer no eliminó todo el pasillo.");
                Undo.PerformRedo();
                var restaurado = temporal.GetRootGameObjects()[0].GetComponent<PasilloGenerado>();
                revision = GeneradorPasillos.Revisar(restaurado, out correcto);
                Exigir(correcto, "Rehacer: " + revision);
                informe.AppendLine("OK: deshacer y rehacer conservan la receta y todas las referencias.");
                informe.AppendLine("RESULTADO: todas las pruebas correctas. Falta comprobar visualmente el pasillo en la escena del juego.");
                Debug.Log("[Pasillos] " + informe);
            }
            catch (Exception e)
            {
                informe.AppendLine("ERROR: " + e.Message);
                Debug.LogError("[Pasillos] " + informe);
                throw;
            }
            finally
            {
                // Solo se revierte el grupo de esta prueba; se conserva el historial anterior.
                if (grupo >= 0) Undo.RevertAllDownToGroup(grupo);
                EditorSceneManager.CloseScene(temporal, true);
                SceneManager.SetActiveScene(anterior);
                Selection.objects = seleccion;
                Directory.CreateDirectory("Evidence/Pasillos");
                File.WriteAllText("Evidence/Pasillos/pruebas.txt", informe.ToString());
            }
        }

        static void Exigir(bool condicion, string mensaje)
        {
            if (!condicion) throw new InvalidOperationException(mensaje);
        }
    }
}
