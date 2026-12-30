// SPDX-License-Identifier: GPL-2.0-only
// FEAT-RT-260: the public-facing socket is limited to the LAN interface selected by the host.
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Authentication;
using Turismo7.Lan;

namespace Turismo7.Server
{
    sealed class LanHost
    {
        readonly IPAddress address,mask;
        readonly Func<string,string,string> register;
        readonly Action<Stream,IPAddress,IPAddress,string> game;
        readonly X509Certificate2 certificate;
        readonly RSA key;
        readonly object gate=new object();
        readonly DateTime until=DateTime.UtcNow.AddMinutes(15);
        string token=Wire.RandomHex(20), session, guest;
        IPAddress client;
        // FEAT-RT-262: direct hosting is opt-in. Account administration remains loopback-only.
        readonly IPAddress internet;
        readonly int relayPort;
        // FEAT-RT-263: the local server starts its own relay and owns its lifetime.
        string brokerPin,room,pilot;
        volatile bool connected;
        // FEAT-RT-266: the shared mode never binds a player-facing port.
        readonly bool shared;
        // FEAT-RT-267: isolated roster for the shared pilot only.
        // FEAT-RT-268. One authenticated pair per two eligible players.
        readonly bool hybrid;
        Wire.Mesh mesh;
        readonly string[,] tickets=new string[16,16];
        void Notify(int slot,string line){
            if(slot==0){mesh.Control(line);return;}
            var to=drivers[slot];
            if(to==null || to.Peer==null || to.Race==null)return;
            try{lock(to)Wire.Signal(to.Race,line);}catch(IOException){}catch(ObjectDisposedException){}
        }
        void Offer(Driver d,Wire.Shared tunnel){
            if(tunnel==null||tunnel.Peer==null||tunnel.Owner==null)return;
            lock(gate){
                if(drivers[d.Slot]!=d)return;
                d.Peer=tunnel.Peer;
                for(int i=0;i<drivers.Length;i++){
                    if(i==d.Slot)continue;
                    var other=i==0?tunnel.Owner:drivers[i]==null?null:drivers[i].Peer;
                    if(other==null||other.AddressFamily!=d.Peer.AddressFamily)continue;
                    string tag=Wire.RandomHex(8);
                    tickets[i,d.Slot]=tickets[d.Slot,i]=tag;
                    string a=Convert.ToBase64String(Wire.Punch.RandomKey()),b=Convert.ToBase64String(Wire.Punch.RandomKey());
                    Notify(i,"O "+d.Slot+" "+tag+" "+d.Peer+" "+a+" "+b);
                    Notify(d.Slot,"O "+i+" "+tag+" "+other+" "+b+" "+a);
                }
            }
        }
        void ForwardPort(Driver d,string line){
            var f=line.Split(' ');int dest,port;
            if(f.Length!=4||f[0]!="P"||!int.TryParse(f[1],out dest)||dest<0||dest>=16||
               !int.TryParse(f[3],out port)||port<1024||port>65535)return;
            int src=d==null?0:d.Slot;
            lock(gate){
                if(drivers[src]!=d || tickets[src,dest]!=f[2])return;
                tickets[src,dest]=null;
                Notify(dest,"P "+src+" "+f[2]+" "+port);
            }
        }

