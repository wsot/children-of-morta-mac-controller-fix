using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Rewired;
using Rewired.Data;
using Rewired.Interfaces;
using Rewired.Platforms;
using Rewired.Utils;
using UnityEngine;

[assembly: AssemblyTitle("Rewired OSX (SDL3)")]
[assembly: AssemblyDescription("SDL3-backed Rewired platform input plugin for macOS")]
[assembly: AssemblyProduct("Rewired")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace Rewired.Utils.Platforms.OSX
{
    public static class Main
    {
        public static object GetPlatformInitializer()
        {
            return Rewired.InputManagers.Initializer.GetPlatformInitializer();
        }
    }
}

namespace Rewired.InputManagers
{
    internal class Initializer : PlatformInitializer
    {
        private static PlatformInitializer _instance;

        public static PlatformInitializer GetPlatformInitializer()
        {
            if (_instance == null)
            {
                _instance = new Initializer();
            }
            return _instance;
        }

        public override object Initialize(ConfigVars configVars)
        {
            if (UnityTools.platform != Platform.OSX)
            {
                return null;
            }
            return new Sdl3PlatformInputManager(
                configVars,
                ReInput.GetHardwareJoystickMap_InputManager,
                ReInput.GetNewJoystickId
            );
        }

        public override IElementIdentifierTool CreateTool(string inputSourceString)
        {
            return new NoOpElementIdentifierTool();
        }
    }

    internal sealed class NoOpElementIdentifierTool : IElementIdentifierTool
    {
        public void Initialize(Rewired.Internal.GUIText guiText) { }
        public void Start() { }
        public void Update() { }
        public void OnDestroy() { }
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct SdlGuid
    {
        public byte b0, b1, b2, b3, b4, b5, b6, b7;
        public byte b8, b9, b10, b11, b12, b13, b14, b15;

        public Guid ToSystemGuid()
        {
            byte[] bytes = new byte[16]
            {
                b0, b1, b2, b3, b4, b5, b6, b7,
                b8, b9, b10, b11, b12, b13, b14, b15
            };
            return new Guid(bytes);
        }
    }

    internal static class Sdl3
    {
        internal const string Lib = "@executable_path/../Frameworks/libSDL3.dylib";

        internal const uint SDL_INIT_JOYSTICK = 0x00000200u;
        internal const uint SDL_INIT_GAMEPAD = 0x00002000u;

        internal const string SDL_PROP_JOYSTICK_CAP_RUMBLE_BOOLEAN = "SDL.joystick.cap.rumble";

        internal const int SDL_HINT_DEFAULT = 0;
        internal const int SDL_HINT_NORMAL = 1;
        internal const int SDL_HINT_OVERRIDE = 2;

        internal const int SDL_GAMEPAD_TYPE_UNKNOWN = 0;
        internal const int SDL_GAMEPAD_TYPE_STANDARD = 1;
        internal const int SDL_GAMEPAD_TYPE_XBOX360 = 2;
        internal const int SDL_GAMEPAD_TYPE_XBOXONE = 3;
        internal const int SDL_GAMEPAD_TYPE_PS3 = 4;
        internal const int SDL_GAMEPAD_TYPE_PS4 = 5;
        internal const int SDL_GAMEPAD_TYPE_PS5 = 6;
        internal const int SDL_GAMEPAD_TYPE_NINTENDO_SWITCH_PRO = 7;
        internal const int SDL_GAMEPAD_TYPE_NINTENDO_SWITCH_JOYCON_LEFT = 8;
        internal const int SDL_GAMEPAD_TYPE_NINTENDO_SWITCH_JOYCON_RIGHT = 9;
        internal const int SDL_GAMEPAD_TYPE_NINTENDO_SWITCH_JOYCON_PAIR = 10;
        internal const int SDL_GAMEPAD_TYPE_GAMECUBE = 11;
        internal const int SDL_GAMEPAD_TYPE_STEAM = 12;

        internal const int SDL_GAMEPAD_AXIS_LEFTX = 0;
        internal const int SDL_GAMEPAD_AXIS_LEFTY = 1;
        internal const int SDL_GAMEPAD_AXIS_RIGHTX = 2;
        internal const int SDL_GAMEPAD_AXIS_RIGHTY = 3;
        internal const int SDL_GAMEPAD_AXIS_LEFT_TRIGGER = 4;
        internal const int SDL_GAMEPAD_AXIS_RIGHT_TRIGGER = 5;

        internal const int SDL_GAMEPAD_BUTTON_SOUTH = 0;
        internal const int SDL_GAMEPAD_BUTTON_EAST = 1;
        internal const int SDL_GAMEPAD_BUTTON_WEST = 2;
        internal const int SDL_GAMEPAD_BUTTON_NORTH = 3;
        internal const int SDL_GAMEPAD_BUTTON_BACK = 4;
        internal const int SDL_GAMEPAD_BUTTON_GUIDE = 5;
        internal const int SDL_GAMEPAD_BUTTON_START = 6;
        internal const int SDL_GAMEPAD_BUTTON_LEFT_STICK = 7;
        internal const int SDL_GAMEPAD_BUTTON_RIGHT_STICK = 8;
        internal const int SDL_GAMEPAD_BUTTON_LEFT_SHOULDER = 9;
        internal const int SDL_GAMEPAD_BUTTON_RIGHT_SHOULDER = 10;
        internal const int SDL_GAMEPAD_BUTTON_DPAD_UP = 11;
        internal const int SDL_GAMEPAD_BUTTON_DPAD_DOWN = 12;
        internal const int SDL_GAMEPAD_BUTTON_DPAD_LEFT = 13;
        internal const int SDL_GAMEPAD_BUTTON_DPAD_RIGHT = 14;
        internal const int SDL_GAMEPAD_BUTTON_TOUCHPAD = 20;

        internal const byte SDL_HAT_UP = 0x01;
        internal const byte SDL_HAT_RIGHT = 0x02;
        internal const byte SDL_HAT_DOWN = 0x04;
        internal const byte SDL_HAT_LEFT = 0x08;

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool SDL_SetHint(string name, string value);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool SDL_SetHintWithPriority(string name, string value, int priority);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        internal static extern IntPtr SDL_GetHint(string name);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool SDL_InitSubSystem(uint flags);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        internal static extern void SDL_QuitSubSystem(uint flags);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        internal static extern IntPtr SDL_GetError();

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        internal static extern void SDL_free(IntPtr mem);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int SDL_AddGamepadMappingsFromFile(string file);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        internal static extern void SDL_UpdateGamepads();

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        internal static extern void SDL_UpdateJoysticks();

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        internal static extern IntPtr SDL_GetJoysticks(out int count);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool SDL_IsGamepad(uint instanceId);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        internal static extern IntPtr SDL_OpenGamepad(uint instanceId);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        internal static extern void SDL_CloseGamepad(IntPtr gamepad);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool SDL_GamepadConnected(IntPtr gamepad);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        internal static extern IntPtr SDL_GetGamepadName(IntPtr gamepad);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int SDL_GetGamepadType(IntPtr gamepad);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int SDL_GetRealGamepadType(IntPtr gamepad);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        internal static extern ushort SDL_GetGamepadVendor(IntPtr gamepad);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        internal static extern ushort SDL_GetGamepadProduct(IntPtr gamepad);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        internal static extern short SDL_GetGamepadAxis(IntPtr gamepad, int axis);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool SDL_GetGamepadButton(IntPtr gamepad, int button);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool SDL_RumbleGamepad(IntPtr gamepad, ushort lowFreq, ushort highFreq, uint durationMs);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        internal static extern uint SDL_GetGamepadProperties(IntPtr gamepad);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        internal static extern ulong SDL_GetGamepadSteamHandle(IntPtr gamepad);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int SDL_GetGamepadPlayerIndex(IntPtr gamepad);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        internal static extern IntPtr SDL_OpenJoystick(uint instanceId);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        internal static extern void SDL_CloseJoystick(IntPtr joystick);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool SDL_JoystickConnected(IntPtr joystick);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        internal static extern IntPtr SDL_GetJoystickName(IntPtr joystick);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        internal static extern ushort SDL_GetJoystickVendor(IntPtr joystick);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        internal static extern ushort SDL_GetJoystickProduct(IntPtr joystick);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        internal static extern short SDL_GetJoystickAxis(IntPtr joystick, int axis);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool SDL_GetJoystickButton(IntPtr joystick, int button);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        internal static extern byte SDL_GetJoystickHat(IntPtr joystick, int hat);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int SDL_GetNumJoystickAxes(IntPtr joystick);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int SDL_GetNumJoystickButtons(IntPtr joystick);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        internal static extern int SDL_GetNumJoystickHats(IntPtr joystick);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool SDL_RumbleJoystick(IntPtr joystick, ushort lowFreq, ushort highFreq, uint durationMs);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        internal static extern uint SDL_GetJoystickProperties(IntPtr joystick);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        internal static extern SdlGuid SDL_GetJoystickGUIDForID(uint instanceId);

        [DllImport(Lib, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        internal static extern bool SDL_GetBooleanProperty(uint props, string name, [MarshalAs(UnmanagedType.I1)] bool defaultValue);

        internal static string ReadUtf8(IntPtr ptr)
        {
            if (ptr == IntPtr.Zero) return string.Empty;
            int len = 0;
            while (Marshal.ReadByte(ptr, len) != 0)
            {
                len++;
            }
            if (len == 0) return string.Empty;
            byte[] buf = new byte[len];
            Marshal.Copy(ptr, buf, 0, len);
            return Encoding.UTF8.GetString(buf);
        }

        internal static string GetErrorString()
        {
            return ReadUtf8(SDL_GetError());
        }

        internal static string GetHintString(string name)
        {
            IntPtr ptr = SDL_GetHint(name);
            if (ptr != IntPtr.Zero) return ReadUtf8(ptr);
            return Environment.GetEnvironmentVariable(name) ?? string.Empty;
        }
    }

    internal static class DeviceIgnoreFilter
    {
        internal static bool IsIgnored(ushort vid, ushort pid)
        {
            string ignoreSpec = Sdl3.GetHintString("SDL_GAMECONTROLLER_IGNORE_DEVICES");
            if (string.IsNullOrEmpty(ignoreSpec)) return false;
            string exceptSpec = Sdl3.GetHintString("SDL_GAMECONTROLLER_IGNORE_DEVICES_EXCEPT");
            return IsIgnored(vid, pid, ignoreSpec, exceptSpec);
        }

        internal static bool IsIgnored(ushort vid, ushort pid, string ignoreSpec, string exceptSpec)
        {
            if (string.IsNullOrEmpty(ignoreSpec)) return false;
            if (!MatchesList(vid, pid, ignoreSpec)) return false;
            if (!string.IsNullOrEmpty(exceptSpec) && MatchesList(vid, pid, exceptSpec)) return false;
            return true;
        }

        private static bool MatchesList(ushort vid, ushort pid, string spec)
        {
            if (string.IsNullOrEmpty(spec)) return false;

            string resolved = spec.Trim();
            if (resolved.Length == 0) return false;

            if (resolved[0] == '@')
            {
                string path = resolved.Substring(1).Trim();
                if (path.Length == 0) return false;
                try
                {
                    if (!File.Exists(path)) return false;
                    resolved = File.ReadAllText(path);
                }
                catch
                {
                    return false;
                }
            }

            string[] tokens = resolved.Split(new char[] { ',', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < tokens.Length; i++)
            {
                string token = tokens[i].Trim();
                if (token.Length == 0) continue;

                if (token == "*") return true;
                if (vid == 0 && pid == 0) continue;

                int slash = token.IndexOf('/');
                if (slash >= 0)
                {
                    string vidStr = token.Substring(0, slash).Trim();
                    string pidStr = token.Substring(slash + 1).Trim();
                    ushort entryVid;
                    ushort entryPid;
                    if (!TryParseHexUShort(vidStr, out entryVid) || !TryParseHexUShort(pidStr, out entryPid))
                    {
                        continue;
                    }
                    if (entryVid == 0 && entryPid == 0) continue;
                    if ((entryVid == 0 || entryVid == vid) && (entryPid == 0 || entryPid == pid))
                    {
                        return true;
                    }
                }
                else
                {
                    ushort entryVid;
                    if (TryParseHexUShort(token, out entryVid) && entryVid != 0 && entryVid == vid)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool TryParseHexUShort(string text, out ushort value)
        {
            value = 0;
            if (string.IsNullOrEmpty(text)) return false;
            string s = text.Trim();
            if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            {
                s = s.Substring(2);
            }
            if (s.Length == 0) return false;
            return ushort.TryParse(s, System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out value);
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    internal struct SteamAnalogActionData
    {
        public int eMode;
        public float x;
        public float y;
        public byte bActive;
    }

    internal static class SteamInputNative
    {
        private const string SystemLib = "/usr/lib/libSystem.B.dylib";
        private static readonly IntPtr RTLD_DEFAULT = new IntPtr(-2);
        private const int RTLD_LAZY = 0x1;
        private const int RTLD_NOLOAD = 0x10;

        private const int InitRetryCooldown = 30;
        internal const int MaxControllers = 16;

        [DllImport(SystemLib, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr dlopen(string path, int mode);

        [DllImport(SystemLib, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr dlsym(IntPtr handle, string symbol);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr FnSteamClient();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int FnGetHSteamUser();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int FnGetHSteamPipe();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr FnGetGenericInterface(IntPtr steamClient, int hSteamUser, int hSteamPipe, IntPtr pchVersion);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        private delegate bool FnSiInit(IntPtr self, [MarshalAs(UnmanagedType.I1)] bool bExplicitlyCallRunFrame);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        private delegate bool FnSiShutdown(IntPtr self);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        private delegate bool FnSiSetManifest(IntPtr self, IntPtr utf8Path);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void FnSiRunFrame(IntPtr self, [MarshalAs(UnmanagedType.I1)] bool bReserved);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int FnSiGetConnectedControllers(IntPtr self, [In, Out] ulong[] handlesOut);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate ulong FnSiGetActionSetHandle(IntPtr self, IntPtr utf8Name);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void FnSiActivateActionSet(IntPtr self, ulong inputHandle, ulong actionSetHandle);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate ulong FnSiGetDigitalActionHandle(IntPtr self, IntPtr utf8Name);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate ushort FnSiGetDigitalActionData(IntPtr self, ulong inputHandle, ulong digitalActionHandle);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate ulong FnSiGetAnalogActionHandle(IntPtr self, IntPtr utf8Name);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate SteamAnalogActionData FnSiGetAnalogActionData(IntPtr self, ulong inputHandle, ulong analogActionHandle);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void FnSiTriggerVibration(IntPtr self, ulong inputHandle, ushort leftSpeed, ushort rightSpeed);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int FnSiGetInputTypeForHandle(IntPtr self, ulong inputHandle);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate ulong FnSiGetControllerForGamepadIndex(IntPtr self, int nIndex);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int FnSiGetGamepadIndexForController(IntPtr self, ulong inputHandle);

        private static bool _steamManagerSearched;
        private static PropertyInfo _steamManagerInitializedProp;
        private static bool _initialized;
        private static bool _permanentlyUnavailable;
        private static int _initCooldownFrames;
        private static string _manifestPathUsed;
        private static bool _manifestLoaded;

        private static IntPtr _siPtr;
        private static FnSiInit _fnInit;
        private static FnSiShutdown _fnShutdown;
        private static FnSiSetManifest _fnSetManifest;
        private static FnSiRunFrame _fnRunFrame;
        private static FnSiGetConnectedControllers _fnGetConnected;
        private static FnSiGetActionSetHandle _fnGetActionSetHandle;
        private static FnSiActivateActionSet _fnActivateActionSet;
        private static FnSiGetDigitalActionHandle _fnGetDigitalActionHandle;
        private static FnSiGetDigitalActionData _fnGetDigitalActionData;
        private static FnSiGetAnalogActionHandle _fnGetAnalogActionHandle;
        private static FnSiGetAnalogActionData _fnGetAnalogActionData;
        private static FnSiTriggerVibration _fnTriggerVibration;
        private static FnSiGetInputTypeForHandle _fnGetInputType;
        private static FnSiGetControllerForGamepadIndex _fnGetControllerForGamepadIndex;
        private static FnSiGetGamepadIndexForController _fnGetGamepadIndexForController;

        internal static ulong GamepadSetHandle;
        internal static ulong LeftStickHandle;
        internal static ulong RightStickHandle;
        internal static ulong LeftTriggerHandle;
        internal static ulong RightTriggerHandle;

        internal static ulong SouthHandle;
        internal static ulong EastHandle;
        internal static ulong WestHandle;
        internal static ulong NorthHandle;
        internal static ulong LeftBumperHandle;
        internal static ulong RightBumperHandle;
        internal static ulong BackHandle;
        internal static ulong StartHandle;
        internal static ulong LeftStickClickHandle;
        internal static ulong RightStickClickHandle;
        internal static ulong DPadUpHandle;
        internal static ulong DPadRightHandle;
        internal static ulong DPadDownHandle;
        internal static ulong DPadLeftHandle;

        internal static bool IsInitialized { get { return _initialized; } }
        internal static bool ManifestLoaded { get { return _manifestLoaded; } }
        internal static bool HasActionHandles
        {
            get
            {
                return GamepadSetHandle != 0 &&
                       LeftStickHandle != 0 && RightStickHandle != 0 &&
                       LeftTriggerHandle != 0 && RightTriggerHandle != 0 &&
                       SouthHandle != 0 && StartHandle != 0;
            }
        }

        internal static void ResetForTesting()
        {
            _steamManagerSearched = false;
            _steamManagerInitializedProp = null;
            _initialized = false;
            _permanentlyUnavailable = false;
            _initCooldownFrames = 0;
            _manifestPathUsed = null;
            _manifestLoaded = false;
            ClearDelegatesAndHandles();
        }

        private static void ClearDelegatesAndHandles()
        {
            _siPtr = IntPtr.Zero;
            _fnInit = null;
            _fnShutdown = null;
            _fnSetManifest = null;
            _fnRunFrame = null;
            _fnGetConnected = null;
            _fnGetActionSetHandle = null;
            _fnActivateActionSet = null;
            _fnGetDigitalActionHandle = null;
            _fnGetDigitalActionData = null;
            _fnGetAnalogActionHandle = null;
            _fnGetAnalogActionData = null;
            _fnTriggerVibration = null;
            _fnGetInputType = null;
            _fnGetControllerForGamepadIndex = null;
            _fnGetGamepadIndexForController = null;

            GamepadSetHandle = 0;
            LeftStickHandle = 0;
            RightStickHandle = 0;
            LeftTriggerHandle = 0;
            RightTriggerHandle = 0;
            SouthHandle = 0;
            EastHandle = 0;
            WestHandle = 0;
            NorthHandle = 0;
            LeftBumperHandle = 0;
            RightBumperHandle = 0;
            BackHandle = 0;
            StartHandle = 0;
            LeftStickClickHandle = 0;
            RightStickClickHandle = 0;
            DPadUpHandle = 0;
            DPadRightHandle = 0;
            DPadDownHandle = 0;
            DPadLeftHandle = 0;
        }

        private static TDelegate BindVtableSlot<TDelegate>(IntPtr vtable, int slotIndex) where TDelegate : class
        {
            IntPtr fnPtr = Marshal.ReadIntPtr(vtable, slotIndex * IntPtr.Size);
            if (fnPtr == IntPtr.Zero) return null;
            return (TDelegate)(object)Marshal.GetDelegateForFunctionPointer(fnPtr, typeof(TDelegate));
        }

        private static void BindVtable(IntPtr siPtr)
        {
            IntPtr vtable = Marshal.ReadIntPtr(siPtr);
            if (vtable == IntPtr.Zero)
            {
                throw new InvalidOperationException("SteamInput006 vtable pointer is null.");
            }

            _siPtr = siPtr;
            _fnInit = BindVtableSlot<FnSiInit>(vtable, 0);
            _fnShutdown = BindVtableSlot<FnSiShutdown>(vtable, 1);
            _fnSetManifest = BindVtableSlot<FnSiSetManifest>(vtable, 2);
            _fnRunFrame = BindVtableSlot<FnSiRunFrame>(vtable, 3);
            _fnGetConnected = BindVtableSlot<FnSiGetConnectedControllers>(vtable, 6);
            _fnGetActionSetHandle = BindVtableSlot<FnSiGetActionSetHandle>(vtable, 9);
            _fnActivateActionSet = BindVtableSlot<FnSiActivateActionSet>(vtable, 10);
            _fnGetDigitalActionHandle = BindVtableSlot<FnSiGetDigitalActionHandle>(vtable, 16);
            _fnGetDigitalActionData = BindVtableSlot<FnSiGetDigitalActionData>(vtable, 17);
            _fnGetAnalogActionHandle = BindVtableSlot<FnSiGetAnalogActionHandle>(vtable, 20);
            _fnGetAnalogActionData = BindVtableSlot<FnSiGetAnalogActionData>(vtable, 21);
            _fnTriggerVibration = BindVtableSlot<FnSiTriggerVibration>(vtable, 30);
            _fnGetInputType = BindVtableSlot<FnSiGetInputTypeForHandle>(vtable, 37);
            _fnGetControllerForGamepadIndex = BindVtableSlot<FnSiGetControllerForGamepadIndex>(vtable, 38);
            _fnGetGamepadIndexForController = BindVtableSlot<FnSiGetGamepadIndexForController>(vtable, 39);
        }

        private static IntPtr AllocUtf8(string value)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(value ?? string.Empty);
            IntPtr ptr = Marshal.AllocHGlobal(bytes.Length + 1);
            if (bytes.Length > 0)
            {
                Marshal.Copy(bytes, 0, ptr, bytes.Length);
            }
            Marshal.WriteByte(ptr, bytes.Length, 0);
            return ptr;
        }

        private static IntPtr TryResolveLoadedSteamApi()
        {
            if (dlsym(RTLD_DEFAULT, "SteamClient") != IntPtr.Zero &&
                dlsym(RTLD_DEFAULT, "SteamAPI_GetHSteamUser") != IntPtr.Zero &&
                dlsym(RTLD_DEFAULT, "SteamAPI_GetHSteamPipe") != IntPtr.Zero &&
                dlsym(RTLD_DEFAULT, "SteamAPI_ISteamClient_GetISteamGenericInterface") != IntPtr.Zero)
            {
                return RTLD_DEFAULT;
            }

            var candidates = new List<string>();
            candidates.Add("@executable_path/../Plugins/steam_api.bundle/Contents/MacOS/libsteam_api.dylib");
            candidates.Add("@executable_path/../Plugins/CSteamworks.bundle/Contents/MacOS/libsteam_api.dylib");

            try
            {
                string dataPath = Application.dataPath;
                if (!string.IsNullOrEmpty(dataPath))
                {
                    candidates.Add(Path.GetFullPath(Path.Combine(dataPath, "../Plugins/steam_api.bundle/Contents/MacOS/libsteam_api.dylib")));
                    candidates.Add(Path.GetFullPath(Path.Combine(dataPath, "../Plugins/CSteamworks.bundle/Contents/MacOS/libsteam_api.dylib")));
                }
            }
            catch { }

            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                if (!string.IsNullOrEmpty(baseDir))
                {
                    candidates.Add(Path.GetFullPath(Path.Combine(baseDir, "../Plugins/steam_api.bundle/Contents/MacOS/libsteam_api.dylib")));
                    candidates.Add(Path.GetFullPath(Path.Combine(baseDir, "../Plugins/CSteamworks.bundle/Contents/MacOS/libsteam_api.dylib")));
                }
            }
            catch { }

            for (int i = 0; i < candidates.Count; i++)
            {
                IntPtr h = dlopen(candidates[i], RTLD_LAZY | RTLD_NOLOAD);
                if (h != IntPtr.Zero &&
                    dlsym(h, "SteamClient") != IntPtr.Zero &&
                    dlsym(h, "SteamAPI_GetHSteamUser") != IntPtr.Zero &&
                    dlsym(h, "SteamAPI_GetHSteamPipe") != IntPtr.Zero &&
                    dlsym(h, "SteamAPI_ISteamClient_GetISteamGenericInterface") != IntPtr.Zero)
                {
                    return h;
                }
            }

            return IntPtr.Zero;
        }

        private static bool IsSteamManagerReady()
        {
            if (!_steamManagerSearched)
            {
                _steamManagerSearched = true;
                try
                {
                    Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
                    for (int i = 0; i < assemblies.Length; i++)
                    {
                        try
                        {
                            Type t = assemblies[i].GetType("SteamManager", false);
                            if (t != null)
                            {
                                _steamManagerInitializedProp = t.GetProperty("Initialized", BindingFlags.Public | BindingFlags.Static);
                                break;
                            }
                        }
                        catch { }
                    }
                }
                catch { }
            }

            if (_steamManagerInitializedProp == null)
            {
                // Standalone / non-Unity test environment without SteamManager.
                return true;
            }

            try
            {
                object val = _steamManagerInitializedProp.GetValue(null, null);
                return val is bool && (bool)val;
            }
            catch
            {
                return false;
            }
        }

        internal static string ResolveManifestPath()
        {
            try
            {
                string dataPath = Application.dataPath;
                if (!string.IsNullOrEmpty(dataPath))
                {
                    string candidate = Path.GetFullPath(Path.Combine(dataPath, "../steam_input/steam_input_manifest.vdf"));
                    if (File.Exists(candidate)) return candidate;
                }
            }
            catch { }

            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                if (!string.IsNullOrEmpty(baseDir))
                {
                    string c1 = Path.GetFullPath(Path.Combine(baseDir, "../Resources/steam_input/steam_input_manifest.vdf"));
                    if (File.Exists(c1)) return c1;
                    string c2 = Path.GetFullPath(Path.Combine(baseDir, "steam_input/steam_input_manifest.vdf"));
                    if (File.Exists(c2)) return c2;
                }
            }
            catch { }

            return null;
        }

        internal static bool EnsureInitialized()
        {
            if (_initialized) return true;
            if (_permanentlyUnavailable) return false;

            if (_initCooldownFrames > 0)
            {
                _initCooldownFrames--;
                return false;
            }

            try
            {
                if (!IsSteamManagerReady())
                {
                    _initCooldownFrames = InitRetryCooldown;
                    return false;
                }

                IntPtr libHandle = TryResolveLoadedSteamApi();
                if (libHandle == IntPtr.Zero)
                {
                    _initCooldownFrames = InitRetryCooldown;
                    return false;
                }

                var fnSteamClient = (FnSteamClient)Marshal.GetDelegateForFunctionPointer(dlsym(libHandle, "SteamClient"), typeof(FnSteamClient));
                var fnGetUser = (FnGetHSteamUser)Marshal.GetDelegateForFunctionPointer(dlsym(libHandle, "SteamAPI_GetHSteamUser"), typeof(FnGetHSteamUser));
                var fnGetPipe = (FnGetHSteamPipe)Marshal.GetDelegateForFunctionPointer(dlsym(libHandle, "SteamAPI_GetHSteamPipe"), typeof(FnGetHSteamPipe));
                var fnGetGeneric = (FnGetGenericInterface)Marshal.GetDelegateForFunctionPointer(dlsym(libHandle, "SteamAPI_ISteamClient_GetISteamGenericInterface"), typeof(FnGetGenericInterface));

                IntPtr client = fnSteamClient();
                int hUser = fnGetUser();
                int hPipe = fnGetPipe();
                if (client == IntPtr.Zero || hUser == 0 || hPipe == 0)
                {
                    _initCooldownFrames = InitRetryCooldown;
                    return false;
                }

                IntPtr verPtr = AllocUtf8("SteamInput006");
                IntPtr siPtr;
                try
                {
                    siPtr = fnGetGeneric(client, hUser, hPipe, verPtr);
                }
                finally
                {
                    Marshal.FreeHGlobal(verPtr);
                }

                if (siPtr == IntPtr.Zero)
                {
                    _permanentlyUnavailable = true;
                    return false;
                }

                BindVtable(siPtr);
                if (_fnInit == null || _fnGetConnected == null || _fnGetAnalogActionData == null || _fnGetDigitalActionData == null)
                {
                    ClearDelegatesAndHandles();
                    _permanentlyUnavailable = true;
                    return false;
                }

                if (!_fnInit(_siPtr, false))
                {
                    ClearDelegatesAndHandles();
                    _initCooldownFrames = InitRetryCooldown;
                    return false;
                }

                _manifestPathUsed = ResolveManifestPath();
                if (!string.IsNullOrEmpty(_manifestPathUsed) && _fnSetManifest != null)
                {
                    IntPtr pathPtr = AllocUtf8(_manifestPathUsed);
                    try
                    {
                        _manifestLoaded = _fnSetManifest(_siPtr, pathPtr);
                    }
                    finally
                    {
                        Marshal.FreeHGlobal(pathPtr);
                    }
                }

                _initialized = true;
                EnsureActionHandles();
                return true;
            }
            catch
            {
                ClearDelegatesAndHandles();
                _initCooldownFrames = InitRetryCooldown;
                return false;
            }
        }

        internal static bool InitializeWithInterfaceForTesting(IntPtr siPtr, string manifestPath)
        {
            ResetForTesting();
            if (siPtr == IntPtr.Zero) return false;
            BindVtable(siPtr);
            if (_fnInit == null || !_fnInit(_siPtr, false))
            {
                ClearDelegatesAndHandles();
                return false;
            }
            _manifestPathUsed = manifestPath;
            if (!string.IsNullOrEmpty(manifestPath) && _fnSetManifest != null)
            {
                IntPtr pathPtr = AllocUtf8(manifestPath);
                try
                {
                    _manifestLoaded = _fnSetManifest(_siPtr, pathPtr);
                }
                finally
                {
                    Marshal.FreeHGlobal(pathPtr);
                }
            }
            _initialized = true;
            EnsureActionHandles();
            return true;
        }

        private static ulong GetSetHandle(string name)
        {
            if (!_initialized || _fnGetActionSetHandle == null) return 0UL;
            IntPtr p = AllocUtf8(name);
            try { return _fnGetActionSetHandle(_siPtr, p); }
            finally { Marshal.FreeHGlobal(p); }
        }

        private static ulong GetAnalogHandle(string name)
        {
            if (!_initialized || _fnGetAnalogActionHandle == null) return 0UL;
            IntPtr p = AllocUtf8(name);
            try { return _fnGetAnalogActionHandle(_siPtr, p); }
            finally { Marshal.FreeHGlobal(p); }
        }

        private static ulong GetDigitalHandle(string name)
        {
            if (!_initialized || _fnGetDigitalActionHandle == null) return 0UL;
            IntPtr p = AllocUtf8(name);
            try { return _fnGetDigitalActionHandle(_siPtr, p); }
            finally { Marshal.FreeHGlobal(p); }
        }

        internal static void EnsureActionHandles()
        {
            if (!_initialized) return;
            if (GamepadSetHandle != 0 && HasActionHandles) return;

            try
            {
                if (GamepadSetHandle == 0) GamepadSetHandle = GetSetHandle("Gamepad");
                if (GamepadSetHandle == 0) return;

                if (LeftStickHandle == 0) LeftStickHandle = GetAnalogHandle("LeftStick");
                if (RightStickHandle == 0) RightStickHandle = GetAnalogHandle("RightStick");
                if (LeftTriggerHandle == 0) LeftTriggerHandle = GetAnalogHandle("LeftTrigger");
                if (RightTriggerHandle == 0) RightTriggerHandle = GetAnalogHandle("RightTrigger");

                if (SouthHandle == 0) SouthHandle = GetDigitalHandle("South");
                if (EastHandle == 0) EastHandle = GetDigitalHandle("East");
                if (WestHandle == 0) WestHandle = GetDigitalHandle("West");
                if (NorthHandle == 0) NorthHandle = GetDigitalHandle("North");
                if (LeftBumperHandle == 0) LeftBumperHandle = GetDigitalHandle("LeftBumper");
                if (RightBumperHandle == 0) RightBumperHandle = GetDigitalHandle("RightBumper");
                if (BackHandle == 0) BackHandle = GetDigitalHandle("Back");
                if (StartHandle == 0) StartHandle = GetDigitalHandle("Start");
                if (LeftStickClickHandle == 0) LeftStickClickHandle = GetDigitalHandle("LeftStickClick");
                if (RightStickClickHandle == 0) RightStickClickHandle = GetDigitalHandle("RightStickClick");
                if (DPadUpHandle == 0) DPadUpHandle = GetDigitalHandle("DPadUp");
                if (DPadRightHandle == 0) DPadRightHandle = GetDigitalHandle("DPadRight");
                if (DPadDownHandle == 0) DPadDownHandle = GetDigitalHandle("DPadDown");
                if (DPadLeftHandle == 0) DPadLeftHandle = GetDigitalHandle("DPadLeft");
            }
            catch { }
        }

        internal static void RunFrame()
        {
            if (!_initialized || _fnRunFrame == null) return;
            try { _fnRunFrame(_siPtr, false); } catch { }
        }

        internal static int GetConnectedControllers(ulong[] handlesOut)
        {
            if (!_initialized || _fnGetConnected == null || handlesOut == null || handlesOut.Length < MaxControllers)
            {
                return 0;
            }
            try { return _fnGetConnected(_siPtr, handlesOut); } catch { return 0; }
        }

        internal static void ActivateActionSet(ulong inputHandle, ulong actionSetHandle)
        {
            if (!_initialized || _fnActivateActionSet == null || inputHandle == 0 || actionSetHandle == 0) return;
            try { _fnActivateActionSet(_siPtr, inputHandle, actionSetHandle); } catch { }
        }

        internal static SteamAnalogActionData GetAnalogActionData(ulong inputHandle, ulong actionHandle)
        {
            if (!_initialized || _fnGetAnalogActionData == null || inputHandle == 0 || actionHandle == 0)
            {
                return default(SteamAnalogActionData);
            }
            try { return _fnGetAnalogActionData(_siPtr, inputHandle, actionHandle); }
            catch { return default(SteamAnalogActionData); }
        }

        internal static void GetDigitalActionData(ulong inputHandle, ulong actionHandle, out bool bState, out bool bActive)
        {
            bState = false;
            bActive = false;
            if (!_initialized || _fnGetDigitalActionData == null || inputHandle == 0 || actionHandle == 0)
            {
                return;
            }
            try
            {
                ushort raw = _fnGetDigitalActionData(_siPtr, inputHandle, actionHandle);
                bState = (raw & 0xFF) != 0;
                bActive = ((raw >> 8) & 0xFF) != 0;
            }
            catch { }
        }

        internal static bool IsHandleActionActive(ulong handle)
        {
            if (!_initialized || handle == 0 || !HasActionHandles) return false;
            ActivateActionSet(handle, GamepadSetHandle);

            SteamAnalogActionData ls = GetAnalogActionData(handle, LeftStickHandle);
            if (ls.bActive != 0) return true;
            SteamAnalogActionData rs = GetAnalogActionData(handle, RightStickHandle);
            if (rs.bActive != 0) return true;
            SteamAnalogActionData lt = GetAnalogActionData(handle, LeftTriggerHandle);
            if (lt.bActive != 0) return true;
            SteamAnalogActionData rt = GetAnalogActionData(handle, RightTriggerHandle);
            if (rt.bActive != 0) return true;

            bool sState, sActive;
            GetDigitalActionData(handle, SouthHandle, out sState, out sActive);
            if (sActive) return true;
            GetDigitalActionData(handle, StartHandle, out sState, out sActive);
            return sActive;
        }

        internal static bool TriggerVibration(ulong inputHandle, ushort leftSpeed, ushort rightSpeed)
        {
            if (!_initialized || _fnTriggerVibration == null || inputHandle == 0) return false;
            try
            {
                _fnTriggerVibration(_siPtr, inputHandle, leftSpeed, rightSpeed);
                return true;
            }
            catch
            {
                return false;
            }
        }

        internal static int GetInputTypeForHandle(ulong inputHandle)
        {
            if (!_initialized || _fnGetInputType == null || inputHandle == 0) return -1;
            try { return _fnGetInputType(_siPtr, inputHandle); } catch { return -1; }
        }

        internal static ulong GetControllerForGamepadIndex(int gamepadIndex)
        {
            if (!_initialized || _fnGetControllerForGamepadIndex == null || gamepadIndex < 0) return 0UL;
            try { return _fnGetControllerForGamepadIndex(_siPtr, gamepadIndex); } catch { return 0UL; }
        }

        internal static int GetGamepadIndexForController(ulong inputHandle)
        {
            if (!_initialized || _fnGetGamepadIndexForController == null || inputHandle == 0) return -1;
            try { return _fnGetGamepadIndexForController(_siPtr, inputHandle); } catch { return -1; }
        }

        internal static void Shutdown()
        {
            if (!_initialized) return;
            try
            {
                if (_fnShutdown != null && _siPtr != IntPtr.Zero)
                {
                    _fnShutdown(_siPtr);
                }
            }
            catch { }
            _initialized = false;
            _manifestLoaded = false;
            ClearDelegatesAndHandles();
        }
    }

    internal static class SteamInputBridge
    {
        private const int InitRetryCooldown = 30;

        private static bool _typesSearched;
        private static bool _typesAvailable;
        private static bool _initialized;
        private static int _initCooldownFrames;

        private static PropertyInfo _steamManagerInitializedProp;
        private static MethodInfo _initMethod;
        private static MethodInfo _shutdownMethod;
        private static MethodInfo _runFrameMethod;
        private static MethodInfo _triggerVibrationMethod;
        private static MethodInfo _getInputTypeMethod;
        private static MethodInfo _getControllerForGamepadIndexMethod;
        private static ConstructorInfo _inputHandleCtor;
        private static FieldInfo _inputHandleField;

        internal static void ResetForTesting()
        {
            _typesSearched = false;
            _typesAvailable = false;
            _initialized = false;
            _initCooldownFrames = 0;
            _steamManagerInitializedProp = null;
            _initMethod = null;
            _shutdownMethod = null;
            _runFrameMethod = null;
            _triggerVibrationMethod = null;
            _getInputTypeMethod = null;
            _getControllerForGamepadIndexMethod = null;
            _inputHandleCtor = null;
            _inputHandleField = null;
        }

        private static void EnsureTypesResolved()
        {
            if (_typesSearched) return;
            _typesSearched = true;

            try
            {
                Type steamManagerType = null;
                Type steamInputType = null;
                Type inputHandleType = null;

                Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
                for (int i = 0; i < assemblies.Length; i++)
                {
                    Assembly asm = assemblies[i];
                    if (steamManagerType == null)
                    {
                        try { steamManagerType = asm.GetType("SteamManager", false); } catch { }
                    }
                    if (steamInputType == null)
                    {
                        try { steamInputType = asm.GetType("Steamworks.SteamInput", false); } catch { }
                    }
                    if (inputHandleType == null)
                    {
                        try { inputHandleType = asm.GetType("Steamworks.InputHandle_t", false); } catch { }
                    }
                    if (steamManagerType != null && steamInputType != null && inputHandleType != null)
                    {
                        break;
                    }
                }

                if (steamInputType == null || inputHandleType == null)
                {
                    _typesAvailable = false;
                    return;
                }

                if (steamManagerType != null)
                {
                    _steamManagerInitializedProp = steamManagerType.GetProperty(
                        "Initialized",
                        BindingFlags.Public | BindingFlags.Static
                    );
                }

                _inputHandleCtor = inputHandleType.GetConstructor(new Type[] { typeof(ulong) });
                _inputHandleField = inputHandleType.GetField("m_InputHandle", BindingFlags.Public | BindingFlags.Instance);

                BindingFlags staticFlags = BindingFlags.Public | BindingFlags.Static;
                _initMethod = steamInputType.GetMethod("Init", staticFlags, null, Type.EmptyTypes, null);
                _shutdownMethod = steamInputType.GetMethod("Shutdown", staticFlags, null, Type.EmptyTypes, null);
                _runFrameMethod = steamInputType.GetMethod("RunFrame", staticFlags, null, Type.EmptyTypes, null);
                _triggerVibrationMethod = steamInputType.GetMethod(
                    "TriggerVibration",
                    staticFlags,
                    null,
                    new Type[] { inputHandleType, typeof(ushort), typeof(ushort) },
                    null
                );
                _getInputTypeMethod = steamInputType.GetMethod(
                    "GetInputTypeForHandle",
                    staticFlags,
                    null,
                    new Type[] { inputHandleType },
                    null
                );
                _getControllerForGamepadIndexMethod = steamInputType.GetMethod(
                    "GetControllerForGamepadIndex",
                    staticFlags,
                    null,
                    new Type[] { typeof(int) },
                    null
                );

                _typesAvailable = _initMethod != null && _inputHandleCtor != null && _inputHandleField != null;
            }
            catch
            {
                _typesAvailable = false;
            }
        }

        internal static bool EnsureInitialized()
        {
            if (_initialized) return true;

            EnsureTypesResolved();
            if (!_typesAvailable) return false;

            if (_initCooldownFrames > 0)
            {
                _initCooldownFrames--;
                return false;
            }

            try
            {
                if (_steamManagerInitializedProp != null)
                {
                    object readyObj = _steamManagerInitializedProp.GetValue(null, null);
                    if (!(readyObj is bool) || !((bool)readyObj))
                    {
                        _initCooldownFrames = InitRetryCooldown;
                        return false;
                    }
                }

                object initResult = _initMethod.Invoke(null, null);
                if (initResult is bool && (bool)initResult)
                {
                    _initialized = true;
                    return true;
                }

                _initCooldownFrames = InitRetryCooldown;
                return false;
            }
            catch
            {
                _initCooldownFrames = InitRetryCooldown;
                return false;
            }
        }

        internal static void RunFrameIfInitialized()
        {
            if (SteamInputNative.IsInitialized)
            {
                SteamInputNative.RunFrame();
                return;
            }
            if (!_initialized || _runFrameMethod == null) return;
            try
            {
                _runFrameMethod.Invoke(null, null);
            }
            catch { }
        }

        internal static bool TryTriggerVibration(ulong steamHandle, ushort lowFreq, ushort highFreq)
        {
            if (steamHandle == 0) return false;
            if (SteamInputNative.IsInitialized && SteamInputNative.TriggerVibration(steamHandle, lowFreq, highFreq))
            {
                return true;
            }
            if (!EnsureInitialized() || _triggerVibrationMethod == null || _inputHandleCtor == null)
            {
                return false;
            }
            try
            {
                object boxedHandle = _inputHandleCtor.Invoke(new object[] { steamHandle });
                _triggerVibrationMethod.Invoke(null, new object[] { boxedHandle, lowFreq, highFreq });
                return true;
            }
            catch
            {
                return false;
            }
        }

        internal static int TryGetInputType(ulong steamHandle)
        {
            if (steamHandle == 0) return -1;
            if (SteamInputNative.IsInitialized)
            {
                int nativeType = SteamInputNative.GetInputTypeForHandle(steamHandle);
                if (nativeType >= 0) return nativeType;
            }
            if (!EnsureInitialized() || _getInputTypeMethod == null || _inputHandleCtor == null)
            {
                return -1;
            }
            try
            {
                object boxedHandle = _inputHandleCtor.Invoke(new object[] { steamHandle });
                object result = _getInputTypeMethod.Invoke(null, new object[] { boxedHandle });
                if (result == null) return -1;
                return Convert.ToInt32(result);
            }
            catch
            {
                return -1;
            }
        }

        internal static ulong TryGetControllerForGamepadIndex(int gamepadIndex)
        {
            if (gamepadIndex < 0) return 0UL;
            if (SteamInputNative.IsInitialized)
            {
                ulong nativeHandle = SteamInputNative.GetControllerForGamepadIndex(gamepadIndex);
                if (nativeHandle != 0UL) return nativeHandle;
            }
            if (!EnsureInitialized() || _getControllerForGamepadIndexMethod == null || _inputHandleField == null)
            {
                return 0UL;
            }
            try
            {
                object result = _getControllerForGamepadIndexMethod.Invoke(null, new object[] { gamepadIndex });
                if (result == null) return 0UL;
                object raw = _inputHandleField.GetValue(result);
                if (raw is ulong) return (ulong)raw;
                return 0UL;
            }
            catch
            {
                return 0UL;
            }
        }

        internal static void Shutdown()
        {
            if (!_initialized) return;
            try
            {
                if (_shutdownMethod != null)
                {
                    _shutdownMethod.Invoke(null, null);
                }
            }
            catch { }
            _initialized = false;
        }
    }

    internal sealed class Sdl3InputSource : IInputSource
    {
        private readonly List<Sdl3Joystick> _joysticks;
        private Action _deviceChangedEvent;

        public Sdl3InputSource(List<Sdl3Joystick> joysticks)
        {
            _joysticks = joysticks;
        }

        public event Action DeviceChangedEvent
        {
            add { _deviceChangedEvent += value; }
            remove { _deviceChangedEvent -= value; }
        }

        public void RaiseDeviceChanged()
        {
            var handler = _deviceChangedEvent;
            if (handler != null) handler();
        }

        public void SystemDeviceConnected() { }
        public void SystemDeviceDisconnected() { }
        public void Update() { }
        public void UpdateDevices(UpdateLoopType updateLoop) { }
        public void UpdateFinished() { }

        public IList<TJoy> GetJoysticks<TJoy>() where TJoy : class
        {
            var result = new List<TJoy>(_joysticks.Count);
            for (int i = 0; i < _joysticks.Count; i++)
            {
                object obj = _joysticks[i];
                if (obj is TJoy)
                {
                    result.Add((TJoy)obj);
                }
            }
            return result;
        }

        public void Dispose() { }
    }

    internal class Sdl3PlatformInputManager : PlatformInputManager
    {
        private readonly ConfigVars _configVars;
        private readonly Func<BridgedControllerHWInfo, HardwareJoystickMap_InputManager> _getHardwareJoystickMap;
        private readonly Func<int> _getNewJoystickId;

        private readonly List<Sdl3Joystick> _joysticks = new List<Sdl3Joystick>();
        private readonly HashSet<uint> _ignoredIds = new HashSet<uint>();
        private readonly Sdl3InputSource _inputSource;

        private bool _initialized;
        private int _nextInputManagerId = 1;
        private bool _steamIgnoreOverridden;
        private bool _inFallbackReinit;
        private bool _steamNativeInitResetDone;
        private bool _steamNativeSawConnectedResetDone;
        private DateTime? _steamVirtualMissingSinceUtc;
        private DateTime _lastVgpSlotCheckUtc = DateTime.MinValue;
        private bool _cachedVgpHasSlots;
        private readonly ulong[] _steamHandleBuffer = new ulong[SteamInputNative.MaxControllers];

        internal static double SteamVirtualFallbackGraceSeconds = 3.0;

        public Sdl3PlatformInputManager(
            ConfigVars configVars,
            Func<BridgedControllerHWInfo, HardwareJoystickMap_InputManager> getHardwareJoystickMap,
            Func<int> getNewJoystickId)
        {
            _configVars = configVars;
            _getHardwareJoystickMap = getHardwareJoystickMap;
            _getNewJoystickId = getNewJoystickId;
            _inputSource = new Sdl3InputSource(_joysticks);
        }

        public override int deviceCount
        {
            get { return _joysticks.Count; }
        }

        public override PlatformInputManager primaryInputManager
        {
            get { return this; }
        }

        public override IInputSource inputSource
        {
            get { return _inputSource; }
        }

        public override InputSource inputSourceType
        {
            get { return InputSource.SDL2; }
        }

        private static void ApplyDefaultSdlHints()
        {
            // Must be set before SDL_InitSubSystem when SDL_INIT_VIDEO is not used.
            Sdl3.SDL_SetHint("SDL_JOYSTICK_ALLOW_BACKGROUND_EVENTS", "1");
            Sdl3.SDL_SetHint("SDL_MAC_BACKGROUND_APP", "1");
            Sdl3.SDL_SetHint("SDL_JOYSTICK_ENHANCED_REPORTS", "1");
            Sdl3.SDL_SetHint("SDL_JOYSTICK_MFI", "1");
            Sdl3.SDL_SetHint("SDL_JOYSTICK_HIDAPI", "1");
            Sdl3.SDL_SetHint("SDL_JOYSTICK_HIDAPI_PS3", "1");
            Sdl3.SDL_SetHint("SDL_JOYSTICK_HIDAPI_PS4", "1");
            Sdl3.SDL_SetHint("SDL_JOYSTICK_HIDAPI_PS5", "1");
            Sdl3.SDL_SetHint("SDL_JOYSTICK_HIDAPI_XBOX", "1");
            Sdl3.SDL_SetHint("SDL_JOYSTICK_HIDAPI_XBOX_ONE", "1");
            Sdl3.SDL_SetHint("SDL_JOYSTICK_HIDAPI_XBOX_360", "1");
            Sdl3.SDL_SetHint("SDL_JOYSTICK_IOKIT", "1");

            string allowSteamEnv = Environment.GetEnvironmentVariable("SDL_GAMECONTROLLER_ALLOW_STEAM_VIRTUAL_GAMEPAD");
            string vgpInfoEnv = Environment.GetEnvironmentVariable("SteamVirtualGamepadInfo");
            if (string.IsNullOrEmpty(allowSteamEnv) && !string.IsNullOrEmpty(vgpInfoEnv))
            {
                Sdl3.SDL_SetHint("SDL_GAMECONTROLLER_ALLOW_STEAM_VIRTUAL_GAMEPAD", "1");
            }
        }

        private static void LoadGameControllerDb()
        {
            string dbPath = ResolveGameControllerDbPath();
            if (!string.IsNullOrEmpty(dbPath) && File.Exists(dbPath))
            {
                int added = Sdl3.SDL_AddGamepadMappingsFromFile(dbPath);
                if (added < 0)
                {
                    LogWarning("Rewired_OSX (SDL3): Failed to load gamecontrollerdb.txt: " + Sdl3.GetErrorString());
                }
            }
        }

        internal static bool SteamVirtualGamepadInfoHasSlots()
        {
            try
            {
                string path = Environment.GetEnvironmentVariable("SteamVirtualGamepadInfo");
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) return false;
                string content = File.ReadAllText(path);
                return content.IndexOf("[slot ", StringComparison.OrdinalIgnoreCase) >= 0;
            }
            catch
            {
                return false;
            }
        }

        internal static bool IgnoreListContainsNonValveDevices(string spec)
        {
            if (string.IsNullOrEmpty(spec)) return false;

            string resolved = spec.Trim();
            if (resolved.Length == 0) return false;

            if (resolved[0] == '@')
            {
                string path = resolved.Substring(1).Trim();
                if (path.Length == 0) return false;
                try
                {
                    if (!File.Exists(path)) return false;
                    resolved = File.ReadAllText(path);
                }
                catch
                {
                    return false;
                }
            }

            string[] tokens = resolved.Split(new char[] { ',', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < tokens.Length; i++)
            {
                string token = tokens[i].Trim();
                if (token.Length == 0) continue;
                if (token == "*") return true;

                int slash = token.IndexOf('/');
                if (slash >= 0)
                {
                    string vStr = token.Substring(0, slash).Trim();
                    string pStr = token.Substring(slash + 1).Trim();
                    if (vStr.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) vStr = vStr.Substring(2);
                    if (pStr.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) pStr = pStr.Substring(2);
                    ushort vid;
                    ushort pid;
                    if (!ushort.TryParse(vStr, System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out vid) ||
                        !ushort.TryParse(pStr, System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out pid))
                    {
                        continue;
                    }
                    if (vid == 0 && pid == 0) continue;
                    // Skip Valve's always-present built-in ignore entries.
                    if ((vid == 0x2808 && pid == 0x1015) || (vid == 0x28de && pid == 0x11e0)) continue;
                    return true;
                }
                else
                {
                    string vStr = token;
                    if (vStr.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) vStr = vStr.Substring(2);
                    ushort vid;
                    if (ushort.TryParse(vStr, System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out vid) && vid != 0)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private bool ShouldTriggerBrokenSteamFallback()
        {
            if (_steamIgnoreOverridden || _inFallbackReinit || _joysticks.Count > 0)
            {
                return false;
            }

            string ignoreSpec = Sdl3.GetHintString("SDL_GAMECONTROLLER_IGNORE_DEVICES");
            string hidIgnoreSpec = Sdl3.GetHintString("SDL_HIDAPI_IGNORE_DEVICES");
            if (string.IsNullOrEmpty(ignoreSpec) && string.IsNullOrEmpty(hidIgnoreSpec))
            {
                return false;
            }

            DateTime now = DateTime.UtcNow;
            if ((now - _lastVgpSlotCheckUtc).TotalSeconds >= 0.5)
            {
                _lastVgpSlotCheckUtc = now;
                _cachedVgpHasSlots = SteamVirtualGamepadInfoHasSlots();
            }

            return _cachedVgpHasSlots ||
                   IgnoreListContainsNonValveDevices(ignoreSpec) ||
                   IgnoreListContainsNonValveDevices(hidIgnoreSpec);
        }

        private void FallbackFromBrokenSteamVirtualGamepad()
        {
            _steamIgnoreOverridden = true;
            _inFallbackReinit = true;
            _steamVirtualMissingSinceUtc = null;

            try
            {
                LogWarning("Rewired_OSX (SDL3): Steam Input suppressed physical controllers via SDL_GAMECONTROLLER_IGNORE_DEVICES, but 0 virtual gamepads appeared (macOS Steam client virtual HID unavailable). Falling back to direct native SDL3 controller input.");

                Sdl3.SDL_SetHintWithPriority("SDL_GAMECONTROLLER_IGNORE_DEVICES", "", Sdl3.SDL_HINT_OVERRIDE);
                Sdl3.SDL_SetHintWithPriority("SDL_HIDAPI_IGNORE_DEVICES", "", Sdl3.SDL_HINT_OVERRIDE);
                Sdl3.SDL_QuitSubSystem(Sdl3.SDL_INIT_GAMEPAD | Sdl3.SDL_INIT_JOYSTICK);

                ApplyDefaultSdlHints();
                if (!Sdl3.SDL_InitSubSystem(Sdl3.SDL_INIT_GAMEPAD))
                {
                    _initialized = false;
                    LogError("Rewired_OSX (SDL3): Fallback SDL_InitSubSystem(SDL_INIT_GAMEPAD) failed: " + Sdl3.GetErrorString());
                    return;
                }

                LoadGameControllerDb();
                _ignoredIds.Clear();
                ScanAndUpdateDevices();
            }
            catch (Exception ex)
            {
                LogError("Rewired_OSX (SDL3): Fallback from Steam Input failed: " + ex);
            }
            finally
            {
                _inFallbackReinit = false;
            }
        }

        public override void Initialize()
        {
            if (_initialized) return;

            try
            {
                ApplyDefaultSdlHints();

                if (!Sdl3.SDL_InitSubSystem(Sdl3.SDL_INIT_GAMEPAD))
                {
                    LogError("Rewired_OSX (SDL3): SDL_InitSubSystem(SDL_INIT_GAMEPAD) failed: " + Sdl3.GetErrorString());
                    return;
                }

                _initialized = true;
                LoadGameControllerDb();
                ScanAndUpdateDevices();
            }
            catch (Exception ex)
            {
                _initialized = false;
                LogError("Rewired_OSX (SDL3): Initialization failed: " + ex);
            }
        }

        public override void Update(UpdateLoopType currentUpdateLoop)
        {
            if (!_initialized) return;

            ScanAndUpdateDevices();

            bool hasSteamNative = false;
            bool hasSteamGamepad = false;
            for (int i = 0; i < _joysticks.Count; i++)
            {
                if (_joysticks[i].IsSteamNative) hasSteamNative = true;
                if (_joysticks[i].SteamHandle != 0) hasSteamGamepad = true;
            }
            if (hasSteamGamepad && !hasSteamNative && !SteamInputNative.IsInitialized)
            {
                SteamInputBridge.RunFrameIfInitialized();
            }

            for (int i = 0; i < _joysticks.Count; i++)
            {
                _joysticks[i].Update();
            }
        }

        public override void OnDestroy()
        {
            for (int i = _joysticks.Count - 1; i >= 0; i--)
            {
                try
                {
                    _joysticks[i].Dispose();
                }
                catch { }
            }
            _joysticks.Clear();
            _ignoredIds.Clear();

            SteamInputNative.Shutdown();
            SteamInputBridge.Shutdown();
            _steamIgnoreOverridden = false;
            _steamNativeInitResetDone = false;
            _steamNativeSawConnectedResetDone = false;
            _steamVirtualMissingSinceUtc = null;

            if (_initialized)
            {
                try
                {
                    Sdl3.SDL_QuitSubSystem(Sdl3.SDL_INIT_GAMEPAD | Sdl3.SDL_INIT_JOYSTICK);
                }
                catch { }
                _initialized = false;
            }
        }

        public override Action<int, ControllerDataUpdater> GetInputDataUpdateDelegate()
        {
            return UpdateControllerData;
        }

        public override void UpdateControllerData(int controllerId, ControllerDataUpdater data)
        {
            if (data == null) return;
            for (int i = 0; i < _joysticks.Count; i++)
            {
                Sdl3Joystick joy = _joysticks[i];
                if (joy.inputManagerId == controllerId)
                {
                    joy.FillData(data);
                    return;
                }
            }
        }

        public override void SystemDeviceConnected()
        {
            if (!_initialized) return;
            ScanAndUpdateDevices();
        }

        public override void SystemDeviceDisconnected()
        {
            if (!_initialized) return;
            ScanAndUpdateDevices();
        }

        public override void SetUnityJoystickId(int joystickId, int unityJoystickId)
        {
            for (int i = 0; i < _joysticks.Count; i++)
            {
                if (_joysticks[i].rewiredId == joystickId)
                {
                    _joysticks[i].SetUnityId(unityJoystickId);
                    return;
                }
            }
        }

        public override IUnifiedMouseSource GetUnifiedMouseSource()
        {
            return null;
        }

        public override IUnifiedKeyboardSource GetUnifiedKeyboardSource()
        {
            return null;
        }

        private bool ScanSteamInputDevices()
        {
            if (!SteamInputNative.EnsureInitialized()) return false;

            if (!_steamNativeInitResetDone)
            {
                _steamNativeInitResetDone = true;
                if (_joysticks.Count == 0 && _steamVirtualMissingSinceUtc.HasValue)
                {
                    _steamVirtualMissingSinceUtc = DateTime.UtcNow;
                }
            }

            SteamInputNative.RunFrame();
            SteamInputNative.EnsureActionHandles();

            int connectedCount = SteamInputNative.GetConnectedControllers(_steamHandleBuffer);
            if (connectedCount > 0 && !_steamNativeSawConnectedResetDone)
            {
                _steamNativeSawConnectedResetDone = true;
                if (_joysticks.Count == 0 && _steamVirtualMissingSinceUtc.HasValue)
                {
                    _steamVirtualMissingSinceUtc = DateTime.UtcNow;
                }
            }

            var connectedHandles = new HashSet<ulong>();
            for (int i = 0; i < connectedCount && i < _steamHandleBuffer.Length; i++)
            {
                if (_steamHandleBuffer[i] != 0)
                {
                    connectedHandles.Add(_steamHandleBuffer[i]);
                }
            }

            bool changed = false;

            // Disconnect pass for native SteamInput joysticks whose handle disappeared.
            // Do NOT disconnect merely because bActive temporarily becomes false (overlay / focus loss).
            for (int i = _joysticks.Count - 1; i >= 0; i--)
            {
                Sdl3Joystick joy = _joysticks[i];
                if (!joy.IsSteamNative) continue;
                if (!connectedHandles.Contains(joy.SteamHandle))
                {
                    _joysticks.RemoveAt(i);
                    ControllerDisconnectedEventArgs args = joy.ToControllerDisconnectedEventArgs();
                    joy.Dispose();
                    changed = true;
                    if (_DeviceDisconnectedEvent != null)
                    {
                        _DeviceDisconnectedEvent(args);
                    }
                }
            }

            // Type/name refresh pass for active native SteamInput joysticks.
            for (int i = _joysticks.Count - 1; i >= 0; i--)
            {
                Sdl3Joystick joy = _joysticks[i];
                if (!joy.IsSteamNative) continue;
                int inputType = SteamInputNative.GetInputTypeForHandle(joy.SteamHandle);
                if (inputType >= 0)
                {
                    string updatedName = ResolveCanonicalName(string.Empty, Sdl3.SDL_GAMEPAD_TYPE_UNKNOWN, Sdl3.SDL_GAMEPAD_TYPE_UNKNOWN, 0, 0, inputType);
                    if (!string.Equals(updatedName, joy.name, StringComparison.Ordinal))
                    {
                        _joysticks.RemoveAt(i);
                        ControllerDisconnectedEventArgs args = joy.ToControllerDisconnectedEventArgs();
                        joy.Dispose();
                        changed = true;
                        if (_DeviceDisconnectedEvent != null)
                        {
                            _DeviceDisconnectedEvent(args);
                        }
                    }
                }
            }

            // Connect & dedup pass for connected SteamInput handles with active Gamepad actions.
            if (SteamInputNative.HasActionHandles)
            {
                foreach (ulong steamHandle in connectedHandles)
                {
                    if (FindSteamNativeByHandle(steamHandle) != null)
                    {
                        continue;
                    }

                    SteamInputNative.ActivateActionSet(steamHandle, SteamInputNative.GamepadSetHandle);
                    if (!SteamInputNative.IsHandleActionActive(steamHandle))
                    {
                        continue;
                    }

                    // Remove any SDL3 Steam virtual gamepad representing the same controller to prevent double inputs.
                    for (int i = _joysticks.Count - 1; i >= 0; i--)
                    {
                        Sdl3Joystick existing = _joysticks[i];
                        if (!existing.IsSteamNative && (existing.SteamHandle == steamHandle || existing.IsSteamVirtual))
                        {
                            _joysticks.RemoveAt(i);
                            ControllerDisconnectedEventArgs args = existing.ToControllerDisconnectedEventArgs();
                            existing.Dispose();
                            changed = true;
                            if (_DeviceDisconnectedEvent != null)
                            {
                                _DeviceDisconnectedEvent(args);
                            }
                        }
                    }

                    Sdl3Joystick created = TryCreateSteamNativeDevice(steamHandle);
                    if (created != null)
                    {
                        _joysticks.Add(created);
                        changed = true;
                        BridgedController bridged = created.ToBridgedController();
                        if (_DeviceConnectedEvent != null && bridged != null)
                        {
                            _DeviceConnectedEvent(bridged);
                        }
                    }
                }
            }

            return changed;
        }

        private Sdl3Joystick FindSteamNativeByHandle(ulong steamHandle)
        {
            for (int i = 0; i < _joysticks.Count; i++)
            {
                if (_joysticks[i].IsSteamNative && _joysticks[i].SteamHandle == steamHandle)
                {
                    return _joysticks[i];
                }
            }
            return null;
        }

        private bool HasAnySteamNative()
        {
            for (int i = 0; i < _joysticks.Count; i++)
            {
                if (_joysticks[i].IsSteamNative) return true;
            }
            return false;
        }

        private Sdl3Joystick TryCreateSteamNativeDevice(ulong steamHandle)
        {
            int inputType = SteamInputNative.GetInputTypeForHandle(steamHandle);
            string canonicalName = ResolveCanonicalName(string.Empty, Sdl3.SDL_GAMEPAD_TYPE_UNKNOWN, Sdl3.SDL_GAMEPAD_TYPE_UNKNOWN, 0, 0, inputType);
            Guid instanceGuid = BuildSteamNativeGuid(steamHandle);

            var hwInfo = new BridgedControllerHWInfo();
            hwInfo.inputManagerSource = InputSource.SDL2;
            hwInfo.inputSource = InputSource.SDL2;
            hwInfo.deviceType = (ControlDeviceType)3;
            hwInfo.hardwareIdentifier = string.Format("STEAMINPUT_{0:X16}", steamHandle);
            hwInfo.hardwareAxisCount = Sdl3Joystick.AxisCount;
            hwInfo.hardwareButtonCount = Sdl3Joystick.ButtonCount;
            hwInfo.hardwareHatCount = 0;
            hwInfo.hw_productName = canonicalName;
            hwInfo.hw_systemDeviceName = canonicalName;
            hwInfo.hw_vendorId = 0;
            hwInfo.hw_productId = 0;
            hwInfo.hw_pidVid = new PidVid(0, 0);
            hwInfo.hw_deviceGuid = instanceGuid;
            hwInfo.hw_supportsVibration = true;
            hwInfo.hw_localVibrationMotorCount = 2;
            hwInfo.hw_isSDL2Gamepad = true;

            HardwareJoystickMap_InputManager map = _getHardwareJoystickMap != null
                ? _getHardwareJoystickMap(hwInfo)
                : null;

            if (map == null)
            {
                LogError("Rewired_OSX (SteamInput): No hardware map returned for '" + canonicalName + "'.");
                return null;
            }

            map.controllerName = canonicalName;

            int rewiredId = _getNewJoystickId != null ? _getNewJoystickId() : _nextInputManagerId;
            int imId = _nextInputManagerId++;

            return Sdl3Joystick.CreateSteamInput(
                rewiredId,
                imId,
                steamHandle,
                canonicalName,
                hwInfo,
                instanceGuid,
                map
            );
        }

        private Guid BuildSteamNativeGuid(ulong steamHandle)
        {
            byte[] bytes = new byte[16];
            byte[] hBytes = BitConverter.GetBytes(steamHandle);
            Array.Copy(hBytes, 0, bytes, 0, 8);
            // Magic tag "SIAPI006"
            bytes[8] = 0x53;
            bytes[9] = 0x49;
            bytes[10] = 0x41;
            bytes[11] = 0x50;
            bytes[12] = 0x49;
            bytes[13] = 0x30;
            bytes[14] = 0x30;
            bytes[15] = 0x36;

            Guid baseGuid = new Guid(bytes);
            Guid candidate = baseGuid;
            int dup = 1;
            while (HasInstanceGuid(candidate))
            {
                byte[] copy = baseGuid.ToByteArray();
                int mixed = dup++;
                copy[12] = (byte)(copy[12] ^ (mixed & 0xFF));
                copy[13] = (byte)(copy[13] ^ ((mixed >> 8) & 0xFF));
                candidate = new Guid(copy);
            }
            return candidate;
        }

        private void ScanAndUpdateDevices()
        {
            bool changed = ScanSteamInputDevices();

            Sdl3.SDL_UpdateGamepads();

            int count = 0;
            IntPtr listPtr = Sdl3.SDL_GetJoysticks(out count);
            var activeIds = new HashSet<uint>();
            var orderedIds = new List<uint>(Math.Max(0, count));

            if (listPtr != IntPtr.Zero)
            {
                try
                {
                    for (int i = 0; i < count; i++)
                    {
                        uint id = unchecked((uint)Marshal.ReadInt32(listPtr, i * 4));
                        activeIds.Add(id);
                        orderedIds.Add(id);
                    }
                }
                finally
                {
                    Sdl3.SDL_free(listPtr);
                }
            }

            // Prune ignored IDs that are no longer attached
            if (_ignoredIds.Count > 0)
            {
                var toRemove = new List<uint>();
                foreach (uint id in _ignoredIds)
                {
                    if (!activeIds.Contains(id)) toRemove.Add(id);
                }
                for (int i = 0; i < toRemove.Count; i++)
                {
                    _ignoredIds.Remove(toRemove[i]);
                }
            }

            // Disconnect pass
            for (int i = _joysticks.Count - 1; i >= 0; i--)
            {
                Sdl3Joystick joy = _joysticks[i];
                if (joy.IsSteamNative) continue;
                if (!activeIds.Contains(joy.SdlInstanceId) || !joy.IsConnected())
                {
                    _joysticks.RemoveAt(i);
                    ControllerDisconnectedEventArgs args = joy.ToControllerDisconnectedEventArgs();
                    joy.Dispose();
                    changed = true;
                    if (_DeviceDisconnectedEvent != null)
                    {
                        _DeviceDisconnectedEvent(args);
                    }
                }
            }

            // Dynamic Steam Virtual Gamepad hot-update pass
            for (int i = _joysticks.Count - 1; i >= 0; i--)
            {
                Sdl3Joystick joy = _joysticks[i];
                if (joy.IsSteamNative || !joy.IsGamepad || !activeIds.Contains(joy.SdlInstanceId))
                {
                    continue;
                }

                ulong currentHandle = Sdl3.SDL_GetGamepadSteamHandle(joy.Handle);
                if (currentHandle == 0 && joy.IsSteamVirtual)
                {
                    int pIdx = Sdl3.SDL_GetGamepadPlayerIndex(joy.Handle);
                    if (pIdx >= 0)
                    {
                        currentHandle = SteamInputBridge.TryGetControllerForGamepadIndex(pIdx);
                    }
                }

                if (currentHandle != 0)
                {
                    SteamInputBridge.EnsureInitialized();
                }

                if (currentHandle != joy.SteamHandle)
                {
                    joy.SetSteamHandle(currentHandle);
                }

                if (joy.IsSteamVirtual || currentHandle != 0)
                {
                    string rawName = Sdl3.ReadUtf8(Sdl3.SDL_GetGamepadName(joy.Handle));
                    ushort vid = Sdl3.SDL_GetGamepadVendor(joy.Handle);
                    ushort pid = Sdl3.SDL_GetGamepadProduct(joy.Handle);
                    int gtype = Sdl3.SDL_GetGamepadType(joy.Handle);
                    int rtype = Sdl3.SDL_GetRealGamepadType(joy.Handle);
                    int steamInputType = currentHandle != 0 ? SteamInputBridge.TryGetInputType(currentHandle) : -1;
                    string updatedName = ResolveCanonicalName(rawName, rtype, gtype, vid, pid, steamInputType);

                    if (!string.Equals(updatedName, joy.name, StringComparison.Ordinal) ||
                        (currentHandle != 0 && !joy.SupportsVibration))
                    {
                        _joysticks.RemoveAt(i);
                        ControllerDisconnectedEventArgs args = joy.ToControllerDisconnectedEventArgs();
                        joy.Dispose();
                        changed = true;
                        if (_DeviceDisconnectedEvent != null)
                        {
                            _DeviceDisconnectedEvent(args);
                        }
                    }
                }
            }

            // Connect pass
            for (int i = 0; i < orderedIds.Count; i++)
            {
                uint instanceId = orderedIds[i];
                if (_ignoredIds.Contains(instanceId) || FindBySdlId(instanceId) != null)
                {
                    continue;
                }

                Sdl3Joystick created = TryOpenDevice(instanceId);
                if (created != null)
                {
                    _joysticks.Add(created);
                    changed = true;
                    BridgedController bridged = created.ToBridgedController();
                    if (_DeviceConnectedEvent != null && bridged != null)
                    {
                        _DeviceConnectedEvent(bridged);
                    }
                }
            }

            if (changed)
            {
                _inputSource.RaiseDeviceChanged();
            }

            if (!_steamIgnoreOverridden && !_inFallbackReinit)
            {
                if (_joysticks.Count > 0)
                {
                    _steamVirtualMissingSinceUtc = null;
                }
                else if (ShouldTriggerBrokenSteamFallback())
                {
                    if (!_steamVirtualMissingSinceUtc.HasValue)
                    {
                        _steamVirtualMissingSinceUtc = DateTime.UtcNow;
                    }
                    else if ((DateTime.UtcNow - _steamVirtualMissingSinceUtc.Value).TotalSeconds >= SteamVirtualFallbackGraceSeconds)
                    {
                        FallbackFromBrokenSteamVirtualGamepad();
                    }
                }
                else
                {
                    _steamVirtualMissingSinceUtc = null;
                }
            }
        }

        private Sdl3Joystick FindBySdlId(uint instanceId)
        {
            for (int i = 0; i < _joysticks.Count; i++)
            {
                if (!_joysticks[i].IsSteamNative && _joysticks[i].SdlInstanceId == instanceId) return _joysticks[i];
            }
            return null;
        }

        internal static bool IsSteamVirtualGamepadContext(ushort vid, ushort pid, ulong steamHandle)
        {
            if (steamHandle != 0) return true;
            if (vid == 0x28de && pid == 0x11ff) return true;
            if (vid == 0x045e && pid == 0x028e)
            {
                if (!string.IsNullOrEmpty(Sdl3.GetHintString("SteamVirtualGamepadInfo")) ||
                    Sdl3.GetHintString("SDL_GAMECONTROLLER_ALLOW_STEAM_VIRTUAL_GAMEPAD") == "1")
                {
                    return true;
                }
            }
            return false;
        }

        private Sdl3Joystick TryOpenDevice(uint instanceId)
        {
            bool isGamepad = Sdl3.SDL_IsGamepad(instanceId);
            IntPtr handle = IntPtr.Zero;
            string rawName = string.Empty;
            ushort vid = 0;
            ushort pid = 0;
            int gtype = Sdl3.SDL_GAMEPAD_TYPE_UNKNOWN;
            int rtype = Sdl3.SDL_GAMEPAD_TYPE_UNKNOWN;
            bool supportsRumble = false;
            ulong steamHandle = 0;
            int steamInputType = -1;
            bool isSteamVirtual = false;

            if (isGamepad)
            {
                handle = Sdl3.SDL_OpenGamepad(instanceId);
                if (handle == IntPtr.Zero) return null;

                rawName = Sdl3.ReadUtf8(Sdl3.SDL_GetGamepadName(handle));
                vid = Sdl3.SDL_GetGamepadVendor(handle);
                pid = Sdl3.SDL_GetGamepadProduct(handle);
                gtype = Sdl3.SDL_GetGamepadType(handle);
                rtype = Sdl3.SDL_GetRealGamepadType(handle);
                uint props = Sdl3.SDL_GetGamepadProperties(handle);
                supportsRumble = props != 0 && Sdl3.SDL_GetBooleanProperty(props, Sdl3.SDL_PROP_JOYSTICK_CAP_RUMBLE_BOOLEAN, false);

                steamHandle = Sdl3.SDL_GetGamepadSteamHandle(handle);
                if (steamHandle == 0 && IsSteamVirtualGamepadContext(vid, pid, 0))
                {
                    int pIdx = Sdl3.SDL_GetGamepadPlayerIndex(handle);
                    if (pIdx >= 0)
                    {
                        steamHandle = SteamInputBridge.TryGetControllerForGamepadIndex(pIdx);
                    }
                }
                isSteamVirtual = IsSteamVirtualGamepadContext(vid, pid, steamHandle);
                if (isSteamVirtual && ((steamHandle != 0 && FindSteamNativeByHandle(steamHandle) != null) || HasAnySteamNative()))
                {
                    Sdl3.SDL_CloseGamepad(handle);
                    return null;
                }
                if (steamHandle != 0)
                {
                    if (!SteamInputNative.IsInitialized)
                    {
                        SteamInputBridge.EnsureInitialized();
                    }
                    steamInputType = SteamInputBridge.TryGetInputType(steamHandle);
                }
                supportsRumble = supportsRumble || steamHandle != 0 || isSteamVirtual;
            }
            else
            {
                handle = Sdl3.SDL_OpenJoystick(instanceId);
                if (handle == IntPtr.Zero) return null;

                vid = Sdl3.SDL_GetJoystickVendor(handle);
                pid = Sdl3.SDL_GetJoystickProduct(handle);
                if (!_steamIgnoreOverridden && DeviceIgnoreFilter.IsIgnored(vid, pid))
                {
                    Sdl3.SDL_CloseJoystick(handle);
                    _ignoredIds.Add(instanceId);
                    return null;
                }

                int axes = Sdl3.SDL_GetNumJoystickAxes(handle);
                int buttons = Sdl3.SDL_GetNumJoystickButtons(handle);
                if (axes < 2 || buttons < 4)
                {
                    Sdl3.SDL_CloseJoystick(handle);
                    _ignoredIds.Add(instanceId);
                    return null;
                }

                rawName = Sdl3.ReadUtf8(Sdl3.SDL_GetJoystickName(handle));
                uint props = Sdl3.SDL_GetJoystickProperties(handle);
                supportsRumble = props != 0 && Sdl3.SDL_GetBooleanProperty(props, Sdl3.SDL_PROP_JOYSTICK_CAP_RUMBLE_BOOLEAN, false);
            }

            string canonicalName = ResolveCanonicalName(rawName, rtype, gtype, vid, pid, steamInputType);
            Guid instanceGuid = BuildUniqueInstanceGuid(instanceId, vid, pid);

            var hwInfo = new BridgedControllerHWInfo();
            hwInfo.inputManagerSource = InputSource.SDL2;
            hwInfo.inputSource = InputSource.SDL2;
            hwInfo.deviceType = (ControlDeviceType)3;
            hwInfo.hardwareIdentifier = string.Format("SDL3_{0:X4}_{1:X4}_{2}", vid, pid, instanceId);
            hwInfo.hardwareAxisCount = Sdl3Joystick.AxisCount;
            hwInfo.hardwareButtonCount = Sdl3Joystick.ButtonCount;
            hwInfo.hardwareHatCount = 0;
            hwInfo.hw_productName = string.IsNullOrEmpty(rawName) ? canonicalName : rawName;
            hwInfo.hw_systemDeviceName = hwInfo.hw_productName;
            hwInfo.hw_vendorId = vid;
            hwInfo.hw_productId = pid;
            hwInfo.hw_pidVid = new PidVid(pid, vid);
            hwInfo.hw_deviceGuid = instanceGuid;
            hwInfo.hw_supportsVibration = supportsRumble;
            hwInfo.hw_localVibrationMotorCount = supportsRumble ? 2 : 0;
            hwInfo.hw_isSDL2Gamepad = true;

            HardwareJoystickMap_InputManager map = _getHardwareJoystickMap != null
                ? _getHardwareJoystickMap(hwInfo)
                : null;

            if (map == null)
            {
                LogError("Rewired_OSX (SDL3): No hardware map returned for '" + canonicalName + "' (StandardizedGamepad missing?).");
                if (isGamepad) Sdl3.SDL_CloseGamepad(handle);
                else Sdl3.SDL_CloseJoystick(handle);
                return null;
            }

            map.controllerName = canonicalName;

            int rewiredId = _getNewJoystickId != null ? _getNewJoystickId() : _nextInputManagerId;
            int imId = _nextInputManagerId++;

            return new Sdl3Joystick(
                rewiredId,
                imId,
                instanceId,
                handle,
                isGamepad,
                canonicalName,
                hwInfo,
                instanceGuid,
                map,
                steamHandle,
                isSteamVirtual
            );
        }

        private Guid BuildUniqueInstanceGuid(uint instanceId, ushort vid, ushort pid)
        {
            Guid baseGuid;
            try
            {
                baseGuid = Sdl3.SDL_GetJoystickGUIDForID(instanceId).ToSystemGuid();
            }
            catch
            {
                baseGuid = Guid.Empty;
            }

            if (baseGuid == Guid.Empty)
            {
                byte[] fallback = new byte[16];
                fallback[0] = (byte)(vid & 0xFF);
                fallback[1] = (byte)((vid >> 8) & 0xFF);
                fallback[2] = (byte)(pid & 0xFF);
                fallback[3] = (byte)((pid >> 8) & 0xFF);
                fallback[4] = (byte)(instanceId & 0xFF);
                fallback[5] = (byte)((instanceId >> 8) & 0xFF);
                baseGuid = new Guid(fallback);
            }

            Guid candidate = baseGuid;
            int dup = 1;
            while (HasInstanceGuid(candidate))
            {
                byte[] bytes = baseGuid.ToByteArray();
                int mixed = dup++;
                bytes[12] = (byte)(bytes[12] ^ (mixed & 0xFF));
                bytes[13] = (byte)(bytes[13] ^ ((mixed >> 8) & 0xFF));
                bytes[14] = (byte)(bytes[14] ^ 0xA5);
                bytes[15] = (byte)(bytes[15] ^ 0x5A);
                candidate = new Guid(bytes);
            }
            return candidate;
        }

        private bool HasInstanceGuid(Guid g)
        {
            for (int i = 0; i < _joysticks.Count; i++)
            {
                if (_joysticks[i].instanceGuid == g) return true;
            }
            return false;
        }

        internal static string ResolveCanonicalName(string rawName, int rtype, int gtype, ushort vid, ushort pid)
        {
            return ResolveCanonicalName(rawName, rtype, gtype, vid, pid, -1);
        }

        internal static string ResolveCanonicalName(string rawName, int rtype, int gtype, ushort vid, ushort pid, int steamInputType)
        {
            bool isPs4OrPs5 = gtype == Sdl3.SDL_GAMEPAD_TYPE_PS4 || gtype == Sdl3.SDL_GAMEPAD_TYPE_PS5 ||
                              steamInputType == 5 /* k_ESteamInputType_PS4Controller */ ||
                              steamInputType == 13 /* k_ESteamInputType_PS5Controller */ ||
                              rtype == Sdl3.SDL_GAMEPAD_TYPE_PS4 || rtype == Sdl3.SDL_GAMEPAD_TYPE_PS5 ||
                              (vid == 0x054c && (pid == 0x05c4 || pid == 0x09cc || pid == 0x0ba0 || pid == 0x0ce6 || pid == 0x0df2));
            if (isPs4OrPs5)
            {
                return "Sony DualShock 4";
            }

            bool isPs3 = gtype == Sdl3.SDL_GAMEPAD_TYPE_PS3 ||
                         steamInputType == 12 /* k_ESteamInputType_PS3Controller */ ||
                         rtype == Sdl3.SDL_GAMEPAD_TYPE_PS3 ||
                         (vid == 0x054c && pid == 0x0268);
            if (isPs3)
            {
                return "Sony DualShock 3";
            }

            bool isXboxOneOrSeriesOrSteam = gtype == Sdl3.SDL_GAMEPAD_TYPE_XBOXONE || gtype == Sdl3.SDL_GAMEPAD_TYPE_STEAM ||
                                            steamInputType == 3 /* k_ESteamInputType_XBoxOneController */ ||
                                            steamInputType == 1 /* k_ESteamInputType_SteamController */ ||
                                            steamInputType == 14 /* k_ESteamInputType_SteamDeckController */ ||
                                            steamInputType == 16 /* k_ESteamInputType_SteamController2026 */ ||
                                            rtype == Sdl3.SDL_GAMEPAD_TYPE_XBOXONE || rtype == Sdl3.SDL_GAMEPAD_TYPE_STEAM ||
                                            (vid == 0x045e && (
                                                pid == 0x02d1 || pid == 0x02dd || pid == 0x02e0 || pid == 0x02e3 ||
                                                pid == 0x02ea || pid == 0x02fd || pid == 0x0b00 || pid == 0x0b05 ||
                                                pid == 0x0b12 || pid == 0x0b13 || pid == 0x0b20 || pid == 0x0b22)) ||
                                            (vid == 0x28de && (pid == 0x1102 || pid == 0x1142 || pid == 0x1205 || pid == 0x11ff));
            if (isXboxOneOrSeriesOrSteam)
            {
                return "Xbox One Controller";
            }

            bool isXbox360 = gtype == Sdl3.SDL_GAMEPAD_TYPE_XBOX360 ||
                             steamInputType == 2 /* k_ESteamInputType_XBox360Controller */ ||
                             rtype == Sdl3.SDL_GAMEPAD_TYPE_XBOX360 ||
                             (vid == 0x045e && (pid == 0x028e || pid == 0x028f || pid == 0x02a1 || pid == 0x0719));
            if (isXbox360)
            {
                return "Xbox 360 Controller";
            }

            if (!string.IsNullOrEmpty(rawName))
            {
                string cleaned = Regex.Replace(rawName, @"\s+", " ").Trim();
                if (!string.IsNullOrEmpty(cleaned))
                {
                    return cleaned;
                }
            }

            return "Generic Gamepad";
        }

        private static string ResolveGameControllerDbPath()
        {
            try
            {
                string dataPath = Application.dataPath;
                if (!string.IsNullOrEmpty(dataPath))
                {
                    string candidate = Path.GetFullPath(Path.Combine(dataPath, "../gamecontrollerdb.txt"));
                    if (File.Exists(candidate)) return candidate;
                }
            }
            catch
            {
                // Standalone test environment without Unity runtime
            }

            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                if (!string.IsNullOrEmpty(baseDir))
                {
                    string c1 = Path.GetFullPath(Path.Combine(baseDir, "../Resources/gamecontrollerdb.txt"));
                    if (File.Exists(c1)) return c1;
                    string c2 = Path.GetFullPath(Path.Combine(baseDir, "gamecontrollerdb.txt"));
                    if (File.Exists(c2)) return c2;
                }
            }
            catch { }

            return null;
        }

        private static void LogError(string message)
        {
            try { Debug.LogError(message); } catch { Console.Error.WriteLine(message); }
        }

        private static void LogWarning(string message)
        {
            try { Debug.LogWarning(message); } catch { Console.Error.WriteLine(message); }
        }
    }

    internal sealed class Sdl3Joystick : IInputManagerJoystick, IInputManagerJoystickPublic, IDisposable
    {
        internal const int AxisCount = 6;
        internal const int ButtonCount = 15;

        private readonly int _rewiredId;
        private readonly int _inputManagerId;
        private readonly uint _sdlInstanceId;
        private IntPtr _handle;
        private readonly bool _isGamepad;
        private readonly string _name;
        private readonly BridgedControllerHWInfo _hwInfo;
        private readonly Guid _instanceGuid;
        private readonly HardwareJoystickMap_InputManager _hardwareMap;
        private ulong _steamHandle;
        private readonly bool _isSteamVirtual;
        private readonly bool _isSteamNative;

        private int _unityId = -1;
        private readonly float[] _axisValues = new float[AxisCount];
        private readonly bool[] _buttonValues = new bool[ButtonCount];
        private bool _hasReceivedInput;
        private float _lowMotor;
        private float _highMotor;
        private DateTime _lastRumbleRefreshUtc = DateTime.MinValue;
        private bool _disposed;

        public Sdl3Joystick(
            int rewiredId,
            int inputManagerId,
            uint sdlInstanceId,
            IntPtr handle,
            bool isGamepad,
            string name,
            BridgedControllerHWInfo hwInfo,
            Guid instanceGuid,
            HardwareJoystickMap_InputManager hardwareMap,
            ulong steamHandle,
            bool isSteamVirtual)
            : this(rewiredId, inputManagerId, sdlInstanceId, handle, isGamepad, name, hwInfo, instanceGuid, hardwareMap, steamHandle, isSteamVirtual, false)
        {
        }

        private Sdl3Joystick(
            int rewiredId,
            int inputManagerId,
            uint sdlInstanceId,
            IntPtr handle,
            bool isGamepad,
            string name,
            BridgedControllerHWInfo hwInfo,
            Guid instanceGuid,
            HardwareJoystickMap_InputManager hardwareMap,
            ulong steamHandle,
            bool isSteamVirtual,
            bool isSteamNative)
        {
            _rewiredId = rewiredId;
            _inputManagerId = inputManagerId;
            _sdlInstanceId = sdlInstanceId;
            _handle = handle;
            _isGamepad = isGamepad;
            _name = name;
            _hwInfo = hwInfo;
            _instanceGuid = instanceGuid;
            _hardwareMap = hardwareMap;
            _steamHandle = steamHandle;
            _isSteamVirtual = isSteamVirtual;
            _isSteamNative = isSteamNative;
        }

        internal static Sdl3Joystick CreateSteamInput(
            int rewiredId,
            int inputManagerId,
            ulong steamHandle,
            string name,
            BridgedControllerHWInfo hwInfo,
            Guid instanceGuid,
            HardwareJoystickMap_InputManager hardwareMap)
        {
            return new Sdl3Joystick(
                rewiredId,
                inputManagerId,
                0u,
                IntPtr.Zero,
                true,
                name,
                hwInfo,
                instanceGuid,
                hardwareMap,
                steamHandle,
                true,
                true
            );
        }

        public uint SdlInstanceId { get { return _sdlInstanceId; } }
        internal IntPtr Handle { get { return _handle; } }
        internal bool IsGamepad { get { return _isGamepad; } }
        internal bool IsSteamVirtual { get { return _isSteamVirtual; } }
        internal bool IsSteamNative { get { return _isSteamNative; } }
        internal ulong SteamHandle { get { return _steamHandle; } }
        internal bool SupportsVibration { get { return _hwInfo.hw_supportsVibration; } }

        internal void SetSteamHandle(ulong handle)
        {
            _steamHandle = handle;
        }
        public int rewiredId { get { return _rewiredId; } }
        public int inputManagerId { get { return _inputManagerId; } }
        public string name { get { return _name; } }
        public long? systemId { get { return _isSteamNative ? unchecked((long)_steamHandle) : (long)_sdlInstanceId; } }
        public int unityId { get { return _unityId; } }
        public Controller.Extension extension { get { return null; } }
        public Guid instanceGuid { get { return _instanceGuid; } }
        public Guid persistentGuid { get { return _instanceGuid; } }

        internal void SetUnityId(int id)
        {
            _unityId = id;
        }

        public bool IsConnected()
        {
            if (_disposed) return false;
            if (_isSteamNative) return true;
            if (_handle == IntPtr.Zero) return false;
            return _isGamepad ? Sdl3.SDL_GamepadConnected(_handle) : Sdl3.SDL_JoystickConnected(_handle);
        }

        private static bool ReadSteamDigital(ulong steamHandle, ulong actionHandle)
        {
            bool state, active;
            SteamInputNative.GetDigitalActionData(steamHandle, actionHandle, out state, out active);
            return active && state;
        }

        private static float Clamp(float v, float min, float max)
        {
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }

        public void Update()
        {
            if (_disposed) return;

            if (_isSteamNative)
            {
                if (SteamInputNative.IsInitialized && SteamInputNative.HasActionHandles)
                {
                    SteamAnalogActionData ls = SteamInputNative.GetAnalogActionData(_steamHandle, SteamInputNative.LeftStickHandle);
                    SteamAnalogActionData rs = SteamInputNative.GetAnalogActionData(_steamHandle, SteamInputNative.RightStickHandle);
                    SteamAnalogActionData lt = SteamInputNative.GetAnalogActionData(_steamHandle, SteamInputNative.LeftTriggerHandle);
                    SteamAnalogActionData rt = SteamInputNative.GetAnalogActionData(_steamHandle, SteamInputNative.RightTriggerHandle);

                    // Negate Y: Steam Input joystick_move is +Y up, whereas StandardizedGamepad.sdl2_OSX has invert=1 (expects SDL -Y up).
                    _axisValues[0] = ls.bActive != 0 ? Clamp(ls.x, -1f, 1f) : 0f;
                    _axisValues[1] = ls.bActive != 0 ? Clamp(-ls.y, -1f, 1f) : 0f;
                    _axisValues[2] = rs.bActive != 0 ? Clamp(rs.x, -1f, 1f) : 0f;
                    _axisValues[3] = rs.bActive != 0 ? Clamp(-rs.y, -1f, 1f) : 0f;
                    _axisValues[4] = lt.bActive != 0 ? Clamp(lt.x, 0f, 1f) : 0f;
                    _axisValues[5] = rt.bActive != 0 ? Clamp(rt.x, 0f, 1f) : 0f;

                    _buttonValues[0] = ReadSteamDigital(_steamHandle, SteamInputNative.SouthHandle);
                    _buttonValues[1] = ReadSteamDigital(_steamHandle, SteamInputNative.EastHandle);
                    _buttonValues[2] = ReadSteamDigital(_steamHandle, SteamInputNative.WestHandle);
                    _buttonValues[3] = ReadSteamDigital(_steamHandle, SteamInputNative.NorthHandle);
                    _buttonValues[4] = ReadSteamDigital(_steamHandle, SteamInputNative.LeftBumperHandle);
                    _buttonValues[5] = ReadSteamDigital(_steamHandle, SteamInputNative.RightBumperHandle);
                    _buttonValues[6] = ReadSteamDigital(_steamHandle, SteamInputNative.BackHandle);
                    _buttonValues[7] = ReadSteamDigital(_steamHandle, SteamInputNative.StartHandle);
                    _buttonValues[8] = false;
                    _buttonValues[9] = ReadSteamDigital(_steamHandle, SteamInputNative.LeftStickClickHandle);
                    _buttonValues[10] = ReadSteamDigital(_steamHandle, SteamInputNative.RightStickClickHandle);
                    _buttonValues[11] = ReadSteamDigital(_steamHandle, SteamInputNative.DPadUpHandle);
                    _buttonValues[12] = ReadSteamDigital(_steamHandle, SteamInputNative.DPadRightHandle);
                    _buttonValues[13] = ReadSteamDigital(_steamHandle, SteamInputNative.DPadDownHandle);
                    _buttonValues[14] = ReadSteamDigital(_steamHandle, SteamInputNative.DPadLeftHandle);
                }

                if (_lowMotor > 0f || _highMotor > 0f)
                {
                    DateTime now = DateTime.UtcNow;
                    if ((now - _lastRumbleRefreshUtc).TotalMilliseconds >= 150.0)
                    {
                        _lastRumbleRefreshUtc = now;
                        ushort low = (ushort)Math.Round(_lowMotor * 65535f);
                        ushort high = (ushort)Math.Round(_highMotor * 65535f);
                        SteamInputNative.TriggerVibration(_steamHandle, low, high);
                    }
                }
            }
            else
            {
                if (_handle == IntPtr.Zero) return;

                if (_isGamepad)
                {
                    // Do NOT invert Y-axis: StandardizedGamepad.sdl2_OSX already sets invert=1 on axes 1 and 3.
                    _axisValues[0] = NormalizeAxis(Sdl3.SDL_GetGamepadAxis(_handle, Sdl3.SDL_GAMEPAD_AXIS_LEFTX));
                    _axisValues[1] = NormalizeAxis(Sdl3.SDL_GetGamepadAxis(_handle, Sdl3.SDL_GAMEPAD_AXIS_LEFTY));
                    _axisValues[2] = NormalizeAxis(Sdl3.SDL_GetGamepadAxis(_handle, Sdl3.SDL_GAMEPAD_AXIS_RIGHTX));
                    _axisValues[3] = NormalizeAxis(Sdl3.SDL_GetGamepadAxis(_handle, Sdl3.SDL_GAMEPAD_AXIS_RIGHTY));
                    _axisValues[4] = NormalizeTrigger(Sdl3.SDL_GetGamepadAxis(_handle, Sdl3.SDL_GAMEPAD_AXIS_LEFT_TRIGGER));
                    _axisValues[5] = NormalizeTrigger(Sdl3.SDL_GetGamepadAxis(_handle, Sdl3.SDL_GAMEPAD_AXIS_RIGHT_TRIGGER));

                    _buttonValues[0] = Sdl3.SDL_GetGamepadButton(_handle, Sdl3.SDL_GAMEPAD_BUTTON_SOUTH);
                    _buttonValues[1] = Sdl3.SDL_GetGamepadButton(_handle, Sdl3.SDL_GAMEPAD_BUTTON_EAST);
                    _buttonValues[2] = Sdl3.SDL_GetGamepadButton(_handle, Sdl3.SDL_GAMEPAD_BUTTON_WEST);
                    _buttonValues[3] = Sdl3.SDL_GetGamepadButton(_handle, Sdl3.SDL_GAMEPAD_BUTTON_NORTH);
                    _buttonValues[4] = Sdl3.SDL_GetGamepadButton(_handle, Sdl3.SDL_GAMEPAD_BUTTON_LEFT_SHOULDER);
                    _buttonValues[5] = Sdl3.SDL_GetGamepadButton(_handle, Sdl3.SDL_GAMEPAD_BUTTON_RIGHT_SHOULDER);
                    _buttonValues[6] = Sdl3.SDL_GetGamepadButton(_handle, Sdl3.SDL_GAMEPAD_BUTTON_BACK) ||
                                       Sdl3.SDL_GetGamepadButton(_handle, Sdl3.SDL_GAMEPAD_BUTTON_TOUCHPAD);
                    _buttonValues[7] = Sdl3.SDL_GetGamepadButton(_handle, Sdl3.SDL_GAMEPAD_BUTTON_START);
                    _buttonValues[8] = Sdl3.SDL_GetGamepadButton(_handle, Sdl3.SDL_GAMEPAD_BUTTON_GUIDE);
                    _buttonValues[9] = Sdl3.SDL_GetGamepadButton(_handle, Sdl3.SDL_GAMEPAD_BUTTON_LEFT_STICK);
                    _buttonValues[10] = Sdl3.SDL_GetGamepadButton(_handle, Sdl3.SDL_GAMEPAD_BUTTON_RIGHT_STICK);
                    _buttonValues[11] = Sdl3.SDL_GetGamepadButton(_handle, Sdl3.SDL_GAMEPAD_BUTTON_DPAD_UP);
                    _buttonValues[12] = Sdl3.SDL_GetGamepadButton(_handle, Sdl3.SDL_GAMEPAD_BUTTON_DPAD_RIGHT);
                    _buttonValues[13] = Sdl3.SDL_GetGamepadButton(_handle, Sdl3.SDL_GAMEPAD_BUTTON_DPAD_DOWN);
                    _buttonValues[14] = Sdl3.SDL_GetGamepadButton(_handle, Sdl3.SDL_GAMEPAD_BUTTON_DPAD_LEFT);
                }
                else
                {
                    int numAxes = Sdl3.SDL_GetNumJoystickAxes(_handle);
                    int numButtons = Sdl3.SDL_GetNumJoystickButtons(_handle);
                    int numHats = Sdl3.SDL_GetNumJoystickHats(_handle);

                    _axisValues[0] = numAxes > 0 ? NormalizeAxis(Sdl3.SDL_GetJoystickAxis(_handle, 0)) : 0f;
                    _axisValues[1] = numAxes > 1 ? NormalizeAxis(Sdl3.SDL_GetJoystickAxis(_handle, 1)) : 0f;
                    _axisValues[2] = numAxes > 2 ? NormalizeAxis(Sdl3.SDL_GetJoystickAxis(_handle, 2)) : 0f;
                    _axisValues[3] = numAxes > 3 ? NormalizeAxis(Sdl3.SDL_GetJoystickAxis(_handle, 3)) : 0f;
                    _axisValues[4] = numAxes > 4
                        ? NormalizeFullAxisToTrigger(Sdl3.SDL_GetJoystickAxis(_handle, 4))
                        : (numButtons > 6 && Sdl3.SDL_GetJoystickButton(_handle, 6) ? 1f : 0f);
                    _axisValues[5] = numAxes > 5
                        ? NormalizeFullAxisToTrigger(Sdl3.SDL_GetJoystickAxis(_handle, 5))
                        : (numButtons > 7 && Sdl3.SDL_GetJoystickButton(_handle, 7) ? 1f : 0f);

                    _buttonValues[0] = numButtons > 0 && Sdl3.SDL_GetJoystickButton(_handle, 0);
                    _buttonValues[1] = numButtons > 1 && Sdl3.SDL_GetJoystickButton(_handle, 1);
                    _buttonValues[2] = numButtons > 2 && Sdl3.SDL_GetJoystickButton(_handle, 2);
                    _buttonValues[3] = numButtons > 3 && Sdl3.SDL_GetJoystickButton(_handle, 3);
                    _buttonValues[4] = numButtons > 4 && Sdl3.SDL_GetJoystickButton(_handle, 4);
                    _buttonValues[5] = numButtons > 5 && Sdl3.SDL_GetJoystickButton(_handle, 5);
                    if (numButtons >= 10)
                    {
                        _buttonValues[6] = Sdl3.SDL_GetJoystickButton(_handle, 8);
                        _buttonValues[7] = Sdl3.SDL_GetJoystickButton(_handle, 9);
                    }
                    else
                    {
                        _buttonValues[6] = numButtons > 6 && Sdl3.SDL_GetJoystickButton(_handle, 6);
                        _buttonValues[7] = numButtons > 7 && Sdl3.SDL_GetJoystickButton(_handle, 7);
                    }
                    _buttonValues[8] = numButtons > 12 && Sdl3.SDL_GetJoystickButton(_handle, 12);
                    _buttonValues[9] = numButtons > 10 && Sdl3.SDL_GetJoystickButton(_handle, 10);
                    _buttonValues[10] = numButtons > 11 && Sdl3.SDL_GetJoystickButton(_handle, 11);

                    byte hat = numHats > 0 ? Sdl3.SDL_GetJoystickHat(_handle, 0) : (byte)0;
                    _buttonValues[11] = (hat & Sdl3.SDL_HAT_UP) != 0;
                    _buttonValues[12] = (hat & Sdl3.SDL_HAT_RIGHT) != 0;
                    _buttonValues[13] = (hat & Sdl3.SDL_HAT_DOWN) != 0;
                    _buttonValues[14] = (hat & Sdl3.SDL_HAT_LEFT) != 0;
                }
            }

            if (!_hasReceivedInput)
            {
                for (int i = 0; i < ButtonCount; i++)
                {
                    if (_buttonValues[i])
                    {
                        _hasReceivedInput = true;
                        break;
                    }
                }
                if (!_hasReceivedInput)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        if (Math.Abs(_axisValues[i]) > 0.2f)
                        {
                            _hasReceivedInput = true;
                            break;
                        }
                    }
                }
                if (!_hasReceivedInput && (_axisValues[4] > 0.1f || _axisValues[5] > 0.1f))
                {
                    _hasReceivedInput = true;
                }
            }
        }

        public void FillData(ControllerDataUpdater dataUpdater)
        {
            if (dataUpdater == null) return;

            int aCount = Math.Min(AxisCount, dataUpdater.axisValues != null ? dataUpdater.axisValues.Length : 0);
            for (int i = 0; i < aCount; i++)
            {
                dataUpdater.axisValues[i] = _axisValues[i];
            }

            int bCount = Math.Min(ButtonCount, dataUpdater.buttonValues != null ? dataUpdater.buttonValues.Length : 0);
            for (int i = 0; i < bCount; i++)
            {
                dataUpdater.buttonValues[i] = _buttonValues[i];
            }

            if (_hasReceivedInput && !dataUpdater.hasReceivedInput)
            {
                dataUpdater.hasReceivedInput = true;
            }
        }

        public BridgedController ToBridgedController()
        {
            var bc = new BridgedController();
            bc.inputManagerSource = _hwInfo.inputManagerSource;
            bc.inputSource = _hwInfo.inputSource;
            bc.deviceType = _hwInfo.deviceType;
            bc.hardwareIdentifier = _hwInfo.hardwareIdentifier;
            bc.hardwareAxisCount = _hwInfo.hardwareAxisCount;
            bc.hardwareButtonCount = _hwInfo.hardwareButtonCount;
            bc.hardwareHatCount = _hwInfo.hardwareHatCount;
            bc.hw_productName = _hwInfo.hw_productName;
            bc.hw_systemDeviceName = _hwInfo.hw_systemDeviceName;
            bc.hw_vendorId = _hwInfo.hw_vendorId;
            bc.hw_productId = _hwInfo.hw_productId;
            bc.hw_pidVid = _hwInfo.hw_pidVid;
            bc.hw_deviceGuid = _hwInfo.hw_deviceGuid;
            bc.hw_supportsVibration = _hwInfo.hw_supportsVibration;
            bc.hw_localVibrationMotorCount = _hwInfo.hw_localVibrationMotorCount;
            bc.hw_isSDL2Gamepad = _hwInfo.hw_isSDL2Gamepad;

            bc.sourceJoystick = this;
            bc.gameHardwareMap = _hardwareMap.ToGameHardwareControllerMap();
            bc.controllerTypeGuid = _hardwareMap.hardwareMapIdentifier.guid;
            bc.controllerExtension = null;
            bc.instanceName = _name;
            bc.productName = _hwInfo.hw_productName;
            bc.axisCount = _hardwareMap.axisCount;
            bc.buttonCount = _hardwareMap.buttonCount;
            bc.unknownControllerHats = null;
            return bc;
        }

        public ControllerDisconnectedEventArgs ToControllerDisconnectedEventArgs()
        {
            return new ControllerDisconnectedEventArgs(_rewiredId);
        }

        public void SetVibration(float amount, int motorIndex)
        {
            if (_disposed || !_hwInfo.hw_supportsVibration) return;
            if (!_isSteamNative && _handle == IntPtr.Zero) return;

            float clamped = amount < 0f ? 0f : (amount > 1f ? 1f : amount);
            if (motorIndex == 0) _lowMotor = clamped;
            else if (motorIndex == 1) _highMotor = clamped;
            else return;

            ApplyRumble();
        }

        public void StopVibration()
        {
            if (_disposed) return;

            _lowMotor = 0f;
            _highMotor = 0f;
            if (_isSteamNative)
            {
                SteamInputNative.TriggerVibration(_steamHandle, 0, 0);
                return;
            }
            if (_handle == IntPtr.Zero) return;
            if (_steamHandle != 0 && SteamInputBridge.TryTriggerVibration(_steamHandle, 0, 0))
            {
                return;
            }
            if (_hwInfo.hw_supportsVibration)
            {
                if (_isGamepad) Sdl3.SDL_RumbleGamepad(_handle, 0, 0, 0);
                else Sdl3.SDL_RumbleJoystick(_handle, 0, 0, 0);
            }
        }

        private void ApplyRumble()
        {
            ushort low = (ushort)Math.Round(_lowMotor * 65535f);
            ushort high = (ushort)Math.Round(_highMotor * 65535f);
            _lastRumbleRefreshUtc = DateTime.UtcNow;
            if (_isSteamNative)
            {
                SteamInputNative.TriggerVibration(_steamHandle, low, high);
                return;
            }
            if (_steamHandle != 0 && SteamInputBridge.TryTriggerVibration(_steamHandle, low, high))
            {
                return;
            }
            uint duration = (low == 0 && high == 0) ? 0u : 60000u;

            if (_isGamepad) Sdl3.SDL_RumbleGamepad(_handle, low, high, duration);
            else Sdl3.SDL_RumbleJoystick(_handle, low, high, duration);
        }

        private static float NormalizeAxis(short v)
        {
            if (v < 0)
            {
                float f = v / 32768f;
                return f < -1f ? -1f : f;
            }
            return v / 32767f;
        }

        private static float NormalizeTrigger(short v)
        {
            if (v <= 0) return 0f;
            float f = v / 32767f;
            return f > 1f ? 1f : f;
        }

        private static float NormalizeFullAxisToTrigger(short v)
        {
            float f = (v + 32768f) / 65535f;
            if (f < 0f) return 0f;
            if (f > 1f) return 1f;
            return f;
        }

        public void Dispose()
        {
            if (_disposed) return;
            StopVibration();
            _disposed = true;

            if (_handle != IntPtr.Zero)
            {
                if (_isGamepad) Sdl3.SDL_CloseGamepad(_handle);
                else Sdl3.SDL_CloseJoystick(_handle);
                _handle = IntPtr.Zero;
            }
        }
    }
}
