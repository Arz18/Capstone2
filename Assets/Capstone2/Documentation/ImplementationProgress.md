# Capstone 2 — progreso de implementación

Fecha local: 12 de octubre de 2026, America/La_Paz. Proyecto: Unity 6000.2.10f1.

## Preservación y auditoría

La instancia MCP detectada es `Capstone-2@7ef3b1adbddd70b9`, en `C:/Users/Aramis/Documents/GitHub/Capstone-2`.

Al inicio `SampleScene` estaba abierta con cambios sin guardar. No se guardó ni sobrescribió esa escena. Durante el trabajo el editor pasó a mostrar la escena original `Laboratory Scene`, sin cambios pendientes; el prototipo se creó de forma aditiva en una ruta nueva. Las escenas originales y los FBX no se editaron. No se realizaron commits ni pushes.

Git ya mostraba cambios en manifest/lock y recursos de laboratorio, fotografías y el material del cubo sin seguimiento. Esos cambios se conservaron. La instalación de XR/Quest fue autorizada explícitamente por el usuario.

| Escena | Propósito y objetos | XR / build |
|---|---|---|
| `Assets/Scenes/SampleScene.unity` | Plantilla URP y pruebas previas; no era el laboratorio definitivo | Sin XR; estaba incluida en la lista global de build |
| `Assets/3D Laboratory Environment with Appratus/Scenes/Laboratory Scene.unity` | Laboratorio importado: 380 raíces, mesas, sillas, paredes, suelo, estanterías y aparatos; 848 renderers, 28 luces, tres scripts ausentes | Sin XR; no incluida en build |
| `Assets/Capstone2/Scenes/CapstoneVR_Prototype.unity` | Copia independiente del entorno, microscopio, UI, datos y área de modelos | XR Origin de XRI; perfil Android independiente con esta escena |

Los scripts existentes de Assets eran los del tutorial URP; no se encontró una implementación anterior del microscopio, backend, esquema SQL ni documentación de Capstone 1. El paquete del laboratorio no contiene un microscopio identificado; se construyó uno provisional con primitivas.

La carpeta de imágenes original contiene 117 JPG y 48 TIF. Se utilizan exclusivamente los JPG. Cada entrada tiene un nombre neutral, conserva la ruta original para trazabilidad y marca identificación, fuente y autorización de uso como pendientes. No se deduce una clasificación científica del nombre del archivo. No se afirma una colaboración institucional confirmada.

## Bloques implementados

1. **Base del laboratorio:** escena independiente reutilizando la disposición del laboratorio importado. Copias de materiales Standard convertidas a URP en `Assets/Capstone2/Materials`; materiales originales intactos. Cámaras, animaciones de la demo, luces y scripts ausentes se excluyen de la copia. Iluminación direccional sencilla, sombras desactivadas en los renderers copiados y colliders Box en mobiliario y paredes.
2. **XR y escritorio:** XR Interaction Toolkit 3.3.0, OpenXR 1.18.0, XR Plug-in Management y dependencias resueltas por Unity. Starter Assets proporciona XR Origin, controles, seguimiento, rayos/near-far, joystick, Snap Turn y teletransportación. El suelo usa el bit de interacción 31 reservado por el sample. DesktopExplorer permite WASD, mirar con botón derecho, E cerca del microscopio y Esc. Se desactiva al detectar un display XR en ejecución.
3. **Microscopio:** prototipo reconocible con base, soporte, plataforma, cuerpo y ocular. XRSimpleInteractable abre el selector y cambia visualmente al apuntar. Canvas World Space con raycasters de mouse y XR; todas las acciones están conectadas.
4. **Catálogo y visores:** 117 entradas JPG locales, más M-118 sin imagen para verificar el fallback. Selección paginada, RawImage con proporción preservada, panel educativo con campos pendientes y navegación de regreso/cierre. La procedencia científica de las imágenes no está validada por el software.
5. **FBX:** catálogo técnico separado con los cuatro Meshy, giro, tamaño y restablecimiento. Normalización visual mediante contenedores, sin modificar importadores ni archivos FBX. Sin asociación foto/modelo hasta verificar `modelCorrespondenceVerified`. Aviso explícito de representación aproximada.
6. **Memoria de imágenes:** 117 copias binarias en `Assets/Capstone2/Resources/Capstone2Photos`, importadas a máximo 1024 px y ASTC 6x6 para Android, sin redimensionado NPOT a potencias de dos. El visor usa la proporción registrada del JPG original. Se carga una imagen seleccionada y se libera al cambiar/cerrar. Las 117 copias coinciden con los originales por SHA-256. El catálogo ya no referencia directamente las 117 texturas. Medición final del editor para M-001: 1024×681, proporción del archivo original 1636/1088 = 1,50367641, 624.704 bytes; la configuración inicial retenía 327.265.936 bytes de texturas. Estas cifras no son mediciones en Quest.
7. **Android:** ARM64, IL2CPP, min SDK 32, Vulkan con OpenGLES3 como alternativa, identificador `edu.capstone2.airpollutants`, OpenXR loader, Meta Quest Support, Oculus Touch y Touch Plus; Single Pass Instanced. El Build Profile `CapstoneQuestAndroid.asset` limita el build al prototipo y conserva la lista global original.

