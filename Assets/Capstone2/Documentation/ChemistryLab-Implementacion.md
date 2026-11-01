# Laboratorio Chemistry Lab de Capstone2

Escena: `Assets/Capstone2/Scenes/CapstoneVR_ChemistryLab.unity`.

La escena reutiliza la demostración URP del Chemistry Lab Environment Pack, importada en `Assets/Scenes/SampleScene.unity`. Se revisó el README de tres páginas en `Assets/Chemistry Lab Environment Pack/Documentation/Read Me.pdf`. El prefab `Chemistry Environment Base` contiene la estructura y ventanas; el montaje completo de muebles, luces, volumen de postprocesado, reflection probe y cuatro mapas de luz procede de la escena de demostración.

## Distribución

- `Estación 01 - Microscopio`: microscopio interactivo de Capstone2 sobre el tablero de `Round_Table`, cerca del borde de acceso. La altura se calcula contra el collider del tablero. Su pantalla conserva selector, fotografías, paginación y cierre. Se retiraron de esta copia la antigua mesa y sus patas.
- `Estación 02 - Partículas 3D`: catálogo de cinco modelos, incluido el ácaro texturizado, dentro de `Chemistry_Digital__Lab1`. Visor y panel de datos se orientan hacia la entrada diagonal de la cápsula. Se despejó el mobiliario que ocupaba ese espacio; el casco azul y el mostrador del pack se conservan.
- `Acceso al microscopio` y `Acceso a partículas`: referencias de ubicación visibles en la jerarquía. No son objetos de interfaz ni destinos forzados: la teleportación sigue aceptando el punto libre del piso al que se apunta.
- `Chemistry Lab - Entorno del pack` y `Chemistry Lab - Iluminación del pack`: organización del entorno, conservando los materiales URP y el montaje del autor. La cámara de demostración está inactiva; se utiliza la cámara del rig XR.

## Locomoción y sistemas

Se copiaron conjuntamente el rig XR, los sistemas de interacción, el EventSystem y las dos estaciones. Se reasignaron las referencias entre sus copias para que no dependan de objetos de la escena anterior.

- Joystick izquierdo: caminar y desplazamiento lateral.
- Control derecho: apuntar con el arco desde el mando; joystick hacia delante para preparar y soltarlo para teleportar.
- Joystick derecho lateral: giro por pasos.
- Agarre lateral: cancelar el salto o seleccionar el microscopio.
- Gatillo frontal: pulsar botones de UI.

El pack no incluía colliders en su montaje. Se añadieron colliders de malla al entorno y al mobiliario relevante, y `TeleportationArea` a cada una de las cuatro secciones del piso visible. No se colocó un piso invisible debajo del original.

El perfil `CapstoneQuestAndroid.asset` y la lista global de escenas inician en el laboratorio nuevo. La escena anterior `CapstoneVR_Prototype.unity` y la escena de demostración del pack se conservan.

## Comprobación

El menú `Capstone 2 > Probar controles y locomoción en Play Mode` admite ambas escenas Capstone. Utiliza entradas simuladas de Oculus Touch a través de las acciones reales de Input System, los interactores, el proveedor de teleportación y el transformador corporal de XRI. Se aprobaron 35 comprobaciones. El reporte de esta escena se conserva en `ChemistryLabValidation.json`.

Se revisaron visualmente ambas estaciones en Play Mode con materiales y postprocesado URP del pack. No se generó una APK. Queda por comprobar el rendimiento y la legibilidad final en un Meta Quest físico.

Para revisar manualmente: caminar entre estaciones, teleportar sobre el piso libre, abrir el microscopio con el agarre, seleccionar fotografías con ambos gatillos, entrar por la abertura diagonal de la cápsula y recorrer modelos y páginas de información.
