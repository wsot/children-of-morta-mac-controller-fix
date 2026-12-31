# AGENTS.md — Children of Morta macOS Controller Fix

Reference notes for maintaining, updating, or extending controller support in `children-of-morta` (macOS Steam version).

---

## 1. Repository & Target Layout

Files under `Contents/` map directly inside Steam's `ChildrenOfMorta.app` (`~/Library/Application Support/Steam/steamapps/common/ChildrenOfMorta/ChildrenOfMorta.app/`):

- `Contents/Frameworks/libSDL3.dylib` — universal (`x86_64` + `arm64`) official **SDL3**
- `Contents/Resources/gamecontrollerdb.txt` — mapping database from [`mdqinc/SDL_GameControllerDB`](https://github.com/mdqinc/SDL_GameControllerDB)
- `Contents/Resources/steam_input/` — bundled Steam Input `"Action Manifest"` (`steam_input_manifest.vdf`) and default per-controller config VDFs (`gamepad_xboxone.vdf`, `gamepad_xbox360.vdf`, `gamepad_ps4.vdf`, `gamepad_ps5.vdf`, `gamepad_ps3.vdf`, `gamepad_switch_pro.vdf`, `gamepad_neptune.vdf`, `gamepad_generic.vdf`)
- `Contents/Resources/Data/Managed/Rewired_OSX.dll` — SDL3 + native `ISteamInput` (`SteamInput006`) replacement Rewired macOS plugin
- `src/Rewired_OSX.cs` — C# source for `Rewired_OSX.dll`
- `README.md` — end-user installation and revert instructions
- `AGENTS.md` — this file

Never commit `Rewired_OSX.dll.orig` or `.DS_Store` files.

### Current Pinned Versions & Checksums
- **SDL3:** `3.4.22`
  - Source DMG: `https://github.com/libsdl-org/SDL/releases/download/release-3.4.22/SDL3-3.4.22.dmg`
  - DMG SHA-256: `9f5e89a9280b25ed82fc74f647d56fc75e5aac10da3e79851db43c9725365231`
  - Binary path inside DMG: `SDL3.xcframework/macos-arm64_x86_64/SDL3.framework/Versions/A/SDL3`
- **gamecontrollerdb.txt:** `https://raw.githubusercontent.com/mdqinc/SDL_GameControllerDB/master/gamecontrollerdb.txt`

### Critical Target Constraints
- `ChildrenOfMorta.app/Contents/MacOS/Children of Morta` and `Frameworks/UnityPlayer.dylib` are **`x86_64`** Mach-O binaries (Unity `2019.2.15f1`, MonoBleedingEdge, running via Rosetta 2 on Apple Silicon). **`libSDL3.dylib` MUST include an `x86_64` slice.** Never copy `arm64`-only Homebrew libraries (`/opt/homebrew/opt/sdl3/lib/libSDL3.dylib`) into `Frameworks/`.
- The app bundle, executable, and `UnityPlayer.dylib` are **completely unsigned**. **Do NOT sign `ChildrenOfMorta.app`, `MacOS/Children of Morta`, or `Frameworks/UnityPlayer.dylib` with Hardened Runtime**, or Mono's JIT will crash.
- Keep `libSDL3.dylib` at the exact path `Contents/Frameworks/libSDL3.dylib` because `Rewired_OSX.dll` P/Invokes `@executable_path/../Frameworks/libSDL3.dylib`.
- Do **not** leave backup `.dll` files inside `Resources/Data/Managed/` (store backups outside `Managed/`, e.g. `Resources/Data/Rewired_OSX.dll.orig`).
- Leave `libSDL3.dylib` untouched (do not run `install_name_tool` on it) so its shipped signature stays intact; `dlopen` resolves `@executable_path/../Frameworks/libSDL3.dylib` directly even with SDL3's `@rpath/SDL3.framework/Versions/A/SDL3` install name.

---

## 2. Reverse-Engineered Children of Morta / Rewired Behavior

Children of Morta ships with **Rewired** (`Rewired_Core.dll` + `Rewired_OSX.dll`) targeting Mono 4.x (`mscorlib.dll` v4.0.0.0).

Key invariants from inspecting `Rewired_Core.dll`, `Rewired_OSX.dll`, `Assembly-CSharp.dll`, and `Resources/Data/StreamingAssets/AssetBundles/core`:

1. **`Rewired.InputManager` configuration (`AssetBundles/core`):**
   - `osx_primaryInputSource = 0` (`Native`)
   - `alwaysUseUnityInput = 0`
   - `platformVars_osxStandalone = { disableKeyboard: 0, ignoreInputWhenAppNotInFocus: 1 }`
2. **Only entrypoint into `Rewired_OSX.dll`:**
   - `Assembly-CSharp.dll::Rewired.Utils.ExternalTools.GetPlatformInitializer()` calls `Rewired.Utils.Platforms.OSX.Main.GetPlatformInitializer()`.
   - `Rewired_Core.dll` declares `[assembly: InternalsVisibleTo("Rewired_OSX")]`, so `Rewired_OSX.dll` can subclass `Rewired.PlatformInitializer` and `Rewired.PlatformInputManager` and implement `Rewired.Interfaces.IInputManagerJoystick`, `IInputManagerJoystickPublic`, `IInputSource`, and `IElementIdentifierTool` without touching `Rewired_Core.dll`, `Assembly-CSharp.dll`, or any Unity assets.
3. **Why the original 2019 `Rewired_OSX.dll` fails on modern macOS:**
   - Uses legacy raw `IOKit` `IOHIDManager` and `ForceFeedback.framework` (`FFCreateDevice`), with no `GameController.framework` (`GCController`) or `CoreHaptics` support.
   - Its 2019 `ControllerDataFiles.asset` lacks hardware maps for PS5 DualSense / DualSense Edge, Xbox Series X|S, newer Xbox One BT firmwares, and modern macOS generic/MFi controllers.
4. **Template gate (`Assembly-CSharp.dll::Zyklus.InputHandling.RewiredAPI.TryAddRewiredController`):**
   - Calls `controller.GetTemplate<IGamepadTemplate>()` and **silently rejects** any controller returning `null`.
5. **Button glyphs (`Zyklus.InputHandling.RewiredAPI.GetGamepadControllerType`):**
   - Compares `gamepad.controller.name` (copied from `IInputManagerJoystickPublic.name` in `Rewired.Joystick..ctor(BridgedController)`) against `hardware_maps_` serialized in `AssetBundles/core`:
     - `"Sony DualShock 3"` → `ControllerEnum.PS4Controller` (PlayStation glyphs)
     - `"Sony DualShock 4"` → `ControllerEnum.PS4Controller` (PlayStation glyphs)
     - `"Xbox 360 Controller"` → `ControllerEnum.XboxController` (Xbox glyphs)
     - `"Xbox One Controller"` → `ControllerEnum.XboxController` (Xbox glyphs)
     - `"Joy-Con™ (L)"`, `"Joy-Con™ (R)"`, `"Nintendo Switch Console™"`, `"Joy-Con™ (Dual)"` → `ControllerEnum.SwitchController`
     - Any other name → falls back to `ControllerEnum.XboxController`
6. **Built-in `StandardizedGamepad` resolution (`Rewired_Core.dll::ControllerDataFiles.GetHardwareJoystickMap_InputManager`):**
   - When `BridgedControllerHWInfo.inputSource == InputSource.SDL2` (`0x13`) and `hw_isSDL2Gamepad == true`, `Rewired_Core.dll` automatically resolves `StandardizedGamepad` (`04c23ab3-2b99-4404-a5c4-f0df7e62938f`), which maps to `GamepadTemplate` (`83b427e4-086f-47f3-bb06-be266abd1ca5`) and satisfies `TryAddRewiredController`.
   - `RewiredAPI` uses these `IGamepadTemplate` members: `get_a`, `get_b`, `get_x`, `get_y`, `get_leftBumper`, `get_rightBumper`, `get_leftTrigger`, `get_rightTrigger`, `get_back`, `get_start`, `get_leftStick`, `get_rightStick`, `get_dPad`.
7. **Exact `StandardizedGamepad.sdl2_OSX` layout (`AssetBundles/core`):**
   - **6 Axes:**
     - `0`: Left Stick X (`-1..1`)
     - `1`: Left Stick Y (`-1..1`, **`invert = 1` in Rewired asset**)
     - `2`: Right Stick X (`-1..1`)
     - `3`: Right Stick Y (`-1..1`, **`invert = 1` in Rewired asset**)
     - `4`: Left Trigger (`0..1`)
     - `5`: Right Trigger (`0..1`)
   - **CRITICAL:** Do **not** pre-invert Y axes in `Rewired_OSX.dll` — Rewired already applies `invert = 1` on axes `1` and `3`.
   - **15 Buttons:**
     - `0`: South (A / Cross) — SDL btn `0`
     - `1`: East (B / Circle) — SDL btn `1`
     - `2`: West (X / Square) — SDL btn `2`
     - `3`: North (Y / Triangle) — SDL btn `3`
     - `4`: L1 / LB — SDL btn `9`
     - `5`: R1 / RB — SDL btn `10`
     - `6`: Back / Share — SDL btn `4` (OR `20` Touchpad click on PS4/PS5)
     - `7`: Start / Options — SDL btn `6`
     - `8`: Special / Guide — SDL btn `5`
     - `9`: L3 — SDL btn `7`
     - `10`: R3 — SDL btn `8`
     - `11`: D-Pad Up — SDL btn `11`
     - `12`: D-Pad Right — SDL btn `14`
     - `13`: D-Pad Down — SDL btn `12`
     - `14`: D-Pad Left — SDL btn `13`
8. **Vibration:**
   - `Rewired.Joystick.UpdateLocalControllerVibration()` calls `IInputManagerJoystickPublic.SetVibration(float amount, int motorIndex)` for motor `0` (low-frequency) and motor `1` (high-frequency), and `StopVibration()`.
9. **macOS Steam Input stack:**
   - Modern macOS `Steam.app` holds `com.apple.developer.hid.virtual.device = true` and uses universal `libsteaminput.dylib` (`IOHIDUserDeviceCreateWithProperties`) to create userspace virtual HID gamepads (`GamePad-1`..`GamePad-16`, `VID=0x045e`, `PID=0x028e`, `Version=0`). No kernel extension is required.
   - `libsteaminput.dylib` registers a no-op `IOHIDUserDeviceRegisterSetReportBlock` callback (returns `0`), so HID output reports sent via `SDL_RumbleGamepad` to a macOS Steam Virtual Gamepad are silently dropped.
   - When Steam Input is enabled, Steam sets `SDL_GAMECONTROLLER_ALLOW_STEAM_VIRTUAL_GAMEPAD=1`, `SDL_GAMECONTROLLER_IGNORE_DEVICES` (plus optional `_EXCEPT`), and `SteamVirtualGamepadInfo=/.../virtualgamepadinfo.txt` (mapping `[slot N]` to the physical `name`, `VID`, `PID`, `handle`, and `type`).
   - Children of Morta ships `Assembly-CSharp-firstpass.dll` (`Steamworks.NET` 13.0.0 / SDK 1.46) containing `Steamworks.SteamInput` (`Init`, `Shutdown`, `RunFrame`, `TriggerVibration`, `GetInputTypeForHandle`, `GetControllerForGamepadIndex`) and `Steamworks.InputHandle_t`, initialized by `Assembly-CSharp.dll::SteamManager` (`public static bool Initialized { get; }`). Valve's Gamepad Emulation best practices permit calling these `ISteamInput` helpers without an action manifest.
   - **Known Valve macOS client regression (Dec 2026):** Although `/Applications/Steam.app/Contents/MacOS/steam_osx` holds `com.apple.developer.hid.virtual.device = true`, the self-updated `~/Library/Application Support/Steam/Steam.AppBundle/Steam/Contents/MacOS/steam_osx` (which actually runs Steam and loads `libsteaminput.dylib`) can be signed with **zero entitlements** (`csops(pid, CS_OPS_ENTITLEMENTS_BLOB)` empty). `SteamInput_Create()` (`IOHIDUserDeviceCreateWithProperties`) then fails silently while `SteamInput_Available()` still returns `true`, so Steam writes `virtualgamepadinfo.txt` and injects `SDL_GAMECONTROLLER_IGNORE_DEVICES` with **0 virtual gamepads** ever created.
   - SDL3 `SDL_SetHint(...)` uses `SDL_HINT_NORMAL`, which yields to Steam/user environment variables (environment variables have override priority in SDL3). Overriding an ignored env var requires `SDL_SetHintWithPriority(..., "", SDL_HINT_OVERRIDE)`.

---

## 3. Architecture of `src/Rewired_OSX.cs`

- **Initialization (`Sdl3PlatformInputManager.Initialize`):**
  - Sets SDL3 hints **before** calling `SDL_InitSubSystem(SDL_INIT_GAMEPAD)` (never initializes `SDL_INIT_VIDEO`):
    - `SDL_JOYSTICK_ALLOW_BACKGROUND_EVENTS = "1"` (**mandatory** when `SDL_INIT_VIDEO` is not initialized)
    - `SDL_MAC_BACKGROUND_APP = "1"` (avoid fighting Unity over foreground activation)
    - `SDL_JOYSTICK_ENHANCED_REPORTS = "1"` (enables Bluetooth PS4/PS5 rumble)
    - `SDL_JOYSTICK_MFI = "1"` (enables macOS `GCController` / MFi controllers)
    - `SDL_JOYSTICK_HIDAPI = "1"` plus `HIDAPI_PS3`, `HIDAPI_PS4`, `HIDAPI_PS5`, `HIDAPI_XBOX`, `HIDAPI_XBOX_ONE`, `HIDAPI_XBOX_360 = "1"`
    - `SDL_JOYSTICK_IOKIT = "1"` (raw HID fallback)
    - Safety net: if `SteamVirtualGamepadInfo` is set and `SDL_GAMECONTROLLER_ALLOW_STEAM_VIRTUAL_GAMEPAD` is unset, sets `SDL_GAMECONTROLLER_ALLOW_STEAM_VIRTUAL_GAMEPAD = "1"`. Does **not** force `SDL_JOYSTICK_HIDAPI_STEAM = "1"` so physical Steam Controllers do not conflict with Steam Input.
  - Loads `Resources/gamecontrollerdb.txt` via `Path.GetFullPath(Path.Combine(Application.dataPath, "../gamecontrollerdb.txt"))` (with fallback relative to `AppDomain.CurrentDomain.BaseDirectory` for standalone tests).
  - Calls `ScanAndUpdateDevices()` immediately so already-connected controllers are registered at startup.
- **Steam Input helpers (zero new compile-time assembly references):**
  - `DeviceIgnoreFilter` parses `SDL_GAMECONTROLLER_IGNORE_DEVICES` and `SDL_GAMECONTROLLER_IGNORE_DEVICES_EXCEPT` (supporting `*`, `0xVVVV/0xPPPP`, `0xVVVV`, and `@filepath`), blocking ignored physical devices from leaking through the raw `SDL_OpenJoystick` fallback and causing double inputs.
  - `SteamInputBridge` lazily binds via reflection over `AppDomain.CurrentDomain.GetAssemblies()` to `SteamManager.Initialized`, `Steamworks.SteamInput`, and `Steamworks.InputHandle_t` (`Init`, `Shutdown`, `RunFrame`, `TriggerVibration`, `GetInputTypeForHandle`, `GetControllerForGamepadIndex`), throttled with a 30-call cooldown while Steam is initializing and wrapped in `try/catch` so standalone/non-Steam runs never throw.
  - `IsSteamVirtualGamepadContext(vid, pid, steamHandle)` detects `steamHandle != 0`, Valve virtual gamepad `28de:11ff`, or macOS virtual Xbox 360 `045e:028e` when `SteamVirtualGamepadInfo` or `SDL_GAMECONTROLLER_ALLOW_STEAM_VIRTUAL_GAMEPAD=1` is active.
  - `ScanAndUpdateDevices()` dynamically re-checks `SDL_GetGamepadSteamHandle` (with `GetControllerForGamepadIndex` fallback) and `SteamInputBridge.TryGetInputType()` for Steam Virtual Gamepads; if the resolved canonical name or vibration capability changes, it disconnects and immediately re-opens the device in the same pass so `RewiredAPI` refreshes button glyphs.
  - **Broken-Steam-virtual-gamepad fallback:** In `ScanAndUpdateDevices()`, if `deviceCount == 0` for `SteamVirtualFallbackGraceSeconds` (`3.0s`) while `SteamVirtualGamepadInfo` contains `[slot ` or `SDL_GAMECONTROLLER_IGNORE_DEVICES` / `SDL_HIDAPI_IGNORE_DEVICES` lists any non-Valve device (ignoring Valve's always-present `0x2808/0x1015` and `0x28de/0x11e0`), logs a warning, calls `SDL_SetHintWithPriority(..., "", SDL_HINT_OVERRIDE)` on both ignore hints, quits and re-initializes `SDL_INIT_GAMEPAD`, reloads `gamecontrollerdb.txt`, clears `_ignoredIds`, and scans immediately. `GetHintString()` checks `ptr != IntPtr.Zero` so an overridden `""` hint is never masked by the stale env var. `_steamVirtualMissingSinceUtc` resets once when `SteamInputNative` first initializes or first sees `connectedCount > 0` so native Steam Input gets the full grace window before fallback can fire. When a native `ISteamInput` or virtual gamepad *is* present, the fallback never fires (zero double inputs).
- **Native `ISteamInput` (`SteamInput006`) IPC Backend (`SteamInputNative`):**
  - Even though Children of Morta ships SDK 1.46 (`SteamInput001`), live `steamclient.dylib` exports `SteamInput001`–`SteamInput007`. `SteamInputNative` resolves `SteamClient`, `SteamAPI_GetHSteamUser`, `SteamAPI_GetHSteamPipe`, and `SteamAPI_ISteamClient_GetISteamGenericInterface` from the **already-loaded** `libsteam_api.dylib` (`RTLD_DEFAULT` or `dlopen(..., RTLD_LAZY | RTLD_NOLOAD)` — never loads a duplicate copy) and requests `"SteamInput006"` directly.
  - Binds exact `x86_64` SysV C++ vtable slots: `0` `Init(bool)`, `1` `Shutdown()`, `2` `SetInputActionManifestFilePath(const char*)`, `3` `RunFrame(bool)`, `6` `GetConnectedControllers(ulong[])`, `9` `GetActionSetHandle`, `10` `ActivateActionSet`, `16` `GetDigitalActionHandle`, `17` `GetDigitalActionData` (returns `ushort`: low byte `bState`, high byte `bActive`), `20` `GetAnalogActionHandle`, `21` `GetAnalogActionData` (`SteamAnalogActionData` with `Pack = 4`), `30` `TriggerVibration`, `37` `GetInputTypeForHandle`, `38` `GetControllerForGamepadIndex`, `39` `GetGamepadIndexForController`.
  - Calls `SetInputActionManifestFilePath` pointing at `Contents/Resources/steam_input/steam_input_manifest.vdf` (all 14 controller types, 1 `"Gamepad"` action set, 4 analog actions + 14 digital actions). Every per-controller config VDF includes its own `"actions"` (`"legacy_set" "0"`) and `"localization"` blocks; `button_menu` maps to `Back`, `button_escape` maps to `Start`, and PS4/PS5 add Group `7` touchpad click → `Back`.
  - Lazily caches all 19 handles (`GamepadSetHandle` + 4 analog + 14 digital) inside `EnsureActionHandles()` since Steam parses the manifest asynchronously.
  - **CRITICAL Y-axis negation:** In `Sdl3Joystick.Update()` for `IsSteamNative` mode, `LeftStick.y` and `RightStick.y` are **negated** (`-ls.y`, `-rs.y`) because Steam Input `joystick_move` uses `+Y` up whereas `StandardizedGamepad.sdl2_OSX` has `invert = 1` (expecting SDL's `-Y` up).
  - **Lifecycle & dedup:** Disconnects native `SteamInput` joysticks only when their handle disappears from `GetConnectedControllers()` (not on temporary `bActive == false` during focus loss/overlay). When activating a native `SteamInput` joystick, closes any overlapping SDL3 Steam virtual gamepad (`IsSteamVirtual` or matching `SteamHandle`), and skips opening new SDL3 virtual gamepads while native `SteamInput` is active. Refreshes `TriggerVibration` every ~150 ms while motors are non-zero.
  - `SteamInputBridge` prefers `SteamInputNative` when initialized and falls back to `Steamworks.NET` reflection otherwise.
  - `OnDestroy()` disposes all joysticks (zeroing rumble) before calling `SteamInputNative.Shutdown()` and `SteamInputBridge.Shutdown()`.
- **P/Invoke marshalling invariants:**
  - All P/Invokes use `CallingConvention = CallingConvention.Cdecl` and `Lib = "@executable_path/../Frameworks/libSDL3.dylib"`.
  - Every C99 `bool` return/parameter **must** carry `[return: MarshalAs(UnmanagedType.I1)]` / `[MarshalAs(UnmanagedType.I1)]` (1 byte, not Win32 4-byte `BOOL`).
  - Every `const char *` return (`SDL_GetGamepadName`, `SDL_GetJoystickName`, `SDL_GetError`) returns `IntPtr` and is decoded via `Sdl3.ReadUtf8()` (never `return string`, which makes Mono attempt to `free()` SDL-owned strings).
  - `SdlGuid` uses 16 explicit `byte` fields (`b0..b15`) so `x86_64` SysV ABI returns the 16-byte struct cleanly by value in `RAX:RDX`.
  - Always `SDL_free()` the pointer returned by `SDL_GetJoysticks()`.
- **Canonical naming (`ResolveCanonicalName`):**
  - Checks `gtype`, `steamInputType` (`ESteamInputType`), `rtype`, and `(vid, pid)` in priority order (5-arg overload delegates to 6-arg with `steamInputType = -1`):
    - PS4 (`SDL_GAMEPAD_TYPE_PS4`, `ESteamInputType = 5`, or `054c:{05c4,09cc,0ba0}`) and PS5 (`SDL_GAMEPAD_TYPE_PS5`, `ESteamInputType = 13`, or `054c:{0ce6,0df2}`) → `"Sony DualShock 4"`
    - PS3 (`SDL_GAMEPAD_TYPE_PS3`, `ESteamInputType = 12`, or `054c:0268`) → `"Sony DualShock 3"`
    - Xbox One / Series X|S / Steam Controller / Steam Deck / Steam Controller 2026 (`SDL_GAMEPAD_TYPE_XBOXONE`, `SDL_GAMEPAD_TYPE_STEAM`, `ESteamInputType = {1,3,14,16}`, `045e:{02d1,02dd,02e0,02e3,02ea,02fd,0b00,0b05,0b12,0b13,0b20,0b22}`, or `28de:{1102,1142,1205,11ff}`) → `"Xbox One Controller"`
    - Xbox 360 (`SDL_GAMEPAD_TYPE_XBOX360`, `ESteamInputType = 2`, or `045e:{028e,028f,02a1,0719}`) → `"Xbox 360 Controller"`
    - All other pads (MFi, generic, Switch, unknown) → cleaned SDL device name (or `"Generic Gamepad"` if empty) → falls back to `ControllerEnum.XboxController`.
- **Generic / raw HID fallback:**
  - Devices where `SDL_IsGamepad(id)` is `false` are opened with `SDL_OpenJoystick(id)`.
  - If `DeviceIgnoreFilter.IsIgnored(vid, pid)` is `true`, the joystick is closed and added to `_ignoredIds` so Steam Input-suppressed physical controllers never cause double inputs.
  - Non-gamepad HID devices with `< 2` axes or `< 4` buttons are closed and added to `_ignoredIds` so they are not re-probed every frame (pruned when disconnected).
  - Valid raw joysticks still set `hw_isSDL2Gamepad = true` so Rewired maps them through `StandardizedGamepad`, translating axes `0..3` (and `4..5` or buttons `6/7` for triggers), buttons `0..12`, and hat `0` (`UP/RIGHT/DOWN/LEFT`) into the 6-axis/15-button layout.
- **PlayStation touchpad:**
  - `buttonValues[6]` ORs `SDL_GAMEPAD_BUTTON_BACK (4)` and `SDL_GAMEPAD_BUTTON_TOUCHPAD (20)`.
- **Dual-motor rumble:**
  - Clamps motor levels `[0, 1]` to `ushort` `0..65535`.
  - When `_steamHandle != 0`, attempts `SteamInputBridge.TryTriggerVibration(_steamHandle, low, high)` first (since macOS `libsteaminput.dylib` drops HID SetReport).
  - Otherwise calls `SDL_RumbleGamepad` (or `SDL_RumbleJoystick`) with `duration_ms = 60000` (or `0` when both motors are `0`).
  - `TryOpenDevice()` enables `hw_supportsVibration = true` when `steamHandle != 0` or `isSteamVirtual == true`.
- **Multiple identical controllers:**
  - `BuildUniqueInstanceGuid()` mixes a duplicate counter into bytes `12..15` if two connected pads report the same SDL GUID.

---

## 4. Recipes for Common Updates

- **Update controller mappings only:** Replace `Contents/Resources/gamecontrollerdb.txt` from `mdqinc/SDL_GameControllerDB` and run `xattr -c`.
- **Update SDL3:** Download the latest official universal `SDL3-*.dmg` from `libsdl-org/SDL` releases, mount read-only (`hdiutil attach -nobrowse -readonly`), copy `SDL3.xcframework/macos-arm64_x86_64/SDL3.framework/Versions/A/SDL3` to `Contents/Frameworks/libSDL3.dylib`, detach, run `chmod 755` and `xattr -c`. Do not run `install_name_tool`.
- **Add a new PlayStation / Xbox / third-party controller:**
  - If SDL3 classifies its `SDL_GamepadType` automatically (or via `gamecontrollerdb.txt`), it already works with the right glyphs.
  - If SDL3 reports `UNKNOWN` or `STANDARD` for a licensed PS4/PS5/PS3/Xbox pad, add its `(vid, pid)` to `ResolveCanonicalName()` in `src/Rewired_OSX.cs` (and add its mapping to `gamecontrollerdb.txt` if missing), then rebuild `Contents/Resources/Data/Managed/Rewired_OSX.dll`.
- **Optional Nintendo Switch glyph support:**
  - Returning `"Joy-Con™ (Dual)"` triggers `ControllerEnum.SwitchController` glyphs in `RewiredAPI.GetGamepadControllerType()`.
  - Caveat: SDL3 maps gamepad buttons **positionally** (`SOUTH` = Switch `B`, `EAST` = Switch `A`), so verify whether the game's Switch prompts expect positional or label-matched buttons before enabling Switch glyphs.

---

## 5. Build Command

Compile `src/Rewired_OSX.cs` with Mono `mcs` against the game's exact `Managed/` assemblies:

```bash
COM_MANAGED="$HOME/Library/Application Support/Steam/steamapps/common/ChildrenOfMorta/ChildrenOfMorta.app/Contents/Resources/Data/Managed"

mcs -target:library -optimize+ -nostdlib -noconfig \
  -r:"$COM_MANAGED/mscorlib.dll" \
  -r:"$COM_MANAGED/System.dll" \
  -r:"$COM_MANAGED/System.Core.dll" \
  -r:"$COM_MANAGED/Rewired_Core.dll" \
  -r:"$COM_MANAGED/UnityEngine.dll" \
  -r:"$COM_MANAGED/UnityEngine.CoreModule.dll" \
  -out:Contents/Resources/Data/Managed/Rewired_OSX.dll \
  src/Rewired_OSX.cs

chmod 755 Contents/Resources/Data/Managed/Rewired_OSX.dll
xattr -c Contents/Resources/Data/Managed/Rewired_OSX.dll
```

*(Expect one harmless `CS0414` warning for unused `_configVars` field. The output filename **must** be `Rewired_OSX.dll` so `[assembly: InternalsVisibleTo("Rewired_OSX")]` in `Rewired_Core.dll` grants access to internal types.)*

---

## 6. Mandatory Verification Checklist

After any rebuild or update:

1. **Binaries, metadata & assemblies:**
   - `file Contents/Frameworks/libSDL3.dylib` → shows both `x86_64` and `arm64`.
   - `otool -L Contents/Frameworks/libSDL3.dylib` → only `/System/Library/...` and `/usr/lib/...` (no `/opt/homebrew` or `/Users/...`).
   - `codesign -dvvv Contents/Frameworks/libSDL3.dylib` → valid signature.
   - `xattr -l Contents/Frameworks/libSDL3.dylib Contents/Resources/gamecontrollerdb.txt Contents/Resources/Data/Managed/Rewired_OSX.dll` → no `com.apple.quarantine`.
   - `monodis --assemblyref Contents/Resources/Data/Managed/Rewired_OSX.dll` → references only `Rewired_Core 1.0`, `mscorlib 4.0`, `System.Core 4.0`, `System 4.0`, `UnityEngine.CoreModule` (no `Assembly-CSharp` or `Assembly-CSharp-firstpass` compile-time refs).
   - `monodis --typedef Resources/Data/Managed/Rewired_OSX.dll` → contains `Rewired.Utils.Platforms.OSX.Main`, `Rewired.InputManagers.Initializer`, `Sdl3PlatformInputManager`, `Sdl3Joystick`, `DeviceIgnoreFilter`, `SteamAnalogActionData`, `SteamInputNative`, and `SteamInputBridge`.
2. **`x86_64` Rosetta 2 C test against `libSDL3.dylib`:**
   - Compile a small C harness with `clang -arch x86_64` using `dlopen("Contents/Frameworks/libSDL3.dylib")`.
   - Assert `SDL_InitSubSystem(SDL_INIT_GAMEPAD)` succeeds without `SDL_INIT_VIDEO`, `SDL_AddGamepadMappingsFromFile("Contents/Resources/gamecontrollerdb.txt") > 0`, and `SDL_AttachVirtualJoystick` round-trips axes, buttons, and rumble for Xbox One (`045e:02ea`), Xbox Series X (`045e:0b13`), PS4 v1/v2 (`054c:05c4`, `054c:09cc`), PS5 DualSense/Edge (`054c:0ce6`, `054c:0df2`), PS3 (`054c:0268`), and Generic Standard (`0000:0000`).
3. **`x86_64` Rosetta 2 embedded-Mono runtime test:**
   - Mirror `Contents/MacOS/test_host` with symlinks to `Frameworks` and `Resources` so `@executable_path/../Frameworks/libSDL3.dylib` is resolved identically to the real game via `Frameworks/MonoBleedingEdge/MonoEmbedRuntime/osx/libmonobdwgc-2.0.dylib`.
   - Verify `Rewired.Utils.Platforms.OSX.Main.GetPlatformInitializer()`, `Sdl3PlatformInputManager.Initialize()`, connect/disconnect events, canonical names, non-empty unique `Guid`s, 6-axis/15-button `FillData` (un-inverted Y, touchpad-to-Back, raw hat fallback), 2-motor rumble/stop, and `OnDestroy()`.
   - Verify Steam Input logic:
     - `DeviceIgnoreFilter` (`SDL_GAMECONTROLLER_IGNORE_DEVICES` / `_EXCEPT`, wildcards, `@filepath`, and blocking ignored raw joysticks from opening).
     - Hint precedence (`SteamVirtualGamepadInfo` set + `SDL_GAMECONTROLLER_ALLOW_STEAM_VIRTUAL_GAMEPAD` unset → `"1"`; env var `"0"` → preserved as `"0"`).
     - `ResolveCanonicalName` across `gtype`, `rtype`, `vid/pid`, and `steamInputType` (`1, 2, 3, 5, 12, 13, 14`).
     - `SteamInputBridge` reflection against both a mock `SteamManager` / `Steamworks.SteamInput` assembly (`Initialized == false` cooldown + `Initialized == true` full lifecycle) and the real shipped `Assembly-CSharp-firstpass.dll` metadata.
     - Broken-Steam-virtual-gamepad fallback: confirms 0 devices with Steam `IGNORE_DEVICES` + no virtual pads recovers both controllers automatically after the grace window, while a present virtual gamepad leaves `IGNORE_DEVICES` intact (no double inputs).
4. **In-game physical controller check:**
   - Verify controller input, button glyphs, and vibration both with **Steam Input enabled** and with **Steam Input disabled** (**Children of Morta → Properties → Controller → Disable Steam Input**).
5. **Cleanup:** Remove all temporary files from `/tmp/`.
