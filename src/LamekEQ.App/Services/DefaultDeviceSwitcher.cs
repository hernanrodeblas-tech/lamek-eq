using System.Runtime.InteropServices;

namespace LamekEQ.App.Services;

/// <summary>
/// Sets the Windows default output device. Windows has no public API for this; every sound switcher
/// (EarTrumpet, SoundSwitch…) uses the IPolicyConfig COM interface, stable since Windows 7.
/// </summary>
public static class DefaultDeviceSwitcher
{
    private const int ERoleConsole = 0, ERoleMultimedia = 1;

    /// <param name="deviceId">Full MMDevice id, e.g. "{0.0.0.00000000}.{guid}".</param>
    public static bool TrySetDefault(string deviceId)
    {
        try
        {
            var policy = (IPolicyConfig)new PolicyConfigClient();
            try
            {
                // Same as "Set as default device" in the Sound control panel (not the communications role).
                return policy.SetDefaultEndpoint(deviceId, ERoleConsole) >= 0
                       && policy.SetDefaultEndpoint(deviceId, ERoleMultimedia) >= 0;
            }
            finally { Marshal.ReleaseComObject(policy); }
        }
        catch (COMException) { return false; }
        catch (InvalidCastException) { return false; }
    }

    [ComImport, Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")]
    private class PolicyConfigClient;

    [ComImport, Guid("f8679f50-850a-41cf-9c72-430f290290c8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPolicyConfig
    {
        [PreserveSig] int GetMixFormat([MarshalAs(UnmanagedType.LPWStr)] string id, IntPtr format);
        [PreserveSig] int GetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string id, int isDefault, IntPtr format);
        [PreserveSig] int ResetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string id);
        [PreserveSig] int SetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string id, IntPtr endpointFormat, IntPtr mixFormat);
        [PreserveSig] int GetProcessingPeriod([MarshalAs(UnmanagedType.LPWStr)] string id, int isDefault, IntPtr defaultPeriod, IntPtr minPeriod);
        [PreserveSig] int SetProcessingPeriod([MarshalAs(UnmanagedType.LPWStr)] string id, IntPtr period);
        [PreserveSig] int GetShareMode([MarshalAs(UnmanagedType.LPWStr)] string id, IntPtr mode);
        [PreserveSig] int SetShareMode([MarshalAs(UnmanagedType.LPWStr)] string id, IntPtr mode);
        [PreserveSig] int GetPropertyValue([MarshalAs(UnmanagedType.LPWStr)] string id, IntPtr key, IntPtr value);
        [PreserveSig] int SetPropertyValue([MarshalAs(UnmanagedType.LPWStr)] string id, IntPtr key, IntPtr value);
        [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, int role);
        [PreserveSig] int SetEndpointVisibility([MarshalAs(UnmanagedType.LPWStr)] string id, int visible);
    }
}
