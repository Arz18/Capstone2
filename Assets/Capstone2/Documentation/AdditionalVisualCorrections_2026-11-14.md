# Correcciones adicionales de imagen y materiales

Esta revisión sustituye la suspensión global del posprocesado usada en la revisión anterior.

## Microscopio

- `MicroscopePhotoDisplayScope` ya no modifica la cámara ni adquiere supresión de posprocesado.
- El material `MicroscopePhotoExposure` utiliza el shader `Capstone2/UI/MicroscopyExposure` exclusivamente en el `RawImage` de la fotografía. La compensación es de 1,1 pasos y se limita al rango visible para evitar propagación de bloom.
- Los JPG originales no se modificaron. Exposición, contraste, luces y posprocesado del laboratorio permanecen activos al abrir y cambiar muestras. La supresión de posprocesado de AR sigue siendo independiente.
- Prueba de render con M-009, misma cámara y escena: al cambiar la compensación de 0 a 1,1, **0 píxeles fuera del rectángulo de la fotografía cambiaron**, diferencia RGB máxima 0. El estado de posprocesado de la cámara permaneció idéntico.

## Modelos compartidos de magnificación y AR

Se revisaron los 15 modelos. Se crearon materiales independientes para las 13 partículas biológicas, con grano superficial discreto y acabados no metálicos. La sal conserva el gris metálico brillante solicitado y el ácaro conserva sus mapas detallados originales; no hay una fotografía microscópica de ácaro vinculada en el catálogo que permita inventar una nueva pigmentación.

| Modelo | Referencia visual revisada | Ajuste |
| --- | --- | --- |
| Ascosporas | M-007, `U23-11-08 Caguas Ascosporas.jpg`; comparación con `24-02-22 grumo de ascosporas.jpg` | Ámbar-marrón, superficie mate y contorno más corto/ovalado. La fotografía incluye variación de pigmentación entre esporas. |
| Alternaria | M-044, M-081, M-102 | Marrón oliváceo y acabado mate. |
| Arthroconidias | `23-11-10 caguas arthroconidias negras con  burbujas.tif` | Pigmentación casi negra. |
| Cercospora | `24-02-16 Cercospora.jpg` | Tono claro, cálido y menos pigmentado. |
| Curvularia | M-003, M-018 y M-028 | Marrón oliváceo oscuro. |
| Espora espinosa | M-014 | Ocre-marrón, conservando las espinas del modelo sin asignarle otra identidad. |
| Hifas | M-030 | Crema grisáceo claro. |
| Nigrospora | M-089 | Marrón casi negro. |
| Polen | M-020, comparación con M-073 y M-097 | Ocre amarillento, sin afirmar que el modelo distinga especies. |
| Spegazzinia | `23-11-07 Spegazzinia.tif` | Marrón muy oscuro. |
| Stemphylium | `24-01-30 Caguas Stemphilium.jpg` | Marrón oliváceo. |
| Torula | M-004, M-015 y M-024 | Marrón. |
| Zygosporium | `24-01-18 Zygosporium.jpg` | Marrón cálido. |
| Cristales de sal | M-066 y M-090 | Conservado gris, brillante y metálico de la solicitud anterior. |
| Ácaro | Texturas originales del modelo reutilizado | Conservados mapas y postura corregida de la revisión anterior. |

Se renderizaron los 15 modelos para inspección. Los cambios residen en los prefabs comunes, por lo que se usan tanto en magnificación como en AR. La apariencia es una aproximación educativa a las fotografías y no una nueva identificación taxonómica.

Verificación realizada en el Editor. No se generó un APK.

## Revisión posterior de color solicitada por el usuario

Esta revisión sustituye los acabados anteriores de los ocho modelos siguientes, conservando los demás cambios:

| Modelo | Acabado final |
| --- | --- |
| Alternaria | Marrón claro; descripción actualizada para representar el acabado educativo. |
| Arthroconidias | Material beige original `Particula_URP`, verificado contra el prefab de `HEAD`; descripción actualizada. |
| Curvularia | Marrón claro ámbar; opacidad 84 %, con mezcla transparente. |
| Espora espinosa | Color crema dorado claro. |
| Hifas | Plateado casi blanco, opacidad 55 %, acabado brillante. |
| Torula | Marrón aclarado. |
| Zygosporium | Aclarado moderado del material previo: RGB lineal multiplicado por 1,18. Se conserva el nombre del catálogo. |
| Spegazzinia | Aclarado discreto del material previo: RGB lineal multiplicado por 1,35. Se conserva el nombre del catálogo. |

Se revisaron renders de los ocho prefabs. Magnificación y AR comparten los mismos prefabs y el mismo catálogo de información. Las descripciones se guardaron tanto en el JSON fuente como en la escena. No se modificaron las fotografías ni la iluminación de la escena; no se generó un APK.

## Prueba reversible: cristales de sal cúbicos

- El prefab compartido `Prefabs/Particulas/Particula_CristalesDeSal.prefab` ahora utiliza la malla `Models/Particulas/Particula_CristalesDeSal_Cubicos.asset`: seis cristales cúbicos agrupados, con biseles discretos y 648 triángulos.
- Conserva el material gris metálico brillante y la misma referencia de prefab en magnificación y AR.
- El modelo OBJ original permanece intacto. Se preservó el prefab anterior, incluido su material, en `Archive/ModelRevisions/CristalesDeSal_AntesDeCubos_2026-11-14.prefab`.
- Para deshacer exclusivamente esta prueba: cargar el prefab compartido con `PrefabUtility.LoadPrefabContents`, restaurar su `MeshFilter.sharedMesh` con la malla del prefab archivado y guardarlo mediante `PrefabUtility.SaveAsPrefabAsset`. No cambiar el GUID del prefab compartido ni restablecer otros cambios.
- Comparación visual guardada en `Temp/SaltCubicQA/before.png` y `after.png`, renderizadas con la misma cámara, luz y material. Sin generar APK.

## Relieve de sal y compactación del selector

- Se conserva la geometría cúbica. El material compartido de sal incorpora mapas de superficie, normales y metalicidad/suavidad de 512 px (`Textures/SaltCrystal*.png`), con pequeñas irregularidades, poros y escalones de crecimiento. Las normales se importan como mapa normal y los datos de metalicidad/suavidad en espacio lineal.
- Opacidad 86 %, mezcla transparente con conservación del brillo especular. El tono sigue siendo gris, con metalicidad 0,55; la suavidad varía por la superficie para evitar caras totalmente lisas.
- Material anterior conservado en `Archive/ModelRevisions/CristalesDeSal_AntesDeRelieve_2026-11-14.mat`. Para revertir solo este acabado, copiar sus propiedades al material compartido conservando el GUID de este último.
- Se corrigió el hueco del selector: el botón 15 (Ácaro) pasa de Y = -768 a -674, inmediatamente debajo de Zygosporium. Se conservan sus acciones de selección e índice 14. `LaboratoryContentRevisions` también compacta las posiciones al retirar una muestra.
- Comprobación visual en `Temp/SaltSurfaceQA/after.png` y `list-after.png`; magnificación y AR siguen compartiendo el mismo material de sal. Sin generar APK.
