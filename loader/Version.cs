[assembly: System.Reflection.AssemblyVersion(Turismo7.LauncherVersion.Value)]
[assembly: System.Reflection.AssemblyFileVersion(Turismo7.LauncherVersion.Value)]
[assembly: System.Reflection.AssemblyInformationalVersion(Turismo7.LauncherVersion.Semantic)]
[assembly: System.Reflection.AssemblyProduct(Turismo7.LauncherVersion.Product)]
[assembly: System.Reflection.AssemblyTitle(Turismo7.LauncherVersion.Product)]
[assembly: System.Reflection.AssemblyCompany(Turismo7.LauncherVersion.Product)]

namespace Turismo7
{
    static class LauncherVersion
    {
        public const string Product = "Turismo7";
        // FEAT-RT-318: Turismo7 2.2.0.
        public const string Value = "2.2.0";
        public const string Semantic = Value; // FIX-RT-320: stable release
        public const string Banner = Product + " " + Semantic;
    }
}
