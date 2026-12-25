# My Razer

**English** · [Español](README.es.md)

A tiny Windows app that controls one Razer keyboard and one Razer mouse, without Razer Synapse, without an account and without an internet connection.

> [!IMPORTANT]
> It only works with these two models:
>
> | Device | USB ID |
> |---|---|
> | Razer Cynosa Lite keyboard | `1532:023F` |
> | Razer DeathAdder Essential (2021) mouse | `1532:0098` |
>
> **Different keyboard or mouse?** See [Make your own version](#make-your-own-version-for-other-models).

![Keyboard tab](docs/keyboard-en.png)

![Mouse tab](docs/mouse-en.png)

## What it does

- **Keyboard light:** static, breathing, two colours, spectrum or off, plus brightness. The Cynosa Lite has a single lighting zone, so it cannot colour individual keys.
- **Lock key alerts:** the keyboard changes colour while Caps Lock is on, or when Num Lock is on or off.
- **Mouse:** five DPI levels, polling rate (125, 500 or 1000 Hz) and logo light.
- **Mouse buttons:** the middle and side buttons can work as usual or press a key combination.
- **Shortcuts:** a key or button can press other keys, open a program or website, control media, run a macro or do nothing.
- **Macros:** keys, text and pauses, once or repeated while held.

Light, DPI and polling rate are stored in the devices themselves. Shortcuts, macros and lock key alerts only work while the app is running; closing the window leaves it next to the clock.

## Install

1. Download **My-Razer-1.2.0.exe** (English) or **Mi-Razer-1.2.0.exe** (Spanish) from [Releases](https://github.com/Josefpm/mi-razer/releases/latest).
2. Put it in a folder of its own and open it. There is no installer.
3. To remove it, untick *Start with Windows* if you had turned it on, choose *Exit* from the icon next to the clock and delete the folder.

It was built and tested on 64-bit Windows 10. The program is not digitally signed, so Windows SmartScreen may warn you. If you would rather not trust a downloaded file, [build it yourself](#build-it-yourself).

If Razer Synapse is running too, both programs may fight over the lights.

## Compared with Razer Synapse

Measured on the same Windows 10 PC (4 logical processors, 16 GB of RAM) in December 2026:

| | My Razer | Razer Synapse |
|---|---:|---:|
| Memory, window closed | **about 23 MB** | 1,148 MB |
| Memory, window open | about 80 MB | 1,182 MB |
| Processor, window closed | under 0.1 % | 0.15 % |
| Processor, window open | 0 to 2 % | 3.7 % |
| Processes | 1 | 10 |
| Disk space | 0.2 MB | about 1,900 MB |

How to read it fairly:

- Synapse was measured **at its login screen**, without signing in, and **with its four background services stopped**. In normal use its figures may be different.
- My Razer keeps only a minimal program next to the clock; the window is loaded when you open it and removed from memory when you close it. With the window open, it uses the processor only while drawing a moving light effect.
- Memory is the sum of each process's working set, which counts shared memory more than once and so inflates programs with many processes.
- Disk space covers all the Razer software installed on that PC. My Razer also uses .NET Framework, which already comes with Windows.
- With the window closed, processor use is very low in both. The clear differences are memory, number of processes and disk space.
- **Synapse does much more:** it supports a huge range of devices, updates firmware, syncs profiles through the cloud, and offers Chroma effects and game integration. My Razer does only what is listed above, for two devices.

## Privacy

- It makes no internet connections and collects no data. It only opens a website or program if you create a shortcut for that.
- For shortcuts, the app looks at each key press and compares it with your list. It does not record what you type.
- Your settings are in `ajustes.txt`, next to the program, as plain text. **Never put passwords in a macro.**

## Make your own version for other models

You can ask an AI coding assistant that works on your computer, such as Claude Code, to adapt this project:

1. Connect your keyboard and mouse.
2. Open the assistant in an empty folder.
3. Paste the prompt in **[PROMPT.md](PROMPT.md)** and answer its questions.

> [!WARNING]
> - The prompt aims for **the same functions as this app**. If your devices have more (per-key lighting, extra buttons, a wheel light, wireless and battery, a dock, on-board profiles…), you will have to **modify the prompt or ask for them afterwards**. If they have fewer, some parts must be removed.
> - Each model understands different commands, and not all are documented. It may not work, or only in part.
> - You use it at your own risk. Never let it touch the firmware.

## Build it yourself

You need nothing beyond Windows. Download the code and run this in its folder:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\compilar.ps1
```

It creates both programs, Spanish and English, from the same source. The code comments are in Spanish.

| File in `src` | Contents |
|---|---|
| `Razer.cs` | Communication with the devices: **USB IDs and commands** |
| `App.cs` | Window and keyboard tab |
| `Raton.cs`, `PanelBotones.cs` | Mouse tab and its buttons |
| `Atajos.cs`, `Macro.cs`, `PanelAtajos.cs` | Shortcuts and macros |
| `Dibujos.cs`, `Rotulo.cs` | Drawings and model names |
| `Idioma.cs` | Spanish or English |
| `Avisos.cs` | Caps Lock and Num Lock colours |
| `Programa.cs` | Start-up, background mode, tray icon and settings |

## Known limits

- The keyboard drawing shows the Spanish layout. The order of its five indicator lights and the position of the Fn key are approximate.
- Some key names appear in the language of your Windows keyboard.
- The logo light on this mouse is green only.

## Credits and legal notice

- Knowledge of the USB protocol comes from [OpenRazer](https://github.com/openrazer/openrazer), the open-source Razer driver for Linux. Thank you.
- Made by Josefpm with the help of Claude.
- This is an independent project, **not affiliated with, endorsed by or supported by Razer Inc.** Razer, Cynosa, DeathAdder, Synapse and Chroma are trademarks of Razer Inc., used here only to say which devices it works with. The drawings and lettering are original.
- **Not for sale.** Licensed under [PolyForm Noncommercial 1.0.0](LICENSE): you may use, change and share it for free for any noncommercial purpose, keeping the notice with the author's name. Selling it or using it commercially is not allowed. It comes without any warranty.

See the [changelog](CHANGELOG.md).