## Arquitectura y archivos

- `SampleData`: datos y referencias de cada muestra; ScriptableObjects editables.
- `ISampleRepository` / `SampleRepository`: catálogo local reemplazable por un adaptador externo.
- `MicroscopeController`: entrada de interacción y feedback.
- `SampleSelectionController`: paginación y selección.
- `MicroscopeImageViewer`: carga, descarga y proporción de la fotografía.
- `EducationalInfoPanel`: presentación de campos disponibles/pendientes.
- `ParticleModelViewer`: instanciación y controles del FBX.
- `LaboratoryUIManager`: navegación, apertura y cierre.
- `DesktopExplorer`: prueba de escritorio con el Input System existente.
- Utilidades de editor: `PrototypeBuilder`, `QuestSetup`, `PhotoAssetPreparation`, `PrototypeValidation`.
- Prefab nuevo: `Assets/Capstone2/Prefabs/Microscope_Prototype.prefab`. La escena mantiene su propia referencia a los sistemas UI; al reutilizar el prefab en otra escena se debe asignar `ui`.

El repositorio local está integrado. **No existe integración de base de datos externa**: falta el esquema original, decisiones de backend y datos de conexión. No se inventaron endpoints ni credenciales. Los controles no contienen contenido científico inventado.

## Verificación y limitaciones

Se verificaron compilación C#, referencias, ausencia de scripts faltantes en el prototipo y funcionamiento de selección/cambio de JPG, fallback sin imagen, campos pendientes, navegación, instanciación y controles de FBX mediante Unity MCP en Play Mode. Los eventos de selección XR se dispararon programáticamente sobre un interactor existente: eso verifica la conexión de componentes, no una prueba con controles físicos.

`FunctionalValidation.json` registra el resultado vigente de las comprobaciones reproducibles con `Capstone 2 > Verificar flujo en Play Mode`. Las capturas en `Captures` documentan la UI renderizada. Se corrigieron la obstrucción inicial del menú por el microscopio, la falta de GraphicRaycaster de mouse y el orden de renderizado en la prueba automatizada.

ADB no detectó dispositivos conectados. No se han medido FPS, latencia ni comodidad en Quest; tampoco se han reclutado participantes ni obtenido resultados de aprendizaje.

OpenXR Project Validation, consultado para Android, no encontró errores obligatorios; mostró recomendaciones sobre SSAO presente en los pipelines existentes y priorización de Input Polling. No se modificaron masivamente los render pipelines originales. SSAO, batching del entorno y reducción de geometría de FBX siguen pendientes de revisión en hardware.

La compilación Android y la última validación funcional se documentan en los archivos de evidencia y en la sección de cierre, actualizada tras esas comprobaciones.

### Evidencia funcional final

