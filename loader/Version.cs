using System;
using System.Text.RegularExpressions;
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
        // FEAT-RT-297: new product generation.
        public const string Value = "1.0.0";
        // FEAT-RT-185: the first stable Turismo7 release uses the numeric version.
        public const string Semantic = Value;
        public const string Generation = "turismo7-relaunch";

        // FEAT-RT-297: allow repairs. Explicit rollback uses the transaction journal.
        internal static bool CanInstall(string current, string target)
        {
            const string stable = @"\A(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\z";
            Version from, to;
            return Regex.IsMatch(current ?? "", stable) && Regex.IsMatch(target ?? "", stable)
                && Version.TryParse(current, out from) && Version.TryParse(target, out to) && to >= from;
        }

        public const string Banner = Product + " " + Semantic;
    }
}
