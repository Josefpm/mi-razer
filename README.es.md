# Mi Razer

[English](README.md) · **Español**

Una app diminuta para Windows que controla un teclado y un ratón de Razer sin Razer Synapse, sin cuenta y sin conexión a internet.

> [!IMPORTANT]
> Solo funciona con estos dos modelos:
>
> | Dispositivo | ID USB |
> |---|---|
> | Teclado Razer Cynosa Lite | `1532:023F` |
> | Ratón Razer DeathAdder Essential (2021) | `1532:0098` |
>
> **¿Tienes otro teclado u otro ratón?** Mira [Haz tu propia versión](#haz-tu-propia-versión-para-otros-modelos).

![Pestaña del teclado](docs/keyboard-es.png)

![Pestaña del ratón](docs/mouse-es.png)

## Qué hace

- **Luz del teclado:** fija, respiración, dos colores, arcoíris o apagada, y el brillo. El Cynosa Lite tiene una sola zona de luz, así que no puede dar un color a cada tecla.
- **Avisos de bloqueo:** el teclado cambia de color con Bloq Mayús activado, o al activar o desactivar Bloq Num.
- **Ratón:** cinco niveles de DPI, frecuencia de respuesta (125, 500 o 1000 Hz) y luz del logo.
- **Botones del ratón:** el central y los laterales pueden funcionar como siempre o pulsar una combinación de teclas.
- **Atajos:** una tecla o un botón puede pulsar otras teclas, abrir un programa o una web, controlar la música, lanzar una macro o no hacer nada.
- **Macros:** teclas, texto y pausas, una vez o repetidas mientras pulsas.

La luz, los DPI y la frecuencia se guardan en los propios dispositivos. Los atajos, las macros y los avisos de bloqueo solo funcionan con la app en marcha; al cerrar la ventana se queda junto al reloj.

## Instalación

1. Descarga **Mi-Razer-1.2.0.exe** (español) o **My-Razer-1.2.0.exe** (inglés) desde [Releases](https://github.com/Josefpm/mi-razer/releases/latest).
2. Ponlo en una carpeta propia y ábrelo. No hay instalador.
3. Para quitarlo, desmarca *Iniciar con Windows* si lo habías activado, elige *Salir* en el icono junto al reloj y borra la carpeta.

Está creada y probada en Windows 10 de 64 bits. El programa no lleva firma digital, así que SmartScreen de Windows puede avisarte. Si prefieres no fiarte de un fichero descargado, [créalo tú](#créala-tú).

Si Razer Synapse también está abierto, los dos programas pueden pelearse por las luces.

## Comparación con Razer Synapse

Medido en el mismo ordenador con Windows 10 (4 procesadores lógicos y 16 GB de RAM) en diciembre de 2026:

| | Mi Razer | Razer Synapse |
|---|---:|---:|
| Memoria, ventana cerrada | **unos 23 MB** | 1148 MB |
| Memoria, ventana abierta | unos 80 MB | 1182 MB |
| Procesador, ventana cerrada | menos del 0,1 % | 0,15 % |
| Procesador, ventana abierta | del 0 al 2 % | 3,7 % |
| Procesos | 1 | 10 |
| Espacio en disco | 0,2 MB | unos 1900 MB |

Para leerlo con justicia:

- Synapse se midió **en su pantalla de inicio de sesión**, sin entrar, y **con sus cuatro servicios de fondo parados**. En uso normal sus cifras pueden ser distintas.
- Mi Razer solo deja junto al reloj un programa mínimo; la ventana se carga al abrirla y desaparece de la memoria al cerrarla. Con la ventana abierta, solo usa el procesador mientras dibuja un efecto de luz en movimiento.
- La memoria es la suma del espacio de trabajo de cada proceso. Esa suma cuenta varias veces la memoria compartida, así que infla los programas con muchos procesos.
- El espacio en disco incluye todo el software de Razer instalado en ese ordenador. Mi Razer usa además .NET Framework, que ya viene con Windows.
- Con la ventana cerrada, el uso de procesador es muy bajo en los dos. Las diferencias claras son la memoria, el número de procesos y el disco.
- **Synapse hace mucho más:** admite muchísimos dispositivos, actualiza el firmware, sincroniza perfiles en la nube y ofrece efectos Chroma e integración con juegos. Mi Razer solo hace lo que se indica arriba, para dos dispositivos.

## Privacidad

- No se conecta a internet ni recoge datos. Solo abre una web o un programa si tú creas un atajo para eso.
- Para los atajos, la app mira cada pulsación y la compara con tu lista. No registra lo que escribes.
- Tus ajustes están en `ajustes.txt`, junto al programa, como texto sin cifrar. **No pongas nunca contraseñas en una macro.**

## Haz tu propia versión para otros modelos

Puedes pedir que adapte este proyecto a un asistente de programación con IA que trabaje en tu ordenador, como Claude Code:

1. Conecta tu teclado y tu ratón.
2. Abre el asistente en una carpeta vacía.
3. Pega el prompt de **[PROMPT.es.md](PROMPT.es.md)** y responde a sus preguntas.

> [!WARNING]
> - El prompt busca **las mismas funciones que esta app**. Si tus dispositivos tienen más (luz por tecla, botones extra, luz en la rueda, conexión inalámbrica y batería, base de carga, perfiles internos…), tendrás que **modificar el prompt o pedirlas después**. Si tienen menos, habrá que quitar partes.
> - Cada modelo entiende órdenes distintas y no todas están documentadas. Puede que no funcione, o solo en parte.
> - Lo usas bajo tu responsabilidad. No dejes nunca que toque el firmware.

## Créala tú

No necesitas nada aparte de Windows. Descarga el código y ejecuta esto en su carpeta:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\compilar.ps1
```

Crea los dos programas, en español y en inglés, a partir del mismo código.

| Fichero en `src` | Contenido |
|---|---|
| `Razer.cs` | Comunicación con los dispositivos: **IDs USB y órdenes** |
| `App.cs` | Ventana y pestaña del teclado |
| `Raton.cs`, `PanelBotones.cs` | Pestaña del ratón y sus botones |
| `Atajos.cs`, `Macro.cs`, `PanelAtajos.cs` | Atajos y macros |
| `Dibujos.cs`, `Rotulo.cs` | Dibujos y nombres de los modelos |
| `Idioma.cs` | Español o inglés |
| `Avisos.cs` | Colores con Bloq Mayús y Bloq Num |
| `Programa.cs` | Arranque, modo de fondo, icono junto al reloj y ajustes |

## Límites conocidos

- El dibujo del teclado tiene la distribución española. El orden de sus cinco luces indicadoras y la posición de la tecla Fn son aproximados.
- Algunos nombres de teclas aparecen en el idioma de tu teclado de Windows.
- La luz del logo de este ratón solo es verde.

## Créditos y aviso legal

- El conocimiento del protocolo USB viene de [OpenRazer](https://github.com/openrazer/openrazer), el controlador de código abierto de Razer para Linux. Gracias.
- Hecho por Josefpm con la ayuda de Claude.
- Es un proyecto independiente, **sin relación con Razer Inc., que ni lo respalda ni le da soporte.** Razer, Cynosa, DeathAdder, Synapse y Chroma son marcas de Razer Inc. y aquí solo se usan para decir con qué dispositivos funciona. Los dibujos y las letras son originales.
- **Prohibido venderla.** Licencia [PolyForm Noncommercial 1.0.0](LICENSE) (texto oficial en inglés): puedes usarla, cambiarla y compartirla gratis para cualquier fin no comercial, manteniendo el aviso con el nombre del autor. No se permite venderla ni darle un uso comercial. Se ofrece sin ninguna garantía.

Consulta el [registro de cambios](CHANGELOG.es.md).
