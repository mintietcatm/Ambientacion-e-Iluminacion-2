using System.Collections.Generic;
using UnityEngine;

namespace Ambientacion.Pasillos
{
    public enum PiezaPasillo { Recto, Izquierda, Derecha }

    // Solo conserva la receta: el pasillo funciona sin ejecutar scripts en Play.
    [DisallowMultipleComponent]
    public sealed class PasilloGenerado : MonoBehaviour
    {
        [HideInInspector] public int version = 1;
        [HideInInspector] public List<PiezaPasillo> recorrido = new List<PiezaPasillo>();
        [HideInInspector] public List<GameObject> modulos = new List<GameObject>();
    }
}
