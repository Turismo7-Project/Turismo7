// SPDX-License-Identifier: GPL-2.0-only
// FEAT-RT-260: private LAN invitation transport, .NET Framework 4.8.
using System;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Net.Security;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Turismo7.Lan
{
    static class Wire
    {
        internal const string Release="3.1.0-rc.3";
        internal const int Port = 17892;
        internal static bool Private(IPAddress a)
        {
            if (a == null || a.AddressFamily != AddressFamily.InterNetwork) return false;
            var b = a.GetAddressBytes();
            return b[0] == 10 || (b[0] == 192 && b[1] == 168) || (b[0] == 172 && b[1] >= 16 && b[1] <= 31);
        }
        internal static bool Same(IPAddress local, IPAddress peer, IPAddress mask)
        {
            if (!Private(local) || !Private(peer) || mask == null || local.Equals(peer)) return false;
            var a = local.GetAddressBytes(); var b = peer.GetAddressBytes(); var m = mask.GetAddressBytes();
            if (m.Length != 4 || m[0] != 255) return false;
            for (int i=0;i<4;i++) if ((a[i]&m[i]) != (b[i]&m[i])) return false;
            return true;
        }
        // FEAT-RT-261: accept overlay addresses only on the active Tailscale interface.
        internal static bool Overlay(IPAddress ip)
        {
            if(ip==null || ip.AddressFamily!=AddressFamily.InterNetwork)return false;
            var b=ip.GetAddressBytes();
            return b[0]==100 && b[1]>=64 && b[1]<=127;
        }
        internal static string Prefix(IPAddress ip) { return Overlay(ip)?"T7I1":"T7L1"; }
        internal static bool Pair(IPAddress local, IPAddress peer, bool tailscale)
        {
            return tailscale && Overlay(local) && Overlay(peer) && !local.Equals(peer);
        }
        internal static IPAddress Select(IPAddress host, bool own)
        {
#if LAN_TEST
            if (IPAddress.IsLoopback(host)) return own ? host : IPAddress.Loopback;
#endif
            if (!Private(host) && !Overlay(host)) return null;
            foreach(var adapter in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (adapter.OperationalStatus != OperationalStatus.Up) continue;
                bool tail=adapter.Description.IndexOf("Tailscale",StringComparison.OrdinalIgnoreCase)>=0 ||
                    adapter.Name.Equals("Tailscale",StringComparison.OrdinalIgnoreCase);
                if(Overlay(host)!=tail)continue;
                foreach(var addr in adapter.GetIPProperties().UnicastAddresses)
                {
                    if(tail){
                        if(own && host.Equals(addr.Address))return IPAddress.Broadcast; // /32
                        if(!own && Pair(addr.Address,host,tail))return addr.Address;
                        continue;
                    }
                    if (addr.Address.AddressFamily == AddressFamily.InterNetwork &&
                        (own ? addr.Address.Equals(host) : Same(addr.Address,host,addr.IPv4Mask)))
                        return own ? addr.IPv4Mask : addr.Address;
                }
            }
            return null;
        }
        // FEAT-RT-262: one authenticated peer, fixed local GT7 port, no arbitrary forwarding.
        internal static bool Internet(IPAddress ip)
        {
            if(ip==null || ip.AddressFamily!=AddressFamily.InterNetwork || Private(ip) || Overlay(ip))return false;
            var b=ip.GetAddressBytes();
            return b[0]>0 && b[0]<224 && b[0]!=127 && !(b[0]==169 && b[1]==254)
                && !(b[0]==192 && (b[1]==0 || (b[1]==88 && b[2]==99)))
                && !(b[0]==198 && (b[1]==18 || b[1]==19 || (b[1]==51 && b[2]==100)))
                && !(b[0]==203 && b[1]==0 && b[2]==113);
        }
        internal static UdpClient GameSocket(int port)
        {
            var udp=new UdpClient(AddressFamily.InterNetwork);
            try {
                udp.ExclusiveAddressUse=true;
                udp.Client.Bind(new IPEndPoint(IPAddress.Loopback,port));
                return udp;
            }catch{udp.Close();throw;}
        }
        // FEAT-RT-265. Both endpoints use the authenticated TCP peer's IP. Only the UDP
        // port is negotiated. Never route a probe to an address supplied by a guest.
        internal sealed class Punch : IDisposable
        {
            readonly UdpClient socket;
            readonly object tx=new object();
            readonly byte[] outbound,inbound;
            readonly System.Diagnostics.Stopwatch clock=System.Diagnostics.Stopwatch.StartNew();
            IPEndPoint target;
            long serial,highest,ack=-10000;
            ulong window;
            volatile bool closed;
            internal bool Active {get{return !closed && clock.ElapsedMilliseconds-Interlocked.Read(ref ack)<3000;}}
            // FEAT-RT-269: time the existing authenticated heartbeat with a monotonic clock.
            internal volatile int Milliseconds=-1;
            long lastEcho=-1;
            internal int Delivered;
            internal Punch(UdpClient s,IPEndPoint peer,byte[] a,byte[] b){socket=s;target=peer;outbound=a;inbound=b;}
            internal static byte[] RandomKey(){
                byte[] key=new byte[64];
                using(var rng=RandomNumberGenerator.Create())rng.GetBytes(key);
                return key;
            }
            internal static Punch Agree(Stream control,IPAddress ip)
            {
                UdpClient s=null;
                int local=0;
                try{
                    s=new UdpClient(ip.AddressFamily);
                    s.Client.Bind(new IPEndPoint(ip.AddressFamily==AddressFamily.InterNetwork?IPAddress.Any:IPAddress.IPv6Any,0));
                    local=((IPEndPoint)s.Client.LocalEndPoint).Port;
                }catch(SocketException){if(s!=null)s.Close();s=null;}
                try{
                    byte[] key=RandomKey();
                    Send(control,"UDP1 "+local+" "+Convert.ToBase64String(key));
                    var fields=Read(control).Split(' ');
                    int port;
                    if(s==null || fields.Length!=3 || fields[0]!="UDP1" || !int.TryParse(fields[1],out port) || port<1024 || port>65535)return null;
                    byte[] receive=Convert.FromBase64String(fields[2]);
                    if(receive.Length!=64)return null;
                    var punch=new Punch(s,new IPEndPoint(ip,port),key,receive);
                    s=null;return punch;
                }finally{if(s!=null)s.Close();}
            }
            // Independent per-direction AES-256-CBC and HMAC-SHA256 keys exchanged
            // inside pinned TLS. Authenticate IV and ciphertext before decryption.
            static byte[] Half(byte[] key,int start){
                var b=new byte[32];Buffer.BlockCopy(key,start,b,0,32);return b;
            }
            byte[] Seal(byte type,byte[] frame,int count){
                byte[] data=new byte[9+count];
                data[0]=type;BitConverter.GetBytes(++serial).CopyTo(data,1);
                if(count>0)Buffer.BlockCopy(frame,8,data,9,count);
                using(var aes=new AesCryptoServiceProvider())
                using(var mac=new HMACSHA256(Half(outbound,32))){
                    aes.Key=Half(outbound,0);aes.GenerateIV();
                    using(var enc=aes.CreateEncryptor()){
                        byte[] cipher=enc.TransformFinalBlock(data,0,data.Length);
                        var result=new byte[cipher.Length+48];
                        aes.IV.CopyTo(result,0);cipher.CopyTo(result,16);
                        mac.ComputeHash(result,0,result.Length-32).CopyTo(result,result.Length-32);
                        return result;
                    }
                }
            }
            byte[] Open(byte[] p){
                if(p.Length<64 || p.Length>1200 || p.Length%16!=0)return null;
                using(var mac=new HMACSHA256(Half(inbound,32))){
                    var tag=mac.ComputeHash(p,0,p.Length-32);
                    int diff=0;
                    for(int i=0;i<32;i++)diff|=tag[i]^p[p.Length-32+i];
                    if(diff!=0)return null;
                }
                using(var aes=new AesCryptoServiceProvider()){
                    aes.Key=Half(inbound,0);
                    var iv=new byte[16];Buffer.BlockCopy(p,0,iv,0,16);aes.IV=iv;
                    using(var dec=aes.CreateDecryptor()){
                        var data=dec.TransformFinalBlock(p,16,p.Length-48);
                        if(data.Length<9)return null;
                        long n=BitConverter.ToInt64(data,1);
                        if(n<=0 || n<=highest-64)return null;
                        if(n>highest){
                            window=n-highest>=64?0:window<<(int)(n-highest);
                            highest=n;
                        }
                        ulong bit=1UL<<(int)(highest-n);
                        if((window&bit)!=0)return null;
                        window|=bit;
                        return data;
                    }
                }
            }
            bool Emit(byte type,byte[] frame,int count){
                lock(tx){
                    if(closed)return false;
                    try{
                        byte[] packet=Seal(type,frame,count);
                        return socket.Send(packet,packet.Length,target)==packet.Length;
                    }catch(SocketException){return false;}
                    catch(ObjectDisposedException){return false;}
                    catch(CryptographicException){return false;}
                }
            }
            internal bool Data(byte[] frame,int count){
                return count<=1103 && Active && Emit(3,frame,count);
            }
            internal void Start(UdpClient local,IPEndPoint game,byte[] address,int port){
                new Thread(delegate(){
                    while(!closed){
                        var probe=new byte[16];
                        BitConverter.GetBytes(clock.ElapsedMilliseconds).CopyTo(probe,8);
                        Emit(1,probe,8);
                        Thread.Sleep(clock.ElapsedMilliseconds<2000?125:1000);
                    }
                }){IsBackground=true}.Start();
                new Thread(delegate(){
                    while(!closed){
                        try{
                            IPEndPoint src=null;
                            var packet=socket.Receive(ref src);
                            if(!src.Address.Equals(target.Address) || src.Port<1024)continue;
                            var d=Open(packet);
                            if(d==null)continue;
                            if(d[0]==1){
                                lock(tx)target=src;
                                if(d.Length==17){
                                    var echo=new byte[16];Buffer.BlockCopy(d,9,echo,8,8);Emit(2,echo,8);
                                }else Emit(2,null,0);
                            }else if(d[0]==2){
                                lock(tx)target=src;
                                long received=clock.ElapsedMilliseconds;
                                if(d.Length==17){
                                    long mark=BitConverter.ToInt64(d,9);
                                    if(mark<0||mark<=lastEcho||mark>received||received-mark>=3000)continue;
                                    lastEcho=mark;Milliseconds=(int)(received-mark);
                                }else Milliseconds=-1;
                                Interlocked.Exchange(ref ack,received);
                            }else if(d[0]==3 && d.Length>12 && d.Length==12+d[10]*256+d[11]){
                                byte[] b=new byte[d.Length-1];
                                Encoding.ASCII.GetBytes("RYR1").CopyTo(b,0);
                                b[4]=(byte)(d[9]&1);address.CopyTo(b,5);
                                b[9]=(byte)(port>>8);b[10]=(byte)port;
                                Buffer.BlockCopy(d,12,b,11,d.Length-12);
                                local.Send(b,b.Length,game);Interlocked.Increment(ref Delivered);
                            }
                        }catch(SocketException){Thread.Sleep(20);}
                        catch(ObjectDisposedException){return;}
                        catch(CryptographicException){}
                    }
                }){IsBackground=true}.Start();
            }
            public void Dispose(){closed=true;socket.Close();}
        }
        // FEAT-RT-267: T7C2 carries a virtual player index, never a dial address.
        internal static IPAddress Slot(int i){return new IPAddress(new byte[]{127,0,0,(byte)(2+i)});}
        // FEAT-RT-268. Exchange UDP candidates over the authenticated race stream.
        // Only the port can come from the guest. The broker supplies the public IP.
        internal static void Signal(Stream s,string line){
            var bytes=Encoding.ASCII.GetBytes(line);
            if(bytes.Length>512)throw new IOException("Control length");
            var p=new byte[11+bytes.Length];bytes.CopyTo(p,11);Frame(s,16,p);
        }
        // FEAT-RT-269. One view per PC. Probe the race channel only while it is displayed.
        internal sealed class Meter {
            sealed class Peer {
                internal string Name;
                internal int Token,Ms=-1;
                internal long Sent=-6000,Seen=-12000,Via=-15000;
                internal bool Enabled;
            }
            readonly Peer[] peers=new Peer[16];
            readonly System.Diagnostics.Stopwatch clock=System.Diagnostics.Stopwatch.StartNew();
            readonly Action<string> send;
            readonly Mesh mesh;
            readonly int self;
            long relayOnly;
            int sequence;
            internal bool Ready;
            internal Meter(int slot,Mesh routes,Action<string> control){
                self=slot;mesh=routes;send=control;
            }
            internal void Relay(int slot){
                if(mesh==null)Interlocked.Increment(ref relayOnly);
                lock(peers)if(peers[slot]!=null)peers[slot].Via=clock.ElapsedMilliseconds;
            }
            internal void Receive(string line){
                if(line.StartsWith("L ",StringComparison.Ordinal)){
                    var roster=line.Substring(2).Split(',');
                    if(roster.Length!=16)return;
                    lock(peers){
                        for(int i=0;i<16;i++){
                            string raw=roster[i];
                            if(i==self||raw.Length<2){peers[i]=null;continue;}
                            string id=raw.Substring(1);
                            if(id.Length>20||!System.Text.RegularExpressions.Regex.IsMatch(id,@"^[A-Za-z0-9_-]+\z"))continue;
                            if(peers[i]==null||peers[i].Name!=id)peers[i]=new Peer{Name=id};
                            peers[i].Enabled=raw[0]=='1';
                        }
                        Ready=true;
                    }
                    return;
                }
                string[] f=line.Split(' ');int i2,nonce;
                if(f.Length!=3||!int.TryParse(f[1],out i2)||i2<0||i2>15||!int.TryParse(f[2],out nonce))return;
                if(f[0]=="Q"){send("A "+i2+" "+nonce);return;}
                if(f[0]!="A")return;
                lock(peers){
                    var p=peers[i2];long now=clock.ElapsedMilliseconds;
                    if(p==null||nonce<=0||p.Token!=nonce||now-p.Sent>5000)return;
                    p.Ms=(int)(now-p.Sent);p.Seen=now;p.Token=0;
                }
            }
            internal string Snapshot(){
                var result=new StringBuilder();
                var queries=new System.Collections.Generic.List<string>();
                lock(peers){
                    if(!Ready)return "";
                    long now=clock.ElapsedMilliseconds;
                    result.Append("V1|").Append(self).Append('|').Append(mesh==null?0:Interlocked.Read(ref mesh.Direct)).Append('|').Append(mesh==null?Interlocked.Read(ref relayOnly):Interlocked.Read(ref mesh.Relayed));
                    for(int i=0;i<16;i++){
                        Peer p=peers[i];if(p==null)continue;
                        var path=mesh==null?null:mesh.Live(i);
                        bool direct=path!=null;
                        int ms=direct?path.Milliseconds:now-p.Seen<10000?p.Ms:-1;
                        if(direct){p.Seen=-12000;p.Token=0;}
                        else if(p.Enabled && now-p.Sent>=5000){
                            p.Sent=now;p.Token=++sequence;
                            queries.Add("Q "+i+" "+p.Token);
                        }
                        result.Append(';').Append(i).Append('|').Append(p.Name).Append('|')
                              .Append(direct?(now-p.Via<8000?"M":"D"):"C").Append('|').Append(ms);
                    }
                }
                foreach(string q in queries)send(q);
                return result.ToString();
            }
        }

        internal sealed class Mesh:IDisposable {
            sealed class Link {
                internal IPAddress Peer;
                internal string Tag;
                internal byte[] Tx,Rx;
                internal int Port;
                internal UdpClient Socket;
                internal Punch Path;
                internal void Close(){if(Path!=null)Path.Dispose();else if(Socket!=null)Socket.Close();}
            }
            readonly Link[] links=new Link[16];
            readonly UdpClient local;
            readonly int game;
            readonly Action<string> send;
            bool closed;
            internal long Direct,Relayed;
            internal Mesh(UdpClient socket,int port,Action<string> control){local=socket;game=port;send=control;}
            internal int Active {
                get{int n=0;lock(links)foreach(var l in links)if(l!=null && l.Path!=null && l.Path.Active)n++;return n;}
            }
            // FEAT-RT-269: one snapshot of the selected path per remote player.
            internal Punch Live(int i){
                lock(links){var l=links[i];return l!=null && l.Path!=null && l.Path.Active?l.Path:null;}
            }
            internal bool TryData(int to,byte[] p){
                Punch path;
                lock(links){var l=links[to];path=l==null?null:l.Path;}
                if(path!=null && p.Length<=1111 && path.Active){
                    int n=p.Length-11;
                    p[8]=(byte)(p[4]&1);p[9]=(byte)(n>>8);p[10]=(byte)n;
                    if(path.Data(p,n+3)){Interlocked.Increment(ref Direct);return true;}
                }
                Interlocked.Increment(ref Relayed);return false;
            }
            // RFC 8489 Binding: accept only the mapped port for this transaction.
            static int Mapped(UdpClient u,int port){
#if MESH_LAB
                return port;
#else
                if(u.Client.AddressFamily!=AddressFamily.InterNetwork)return port;
                try{
                    IPAddress service=Array.Find(Dns.GetHostAddresses("stun.cloudflare.com"),a=>Internet(a));
                    if(service==null)return port;
                    var endpoint=new IPEndPoint(service,3478);
                    byte[] q=new byte[20];q[1]=1;q[4]=33;q[5]=18;q[6]=164;q[7]=66;
                    Buffer.BlockCopy(Punch.RandomKey(),0,q,8,12);
                    u.Client.ReceiveTimeout=1000;
                    u.Send(q,q.Length,endpoint);
                    IPEndPoint from=null;var response=u.Receive(ref from);
                    if(!endpoint.Equals(from)||response.Length<20||response[0]!=1||response[1]!=1||
                       response.Length!=20+response[2]*256+response[3])return port;
                    for(int i=4;i<20;i++)if(q[i]!=response[i])return port;
                    for(int i=20;i+4<=response.Length;){
                        int len=response[i+2]*256+response[i+3];
                        if(i+4+len>response.Length)break;
                        if(response[i]==0 && response[i+1]==32 && len==8 && response[i+5]==1){
                            int mapped=(response[i+6]*256+response[i+7])^0x2112;
                            if(mapped>=1024)return mapped;
                        }
                        i+=4+((len+3)&~3);
                    }
                }catch(SocketException){}finally{u.Client.ReceiveTimeout=0;}
                return port;
#endif
            }
            void Arm(int index,Link l){
                if(l.Socket==null||l.Port==0||l.Path!=null)return;
                l.Path=new Punch(l.Socket,new IPEndPoint(l.Peer,l.Port),l.Tx,l.Rx);
                l.Path.Start(local,new IPEndPoint(IPAddress.Loopback,game),Slot(index).GetAddressBytes(),VirtualPort);
            }
            internal void Control(string line){
                var f=line.Split(' ');int index;
                if(f.Length<2||!int.TryParse(f[1],out index)||index<0||index>=16)return;
                lock(links){
                    if(closed)return;
                    Link old=links[index];
                    if(f[0]=="D"){if(old!=null)old.Close();links[index]=null;return;}
                    if(f[0]=="P" && f.Length==4){
                        int port;
                        if(old!=null && f[2]==old.Tag && old.Port==0 && int.TryParse(f[3],out port) && port>=1024 && port<=65535){
                            old.Port=port;Arm(index,old);
                        }
                        return;
                    }
                    IPAddress peer;
                    if(f[0]!="O"||f.Length!=6||!IPAddress.TryParse(f[3],out peer)||!Reachable(peer))return;
                    if(old!=null)old.Close();
                    var l=new Link{Peer=peer,Tag=f[2],Tx=Convert.FromBase64String(f[4]),Rx=Convert.FromBase64String(f[5])};
                    if(l.Tx.Length!=64||l.Rx.Length!=64)throw new IOException("Invalid route");
                    links[index]=l;
                    ThreadPool.QueueUserWorkItem(delegate{
                        UdpClient socket=null;
                        try{
                            socket=new UdpClient(peer.AddressFamily);
                            socket.Client.Bind(new IPEndPoint(peer.AddressFamily==AddressFamily.InterNetwork?IPAddress.Any:IPAddress.IPv6Any,0));
                            int port=Mapped(socket,((IPEndPoint)socket.Client.LocalEndPoint).Port);
                            lock(links){
                                if(closed||links[index]!=l)return;
                                l.Socket=socket;socket=null;Arm(index,l);
                            }
                            send("P "+index+" "+l.Tag+" "+port);
                        }catch(Exception){ /* Relay stays available. */ }
                        finally{if(socket!=null)socket.Close();}
                    });
                }
            }
            public void Dispose(){lock(links){closed=true;foreach(var l in links)if(l!=null)l.Close();}}
        }

        internal static void LocalGame(UdpClient udp,int gamePort,Action<int,byte[]> route){
            var game=new IPEndPoint(IPAddress.Loopback,gamePort);
            while(true){
                IPEndPoint src=null;var p=udp.Receive(ref src);
                if(!game.Equals(src)||p.Length<12||p.Length>65507||p[0]!=82||p[1]!=89||p[2]!=82||p[3]!=49||
                   p[5]!=127||p[6]!=0||p[7]!=0||p[8]<2||p[8]>17||p[9]!=69||p[10]!=229)continue;
                route(p[8]-2,p);
            }
        }
        internal static void Frame(Stream s,int index,byte[] p){
            int n=p.Length-11;
            p[7]=(byte)index;p[8]=(byte)(p[4]&1);p[9]=(byte)(n>>8);p[10]=(byte)n;
            s.Write(p,7,n+4);
        }
        internal static void Frames(Stream s,Action<int,byte[]> deliver){
            while(true){
                int slot=s.ReadByte();if(slot<0)return;
                int flags=s.ReadByte(),a=s.ReadByte(),b=s.ReadByte(),n=a*256+b;
                if(slot>16||(slot==16 && n>512)||flags<0||flags>1||b<0||n<1||n>65496)throw new IOException("Invalid frame");
                byte[] p=new byte[n+11];p[4]=(byte)flags;
                for(int i=11;i<p.Length;){
                    int got=s.Read(p,i,p.Length-i);if(got==0)throw new EndOfStreamException();i+=got;
                }
                deliver(slot,p);
            }
        }
        internal static void Deliver(UdpClient udp,int gamePort,int source,byte[] p){
            p[0]=82;p[1]=89;p[2]=82;p[3]=49;p[5]=127;p[6]=p[7]=0;p[8]=(byte)(source+2);p[9]=69;p[10]=229;
            udp.Send(p,p.Length,new IPEndPoint(IPAddress.Loopback,gamePort));
        }
        internal static void GroupRace(UdpClient udp,Stream tls,int gamePort,int self,Mesh mesh=null,Meter meter=null){
            new Thread(delegate(){
                try{LocalGame(udp,gamePort,(dest,p)=>{if(dest!=self && (mesh==null||!mesh.TryData(dest,p))){
                    if(meter!=null)meter.Relay(dest);
                    lock(tls)Frame(tls,dest,p);
                }});}
                catch(Exception){try{tls.Close();}catch{}}
            }){IsBackground=true}.Start();
            try{Frames(tls,(src,p)=>{if(src==16){
                string line=Encoding.ASCII.GetString(p,11,p.Length-11);
                if(line.StartsWith("L ")||line.StartsWith("Q ")||line.StartsWith("A ")){if(meter!=null)meter.Receive(line);}
                else if(mesh!=null)mesh.Control(line);
            }else if(src!=self)Deliver(udp,gamePort,src,p);});}
            finally{if(mesh!=null)mesh.Dispose();udp.Close();}
        }

        internal static void Race(UdpClient udp,Stream tls,IPAddress peer,int gamePort,Punch punch=null)
        {
            var ip=peer.GetAddressBytes();
            int targetPort=IPAddress.IsLoopback(peer)?VirtualPort:3658;
            var game=new IPEndPoint(IPAddress.Loopback,gamePort);
            if(punch!=null)punch.Start(udp,game,ip,targetPort);
            var sender=new Thread(delegate(){
                try{
                    while(true){
                        IPEndPoint src=null;
                        byte[] p=udp.Receive(ref src);
                        if(!game.Equals(src) || p.Length<12 || p.Length>65507 ||
                           p[0]!=82 || p[1]!=89 || p[2]!=82 || p[3]!=49 ||
                           p[5]!=ip[0] || p[6]!=ip[1] || p[7]!=ip[2] || p[8]!=ip[3] ||
                           p[9]!=(targetPort>>8) || p[10]!=(targetPort&255))continue;
                        // Send a length and the game payload. Rebuild addressing locally.
                        int n=p.Length-11;
                        p[8]=(byte)(p[4]&1);p[9]=(byte)(n>>8);p[10]=(byte)n;
                        if(punch==null || !punch.Data(p,n+3))tls.Write(p,8,n+3);
                    }
                }catch(Exception){try{tls.Close();}catch{}}
            }){IsBackground=true};
            sender.Start();
            try{
                byte[] b=new byte[65507];
                Encoding.ASCII.GetBytes("RYR1").CopyTo(b,0);
                ip.CopyTo(b,5); b[9]=(byte)(targetPort>>8);b[10]=(byte)targetPort;
                while(true){
                    int flag=tls.ReadByte();
                    if(flag<0)return;
                    b[4]=(byte)(flag&1);
                    int hi=tls.ReadByte(),lo=tls.ReadByte();
                    if(hi<0 || lo<0)return;
                    int n=hi*256+lo;
                    if(n==0 || n>b.Length-11)throw new IOException("Invalid race packet.");
                    for(int i=11;i<11+n;){
                        int count=tls.Read(b,i,11+n-i);
                        if(count==0)return;
                        i+=count;
                    }
                    udp.Send(b,n+11,game);
                }
            }finally{udp.Close();}
        }
        // FEAT-RT-263: local broker only. Invites never supply a dial target.
        internal static readonly IPAddress RelayHost=IPAddress.Parse("127.0.0.2");
        internal static readonly IPAddress RelayGuest=IPAddress.Parse("127.0.0.3");
        internal const int VirtualPort=17893;
        internal static SslStream Broker(TcpClient socket,string pin,string command)
        {
            socket.NoDelay=true;
            socket.SendTimeout=socket.ReceiveTimeout=12000;
            if(!socket.ConnectAsync(IPAddress.Loopback,17894).Wait(5000))throw new IOException("Relay offline.");
            var s=new SslStream(socket.GetStream(),false,delegate(object o,X509Certificate cert,X509Chain chain,SslPolicyErrors errors){
                return cert!=null && Pin(cert)==pin;
            });
            try{
                s.AuthenticateAsClient("Turismo7Relay",null,SslProtocols.Tls12,false);
                Send(s,command);
                if(command!="HOST" && Read(s)!="PAIRED")throw new IOException("Relay room unavailable.");
                return s;
            }catch{s.Close();throw;}
        }
        // FEAT-RT-264. Only numeric, globally routable candidates. No DNS or third-party rendezvous.
        internal static bool Reachable(IPAddress ip)
        {
#if AUTO_TEST
            if(IPAddress.IsLoopback(ip))return true;
#endif
            if(ip.AddressFamily==AddressFamily.InterNetwork)return Internet(ip);
            var b=ip.GetAddressBytes();
            return b.Length==16 && (b[0]&224)==32 && ip.ScopeId==0 &&
                !(b[0]==32 && b[1]==1 && (b[2]==0 || (b[2]==13 && b[3]==184))) &&
                !(b[0]==32 && b[1]==2) && !(b[0]==63 && (b[1]&240)==240);
        }
        internal static string EncodeEndpoint(IPEndPoint ep)
        {
            return Convert.ToBase64String(ep.Address.GetAddressBytes())+"."+ep.Port;
        }
        internal static IPEndPoint DecodeEndpoint(string value)
        {
            string[] fields=value.Split('.');
            int port;
            if(fields.Length!=2 || !int.TryParse(fields[1],out port) || port<1024 || port>65535)
                throw new ArgumentException("Invalid invite endpoint.");
            try{
                var ep=new IPEndPoint(new IPAddress(Convert.FromBase64String(fields[0])),port);
                if(!Reachable(ep.Address) || EncodeEndpoint(ep)!=value)throw new ArgumentException("Invalid invite address.");
                return ep;
            }catch(FormatException){throw new ArgumentException("Invalid invite.");}
        }
        // FEAT-RT-266: WebSocket over outbound HTTPS. Guests can only dial the fixed pilot name on workers.dev.
        internal sealed class Shared : Stream
        {
            readonly System.Net.WebSockets.ClientWebSocket ws=new System.Net.WebSockets.ClientWebSocket();
            readonly CancellationTokenSource stop=new CancellationTokenSource();
            int read=-1,write=15000;
            internal static string[] Settings(string candidate=null){
#if SHARED_TEST
                return new[]{"wss://127.0.0.1:44886/t7","lab-only","test"};
#else
                var dir=AppDomain.CurrentDomain.BaseDirectory;
                if(System.Reflection.Assembly.GetExecutingAssembly().GetName().Name=="Turismo7Server")
                    dir=Path.GetFullPath(Path.Combine(dir,".."));
                string file=candidate??Path.Combine(dir,"Turismo7Relay.host");
                if(!File.Exists(file)||new FileInfo(file).Length>512)throw new IOException("Relay unavailable.");
                var config=File.ReadAllLines(file);
                if(config.Length!=2 || !System.Text.RegularExpressions.Regex.IsMatch(config[0],@"^turismo7-pilot\.[a-z0-9-]{1,63}\.workers\.dev$") ||
                  !System.Text.RegularExpressions.Regex.IsMatch(config[1],@"^[a-zA-Z0-9_-]{32,128}$"))throw new IOException("Relay unavailable.");
                return new[]{"wss://"+config[0]+"/t7",config[1],config[0].Split('.')[1]};
#endif
            }
            // FEAT-RT-268: only the host LINK receives verified candidate addresses.
            internal IPAddress Owner,Peer;
            internal static Shared Connect(string command,string label=null,bool hybrid=false){
                string[] config;
                if(label==null)config=Settings();
                else{
                    if(!System.Text.RegularExpressions.Regex.IsMatch(label,@"^[a-z0-9-]{1,63}\z") || !command.StartsWith("JOIN "))throw new IOException("Invalid room.");
#if SHARED_TEST
                    config=Settings();
#else
                    config=new[]{"wss://turismo7-pilot."+label+".workers.dev/t7"};
#endif
                }
                ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
                var s=new Shared();
                try{
                    if(label==null)s.ws.Options.SetRequestHeader("X-T7-Access",config[1]);
                    else s.ws.Options.SetRequestHeader("X-T7-Room",command.Substring(5));
                    if(hybrid)s.ws.Options.SetRequestHeader("X-T7-Hybrid","1");
                    s.ws.Options.KeepAliveInterval=TimeSpan.FromSeconds(20);
                    using(var deadline=new CancellationTokenSource(10000))
                        s.ws.ConnectAsync(new Uri(config[0]),deadline.Token).GetAwaiter().GetResult();
                    s.ReadTimeout=15000;
                    Wire.Send(s,command);
                    if(command!="HOST"){
                        var result=Wire.Read(s).Split(' ');
                        if(result[0]!="PAIRED")throw new IOException("Relay room unavailable.");
                        IPAddress owner,peer;
                        if(hybrid && label==null && result.Length==3 && IPAddress.TryParse(result[1],out owner) &&
                           IPAddress.TryParse(result[2],out peer) && Reachable(peer) && Reachable(owner)){
                            s.Owner=owner;s.Peer=peer;
                        }
                    }
                    s.ReadTimeout=command=="HOST"?45000:15000;
                    return s;
                }catch(System.Net.WebSockets.WebSocketException){s.Dispose();throw new IOException("Relay unavailable.");}
                catch(OperationCanceledException){s.Dispose();throw new IOException("Relay timeout.");}
                catch{s.Dispose();throw;}
            }
            public override bool CanTimeout{get{return true;}}
            public override int ReadTimeout{get{return read;}set{read=value;}}
            public override int WriteTimeout{get{return write;}set{write=value;}}
            public override bool CanRead{get{return true;}}
            public override bool CanWrite{get{return true;}}
            public override bool CanSeek{get{return false;}}
            public override long Length{get{throw new NotSupportedException();}}
            public override long Position{get{throw new NotSupportedException();}set{throw new NotSupportedException();}}
            public override void Flush(){}
            public override void SetLength(long n){throw new NotSupportedException();}
            public override long Seek(long n,SeekOrigin o){throw new NotSupportedException();}
            public override int Read(byte[] b,int i,int n){
                if(n==0)return 0;
                using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(stop.Token)){
                    timeout.CancelAfter(read);
                    while(true){
                        var result=ws.ReceiveAsync(new ArraySegment<byte>(b,i,n),timeout.Token).GetAwaiter().GetResult();
                        if(result.MessageType==System.Net.WebSockets.WebSocketMessageType.Close)return 0;
                        if(result.MessageType!=System.Net.WebSockets.WebSocketMessageType.Binary)throw new IOException("Relay data");
                        if(result.Count>0)return result.Count;
                    }
                }
            }
            public override void Write(byte[] b,int i,int n){
                using(var timeout=CancellationTokenSource.CreateLinkedTokenSource(stop.Token)){
                    timeout.CancelAfter(write);
                    ws.SendAsync(new ArraySegment<byte>(b,i,n),System.Net.WebSockets.WebSocketMessageType.Binary,true,timeout.Token).GetAwaiter().GetResult();
                }
            }
            protected override void Dispose(bool disposing){
                if(disposing){stop.Cancel();ws.Dispose();}
                base.Dispose(disposing);
            }
        }
        internal static string RandomHex(int size)
        {
            byte[] bytes = new byte[size];
            using(var rng=RandomNumberGenerator.Create()) rng.GetBytes(bytes);
            return BitConverter.ToString(bytes).Replace("-","").ToLowerInvariant();
        }
        internal static string Pin(X509Certificate cert)
        {
            using(var hash=SHA256.Create()) return Convert.ToBase64String(hash.ComputeHash(cert.GetRawCertData()));
        }
        internal static void Send(Stream s,string line)
        {
            byte[] data=Encoding.ASCII.GetBytes(line+"\n");
            s.Write(data,0,data.Length); s.Flush();
        }
        internal static string Read(Stream s)
        {
            var text=new StringBuilder();
            while(text.Length<256) {
                int c=s.ReadByte();
                if(c==10) return text.ToString();
                if(c<32 || c>126) throw new IOException("LAN connection closed.");
                text.Append((char)c);
            }
            throw new IOException("Invalid LAN response.");
        }
        // FEAT-RT-266. Do not serialize reads and writes through Stream.BeginRead on Framework.
        internal static void Duplex(Stream left,Stream right){
            Action<Stream,Stream> copy=delegate(Stream src,Stream dst){
                try{src.CopyTo(dst);}catch(Exception){}finally{try{dst.Close();}catch{}}
            };
            var thread=new Thread(delegate(){copy(left,right);}){IsBackground=true};
            thread.Start();copy(right,left);
        }
        internal static void Pump(Stream left,Stream right)
        {
            var up=left.CopyToAsync(right);
            var down=right.CopyToAsync(left);
            Task.WaitAny(up,down);
            if(up.IsFaulted || down.IsFaulted) return;
        }
        internal static void Listen(TcpListener socket,Action<TcpClient> handle,int limit)
        {
            var slots=new SemaphoreSlim(limit);
            var thread=new Thread(delegate() {
                while(true) {
                    TcpClient c;
                    try { c=socket.AcceptTcpClient(); } catch(SocketException){return;} catch(ObjectDisposedException){return;} catch(InvalidOperationException){return;}
                    if(!slots.Wait(0)){c.Close();continue;}
                    ThreadPool.QueueUserWorkItem(delegate {
                        try { using(c){ c.NoDelay=true; c.ReceiveTimeout=c.SendTimeout=12000; handle(c); } }
                        catch(Exception e){Console.Error.WriteLine("Turismo7 LAN: "+e.GetType().Name);}
                        finally{slots.Release();}
                    });
                }
            }) {IsBackground=true};
            thread.Start();
        }
    }
}
