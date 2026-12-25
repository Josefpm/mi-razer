# Prompt: tu propia versión para otros modelos

[English](PROMPT.md) · **Español**

Conecta tu teclado y tu ratón de Razer, abre en una carpeta vacía un asistente de programación con IA que pueda ejecutar órdenes en tu Windows (por ejemplo, Claude Code) y pega el texto de abajo. No necesitas saber el código de tu modelo: lo buscará el asistente.

> [!WARNING]
> Este prompt pide las **mismas funciones que Mi Razer**. Si tu teclado o tu ratón tienen más (luz por tecla, botones extra, luz en la rueda, conexión inalámbrica y batería, base de carga, perfiles internos…), añádelas en la línea *Funciones extra* antes de pegarlo, o pídelas después. No se ha probado con otros modelos y puede que no funcione con los tuyos.

```text
Quiero una app pequeña para Windows que controle mi teclado y mi ratón de Razer sin Razer
Synapse, basada en este proyecto: https://github.com/Josefpm/mi-razer

Ese proyecto solo admite el teclado Razer Cynosa Lite (1532:023F) y el ratón Razer
DeathAdder Essential 2021 (1532:0098). Adáptalo a MIS dispositivos.

Mi teclado: (escribe el modelo, o "averígualo")
Mi ratón: (escribe el modelo, o "averígualo")
Idioma de la app: español
Funciones extra que tienen mis dispositivos y quiero: (ninguna, o enuméralas)

Explícame las cosas con palabras sencillas; puede que no sepa programar. Sigue este orden:

1. IDENTIFICA. Enumera los dispositivos USB conectados con ID de fabricante 1532 y dime sus
   ID de producto y modelos exactos. Solo lee; no cambies nada. Si solo tengo uno de los dos,
   quita las pestañas del otro.

2. INVESTIGA. Lee el código de este proyecto (empieza por src/Razer.cs) y busca mis ID de
   producto en el código de OpenRazer: https://github.com/openrazer/openrazer
   Anota de cada dispositivo el ID de transacción, los ID de los LED, el tipo de luz (una
   zona, varias zonas o por tecla), el tamaño de la matriz, los efectos, el brillo, los
   límites y niveles de DPI, las frecuencias de sondeo y los botones. No supongas que los
   míos funcionan como los originales. Si un modelo no está en OpenRazer, dímelo y para
   antes de enviarle nada que no sean órdenes de lectura.

3. CUÉNTAME qué se puede hacer con mis dispositivos, qué tiene este proyecto que los míos no
   puedan hacer y qué pueden hacer los míos que este proyecto no incluya. Espera mi visto
   bueno antes de seguir.

4. PRUEBA CON CUIDADO.
   - Empieza por órdenes de lectura (versión de firmware, brillo, efecto actual, DPI).
   - Guarda mis ajustes actuales antes de cambiar nada y devuélvelos después de cada prueba.
   - Luego haz un solo cambio reversible cada vez y pregúntame qué veo.
   - Envía solo órdenes documentadas para mi modelo exacto. Nunca envíes órdenes de firmware,
     bootloader, restauración de fábrica, número de serie o modo del dispositivo, ni pruebes
     valores al azar.
   - Si un dispositivo rechaza una orden, para y explícamelo; no insistas.

5. ADAPTA la app. Mantenla sencilla: C# con el compilador que ya trae Windows (compilar.ps1),
   sin instaladores ni bibliotecas extra. Cambia:
   - Los ID USB y las órdenes (src/Razer.cs).
   - Las pestañas de teclado y ratón: enseña solo lo que mis dispositivos admiten de verdad,
     con sus límites de DPI, frecuencias, zonas y colores reales.
   - Los botones del ratón (src/PanelBotones.cs), si Windows puede detectarlos.
   - Los dibujos (src/Dibujos.cs) y los nombres (src/Rotulo.cs, que solo tiene algunas
     letras): mis modelos, el idioma de mi teclado y dibujos originales, no imágenes ni
     logotipos de Razer.
   - El nombre de la app, el de su entrada de inicio con Windows y el de su evento de
     instancia única, para que no choque con la original.
   Conserva los atajos, las macros, los avisos de color de Bloq Mayús y Bloq Num, el icono
   junto al reloj e "Iniciar con Windows" (desactivado al principio).

6. RESPETA mi privacidad y mi ordenador. Sin conexiones a internet, sin registrar lo que
   escribo y sin permisos de administrador salvo que sean imprescindibles. No desinstales
   Synapse ni pares programas o servicios sin preguntarme. Avísame si Synapse está abierto,
   porque puede interferir.

7. COMPRUEBA todo con mis dispositivos reales: cada efecto, brillo, DPI, frecuencia, botón,
   atajo y macro, que al cerrar se quede junto al reloj y que los ajustes sobrevivan al
   desenchufar. Dime con claridad qué has probado, qué ha fallado y qué no has podido probar.

8. ENTRÉGAME el .exe, el código fuente y un README corto con mis modelos, lo que funciona y lo
   que no. Cita a Mi Razer (Josefpm) y a OpenRazer. La licencia de Mi Razer prohíbe venderlo y
   cualquier uso comercial: incluye su fichero LICENSE y revisa la licencia de OpenRazer antes
   de que lo comparta con nadie.
```
