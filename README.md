# Mouse Aim for Ryujinx-Nextendo

Play Splatoon 3 with a keyboard and mouse on 64-bit Windows. Mouse movement drives the motion sensor of an emulated Pro Controller. Splatoon 3 still controls how the camera responds and how far it can tilt. This is an independent community project.

## Install

1. Download and run **Instalar-Mira.exe** from the [latest release](https://github.com/yurimg31/ryujinx-mouse-aim/releases/latest).
2. Choose an installation mode and click **Instalar** (Install). The installer uses Portuguese labels.

   | What you want to do | Option to select |
   | --- | --- |
   | Download Nextendo and install mouse aim | **Baixar Nextendo e instalar a mira** |
   | Add mouse aim to an existing installation | **Usar um Nextendo que já está instalado** |

   For an existing installation, the installer looks for a previous install, checks next to the installer, checks for a running Ryujinx instance, and searches Downloads and Games folders. If needed, click **Procurar...** (Browse) and select the folder containing `Ryujinx.exe` or the parent of the `publish` folder.
3. Open the **Nextendo com Mira** desktop shortcut. On a fresh installation, set up Nextendo with your own console files, your copy of the game, and your account for services that require one.

Mouse Aim v4 supports **Nextendo 1.10.7 for Windows x64**. The installer checks the latest releases of both projects. If a new Nextendo version comes out before a compatible mouse aim update, the installer shows both versions and offers the tested combination. [Nextendo releases](https://git.nextendo.network/NextendoNetwork/Ryujinx-Nextendo/releases)

The installer verifies the official package and executable using SHA-256. For an existing installation, it places the mouse aim executable alongside the original. If GitHub is unavailable, the installer can use its bundled mouse aim patch. A fresh installation needs access to Nextendo’s official download server.

## Play Splatoon 3

1. Open Nextendo’s input settings. For **Player 1**, select **Keyboard** as the input device and **Pro Controller** as the controller type.
2. Open **Aim with Mouse · Splatoon 3**. Enable mouse aim, set horizontal and vertical sensitivity, assign the mouse buttons, and choose a capture key. Save your aim settings and apply the controller settings.
3. Enable **Motion Controls** in Splatoon 3. With the game window focused, press **F7** to capture the mouse. Press it again to release it. If you changed the capture key, use that key instead.

**Anticipate vertical aim (experimental)** makes the virtual controller tilt slightly ahead of the measured angle while the mouse is moving. When the mouse stops, the tilt settles back to the measured angle. To see whether you prefer it, try it on and off in the training room at the same sensitivity. Network integration and multiplayer between PCs have yet to be verified by this project.

## Update or remove

Run the installer again to update. Automatic installation stores the emulator in `%LOCALAPPDATA%\NextendoMouseAim\versions`. To launch the original emulator, open `Ryujinx.exe`.

To remove mouse aim, close the emulator, delete `Ryujinx.MouseAim.exe` and `MouseAim.Start.exe`, and remove the **Nextendo com Mira** desktop shortcut. Keep your data and save folders.

## Development and credits

This project was **vibe coded with help from OpenAI Codex**. The author guided the design and tested the aiming behavior in-game. The installer is written in C# using Windows Forms and .NET Framework. The patch package contains the data needed to reconstruct the tested executable and a manifest for integrity checks.

- **Ryujinx Team and Contributors** and **NextendoNetwork** developed the emulator, input system, interface, and distribution this project builds on. [Ryujinx-Nextendo](https://git.nextendo.network/NextendoNetwork/Ryujinx-Nextendo)
- The virtual sensor math was adapted from **Kalamar**. The license notices credit **The Kalamar contributors**, **Valiantsin Dzerakh**, and **daniel-madrid-07** for earlier mouse-to-gyro work. [Kalamar](https://github.com/CyriacFR/Kalamar) · [License notices](source/licenses)
- **KKiiya**’s public mirror served as a reference for building and comparing the input layer. **Savage Wind**, **Longshot**, and **Epic KM** served as references for comparing approaches to mouse aim. [Nextendo mirror](https://github.com/KKiiya/Ryujinx-Nextendo) · [Savage Wind](https://github.com/Revivedx/SavageWindRecomp) · [Longshot](https://github.com/Recomper/Longshot) · [Epic KM](https://github.com/Alios5/epic-km)

## Build and test

On Windows, run `.\build.ps1` to build `dist\Instalar-Mira.exe`. Run `.\tools\test.ps1` to test the download, executable reconstruction, reinstallation, and shortcut creation in an isolated folder. [Mouse aim patch](source/mouse-gyro.patch) · [Maintainer instructions](source/README.md) · [Keyboard profile fix](source/keyboard-profile.patch)

To regenerate the distribution package from the exact v4 executables, run `python tools/make_payload.py Ryujinx.exe Ryujinx.MouseGyro4.exe`.
