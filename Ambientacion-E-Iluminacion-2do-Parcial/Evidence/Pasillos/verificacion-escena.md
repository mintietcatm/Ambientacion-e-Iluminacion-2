# Comprobación en la escena del juego

- Editor: Unity `6000.4.9f1`, modo edición.
- Escena guardada: `Assets/MichelleRamirez_2doParcial/MichelleRamirez_2doParcial.unity`.
- Grupo: **Pasillo generado**. Entrada `(35, 0, 0)`, dirección Y `0°`, escala `(1, 1, 1)`.
- Receta: Recto, Recto, Derecha, Recto, Recto, Izquierda, Recto.
- Resultado del botón **Revisar resultado**: **7 módulos conectados, 26 colliders sólidos; prefabs, mallas y materiales válidos**.
- Se comprobó visualmente el recorrido, ambas esquinas y la separación del grupo respecto a los pasillos anteriores. El ejemplo es un recorrido independiente; no conecta automáticamente con el controlador del jugador.
- Se guardó la escena y se comprobó que contiene una sola receta de `PasilloGenerado` con sus siete referencias a módulos.
- Las pruebas de `pruebas.txt` verificaron ambos giros, suelo sólido, paso libre mediante raycasts, detección de una pieza desplazada, rechazo de un recorrido superpuesto y deshacer/rehacer.
- No se hizo una prueba de recorrido con el personaje en Play Mode.

Video: [demostracion-pasillos.mp4](demostracion-pasillos.mp4). Muestra abrir el plugin desde Tools, generar el pasillo, la vista de revisión, la validación y los módulos en Hierarchy. Sin narración ni audio.

Durante el ajuste de Scene apareció una advertencia HDRP/DX12 sobre `_WaterCameraHeightBuffer`. La vista de revisión desactiva el postprocesado, la niebla, la iluminación y los gizmos solo para la cámara de Scene; no modifica los materiales ni el pipeline del juego. No se registraron errores de compilación C# en los scripts finales del generador.
