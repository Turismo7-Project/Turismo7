using System;
using System.IO;
using System.Reflection;
using D=System.Collections.Generic.Dictionary<string,object>;

// FIX-RT-322: exercise the built server without game data or network services.
class LobbyTest {
    static Type server;
    static object instance;
    static int checks;
    static object Call(string name, params object[] args) {
        return server.GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(instance,args);
    }
    static void Expect(string label, int expected, params object[] terms) {
        var reply=(D)Call("SearchRooms", new D{{"query",new D{{"$and",terms}}}});
        int count=(int)reply["matched_count"];
        Console.WriteLine("{0}: {1}",label,count);
        if(count!=expected || ((object[])reply["rooms"]).Length!=expected) throw new Exception(label);
        checks++;
    }
    static int Main(string[] args) {
        var dir=Path.Combine(Path.GetTempPath(),"Turismo7-lobby-"+Guid.NewGuid().ToString("N"));
        try {
            server=Assembly.LoadFrom(args[0]).GetType("Turismo7.Server.Gt7",true);
            instance=Activator.CreateInstance(server,dir,new Action<string>(Console.WriteLine),null);
            var host=new D{{"user_id","1"},{"np_online_id","TestHost"}};
            var guest=new D{{"user_id","2"},{"np_online_id","TestGuest"}};
            var track=new D{{"search_criteria.track",2}};
            Call("CreateRoom",new D{{"name","Test"},{"room_version",459858},{"search_criteria",new D{{"track",1}}},{"attributes",new D{{"hidden",false},{"closed",false}}}},host);
            Expect("compatible",1,new D{{"room_version",1106}});
            Expect("incompatible",0,new D{{"room_version",1107}});
            Expect("unmatched track",0,track);
            Call("UpdateRoom","/room/update_info",new D{{"search_criteria",new D{{"track",2}}}},host);
            Expect("updated track",1,track);
            Expect("old track",0,new D{{"search_criteria.track",1}});
            Expect("nested visibility",1,new D{{"attributes.hidden",false}});
            Call("UpdateRoom","/room/update_info",new D{{"attributes",new D{{"hidden",true}}}},host);
            Expect("private",0);
            Call("UpdateRoom","/room/update_info",new D{{"attributes",new D{{"closed",false}}}},host);
            Expect("partial update still private",0);
            Call("UpdateRoom","/room/update_info",new D{{"attributes",new D{{"hidden",false}}}},guest);
            Expect("guest cannot reopen",0);
            Call("UpdateRoom","/room/update_info",new D{{"attributes",new D{{"hidden",false},{"closed",true}}}},host);
            Expect("closed",0);
            Call("UpdateRoom","/room/update_info",new D{{"attributes",new D{{"closed",false}}}},host);
            Expect("reopened",1,track);
            instance=Activator.CreateInstance(server,dir,new Action<string>(Console.WriteLine),null);
            Expect("reload",1,track);
            // FIX-RT-323: an expired room must not reappear after restarting the host.
            var map=(System.Collections.Generic.Dictionary<long,D>)server.GetField("rooms",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(instance);
            long id=System.Linq.Enumerable.First(map.Keys);
            map[id]["seen"]=DateTime.UtcNow.AddMinutes(-3);
            Call("SaveRooms");
            instance=Activator.CreateInstance(server,dir,new Action<string>(Console.WriteLine),null);
            Expect("expired on restart",0);
            Call("CreateRoom",new D{{"name","Second"},{"np_session_id","old"}},host);
            map=(System.Collections.Generic.Dictionary<long,D>)server.GetField("rooms",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(instance);
            long second=System.Linq.Enumerable.First(map.Keys);
            if(second<=id)throw new Exception("room id reused");
            Call("UpdateRoom","/room/update_info",new D{{"np_session_id","current"}},host);
            if((string)map[second]["np_session_id"]!="current")throw new Exception("stale session");
            map[second]["seen"]=DateTime.UtcNow.AddMinutes(-3);
            if(Call("RoomDetail",second)!=null)throw new Exception("expired room detail");
            Expect("expired in search",0);
            Call("CreateRoom",new D{{"name","Third"}},host);
            Call("UpdateRoom","/room/heartbeat",new D(),host);
            Expect("live heartbeat",1);
            Call("DeleteRooms",host);
            Expect("deleted",0);
            Console.WriteLine("PASS: "+checks+" lobby checks");
            return 0;
        } catch(Exception e){Console.Error.WriteLine(e.GetBaseException().Message);return 1;}
        finally {if(Directory.Exists(dir))Directory.Delete(dir,true);}
    }
}
