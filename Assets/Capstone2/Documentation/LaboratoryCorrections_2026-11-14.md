# Correcciones del laboratorio — 14 de noviembre de 2026

## Contenido aplicado

| Puntos | Resultado |
| --- | --- |
| 1 | Instrucciones actualizadas para entrar al cuarto contiguo, localizar la cámara azul y pulsar **INICIAR AR** con el gatillo frontal. |
| 2 | Nombre oficial **Immersive Environment for Air Pollutant Education** en el letrero principal, bienvenida y lámina de presentación. |
| 3–4 | Cuadro **¿Cómo fueron tomadas las muestras en este laboratorio?** con los cinco pasos solicitados: estaciones de los tres recintos de la UPR, traslado al laboratorio del Dr. Bolaños, imágenes proporcionadas, investigación de salud y modelado/integración al laboratorio virtual. |
| 5 | Vista neutral de las fotografías 009, 010, 012, 015, 022, 028, 042 y 090. El posprocesado artístico se suspende durante la observación y se restaura al cerrar; los originales no se retocaron. |
| 6 | M-106 explica la posibilidad de síntomas de asma o alergia y la falta de evidencia específica suficiente. |
| 7 | Alternaria enlaza M-044, M-081 y M-102 con sus fechas. |
| 8 | Arthroconidias distingue identificación incompleta de ausencia de riesgo y presenta un ejemplo clínico documentado sin atribuirle ese organismo a la muestra. |
| 9 | Ascosporas: descripción ampliada y efectos potenciales con límites de la evidencia. |
| 10 | Cercospora aparece como identificación confirmada, con descripción corregida y efectos revisados; se retiró la alternativa Puccinia. |
| 11 | Espora espinosa: comparación de rasgos con royas y polen, sin asignarle una identidad ni efectos específicos no confirmados. |
| 12 | Spegazzinia: límites de los estudios de salud y presencia en aire de Puerto Rico atribuida a la colección del proyecto proporcionada por el Dr. Bolaños. |
| 13–14 | Ácaro: hábitat en camas, colchones, sábanas y polvo doméstico; crédito **Air Quality VR (Software Engineering)**, sin «Capstone 1» en la ficha. |
| 15 | Nigrospora enlaza M-089 y su fecha. |
| 16–18 | Materiales compartidos: sal gris metálica y brillante, Nigrospora oscura y Torula marrón. |
| 19, 24 | Modelo no identificado **Muestra 002** retirado de magnificación y AR. La muestra microscópica M-002 se conserva. |
| 20, 23 | AR usa el mismo catálogo de información y los mismos prefabs/materiales de la cámara de magnificación. |
| 21 | Encabezado AR con únicamente **CÁMARA DE REALIDAD AUMENTADA**, sin «03». |
| 22 | Ácaro horizontal: conversión original de ejes del FBX conservada, giro automático en Y y retorno horizontal después del agarre. |

Las cuatro fotografías de Alternaria y Nigrospora estaban archivadas. Se reincorporaron conservando sus IDs y GUIDs, por lo que el microscopio contiene **35 muestras**. La cámara y AR comparten **15 modelos**.

> La corrección de brillo de esta revisión fue sustituida por una compensación exclusiva de la fotografía; véase [AdditionalVisualCorrections_2026-11-14.md](AdditionalVisualCorrections_2026-11-14.md). Las mediciones de la vista neutral que siguen describen la revisión anterior.

## Verificación

- Las ocho fotografías se renderizaron y compararon con sus JPG originales. Las copias de Resources conservan exactamente los mismos bytes (SHA-256); la diferencia de brillo RGB medio del render frente al original redimensionado es inferior al **0,3 %** en las ocho.
- Se inspeccionaron los materiales de sal, Nigrospora y Torula y la postura del ácaro. El modelo AR conserva la conversión original del FBX, sin inclinación del eje vertical del contenedor.
- Se verificó la transición fotografía → AR → laboratorio: cerrar una fotografía no reactiva el posprocesado durante AR y el último módulo lo restaura a su valor previo.
- Catálogo: 35 IDs únicos, fotografías disponibles para todas las muestras, 15 modelos y ningún botón con un índice de modelo inválido.
- Se comprobaron los espacios de títulos, instrucciones y fichas de magnificación/AR para evitar texto recortado.
- Escena guardada y consola sin errores. Las verificaciones se realizaron en el Editor; **no se generó un APK ni una compilación del jugador**.

Las fuentes y las decisiones sobre incertidumbre científica se documentan en [ScientificContentReview_2026-11-14.md](ScientificContentReview_2026-11-14.md).
