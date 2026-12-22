// SPDX-License-Identifier: GPL-2.0-or-later
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Turismo7
{
    // FEAT-RT-186: verified local releases and recoverable program-file updates.
    static class ZipUpdater
    {
        const string Manifest = "Turismo7-BuildManifest.json", Sums = "SHA256SUMS.txt";
        const string Pending = "pending.json", Completed = "rollback.json";
        internal const string RecoveryExe = "Turismo7-Recovery.exe";
        const string InvalidPackage = "This is not a valid Turismo7 Windows release package.";
        static readonly string[] UserPaths = {
            "user/accounts", "user/savedata", "user/custom_configs", "user/input_config", "user/users.json",
            "launcher/profiles", "Turismo7-Launcher.ini", "RyGT-Launcher.ini",
            "CUSA24769.Turismo7.ini", "CUSA03220.Turismo7.ini", "CUSA24769.RyGT.ini",
            "CUSA03220.RyGT.ini", "RyGT.ini", "RyGT7.ini"
        };
        static readonly JavaScriptSerializer Json = new JavaScriptSerializer();
        static readonly Regex HashFormat = new Regex("^[0-9a-fA-F]{64}$");
        static readonly Regex ReleaseFolder = new Regex(@"^Turismo7-(\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?)-Windows-x64$");
        static readonly Regex DeviceName = new Regex(@"^(CON|PRN|AUX|NUL|CONIN\$|CONOUT\$|COM[0-9¹²³]|LPT[0-9¹²³])(?:\.|$)", RegexOptions.IgnoreCase);
        internal static string RestartPath;

        public sealed class Change
        {
            public string Path;
            public bool Existed;
            public bool Put;
        }

        public sealed class Record
        {
            public string From, To, Commit, UndoOf;
            public List<Change> Files;
        }

        static string Hash(Stream stream)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
        }

        static string HashFile(string file)
        {
            using (var stream = File.OpenRead(file)) return Hash(stream);
        }

        static string Relative(string value)
        {
            string path = value.Replace('\\', '/');
            foreach (string part in path.Split('/'))
                if (part.Length == 0 || part.Any(c => c < 32 || "<>:\"|?*".Contains(c)) ||
                    part.EndsWith(".") || part.EndsWith(" ") || DeviceName.IsMatch(part))
                    throw new InvalidDataException(InvalidPackage);
            return path;
        }

        static void RejectLink(string path)
        {
            FileAttributes attributes;
            try { attributes = File.GetAttributes(path); }
            catch (FileNotFoundException) { return; }
            catch (DirectoryNotFoundException) { return; }
            if ((attributes & FileAttributes.ReparsePoint) != 0)
                throw new IOException("An update path points to a link: " + path);
        }

        static string SafePath(string root, string relative)
        {
            RejectLink(root);
            string path = root;
            foreach (string part in Relative(relative).Split('/'))
            {
                path = Path.Combine(path, part);
                RejectLink(path);
            }
            return path;
        }

        static bool ProgramFile(string name)
        {
            if (name.Equals("dlss/Turismo7DLSS.dll", StringComparison.OrdinalIgnoreCase)) return true;
            if (Updater.IsProtected(name)) return false;
            string folder = name.Split('/')[0];
            if (name.Contains("/"))
                return new[] { "libs", "converter", "dlss", "launcher", "licenses", "patches", "server", "tools" }
                    .Contains(folder, StringComparer.OrdinalIgnoreCase);
            string extension = Path.GetExtension(name);
            return name.Equals(Updater.LauncherExe, StringComparison.OrdinalIgnoreCase)
                || new[] { ".txt", ".md", ".json", ".dll" }.Contains(extension, StringComparer.OrdinalIgnoreCase)
                || new[] { "LICENSE", "RELEASE-NOTES" }.Contains(name, StringComparer.OrdinalIgnoreCase);
        }

        static Record ReadRecord(string transaction, string name)
        {
            var record = Json.Deserialize<Record>(File.ReadAllText(SafePath(transaction, name)));
            if (record == null || record.Files == null ||
                record.Files.Any(f => f == null || !ProgramFile(Relative(f.Path))) ||
                record.Files.Select(f => f.Path).Distinct(StringComparer.OrdinalIgnoreCase).Count() != record.Files.Count)
                throw new InvalidDataException("The update record is invalid.");
            return record;
        }

        static string UpdateRoot(string root) { return SafePath(root, "update"); }

        static IEnumerable<string> Transactions(string root)
        {
            string updates = UpdateRoot(root);
            return Directory.Exists(updates) ? Directory.GetDirectories(updates, "zip-*") : new string[0];
        }

        static FileStream Lock(string root)
        {
            if (Updater.ManagedElsewhere) throw new InvalidOperationException(Updater.ManagedElsewhereText);
            Directory.CreateDirectory(UpdateRoot(root));
            return new FileStream(SafePath(root, "update/local-zip.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }

        static string NewTransaction(string root)
        {
            string path = SafePath(root, "update/zip-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(path);
            return path;
        }

        static void CopyUserPath(string sourceRoot, string backupRoot, string name)
        {
            string source = SafePath(sourceRoot, name);
            string destination = SafePath(backupRoot, name);
            if (File.Exists(source))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(destination));
                // FIX-RT-303: fail before Apply if the backup is incomplete or corrupt.
                using (var input = File.Open(source, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    using (var output = new FileStream(destination, FileMode.CreateNew, FileAccess.Write))
                    {
                        input.CopyTo(output);
                        output.Flush(true);
                    }
                    input.Position = 0;
                    if (Hash(input) != HashFile(destination))
                        throw new IOException("Player backup verification failed: " + name);
                }
            }
            else if (Directory.Exists(source))
            {
                foreach (var entry in Directory.GetFileSystemEntries(source))
                    CopyUserPath(sourceRoot, backupRoot, name + "/" + Path.GetFileName(entry));
            }
        }

        static void BackupUserData(string root, string transaction)
        {
            string backup = SafePath(transaction, "player-data");
            Directory.CreateDirectory(backup);
            foreach (string name in UserPaths) CopyUserPath(root, backup, name);
        }

        static Record VerifyAndUnpack(string zip, string checksum, string staging)
        {
            if (new FileInfo(checksum).Length > 4096) throw new InvalidDataException(InvalidPackage);
            string line = File.ReadAllLines(checksum).SingleOrDefault(l => !string.IsNullOrWhiteSpace(l)) ?? "";
            var match = Regex.Match(line.Trim(), @"^([0-9a-fA-F]{64})\s+\*?(.+)$");
            if (!match.Success || !string.Equals(match.Groups[2].Value, Path.GetFileName(zip), StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Select the SHA-256 file that belongs to this ZIP.");
            using (var stream = new FileStream(zip, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (!string.Equals(Hash(stream), match.Groups[1].Value, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("The ZIP doesn't match its SHA-256 checksum.");
                stream.Position = 0;
                using (var archive = new ZipArchive(stream, ZipArchiveMode.Read))
                {
                    var files = new Dictionary<string, ZipArchiveEntry>(StringComparer.OrdinalIgnoreCase);
                    string folder = null;
                    foreach (var entry in archive.Entries)
                    {
                        string path = Relative(entry.FullName.TrimEnd('/', '\\'));
                        int slash = path.IndexOf('/');
                        string top = slash < 0 ? path : path.Substring(0, slash);
                        if (folder == null) folder = top;
                        if (!string.Equals(folder, top, StringComparison.Ordinal) || !ReleaseFolder.IsMatch(top))
                            throw new InvalidDataException(InvalidPackage);
                        if (entry.Name.Length == 0) continue;
                        if (slash < 0 || files.ContainsKey(path.Substring(slash + 1)))
                            throw new InvalidDataException(InvalidPackage);
                        files.Add(path.Substring(slash + 1), entry);
                    }
                    if (!files.ContainsKey(Sums) || !files.ContainsKey(Manifest) ||
                        files[Sums].Length > 4 * 1024 * 1024 || files[Manifest].Length > 4 * 1024 * 1024)
                        throw new InvalidDataException(InvalidPackage);
                    var listed = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    using (var reader = new StreamReader(files[Sums].Open()))
                    {
                        while ((line = reader.ReadLine()) != null)
                        {
                            if (line.Length < 67 || line.Substring(64, 2) != "  " || !HashFormat.IsMatch(line.Substring(0, 64)))
                                throw new InvalidDataException(InvalidPackage);
                            string path = Relative(line.Substring(66));
                            if (listed.ContainsKey(path) || !files.ContainsKey(path) || path.Equals(Sums, StringComparison.OrdinalIgnoreCase))
                                throw new InvalidDataException(InvalidPackage);
                            listed.Add(path, line.Substring(0, 64));
                        }
                    }
                    if (listed.Count + 1 != files.Count ||
                        !new[] { Manifest, "BUILD_INFO.txt", Updater.LauncherExe, "libs/libSceVideoOut.prx", "libs/libkernel.prx",
                                 "patches/CUSA24769.xml" }.All(listed.ContainsKey))
                        throw new InvalidDataException(InvalidPackage);
                    using (var reader = new StreamReader(files[Manifest].Open()))
                    {
                        var info = Json.Deserialize<Dictionary<string, object>>(reader.ReadToEnd());
                        object version, commit, product, platform, flavor, generation;
                        // FEAT-RT-297: older packages can have higher version numbers.
                        if (!info.TryGetValue("generation", out generation) || !Equals(generation, LauncherVersion.Generation))
                            throw new InvalidDataException("Package belongs to another Turismo7 generation.");
                        if (!info.TryGetValue("version", out version) || !Equals(version, ReleaseFolder.Match(folder).Groups[1].Value) ||
                            !info.TryGetValue("commit", out commit) || !Regex.IsMatch(commit as string ?? "", "^[0-9a-f]{40}$") ||
                            !info.TryGetValue("product", out product) || !Equals(product, "Turismo7") ||
                            !info.TryGetValue("platform", out platform) || !Equals(platform, "Windows x64") ||
                            !info.TryGetValue("flavor", out flavor) || !Equals(flavor, "Release"))
                            throw new InvalidDataException(InvalidPackage);
                        foreach (var pair in listed)
                        {
                            string destination = SafePath(staging, pair.Key);
                            Directory.CreateDirectory(Path.GetDirectoryName(destination));
                            files[pair.Key].ExtractToFile(destination);
                            if (!string.Equals(HashFile(destination), pair.Value, StringComparison.OrdinalIgnoreCase))
                                throw new InvalidDataException("A file in the ZIP failed its SHA-256 check: " + pair.Key);
                        }
                        files[Sums].ExtractToFile(SafePath(staging, Sums));
                        var launcher = FileVersionInfo.GetVersionInfo(SafePath(staging, Updater.LauncherExe));
                        if (Updater.BuildCommit(staging) != (string)commit || launcher.ProductName != "Turismo7" ||
                            launcher.ProductVersion != (string)version)
                            throw new InvalidDataException(InvalidPackage);
                        var all = listed.Keys.Concat(new[] { Sums }).Where(ProgramFile);
                        // Replace the live launcher last to minimize the interval when it is being swapped.
                        return new Record { To = (string)version, Commit = (string)commit,
                            Files = all.OrderBy(p => p.Equals(Updater.LauncherExe, StringComparison.OrdinalIgnoreCase) ? 2 :
                                new[] { Manifest, "BUILD_INFO.txt", Sums }.Contains(p, StringComparer.OrdinalIgnoreCase) ? 1 : 0)
                                .Select(p => new Change { Path = p, Put = true }).ToList() };
                    }
                }
            }
        }

        static void MoveFile(string from, string to)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(to));
            File.Move(from, to);
        }

        static void Undo(string root, string transaction, Record record)
        {
            foreach (var file in record.Files.AsEnumerable().Reverse())
            {
                string target = SafePath(root, file.Path);
                string old = SafePath(transaction, "program-backup/" + file.Path);
                if (file.Existed && !File.Exists(old)) continue; // this file was never moved, or was already recovered
                if (File.Exists(target)) MoveFile(target, SafePath(transaction, "discard/" + Guid.NewGuid().ToString("N")));
                if (file.Existed) MoveFile(old, target);
            }
            File.Move(SafePath(transaction, Pending), SafePath(transaction, "recovered.json"));
        }

        static void FinishUndoRecord(string root, string transaction, Record record)
        {
            if (record.UndoOf == null) return;
            if (!Regex.IsMatch(record.UndoOf, "^zip-[0-9a-f]{32}$")) throw new InvalidDataException("The update record is invalid.");
            string old = SafePath(root, "update/" + record.UndoOf + "/" + Completed);
            if (File.Exists(old)) File.Move(old, SafePath(Path.GetDirectoryName(old), "rolled-back.json"));
        }

        static void Apply(string root, string transaction, Record record, Action<string> progress)
        {
            foreach (var file in record.Files)
            {
                string target = SafePath(root, file.Path);
                if (Directory.Exists(target)) throw new IOException("An update file is a directory: " + file.Path);
                file.Existed = File.Exists(target);
            }
            string pending = SafePath(transaction, Pending);
            string preparing = SafePath(transaction, "preparing.json");
            using (var output = new FileStream(preparing, FileMode.CreateNew, FileAccess.Write))
            {
                byte[] bytes = System.Text.Encoding.UTF8.GetBytes(Json.Serialize(record));
                output.Write(bytes, 0, bytes.Length);
                output.Flush(true);
            }
            File.Move(preparing, pending);
            try
            {
                foreach (var file in record.Files)
                {
                    progress("Installing " + file.Path);
                    string target = SafePath(root, file.Path);
                    if (file.Existed) MoveFile(target, SafePath(transaction, "program-backup/" + file.Path));
                    if (file.Put) MoveFile(SafePath(transaction, "package/" + file.Path), target);
                }
                File.Move(pending, SafePath(transaction, record.UndoOf == null ? Completed : "undo-complete.json"));
            }
            catch
            {
                Undo(root, transaction, record);
                throw;
            }
            FinishUndoRecord(root, transaction, record);
        }

        internal static void Install(string root, string zip, string checksum, Action<string> progress)
        {
            using (Lock(root))
            {
                Updater.CheckGameClosed(root);
                RecoverLocked(root);
                string transaction = NewTransaction(root);
                string staging = SafePath(transaction, "package");
                Directory.CreateDirectory(staging);
                try
                {
                    progress("Checking the ZIP and its SHA-256...");
                    var record = VerifyAndUnpack(zip, checksum, staging);
                    record.From = FileVersionInfo.GetVersionInfo(SafePath(root, Updater.LauncherExe)).ProductVersion;
                    Updater.CheckGameClosed(root);
                    if (!LauncherVersion.CanInstall(record.From, record.To))
                        throw new InvalidDataException("Expected a stable package of the same or a newer version.");
                    progress("Backing up saves and profiles...");
                    BackupUserData(root, transaction);
                    // The update can replace the launcher with a version that has no ZIP updater.
                    string rescue = SafePath(root, "update/" + RecoveryExe);
                    if (!File.Exists(rescue)) File.Copy(typeof(ZipUpdater).Assembly.Location, rescue);
                    Apply(root, transaction, record, progress);
                }
                finally
                {
                    // This staging directory is new and only contains files extracted by this transaction.
                    if (!File.Exists(SafePath(transaction, Pending)))
                    {
                        try { Directory.Delete(SafePath(transaction, "package"), true); }
                        catch (IOException) { }
                        catch (UnauthorizedAccessException) { }
                    }
                }
            }
        }

        internal static Tuple<string, string> Previous(string root)
        {
            string commit = Updater.BuildCommit(root);
            if (commit == null) return null;
            foreach (string folder in Transactions(root).Where(p => File.Exists(SafePath(p, Completed)))
                .OrderByDescending(p => File.GetLastWriteTimeUtc(SafePath(p, Completed))))
            {
                var record = ReadRecord(folder, Completed);
                if (record.Commit == commit) return Tuple.Create(folder, record.From);
            }
            return null;
        }

        internal static void RollBack(string root, Action<string> progress)
        {
            using (Lock(root))
            {
                Updater.CheckGameClosed(root);
                RecoverLocked(root);
                var previous = Previous(root);
                if (previous == null) throw new InvalidOperationException("There is no update to roll back.");
                var updated = ReadRecord(previous.Item1, Completed);
                string transaction = NewTransaction(root);
                var record = new Record { UndoOf = Path.GetFileName(previous.Item1), Files = new List<Change>() };
                foreach (var file in updated.Files)
                {
                    if (file.Existed)
                    {
                        string destination = SafePath(transaction, "package/" + file.Path);
                        Directory.CreateDirectory(Path.GetDirectoryName(destination));
                        File.Copy(SafePath(previous.Item1, "program-backup/" + file.Path), destination);
                    }
                    record.Files.Add(new Change { Path = file.Path, Put = file.Existed });
                }
                progress("Backing up saves and profiles...");
                BackupUserData(root, transaction);
                Apply(root, transaction, record, progress);
            }
        }

        static bool RecoverLocked(string root)
        {
            bool recovered = false;
            foreach (string transaction in Transactions(root))
            {
                if (File.Exists(SafePath(transaction, Pending)))
                {
                    Updater.CheckGameClosed(root);
                    Undo(root, transaction, ReadRecord(transaction, Pending));
                    recovered = true;
                }
                if (File.Exists(SafePath(transaction, "undo-complete.json")))
                    FinishUndoRecord(root, transaction, ReadRecord(transaction, "undo-complete.json"));
            }
            return recovered;
        }

        internal static bool Recover(string root)
        {
            // Existing installations can use an unrelated update folder.
            if (Updater.ManagedElsewhere || !File.Exists(Path.Combine(root, "update", "local-zip.lock"))) return false;
            using (Lock(root)) return RecoverLocked(root);
        }

        internal static void Restart(string root)
        {
            RestartPath = SafePath(root, Updater.LauncherExe);
            Application.Exit();
        }
    }
}