        // FEAT-RT-269. Never accept a claimed source slot from a client.
        Wire.Meter meter;
        readonly long[,] probeTime=new long[16,16];
        readonly int[,] waiting=new int[16,16];
        readonly System.Diagnostics.Stopwatch ticks=System.Diagnostics.Stopwatch.StartNew();
        void PublishRoster(){
            lock(gate){
                var slots=new string[16];slots[0]="1HOST";
                foreach(var x in drivers)if(x!=null && x.Race!=null)slots[x.Slot]=(x.Watching?"1":"0")+x.Id;
                string line="L "+String.Join(",",slots);
                meter.Receive(line);
                foreach(var x in drivers)if(x!=null && x.Watching && x.Race!=null)Push(x,line);
            }
        }
        void Push(Driver d,string line){
            try{lock(d)Wire.Signal(d.Race,line);}catch(IOException){}catch(ObjectDisposedException){}
        }
        void ForwardPing(Driver from,string line){
            var f=line.Split(' ');int dst,id;
            if(f.Length!=3||(f[0]!="Q" && f[0]!="A")||!int.TryParse(f[1],out dst)||dst<0||dst>=16||
               !int.TryParse(f[2],out id)||id<=0)return;
            int src=from==null?0:from.Slot;
            Driver target;
            lock(gate){
                if(src==dst||drivers[src]!=from||(from!=null&&!from.Watching))return;
                target=drivers[dst];
                if(dst!=0 && (target==null||!target.Watching||target.Race==null))return;
                long now=ticks.ElapsedMilliseconds+6000;
                if(f[0]=="Q"){
                    if(now-probeTime[src,dst]<3000)return;
                    probeTime[src,dst]=now;waiting[src,dst]=id;
                }else{
                    if(waiting[dst,src]!=id||now-probeTime[dst,src]>5000)return;
                    waiting[dst,src]=0;
                }
            }
            string next=f[0]+" "+src+" "+id;
            if(dst==0)meter.Receive(next);else Push(target,next);
        }

