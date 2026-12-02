# Splatoon 3 mouse gyro for Ryujinx-Nextendo

Preview 4. Windows x64 opt-in preview for Nextendo 1.10.7, Splatoon 3 title 0100C2500FC20000, player 1, keyboard-backed Pro Controller.

### Keyboard bindings on Nextendo 1.10.7

The release UI calls ApplySelectedProfileSilently while rebuilding its list of profiles. The default item then replaces the active player's saved bindings in the editor. Apply the supplementary keyboard-profile.patch to release source containing that helper. The mirror's LoadProfiles already uses SetSelectedProfileSilently and does not need the supplementary patch. Explicit loading of defaults and linked named profiles retain their existing paths.

### Vertical response experiment

The keyboard settings panel adds an opt-in pitch prediction checkbox. The virtual sensor can lead the accumulated mouse position by up to 1.5 degrees during motion, using a 16 ms velocity estimate. Prediction settles back to the measured position after stopping. A correction at a sudden stop can be visible. The sensor's orientation, acceleration, angular velocity and integrated rotation all use the reported pitch. Old settings start with prediction off. Preserve sensitivity when comparing modes. In training, compare slow vertical tracking, sharp reversals, and stopping on the same target with both settings. The actual change in on-screen latency has not been measured.

### Native camera references

Savage Wind v0.6.0-alpha.6 supplies per-frame mouse travel to the camera input function, with separate handling for the nonlinear vertical response of chase cameras and per-camera scales. Longshot's Native mode updates the player camera's yaw and pitch. The ordinary stick path remains available in both projects. See Revivedx/SavageWindRecomp runtime/hle/input.c and Recomper/Longshot host/mouse_native.c.

The local Kalamar runtime/mouse_native.c uses game-specific integration in Splatoon 3 v11.3.0 in addition to the six-axis sensor. Comparing the locally installed 11.3.0 and 12.0.0 modules identified the corresponding newest-attitude selection and pitch-follow calculation in 12.0.0. These are candidate integration points for a maintainer-approved camera implementation. The shipping preview uses host input only. The existing game-side curve and follow remain active. Nextendo 1.10.7's ModLoader restricts user game patches for this title in the official-server configuration.

## Review and build

From a source checkout of the emulator, place this ZIP's contents in a separate folder. Run the following commands from the checkout, adjusting the archive path. Apply this cumulative patch to the original checkout. It updates the keyboard settings view and the input path. When starting from an earlier preview, first switch to a clean baseline.

```powershell
git apply --check C:/review/mouse-gyro.patch
git apply C:/review/mouse-gyro.patch
dotnet build src/Ryujinx/Ryujinx.csproj -c Release
dotnet run --project C:/review/tests/PoseChecks.csproj "-p:RyujinxRoot=$((Get-Location).Path)"
```

Use the project's regular release toolchain for distribution. The local preview was built by compiling the input assembly against the installed release's dependencies. Before changes, all 250 original methods with bodies matched the recompiled baseline in a comparison of disassembled IL instructions and operands. The comparison used the public KKiiya/Ryujinx-Nextendo mirror. The official 1.10.7 source archive returned HTTP 403. Application of the patch was checked against the mirror. The reference retail executable reports commit 40f1d6749ce3732391a08d45fbbb38c29866a7d6.

## Run

Open the keyboard bindings for player 1, then Aim with Mouse · Splatoon 3. Enable the feature, choose a capture key and set horizontal and vertical sensitivity. Save aim settings commits these title-specific preferences immediately and atomically under the active data directory, games/0100c2500fc20000/mouse-aim.ini. Reopening the panel discards unsaved edits. The saved values take precedence over the optional preview-1 launch defaults below.

```powershell
$env:RYUJINX_MOUSE_GYRO = '1'
$env:RYUJINX_MOUSE_GYRO_SENS = '0.06'
& ./Ryujinx.exe
```

