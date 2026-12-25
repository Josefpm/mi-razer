# Prompt: your own version for other models

**English** · [Español](PROMPT.es.md)

Connect your Razer keyboard and mouse, open an AI coding assistant that can run commands on your Windows PC (for example, Claude Code) in an empty folder, and paste the text below. You don't need to know your model's code: the assistant will look it up.

> [!WARNING]
> This prompt asks for the **same functions as My Razer**. If your keyboard or mouse has more (per-key lighting, extra buttons, wheel light, wireless and battery, dock, on-board profiles…), add them to the *Extra functions* line before pasting it, or ask for them afterwards. It has not been tested with other models and may not work with yours.

```text
I want a small Windows app to control my Razer keyboard and mouse without Razer Synapse,
based on this project: https://github.com/Josefpm/mi-razer

That project only supports the Razer Cynosa Lite keyboard (1532:023F) and the Razer
DeathAdder Essential 2021 mouse (1532:0098). Adapt it to MY devices.

My keyboard: (write the model, or "find out")
My mouse: (write the model, or "find out")
App language: English
Extra functions my devices have and I want: (none, or list them)

Explain things to me in plain language; I may not be a programmer. Work in this order:

1. IDENTIFY. List the connected USB devices with vendor ID 1532 and give me their exact
   product IDs and models. Only read; change nothing. If I only have one of the two
   devices, leave the other's tabs out.

2. RESEARCH. Read this project's code (start with src/Razer.cs) and find my product IDs in
   the OpenRazer source: https://github.com/openrazer/openrazer
   For each device write down the transaction ID, LED IDs, lighting type (single zone,
   several zones or per key), matrix size, effects, brightness, DPI limits and stages,
   polling rates, and buttons. Don't assume mine work like the original ones. If a model
   isn't in OpenRazer, tell me and stop before sending it anything other than read commands.

3. TELL ME what can be done with my devices, what this project has that mine can't do, and
   what mine can do that this project doesn't include. Wait for my OK before continuing.

4. TEST SAFELY.
   - Start with read-only commands (firmware version, brightness, current effect, DPI).
   - Save my current settings before changing anything and restore them after each test.
   - Then try one reversible change at a time and ask me what I see.
   - Only send commands documented for my exact model. Never send firmware, bootloader,
     factory reset, serial number or device mode commands, and never try random values.
   - If a device rejects a command, stop and explain it; don't insist.

5. ADAPT the app. Keep it simple: C# with the compiler that ships with Windows
   (compilar.ps1), no installers or extra libraries. Change:
   - USB IDs and commands (src/Razer.cs).
   - The keyboard and mouse tabs: show only what my devices really support, with their real
     DPI limits, polling rates, zones and colours.
   - The mouse buttons (src/PanelBotones.cs), if Windows can detect them.
   - The drawings (src/Dibujos.cs) and names (src/Rotulo.cs, which only has some letters):
     my models, my keyboard's language layout, and original artwork, not Razer images or logos.
   - The app name and the names of its autostart entry and single-instance event, so that it
     doesn't clash with the original.
   Keep the shortcuts, macros, Caps Lock and Num Lock colour alerts, tray icon and
   "Start with Windows" (off by default).

6. RESPECT my privacy and my PC. No internet connections, no key logging, no administrator
   rights unless essential. Don't uninstall Synapse or stop programs or services without
   asking me. Tell me if Synapse is running, because it can interfere.

7. CHECK everything with my real devices: each effect, brightness, DPI, polling rate, button,
   shortcut and macro, closing to the tray, and that settings survive unplugging. Tell me
   clearly what you tested, what failed and what you couldn't test.

8. DELIVER the .exe, the source code and a short README with my models, what works and what
   doesn't. Credit Mi Razer (Josefpm) and OpenRazer. Mi Razer's licence forbids selling it or
   any commercial use: include its LICENSE file and check OpenRazer's licence before I share
   it with anyone.
```