        const int Capacity=16;
        sealed class Driver {
            internal bool Watching; // FEAT-RT-269
            internal string Id,Key,Broker;
            internal IPAddress Peer;
            internal int Slot;
            internal DateTime Deadline=DateTime.UtcNow.AddSeconds(45);
            internal Stream Race;
            internal readonly HashSet<Stream> Channels=new HashSet<Stream>();
        }
        readonly Driver[] drivers=new Driver[Capacity];
        readonly Dictionary<string,DateTime> pending=new Dictionary<string,DateTime>();
        string latest,secondRoom;
        readonly Dictionary<string,string> assignment=new Dictionary<string,string>();
        UdpClient groupSocket;
        const int HostGamePort=3658;
        internal Action<string> Departed;
        void StartGroup(){
            int w,io;
            System.Threading.ThreadPool.GetMinThreads(out w,out io);
            System.Threading.ThreadPool.SetMinThreads(Math.Max(w,128),Math.Max(io,64));
            groupSocket=Wire.GameSocket(relayPort);
            if(hybrid)mesh=new Wire.Mesh(groupSocket,HostGamePort,line=>ForwardPort(null,line));
            meter=new Wire.Meter(0,mesh,line=>ForwardPing(null,line));PublishRoster();
            secondRoom=StartBroker();
            new System.Threading.Thread(delegate(){
                try{Wire.LocalGame(groupSocket,HostGamePort,(dest,p)=>Route(null,dest,p));}
                catch(Exception){connected=false;}
            }){IsBackground=true}.Start();
            lock(gate) Issue();
        }
        void Sweep(){
            foreach(string k in new List<string>(pending.Keys))if(pending[k]<=DateTime.UtcNow){pending.Remove(k);assignment.Remove(k);}
            foreach(var d in drivers)if(d!=null && d.Race==null && d.Deadline<DateTime.UtcNow)drivers[d.Slot]=null;
        }
        string Issue(){
            Sweep();
            int free=Capacity-1;
            foreach(var d in drivers)if(d!=null)free--;
            if(!connected||free<=pending.Count)return "";
            int first=0,second=0;
            foreach(var d in drivers)if(d!=null){if(d.Broker==room)first++;else second++;}
            foreach(var b in assignment.Values){if(b==room)first++;else second++;}
            if(first>=8 && secondRoom==null)return "";
            latest=Wire.RandomHex(20);
            assignment.Add(latest,first>=8?secondRoom:room);pending.Add(latest,DateTime.UtcNow.AddMinutes(15));
            return Current();
        }
        string Current(){
            Sweep();
            return !connected||latest==null||!pending.ContainsKey(latest)?"":(hybrid?"T7C3:":"T7C2:")+assignment[latest]+":"+Wire.Pin(certificate)+":"+latest+":"+pilot;
        }
        internal Func<string,string> LobbyStatus;
        long lastGuest;
        string Report(string id) {
            return LobbyStatus==null?"?":LobbyStatus(id);
        }
        string RouteStatus="unknown";
        internal static string ClassifyWan(IPAddress ip){
            var a=ip.GetAddressBytes();
            if(a.Length==4 && a[0]==100 && (a[1]&192)==64)return "cgnat";
            return Wire.Reachable(ip)?"public":"private";
        }
        internal string Manage(string cmd){
            if(cmd=="diagnose"){
                var ticks=System.Threading.Interlocked.Read(ref lastGuest);
                return Report(null)+" "+RouteStatus+" "+(DateTime.UtcNow.Ticks-ticks<TimeSpan.FromMinutes(1).Ticks?"yes":"no");
            }
            if(!shared)return "";
            if(cmd=="monitor")return meter.Snapshot();
            Driver remove=null;
            lock(gate){
                Sweep();
                if(cmd=="routes" && mesh!=null)return mesh.Active+" / "+mesh.Direct+" / "+mesh.Relayed;
                if(cmd=="next")return Issue();
                if(cmd=="list"){
                    var names=new List<string>();
                    foreach(var d in drivers)if(d!=null)names.Add(d.Id);
                    return String.Join(",",names.ToArray());
                }
                foreach(var d in drivers)if(d!=null && cmd=="remove/"+d.Id)remove=d;
            }
            if(remove!=null){Drop(remove);return "OK";}
            return "";
        }
        void Drop(Driver d){
            Stream[] close;
            lock(gate){
                if(drivers[d.Slot]!=d)return;
                drivers[d.Slot]=null;
                if(d.Peer!=null)for(int i=0;i<16;i++){
                    tickets[i,d.Slot]=tickets[d.Slot,i]=null;
                    if(i!=d.Slot)Notify(i,"D "+d.Slot);
                }
                for(int j=0;j<16;j++){
                    probeTime[d.Slot,j]=probeTime[j,d.Slot]=0;
                    waiting[d.Slot,j]=waiting[j,d.Slot]=0;
                }
                PublishRoster();
                close=new List<Stream>(d.Channels).ToArray();
            }
            if(Departed!=null)Departed(d.Id);
            foreach(var s in close)try{s.Close();}catch{}
        }
        void Route(Driver src,int dest,byte[] p){
            int source=src==null?0:src.Slot;
            if(source==dest||dest>=Capacity)return;
            Driver target;
            lock(gate){
                if(src!=null && drivers[source]!=src)return;
                target=drivers[dest];
            }
            if(dest==0){Wire.Deliver(groupSocket,HostGamePort,source,p);return;}
            if(target==null||target.Race==null)return;
            if(src==null && mesh!=null && mesh.TryData(dest,p))return;
            if(src==null)meter.Relay(dest);
            try{lock(target)Wire.Frame(target.Race,source,p);}
            catch(Exception){Drop(target);}
        }
        void Group(Stream transport,SslStream tls,string[] parts,string broker){
            Driver d=null;
            string op=parts[0];
            lock(gate){
                Sweep();
                if(op=="JOIN"){
                    if(!connected||!pending.ContainsKey(parts[1])||assignment[parts[1]]!=broker){Wire.Send(tls,"DENIED");return;}
                    pending.Remove(parts[1]);assignment.Remove(parts[1]);
                    int slot=Array.IndexOf(drivers,null,1);
                    if(slot<1){Wire.Send(tls,"DENIED");return;}
                    string password=Wire.RandomHex(8);
                    d=new Driver{Broker=broker,Id="T7_"+Wire.RandomHex(6),Key=Wire.RandomHex(32),Slot=slot};
                    if(register(d.Id,password)!=null){Wire.Send(tls,"UNAVAILABLE");return;}
                    drivers[slot]=d;
                    Wire.Send(tls,"OK "+d.Id+" "+password+" "+d.Key+" "+slot);
                    return;
                }
                foreach(var x in drivers)if(x!=null && x.Key==parts[1] && x.Broker==broker)d=x;
                if(d==null||!connected)return;
                if(op=="RACE"){
                    if(d.Race!=null)return;
                    lock(d){Wire.Send(tls,"READY");d.Race=tls;}
                }else if(d.Race==null)return;
                d.Channels.Add(transport);
            }
            try{
                transport.ReadTimeout=System.Threading.Timeout.Infinite;
                tls.ReadTimeout=System.Threading.Timeout.Infinite;
                // FEAT-RT-269: optional capability negotiated outside the old race stream.
                if(op=="MON"){
                    lock(gate){if(drivers[d.Slot]!=d||d.Watching)return;d.Watching=true;PublishRoster();}
                    Wire.Send(tls,"OK");return;
                }
                if(op=="RACE"){
                    PublishRoster();
                    if(hybrid)Offer(d,transport as Wire.Shared);
                    Wire.Frames(tls,(dest,p)=>{
                        if(dest==16){
                            string line=System.Text.Encoding.ASCII.GetString(p,11,p.Length-11);
                            if(line.StartsWith("Q ")||line.StartsWith("A "))ForwardPing(d,line);
                            else if(d.Peer!=null)ForwardPort(d,line);
                        }
                        else Route(d,dest,p);
                    });return;
                }
                System.Threading.Interlocked.Exchange(ref lastGuest,DateTime.UtcNow.Ticks);
                if(op=="ROOMS"){Wire.Send(tls,Report(d.Id));return;}
                if(op=="VERSION"){Wire.Send(tls,Wire.Release);return;}
                if(op=="PING"){Wire.Send(tls,"OK");return;}
                if(op=="GAME"){game(tls,Wire.Slot(d.Slot),Wire.RelayHost,d.Id);return;}
                int port=op=="LOGIN"?31313:op=="WEB"?31315:0;
                if(port==0)return;
                using(var local=new TcpClient()){
                    local.Connect(IPAddress.Loopback,port);
                    Wire.Duplex(tls,local.GetStream());
                }
            }finally{
                lock(gate)d.Channels.Remove(transport);
                if(op=="RACE")Drop(d);
            }
        }


