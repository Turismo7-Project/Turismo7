// SPDX-License-Identifier: GPL-2.0-only
// FEAT-RT-260: session-only guest tunnel. The code is not written to the profile.
using System;
using System.IO;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Collections.Generic;
using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;
using Turismo7.Lan;

namespace Turismo7
{
    sealed class LanGuest : IDisposable
    {
        internal readonly IPAddress Host,Local;
        // FEAT-RT-262
        internal readonly string Pilot;
        // FEAT-RT-267: retain old invite support.
        internal bool Hybrid; // FEAT-RT-268
        internal Wire.Mesh Mesh;
        // FEAT-RT-269: loss of monitoring must not interrupt game traffic.
        internal volatile Wire.Meter Meter;
        internal string Snapshot(){var m=Meter;return !raceReady||m==null?"":m.Snapshot();}
        internal int Slot=1;
        readonly bool group;
        internal readonly bool SharedRelay; // FEAT-RT-266
        readonly HashSet<Stream> links=new HashSet<Stream>();
        readonly string room,brokerPin; // FEAT-RT-263
        // FEAT-RT-264. Select the first authenticated path before consuming the invite.
        internal readonly IPEndPoint[] Paths;
        IPEndPoint selected;
        readonly bool direct,tryUdp; // FEAT-RT-265
        internal volatile Wire.Punch PathUdp;
        volatile bool raceReady;
        UdpClient race;
        readonly string pin,token;
        string session;
        internal string Id,Password;
        readonly List<TcpListener> listeners=new List<TcpListener>();
        readonly HashSet<TcpClient> active=new HashSet<TcpClient>();
        bool closed;
        internal LanGuest(string code)
        {
            var p=code.Trim().Split(':');
            if(p.Length==5 && Regex.IsMatch(p[4],@"^[a-z0-9-]{1,63}\z") && (p[0]=="T7C3"||p[0]=="T7C1"||p[0]=="T7C2") && Regex.IsMatch(p[1],"^[A-F0-9]{32}$") &&
               Regex.IsMatch(p[2],"^[A-Za-z0-9+/]{43}=$") && Regex.IsMatch(p[3],"^[0-9a-f]{40}$")){
                Hybrid=p[0]=="T7C3";group=Hybrid||p[0]=="T7C2";SharedRelay=true;Pilot=p[4];room=p[1];pin=p[2];token=p[3];direct=true;Host=Wire.RelayHost;Local=IPAddress.Any;return;
            }
            if(p.Length==5 && p[0]=="T7R1" && Regex.IsMatch(p[1],"^[A-F0-9]{32}$") &&
               Regex.IsMatch(p[2],"^[A-Za-z0-9+/]{43}=$") && Regex.IsMatch(p[3],"^[0-9a-f]{40}$") &&
               Regex.IsMatch(p[4],"^[A-Za-z0-9+/]{43}=$")){
                room=p[1];pin=p[2];token=p[3];brokerPin=p[4];direct=true;
                Host=Wire.RelayHost;Local=IPAddress.Any;return;
            }
            tryUdp=p[0]=="T7A2";
            if(p.Length==4 && (tryUdp || p[0]=="T7A1") && Regex.IsMatch(p[2],"^[A-Za-z0-9+/]{43}=$") && Regex.IsMatch(p[3],"^[0-9a-f]{40}$")){
                var values=p[1].Split(',');
                if(values.Length>2)throw new ArgumentException("Invalid invite.");
                Paths=Array.ConvertAll(values,Wire.DecodeEndpoint);
                if(Paths.Length==2 && (Paths[0].AddressFamily!=AddressFamily.InterNetworkV6 || Paths[1].AddressFamily!=AddressFamily.InterNetwork))
                    throw new ArgumentException("Invalid path order.");
                pin=p[2];token=p[3];direct=true;Host=Wire.RelayHost;Local=IPAddress.Any;return;
            }
            IPAddress host;
            if(p.Length!=4 || !IPAddress.TryParse(p[1],out host) || host.ToString()!=p[1] || (p[0]=="T7D1" ? !Wire.Internet(host) : p[0]!=Wire.Prefix(host) || Wire.Internet(host)) /* FEAT-RT-261 */ ||
               !Regex.IsMatch(p[2],@"^[A-Za-z0-9+/]{43}=$") || !Regex.IsMatch(p[3],@"^[0-9a-f]{40}$"))
                throw new ArgumentException("Invalid Turismo7 LAN invite.");
            Host=host;direct=p[0]=="T7D1";
            Local=direct?IPAddress.Any:Wire.Select(host,false);
            if(Local==null)throw new ArgumentException("Check Tailscale on both PCs for T7I1, or use the same LAN for T7L1.");
            pin=p[2];token=p[3];
        }
        void Connect(string line,Action<SslStream> exchange)
        {
            if(Paths!=null && selected==null){
                Exception last=null;
                foreach(var ep in Paths){
                    try{Open(ep,line,exchange);return;}
                    catch(Exception e){if(selected!=null)throw;last=e;}
                }
                throw new IOException("No reachable IPv6 or IPv4 path.",last);
            }
            Open(selected,line,exchange);
        }
        void Open(IPEndPoint ep,string line,Action<SslStream> exchange)
        {
            using(var c=ep==null?new TcpClient(new IPEndPoint(Local,0)):new TcpClient(ep.AddressFamily)) {
                lock(active){if(closed)throw new ObjectDisposedException("LAN");active.Add(c);}
                try{
                    c.NoDelay=true;c.ReceiveTimeout=c.SendTimeout=15000;
                    if(room==null && !c.ConnectAsync(ep==null?Host:ep.Address,ep==null?Wire.Port:ep.Port).Wait(ep==null?6000:3500))throw new IOException("LAN host did not answer.");
                    using(Stream transport=SharedRelay?(Stream)Wire.Shared.Connect("JOIN "+room,Pilot,Hybrid && line.StartsWith("RACE ",StringComparison.Ordinal)):room==null?(Stream)c.GetStream():Wire.Broker(c,brokerPin,"JOIN "+room))
                    using(var tls=new SslStream(transport,false,delegate(object sender,X509Certificate cert,X509Chain chain,SslPolicyErrors errors){
                        return cert!=null && Wire.Pin(cert)==pin;
                    })){
                        tls.AuthenticateAsClient("Turismo7",null,SslProtocols.Tls12,false);
                        if(ep!=null)selected=ep;
                        Wire.Send(tls,line);
                        c.ReceiveTimeout=0;
                        tls.ReadTimeout=line.StartsWith("JOIN ") || line.StartsWith("PING ")?15000:System.Threading.Timeout.Infinite;
                        if(SharedRelay){
                            lock(active){if(closed)throw new ObjectDisposedException("Relay");links.Add(transport);}
                            try{transport.ReadTimeout=tls.ReadTimeout;exchange(tls);}
                            finally{lock(active)links.Remove(transport);}
                        }else exchange(tls);
                    }
                }finally{lock(active)active.Remove(c);}
            }
        }
        internal void Start()
        {
            try {
                foreach(int port in new[]{7890,31313,31315}){
                    var s=new TcpListener(IPAddress.Loopback,port);
                    s.ExclusiveAddressUse=true;s.Start();listeners.Add(s);
                }
                if(direct)race=Wire.GameSocket(7890);
                Connect("JOIN "+token,delegate(SslStream tls){
                    var fields=Wire.Read(tls).Split(' ');
                    if(fields.Length!=(group?5:4) || fields[0]!="OK")throw new IOException(fields[0]=="UNAVAILABLE"?"Host sign-in service unavailable.":"Invite expired, invalid or already used.");
                    if(group && (!int.TryParse(fields[4],out Slot)||Slot<1||Slot>15))throw new IOException("Invalid slot");
                    Id=fields[1];Password=fields[2];session=fields[3];
                });
                if(direct){
                    var ready=new System.Threading.Tasks.TaskCompletionSource<bool>();
                    var worker=new System.Threading.Thread(delegate(){
                        for(int attempt=0;attempt<=3;attempt++){
                        try{
                            if(attempt>0){
                                System.Threading.Thread.Sleep(500*attempt);
                                lock(active){
                                    if(closed)return;
                                    race=Wire.GameSocket(7890);
                                }
                            }
                            Connect((tryUdp?"RACE2 ":"RACE ")+session,delegate(SslStream tls){
                                if(Wire.Read(tls)!="READY")throw new IOException("Race channel unavailable.");
                                tls.ReadTimeout=10000;
                                using(var path=tryUdp?Wire.Punch.Agree(tls,selected.Address):null){
                                    tls.ReadTimeout=System.Threading.Timeout.Infinite;
                                    PathUdp=path;raceReady=true;ready.TrySetResult(true);
                                    if(Hybrid)Mesh=new Wire.Mesh(race,3658,line=>{lock(tls)Wire.Signal(tls,line);});
                                    if(group){
                                        Meter=new Wire.Meter(Slot,Mesh,line=>{lock(tls)Wire.Signal(tls,line);});
                                        Wire.GroupRace(race,tls,3658,Slot,Mesh,Meter);
                                    }else Wire.Race(race,tls,Host,3658,path);
                                }
                            });
                        }catch(Exception){ready.TrySetResult(false);}
                        finally{
                            raceReady=false;
                            race.Close();
                            PathUdp=null; Mesh=null; Meter=null;
                        }
                        if(!ready.Task.IsCompleted || !ready.Task.Result)return;
                        lock(active){if(closed)return;}
                        }
                    }){IsBackground=true};
                    worker.Start();
                    if(!ready.Task.Wait(15000) || !ready.Task.Result)throw new IOException("Race channel unavailable. Check UDP 7890 on both PCs.");
                }
                if(group)System.Threading.ThreadPool.QueueUserWorkItem(delegate{
                    try{Connect("MON "+session,delegate(SslStream tls){tls.ReadTimeout=6000;Wire.Read(tls);});}
                    catch(Exception){ /* Previous pilot versions do not implement MON. */ }
                });
                foreach(var listener in listeners){
                    int port=((IPEndPoint)listener.LocalEndpoint).Port;
                    string route=port==7890?"GAME":port==31313?"LOGIN":"WEB";
                    Wire.Listen(listener,delegate(TcpClient c){
                        c.ReceiveTimeout=0;
                        Connect(route+" "+session,delegate(SslStream tls){if(SharedRelay)Wire.Duplex(c.GetStream(),tls);else Wire.Pump(c.GetStream(),tls);});
                    },24);
                }
            }catch{Dispose();throw;}
        }
        // A transient failure of the control channel must not consume a second invite.
        internal bool CheckSession()
        {
            if (Alive()) return true;
            if (direct && !raceReady) return false;
            System.Threading.Thread.Sleep(350);
            lock (active) { if (closed) return false; }
            return Alive();
        }
        internal string Rooms(){
            string report=null;
            try{Connect("ROOMS "+session,delegate(SslStream s){
                s.ReadTimeout=3000;
                string line=Wire.Read(s);
                if(line!=null && Regex.IsMatch(line,@"^\d{1,6} \d{1,6} (-1|\d{1,6})\z"))report=line;
            });}catch(IOException){}catch(SocketException){}catch(ObjectDisposedException){}
            return report;
        }
        internal string HostRelease(){
            string version=null;
            try{ Connect("VERSION "+session,delegate(SslStream tls){
                tls.ReadTimeout=3000;
                var value=Wire.Read(tls);
                if(value!=null && Regex.IsMatch(value,@"^\d+\.\d+\.\d+[.a-zA-Z0-9-]{0,24}$"))version=value;
            }); }catch{}
            return version;
        }
        internal bool Alive()
        {
            if(direct && !raceReady)return false;
            bool ok=false;
            try {Connect("PING "+session,delegate(SslStream s){ok=Wire.Read(s)=="OK";});} catch(Exception){}
            return ok;
        }
        public void Dispose(){
            lock(active){closed=true;foreach(var c in active)c.Close();foreach(var stream in links)stream.Close();}
            if(Mesh!=null)Mesh.Dispose();
            if(race!=null)race.Close();
            foreach(var s in listeners)s.Stop();
        }
    }
}