Choose Keyboard as the input device and Pro Controller as the emulated controller for player 1 in the game's active input configuration. Keep Direct Mouse Access off. Turn on Motion Controls in Splatoon 3. Press the selected key (initially F7) in the focused game window to capture the mouse. Press the same key again or switch windows to release. Escape also releases capture and retains its normal emulator action. Continue using the usual keyboard mappings. The button selectors show the current assignments for left, right, wheel click and both side buttons. Choose a Pro Controller button or Unassigned for each, then Save aim settings. Defaults are ZR, ZL and three unassigned buttons. Settings from older previews load these defaults for missing assignments. Simultaneous presses combine with the keyboard. Mapping Y to a mouse button also triggers the normal recenter behavior. The mapped Y button recenters the sensor on its rising edge and reaches the game normally. The panel uses percentages of 0.06 controller degrees per raw count. The initial horizontal gain is 100% and the initial vertical gain is 125%, chosen because the tester observed slower vertical aim. This ratio is a starting point, not a measured correction. A saved disabled state overrides the launcher on subsequent runs. The actual on-screen turn also depends on the game's sensitivity.

## Input path

The raw mouse message queue accumulates relative counts between input polls. Capture temporarily registers a mouse receiver, suppresses legacy mouse messages and confines the pointer to the foreground client. Release restores the previous registration and cursor confinement when still owned by the feature. Focus loss also releases them from the message thread if emulation stalls. Absolute pointing devices are ignored. The HID update adds the mouse buttons to the existing pad and writes a consistent six-axis sample for P1. Ordinary keyboard actions and the network path use the emulator's existing code.

With continuous horizontal response disabled, the pose follows the flat-controller, world-yaw model in Kalamar's engine/runtime/mouse_gyro.c. The angle is integrated from raw counts, vertical tilt is bounded to 80 degrees, and angular velocity is expressed in body axes at the midpoint of each motion. The sensor supplies orientation, angle, acceleration and angular velocity. Interrupted samples longer than 250 ms discard their pending counts. With continuous response enabled (default), the horizontal rate uses Kalamar body-yaw mode 2 to compensate for tilt. Only the horizontal rate channel averages angular increments over an 8 ms window. This reduces gaps between USB mouse reports when the host updates HID every millisecond. The attitude and pitch consume all available counts immediately. The rate window can add a short tail of up to 8 ms. The original game camera still applies its own filtering and pitch curve. Online matchmaking and game code are outside this patch.

## Validation

The deterministic checks cover stationary samples, rate, distance independence, stopping, reversals, pitch clamping, gravity and reset. With a local build of the Kalamar C reference, the test also compared 1,000 mixed horizontal/vertical samples at varying polling intervals, checking all 18 components against an absolute tolerance of 0.00005. For the optional comparison, place a Windows x64 kalamar-reference.dll exporting mgyro_frame and mgyro_reset beside the test executable and pass --kalamar.

The additional checks cover independent X/Y gains, tilt compensation, area preservation, reversal and idle behavior of the rate window. A local UI smoke test instantiated the shipped keyboard view with its compiled XAML, opened the flyout, checked the defaults, rejected invalid sensitivity, changed the key and both gains, disabled the feature, and verified values after restart using the exact release runtime.

The tester confirmed mouse capture and usable aim in preview 1. The current preview still needs a physical side-by-side check at the horizon and while tilted. Compare continuous response on and off during slow horizontal tracking, stopping, and quick reversals. Verify vertical gain at several pitches. No multiplayer session has been tested. The official terms prohibit unfair advantages. Public multiplayer suitability is for the Nextendo maintainers to assess.

The preview 3 UI test loaded a preview 2 settings file, assigned R to the right mouse button and Y to the wheel click, saved, and read both assignments in a new process. Mapping tests cover five buttons, simultaneous presses, release and unassigned inputs. Physical buttons in this version still need confirmation in the training room.

## Attribution

The bundle includes the Ryujinx and Kalamar MIT notices and the notice for the earlier mouse-gyro work credited by Kalamar. The patch contains an adaptation of the sensor mathematics and a Windows input implementation. Project references follow.

- https://git.nextendo.network/NextendoNetwork/Ryujinx-Nextendo/releases/tag/v1.10.7
- https://github.com/KKiiya/Ryujinx-Nextendo
- https://github.com/CyriacFR/Kalamar
