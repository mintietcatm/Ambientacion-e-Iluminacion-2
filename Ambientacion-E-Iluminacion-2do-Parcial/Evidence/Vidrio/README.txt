Vidrio transparente - GalaxyWindow

FakeInterior usa ahora Surface Type Transparent y mezcla Alpha.
Alpha = lerp(Glass Opacity, 1, alpha de la textura del marco).
Glass Opacity = 0.10; el marco permanece opaco y la suciedad de la textura
conserva una opacidad parcial. El control aparece en el material compartido.
Se redujeron el tinte y la emisión del fondo para evitar el aspecto blanco.
La misma configuración se aplica a las 34 ventanas sin duplicar materiales.

antes.png / despues.png: mismo material y vista de frente.
fondo-0.png / fondo-1.png: plano rojo/azul detrás del vidrio, respectivamente.
Prueba de transmisión: el píxel central cambia de RGB (1,.620,.698) a
(.608,.620,1), mientras un píxel del marco conserva (.494,.490,.522).
Esto comprueba que se ve a través del vidrio y el marco sigue siendo opaco.

Validaciones finales:
- XP-25 PASS: renderizado desde tres ángulos y tres profundidades, sin
  errores del shader.
- XP-40 PASS: 34 encuadres diferentes; diferencia mínima .005815519;
  repetición 0; cambio de ángulo .1579601.
Las capturas de XP-25 y XP-40 fueron regeneradas con este material final.
