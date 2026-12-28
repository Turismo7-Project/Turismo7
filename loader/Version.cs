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
        // Shader preparation test.
        public const string Value = "2.2.2";
        public const string Semantic = Value + "-rc.3-catalog";
        public const string Banner = Product + " " + Semantic;
    }
}
