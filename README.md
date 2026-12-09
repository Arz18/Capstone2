# Capstone 2 — Immersive Environment for Air Pollutant Education

Aplicación educativa de realidad virtual y realidad aumentada para explorar el material particulado y los bioaerosoles del aire. El laboratorio combina fotografías microscópicas reales, modelos tridimensionales y fichas informativas sobre las partículas, sus muestras y sus fuentes.

## ¿Qué puedes hacer?

- **Microscopio:** elegir muestras y observar sus fotografías, partículas identificadas, fecha e información sobre efectos en la salud.
- **Cámara de magnificación:** explorar un catálogo de 16 modelos ampliados, tomarlos con los controles y consultar sus fichas. Incluye, entre otros, polen, hifas, cristales de sal, ácaro y polvo del Sahara.
- **Cámara de realidad aumentada:** ver las partículas virtuales alrededor de ti sobre la imagen de tu habitación y seleccionarlas para examinarlas.

## Requisitos para usar la app

- Un visor **Meta Quest** con sus dos controles. El proyecto está orientado a Quest 2 y Quest 3, con perfiles Touch y Touch Plus.
- El archivo **`apkfinal.apk`**, ubicado en la carpeta raíz del proyecto.
- Un equipo con **Meta VR Developer Hub** instalado para cargar el APK en el visor.
- Para la realidad aumentada, un visor y una sesión OpenXR compatibles con **passthrough**, la función que muestra el entorno real detrás de los objetos virtuales.
- Un cable USB para conectar el visor al equipo y el modo desarrollador habilitado en el visor.

## Instalar y abrir con apkfinal.apk

**`apkfinal.apk` es el instalador de la aplicación.** Puedes usar ese mismo archivo en otros Meta Quest compatibles sin instalar Unity ni volver a compilar el proyecto.

Si la aplicación ya está instalada, ábrela desde el visor y continúa con la tabla de controles.

1. Localiza **`apkfinal.apk`** en la carpeta raíz del proyecto o copia ese archivo al equipo que usarás para instalar la app.
2. Habilita el **modo desarrollador** del visor desde la aplicación móvil **Meta Horizon**. Si aún no lo has configurado, sigue la [guía oficial de Meta](https://developers.meta.com/vr/documentation/android-apps/enable-developer-mode/).
3. Abre **Meta VR Developer Hub** en el equipo e inicia sesión con tu cuenta de desarrollador de Meta.
4. Conecta el visor al equipo mediante un cable USB de datos y acepta la autorización de **depuración USB** dentro del visor.
5. En **Device Manager**, selecciona el visor conectado. En la sección **Apps**, arrastra **`apkfinal.apk`** o pulsa **Add Build** y selecciona ese archivo. Espera a que termine la instalación. Puedes consultar la [guía oficial de instalación de APK](https://developers.meta.com/vr/documentation/unity/ts-mqdh-deploy-build/).
6. En el visor, abre la **Biblioteca** y entra en **Orígenes desconocidos / Unknown Sources** para localizar y abrir la aplicación.
7. Toma ambos controles. La experiencia comienza en el laboratorio virtual.

Para instalar la app en otro Meta Quest compatible, repite estos pasos con el mismo **`apkfinal.apk`**. El archivo contiene la versión de la app del momento en que se compiló; si se modifica el proyecto, será necesario generar un APK nuevo para distribuir esos cambios.

## Controles

| Acción | Control |
| --- | --- |
| Caminar hacia delante, atrás y a los lados | Joystick izquierdo; la dirección se orienta con el visor. |
| Teletransportarte | Apunta al suelo con el control derecho, empuja el joystick derecho hacia delante y suéltalo para confirmar. |
| Cancelar una teletransportación | Pulsa el botón de agarre lateral mientras eliges el destino. |
| Girar por pasos | Mueve el joystick derecho hacia los lados. |
| Pulsar un botón de la interfaz | Apunta con cualquiera de los controles y pulsa su gatillo frontal. |
| Seleccionar el microscopio | Apunta al microscopio y pulsa el botón de agarre lateral. |
| Tomar y girar un modelo | Mantén pulsado el botón de agarre lateral; suéltalo para dejar el modelo. |
| Salir de realidad aumentada | Pulsa **B** en el control derecho o el botón **VOLVER AL LABORATORIO**. |

El **gatillo frontal** se pulsa con el índice. El **agarre lateral**, también llamado *Grip*, está en el costado del control. Se utilizan para acciones diferentes: el gatillo activa botones y el agarre selecciona o sostiene objetos.

## Recorrido por el laboratorio

Al entrar, consulta el panel de instrucciones y sigue las señales del suelo para localizar el microscopio, la cámara de magnificación y la cámara de realidad aumentada. Puedes desplazarte con el joystick izquierdo o teletransportarte a puntos libres del piso.

### 1. Observar muestras en el microscopio

1. Acércate al microscopio.
2. Apunta al instrumento y pulsa el agarre lateral. También puedes apuntar a **Abrir microscopio** y pulsar el gatillo frontal.
3. Recorre las páginas del selector y elige una muestra por su identificador, por ejemplo, `M-001`.
4. Observa la fotografía y consulta las partículas registradas, la fecha de la muestra y el texto sobre efectos en la salud.
5. Pulsa **Cambiar muestra** para volver al selector o **Cerrar microscopio** para cerrar la pantalla.

El microscopio y la cámara de magnificación funcionan de forma independiente: cambiar una fotografía no cambia el modelo 3D seleccionado.

### 2. Explorar la cámara de magnificación

1. Localiza la **CÁMARA DE MAGNIFICACIÓN** y su panel de selección de partículas.
2. Pulsa el nombre de una partícula o usa **Partícula anterior** y **Siguiente partícula** para cambiar de modelo.
3. Observa cómo aparece ampliado sobre el pedestal y gira automáticamente.
4. Entra en la cámara, apunta al modelo y mantén el agarre lateral para tomarlo. Mueve el control para examinarlo desde distintos ángulos.
5. Suelta el agarre para que el modelo regrese al pedestal y continúe su giro.
6. Usa los botones de página de la ficha para consultar la descripción y, cuando estén disponibles, los efectos en la salud, las muestras relacionadas y las fuentes.

La cantidad de páginas depende de la información disponible para cada partícula. Al cambiar de modelo, su ficha vuelve a la primera página.

### 3. Ver partículas en realidad aumentada

1. Entra al cuarto contiguo y busca la cámara azul identificada como **CÁMARA DE REALIDAD AUMENTADA**.
2. Apunta al botón **INICIAR AR** del pedestal y pulsa el gatillo frontal. El laboratorio se oculta y aparecen partículas sobre la imagen de tu habitación.
3. Apunta a una partícula y pulsa una vez el agarre lateral. La partícula se acerca y gira frente a ti; puedes soltar el botón durante el acercamiento.
4. Para tomarla y girarla manualmente, vuelve a apuntar al modelo presentado y mantén el agarre lateral. Al soltarlo, regresa a su posición de presentación.
5. Consulta la ficha junto al modelo con los botones **Anterior** y **Siguiente**.
6. Pulsa **CERRAR MODELO** para devolver la partícula al grupo flotante y elegir otra.
7. Pulsa **VOLVER AL LABORATORIO** o **B** en el control derecho para regresar al laboratorio virtual.

Durante AR se suspenden el movimiento con joystick y la teletransportación; el seguimiento físico del visor y de los controles continúa activo. Si el dispositivo no permite iniciar passthrough, el pedestal muestra el motivo y el laboratorio permanece visible.
