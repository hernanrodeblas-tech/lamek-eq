using System.ComponentModel;
using System.Diagnostics;
using System.Security.AccessControl;
using System.Security.Principal;
using LamekEQ.Core.Apo;

namespace LamekEQ.App.Services;

/// <summary>
/// One-time hook-up with Equalizer APO: add our Include line to config.txt and let the current user
/// write our own sub-folder. Both live under Program Files, so this may need one UAC prompt.
/// Only our folder is opened up, for the current user only; config.txt itself is left as it was.
/// </summary>
public static class ApoSetup
{
    public const string Argument = "--setup-apo";

    /// <summary>Hooked up, writable, and no Include left from the app's former name (that one needs this setup to go).</summary>
    public static bool IsReady(ApoConfigWriter writer) => writer.IsIncluded() && !writer.HasLegacyInclude() && CanWrite(writer.OurDirectory);

    /// <summary>Tries without elevation first, then asks for UAC. Returns null on success, otherwise an error.</summary>
    public static string? Run(ApoConfigWriter writer)
    {
        try
        {
            writer.EnsureIncluded();
            if (CanWrite(writer.OurDirectory)) return null;
        }
        catch (UnauthorizedAccessException) { }

        var sid = WindowsIdentity.GetCurrent().User!.Value;
        var psi = new ProcessStartInfo(Environment.ProcessPath!)
        {
            UseShellExecute = true,
            Verb = "runas",
            ArgumentList = { Argument, writer.ConfigDirectory, sid },
        };
        try
        {
            using var p = Process.Start(psi)!;
            p.WaitForExit();
            return p.ExitCode == 0 && IsReady(writer) ? null : Localization.Loc.F("SetupFailed", p.ExitCode);
        }
        catch (Win32Exception e) when (e.NativeErrorCode == 1223)
        {
            return Localization.Loc.T("SetupCancelled");
        }
    }

    /// <summary>Entry point for the elevated helper process: <c>--setup-apo &lt;configDir&gt; &lt;userSid&gt;</c>.</summary>
    public static int RunElevated(string[] args)
    {
        try
        {
            var writer = new ApoConfigWriter(args[1]);
            writer.EnsureIncluded();
            var dir = new DirectoryInfo(writer.OurDirectory);
            var acl = dir.GetAccessControl();
            acl.AddAccessRule(new FileSystemAccessRule(
                new SecurityIdentifier(args[2]),
                FileSystemRights.Modify,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit,
                PropagationFlags.None,
                AccessControlType.Allow));
            dir.SetAccessControl(acl);
            return 0;
        }
        catch (Exception)
        {
            return 1;
        }
    }

    private static bool CanWrite(string directory)
    {
        try
        {
            Directory.CreateDirectory(directory);
            var probe = Path.Combine(directory, $".probe-{Guid.NewGuid():N}");
            File.WriteAllText(probe, "");
            File.Delete(probe);
            return true;
        }
        catch (Exception e) when (e is UnauthorizedAccessException or IOException)
        {
            return false;
        }
    }
}
