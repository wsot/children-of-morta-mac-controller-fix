## Children of Morta (Steam Version) macOS Controller Fix

These files restore modern **Xbox**, **PS4**, **PS5**, **PS3**, **generic macOS / HID**, and **Steam Input** controller support (over Bluetooth or USB, including dual-motor vibration and native Xbox/PlayStation button prompts) for **Children of Morta** on recent versions of macOS.

### Supported Controllers
- **Xbox:** Xbox 360, Xbox One, Xbox Series X|S, and Elite controllers (Xbox button prompts)
- **PlayStation:** PS4 (DualShock 4 v1/v2, Wireless Adapter), PS5 (DualSense and DualSense Edge), and PS3 (DualShock 3) — automatically enables PlayStation button prompts (touchpad click on PS4/PS5 also maps to Back/Share)
- **Steam Input:** Works with Steam Input **enabled or disabled** — uses **native `ISteamInput` (`SteamInput006`) over Steam IPC** with bundled `Resources/steam_input/` action manifests and default controller layouts (supporting custom remapping, Xbox/PlayStation button glyphs, touchpad-to-Back on PS4/PS5, and dual-motor vibration without depending on macOS virtual HID gamepads), plus automatic SDL3 fallback if disabled or using a legacy-only layout
- **Generic / macOS:** Apple MFi / `GameController.framework` controllers, `SDL_GameControllerDB` controllers (e.g., 8BitDo, Logitech, Switch Pro), and raw generic USB/Bluetooth HID joysticks (Xbox fallback prompts)

### What's Included
The `Contents/` folder mirrors the inside of `ChildrenOfMorta.app/Contents/`:

- `Contents/Frameworks/libSDL3.dylib` — universal (`x86_64` + `arm64`) **SDL 3.4.22**
- `Contents/Resources/Data/Managed/Rewired_OSX.dll` — SDL3 + native `ISteamInput` (`SteamInput006`) replacement Rewired macOS input plugin (replaces the legacy 2019 `IOKit` / `ForceFeedback.framework` plugin)
- `Contents/Resources/gamecontrollerdb.txt` — updated mappings from [`mdqinc/SDL_GameControllerDB`](https://github.com/mdqinc/SDL_GameControllerDB)
- `Contents/Resources/steam_input/` — bundled Steam Input Action Manifest (`steam_input_manifest.vdf`) and default per-controller layouts (`gamepad_xboxone.vdf`, `gamepad_xbox360.vdf`, `gamepad_ps4.vdf`, `gamepad_ps5.vdf`, `gamepad_ps3.vdf`, `gamepad_switch_pro.vdf`, `gamepad_neptune.vdf`, `gamepad_generic.vdf`)
- `src/Rewired_OSX.cs` — C# source code for `Rewired_OSX.dll`

The game executable, `UnityPlayer.dylib`, `Rewired_Core.dll`, `Assembly-CSharp.dll`, and all Unity assets are left completely untouched.

### Installation
1. Locate Children of Morta's `Contents` folder:
   - Default Steam path: `~/Library/Application Support/Steam/steamapps/common/ChildrenOfMorta/ChildrenOfMorta.app/Contents`
   - Or right-click **Children of Morta** in Steam → **Manage** → **Browse local files**, then right-click `ChildrenOfMorta.app` → **Show Package Contents** → `Contents`.

2. Back up the original `Rewired_OSX.dll` **outside** `Resources/Data/Managed/`:
   ```bash
   COM_CONTENTS="$HOME/Library/Application Support/Steam/steamapps/common/ChildrenOfMorta/ChildrenOfMorta.app/Contents"
   cp -p "$COM_CONTENTS/Resources/Data/Managed/Rewired_OSX.dll" "$COM_CONTENTS/Resources/Data/Rewired_OSX.dll.orig"
   ```
   > **Important:** Do **not** leave a `.dll` backup inside `Resources/Data/Managed/`, or Mono may scan it.

3. Copy the files from this repository's `Contents/` directory into `ChildrenOfMorta.app/Contents/`:
   - Copy `Contents/Frameworks/libSDL3.dylib` → `ChildrenOfMorta.app/Contents/Frameworks/libSDL3.dylib` (new file)
   - Copy `Contents/Resources/gamecontrollerdb.txt` → `ChildrenOfMorta.app/Contents/Resources/gamecontrollerdb.txt` (new file)
   - Copy `Contents/Resources/steam_input/` → `ChildrenOfMorta.app/Contents/Resources/steam_input/` (new folder containing `.vdf` files)
   - Copy `Contents/Resources/Data/Managed/Rewired_OSX.dll` → `ChildrenOfMorta.app/Contents/Resources/Data/Managed/Rewired_OSX.dll` (replace)

4. Clear macOS Gatekeeper quarantine attributes on the copied files (required if you downloaded them via a browser or AirDrop; `git clone` and `curl` do not set `com.apple.quarantine`):
   ```bash
   COM_CONTENTS="$HOME/Library/Application Support/Steam/steamapps/common/ChildrenOfMorta/ChildrenOfMorta.app/Contents"
   xattr -d com.apple.quarantine \
     "$COM_CONTENTS/Frameworks/libSDL3.dylib" \
     "$COM_CONTENTS/Resources/gamecontrollerdb.txt" \
     "$COM_CONTENTS/Resources/Data/Managed/Rewired_OSX.dll"
   xattr -dr com.apple.quarantine "$COM_CONTENTS/Resources/steam_input"
   ```

### Steam Input
The fix works out of the box with Steam Input **enabled** or **disabled**:
- **Steam Input enabled (Native `ISteamInput`):** Acquires `SteamInput006` directly from Steam's already-loaded `libsteam_api.dylib` and loads `Contents/Resources/steam_input/steam_input_manifest.vdf` via `SetInputActionManifestFilePath()`. Inputs, custom Steam Input remappings, button glyphs, and dual-motor rumble all travel directly over Steam IPC — **completely bypassing Valve's broken macOS virtual HID gamepad driver**.
- **Steam Input enabled (Legacy fallback):** If a user switches Steam's layout to a legacy XInput-only template while Valve's self-updated `steam_osx` binary lacks `com.apple.developer.hid.virtual.device` (leaving 0 virtual gamepads for ~3 seconds), the plugin automatically falls back to direct native SDL3 controller input (with correct Xbox/PlayStation prompts and vibration) so controllers still work.
- **Steam Input disabled:** Uses direct native SDL3 HIDAPI / MFi / IOKit access.

> **macOS Steam Client Note:** Valve's self-updated `~/Library/Application Support/Steam/Steam.AppBundle/Steam/Contents/MacOS/steam_osx` binary can lack Apple's `com.apple.developer.hid.virtual.device` entitlement, which prevents `libsteaminput.dylib` from creating virtual HID gamepads. Native `ISteamInput` (`SteamInput006`) avoids this limitation entirely for the bundled `"Gamepad"` action layout (including custom remappings inside Steam's Controller Configurator). If controllers still do not respond, check **System Settings → Privacy & Security → Input Monitoring** (and **Bluetooth**, if wireless) for **Steam** or Children of Morta.

### Uninstalling / Reverting
Restore the original `Rewired_OSX.dll.orig` backup and remove `libSDL3.dylib`, `gamecontrollerdb.txt`, and `steam_input/`:
```bash
COM_CONTENTS="$HOME/Library/Application Support/Steam/steamapps/common/ChildrenOfMorta/ChildrenOfMorta.app/Contents"
mv "$COM_CONTENTS/Resources/Data/Rewired_OSX.dll.orig" "$COM_CONTENTS/Resources/Data/Managed/Rewired_OSX.dll"
rm -f "$COM_CONTENTS/Frameworks/libSDL3.dylib" "$COM_CONTENTS/Resources/gamecontrollerdb.txt"
rm -rf "$COM_CONTENTS/Resources/steam_input"
```
Alternatively, delete `Frameworks/libSDL3.dylib`, `Resources/gamecontrollerdb.txt`, and `Resources/steam_input/`, and run **Verify integrity of game files** in Steam.

### Compatibility & Licensing
- Universal `libSDL3.dylib` (`x86_64` + `arm64`) and AnyCPU Mono `Rewired_OSX.dll` (tested via Rosetta 2 on macOS 27.2.1 `26B131`).
- These changes were generated by Gemini Neon.
- `SDL3` and `SDL_GameControllerDB` (`gamecontrollerdb.txt`) are licensed under the **zlib license**.
