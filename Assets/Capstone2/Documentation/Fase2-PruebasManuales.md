# Fase 2 — Comprobaciones manuales en Meta Quest 2/3

Escena: `Assets/Capstone2/Scenes/CapstoneVR_Prototype.unity`.

La escena nueva del Chemistry Lab se documenta en [ChemistryLab-Implementacion.md](ChemistryLab-Implementacion.md), con su reporte independiente de validación.

La locomoción se compiló y verificó en Play Mode: 29 comprobaciones aprobadas usando mandos Oculus Touch simulados a través del Input System real. Se comprobó caminar, desplazarse lateralmente, teleportar al soltar el joystick derecho, cancelar, evitar destinos inválidos, girar por pasos y pulsar botones de UI con ambos mandos mientras la cabeza mira hacia otro lado. No se generó un APK ni se verificó un visor físico. Reporte: [TeleportValidation.json](TeleportValidation.json).

El joystick izquierdo controla caminar en relación con la orientación del visor. El joystick derecho controla teleportación y giro por pasos. Los rayos de UI y el arco de teleportación salen de los controles. El piso real conserva `TeleportationArea`; la selección se cancela antes de ocultar el arco al pulsar Grip, para evitar confirmar un salto al cancelarlo.

## Preparación y ubicación

1. Abre el proyecto y la escena indicada. Revisa la consola después de que Unity importe los archivos.
2. Localiza `Estación 01 - Microscopio` y `Estación 02 - Partículas 3D` en la jerarquía. Mueve y gira cada raíz para ubicarlas; comprueba que su interfaz, mesa o soporte y visor se desplazan juntos. Conserva la escala de las raíces en `(1, 1, 1)`.
3. Usa Quest Link o una instalación en el visor preparada por ti. Las comprobaciones de los mandos y de rendimiento deben hacerse en el dispositivo.

## Teleportación y mandos

4. Con el joystick izquierdo, camina hacia delante, hacia atrás y hacia los lados. Suéltalo y confirma que el jugador se detiene. La dirección de avance se orienta con el visor; no debe activarse teleportación desde ese joystick.
5. Apunta al suelo con el control derecho y empuja su joystick hacia delante. Debe aparecer un arco desde ese control. Cambia su orientación manteniendo la cabeza quieta: el destino debe seguir al mando. Suelta el joystick para teleportar. Repite entre ambas estaciones; mantener el joystick no debe caminar ni ejecutar el salto anticipadamente.
6. Mientras apuntas para teletransportarte, pulsa el botón de agarre lateral: debe cancelar el salto. Apunta también a paredes, mesas y fuera del suelo habilitado: esos puntos no deben aceptar destinos.
7. Inclina el joystick derecho hacia los lados: debe girar por pasos. Comprueba que los movimientos reales de cabeza y mandos siguen correctamente el visor.
8. Después de teletransportarte, selecciona botones de ambas interfaces con el gatillo de cada mando. Confirma que el rayo UI sale del control correspondiente, incluso mirando hacia otro lado, y que no se queda activo el arco de teleportación.
9. Confirma que ya no aparecen las instrucciones WASD, ratón, E ni Esc y que esas teclas no controlan al jugador.

## Microscopio

10. Selecciona el microscopio con el botón de agarre lateral (Grip), o pulsa `Abrir microscopio` con el gatillo frontal: debe abrir el selector. Cada tarjeta debe mostrar únicamente el identificador de muestra, por ejemplo `M-001`.
11. Avanza y retrocede por todas las páginas, incluida la última página incompleta. Selecciona muestras de páginas diferentes y confirma que se carga la fotografía correspondiente sin deformarse.
12. Comprueba que hay 31 muestras en seis páginas y que la última contiene solo M-106; M-118 y las fotografías fuera de lista.txt no deben aparecer.
13. Usa `Cambiar muestra` y `Cerrar microscopio`, y vuelve a abrirlo. El catálogo 3D debe conservar el modelo y su información durante estas acciones.
14. Comprueba que la pantalla de observación contiene la fotografía, su número, las partículas, la fecha y una oración sobre salud. En el catálogo 3D, las siete coincidencias con la lista deben incluir descripción, salud, muestras relacionadas y fuentes.

