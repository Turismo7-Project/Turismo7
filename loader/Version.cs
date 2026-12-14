// SPDX-License-Identifier: GPL-2.0-only
// FEAT-RT-170: central product identity. Value is the numeric Windows assembly version.
[assembly: System.Reflection.AssemblyVersion(RyGT.LauncherVersion.Value)]
[assembly: System.Reflection.AssemblyFileVersion(RyGT.LauncherVersion.Value)]
[assembly: System.Reflection.AssemblyInformationalVersion(RyGT.LauncherVersion.Semantic)]
[assembly: System.Reflection.AssemblyProduct(RyGT.LauncherVersion.Product)]
[assembly: System.Reflection.AssemblyTitle(RyGT.LauncherVersion.Product)]
[assembly: System.Reflection.AssemblyCompany(RyGT.LauncherVersion.Product)]

namespace RyGT
{
    static class LauncherVersion
    {
        public const string Product = "Turismo7";
        public const string Value = "1.0.0";
        public const string Prerelease = "rc.1";
        public const string Semantic = Value + "-" + Prerelease;
        public const string Banner = Product + " " + Semantic;
    }
}
