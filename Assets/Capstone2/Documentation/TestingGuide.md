# Guía de ejecución y pruebas

## Escritorio

1. Abrir `Assets/Capstone2/Scenes/CapstoneVR_Prototype.unity`. Si otra escena tiene cambios pendientes, guardarlos o mantenerla abierta de forma aditiva sin perderlos. Para las pruebas de Play Mode usar solo el prototipo, evitando dos cámaras activas.
2. Iniciar Play. WASD mueve al usuario; botón derecho del mouse mueve la mirada. E abre el microscopio a menos de 3 m. También se puede hacer clic en «Abrir microscopio» en el panel de bienvenida.
3. Recorrer las seis páginas del catálogo de 31 muestras de `lista.txt`. Comprobar fotografía, partículas, fecha y efectos en la salud; la última página contiene una muestra. M-118 fue retirada del catálogo visible.
4. «Catálogo 3D» abre representaciones aproximadas sin asociación científica confirmada. Girar, ampliar, reducir, restablecer y cambiar el FBX.
5. Cerrar o Esc para regresar al laboratorio. Detener Play antes de editar datos.
6. Consultar `CuratedCatalogValidation.json` para la comprobación del catálogo revisado y `Fase2-PruebasManuales.md` para las pruebas en Quest. `FunctionalValidation.json` conserva evidencia histórica del catálogo anterior.

## Incorporar fotografías y datos validados

Cada `ScriptableObjects/M-xxx.asset` es una muestra. Editar ID, nombre, categoría, descripción, fuente, información ambiental, efectos documentados, créditos y fecha solo con datos verificables. Conservar la trazabilidad de `originalImageFile`.

Las fotografías vinculadas al catálogo llevan `U` al inicio del nombre: los originales en `Assets/Imagenes Microscopio Bolaños/U...jpg` y las copias de carga en `Resources/Capstone2Photos/UM-xxx.jpg`. El identificador de muestra sigue siendo `M-xxx`; `originalImageFile` e `imageResourcePath` apuntan a los archivos renombrados. El prefijo señala uso en el catálogo, no que la imagen sea única: también puede aparecer en fotografías repetidas que tengan fichas separadas.

El catálogo activo se define en `Data/MicroscopeCatalog.json`, con 31 muestras en el orden de `ListaMuestrasOriginal.txt`. `Capstone 2 > Aplicar lista de muestras y fuentes revisadas` actualiza las fichas y ambas escenas. Los 86 JPG excluidos y las 87 fichas retiradas (incluida M-118) se conservan en `Archive`, fuera de Resources; sus originales ya no llevan `U`. La bibliografía, las correspondencias de nombres y los pendientes están en `InventarioParticulasYFuentes.md`.

Para sustituir un placeholder se puede asignar una Texture2D en `microscopyImage`; esa referencia tiene prioridad sobre `imageResourcePath`. Para un catálogo grande conviene agregar una copia JPG/JPEG en `Resources/Capstone2Photos`, optimizar su importación y usar su ruta sin extensión. No utilizar TIF en este prototipo. La carga faltante muestra un mensaje en vez de lanzar una excepción.

Agregar la nueva muestra a `SampleRepository` en el Inspector. No es necesario reprogramar botones; la paginación utiliza la lista del repositorio. Solo asignar `particleModel` y activar `modelCorrespondenceVerified` cuando se haya validado la correspondencia. El catálogo técnico permite explorar los FBX independientemente.

`Crear prototipo independiente` es una utilidad inicial y **se niega a sobrescribir una escena existente**. No usarla como regenerador después de editar el prototipo.

## Android / Meta Quest

1. Usar el Build Profile `Assets/Capstone2/ScriptableObjects/CapstoneQuestAndroid.asset` en File > Build Profiles. Contiene únicamente el prototipo.
2. Revisar XR Plug-in Management > Android: OpenXR, Meta Quest Support y perfiles Touch/Touch Plus; Android ARM64 e IL2CPP. Ejecutar Project Validation para Android. No usar un loader de escritorio como prueba equivalente a Quest.
3. Conectar Quest con USB, modo desarrollador y aceptar depuración USB. Verificar `adb devices -l`. Antes de instalar, confirmar que el dispositivo muestra estado `device`.
4. Build a APK en `Builds/CapstoneQuest`. Instalar manualmente con `adb install -r <APK>` o Build And Run cuando el dispositivo esté autorizado. Esta sesión no realizó una instalación en un visor.
5. En Quest: joystick izquierdo para movimiento, joystick derecho para Snap Turn. Los rayos de teletransportación de Starter Assets usan el bit 31 del suelo. Apuntar al microscopio y pulsar selección/gatillo; apuntar a los botones para navegar.
6. Comprobar que el suelo corresponde al suelo físico, altura y alcance del microscopio, rastreo de ambos controles, feedback y rayos, teletransportación, Snap Turn, regreso/cierre y reapertura sin teclado ni mouse.
7. Medir CPU/GPU frame time, FPS sostenido, memoria, draw calls y temperatura con las herramientas de Quest/Unity disponibles. Registrar duración, modelo del visor y frecuencia seleccionada. Comparar base, imagen y cada FBX. No elegir un objetivo en ms hasta fijar la frecuencia de refresco (presupuesto = 1000 / Hz).
8. Revisar SSAO de los pipelines y preparar versiones simplificadas/LOD de los Meshy, especialmente el modelo de 1.135.552 triángulos. El catálogo no prueba que esa geometría sea aceptable en Quest.

## Casos funcionales

| ID | Acción / resultado esperado | Evidencia necesaria |
|---|---|---|
| TEST-01 | Entrar al laboratorio, una cámara principal y referencias completas | Editor y Quest |
| TEST-02 | Llegar al microscopio sin atravesar la mesa | Colisiones de escritorio y controles Quest |
| TEST-03 | Seleccionar microscopio; feedback y apertura | Evento programático + prueba física |
| TEST-04 | Abrir selector, navegación por páginas | Prueba de UI |
| TEST-05 | Seleccionar entrada; cambiar contenido | Prueba de UI |
| TEST-06 | Mostrar JPG preservando proporción | Visor y revisión de captura |
| TEST-07 | Consultar información disponible y estado pendiente | Panel educativo |
| TEST-08 | Ver un FBX; giro, tamaño y reset | Catálogo técnico, sin equivalencia científica |
| TEST-09 | Regresar al laboratorio | Cerrar y liberar imagen/modelo |
| TEST-10 | Revisar la última página | Solo M-106; sin entradas ajenas a lista.txt |
| TEST-11 | Cerrar y reabrir; repetir selección | Flujo reproducible |
| TEST-12 | Compilar, ejecutar y medir en Quest | APK, dispositivo y métricas reales por separado |

Usar `AssessmentTemplate.md` para usabilidad/aprendizaje. No convertir comprobaciones de software en resultados de participantes.
