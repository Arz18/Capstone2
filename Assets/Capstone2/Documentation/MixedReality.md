# Cámara de realidad aumentada

El módulo está integrado en `Assets/Capstone2/Scenes/Capstone2- Main Scene.unity`. La cámara azul **Camara Realidad Aumentada** ocupa el cuarto que estaba vacío, con centro en `(-12, 0.24, 10)` y entrada desde el sur. El marcador **Acceso a realidad aumentada** está en `(-12, 0.24, 6.7)`. La carcasa reutiliza la cámara azul del laboratorio y contiene un pedestal con el botón **INICIAR AR**.

## Uso con controles Quest

1. Entra en la cámara azul y apunta al botón del pedestal. Aparece el mensaje **“Presiona para ver las particulas a tu alrededor.”**
2. Pulsa el **gatillo frontal** para iniciar AR. Se oculta el laboratorio y se muestra la habitación real del visor, con las partículas virtuales a tu alrededor.
3. Apunta a una partícula y pulsa el **agarre lateral** para seleccionarla. Se detiene al apuntarla, se acerca suavemente al frente y gira continuamente 360°. No hace falta mantener apretado el agarre durante el acercamiento.
4. Vuelve a pulsar y mantén el **agarre lateral** sobre la partícula presentada para tomarla y girarla con la mano. Mientras está agarrada, el giro automático se detiene. Al soltarla, regresa suavemente a su posición de presentación.
5. La ficha pequeña al lado incluye la descripción y las páginas de efectos en la salud, muestras y fuentes que tenga el catálogo. Usa **Anterior / Siguiente** con el gatillo frontal.
6. Pulsa **CERRAR MODELO** con el gatillo para devolver esa partícula al grupo flotante y escoger otra.
7. Pulsa **VOLVER AL LABORATORIO**, o **B del control derecho**, para salir de AR. También se puede salir mientras se sostiene un modelo. En el Editor, **Escape** ejecuta la misma salida.

Los controles de **Select** de los Starter Assets están vinculados a `{GripButton}` y **UI Press** a `{TriggerButton}` en `Assets/Samples/XR Interaction Toolkit/3.3.0/Starter Assets/XRI Default Input Actions.inputactions`. Por eso las partículas se eligen y agarran con el lateral, mientras los botones de interfaz se pulsan con el gatillo.

La barra de salida se vuelve a colocar delante del usuario cuando gira lo suficiente o se aleja. La locomoción virtual queda suspendida durante AR; el seguimiento físico del visor y los controles continúa. Al salir se restauran la pose del rig, la cámara, las luces del laboratorio y los estados previos de locomoción y de los objetos. Si se suspende la aplicación al quitarse el visor, se cancela el agarre y se vuelve al laboratorio; al reanudar puede iniciarse AR desde el pedestal otra vez.

## Partículas y comportamiento

El módulo reutiliza directamente `ParticleModelViewer.catalog`; no mantiene una copia separada de las descripciones. Actualmente presenta estos 16 modelos:

- Alternaria
- Arthroconidias
- Ascosporas
- Cercospora
- Cristales de sal
- Curvularia
- Espora espinosa
- Hifas
- Nigrospora
- Polen
- Polvo del Sahara
- Spegazzinia
- Stemphylium
- Torula
- Zygosporium
- Ácaro

El polvo del Sahara reutiliza `Modelos/Polvo.fbx` y la ficha de `AirQualityVR-Collab`. Su descripción original se divide en dos páginas para que pueda leerse completa en la tarjeta AR; los efectos en la salud también conservan el texto original. La procedencia y el contenido están en `Data/SaharanDust.json`. `Capstone 2 > Añadir polvo del Sahara original` actualiza ambas escenas y el botón **16. Polvo del Sahara** sin duplicar la entrada.

En AR se conserva horizontal al flotar, presentarse, girar y regresar tras soltarlo. La cámara de magnificación usa esa misma orientación, con la cara granulada hacia arriba, y la conserva durante el giro sobre el pedestal. El material `PolvoSahara_Mineral` usa textura ocre/arena con variaciones rojizas por los óxidos descritos, pequeños granos claros y relieve fino. Su acabado es mate y no metálico. `SaharanDustAppearance` genera los mapas de color, normales y máscara mineral de 512 px; el material marrón de origen se conserva como referencia. Los colores ilustran la descripción y no representan porcentajes químicos medidos.

Los modelos se distribuyen alrededor de la posición inicial del usuario y después siguen recorridos aleatorios suaves, variando su altura, dirección y distancia. Cada partícula cambia de objetivo a su propio ritmo, mantiene una velocidad máxima inicial de **5 cm/s** y gira sobre ejes distintos. El movimiento queda acotado fuera del centro ocupado por el usuario y procura mantener separación entre modelos. Al apuntar, ese modelo detiene su desplazamiento y giro para facilitar la selección. El tamaño flotante es 29 cm, el tamaño de inspección 46 cm y el acercamiento dura 0.8 s. La presentación gira a **16°/s**, una vuelta completa cada 22.5 s. Estos valores pueden ajustarse en `MixedRealityExperience` desde el Inspector.

