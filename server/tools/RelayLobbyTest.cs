using System;
using System.IO;
using System.Reflection;
using System.Net;
using System.Net.Sockets;
using Turismo7;
using Turismo7.Server;
using Turismo7.Lan;
using D=System.Collections.Generic.Dictionary<string,object>;

// FIX-RT-323: two local endpoints, real private relay and lobby methods.
// The test request is a single byte, not game traffic. No account or GT7 files.
class RelayLobbyTest {
    static object server;
    static object Call(string method, params object[] args) {
        return server.GetType().GetMethod(method,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(server,args);
    }
    static void Query(int expected) {
        using(var c=new TcpClient("127.0.0.1",7890)) {
            c.ReceiveTimeout=6000;
            var s=c.GetStream(); s.WriteByte(1);
            if(s.ReadByte()!=expected)throw new Exception("Unexpected room count");
        }
    }
    static void Race(UdpClient game,int port,IPAddress peer,int expectedPort,IPAddress source) {
        byte[] packet={82,89,82,49,0,0,0,0,0,0,0,42,17};
        peer.GetAddressBytes().CopyTo(packet,5);
        packet[9]=(byte)(Wire.VirtualPort>>8); packet[10]=(byte)(Wire.VirtualPort&255);
        game.Send(packet,packet.Length,new IPEndPoint(IPAddress.Loopback,port));
        IPEndPoint sender=null;var b=game.Receive(ref sender);
        if(sender.Port!=expectedPort || b.Length!=packet.Length || b[11]!=42 || b[12]!=17 ||
           b[8]!=source.GetAddressBytes()[3])throw new Exception("Race relay mismatch");
    }
    static int Main(string[] args) {
        var dir=Path.Combine(Path.GetTempPath(),"Turismo7-loop-"+Guid.NewGuid().ToString("N"));
        try {
            var type=Assembly.LoadFrom(args[0]).GetType("Turismo7.Server.Gt7",true);
            server=Activator.CreateInstance(type,dir,new Action<string>(Console.WriteLine),null);
            var owner=new D{{"user_id","1"},{"np_online_id","TestHost"}};
            var host=new LanHost(Wire.RelayHost,(id,pw)=>null,(s,a,b,id)=>{
                if(s.ReadByte()!=1)return;
                var query=new D{{"query",new D{{"$and",new object[]{new D{{"room_version",1106}}}}}}};
                s.WriteByte((byte)(int)((D)Call("SearchForPlayer",query,id))["matched_count"]);s.Flush();
            },Wire.RelayHost,17981,true);
            host.LobbyStatus=id=>(string)Call("LobbyStatus",id);
            if(LanHost.ClassifyWan(IPAddress.Parse("100.64.0.1"))!="cgnat" ||
               LanHost.ClassifyWan(IPAddress.Parse("100.127.255.254"))!="cgnat" ||
               LanHost.ClassifyWan(IPAddress.Parse("192.168.3.1"))!="private")throw new Exception("WAN");
            using(var guest=new LanGuest(host.Code())){
                guest.Start();
                if(guest.HostRelease()!=Wire.Release)throw new Exception("Host release check failed");
                if(!guest.Alive() || !String.IsNullOrEmpty(host.Code()))throw new Exception("Invite or ping failed");
                if(guest.Rooms()!="0 0 -1")throw new Exception("No GT7 query");
                Query(0);
                if(guest.Rooms()!="0 0 0")throw new Exception("Empty result");
                Call("CreateRoom",new D{{"name","Test"},{"room_version",459858}},owner);
                Query(1);
                if(guest.Rooms()!="1 1 1" || !host.Manage("diagnose").StartsWith("1 1 -1 local yes"))throw new Exception("per-player result");
                Call("UpdateRoom","/room/update_info",new D{{"attributes",new D{{"hidden",true}}}},owner);
                Query(0);
                if(guest.Rooms()!="1 0 0")throw new Exception("Hidden");
                Call("UpdateRoom","/room/update_info",new D{{"attributes",new D{{"hidden",false}}}},owner);
                Query(1);
                Call("DeleteRooms",owner); Query(0);
                if(guest.Rooms()!="0 0 0")throw new Exception("Deleted");
                Console.WriteLine("PASS WAN classification, authenticated room reports and per-player search");
                Console.WriteLine("PASS private invite, ping, consumed code and 5 room queries");
                using(var game=new UdpClient(new IPEndPoint(IPAddress.Loopback,3658))){
                    game.Client.ReceiveTimeout=4000;
                    Race(game,7890,Wire.RelayHost,17981,Wire.RelayGuest);
                    Race(game,17981,Wire.RelayGuest,7890,Wire.RelayHost);
                    Console.WriteLine("PASS bidirectional race transport");
                    var field=typeof(LanGuest).GetField("race",BindingFlags.NonPublic|BindingFlags.Instance);
                    var first=(UdpClient)field.GetValue(guest);
                    first.Close();
                    for(int i=0;i<60 && (first==field.GetValue(guest)||!guest.Alive());i++) System.Threading.Thread.Sleep(150);
                    if(first==field.GetValue(guest)||!guest.Alive())throw new Exception("Reconnect failed");
                    Race(game,7890,Wire.RelayHost,17981,Wire.RelayGuest);
                    Race(game,17981,Wire.RelayGuest,7890,Wire.RelayHost);
                    Console.WriteLine("PASS recovery with existing session");
                }
            }
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e.GetBaseException().Message);return 1;}
        finally{if(Directory.Exists(dir)) Directory.Delete(dir,true);}
    }
}