`FunctionalValidation.json`: **18 comprobaciones aprobadas, 0 fallidas**, ejecutadas en Play Mode el 12 de octubre de 2026 a las 21:14 (America/La_Paz). Incluye evento de selección XR, botón de muestra, carga JPG, proporción del archivo original, datos pendientes, separación de modelo no validado, paginación, imagen ausente, instanciación de FBX, giro, tamaño, reset, cierre, reapertura, raycast de mouse, raycast XR, evento de clic y ruta/colisión de la mesa. Console: sin errores ni advertencias en ese recorrido. `AssetValidation.json` registra las dimensiones y memoria finales. `Observation_Verified.png` y `TechnicalModel_Verified.png` son las capturas finales; las otras capturas conservan estados intermedios para trazabilidad.

La prueba de raycast XR utiliza un segmento programático dirigido al botón; las pruebas físicas con un Quest siguen pendientes. Se corrigió el segmento de la prueba y se esperó al renderizado del Canvas para no confundir gráficos aún no registrados con fallos de interacción.

### Cambios de configuración detectados en Git

La instalación/configuración XR y el build añaden configuraciones XR/OpenXR, el perfil de Android y referencias de preload de Input/XR. Unity también serializa campos de URP y genera los indicadores de stripping de shaders XR durante el preprocesado; esos diffs de `Mobile_RPAsset` y `UniversalRenderPipelineGlobalSettings` se conservan para revisión. `GraphicsSettings` mantiene los mismos GUID de pipeline; su diff observado es de formato. `UnityConnectSettings.m_Enabled` también cambió durante la operación del editor: no se invocó una API de servicios cloud desde los scripts del prototipo. La escena original y los cuatro FBX Meshy no presentan diffs. No se descartaron cambios del usuario ni se hizo commit.

## Geometría Meshy actual

Estadísticas del Mesh importado obtenidas con `vertexCount` y `GetIndexCount/3`; no se reutilizan cifras de la presentación inicial.

| Sufijo del FBX | Vértices | Triángulos | Materiales / texturas |
|---|---:|---:|---|
| 1012230418 | 338.443 | 676.882 | Material.001, URP/Lit; sin texturas referenciadas |
| 1012230728 | 567.310 | 1.135.552 | Material.001, URP/Lit; sin texturas referenciadas |
| 1012230753 | 96.405 | 192.882 | Material.001, URP/Lit; sin texturas referenciadas |
| 1012230847 | 131.745 | 263.486 | Material.001, URP/Lit; sin texturas referenciadas |

Todos están importados; transform raíz `(100,100,100)` y rotación `(270,0,0)`, globalScale del importador 1. Tamaño de exhibición normalizado a aproximadamente 0,65 m en su dimensión mayor. La unidad científica y correspondencia con muestras están pendientes. Los Meshy no formaban parte del laboratorio importado y se usan ahora únicamente bajo demanda, uno a la vez. No se ejecutó decimación: se requieren copias optimizadas/LOD y comparación visual para conservar información antes de desplegar estos modelos en Quest.

## Compromisos académicos

| Compromiso | Estado real |
|---|---|
| Capstone 1: arquitectura del sistema | Pendiente de consultar el documento original; implementada una separación de responsabilidades para el prototipo |
| Capstone 1: wireframe del laboratorio | Pendiente de recibir/verificar; reutilizado el entorno disponible |
| Capstone 1: diseño preliminar de base de datos | Bloqueado por esquema original no disponible |
| Capstone 1: Jira/Kanban | Pendiente; no se accedió a Jira |
| Capstone 2: entorno base Unity | Implementado y verificado en editor |
| Capstone 2: entorno e interacción Quest | Implementado, pendiente de prueba física |
| Capstone 2: microscopio con imágenes | Implementado y verificado con JPG locales; procedencia científica pendiente |
| Capstone 2: catálogo e información educativa | Parcialmente implementado: catálogo local funcional, contenido validado y backend pendientes |
| Capstone 2: rendimiento y usabilidad | Parcialmente implementado: revisión técnica y plantillas; medición/participantes pendientes |
| Roadmap: datos y partículas | Parcialmente implementado; fotografías y catálogo técnico disponibles, validación pendiente |
| Roadmap: base VR | Implementado, pendiente de prueba física |
| Roadmap: microscopio virtual | Implementado y verificado en editor |
| Roadmap: integración | Parcialmente implementado; backend pendiente |
| Roadmap: validación | Parcialmente implementado; evidencia de editor, hardware y estudio pendientes |
