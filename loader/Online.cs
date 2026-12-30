// FEAT-RT-259: isolated Turismo7 identity and server directory.
// Turismo7 launcher: online play. GT7's own servers are replaced by ones a player hosts on their PC
// (Turismo7Server for GT7's online service, "Vegas", and its rooms; shadNet for PSN sign-in, both in
// server\ in the Turismo7 folder), and friends join with an invite code. Room races are peer to peer:
// every player's game talks straight to the others on port 3658.
// SPDX-License-Identifier: GPL-2.0-only

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Turismo7
{
    /// Online play's files and settings: CUSA24769.Turismo7.ini (online, online_id, online_server, online_address,
    /// game_log, read by the network libraries), user\users.json (the shadNet account player 1
    /// signs in with) and the shadNet server address in GT7's config.
    static class OnlinePlay
    {
        public const int ServerPort = 7890;
        public const int ShadNetPort = 31313, ShadNetWebApiPort = 31315, P2PPort = 3658;

        /// Runs in the elevated launcher started with --allow-firewall: replaces the Turismo7 online
        /// inbound rules for the game and the host's server ports. Returns 0 when every rule was added.
        public static int AddFirewallRules(string gameExe)
        {
            // FIX-RT-189: manage only rules owned by Turismo7 so a compatible install can coexist.
            const string ruleName = "\"Turismo7 online\"";
            const string rule = "advfirewall firewall add rule name=" + ruleName + " dir=in action=allow ";
            Netsh("advfirewall firewall delete rule name=" + ruleName); // absent the first time
            int failures = 0;
            if (Netsh(rule + "program=\"" + gameExe + "\" profile=any") != 0) failures++;
            if (Netsh(rule + "protocol=TCP localport=" + ServerPort + "," + ShadNetPort + "," + ShadNetWebApiPort + " profile=any") != 0) failures++;
            if (Netsh(rule + "protocol=UDP localport=" + ServerPort + " profile=any") != 0) failures++;
            return failures == 0 ? 0 : 1;
        }

        static int Netsh(string arguments)
        {
            string netsh = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "netsh.exe");
            var info = new ProcessStartInfo(netsh, arguments) { UseShellExecute = false, CreateNoWindow = true };
            using (var process = Process.Start(info))
            {
                process.WaitForExit();
                return process.ExitCode;
            }
        }

        // FEAT-GTS-291: GT7's own settings file (it was RyGT.ini, the runtime's copy beside RyGT7.ini).
        static string IniPath(string root) { return GameInfo.GT7.IniPath(root); }

        public static Dictionary<string, string> ReadIni(string root)
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (!File.Exists(IniPath(root))) return values;
            foreach (string line in File.ReadAllLines(IniPath(root)))
            {
                int eq = line.IndexOf('=');
                if (eq > 0) values[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
            }
            return values;
        }

        /// Sets keys in the GT7 profile (a null value removes the key), keeping every other line.
        public static void WriteIni(string root, IDictionary<string, string> changes)
        {
            var lines = File.Exists(IniPath(root)) ? File.ReadAllLines(IniPath(root)).ToList() : new List<string>();
            var done = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = lines.Count - 1; i >= 0; --i)
            {
                int eq = lines[i].IndexOf('=');
                if (eq <= 0) continue;
                string key = lines[i].Substring(0, eq).Trim();
                if (!changes.ContainsKey(key)) continue;
                if (changes[key] == null || done.Contains(key)) lines.RemoveAt(i);
                else { lines[i] = key + "=" + changes[key]; done.Add(key); }
            }
            foreach (var change in changes)
                if (change.Value != null && !done.Contains(change.Key)) lines.Add(change.Key + "=" + change.Value);
            AtomicText(IniPath(root), string.Join(Environment.NewLine, lines) + Environment.NewLine);
        }

        public static string Get(Dictionary<string, string> ini, string key)
        {
            string value;
            return ini.TryGetValue(key, out value) ? value : "";
        }

        public static bool Enabled(string root)
        {
            string value = Get(ReadIni(root), "online");
            return value == "1" || value.Equals("true", StringComparison.OrdinalIgnoreCase);
        }

        // Invite codes: the host's IPv4 address, RyGTServer's port and the invite token (6 bytes),
        // FEAT-RT-182: unprefixed Crockford base 32 also works in older launchers.
        const string LegacyInvitePrefix = "RYGT";
        const string Base32 = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

        /// RyGTServers on this PC's networks (or at `address` when one is given), as invite code
        /// and PC name. Each network is asked separately: a broadcast from one socket leaves
        /// through a VPN adapter as easily as the home network.
        public static List<KeyValuePair<string, string>> FindServers(string address)
        {
            var found = new Dictionary<string, KeyValuePair<string, string>>();
            var sockets = new List<UdpClient>();
            byte[] ask = Encoding.ASCII.GetBytes("RYD1");
            var sources = LocalAddresses().Select(a => a.Key).Concat(new[] { "127.0.0.1" });
            foreach (string source in sources)
            {
                try
                {
                    var udp = new UdpClient(new IPEndPoint(IPAddress.Parse(source), 0)) { EnableBroadcast = true };
                    sockets.Add(udp);
                    udp.Send(ask, ask.Length, new IPEndPoint(address != null ? IPAddress.Parse(address) : source == "127.0.0.1" ? IPAddress.Loopback : IPAddress.Broadcast, ServerPort));
                }
                catch (Exception) { }
            }
            DateTime end = DateTime.UtcNow.AddMilliseconds(1500);
            while (DateTime.UtcNow < end)
            {
                foreach (var udp in sockets.Where(u => u.Available > 0))
                {
                    try
                    {
                        var from = new IPEndPoint(IPAddress.Any, 0);
                        string reply = Encoding.UTF8.GetString(udp.Receive(ref from));
                        if (!reply.StartsWith("RYS1") || reply.Length < 16) continue;
                        string where = IPAddress.IsLoopback(from.Address) ? ((IPEndPoint)udp.Client.LocalEndPoint).Address.ToString() : from.Address.ToString();
                        if (where == "127.0.0.1" && sockets.Count > 1) continue;  // this PC answers on its network address too
                        found[where] = new KeyValuePair<string, string>(MakeCode(IPAddress.Parse(where), ServerPort, reply.Substring(4, 12)),
                                                                        reply.Substring(16) + " (" + where + ")");
                    }
                    catch (Exception) { }
                }
                Thread.Sleep(50);
            }
            foreach (var udp in sockets) udp.Close();
            return found.Values.ToList();
        }

        /// The round trip to a RyGTServer in milliseconds, the best of three; -1 without an answer.
        public static int Ping(string host, int port)
        {
            int best = -1;
            try
            {
                using (var udp = new UdpClient())
                {
                    udp.Client.ReceiveTimeout = 800;
                    udp.Connect(host, port);
                    byte[] ask = Encoding.ASCII.GetBytes("RYP1");
                    for (int i = 0; i < 3; ++i)
                    {
                        var clock = Stopwatch.StartNew();
                        udp.Send(ask, ask.Length);
                        var from = new IPEndPoint(IPAddress.Any, 0);
                        try { udp.Receive(ref from); } catch (SocketException) { continue; }
                        int ms = (int)clock.ElapsedMilliseconds;
                        if (best < 0 || ms < best) best = ms;
                    }
                }
            }
            catch (Exception) { }
            return best;
        }

        /// The servers hosts chose to list publicly, as invite code and name.
        public static List<KeyValuePair<string, string>> PublicServers()
        {
            var found = new List<KeyValuePair<string, string>>();
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                using (var client = new WebClient { Proxy = null })
                {
                    var servers = new JavaScriptSerializer().DeserializeObject(client.DownloadString("http://127.0.0.1:17891/servers")) as object[];
                    foreach (var server in (servers ?? new object[0]).OfType<Dictionary<string, object>>())
                    {
                        try { found.Add(new KeyValuePair<string, string>(MakeCode(IPAddress.Parse(Text(server, "address")), Convert.ToInt32(server["port"]), Text(server, "token")), Text(server, "name") + " (Turismo7)")); }
                        catch (Exception) { }  // one bad entry does not hide the others
                    }
                }
            }
            catch (Exception) { }
            return found;
        }

        /// What says this PC owns its online IDs on the servers it joins (kept in the GT7 profile).
        public static string Secret(string root, string target = "local")
        {
            string field = "turismo7_online_secret_" + target;
            string secret = Get(ReadIni(root), field);
            if (secret.Length > 0) return secret;
            secret = NewToken();
            WriteIni(root, new Dictionary<string, string> { { field, secret } });
            return secret;
        }

        public static string MakeCode(IPAddress address, int port, string token)
        {
            var bytes = new List<byte>(address.GetAddressBytes());
            bytes.Add((byte)(port >> 8));
            bytes.Add((byte)port);
            for (int i = 0; i < 12; i += 2) bytes.Add(Convert.ToByte(token.Substring(i, 2), 16));
            var text = new StringBuilder();
            int buffer = 0, bits = 0;
            foreach (byte b in bytes)
            {
                buffer = (buffer << 8) | b;
                bits += 8;
                while (bits >= 5) { text.Append(Base32[(buffer >> (bits - 5)) & 31]); bits -= 5; }
            }
            if (bits > 0) text.Append(Base32[(buffer << (5 - bits)) & 31]);
            string code = text.ToString();
            string grouped = string.Join("-", Enumerable.Range(0, code.Length / 5).Select(i => code.Substring(i * 5, 5)));
            // Older launchers always consume a leading RYGT, even when it belongs to the payload.
            return code.StartsWith(LegacyInvitePrefix, StringComparison.Ordinal) ? LegacyInvitePrefix + "-" + grouped : grouped;
        }

        public static bool ReadCode(string code, out string host, out int port, out string token)
        {
            host = null; port = 0; token = null;
            string text = (code ?? "").ToUpperInvariant().Replace("-", "").Replace(" ", "");
            if (text.Length == 24 && text.StartsWith(LegacyInvitePrefix, StringComparison.Ordinal)) text = text.Substring(LegacyInvitePrefix.Length);
            text = text.Replace('O', '0').Replace('I', '1').Replace('L', '1');
            if (text.Length != 20) return false;
            var bytes = new List<byte>();
            int buffer = 0, bits = 0;
            foreach (char c in text)
            {
                int value = Base32.IndexOf(c);
                if (value < 0) return false;
                buffer = (buffer << 5) | value;
                bits += 5;
                if (bits >= 8) { bytes.Add((byte)(buffer >> (bits - 8))); bits -= 8; }
            }
            if (bytes.Count < 12) return false;
            host = new IPAddress(bytes.Take(4).ToArray()).ToString();
            port = (bytes[4] << 8) | bytes[5];
            token = string.Concat(bytes.Skip(6).Take(6).Select(b => b.ToString("x2")));
            return port > 0;
        }

        public static string NewToken()
        {
            var bytes = new byte[6];
            using (var random = RandomNumberGenerator.Create()) random.GetBytes(bytes);
            return string.Concat(bytes.Select(b => b.ToString("x2")));
        }

        /// This PC's IPv4 addresses for invite codes, as (address, what network it is on).
        public static List<KeyValuePair<string, string>> LocalAddresses()
        {
            var found = new List<KeyValuePair<string, string>>();
            foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (nic.OperationalStatus != OperationalStatus.Up || nic.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                foreach (var unicast in nic.GetIPProperties().UnicastAddresses)
                {
                    if (unicast.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                    string ip = unicast.Address.ToString();
                    if (ip.StartsWith("169.254.")) continue;
                    string label = nic.Name;
                    string what = (nic.Name + " " + nic.Description).ToLowerInvariant();
                    if (what.Contains("radmin")) label = "Radmin VPN";
                    else if (what.Contains("tailscale")) label = "Tailscale";
                    else if (what.Contains("zerotier")) label = "ZeroTier";
                    else if (what.Contains("hamachi")) label = "Hamachi";
                    else label = nic.Name + ", this network only";
                    found.Add(new KeyValuePair<string, string>(ip, label));
                }
            }
            return found;
        }

        /// This PC's address on the internet, from a public "what is my IP" service; null if it
        /// cannot be reached.
        public static string PublicAddress()
        {
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                var request = (HttpWebRequest)WebRequest.Create("https://api.ipify.org");
                request.Timeout = 8000;
                using (var response = request.GetResponse())
                using (var reader = new StreamReader(response.GetResponseStream()))
                {
                    string text = reader.ReadToEnd().Trim();
                    IPAddress parsed;
                    return IPAddress.TryParse(text, out parsed) && parsed.AddressFamily == AddressFamily.InterNetwork ? text : null;
                }
            }
            catch (Exception) { return null; }
        }

        internal static bool GuestMode(string root)
        {
            string mode = Get(ReadIni(root), "t7_mode");
            return mode == "guest" || (mode == "" && File.Exists(Path.Combine(root,"Turismo7-LAN-Guest.txt")));
        }

        static readonly string[] NetworkKeys = { "shadnet_enabled", "shadnet_npid", "shadnet_email", "shadnet_password", "shadnet_token" };
        static readonly string[] SessionKeys = { "online_id", "online_address", "online_server", "game_log", "turismo7_account_key", "turismo7_account_pass" };
        static readonly string[] GeneralKeys = { "shad_net_enabled", "connected_to_network", "shadnet_server", "shadnet_webapi_server" };

        static void AtomicText(string file, string text)
        {
            string tmp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try {
                File.WriteAllText(tmp, text, new UTF8Encoding(false));
                if (File.Exists(file)) File.Replace(tmp,file,null);
                else File.Move(tmp,file);
            } finally { if (File.Exists(tmp)) File.Delete(tmp); }
        }

        // Keep only the network fields. Guest play must never roll back a save or graphics change.
        static Dictionary<string,object> NetworkSection(string file,bool users, Dictionary<string,object> restore)
        {
            var json=new JavaScriptSerializer();
            var doc=File.Exists(file) ? json.DeserializeObject(File.ReadAllText(file)) as Dictionary<string,object> : new Dictionary<string,object>();
            object obj;
            var block=users ? FirstPlayer(doc) : doc.TryGetValue("General",out obj) ? obj as Dictionary<string,object> : null;
            if(block==null && users && File.Exists(file)) throw new InvalidDataException("Invalid user profile");
            var values=new Dictionary<string,object>();
            if(block==null) return values;
            foreach(var k in users ? NetworkKeys : GeneralKeys) {
                if(block.TryGetValue(k,out obj)) values[k]=obj;
                if(restore!=null) {
                    if(restore.TryGetValue(k,out obj)) block[k]=obj;
                    else block.Remove(k);
                }
            }
            if(restore!=null) AtomicText(file,json.Serialize(doc));
            return values;
        }

        internal static void SetMode(string root,string mode)
        {
            if(mode!="guest" && mode!="host" && mode!="solo")throw new ArgumentException("mode");
            var ini=ReadIni(root);
            var changes=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase) {
                {"t7_mode",mode},{"online",mode=="solo"?"0":"1"}
            };
            string saved=Get(ini,"t7_local_network");
            var json=new JavaScriptSerializer();
            string config=GameInfo.GT7.ConfigPath(root);
            if(mode=="guest" && !GuestMode(root)) {
                var snapshot=new Dictionary<string,object>();
                snapshot["player"]=NetworkSection(UsersPath(root),true,null);
                snapshot["general"]=NetworkSection(config,false,null);
                foreach(var key in SessionKeys) {
                    if(ini.ContainsKey(key)) snapshot[key]=ini[key];
                    changes[key]=null;
                }
                changes["t7_local_network"]=Convert.ToBase64String(System.Security.Cryptography.ProtectedData.Protect(
                    Encoding.UTF8.GetBytes(json.Serialize(snapshot)),null,System.Security.Cryptography.DataProtectionScope.CurrentUser));
            } else if(mode!="guest" && GuestMode(root)) {
                if(saved.Length>0) {
                    var bytes=System.Security.Cryptography.ProtectedData.Unprotect(Convert.FromBase64String(saved),null,
                        System.Security.Cryptography.DataProtectionScope.CurrentUser);
                    var snapshot=json.DeserializeObject(Encoding.UTF8.GetString(bytes)) as Dictionary<string,object>;
                    NetworkSection(UsersPath(root),true,(Dictionary<string,object>)snapshot["player"]);
                    NetworkSection(config,false,(Dictionary<string,object>)snapshot["general"]);
                    foreach(var key in SessionKeys) changes[key]=snapshot.ContainsKey(key)?(string)snapshot[key]:null;
                    changes["t7_local_network"]=null;
                } else {
                    // Legacy Guest archives have no pre-invite account snapshot.
                    foreach(var key in SessionKeys) changes[key]=null;
                    NetworkSection(UsersPath(root),true,new Dictionary<string,object>());
                    NetworkSection(config,false,new Dictionary<string,object>());
                }
            }
            WriteIni(root,changes);
        }

        static string UsersPath(string root) { return Path.Combine(root, "user", "users.json"); }

        static Dictionary<string, object> FirstPlayer(Dictionary<string, object> users)
        {
            object node;
            var group = users.TryGetValue("Users", out node) ? node as Dictionary<string, object> : null;
            var list = group != null && group.TryGetValue("user", out node) ? node as object[] : null;
            if (list == null) return null;
            return list.OfType<Dictionary<string, object>>().OrderBy(u => Convert.ToInt32(u.ContainsKey("player_index") ? u["player_index"] : 9)).FirstOrDefault();
        }

        /// The password user\users.json has for player 1 when they sign in as this online ID.
        public static string StoredPassword(string root, string onlineId)
        {
            try
            {
                var users = new JavaScriptSerializer().DeserializeObject(File.ReadAllText(UsersPath(root))) as Dictionary<string, object>;
                var player = users == null ? null : FirstPlayer(users);
                if (player == null) return null;
                string npid = Convert.ToString(player.ContainsKey("shadnet_npid") ? player["shadnet_npid"] : "");
                string password = Convert.ToString(player.ContainsKey("shadnet_password") ? player["shadnet_password"] : "");
                return string.Equals(npid, onlineId, StringComparison.OrdinalIgnoreCase) && password.Length > 0 ? password : null;
            }
            catch (Exception) { return null; }
        }

        /// Signs player 1 in to shadNet with this account (user\users.json, made by GT7's first start;
        /// the file before the first change is kept as users.json.before-online).
        public static void SetAccount(string root, string onlineId, string password)
        {
            // Before GT7's first start: made here, the way GT7 makes it, so the first start is online too.
            if (!File.Exists(UsersPath(root))) WriteDefaultUsers(root);
            var serializer = new JavaScriptSerializer();
            var users = serializer.DeserializeObject(File.ReadAllText(UsersPath(root))) as Dictionary<string, object>;
            var player = users == null ? null : FirstPlayer(users);
            if (player == null) throw new InvalidOperationException("user\\users.json has no players.");
            string backup = UsersPath(root) + ".before-online";
            if (!File.Exists(backup)) File.Copy(UsersPath(root), backup);
            player["shadnet_enabled"] = true;
            player["shadnet_npid"] = onlineId;
            player["shadnet_email"] = onlineId + "@shadps4.local";
            player["shadnet_password"] = password;
            player["shadnet_token"] = "";
            AtomicText(UsersPath(root), serializer.Serialize(users));
        }

        /// FEAT-RT-154: player 1's np_country in user\users.json (the flag), lowercase; "us" when there is none.
        public static string PlayerCountry(string root)
        {
            try
            {
                var users = new JavaScriptSerializer().DeserializeObject(File.ReadAllText(UsersPath(root))) as Dictionary<string, object>;
                var player = users == null ? null : FirstPlayer(users);
                string country = player != null && player.ContainsKey("np_country") ? Convert.ToString(player["np_country"]) : "";
                return country.Length == 2 ? country.ToLowerInvariant() : PlayerProfile.DefaultCountry;
            }
            catch (Exception) { return PlayerProfile.DefaultCountry; }
        }

        /// FEAT-RT-154: sets player 1's np_country (an ISO 3166-1 alpha-2 code), making user\users.json the way
        /// GT7's first start does when there is none yet.
        public static void SetPlayerCountry(string root, string country)
        {
            country = (country ?? "").ToLowerInvariant();
            if (!PlayerProfile.KnownCountry(country)) throw new ArgumentException("not a country code: " + country);
            if (!File.Exists(UsersPath(root))) WriteDefaultUsers(root);
            var serializer = new JavaScriptSerializer();
            var users = serializer.DeserializeObject(File.ReadAllText(UsersPath(root))) as Dictionary<string, object>;
            var player = users == null ? null : FirstPlayer(users);
            if (player == null) throw new InvalidOperationException("user\\users.json has no players.");
            if (Convert.ToString(player.ContainsKey("np_country") ? player["np_country"] : "") == country) return;
            player["np_country"] = country;
            AtomicText(UsersPath(root), serializer.Serialize(users));
        }

        static void WriteDefaultUsers(string root)
        {
            var list = Enumerable.Range(1, 4).Select(i => new Dictionary<string, object> {
                { "np_age", 30 }, { "np_country", "us" }, { "np_date_of_birth", "1994-01-01" }, { "np_language", "en" },
                { "player_index", i }, { "shadnet_email", "" }, { "shadnet_enabled", false }, { "shadnet_npid", "" },
                { "shadnet_password", "" }, { "shadnet_token", "" }, { "user_color", i }, { "user_id", 999 + i },
                { "user_name", i == 1 ? "shadGT" : "shadGT-" + i } }).ToArray();
            var users = new Dictionary<string, object> { { "Users", new Dictionary<string, object> { { "commit_hash", "" }, { "user", list } } } };
            Directory.CreateDirectory(Path.GetDirectoryName(UsersPath(root)));
            File.WriteAllText(UsersPath(root), new JavaScriptSerializer().Serialize(users), new UTF8Encoding(false));
        }

        /// GET on a RyGTServer; the JSON reply, also for errors it answers with a message.
        public static Dictionary<string, object> Get(string url, int timeoutMs)
        {
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.AllowAutoRedirect = false;
            request.Proxy = null;
            request.Timeout = timeoutMs;
            request.ReadWriteTimeout = timeoutMs;
            try
            {
                using (var response = request.GetResponse())
                using (var reader = new StreamReader(response.GetResponseStream()))
                    return new JavaScriptSerializer().DeserializeObject(reader.ReadToEnd()) as Dictionary<string, object>;
            }
            catch (WebException e)
            {
                if (e.Response == null) throw;
                using (var reader = new StreamReader(e.Response.GetResponseStream()))
                {
                    try { return new JavaScriptSerializer().DeserializeObject(reader.ReadToEnd()) as Dictionary<string, object>; }
                    catch (ArgumentException) { throw e; }
                }
            }
        }

        // FEAT-RT-259: start only for an explicit online action. The child owns the listener.
        static readonly object serviceGate = new object();
        static Process service;
        public static void EnsureDirectory()
        {
            lock (serviceGate)
            {
                if (service != null && !service.HasExited) return;
                string folder = AppDomain.CurrentDomain.BaseDirectory;
                string node = Path.Combine(folder, "server", "directory", "node.exe");
                string script = Path.Combine(folder, "server", "directory", "local.mjs");
                if (!Path.IsPathRooted(node) || !File.Exists(node) || !File.Exists(script))
                    throw new InvalidOperationException("Turismo7 local service is missing.");
                var info = new ProcessStartInfo(node, "\"" + script + "\" --launcher") {
                    WorkingDirectory = Path.GetDirectoryName(script), CreateNoWindow = true,
                    UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true
                };
                info.EnvironmentVariables.Remove("NODE_OPTIONS");
                var child = Process.Start(info);
                var line = child.StandardOutput.ReadLineAsync();
                if (!line.Wait(8000) || line.Result != "Turismo7 ready")
                {
                    child.StandardInput.Close();
                    child.Dispose();
                    throw new InvalidOperationException("Turismo7 could not start its local service. Check port 17891.");
                }
                service = child;
            }
        }

        public const string LocalServer = "127.0.0.1:7890";
        public static string SelectedServer(string saved, string accepted)
        {
            return !String.IsNullOrEmpty(accepted) && saved == accepted ? accepted : LocalServer;
        }

        public static Dictionary<string, object> JoinCompatible(string root, string id, string host, int port, string token)
        {
            // A third-party invite receives only a separate, target-specific secret.
            string target = host + "_" + port + "_" + id;
            return Get("http://" + host + ":" + port + "/rygt/invite/join?token=" + Uri.EscapeDataString(token) +
                "&online=" + Uri.EscapeDataString(id) + "&secret=" + Uri.EscapeDataString(Secret(root, target)), 15000);
        }

        public const string AccountService = "http://127.0.0.1:17891/account/";

        /// POST of JSON to the account service; the JSON reply, also for errors it answers with a message.
        public static Dictionary<string, object> Post(string url, Dictionary<string, object> values, int timeoutMs)
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.AllowAutoRedirect = false;
            request.Proxy = null;
            request.Method = "POST";
            request.ContentType = "application/json";
            request.Timeout = timeoutMs;
            request.ReadWriteTimeout = timeoutMs;
            byte[] body = Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(values));
            try
            {
                using (var stream = request.GetRequestStream()) stream.Write(body, 0, body.Length);
                using (var response = request.GetResponse())
                using (var reader = new StreamReader(response.GetResponseStream()))
                    return new JavaScriptSerializer().DeserializeObject(reader.ReadToEnd()) as Dictionary<string, object>;
            }
            catch (WebException e)
            {
                if (e.Response == null) throw;
                using (var reader = new StreamReader(e.Response.GetResponseStream()))
                {
                    try { return new JavaScriptSerializer().DeserializeObject(reader.ReadToEnd()) as Dictionary<string, object>; }
                    catch (ArgumentException) { throw e; }
                }
            }
        }

        /// Whether a shared online account is signed in (account_key and account_pass in the GT7 profile).
        public static bool SignedIn(string root)
        {
            var ini = ReadIni(root);
            return Get(ini, "online_id").Length > 0 && Get(ini, "turismo7_account_key").Length > 0 && Get(ini, "turismo7_account_pass").Length > 0;
        }

        /// A pass for hosts to check: a new one from the account service, or the saved one when the
        /// service cannot be reached (it lasts 30 days).
        public static string FreshPass(string root)
        {
            if (!SignedIn(root)) return "";
            var ini = ReadIni(root);
            try
            {
                var reply = Post(AccountService + "check", new Dictionary<string, object> {
                    { "online", Get(ini, "online_id") }, { "password", Get(ini, "turismo7_account_key") } }, 10000);
                if (Text(reply, "result") == "True")
                {
                    WriteIni(root, new Dictionary<string, string> { { "turismo7_account_pass", Text(reply, "pass") } });
                    return Text(reply, "pass");
                }
            }
            catch (WebException) { }
            return Get(ini, "turismo7_account_pass");
        }

        /// What goes to the account service instead of the password a player types, so it never
        /// leaves their PC. PBKDF2-HMAC-SHA256, 100000 rounds, salted with the online ID; the website
        /// does the same.
        public static string AccountKey(string onlineId, string password)
        {
            byte[] salt = Encoding.UTF8.GetBytes("Turismo7:" + onlineId.ToLowerInvariant() + "\0\0\0\u0001");
            using (var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(password)))
            {
                byte[] round = hmac.ComputeHash(salt), key = (byte[])round.Clone();
                for (int i = 1; i < 100000; ++i)
                {
                    round = hmac.ComputeHash(round);
                    for (int b = 0; b < key.Length; ++b) key[b] ^= round[b];
                }
                return string.Concat(key.Take(16).Select(b => b.ToString("x2")));
            }
        }

        public static string Text(Dictionary<string, object> json, string key)
        {
            object value;
            return json != null && json.TryGetValue(key, out value) ? Convert.ToString(value) : "";
        }

        public static bool PortOpen(string host, int port)
        {
            try
            {
                using (var client = new TcpClient())
                {
                    var attempt = client.BeginConnect(host, port, null, null);
                    return attempt.AsyncWaitHandle.WaitOne(500) && client.Connected;
                }
            }
            catch (Exception) { return false; }
        }

        public static bool WaitForPort(int port, int seconds)
        {
            for (int i = 0; i < seconds * 4; ++i)
            {
                if (PortOpen("127.0.0.1", port)) return true;
                Thread.Sleep(250);
            }
            return false;
        }
    }

    // FEAT-RT-269. Non-modal, independent from the game's window and render loop.
    sealed class RaceMonitor : Form {
        readonly Func<string> poll,usage;
        readonly bool pt;
        readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer{Interval=1000};
        readonly Font title=Dark.Semibold(16),normal=Dark.Ui(10),strong=Dark.Semibold(10),small=Dark.Ui(9),number=Dark.Mono(10);
        readonly Color blue=Color.FromArgb(118,189,255),gold=Color.FromArgb(255,196,98);
        bool reading,fetching,failed;
        string latest="";
        double[] values;
        DateTime next=DateTime.MinValue,stamp,day;
        string L(string en,string br){return pt?br:en;}
        internal RaceMonitor(bool portuguese,Func<string> snapshot,Func<string> quota){
            pt=portuguese;poll=snapshot;usage=quota;
            Text="Turismo7   /   "+L("Network monitor","Monitor de rede");
            BackColor=Dark.Back;ForeColor=Dark.Text;DoubleBuffered=true;
            StartPosition=FormStartPosition.CenterScreen;
            AutoScaleMode=AutoScaleMode.None;
            ClientSize=new Size(840,700);MinimumSize=new Size(620,490);
            MaximizeBox=true;ResizeRedraw=true;
            timer.Tick+=delegate{UpdateData();};
            Shown+=delegate{UpdateData();timer.Start();};
        }
        protected override void Dispose(bool disposing){
            if(disposing){timer.Dispose();title.Dispose();normal.Dispose();strong.Dispose();small.Dispose();number.Dispose();}
            base.Dispose(disposing);
        }
        void LoadAsync(Func<string> read,Action<string> done){
            System.Threading.ThreadPool.QueueUserWorkItem(delegate{
                string data="";
                try{data=read()??"";}catch(Exception){}
                try{BeginInvoke((MethodInvoker)delegate{if(!IsDisposed)done(data);});}catch(InvalidOperationException){}
            });
        }
        internal static double[] Quota(string raw,DateTime today){
            string[] f=raw.Trim().Split('|');var a=new double[4];
            if(f.Length!=5||f[0]!=today.ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture))return null;
            for(int i=0;i<4;i++)if(!double.TryParse(f[i+1],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out a[i])||
                double.IsNaN(a[i])||double.IsInfinity(a[i])||a[i]<0)return null;
            return new[]{a[0],a[1]+a[2]/20.0,a[3]};
        }
        void UpdateData(){
            if(WindowState==FormWindowState.Minimized)return;
            if(!reading){
                reading=true;
                LoadAsync(poll,delegate(string data){reading=false;latest=data;Invalidate();});
            }
            var now=DateTime.UtcNow;
            if(day!=now.Date){day=now.Date;next=DateTime.MinValue;values=null;failed=false;Invalidate();}
            if(usage!=null && !fetching && now>=next){
                fetching=true;
                LoadAsync(usage,delegate(string data){
                    fetching=false;
                    var received=DateTime.UtcNow;
                    var fresh=Quota(data,received.Date);
                    failed=fresh==null;
                    if(!failed){values=fresh;stamp=received;}
                    next=received.AddSeconds(60);Invalidate();
                });
            }
        }
        static void LabelAt(Graphics g,string text,Font font,Color color,float x,float y,float w,float h,bool right=false){
            using(var b=new SolidBrush(color))
            using(var format=new StringFormat{Alignment=right?StringAlignment.Far:StringAlignment.Near,LineAlignment=StringAlignment.Center,
                Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap})
                g.DrawString(text,font,b,new RectangleF(x,y,w,h),format);
        }
        static void Rect(Graphics g,Color c,float x,float y,float w,float h){
            using(var b=new SolidBrush(c))g.FillRectangle(b,x,y,w,h);
        }
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);
            var g=e.Graphics;
            float scale=Math.Min(ClientSize.Width/840f,ClientSize.Height/700f);
            if(scale<=0)return;
            g.TranslateTransform((ClientSize.Width-840*scale)/2,(ClientSize.Height-700*scale)/2);g.ScaleTransform(scale,scale);
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            var parts=latest.Split(';');var header=parts[0].Split('|');
            bool online=header.Length==4 && header[0]=="V1";
            Rect(g,Dark.Accent,24,19,5,24);
            LabelAt(g,L("Network monitor","Monitor de rede"),title,Dark.Text,39,12,390,38);
            LabelAt(g,online?(parts.Length-1)+" "+L("opponents","adversários")+"   /   "+DateTime.Now.ToString("HH:mm:ss"):L("Waiting for session","Aguardando sessão"),strong,online?Dark.Ready:Dark.DimText,440,15,375,32,true);
            string counters=online?L("This PC     •     Direct packets  ","Neste PC     •     Pacotes diretos  ")+header[2]+"      /      Cloudflare  "+header[3]:L("Open a compatible group session to see players.","Abra uma sessão de grupo compatível para ver os jogadores.");
            LabelAt(g,counters,normal,Dark.DimText,24,50,792,23);
            Rect(g,Dark.Card,24,83,792,28);
            LabelAt(g,L("PLAYER","JOGADOR"),strong,Dark.Heading,38,83,270,28);
            LabelAt(g,L("RACE CONNECTION","CONEXÃO DE CORRIDA"),strong,Dark.Heading,326,83,315,28);
            LabelAt(g,"PING",strong,Dark.Heading,640,83,160,28,true);
            if(online)for(int i=1;i<parts.Length && i<=15;i++){
                var row=parts[i].Split('|');int ms;
                if(row.Length!=4 || !int.TryParse(row[3],out ms))continue;
                int y=111+(i-1)*23;
                if(i%2==1)Rect(g,Dark.Panel,24,y,792,23);
                LabelAt(g,row[0]=="0"?L("Host","Anfitrião"):row[1],number,Dark.Text,38,y,280,23);
                bool direct=row[2]=="D",mixed=row[2]=="M";
                Color state=direct?Dark.Ready:mixed?gold:blue;
                Rect(g,state,327,y+8,7,7);
                LabelAt(g,direct?L("Direct UDP","UDP direto"):mixed?L("Mixed • UDP + Cloudflare","Misto • UDP + Cloudflare"):"Cloudflare",normal,state,342,y,310,23);
                LabelAt(g,ms<0?"—":ms==0?"< 1 ms":ms+" ms",number,ms<0?Dark.DimText:ms>=150?gold:Dark.Text,665,y,135,23,true);
            }
            if(!online||parts.Length==1)LabelAt(g,L("No remote players connected","Nenhum jogador remoto conectado"),normal,Dark.DimText,38,124,690,32);
            LabelAt(g,L("Ping is round-trip time. Mixed shows UDP ping with relay traffic in the last 8 s. A dash means no recent sample.",
                "Ping de ida e volta. Misto mostra o ping UDP com tráfego pelo intermediário nos últimos 8 s. Traço indica falta de amostra."),small,Dark.DimText,24,457,796,25);
            Rect(g,Dark.Line,24,492,792,1);
            LabelAt(g,L("Cloudflare Free   /   Account today","Cloudflare Free   /   Conta hoje"),strong,Dark.Text,24,502,390,26);
            if(usage==null){
                LabelAt(g,L("Account usage requires host analytics setup.","Uso da conta disponível com a configuração do operador."),normal,Dark.DimText,24,540,790,32);return;
            }
            var reset=DateTime.UtcNow.Date.AddDays(1).ToLocalTime();
            LabelAt(g,L("Resets at ","Renova às ")+reset.ToString("HH:mm")+L(" local time"," (hora local)"),normal,Dark.DimText,450,502,365,26,true);
            if(values!=null && day==DateTime.UtcNow.Date){
                string[] labels={L("Worker requests","Requisições do Worker"),L("Durable Objects • est.","Durable Objects • estimativa"),L("Duration (GB·s)","Duração (GB·s)")};
                for(int i=0;i<3;i++){
                    float x=24+i*268;double max=i==2?13000:100000;
                    double pct=values[i]*100/max;
                    Color c=pct>=95?Dark.AccentText:pct>=80?gold:Dark.Ready;
                    Rect(g,Dark.Card,x,537,256,93);
                    LabelAt(g,labels[i],small,Dark.DimText,x+10,543,236,22);
                    LabelAt(g,values[i].ToString(i==0?"N0":"N2")+" / "+max.ToString("N0"),strong,Dark.Text,x+10,566,236,23);
                    LabelAt(g,pct.ToString("N2")+"%",small,c,x+10,591,235,23,true);
                    Rect(g,Dark.Border,x+10,601,155,4);
                    if(pct>0)Rect(g,c,x+10,601,Math.Max(1,(float)Math.Min(155,pct*1.55)),4);
                }
            }else LabelAt(g,failed?L("No data. Check the operator login.","Dados indisponíveis. Confira o login da conta na Cloudflare."):L("Checking Cloudflare…","Consultando a Cloudflare…"),normal,Dark.DimText,24,540,780,34);
            string when=values==null?"":L("Checked at ","Consulta às ")+stamp.ToLocalTime().ToString("HH:mm:ss")+"   •   ";
            LabelAt(g,when+(failed?L("Refresh failed. Retrying in 1 min.","Falha ao atualizar. Nova tentativa em 1 min."):L("Refresh every minute. Cloudflare analytics can be delayed.","Atualização a cada minuto. A Cloudflare pode informar o uso com atraso.")),small,failed?gold:Dark.DimText,24,635,794,24);
            LabelAt(g,L("Durable Objects: requests + incoming WebSocket messages / 20. Separate limits, shared across the account.",
                "Durable Objects: requisições + mensagens WebSocket recebidas / 20. Limites separados para toda a conta."),small,Dark.DimText,24,660,792,22);
        }
    }

    partial class LoaderForm
    {
        TextBox joinCode, accountId; // the online ID is only on the Account page
        ComboBox hostAddress;
        Label hostState, inviteCode, joinState, onlineState;

        // FEAT-RT-269. Account credentials remain outside the launcher and guest package.
        RaceMonitor monitor;
        string ReadUsage(){
            if(GuestInstall)return "";
            // FEAT-RT-270: only configured operators query account totals.
            string script=Path.Combine(root,"server","directory","quota.mjs");
            if(!File.Exists(script)||!File.Exists(Path.Combine(root,"user","cloudflare-analytics.txt")))return "";
            string node=Path.Combine(root,"server","directory","node.exe");
            if(!Path.IsPathRooted(node)||!File.Exists(node))return "";
            var info=new ProcessStartInfo(node,"\""+script+"\""){
                UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Path.GetDirectoryName(script),
                RedirectStandardOutput=true,RedirectStandardError=true
            };
            info.EnvironmentVariables.Remove("NODE_OPTIONS");
            using(var child=Process.Start(info)){
                var output=child.StandardOutput.ReadToEndAsync();
                child.BeginErrorReadLine();
                if(!child.WaitForExit(28000)){try{child.Kill();}catch{}return "";}
                return child.ExitCode==0 && output.Wait(1000)?output.Result:"";
            }
        }

        Button startHosting, stopHosting;
        // An invitation belongs only to the live guest session.
        LanGuest guest;
        string lanInvite;
        bool groupHosting;
        bool GuestInstall { get { return OnlinePlay.GuestMode(root); } }
        bool preparingServer;
        bool localAccountReady;
        bool sharingServer; // FEAT-RT-259: only an explicit host action allows remote clients.
        // FEAT-RT-262: never publish a public listener automatically.
        TextBox internetIp;
        CheckBox sharedRelay; // FEAT-RT-266
        CheckBox automatic; // FEAT-RT-264
        CheckBox relayLocal; // FEAT-RT-263
        CheckBox listPublicly;
        FlowLayoutPanel serverList;
        TextBox serverAddress;
        List<KeyValuePair<string, string>> addresses = new List<KeyValuePair<string, string>>();

        string ServerFolder { get { return Path.Combine(root, "server"); } }
        string ShadNetFolder { get { return Path.Combine(ServerFolder, "shadnet"); } }
        string ServerData { get { return Path.Combine(ServerFolder, "server-data"); } }
        string TokenPath { get { return Path.Combine(ServerData, "invite.token"); } }

        /// The Online page: host (start the servers, show the invite code), join (enter a code), play.
        internal static string OnlineGuide(bool pt)
        {
            return pt ?
                "ANTES DE COMEÇAR\nUse a mesma versão do Turismo7 e a mesma atualização do GT7 nos dois PCs. Mantenha os launchers abertos.\n\n" +
                "ANFITRIÃO\n1. Configure sua conta em Conta. Em Online, escolha Hospedar e inicie a hospedagem. Para redes diferentes, use Internet automática ou um relay compartilhado configurado. O relay de teste local não testa a internet.\n" +
                "2. Copie o convite e envie em particular. Gere um novo código para cada convidado.\n" +
                "3. Inicie o GT7 pelo launcher. Em Multijogador, entre no lobby e crie uma sala visível e aberta. Confira pista e restrições.\n\n" +
                "CONVIDADO\n1. Em Online, escolha Entrar por convite. Cole o código em Conta e confirme a conexão.\n" +
                "2. Em Online, clique em Testar conexão. Inicie o GT7 e entre no mesmo lobby. Remova filtros, atualize a lista e selecione a sala do anfitrião.\n\n" +
                "SE A SALA NÃO APARECER\nO convite conecta ao servidor. A sala precisa ser criada no GT7. Confira se não está oculta, fechada ou cheia. Se a sessão caiu, peça um novo convite. Não publique o código." :
                "BEFORE YOU START\nUse matching Turismo7 and GT7 versions on both PCs. Keep both launchers open.\n\n" +
                "HOST\n1. Set up your account under Account. In Online, select Host and start hosting. For different networks, use Automatic internet or a configured shared relay. The local test relay does not test internet access.\n" +
                "2. Copy the invite and send it privately. Generate a new code for each guest.\n" +
                "3. Start GT7 from the launcher. In Multiplayer, enter the lobby and create a visible, open room. Check the track and restrictions.\n\n" +
                "GUEST\n1. In Online, select Join by invite. Paste the code under Account and confirm the connection.\n" +
                "2. In Online, select Test connection. Start GT7 and open the same lobby. Clear filters, refresh the list and select the host's room.\n\n" +
                "ROOM MISSING?\nThe invite connects you to the server. The host creates the room inside GT7. Check that it is not hidden, closed or full. If disconnected, ask for a new invite. Keep the code private.";
        }

        void ChooseOnlineMode(string mode)
        {
            bool pt=state.Language==LauncherText.Portuguese;
            if (preparingServer || Running("Gran Turismo 7",root).Length>0) {
                MessageBox.Show(this,pt?"Feche o GT7 e aguarde a conexão terminar.":"Close GT7 and wait for the connection to finish.");return;
            }
            if (sharingServer || Hosting || RunningServers().Any() || Running("shadnet", ShadNetFolder).Length>0) {
                MessageBox.Show(this,pt?"Encerre a hospedagem antes de trocar de modo.":"Stop hosting before changing modes.");return;
            }
            try {
                if(guest!=null){guest.Dispose();guest=null;}
                OnlinePlay.SetMode(root,mode);
                acceptedServer=null;
                localAccountReady=false;
                if(mode=="solo") GoOffline();
                if(monitor!=null && !monitor.IsDisposed)monitor.Close();
                BuildPages();
                ShowSettings(mode=="guest"?"Account":"Online",false);
            } catch(Exception ex){MessageBox.Show(this,ex.Message,LauncherVersion.Product);}
        }

        void AddModes(TableLayoutPanel page)
        {
            bool pt=state.Language==LauncherText.Portuguese;
            var section=Section(page,pt?"Modo de jogo":"Play mode");
            var row=new FlowLayoutPanel{AutoSize=true,WrapContents=true,Margin=new Padding(0)};
            string current=GuestInstall?"guest":OnlinePlay.Enabled(root)?"host":"solo";
            string[] ids={"solo","host","guest"};
            string[] labels=pt?new[]{"Individual","Hospedar","Entrar por convite"}:new[]{"Solo","Host","Join by invite"};
            for(int i=0;i<ids.Length;i++){
                string id=ids[i];
                var button=new Button{Name="Mode_"+id,Text=Translate(labels[i]),AutoSize=true,Tag=current==id?"accent":null};
                button.Click+=delegate{
                    if(id=="guest" && GuestInstall && OnlinePlay.Enabled(root)){ShowSettings("Account");return;}
                    if(id!=current || id=="guest" || (id=="host" && !OnlinePlay.Enabled(root)))ChooseOnlineMode(id);
                };
                row.Controls.Add(button);
            }
            section.Controls.Add(row);
            section.Controls.Add(Hint(current=="guest"?(pt?"Convidado · Cole o convite em Conta.":"Guest · Paste the invite under Account."):
                current=="host"?(pt?"Anfitrião · Inicie a hospedagem abaixo e crie a sala no GT7.":"Host · Start hosting below and create the room in GT7."):
                (pt?"Individual · Jogue sem conexão.":"Solo · Play offline.")));
        }

        void BuildOnlinePage()
        {
            var page = NewPage("Online","Online", "Automatic invites try IPv6 or IPv4, then direct UDP for racing. TLS stays available.");
            AddModes(page);
            var guide = Section(page, "Online guide");
            var help = new Button { Name = "OnlineGuide", AutoSize = true, Text = Translate("How to host or join a room") };
            help.Click += delegate {
                MessageBox.Show(this, state.Language==LauncherText.Spanish ?
                    "ANFITRIÓN\n1. Selecciona Alojar en la pestaña En línea e inicia el servidor.\n2. Genera una invitación para cada jugador y envíala en privado.\n3. Abre GT7 y crea una sala visible en Multijugador. Comprueba la pista y las restricciones.\n\n" +
                    "INVITADO\n1. Selecciona Unirse con invitación y pega el código en Cuenta.\n2. Espera a que aparezca Conectado y abre GT7.\n3. En Multijugador, actualiza la lista de salas y elimina los filtros.\n\nLa conexión del launcher no crea la sala en GT7. Si no aparece, comprueba la versión y pide una nueva invitación." :
                    OnlineGuide(state.Language == LauncherText.Portuguese), Translate("Online guide"),
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
            };
            guide.Controls.Add(help);
            var ini = OnlinePlay.ReadIni(root);

            // Host.
            var host = Section(page, "Host");
            host.Controls.Add(Hint("Runs GT7's online service on this PC. " +
                                   "Friends join with the invite code below; you play too, with the online ID from Settings > Account."));
            sharedRelay=new CheckBox { Text=Translate("Shared relay (CGNAT)"),AutoSize=true,Checked=File.Exists(Path.Combine(root,"Turismo7Relay.host")) };
            host.Controls.Add(sharedRelay);
            var importRelay=new Button{AutoSize=true,Text=NetLabel("Configurar relay","Configure relay","Configurar relay")};
            host.Controls.Add(importRelay);
            importRelay.Click+=delegate{
                using(var dlg=new OpenFileDialog{Filter="Turismo7Relay.host|*.host",CheckFileExists=true}){
                    if(dlg.ShowDialog(this)!=DialogResult.OK)return;
                    try{
                        var settings=Turismo7.Lan.Wire.Shared.Settings(dlg.FileName);
                        string dest=Path.Combine(root,"Turismo7Relay.host");
                        if(MessageBox.Show(this,NetLabel("Usar este relay de confiança?","Use this trusted relay?","¿Usar este relay de confianza?")+"\n"+settings[0],importRelay.Text,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
                        string temp=dest+"."+Guid.NewGuid().ToString("N");
                        try{
                            File.WriteAllLines(temp,new[]{new Uri(settings[0]).Host,settings[1]});
                            if(File.Exists(dest))File.Replace(temp,dest,null);else File.Move(temp,dest);
                        }finally{if(File.Exists(temp))File.Delete(temp);}
                        sharedRelay.Checked=true;
                    }catch{MessageBox.Show(this,Translate("Shared relay not configured for this host."));}
                }
            };
            var diag=new Button{AutoSize=true,Text=NetLabel("Diagnóstico de rede","Network diagnostics","Diagnóstico de red")};
            host.Controls.Add(diag);
            diag.Click+=async delegate{
                diag.Enabled=false;
                try{
                    var values=await System.Threading.Tasks.Task.Run(delegate{
                        string data="";
                        try{data=ReadLanInvite("diagnose");}catch{}
                        string relay="OK";
                        try{Turismo7.Lan.Wire.Shared.Settings();}catch{relay="—";}
                        return new[]{data,GatewayState(),FirewallState(),relay};
                    });
                    if(diag.IsDisposed)return;
                    var parts=values[0].Split(' ');
                    bool peer=parts.Length==5 && parts[4]=="yes";
                    string wan=values[1]=="cgnat"?NetLabel("CGNAT provável","Likely CGNAT","CGNAT probable"):
                        values[1]=="private"?NetLabel("NAT duplo possível","Possible double NAT","Posible doble NAT"):
                        values[1]=="public"?"IPv4 WAN "+NetLabel("público","public","público"):NetLabel("NAT indeterminado","NAT unknown","NAT desconocido");
                    string firewall=values[2]=="blocked"?NetLabel("Entradas bloqueadas","Inbound blocked","Entradas bloqueadas"):values[2];
                    string info=wan+"\nFirewall Windows · "+firewall+"\n"+NetLabel("Configuração do relay","Relay configuration","Configuración del relay")+" · "+values[3]+"\n"+
                        (peer?NetLabel("Contato autenticado nos últimos 60 s","Authenticated contact in last 60 s","Contacto autenticado en los últimos 60 s"):NetLabel("Sem contato autenticado recente","No recent authenticated contact","Sin contacto autenticado reciente"))+
                        "\n"+RoomText(values[0])+"\n"+NetLabel("Acesso externo requer teste de outra rede. Para CGNAT, use relay compartilhado.","External access requires testing from another network. Use shared relay for CGNAT.","El acceso externo requiere otra red. Para CGNAT usa relay compartido.");
                    MessageBox.Show(this,info,diag.Text);
                }finally{if(!diag.IsDisposed)diag.Enabled=true;}
            };
            automatic=new CheckBox { Text=Translate("Automatic internet (IPv6 / NAT-PMP)"),AutoSize=true,Checked=true };
            host.Controls.Add(automatic);
            relayLocal=new CheckBox { Text=Translate("Turismo7 Relay (local test)"),AutoSize=true,Checked=true };
            host.Controls.Add(relayLocal);
            var adapterLabel=FieldLabel("Friends reach this PC at");
            host.Controls.Add(adapterLabel);
            var addressRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0), BackColor = Color.Transparent };
            // FEAT-RT-260: only a private IPv4 address assigned to this PC can be used.
            hostAddress = new DarkComboBox { DropDownStyle = ComboBoxStyle.DropDown, Width = 420, Margin = new Padding(0, 0, 8, 0) };
            addresses = OnlinePlay.LocalAddresses().Where(a => Turismo7.Lan.Wire.Select(IPAddress.Parse(a.Key),true)!=null).ToList();
            string savedAddress = OnlinePlay.Get(ini, "invite_address");
            foreach (var address in addresses) hostAddress.Items.Add(address.Key + "   (" + address.Value + ")");
            if (hostAddress.Items.Count > 0) hostAddress.SelectedIndex = Math.Max(0, addresses.FindIndex(a => a.Key == savedAddress));
            hostAddress.SelectedIndexChanged += delegate { ShowInviteCode(); };
            hostAddress.TextChanged += delegate { ShowInviteCode(); };
            addressRow.Controls.Add(hostAddress);
            host.Controls.Add(addressRow);
            var directLabel=FieldLabel("Direct internet - public IPv4 (optional)");
            host.Controls.Add(directLabel);
            internetIp=new TextBox {Width=220,MaxLength=15};
            host.Controls.Add(internetIp);
            Action modes=delegate{
                automatic.Visible=!sharedRelay.Checked;
                relayLocal.Visible=!sharedRelay.Checked && !automatic.Checked;
                addressRow.Visible=adapterLabel.Visible=internetIp.Visible=directLabel.Visible=!sharedRelay.Checked && !automatic.Checked && !relayLocal.Checked;
            };
            sharedRelay.CheckedChanged+=delegate{modes();};
            automatic.CheckedChanged+=delegate{modes();};
            relayLocal.CheckedChanged+=delegate{modes();};
            modes();
            host.Controls.Add(Hint("Keep the launcher open. Only use the direct IPv4 option with a reachable TCP port 17892."));
            var hostButtons = new FlowLayoutPanel { AutoSize = true, WrapContents = true, Margin = new Padding(0, 10, 0, 0), BackColor = Color.Transparent };
            startHosting = new Button { Text = "Start hosting", AutoSize = true, Tag = "accent", Margin = new Padding(0, 0, 10, 0) };
            stopHosting = new Button { Text = "Stop hosting", AutoSize = true, Margin = new Padding(0, 0, 10, 0) };
            var serverStatus = new Button { Text = "Server status", AutoSize = true, Margin = new Padding(0) };
            startHosting.Click += delegate { StartHosting(); };
            stopHosting.Click += delegate { StopHosting(); };
            serverStatus.Click += delegate { try { Process.Start("http://127.0.0.1:" + OnlinePlay.ServerPort + "/"); } catch (Exception) { } };
            hostButtons.Controls.AddRange(new Control[] { startHosting, stopHosting, serverStatus });
            host.Controls.Add(hostButtons);
            listPublicly = new CheckBox { Text = "List my server in the local Turismo7 directory", AutoSize = true,
                                          Checked = OnlinePlay.Get(ini, "public_server") == "1", Margin = new Padding(0, 8, 0, 0) };
            listPublicly.CheckedChanged += delegate { OnlinePlay.WriteIni(root, new Dictionary<string, string> { { "public_server", listPublicly.Checked ? "1" : "0" } }); };
            listPublicly.Visible = false;
            hostState = Hint("");
            host.Controls.Add(hostState);
            host.Controls.Add(FieldLabel("Invite code"));
            inviteCode = new Label { Text = "-", AutoSize = true, Font = Dark.Mono(13f, FontStyle.Bold), Margin = new Padding(0, 2, 0, 4) };
            host.Controls.Add(inviteCode);
            var codeRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0), BackColor = Color.Transparent };
            var copyCode = new Button { Text = "Copy", AutoSize = true, Margin = new Padding(0, 0, 10, 0) };
            var newCode = new Button { Text = "New code", AutoSize = true, Margin = new Padding(0) };
            copyCode.Click += delegate {
                if (!sharingServer) return;
                try {
                    lanInvite = ReadLanInvite();
                    ShowInviteCode();
                    if (String.IsNullOrEmpty(lanInvite)) { SetStatus("Invite expired or already used."); return; }
                } catch(Exception) { SetStatus("Host session first."); return; }
                Clipboard.SetText(lanInvite);
                SetStatus(Translate("Invite code copied."));
            };
            newCode.Click += delegate { NewInviteCode(); };
            codeRow.Controls.AddRange(new Control[] { copyCode, newCode });
            var roster=new Button {Text=Translate("Guests"),AutoSize=true};
            roster.Click+=delegate{
                if(!sharingServer||!groupHosting)return;
                try{
                    var ids=ReadLanInvite("list").Split(new[]{','},StringSplitOptions.RemoveEmptyEntries);
                    if(ids.Length==0){SetStatus(Translate("No guests connected."));return;}
                    using(var dialog=new Form{Text=Translate("Guests"),Width=360,Height=320,StartPosition=FormStartPosition.CenterParent}){
                        var box=new ListBox{Dock=DockStyle.Fill};box.Items.AddRange(ids);
                        var kick=new Button{Text=Translate("Remove guest"),Dock=DockStyle.Bottom,Height=40};
                        kick.Click+=delegate{
                            if(box.SelectedIndex<0)return;
                            string id=(string)box.SelectedItem;
                            if(MessageBox.Show(dialog,Translate("Remove guest")+" "+id+"?",dialog.Text,MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
                            try{if(ReadLanInvite("remove/"+id)=="OK")box.Items.Remove(id);}
                            catch(Exception){MessageBox.Show(dialog,Translate("Could not update the group."));}
                        };
                        dialog.Controls.Add(box);dialog.Controls.Add(kick);dialog.ShowDialog(this);
                    }
                }catch(Exception){SetStatus(Translate("Could not update the group."));}
            };
            codeRow.Controls.Add(roster);
            host.Controls.Add(codeRow);
            host.Controls.Add(Hint("Shared relay: Copy for the first guest, then New code for each additional guest. Each invite lasts 15 minutes."));

            // Servers on this network.
            var servers = Section(page, "Servers");
            servers.Controls.Add(Hint("Legacy compatible servers only. For Turismo7 LAN, paste your private invite under Account."));
            serverList = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Margin = new Padding(0, 6, 0, 0), BackColor = Color.Transparent };
            servers.Controls.Add(serverList);
            serverAddress = OnlineField(servers, "Server address (optional)", "");
            var serverButtons = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 10, 0, 0), BackColor = Color.Transparent };
            var findServers = new Button { Text = "Find servers", AutoSize = true, Margin = new Padding(0, 0, 10, 0) };
            findServers.Click += delegate { FindServers(null); };
            serverButtons.Controls.AddRange(new Control[] { findServers });
            servers.Controls.Add(serverButtons);

            // Play.
            var play = Section(page, "Play");
            onlineState = Hint("");
            play.Controls.Add(onlineState);
            // FEAT-RT-269. Keep the monitor usable while the game is running.
            var routes=new Button{Text=Translate("Network monitor"),AutoSize=true};
            routes.Click+=delegate{
                if(monitor==null||monitor.IsDisposed){
                    monitor=new RaceMonitor(state.Language==LauncherText.Portuguese,delegate{
                        var current=guest;
                        if(current!=null)return current.Snapshot();
                        if(sharingServer&&groupHosting)return ReadLanInvite("monitor");
                        return "";
                    },GuestInstall||!File.Exists(Path.Combine(root,"user","cloudflare-analytics.txt"))?null:(Func<string>)ReadUsage);
                    monitor.Show();
                }else{
                    if(monitor.WindowState==FormWindowState.Minimized)monitor.WindowState=FormWindowState.Normal;
                    monitor.Activate();
                }
            };
            play.Controls.Add(routes);
            var probe = new Button { Name = "CheckConnection", Text = Translate("Test connection"), AutoSize = true };
            var result = Hint(Translate("Checks the server or private session. Room visibility must be checked in GT7."));
            var history=new Button{Text=LocalText("Server history","Histórico de servidores"),AutoSize=true};
            history.Click+=delegate {
                try { string file=Path.Combine(root,"launcher","Servers.txt");
                    MessageBox.Show(this,File.Exists(file)?File.ReadAllText(file):"—",history.Text);
                } catch(Exception ex){MessageBox.Show(ex.Message);}
            };
            play.Controls.Add(history);
            play.Controls.Add(probe);
            play.Controls.Add(result);
            probe.Click += async delegate {
                probe.Enabled = false;
                var session = guest;
                result.Text = Translate("Testing connection...");
                try {
                    string endpoint = OnlinePlay.SelectedServer(OnlinePlay.Get(OnlinePlay.ReadIni(root), "online_server"), acceptedServer);
                    int colon = endpoint.LastIndexOf(':'), port;
                    if (session != null) {
                        var clock=System.Diagnostics.Stopwatch.StartNew();
                        bool alive = await System.Threading.Tasks.Task.Run(() => session.CheckSession());
                        clock.Stop();
                        var version=alive?await System.Threading.Tasks.Task.Run(()=>session.HostRelease()):null;
                        var rooms=version==LauncherVersion.Semantic?await System.Threading.Tasks.Task.Run(()=>session.Rooms()):null;
                        if (result.IsDisposed || guest != session) return;
                        var path = session.PathUdp;
                        result.Text = alive ? Translate("Private session active") + (path != null && path.Active ? " (UDP)" : " (TLS)") +
                            " · "+clock.ElapsedMilliseconds+" ms · "+(version==null?"v?":version==LauncherVersion.Semantic?"v"+version:"⚠ v"+version+" ≠ v"+LauncherVersion.Semantic) +
                            " · "+RoomText(rooms)
                            : Translate("Session unavailable. Ask the host for a new invite.");
                    } else if (GuestInstall) {
                        result.Text = Translate("Paste a new invite under Account.");
                    } else if (colon > 0 && int.TryParse(endpoint.Substring(colon + 1), out port) && port > 0 && port <= 65535) {
                        string address = endpoint.Substring(0, colon);
                        int ms = await System.Threading.Tasks.Task.Run(() => OnlinePlay.Ping(address, port));
                        RecordServer(root,endpoint,ms);
                        if (!result.IsDisposed) result.Text = (endpoint == OnlinePlay.LocalServer ? Translate("Local server") : Translate("Remote server"))
                            + " · " + (ms < 0 ? Translate("No UDP reply. Check hosting and the firewall.") : ms + " ms");
                    } else result.Text = Translate("Invalid server address.");
                } catch (Exception) {
                    if (!result.IsDisposed) result.Text = Translate("Connection test failed.");
                } finally { if (!probe.IsDisposed) probe.Enabled = true; }
            };
            if (GuestInstall || (!OnlinePlay.Enabled(root) && !Hosting)) { host.Visible = false; servers.Visible = false; }
            ShowInviteCode();
            RefreshOnline();
        }

        static readonly object historyLock=new object();
        internal static void RecordServer(string home,string endpoint,int ms){
            if(ms<0 || endpoint.Length>256 || endpoint.IndexOfAny(new[]{'\n','\r','\t','@','/','?'})>=0)return;
            lock(historyLock) try{
                string path=Path.Combine(home,"launcher","Servers.txt");
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var entries=File.Exists(path)?File.ReadAllLines(path):new string[0];
                File.WriteAllLines(path,new[]{endpoint+"\t"+ms+" ms\t"+DateTime.Now.ToString("g")}.Concat(entries.Where(v=>!v.StartsWith(endpoint+"\t"))).Take(12).ToArray());
            } catch(IOException){} catch(UnauthorizedAccessException){}
        }

        static Label FieldLabel(string text)
        {
            return new Label { Text = text, AutoSize = true, ForeColor = Dark.DimText, Tag = "heading", Margin = new Padding(0, 10, 0, 3) };
        }

        TextBox OnlineField(TableLayoutPanel parent, string label, string value)
        {
            parent.Controls.Add(FieldLabel(label));
            var field = new Card(Dark.Field) { AutoSize = false, Size = new Size(420, 32), Radius = 3, Edge = Color.Empty, Padding = new Padding(10, 7, 10, 6), Margin = new Padding(0, 0, 0, 2) };
            var box = new TextBox { Text = value, Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, Margin = new Padding(0) };
            field.Controls.Add(box);
            parent.Controls.Add(field);
            return box;
        }

        static bool ValidOnlineId(string id)
        {
            return id.Length >= 3 && id.Length <= 16 && id.All(c => (char.IsLetterOrDigit(c) && c < 128) || c == '-' || c == '_');
        }

        static Process[] Running(string name, string folder)
        {
            return Process.GetProcessesByName(name).Where(p =>
            {
                try { return String.Equals(Path.GetDirectoryName(p.MainModule.FileName), Path.GetFullPath(folder), StringComparison.OrdinalIgnoreCase); }
                catch (Exception) { return false; }
            }).ToArray();
        }

        // FEAT-RT-182: manage hosted sessions started with either package name.
        IEnumerable<Process> RunningServers()
        {
            return Running(Path.GetFileNameWithoutExtension(DistributionTools.ServerExecutable), ServerFolder)
                .Concat(Running(Path.GetFileNameWithoutExtension(DistributionTools.LegacyServerExecutable), ServerFolder));
        }

        bool Hosting { get { return RunningServers().Any() && Running("shadnet", ShadNetFolder).Length > 0; } }

        string InviteToken()
        {
            if (File.Exists(TokenPath))
            {
                string saved = File.ReadAllText(TokenPath).Trim();
                if (saved.Length == 12) return saved;
            }
            string token = OnlinePlay.NewToken();
            Directory.CreateDirectory(Path.GetDirectoryName(TokenPath));
            File.WriteAllText(TokenPath, token);
            return token;
        }

        /// The address in the box: a listed one, or one typed in (an IPv4 address).
        string SelectedAddress
        {
            get
            {
                if (hostAddress.SelectedIndex >= 0) return addresses[hostAddress.SelectedIndex].Key;
                string typed = hostAddress.Text.Trim().Split(' ')[0];
                IPAddress parsed;
                return IPAddress.TryParse(typed, out parsed) && parsed.AddressFamily == AddressFamily.InterNetwork ? typed : null;
            }
        }

        string NetLabel(string pt,string en,string es){
            return state.Language=="pt-BR"?pt:state.Language.StartsWith("es")?es:en;
        }
        string RoomText(string data){
            var v=(data??"").Split(' ');
            if(v.Length<3)return NetLabel("GT7 sem dados","GT7 status unknown","GT7 sin datos");
            return NetLabel("Salas abertas","Open rooms","Salas abiertas")+" "+v[1]+"/"+v[0]+" · "+
               (v[2]=="-1"?NetLabel("Atualize a lista no GT7","Refresh the GT7 lobby","Actualiza la lista en GT7"):
                NetLabel("Última busca do GT7 (60 s)","Last GT7 search (60 s)","Última búsqueda de GT7 (60 s)")+" · "+v[2]+
                (v[2]=="0"&&v[1]!="0"?NetLabel(" · Confira filtros e versões"," · Check filters and versions"," · Revisa filtros y versiones"):""));
        }
        static string FirewallState(){
            try{
                var type=Type.GetTypeFromProgID("HNetCfg.FwPolicy2");
                object policy=Activator.CreateInstance(type);
                try{
                    Func<string,object[],object> prop=(k,a)=>type.InvokeMember(k,System.Reflection.BindingFlags.GetProperty,null,policy,a);
                    int mask=(int)prop("CurrentProfileTypes",null);
                    bool enabled=false;
                    foreach(int n in new[]{1,2,4})if((mask&n)!=0 && (bool)prop("FirewallEnabled",new object[]{n})){
                        enabled=true;
                        if((bool)prop("BlockAllInboundTraffic",new object[]{n}))return "blocked";
                    }
                    return mask==0?"?":enabled?"on":"off";
                }finally{System.Runtime.InteropServices.Marshal.ReleaseComObject(policy);}
            }catch{return "?";}
        }
        static string GatewayState(){
            try{
                foreach(var nic in NetworkInterface.GetAllNetworkInterfaces()){
                    if(nic.OperationalStatus!=OperationalStatus.Up || (nic.NetworkInterfaceType!=NetworkInterfaceType.Ethernet && nic.NetworkInterfaceType!=NetworkInterfaceType.Wireless80211))continue;
                    var props=nic.GetIPProperties();
                    foreach(var gw in props.GatewayAddresses)foreach(var item in props.UnicastAddresses){
                        if(gw.Address.AddressFamily!=AddressFamily.InterNetwork || item.Address.AddressFamily!=AddressFamily.InterNetwork ||
                           !Turismo7.Lan.Wire.Same(item.Address,gw.Address,item.IPv4Mask))continue;
                        using(var u=new UdpClient(new IPEndPoint(item.Address,0))){
                            u.Client.ReceiveTimeout=1200;
                            u.Connect(gw.Address,5351);
                            u.Send(new byte[2],2);
                            IPEndPoint remote=null;
                            var p=u.Receive(ref remote);
                            if(p.Length!=12||p[0]!=0||p[1]!=128||p[2]!=0||p[3]!=0)return "?";
                            if(p[8]==100 && (p[9]&192)==64)return "cgnat";
                            return Turismo7.Lan.Wire.Internet(new IPAddress(new byte[]{p[8],p[9],p[10],p[11]}))?"public":"private";
                        }
                    }
                }
            }catch{}
            return "?";
        }
        static string ReadLanInvite(string command=null)
        {
            var request=(HttpWebRequest)WebRequest.Create("http://"+OnlinePlay.LocalServer+"/turismo7/lan/"+(command==null?"invite":"group/"+command));
            if(command!=null){request.Method="POST";request.ContentLength=0;}
            request.Proxy=null; request.AllowAutoRedirect=false; request.Timeout=4000;
            request.Headers["X-Turismo7-Launcher"]="1";
            using(var response=request.GetResponse())
            using(var reader=new StreamReader(response.GetResponseStream())) return reader.ReadToEnd().Trim();
        }
        void ShowInviteCode()
        {
            inviteCode.Text=sharingServer && !String.IsNullOrEmpty(lanInvite) ? Translate("Private invite ready") : "-";
        }
        void NewInviteCode()
        {
            // FEAT-RT-267: never restart an active group for another invite.
            if(sharingServer && groupHosting){
                try{
                    string next=ReadLanInvite("next");
                    if(next.Length==0){SetStatus(Translate("No free slots. Unused invites reserve a slot for 15 minutes."));return;}
                    lanInvite=next;ShowInviteCode();Clipboard.SetText(next);SetStatus(Translate("Invite code copied."));
                }catch(Exception){SetStatus(Translate("Could not update the group."));}
                return;
            }
            if (sharingServer && MessageBox.Show(this,"Restart hosting? The existing guest will disconnect.",
                LauncherVersion.Product,MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes) StartHosting();
        }

        void FindPublicAddress()
        {
            SetStatus("Asking api.ipify.org for this PC's internet address...");
            var thread = new Thread(delegate ()
            {
                string found = OnlinePlay.PublicAddress();
                PostIfAlive(this, new Action(delegate
                {
                    if (found == null) { SetStatus("Could not find this PC's internet address."); return; }
                    int index = addresses.FindIndex(a => a.Key == found);
                    if (index < 0)
                    {
                        addresses.Insert(0, new KeyValuePair<string, string>(found, "internet, ports forwarded"));
                        hostAddress.Items.Insert(0, found + "   (internet, ports forwarded)");
                        index = 0;
                    }
                    hostAddress.SelectedIndex = index;
                    SetStatus("This PC's internet address is " + found + ". Friends reach it once the router forwards the ports.");
                }));
            });
            thread.IsBackground = true;
            thread.Start();
        }

        void RefreshOnline()
        {
            if (InvokeRequired) { PostIfAlive(this, new Action(RefreshOnline)); return; }
            var ini = OnlinePlay.ReadIni(root);
            bool hosting = Hosting;
            hostState.Text = hosting && !sharingServer ? "Turismo7 - local server" : hosting ? "Hosting: the Turismo7 online services are running." : "Not hosting.";
            startHosting.Text = Translate(hosting ? "Restart session" : "Host session");
            stopHosting.Enabled = hosting;
            string server = OnlinePlay.SelectedServer(OnlinePlay.Get(ini, "online_server"), acceptedServer);
            string id = OnlinePlay.Get(ini, "online_id");

            if (!OnlinePlay.Enabled(root))
                onlineState.Text = "";
            // FEAT-RT-259: never probe an inherited address when opening Settings.
            else if (!OnlinePlay.SignedIn(root) || server.Length == 0)
                onlineState.Text = "Sign in to Turismo7 or play offline.";
            else if (server == "127.0.0.1:" + OnlinePlay.ServerPort)
                onlineState.Text = "Turismo7 - " + id + " (local)";
            else
            {
                string text = "Turismo7 - " + id + " (" + server + ")";
                onlineState.Text = text;
                int colon = server.LastIndexOf(':'), port;
                if (IsHandleCreated && colon > 0 && int.TryParse(server.Substring(colon + 1), out port) &&
                    port > 0 && port <= 65535)
                {
                    var label = onlineState;
                    var thread = new Thread(delegate ()
                    {
                        int ms = OnlinePlay.Ping(server.Substring(0, colon), port);
                        if(ms<0){Thread.Sleep(800);ms=OnlinePlay.Ping(server.Substring(0,colon),port);}
                        RecordServer(root,server,ms);
                        PostIfAlive(this, new Action(delegate
                        {
                            if (label == onlineState && !label.IsDisposed && label.Text == text) label.Text = text + (ms < 0 ? " Ping: no answer." : " Ping: " + ms + " ms.");
                        }));
                    });
                    thread.IsBackground = true;
                    thread.Start();
                }
            }
            onlineState.Visible = onlineState.Text.Length > 0;
            // FEAT-RT-265: report only a confirmed UDP path.
            if (GuestInstall) onlineState.Text = guest==null ? Translate("Online - paste invite in Account") : "Online - "+guest.Id+(guest.PathUdp==null?"":guest.PathUdp.Active?" (UDP)":" (TLS)");
            if (accountState != null)
            {
                if (GuestInstall) {
                    signOut.Visible=false;
                    accountState.Text=guest==null?Translate("Paste your Turismo7 invite below."):"Online - "+guest.Id;
                    accountId.Text=guest==null?"":guest.Id;
                    return;
                }
                accountState.Text = !OnlinePlay.SignedIn(root) ? "Not signed in. You can play offline without an account."
                    : "Signed in as " + id + (!HasAccount ? ". Join a friend or host your own server to play online." :
                                              server.StartsWith("127.0.0.1") ? " on this PC's server." : " on the server at " + server + ".");
                signOut.Enabled = OnlinePlay.SignedIn(root);
                accountId.Text = OnlinePlay.SignedIn(root) ? id : "";
            }
        }

        /// The GT7 profile's online settings. game_log=1 turns on the hooks that also sign GT7 in to
        /// the server; online_address is this PC's address for other players (a VPN address);
        /// without it the game uses the one on its route to the server.
        void UseServer(string id, string server, string ownAddress)
        {
            OnlinePlay.WriteIni(root, new Dictionary<string, string> {
                { "online", "1" }, { "online_id", id }, { "online_server", server }, { "online_address", ownAddress }, { "game_log", "1" } });
        }

        /// Starts shadNet and RyGTServer (with the invite token), makes this player's account and
        /// points the game at this PC.
        void StartHosting(Action done = null, bool share = true)
        {
            if(GuestInstall || guest!=null || preparingServer)return;
            if (share && Running("Gran Turismo 7",root).Length>0) { MessageBox.Show(this,Translate("Close GT7 before restarting hosting.")); return; }
            if (!OnlinePlay.SignedIn(root)) { AskForSignIn(delegate { RefreshOnline(); StartHosting(done, share); }); return; }
            string id = accountId.Text.Trim();
            if (!ValidOnlineId(id)) { AskForOnlineId(); return; }
            string shadnetExe = Path.Combine(ShadNetFolder, "shadnet.exe"), serverExe = DistributionTools.Server(ServerFolder);
            if (!File.Exists(shadnetExe) || !File.Exists(serverExe))
            {
                MessageBox.Show(this, "Hosting requires the Turismo7 server and the bundled sign-in service.");
                return;
            }
            // A VPN address is this PC's address for the other players too; an internet or LAN one
            // is not (the game finds its own on the route to the server).
            bool cloud=share && sharedRelay!=null && sharedRelay.Checked;
            // FEAT-RT-268. Explicit consent per hosted session.
            bool hybrid=false;
            if(cloud){
                var choice=MessageBox.Show(this,Translate("Prefer direct UDP? Players who opt in can see each other's public IP. Yes: hybrid. No: relay only. Cancel: stop."),LauncherVersion.Product,MessageBoxButtons.YesNoCancel,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2);
                if(choice==DialogResult.Cancel)return;
                hybrid=choice==DialogResult.Yes;
                try{Turismo7.Lan.Wire.Shared.Settings();}
                catch(Exception){MessageBox.Show(this,Translate("Shared relay not configured for this host."));return;}
            }
            bool auto=!cloud && share && automatic!=null && automatic.Checked;
            if(auto && MessageBox.Show(this,Translate("Allow incoming IPv6 or IPv4 and a temporary NAT-PMP mapping? The invite contains your network addresses. Share privately."),
                LauncherVersion.Product,MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            bool mediated=cloud || auto || (share && relayLocal!=null && relayLocal.Checked);
            string address = mediated?null:SelectedAddress;
            IPAddress bind;
            if(share && !mediated && (!IPAddress.TryParse(address,out bind) || Turismo7.Lan.Wire.Select(bind,true)==null)){
                MessageBox.Show(this,"Select the IPv4 address of your Tailscale, Wi-Fi or Ethernet connection in Online.");
                return;
            }
            string external=share && !mediated && internetIp!=null ? internetIp.Text.Trim() : "";
            if(external.Length>0){
                IPAddress ip;
                if(!IPAddress.TryParse(external,out ip) || ip.ToString()!=external || !Turismo7.Lan.Wire.Internet(ip) ||
                   Turismo7.Lan.Wire.Overlay(IPAddress.Parse(address))){
                    MessageBox.Show(this,Translate("Select Wi-Fi or Ethernet and enter a public IPv4."));return;
                }
                if(MessageBox.Show(this,Translate("Allow a direct invite on TCP 17892? Your guest will see your public IP. Share only with a trusted player.")+" "+external,
                   LauncherVersion.Product,MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            }
            groupHosting=cloud;lanInvite=null;
            if (preparingServer) return;
            preparingServer = true;

            startHosting.Enabled = false;
            hostState.Text = "Starting...";
            var thread = new Thread(delegate ()
            {
                string problem = null;
                try
                {
                    OnlinePlay.EnsureDirectory();
                    string localPass = OnlinePlay.FreshPass(root);
                    if (String.IsNullOrEmpty(localPass)) throw new InvalidOperationException("Sign in to Turismo7 again.");
                    if (!RunningServers().Any() && OnlinePlay.PortOpen("127.0.0.1", OnlinePlay.ServerPort))
                        throw new InvalidOperationException("The Turismo7 server port is in use.");
                    // shadNet: left running if it already is (it keeps players signed in).
                    if (Running("shadnet", ShadNetFolder).Length == 0)
                    {
                        if (OnlinePlay.PortOpen("127.0.0.1", OnlinePlay.ShadNetPort))
                            throw new InvalidOperationException("The sign-in port is in use.");
                        EnsureShadNetKeys();
                        // A shadNet that was not closed normally leaves a lock that stops the next one starting.
                        string stale = Path.Combine(ShadNetFolder, "worlds.cfg.running");
                        if (File.Exists(stale)) File.Delete(stale);
                        Process.Start(new ProcessStartInfo(shadnetExe) { WorkingDirectory = ShadNetFolder, WindowStyle = ProcessWindowStyle.Minimized });
                    }
                    if (!OnlinePlay.WaitForPort(OnlinePlay.ShadNetPort, 20)) throw new InvalidOperationException("shadNet did not start (see its window).");
                    // RyGTServer: restarted so it has the current invite token (rooms are kept in
                    // server-data\gt7\rooms.json across the restart).
                    foreach (var old in RunningServers()) { try { old.Kill(); old.WaitForExit(3000); } catch (Exception) { } }
                    // FIX-GTS-271: GT7's online keys are read from the player's own eboot.bin.
                    string eboot = GameFile("eboot.bin");
                    Process.Start(new ProcessStartInfo(serverExe, "--data \"" + ServerData + "\" --invite " + InviteToken() + " --shadnet \"" + ShadNetFolder + "\" --require-pass --local-authority --no-capture" +
                                                                  (cloud?(hybrid?" --shared-relay --hybrid":" --shared-relay"):auto?" --auto-invite":mediated?" --relay-local":share ? " --lan "+address+(external.Length>0?" --direct "+external:"") : " --loopback") +
                                                                  (eboot != null ? " --gt7-eboot \"" + eboot + "\"" : ""))
                    { WorkingDirectory = ServerFolder, WindowStyle = ProcessWindowStyle.Minimized });
                    if (!OnlinePlay.WaitForPort(OnlinePlay.ServerPort, 15)) throw new InvalidOperationException(auto?Translate("No automatic route. Check IPv6 and NAT-PMP or switch hosts."):"The online server did not start (see its window).");

                    // This player's account, made the same way as a friend's. Always asked for: a
                    // new server (fresh shadNet database) has no account yet even when users.json
                    // has a password, so that password is offered for it.
                    var reply = OnlinePlay.Get("http://" + OnlinePlay.LocalServer + "/rygt/invite/join?token=" + InviteToken() +
                                               "&online=" + Uri.EscapeDataString(id) + "&secret=" + OnlinePlay.Secret(root) + "&pass=" + Uri.EscapeDataString(localPass), 15000);
                    if (OnlinePlay.Text(reply, "result") != "True") throw new InvalidOperationException(OnlinePlay.Text(reply, "message"));
                    OnlinePlay.SetAccount(root, id, OnlinePlay.Text(reply, "password"));
                    acceptedServer = null;
                    UseShadNet("127.0.0.1");
                    if (share) {
                        lanInvite=ReadLanInvite();
                        if (!lanInvite.StartsWith((cloud?(hybrid?"T7C3":"T7C2"):auto?"T7A2":mediated?"T7R1":external.Length>0?"T7D1:"+external:Turismo7.Lan.Wire.Prefix(IPAddress.Parse(address))+":"+address)+":",StringComparison.Ordinal)) throw new IOException("LAN invite unavailable.");
                    }
                    UseServer(id, OnlinePlay.LocalServer, mediated?Turismo7.Lan.Wire.RelayHost.ToString():share ? (external.Length>0?external:address) : null);
                }
                catch (Exception e) { problem = e.Message; }
                PostIfAlive(this, new Action(delegate
                {
                    localAccountReady = problem == null;
                    sharingServer = problem == null && share;
                    startHosting.Enabled = true;
                    RefreshOnline();
                    ShowInviteCode();
                    preparingServer = false;
                    if (problem != null)
                    {
                        hostState.Text = "Could not start hosting: " + problem;
                        if (done != null) MessageBox.Show(this, hostState.Text);
                        return;
                    }
                    SetStatus(cloud?Translate("Shared relay connected. Copy the private invite."):auto?Translate("Invite ready. Connectivity is checked when joining."):mediated?Translate("Local relay active. Test on this PC only."):share ? "Hosting. Send friends the invite code, then press Play online." : "Turismo7 - local server");
                    if (done != null) done();
                }));
            });
            thread.IsBackground = true;
            thread.Start();
        }

        /// A released shadnet.cfg has its keys blank (each host's must be its own): the key
        /// RyGTServer makes accounts with and the registration key get random values here, once.
        void EnsureShadNetKeys()
        {
            string config = Path.Combine(ShadNetFolder, "shadnet.cfg");
            if (!File.Exists(config)) return;
            var lines = File.ReadAllLines(config);
            bool changed = false;
            for (int i = 0; i < lines.Length; ++i)
            {
                foreach (string key in new[] { "MemberApiKey", "RegistrationSecretKey" })
                {
                    if (lines[i].Trim() != key + "=") continue;
                    var bytes = new byte[24];
                    using (var random = RandomNumberGenerator.Create()) random.GetBytes(bytes);
                    lines[i] = key + "=" + string.Concat(bytes.Select(b => b.ToString("x2")));
                    changed = true;
                }
            }
            if (changed) File.WriteAllLines(config, lines);
        }

        void StopHosting()
        {
            sharingServer = false;
            ShowInviteCode();
            foreach (var process in RunningServers().Concat(Running("shadnet", ShadNetFolder)))
            {
                try { process.Kill(); process.WaitForExit(3000); } catch (Exception) { }
            }
            // A killed shadNet leaves its lock behind; the next start removes it.
            RefreshOnline();
            SetStatus("Stopped hosting.");
        }

        /// GT7's PSN sign-in goes to the shadNet at this address.
        void UseShadNet(string host)
        {
            WriteSetting("General", "shad_net_enabled", true);
            WriteSetting("General", "connected_to_network", true);
            WriteSetting("General", "shadnet_server", host + ":" + OnlinePlay.ShadNetPort);
            WriteSetting("General", "shadnet_webapi_server", "http://" + host + ":" + OnlinePlay.ShadNetWebApiPort);
        }

        /// A server in the list: its name and a Join button, which joins it and starts the game.
        Control ServerRow(string code, string name)
        {
            var row = new Card(Dark.Field) { AutoSize = false, Size = new Size(520, 52), Radius = 3, Edge = Color.Empty, Padding = new Padding(14, 8, 8, 8), Margin = new Padding(0, 0, 0, 6) };
            var title = new Label { Text = name, AutoEllipsis = true, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = Dark.Semibold(10f) };
            var join = new Button { Text = "Join", Tag = "accent", Dock = DockStyle.Right, Width = 96 };
            var ping = new Label { Text = "...", Dock = DockStyle.Right, Width = 90, TextAlign = ContentAlignment.MiddleRight, ForeColor = Dark.DimText };
            string host, token;
            int port;
            if (OnlinePlay.ReadCode(code, out host, out port, out token))
            {
                var pinging = new Thread(delegate ()
                {
                    int ms = OnlinePlay.Ping(host, port);
                    PostIfAlive(ping, new Action(delegate { ping.Text = ms < 0 ? "no answer" : ms + " ms"; }));
                });
                pinging.IsBackground = true;
                pinging.Start();
            }
            join.Click += delegate
            {
                joinCode.Text = code;
                Join(PlayWithServer);
            };
            row.Controls.Add(title);
            row.Controls.Add(ping);
            row.Controls.Add(join);
            return row;
        }

        /// Lists the servers found; `then`, when given, joins the first one.
        void FindServers(Action then)
        {
            string typed = serverAddress.Text.Trim();
            IPAddress parsed;
            string address = IPAddress.TryParse(typed, out parsed) ? typed : null;
            if (typed.Length > 0 && address == null) { MessageBox.Show(this, "A server address looks like 192.168.1.20."); return; }
            SetStatus("Looking for servers...");
            var thread = new Thread(delegate ()
            {
                var found = OnlinePlay.FindServers(address);
                if (then == null && address == null)
                {
                    try { OnlinePlay.EnsureDirectory(); found.AddRange(OnlinePlay.PublicServers()); }
                    catch (Exception ex) { PostIfAlive(this, new Action(delegate { SetStatus(ex.Message); })); }
                }
                PostIfAlive(this, new Action(delegate
                {
                    serverList.Controls.Clear();
                    foreach (var server in found) serverList.Controls.Add(ServerRow(server.Key, server.Value));
                    Dark.Apply(serverList);
                    SetStatus(found.Count == 0 ? "No servers found on your network." : found.Count + " server(s) found.");
                    if (then == null) return;
                    if (found.Count == 0) { MessageBox.Show(this, "No servers found. Is the host's server running, on the same network, and allowed through their firewall?"); return; }
                    joinCode.Text = found[0].Key;
                    Join(then);
                }));
            });
            thread.IsBackground = true;
            thread.Start();
        }

        void JoinLan(Action done)
        {
            if (preparingServer || guest!=null || Running("Gran Turismo 7",root).Length>0) return;
            if (!GuestInstall) { ChooseOnlineMode("guest"); return; }
            LanGuest pending;
            try { pending=new LanGuest(joinCode.Text); }
            catch(ArgumentException ex){joinState.Text=ex.Message;return;}
            if(pending.Hybrid){
                var choice=MessageBox.Show(this,"turismo7-pilot."+pending.Pilot+".workers.dev\n"+Translate("Prefer direct UDP? Players who opt in can see each other's public IP. Yes: hybrid. No: relay only. Cancel: stop."),LauncherVersion.Product,MessageBoxButtons.YesNoCancel,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2);
                if(choice==DialogResult.Cancel)return;
                pending.Hybrid=choice==DialogResult.Yes;
            }
            else if(MessageBox.Show(this,pending.SharedRelay?Translate("Join through this shared relay?")+" turismo7-pilot."+pending.Pilot+".workers.dev":pending.Paths!=null?Translate("Connect to this player over the internet?"):pending.Host.Equals(Turismo7.Lan.Wire.RelayHost)?Translate("Join this local relay test?"):Translate("Join this Turismo7 host?")+" "+pending.Host,
                LauncherVersion.Product,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            preparingServer=true;
            joinState.Text="Connecting to Turismo7...";
            var worker=new Thread(delegate() {
                string error=null;
                try{pending.Start();}
                catch(Exception ex){error=pending.Paths!=null && ex.Message=="No reachable IPv6 or IPv4 path."?Translate(ex.Message):ex.GetBaseException().Message;}
                if(IsDisposed || !IsHandleCreated){pending.Dispose();return;}
                BeginInvoke(new Action(delegate{
                    preparingServer=false;
                    if(error!=null){pending.Dispose();joinState.Text=error;return;}
                    try {
                        OnlinePlay.SetAccount(root,pending.Id,pending.Password);
                        UseShadNet("127.0.0.1");
                        UseServer(pending.Id,OnlinePlay.LocalServer,pending.Host.Equals(Turismo7.Lan.Wire.RelayHost)?Turismo7.Lan.Wire.Slot(pending.Slot).ToString():pending.Local.Equals(IPAddress.Any)?null:pending.Local.ToString());
                        guest=pending;
                        joinCode.Text="";
                        joinState.Text=Translate("Connected. Press Play, then Multiplayer > Lobby.");
                        RefreshOnline();
                    } catch(Exception e){pending.Dispose();guest=null;joinState.Text=e.Message;return;}
                    if(done!=null)done();
                }));
            }) {IsBackground=true};
            worker.Start();
        }

        void Join(Action done = null)
        {
            // FEAT-RT-261: internet invites use the isolated guest profile too.
            if (GuestInstall || joinCode.Text.Trim().StartsWith("T7C3:",StringComparison.Ordinal) || joinCode.Text.Trim().StartsWith("T7C2:",StringComparison.Ordinal) || joinCode.Text.Trim().StartsWith("T7C1:",StringComparison.Ordinal) || joinCode.Text.Trim().StartsWith("T7A2:",StringComparison.Ordinal) || joinCode.Text.Trim().StartsWith("T7A1:",StringComparison.Ordinal) || joinCode.Text.Trim().StartsWith("T7R1:",StringComparison.Ordinal) || joinCode.Text.Trim().StartsWith("T7D1:",StringComparison.Ordinal) || joinCode.Text.Trim().StartsWith("T7I1:",StringComparison.Ordinal) || joinCode.Text.Trim().StartsWith("T7L1:",StringComparison.Ordinal)) {JoinLan(done);return;}
            if (!OnlinePlay.SignedIn(root)) { AskForSignIn(delegate { RefreshOnline(); Join(done); }); return; }
            string id = accountId.Text.Trim(), host, token;
            int port;
            if (!ValidOnlineId(id)) { AskForOnlineId(); return; }
            if (!OnlinePlay.ReadCode(joinCode.Text, out host, out port, out token))
            {
                MessageBox.Show(this, Translate("Enter an invite code in the format XXXXX-XXXXX-XXXXX-XXXXX."));
                return;
            }
            if (host == "127.0.0.1" && port == OnlinePlay.ServerPort) { StartHosting(done, false); return; }
            if (MessageBox.Show(this, "Connect to " + host + ":" + port + " for this session? Only join a trusted server. The invite uses HTTP.",
                LauncherVersion.Product, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            // Over a VPN, this PC's VPN address is its address for the other players.
            string vpnAddress = OnlinePlay.LocalAddresses()
                .Where(a => new[] { "Radmin VPN", "Tailscale", "ZeroTier", "Hamachi" }.Contains(a.Value))
                .Select(a => a.Key).FirstOrDefault(a => a.Split('.')[0] == host.Split('.')[0]);
            if (preparingServer) return;
            preparingServer = true;
            joinState.Text = "Contacting " + host + "...";
            var thread = new Thread(delegate ()
            {
                string result;
                bool joined = false;
                try
                {
                    var reply = OnlinePlay.JoinCompatible(root, id, host, port, token);
                    if (OnlinePlay.Text(reply, "result") != "True") throw new InvalidOperationException(OnlinePlay.Text(reply, "message"));
                    OnlinePlay.SetAccount(root, id, OnlinePlay.Text(reply, "password"));
                    UseShadNet(host);
                    UseServer(id, host + ":" + port, vpnAddress);
                    localAccountReady = false;
                    acceptedServer = host + ":" + port;
                    result = "Joined " + host + " as " + id + ". Press Play online.";
                    joined = true;
                }
                catch (WebException e)
                {
                    result = "Could not reach " + host + ":" + port + " (" + e.Message + "). Is your friend hosting, with the ports " +
                             "forwarded or on the same VPN as you?";
                }
                catch (Exception e) { result = "Could not join: " + e.Message; }
                PostIfAlive(this, new Action(delegate
                {
                    preparingServer = false;
                    joinState.Text = result;
                    RefreshOnline();
                    SetStatus(result);
                    if (done == null) return;
                    if (joined) done(); else MessageBox.Show(this, result);
                }));
            });
            thread.IsBackground = true;
            thread.Start();
        }

        /// Offline needs no account or server: GT7.exe has the Offline mode patch either way, and
        /// without a network GT7 does not wait for a sign-in.
        // FEAT-RT-259: never auto-join a server from a previous launcher session.
        string acceptedServer;
        void GoOffline()
        {
            acceptedServer = null;
            if(guest!=null){guest.Dispose();guest=null;}
            OnlinePlay.WriteIni(root, new Dictionary<string, string> { { "online", "0" } });
            WriteSetting("General", "shad_net_enabled", false);
            WriteSetting("General", "connected_to_network", false);
            RefreshOnline();
        }

        /// Going online without an account: Play points to the Account page.
        bool NeedsAccount { get { return OnlinePlay.Get(OnlinePlay.ReadIni(root), "online") != "0" && !HasAccount; } }

        bool HasAccount
        {
            get
            {
                var ini = OnlinePlay.ReadIni(root);
                string id = OnlinePlay.Get(ini, "online_id");
                return OnlinePlay.SignedIn(root) && OnlinePlay.Get(ini, "online_server").Length > 0 && OnlinePlay.StoredPassword(root, id) != null;
            }
        }

        /// The online account window: sign in or create an account (the website's form does the same).
        /// `done` runs once signed in; Cancel leaves everything as it was.
        void AskForSignIn(Action done)
        {
            // FEAT-RT-259: a visible email field belongs only to the registration flow.
            bool pt = this.state.Language == LauncherText.Portuguese;
            using (var form = new Form { Text = pt ? "Conta do Turismo7" : "Turismo7 account", FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false,
                StartPosition = FormStartPosition.CenterParent, ClientSize = new Size(480, 422), BackColor = Dark.Panel })
            {
                var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(16), BackColor = Color.Transparent };
                var prompt = Hint("");
                prompt.MaximumSize = new Size(420, 0);
                layout.Controls.Add(prompt);
                var id = OnlineField(layout, pt ? "ID online" : "Online ID", OnlinePlay.Get(OnlinePlay.ReadIni(root), "online_id"));
                var password = OnlineField(layout, pt ? "Senha (mínimo de 8 caracteres)" : "Password (at least 8 characters)", "");
                password.UseSystemPasswordChar = true;
                var email = OnlineField(layout, pt ? "E-mail" : "Email", "");
                var emailLabel = layout.Controls[layout.Controls.Count - 2];
                var buttons = new FlowLayoutPanel { AutoSize = true, WrapContents = true, MaximumSize = new Size(440, 0), Margin = new Padding(0, 12, 0, 0), BackColor = Color.Transparent };
                var submit = new Button { Name = "submit", AutoSize = true, Tag = "accent" };
                var toggle = new Button { Name = "switchMode", AutoSize = true };
                var cancel = new Button { Text = pt ? "Cancelar" : "Cancel", AutoSize = true, DialogResult = DialogResult.Cancel };
                buttons.Controls.AddRange(new Control[] { submit, toggle, cancel });
                layout.Controls.Add(buttons);
                var state = Hint("");
                state.MaximumSize = new Size(420, 0);
                layout.Controls.Add(state);
                form.Controls.Add(layout);
                form.CancelButton = cancel;
                bool register = String.IsNullOrWhiteSpace(id.Text);
                Action mode = delegate {
                    emailLabel.Visible = email.Parent.Visible = register;
                    prompt.Text = register ? (pt ? "Crie uma conta local neste PC." : "Create a local account on this PC.")
                        : (pt ? "Entre com uma conta criada neste PC." : "Sign in with an account created on this PC.");
                    submit.Text = register ? (pt ? "Criar conta" : "Create account") : (pt ? "Entrar" : "Sign in");
                    toggle.Text = register ? (pt ? "Já tenho conta" : "I have an account") : (pt ? "Sou novo" : "New here?");
                    state.Text = "";
                    form.AcceptButton = submit;
                };
                mode();
                toggle.Click += delegate { register = !register; mode(); id.Focus(); };
                Action<bool> send = delegate (bool making)
                {
                    string name = id.Text.Trim(), mail = email.Text.Trim();
                    if (!ValidOnlineId(name)) { state.Text = pt ? "Use de 3 a 16 letras, números, hífen ou sublinhado." : "An online ID is 3-16 letters, digits, - or _."; return; }
                    if (password.Text.Length < 8) { state.Text = pt ? "A senha precisa de pelo menos 8 caracteres." : "A password is at least 8 characters."; return; }
                    if (making && mail.IndexOf('@') <= 0) { state.Text = pt ? "Informe o e-mail para criar a conta." : "New accounts need an email."; return; }
                    state.Text = pt ? "Conectando ao serviço local..." : "Contacting the account service...";
                    form.Update();
                    form.UseWaitCursor = true;
                    try
                    {
                        string key = OnlinePlay.AccountKey(name, password.Text);
                        var values = new Dictionary<string, object> { { "online", name }, { "password", key } };
                        if (making) values["email"] = mail;
                        OnlinePlay.EnsureDirectory();
                        var reply = OnlinePlay.Post(OnlinePlay.AccountService + (making ? "register" : "check"), values, 15000);
                        if (OnlinePlay.Text(reply, "result") != "True")
                        {
                            string message = OnlinePlay.Text(reply, "message");
                            if (message == "Wrong online ID or password.")
                                message = pt ? "ID ou senha incorretos. Para criar uma conta, escolha Sou novo." : "Wrong ID or password. To register, choose New here?";
                            if (message == "That online ID or email already has an account.")
                                message = pt ? "ID ou e-mail já cadastrado. Escolha Já tenho conta para entrar." : "ID or email already registered. Choose I have an account to sign in.";
                            if (pt && message == "That email does not look right.") message = "Confira o endereço de e-mail.";
                            state.Text = message;
                            return;
                        }
                        OnlinePlay.WriteIni(root, new Dictionary<string, string> { { "online_id", OnlinePlay.Text(reply, "online") },
                            { "online_server", "127.0.0.1:" + OnlinePlay.ServerPort }, { "online_address", null }, { "turismo7_account_key", key }, { "turismo7_account_pass", OnlinePlay.Text(reply, "pass") } });
                        localAccountReady = false;
                        acceptedServer = null;
                        form.DialogResult = DialogResult.OK;
                    }
                    catch (Exception e) { state.Text = e is WebException ? "Start the local Turismo7 account service and try again." : e.Message; }
                    finally { form.UseWaitCursor = false; }
                };
                submit.Click += delegate { send(register); };
                Dark.Apply(form);
                if (form.ShowDialog(this) == DialogResult.OK) done();
            }
        }

        /// community.txt in the installation folder holds the invite code of a shared server: players then
        /// only pick a name. Without the file the window offers joining and hosting.
        string CommunityCode
        {
            get
            {
                string path = Path.Combine(root, "community.txt");
                if (!File.Exists(path)) return null;
                string code = File.ReadAllText(path).Trim(), host, token;
                int port;
                return OnlinePlay.ReadCode(code, out host, out port, out token) ? code : null;
            }
        }

        /// Hosting and joining use the Account page's online ID.
        void AskForOnlineId()
        {
            MessageBox.Show(this, "Set your online ID in Settings > Account first (3-16 letters, digits, - or _).", LauncherVersion.Product);
            ShowSettings("Account");
            accountId.Focus();
        }

        Label accountState;
        Button signOut;

        /// The Account page: makes the player's online account (on a friend's server with their
        /// invite code, or on this PC's own server), shows it and signs out. Nothing asks for an
        /// account at start: offline needs none, and Online on Play points here when there is none.
        void BuildAccountPage()
        {
            var page = NewPage("Account", "Account",
                "Your online account for playing with friends. Offline play needs no account.");
            var status = Section(page, "Status");
            accountState = Hint("");
            status.Controls.Add(accountState);
            signOut = new Button { Text = "Sign out", AutoSize = true, Margin = new Padding(0, 10, 0, 0) };
            signOut.Click += delegate
            {
                if (MessageBox.Show(this, "Sign out? Play then starts GT7 offline. Your account stays yours; sign in again to use it.",
                                    "Sign out", MessageBoxButtons.OKCancel) != DialogResult.OK)
                    return;
                OnlinePlay.WriteIni(root, new Dictionary<string, string> { { "online_server", "" }, { "turismo7_account_key", null }, { "turismo7_account_pass", null } });
                GoOffline();
            };
            var signInButton = new Button { Text = "Sign in or create account", AutoSize = true, Tag = "accent", Margin = new Padding(0, 10, 10, 0) };
            signInButton.Click += delegate { AskForSignIn(RefreshOnline); };
            var statusButtons = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0), BackColor = Color.Transparent };
            statusButtons.Controls.AddRange(new Control[] { signInButton, signOut });
            status.Controls.Add(statusButtons);

            var create = Section(page, "Join or host");
            var intro = Hint("Turismo7 hosts on this PC by default. Use an invite to join a compatible server.");
            create.Controls.Add(intro);
            accountId = OnlineField(create, "Your online ID", OnlinePlay.Get(OnlinePlay.ReadIni(root), "online_id"));
            accountId.ReadOnly = true;  // the signed-in account's
            // Joining a friend lives here only (it was the Online page's "Join a friend").
            if(GuestInstall) create.Controls.Add(Hint("Enter the invite code your friend sees in Turismo7. It points GT7 at their server."));
            if(GuestInstall) joinCode = OnlineField(create, "Invite code (to join a friend)", "");
            else { joinCode=new TextBox{Visible=false};create.Controls.Add(joinCode); }
            var buttons = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 12, 0, 0), BackColor = Color.Transparent };
            var joinFriend = new Button { Text = "Join friend", AutoSize = true, Tag = "accent", Margin = new Padding(0, 0, 10, 0) };
            var hostOwn = new Button { Text = "Host my own server", AutoSize = true, Margin = new Padding(0) };
            joinFriend.Click += delegate
            {
                Join(RefreshOnline);
            };
            hostOwn.Click += delegate
            {
                StartHosting(RefreshOnline);
            };
            buttons.Controls.AddRange(new Control[] { hostOwn, joinFriend });
            create.Controls.Add(buttons);
            joinState = Hint("");
            create.Controls.Add(joinState);
            if(GuestInstall) create.Controls.Add(Hint("Keep the launcher open while playing. The guest joins from Multiplayer > Lobby."));
            joinCode.MaxLength=200;
            joinCode.UseSystemPasswordChar=true;
            if(!GuestInstall){joinCode.Visible=false;joinFriend.Visible=false;hostOwn.Visible=OnlinePlay.Enabled(root);}
            if(GuestInstall){
                statusButtons.Visible=false;
                hostOwn.Visible=false;
                intro.Text=Translate("Turismo7 - paste the private invite from the host.");
                joinFriend.Text=state.Language==LauncherText.Portuguese?"Entrar por convite":"Join by invite";
            }
            RefreshOnline();
        }

        /// The Play button: online or offline as the Online play switch says.
        void PlayFromSwitch()
        {
            if (preparingServer) return;
            if (OnlinePlay.Enabled(root)) { PlayWithServer(); return; }
            GoOffline();
            PlayGt7();
        }

        /// Play: needs an account (see the Account page), starts this PC's server if the game uses it, and warns
        /// when a friend's server cannot be reached (GT7 takes ages to load without one).
        async void PlayWithServer()
        {
            if (preparingServer) return;
            if (!OnlinePlay.Enabled(root)) { GoOffline(); PlayGt7(); return; }
            if (GuestInstall) {
                var session = guest;
                bool connected = false;
                if (session != null) {
                    preparingServer = true;
                    try { connected = await System.Threading.Tasks.Task.Run(() => session.CheckSession()); }
                    catch (Exception) { connected = false; }
                    finally { preparingServer = false; }
                    if (IsDisposed || Disposing || session != guest) return;
                }
                if (!connected) {
                    SetStatus(Translate("Paste a new invite under Account."));
                    if(guest!=null){guest.Dispose();guest=null;}
                    ShowSettings("Account");RefreshOnline();return;
                }
                UseShadNet("127.0.0.1");PlayGt7();return;
            }
            if (!OnlinePlay.SignedIn(root))
            {
                AskForSignIn(delegate { RefreshOnline(); PlayFromSwitch(); });
                return;
            }
            string saved = OnlinePlay.Get(OnlinePlay.ReadIni(root), "online_server");
            string server = OnlinePlay.SelectedServer(saved, acceptedServer);
            if (server == OnlinePlay.LocalServer)
            {
                if (Hosting && HasAccount && saved == server && localAccountReady) { UseShadNet("127.0.0.1"); PlayGt7(); return; }
                StartHosting(PlayGt7, false);
                return;
            }
            if (!HasAccount) { ShowSettings("Account"); return; }
            UseShadNet(server.Substring(0, server.LastIndexOf(':')));
            preparingServer = true;
            SetStatus("Checking the server at " + server + "...");
            var thread = new Thread(delegate ()
            {
                int colon = server.LastIndexOf(':'), port;
                bool open = colon > 0 && int.TryParse(server.Substring(colon + 1), out port) && OnlinePlay.PortOpen(server.Substring(0, colon), port);
                PostIfAlive(this, new Action(delegate
                {
                    preparingServer = false;
                    if (open || MessageBox.Show(this, "The server at " + server + " is not answering, so GT7 will take a long time to load. Play anyway?",
                                                LauncherVersion.Product, MessageBoxButtons.YesNo) == DialogResult.Yes) PlayGt7();
                }));
            });
            thread.IsBackground = true;
            thread.Start();
        }

        /// Windows Firewall rules for GT7.exe (the game itself: the other players' games connect to it)
        /// and the host's server ports, on every network type (a VPN often counts as public).
        void AllowThroughFirewall()
        {
            // The launcher asks Windows (one UAC prompt) to run itself with --allow-firewall, which
            // adds the rules with netsh directly; see OnlinePlay.AddFirewallRules.
            try
            {
                var info = new ProcessStartInfo(Application.ExecutablePath, "--allow-firewall \"" + Exe + "\"") { Verb = "runas", UseShellExecute = true };
                using (var process = Process.Start(info))
                {
                    if (!process.WaitForExit(30000)) { SetStatus("Firewall not changed: netsh did not finish."); return; }
                    if (process.ExitCode != 0) { SetStatus("Firewall not changed: netsh reported an error."); return; }
                }
                SetStatus("Windows Firewall now allows online play.");
            }
            catch (Exception e) { SetStatus("Firewall not changed: " + e.Message); }
        }
    }
}
