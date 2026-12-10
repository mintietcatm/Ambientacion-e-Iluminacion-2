Corrección del salto - MichelleRamirez_2doParcial

Causa: PlayerArmature y los pisos compartían la capa 8, y GroundLayers
incluía todas las capas. Physics.CheckSphere detectaba el CharacterController
del propio jugador incluso sin suelo, por lo que Grounded permanecía activo.

Cambio: PlayerArmature usa la capa 10 (Player). GroundLayers = 769 incluye
Default (0) y las capas de piso existentes (8 y 9), y excluye Player.
No se modificaron scripts de Starter Assets ni colliders de los pasillos.

Validación en Play, Unity 6000.4.9f1:
- Antes: la esfera de suelo devolvía únicamente PlayerArmature.
- Después: al estar en el aire Grounded es false y cae hasta el piso.
- Se inyectó una pulsación de Espacio mediante Input System: despegue,
  estado aéreo y aterrizaje correctos.
- Segundo salto tras aterrizar: correcto.
- Alturas y aterrizajes medidos en validation.txt.
- Consola sin errores al terminar las pruebas.
