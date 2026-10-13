# UI magenta del Editor de Unity

Verificado por MCP el 12 de octubre de 2026 en Unity 6000.2.10f1.

El magenta afectaba a los textos, iconos y barras del Editor y al renderizado de Scene View. Game View y los 61 elementos uGUI de la escena usaban shaders compatibles y no presentaban errores de compilacion.

## Pruebas y resultado

- GPU: AMD Radeon(TM) Graphics integrada. Driver reportado: 31.0.12044.59001.
- Direct3D11: UI magenta; limpiar la cache de shaders internos no lo corrigio.
- Cambiar texto de SDF a Bitmap recupero parte de los textos, pero quedaron barras e iconos magenta incluso tras reiniciar.
- Reiniciar con `-force-glcore` activo OpenGLCore 4.5 y recupero todo el UI y la geometria de Scene View.
- Se restauro SDF y la compilacion asincrona original. El UI siguio correcto con OpenGLCore y la consola no reporto errores ni advertencias.

Esto localiza el fallo en la ruta de renderizado Direct3D11 del Editor en esta maquina. Las pruebas no distinguen entre un defecto del driver y un defecto interno de Unity en esa ruta.

## Apertura del proyecto

Con Unity cerrado, ejecutar `Tools/Abrir-Unity-OpenGL.cmd`. El archivo abre este proyecto con Unity 6000.2.10f1 y `-force-glcore`. Abrirlo desde Hub sin ese argumento puede volver a usar Direct3D11.

El cambio de backend se aplica al Editor iniciado con ese argumento. No se cambiaron los materiales, las escenas ni las APIs graficas del build Android. Se habilito la reconexion automatica de MCP para mantener el control tras reiniciar el Editor.

Capturas de comprobacion locales: `Library/MagentaDiagnostics/editor-bitmap-restarted.png`, `editor-opengl.png` y `editor-opengl-sdf-final.png`.

Referencia oficial: [Argumentos graficos del Editor de Unity 6.2](https://docs.unity3d.com/6000.2/Documentation/Manual/EditorCommandLineArguments.html#gfx-api-arguments).
