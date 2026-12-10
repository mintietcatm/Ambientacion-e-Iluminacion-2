XP-40 - Variación estable de fondos de GalaxyWindow

La misma imagen Galaxy.psd se consulta con un giro horizontal calculado a
partir de la posición absoluta de cada ventana. El giro se aplica después de
la intersección del fake interior: no modifica profundidad, marco ni geometría.
No utiliza tiempo, aleatoriedad por frame ni materiales duplicados.

Repetir: abrir MichelleRamirez_2doParcial.unity y ejecutar
Tools > Fake Interior > Validar XP-40, y después Validar XP-25.

windows.png: 34 renders del mismo material, misma malla y mismo ángulo local,
en las posiciones reales de las ventanas. Orden de izquierda a derecha y de
arriba abajo; los nombres y posiciones están en validation.txt.
Se compararon todos los pares, no solamente vecinos.
pasillo_1.png: captura de varias ventanas en la escena original.

Comprobaciones realizadas en Unity 6000.4.9f1:
- XP-40 PASS: 34 fondos distintos, diferencia mínima RGB media 0.007838294.
- Repetir la captura: diferencia 0.
- Cambiar el ángulo de cámara: diferencia 0.1797314.
- Edit, Play y reapertura de la escena: el PNG de las 34 ventanas conserva
  exactamente el mismo SHA-256:
  A8023FF93AED99674577FED8A07794635B456D6295E057276A476C55BC935DF8
- XP-25 PASS: tres ángulos y tres profundidades, sin errores de shader.
- Consola sin errores después de las pruebas.

GalaxyWindow actualmente no usa static batching. Conservar esa configuración:
la variación necesita la matriz de cada objeto para obtener su posición.
