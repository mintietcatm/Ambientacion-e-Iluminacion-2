Mejora visual de partículas del pasillo

El antiguo humo naranja se sustituyó por un efecto en tres capas:
llamas con silueta irregular y color por edad, humo gris de baja opacidad,
y brasas pequeñas. Las chispas del techo ahora son cortas, tienen gravedad
y se apagan durante su caída.

Se crearon máscaras procedurales de llama, humo y brasa de 256x256,
y materiales independientes. El shader usa alpha de textura por alpha
de partícula, sin depender de los canales UV auxiliares del material anterior.
Los shaders originales y sus texturas se conservaron.

Se actualizaron Smoke Particle.prefab y Particle System.prefab y las cinco
instancias originales de la escena. Se añadieron dos emisores hijos al fuego.
El fuego se separó 28 cm de la pared para evitar partículas ocultas dentro.

Reaplicar ajustes: Tools > Efectos > Mejorar partículas del pasillo.
La escena y los assets están guardados.

Verificación en Play durante 15 segundos: los siete emisores están activos,
con entre 7 y 32 partículas vivas cada uno; sin errores de shader ni consola.
Los datos de esa captura están en validation.txt.
play-final.png: efecto con el posprocesado de la escena.
vista-editor.png: forma de las llamas en Scene View.