## Partículas 3D y ácaro

15. La estación 3D debe mostrar un modelo al comenzar. Usa `Siguiente modelo` y `Modelo anterior` para recorrer los cinco modelos y volver al primero.
16. Busca `Muestra 005 · Ácaro`. Revisa que se vea completo, centrado sobre su soporte y con textura de color, relieve y acabado superficial. No debe aparecer magenta ni completamente blanco.
17. Todos los modelos deben girar solos, aproximadamente una vuelta cada 18 segundos, sobre el eje Z local. No debe haber botones para girar, ampliar, reducir ni restablecer.
18. En cada modelo, recorre las tres páginas con `Página anterior` y `Página siguiente`. El indicador debe recorrer `1 / 3`, `2 / 3`, `3 / 3`. Cambiar de modelo debe volver a la primera página de sus datos.
19. Cambia de fotografía en el microscopio mientras observas un modelo: el catálogo debe conservar su modelo y su página. Cambia después de modelo: el microscopio debe conservar su fotografía.
20. Desde la distancia de uso en el visor, revisa que los textos se lean, que no estén cortados ni superpuestos y que los botones se resalten al apuntarlos. Ajusta la ubicación de las raíces para evitar que las interfaces intersecten el entorno.
21. En Quest 2 y Quest 3, recorre repetidamente todos los modelos y observa la fluidez, los tiempos de cambio y el uso de memoria. El ácaro conserva la geometría del FBX de referencia; esta fase no incluye una reducción de polígonos ni una medición de rendimiento.

## Referencias de implementación

- Locomoción: configuración de `AirQualityVR-Collab/Assets/AirQualityVR-scene.unity` y su XR Origin de Starter Assets 3.2.1, adaptada al rig XRI 3.3.0 existente. Izquierdo: movimiento continuo. Derecho: teleport al soltar y giro por pasos. El arco usa el origen del control, con trayectoria parabólica. El collider del piso visible declara `TeleportationArea` y su proveedor de locomoción.
- UI: sprite `Round Radius 10.png` y patrón de paneles espaciales/páginas de `assets/Assets/VRTemplateAssets`. Se reutilizan recursos visuales sin importar el proyecto completo.
- Ácaro: `AirQualityVR-Collab/Assets/Assets 3d proyecto/Ácaro/base_basic_pbr.fbx`, con los mapas `texture_diffuse`, `texture_normal`, `texture_metallic` y `texture_roughness`. El material es URP Lit; el mapa generado `Acaro_MetallicSmoothness.png` contiene metallic en R y `1 - roughness` en A.
- Rotación: lógica del archivo suministrado en `Downloads/31oct capstone/Rotationz.cs`: 20 grados por segundo sobre Z local. Su clase original se llamaba `RotateZ`; se renombró a `Rotationz` para coincidir con el archivo y permitir su asociación en Unity.
- Los cuatro modelos originales mantienen identificadores de muestra. No se asignaron identificaciones biológicas ni correspondencias con fotografías que no estaban confirmadas en los datos existentes.

El menú `Capstone 2 > Abrir lista de comprobaciones manuales` permite localizar este archivo. El antiguo validador automático de escritorio se retiró porque sus comprobaciones dependían de controles y funciones eliminados.

El menú `Capstone 2 > Probar controles y locomoción en Play Mode` repite la prueba de integración de teleport y escribe el resultado en `.utmp/TeleportValidation.json`. Prueba los eventos reales de joystick, selección del piso, liberación del joystick, traslado con el proveedor de XRI, cancelación, obstáculos y giro por pasos. Las poses del visor y los mandos, y la disponibilidad de tracking, se simulan únicamente dentro de esa sesión; los cambios de prueba no se guardan en la escena.
