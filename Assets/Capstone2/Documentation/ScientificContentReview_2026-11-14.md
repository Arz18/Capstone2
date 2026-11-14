# Revisión de contenido científico — 14 de noviembre de 2026

## Identificación y referencias de muestras

- La partícula 2 del catálogo es **Arthroconidias**. El término describe esporas formadas por fragmentación de hifas y no identifica un género.
- La identificación de **Cercospora** se acepta como confirmada por el responsable del proyecto. Se retiraron la alternativa Puccinia y las frases de identificación pendiente. La clave interna `cercospora_puccinia` se conserva para mantener compatibilidad con los recursos existentes; el nombre mostrado es Cercospora.
- **Alternaria** se vincula con M-044 (30/12/2023), M-081 (06/02/2024) y M-102 (17/02/2024). **Nigrospora** se vincula con M-089 (09/02/2024). Se incorporaron al manifiesto del microscopio manteniendo sus identificadores históricos y se añadieron al final de la lista previa: ahora contiene 35 muestras.
- M-021 se excluye de las referencias de Nigrospora: su archivo dice explícitamente que parece Nigrospora pero no lo es y que tiene septos.
- Se retiró del manifiesto de partículas y de la generación del catálogo el modelo no identificado **Muestra 002**. La muestra microscópica M-002 es otra entrada y se conserva.

## Evidencia de salud e incertidumbre

- **Ascosporas y M-106:** Rivera-Mariani, Nazario-Jiménez, López-Malpica y Bolaños-Rosero (2011) detectaron reconocimiento por IgE de partículas fúngicas del aire en personas con alergias respiratorias de San Juan. Esto respalda una posibilidad general de síntomas en personas sensibilizadas; no demuestra que todas las ascosporas produzcan síntomas ni establece un efecto propio de la partícula rotulada Diatripella. [Estudio original](https://pubmed.ncbi.nlm.nih.gov/21346362/).
- **Arthroconidias:** se sustituyó la impresión de ausencia de efectos por la distinción entre identificación incompleta y riesgo no determinado. El ejemplo clínico específico es la neumonitis por hipersensibilidad asociada con artroconidias de Trichosporon; el modelo del proyecto no se identifica como Trichosporon. [Sugita et al., 2004](https://pubmed.ncbi.nlm.nih.gov/15583267/).
- **Cercospora:** se revisó la morfología usando investigación taxonómica original. La bibliografía consultada no establece aquí una alergenicidad respiratoria específica: esta limitación no equivale a inocuidad. Se retiraron los efectos atribuidos a Puccinia, un género diferente. [Bakhshi et al., 2018](https://pmc.ncbi.nlm.nih.gov/articles/PMC6317581/).
- **Espora espinosa M-014:** se examinó la imagen original. Las espinas no bastan para una identificación; aparecen tanto en ciertas urediniosporas de Puccinia como en polen de Asteraceae. Estos son ejemplos comparativos, no candidatos confirmados de la muestra. La ficha explica qué rasgos adicionales se necesitan y no transfiere a M-014 efectos de un organismo específico. [Microscopía de Puccinia, 2023](https://pubmed.ncbi.nlm.nih.gov/36753798/), [morfología del polen de Asteraceae, 2017](https://pubmed.ncbi.nlm.nih.gov/28534179/).
- **Spegazzinia:** el nombre del género se mantiene con esta grafía. Su presencia en aire de Puerto Rico se atribuye a la colección de muestras del proyecto proporcionada por el Dr. Bolaños, concretamente `23-11-07 Spegazzinia.tif`, no a un estudio clínico. No se encontró un estudio clínico específico que permita establecer su alergenicidad. La presencia de esporas no demuestra alergia. [Observaciones del laboratorio Eurofins](https://www.eurofins.com/en-us/environment-testing/built-environment-testing/resources/fungal-library/spegazzinia-sp/).
- **Ácaro:** se amplió el hábitat doméstico a camas, colchones, almohadas, sábanas y otros depósitos de polvo. El modelo no asigna una especie. [Estudio original de alérgenos en colchones, 1991](https://pubmed.ncbi.nlm.nih.gov/1863898/). El crédito del modelo es **Air Quality VR (Software Engineering)**.
- **Nigrospora:** se describe respuesta cutánea a extractos en una minoría de participantes de un estudio regional de pacientes con alergia respiratoria. Se distingue sensibilización de síntomas clínicos y se evita extrapolar su frecuencia a la población general o a M-089. [Chaturvedi y Chaturvedi, 2013](https://jabonline.in/abstract.php?article_id=12).

## Aplicación a los módulos

El manifiesto común es `Assets/Capstone2/Data/MicroscopeCatalog.json`. La cámara de magnificación serializa sus fichas en `ParticleModelViewer.catalog`; AR toma ese catálogo mediante `catalogSource` cuando su arreglo propio está vacío. Se deben sincronizar ambas vías para evitar conservar copias antiguas.

La generación `CuratedCatalogSetup` usa ahora el número de muestras del manifiesto y elimina el modelo no identificado del catálogo generado. Alternaria y Nigrospora se vinculan a los IDs de las muestras en vez de presentar solamente fechas de fotografías.

Esta revisión no genera un APK ni otra compilación del jugador.