Los botones tienen un sonido corto y sutil al presionarlos. Cambiar de modelo en la cámara 3D y seleccionar una partícula AR reproducen dos sonidos distintos. Los clips originales están en `Assets/Capstone2/Resources/Audio`; el servicio `InteractionAudio` permanece activo al abrir o cerrar paneles y durante AR. `ButtonPressAudio` añade la respuesta de botones sin reemplazar sus acciones.

## Passthrough real y compilación

La vista real de la habitación requiere una **compilación Android para un visor Quest compatible con `XR_FB_passthrough`**. `CapstonePassthroughFeature` solicita esa extensión al runtime OpenXR y el puente nativo `Assets/Plugins/Android/CapstonePassthrough.cpp` añade una capa de passthrough debajo de las partículas. La cámara usa fondo transparente y suspende HDR y posprocesamiento mientras AR está activo; se restauran al salir. No se requiere instalar Meta SDK ni un segundo cargador OpenXR.

El proyecto utiliza Unity 6000.2.10f1, OpenXR 1.18 y XRI 3.3. La compilación nativa requiere **Android ARM64 e IL2CPP** y el soporte Android de Unity, incluido el NDK. La fuente C++ se compila dentro de `libil2cpp`; las llamadas C# utilizan `DllImport("__Internal")`. El importador del plug-in queda habilitado únicamente para Android ARM64. La preparación de compilación activa **Capstone Room Passthrough**, conserva la salida alfa de URP y añade `com.oculus.feature.PASSTHROUGH` al manifiesto Android generado.

Si el visor o la sesión OpenXR no admite passthrough, el mensaje del pedestal explica que no puede iniciarse y el laboratorio permanece visible. Un error al preparar un modelo también limpia los objetos creados y restaura el laboratorio.

En el **Editor no hay cámara física de la habitación**. `MixedRealityPassthrough.allowEditorSimulation` debe activarse explícitamente para probar el flujo; sólo simula la transparencia y las interacciones. Permanece desactivado en la escena guardada. Ver partículas sobre fondo transparente en el Editor no constituye una prueba del passthrough del visor.

## Configuración y verificación

Con `Capstone2- Main Scene` abierta y fuera de Play Mode:

1. Si falta la configuración base de la plataforma, ejecuta **Capstone 2 → Configurar Android Quest**.
2. Ejecuta **Capstone 2 → Configurar cámara de realidad aumentada** para instalar la cámara, pedestal, interfaces y referencias. Si la cámara ya existe, el menú conserva la escena y actualiza la configuración de passthrough.
3. **Capstone 2 → Configurar realidad aumentada Quest** permite volver a aplicar únicamente la configuración del plug-in, OpenXR y URP.
4. **Capstone 2 → Probar realidad mixta en Play Mode** ejecuta el recorrido con controles Touch simulados sobre las acciones y las interfaces reales. El resultado se escribe en `.utmp/mixed-reality-validation.json`. Comprueba el inicio desde el pedestal, selección, vuelta completa, agarre, cierre, otro modelo, salida mientras se sostiene un modelo, restauración del laboratorio, reentrada y dispositivo no compatible.
5. Compila el perfil Android Quest con la escena Chemistry Lab y prueba en un visor físico. La habitación real, la composición estéreo, la suspensión/reanudación y el funcionamiento del control B deben verificarse en el dispositivo; el informe del Editor marca `physicalQuestTest: false`.

Las responsabilidades del código se reparten en `MixedRealitySceneSetup` (instalación en escena), `MixedRealityExperience` (catálogo, interfaz y transición del laboratorio), `MixedRealityParticle` (órbita, selección y agarre), `MixedRealityPassthrough` (cámara y disponibilidad), `CapstonePassthroughFeature` (sesión OpenXR), `MixedRealityPassthroughSetup` (compilación) y `MixedRealityValidation` (recorrido de verificación).

## Verificación realizada

En la versión inicial del 11 de noviembre de 2026 pasaron las **39 comprobaciones de Play Mode**, incluida una rotación observada de 360°, agarre con controles Touch simulados, cierre y salida mientras se sostiene otro modelo. Esa versión generó `Builds/Capstone-AR.apk`. Se verificaron los seis símbolos nativos `CapstonePT_*` en el `libil2cpp.so` generado y la declaración de passthrough en el manifiesto Android. Las capturas de revisión están en `.utmp/MixedRealityCaptures`.

La actualización posterior incorpora movimiento aleatorio, sonidos de interacción y el microscopio `Meshy_AI_Laboratory_Microscope_20261111_texture_fbx`, con material URP y texturas PBR, en la escena Chemistry Lab y el prefab reutilizable del microscopio. Por indicación del usuario, esta actualización se guardó **sin generar otra compilación ni ejecutar pruebas**; el APK y el informe anteriores corresponden a la versión inicial.

Queda pendiente probar la imagen de la habitación real, el rendimiento y la composición estéreo en un Quest físico. Las comprobaciones del Editor no sustituyen esa prueba.
