using System;
using System.Reflection;

[assembly: AssemblyProduct("OrbitAtlas")]
[assembly: AssemblyVersion("1.3.13.0")]
[assembly: AssemblyFileVersion("1.3.13.0")]
[assembly: AssemblyInformationalVersion("v1.3.13")]

namespace Orbit {
internal static class ReleaseInfo {
    public static readonly Version Current=typeof(ReleaseInfo).Assembly.GetName().Version;
    public static readonly string Tag="v"+Current.ToString(3);
    public const string Releases="https://github.com/StarlitPupils/OrbitAtlas/releases";
    public const string LatestApi="https://api.github.com/repos/StarlitPupils/OrbitAtlas/releases/latest";
    // Keep the legacy lock so two versions cannot write the same library.
    public const string DesktopMutex=@"Local\SCIpower.Orbit.Desktop";
    public const string SetupMutex=@"Local\OrbitAtlas.Orbit.Setup";
}
}
