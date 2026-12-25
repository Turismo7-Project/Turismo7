// SPDX-License-Identifier: GPL-2.0-only
// FEAT-RT-170: central product identity. Value is the numeric Windows assembly version.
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
        // FEAT-RT-270: Turismo7 2.0
        public const string Value = "2.1.1";
        // PERF-SGT-497: RC.4 includes the updated GT7/GT Sport PGO profile and upstream run fixes.
        public const string Prerelease = "rc.4";
        public const string Semantic = Value + "-" + Prerelease;
        public const string Banner = Product + " " + Semantic;
    }
}