        string StartBroker()
        {
            if(shared)pilot=Wire.Shared.Settings()[2];
            if(!shared){
            string exe=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"relay","Turismo7Relay.exe");
            var start=new System.Diagnostics.ProcessStartInfo(exe,System.Diagnostics.Process.GetCurrentProcess().Id.ToString()){
                UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,WorkingDirectory=Path.GetDirectoryName(exe)
            };
            using(var child=System.Diagnostics.Process.Start(start)){
                var ready=child.StandardOutput.ReadLineAsync();
                if(!ready.Wait(12000) || ready.Result==null || !ready.Result.StartsWith("READY "))throw new IOException("Local relay unavailable.");
                brokerPin=ready.Result.Substring(6);
            }
            }
            var clientSocket=new TcpClient(AddressFamily.InterNetwork);
            Stream control=shared?(Stream)Wire.Shared.Connect("HOST"):Wire.Broker(clientSocket,brokerPin,"HOST");
            string response=Wire.Read(control);
            if(!response.StartsWith("ROOM "))throw new IOException("Cannot create room.");
            string broker=response.Substring(5);
            connected=true;
            clientSocket.ReceiveTimeout=45000;
            var worker=new System.Threading.Thread(delegate(){
                try{
                    using(clientSocket)using(control){
                        while(true){
                            string message=Wire.Read(control);
                            if(message=="PING"){Wire.Send(control,"PONG");continue;}
                            if(!message.StartsWith("OPEN "))return;
                            string id=message.Substring(5);
                            System.Threading.ThreadPool.QueueUserWorkItem(delegate{
                                try{
                                    using(var c=new TcpClient(AddressFamily.InterNetwork))
                                    using(Stream tunnel=shared?(Stream)Wire.Shared.Connect("LINK "+id,null,hybrid):Wire.Broker(c,brokerPin,"LINK "+id))
                                        Serve(c,tunnel,Wire.RelayGuest,broker);
                                }catch(Exception e){Console.Error.WriteLine("Relay channel: "+e.GetType().Name);}
                            });
                        }
                    }
                }catch(Exception){Console.Error.WriteLine("Relay offline.");}
                finally{connected=false;}
            }){IsBackground=true};
            worker.Start();return broker;
        }
        // FEAT-RT-264. Discover only on the local default gateway. Request a short TCP lease.
        readonly System.Collections.Generic.List<TcpListener> sockets=new System.Collections.Generic.List<TcpListener>();
        string candidates;
        static byte[] Request(IPAddress local,IPAddress gateway,int inside,int outside)
        {
            byte[] q=inside==0?new byte[2]:new byte[]{0,2,0,0,(byte)(inside>>8),(byte)inside,(byte)(outside>>8),(byte)outside,0,0,0,120};
            using(var udp=new UdpClient(new IPEndPoint(local,0))){
#if AUTO_TEST
                udp.Connect(gateway,45351);
#else
                udp.Connect(gateway,5351);
#endif
                for(int i=0;i<3;i++){
                    udp.Client.ReceiveTimeout=250<<i;
                    udp.Send(q,q.Length);
                    IPEndPoint source=null;
                    byte[] p;
                    try{p=udp.Receive(ref source);}catch(SocketException){continue;}
                    if(p.Length!=(inside==0?12:16) || p[0]!=0 || p[1]!=128+q[1] || p[2]!=0 || p[3]!=0)return null;
                    if(inside!=0 && (p[8]!=q[4] || p[9]!=q[5] || p[10]<4 || p[12]!=0 || p[13]!=0 || p[14]!=0 || p[15]<30 || p[15]>120))return null;
                    return p;
                }
                return null;
            }
        }
        void AddPath(IPAddress local,IPAddress gateway)
        {
            TcpListener listener=null;
            try{
                IPAddress visible=local;
                if(gateway!=null){
                    var reply=Request(local,gateway,0,0);
                    if(reply==null)return;
                    visible=new IPAddress(new byte[]{reply[8],reply[9],reply[10],reply[11]});
                    RouteStatus=ClassifyWan(visible);
                    if(!Wire.Reachable(visible))return;
                }
                listener=new TcpListener(local,0);
                listener.ExclusiveAddressUse=true;
                listener.Start(32);
                int inside=((IPEndPoint)listener.LocalEndpoint).Port;
                int outside=inside;
                if(gateway!=null){
                    var p=Request(local,gateway,inside,0);
                    if(p==null){listener.Stop();return;}
                    outside=p[10]*256+p[11];
                    var renew=new System.Threading.Thread(delegate(){
                        try{
                            while(true){
                                System.Threading.Thread.Sleep(p[15]*500);
                                lock(gate)if(token!=null && DateTime.UtcNow>until)return;
                                p=Request(local,gateway,inside,outside);
                                if(p==null || p[10]*256+p[11]!=outside)return;
                            }
                        }catch(SocketException){}finally{listener.Stop();}
                    }){IsBackground=true};
                    renew.Start();
                }
                sockets.Add(listener);
                candidates+=(candidates==null?"":",")+Wire.EncodeEndpoint(new IPEndPoint(visible,outside));
                Wire.Listen(listener,Accept,48);
            }catch(SocketException){if(listener!=null)listener.Stop();}
        }
        void StartAutomatic()
        {
#if AUTO_TEST
            if(Environment.GetEnvironmentVariable("ONLY4")==null)AddPath(IPAddress.IPv6Loopback,null);
            AddPath(IPAddress.Loopback,IPAddress.Loopback);
#else
            IPAddress v6=null,v4=null,router=null;
            foreach(var nic in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces()){
                if(nic.OperationalStatus!=System.Net.NetworkInformation.OperationalStatus.Up ||
                   (nic.NetworkInterfaceType!=System.Net.NetworkInformation.NetworkInterfaceType.Ethernet &&
                    nic.NetworkInterfaceType!=System.Net.NetworkInformation.NetworkInterfaceType.Wireless80211))continue;
                var props=nic.GetIPProperties();
                foreach(var gw in props.GatewayAddresses){
                    foreach(var item in props.UnicastAddresses){
                        var ip=item.Address;
                        if(ip.AddressFamily!=gw.Address.AddressFamily || item.DuplicateAddressDetectionState!=System.Net.NetworkInformation.DuplicateAddressDetectionState.Preferred)continue;
                        if(ip.AddressFamily==AddressFamily.InterNetworkV6){
                            if(v6==null && Wire.Reachable(ip))v6=ip;
                        }else if(v4==null){
                            if(Wire.Internet(ip))v4=ip;
                            else if(Wire.Same(ip,gw.Address,item.IPv4Mask)){v4=ip;router=gw.Address;}
                        }
                    }
                }
            }
            if(v6!=null)AddPath(v6,null);
            if(v4!=null)AddPath(v4,router);
#endif
            if(candidates==null)throw new IOException("No IPv6 or public IPv4/NAT-PMP path.");
            var expiry=new System.Threading.Thread(delegate(){
                System.Threading.Thread.Sleep(TimeSpan.FromMinutes(15));
                lock(gate)if(token!=null)foreach(var s in sockets)s.Stop();
            }){IsBackground=true};
            expiry.Start();
        }
        int racing;
        internal LanHost(IPAddress bind, Func<string,string,string> create, Action<Stream,IPAddress,IPAddress,string> play,IPAddress external=null,int port=7890,bool mediated=false,bool automatic=false,bool sharedRelay=false,bool useHybrid=false)
        {
            RouteStatus=sharedRelay?"relay":automatic?"auto":mediated?"local":"lan";
            hybrid=sharedRelay && useHybrid;shared=sharedRelay;internet=external;relayPort=port;address=bind; mask=mediated ? IPAddress.Broadcast : Wire.Select(bind,true);
            if(mask==null) throw new InvalidOperationException("Choose this PC's private IPv4 address.");
            register=create; game=play;
            key=RSA.Create(); key.KeySize=2048;
            var request=new CertificateRequest("CN=Turismo7",key,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
            // Schannel on .NET Framework needs a temporary named key for server TLS.
            using(var temporary=request.CreateSelfSigned(DateTimeOffset.UtcNow.AddMinutes(-5),DateTimeOffset.UtcNow.AddDays(1)))
            {
                string secret=Wire.RandomHex(24);
                certificate=new X509Certificate2(temporary.Export(X509ContentType.Pfx,secret),secret,X509KeyStorageFlags.UserKeySet);
            }
            if(automatic){StartAutomatic();return;}
            if(mediated){room=StartBroker();if(shared)StartGroup();return;}
            var socket=new TcpListener(address,Wire.Port);
            socket.Start(32);
            Wire.Listen(socket,Accept,48);
        }
        internal string Code()
        {
            if(shared){lock(gate)return Current();}
            lock(gate) return token==null || DateTime.UtcNow>until || (room!=null && !connected) ? "" : (candidates!=null?"T7A2:"+candidates:room!=null?(shared?"T7C1:":"T7R1:")+room:internet==null?Wire.Prefix(address)+":"+address:"T7D1:"+internet)+":"+Wire.Pin(certificate)+":"+token+(shared?":"+pilot:room!=null && !shared?":"+brokerPin:"");
        }
        void Accept(TcpClient c)
        {
            var from=((IPEndPoint)c.Client.RemoteEndPoint).Address;
            // FEAT-RT-261: overlay peers have distinct /32 routes.
            bool valid=candidates!=null ? Wire.Reachable(from) : internet!=null ? Wire.Internet(from) : Wire.Overlay(address) ? Wire.Pair(address,from,Wire.Select(address,true)!=null) : Wire.Same(address,from,mask);
#if LAN_TEST
            valid=valid || (IPAddress.IsLoopback(from) && IPAddress.IsLoopback(address));
#endif
            if(!valid)return;
            Serve(c,c.GetStream(),from);
        }
        void Serve(TcpClient c,Stream transport,IPAddress from,string broker=null)
        {
            using(var tls=new SslStream(transport,false))
            {
                tls.AuthenticateAsServer(certificate,false,SslProtocols.Tls12,false);
                var parts=Wire.Read(tls).Split(' ');
                if(parts.Length!=2)return;
                if(shared){Group(transport,tls,parts,broker);return;}
                lock(gate) {
                    if(parts[0]=="JOIN") {
                        if(token==null || parts[1]!=token || DateTime.UtcNow>until){Wire.Send(tls,"DENIED");return;}
                        string name="T7_"+Wire.RandomHex(6), password=Wire.RandomHex(8);
                        if(register(name,password)!=null){Wire.Send(tls,"UNAVAILABLE");return;}
                        guest=name;client=from;session=Wire.RandomHex(32);token=null;
                        Wire.Send(tls,"OK "+guest+" "+password+" "+session);
                        return;
                    }
                    if(session==null || parts[1]!=session || !from.Equals(client))return;
                }
                System.Threading.Interlocked.Exchange(ref lastGuest,DateTime.UtcNow.Ticks);
                if(parts[0]=="ROOMS"){Wire.Send(tls,Report(guest));return;}
                if(parts[0]=="VERSION"){Wire.Send(tls,Wire.Release);return;}
                if(parts[0]=="PING"){Wire.Send(tls,"OK");return;}
                // FEAT-RT-265: preserve the real peer for hole punching only.
                IPAddress remote=from;
                if(candidates!=null)from=Wire.RelayGuest;
                if(parts[0]=="GAME"){game(tls,from,internet??address,guest);return;}
                bool punch=candidates!=null && parts[0]=="RACE2";
                if(internet!=null && (parts[0]=="RACE" || punch)){
                    if(System.Threading.Interlocked.Exchange(ref racing,1)!=0)return;
                    try{
                        using(var udp=Wire.GameSocket(relayPort)){
                            c.ReceiveTimeout=0;if(shared)transport.ReadTimeout=System.Threading.Timeout.Infinite;
                            Wire.Send(tls,"READY");
                            tls.ReadTimeout=10000;
                            using(var path=punch?Wire.Punch.Agree(tls,remote):null){
                                tls.ReadTimeout=System.Threading.Timeout.Infinite;
                                Wire.Race(udp,tls,from,3658,path);
                            }
                        }
                    }finally{System.Threading.Interlocked.Exchange(ref racing,0);}
                    return;
                }
                int port=parts[0]=="LOGIN"?31313:parts[0]=="WEB"?31315:0;
                if(port==0)return;
                using(var local=new TcpClient()){
                    local.Connect(IPAddress.Loopback,port);
                    c.ReceiveTimeout=0;if(shared)transport.ReadTimeout=System.Threading.Timeout.Infinite;
                    if(shared)Wire.Duplex(tls,local.GetStream());else Wire.Pump(tls,local.GetStream());
                }
            }
        }
    }
}
