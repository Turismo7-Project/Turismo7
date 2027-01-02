// SPDX-License-Identifier: GPL-2.0-only
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using Map = System.Collections.Generic.Dictionary<string, object>;

namespace Turismo7
{
    // FEAT-RT-200. Only portable preferences cross the export boundary.
    // FEAT-RT-362. Read sensors exposed by a local hardware monitor. No driver installation.
    internal static class CpuThermals
    {
        internal static int Rank(string id,string name,double value) {
            if(!(value>0 && value<149.5) || String.IsNullOrEmpty(id) || String.IsNullOrEmpty(name))return 0;
            string[] parts=id.ToLowerInvariant().Trim('/').Split('/');
            if(parts.Length<4 || parts[2]!="temperature" ||
                (parts[0]!="amdcpu" && parts[0]!="intelcpu" && parts[0]!="cpu"))return 0;
            string n=name.ToLowerInvariant();
            if(n.Contains("package") || n.Contains("tdie") || n.Contains("tctl"))return 3;
            if(n.Contains("core max") || n.Contains("cores max"))return 2;
            return n.Contains("core") || n.Contains("ccd") ? 1 : 0;
        }
        // FEAT-RT-365: peak CPU core clock and unambiguous GPU core/board sensors.
        internal static void ExtraSensor(string id,string name,double value,int[] data,ref string gpu) {
            if(string.IsNullOrEmpty(id) || string.IsNullOrEmpty(name) || !(value>0 && value<15000))return;
            var parts=id.Trim('/').ToLowerInvariant().Split('/');
            if(parts.Length!=4)return;
            string label=name.ToLowerInvariant();
            if(parts[0]=="intelcpu" || parts[0]=="amdcpu" || parts[0]=="cpu"){
                if(parts[2]=="clock" && label.Contains("core"))data[1]=Math.Max(data[1],(int)Math.Round(value));
                return;
            }
            if(!parts[0].StartsWith("gpu"))return;
            string device=parts[0]+"/"+parts[1];
            if(gpu==null)gpu=device;
            if(gpu!=device){gpu="multiple";data[2]=data[3]=-1;return;}
            if(parts[2]=="clock" && label=="gpu core")data[2]=(int)Math.Round(value);
            if(parts[2]=="power" && (label=="gpu power" || label=="gpu board power" || label=="gpu total board power") && value<2000)data[3]=(int)Math.Round(value);
        }
        static int[] Read(string provider,bool extra) {
            int[] data={-1,-1,-1,-1};
            string gpu=null;
            try {
                int rank=0,temperature=-1;
                using(var query=new ManagementObjectSearcher(@"root\"+provider,
                    "SELECT Identifier,Name,Value FROM Sensor WHERE SensorType='Temperature'"+(extra?" OR SensorType='Clock' OR SensorType='Power'":""))) {
                    query.Options.Timeout=TimeSpan.FromSeconds(2);
                    using(var sensors=query.Get())foreach(ManagementObject sensor in sensors)using(sensor) {
                        double value=Convert.ToDouble(sensor["Value"]);
                        if(extra)ExtraSensor(sensor["Identifier"] as string,sensor["Name"] as string,value,data,ref gpu);
                        int r=Rank(sensor["Identifier"] as string,sensor["Name"] as string,value);
                        if(r>rank || (r>0 && r==rank && value>temperature)){
                            rank=r;temperature=(int)Math.Round(value);
                        }
                    }
                }
                data[0]=temperature;
            } catch(Exception){return new[]{-1,-1,-1,-1};}
            return data;
        }
        internal static void Start(int pid,bool extra=false) {
            System.Threading.Tasks.Task.Run(delegate {
                try {
                    using(var process=System.Diagnostics.Process.GetProcessById(pid))
                    using(var file=System.IO.MemoryMappedFiles.MemoryMappedFile.CreateNew(@"Local\Turismo7.Cpu."+pid,32))
                    using(var view=file.CreateViewAccessor()) {
                        while(!process.HasExited) {
                            int[] values=Read("LibreHardwareMonitor",extra);
                            if(!values.Any(v=>v>0))values=Read("OpenHardwareMonitor",extra);
                            long tick=(long)Environment.TickCount<<32;
                            for(int i=0;i<values.Length;i++)view.Write(i*8,tick|(long)(uint)values[i]);
                            if(process.WaitForExit(values.Any(v=>v>0)?1500:15000))break;
                        }
                    }
                } catch(Exception){ /* A missing provider or a closed game must not interrupt play. */ }
            });
        }
    }

    internal static class PortableProfile
    {
        internal static readonly Dictionary<string,string[]> Rules = new Dictionary<string,string[]> {
            {"General.weight_unit", new[]{"","kg","lbs"}},
            {"General.torque_unit", LoaderForm.TorqueUnits},
            {"General.power_unit", LoaderForm.PowerUnits},
            {"GPU.upscale_quality", RenderResolution.DlssModes},
            {"GPU.present_mode",new[]{"Mailbox","Fifo","Immediate"}},
            {"GPU.texture_lod_bias", new[]{"0","-0.5","-1"}},
            {"GPU.dlss_texture_detail", new[]{"full","reduced","off"}},
            {"GPU.ps4_pro_mode",new[]{"off","4k","1080p","full","custom"}},{"GPU.ps4_pro_checkerboard",null},
            {"GPU.t7_profile",new[]{"0","1","2","3","4","5","6","7"}},
            {"GPU.t7_af",new[]{"0","1","2","3","4"}},{"GPU.t7_detail",null},
            {"GPU.t7_highlights",new[]{"0","1","2"}},{"GPU.t7_tone",new[]{"0","1","2"}},
            {"GPU.t7plus_profile",new[]{"0","1","2","3","4","5"}},{"GPU.t7plus_aa",new[]{"0","1","2","3","4","5","6","7"}},
            {"GPU.t7_monitor_mirror",new[]{"0","1","2"}},{"GPU.t7_spray",new[]{"0","1","2","3"}},
            {"GPU.t7_vr_scale",new[]{"0","1","2","3"}},{"GPU.t7_vr_mirror",new[]{"0","1","2","3"}},{"GPU.t7_particles",new[]{"0","1","2"}},
            {"GPU.t7_hud_opacity",new[]{"0","1","2","3","4"}},
            {"GPU.t7_submit",new[]{"0","1","2"}},
            {"GPU.t7_cache_policy",new[]{"0","1","2"}},
            {"GPU.t7_hud_scale",new[]{"0","1","2","3","4"}},
            {"GPU.t7_show_fps",null},
            {"GPU.t7_show_out",null},
            {"GPU.t7_show_ms",null},
            {"GPU.t7_show_gpu",null},
            {"GPU.t7_show_cpu",null},
            {"GPU.t7_show_vram",null},
            {"GPU.t7_show_ram",null},
            {"GPU.t7_show_low",null},
            {"GPU.t7_show_cputemp",null},
            {"GPU.t7_show_gputemp",null},
            {"GPU.t7_show_ffb",null},
            {"GPU.t7_show_pso",null},
            {"GPU.t7_show_graph",null},
            {"GPU.t7_show_cpuclock",null},{"GPU.t7_show_gpuclock",null},{"GPU.t7_show_power",null},
            {"GPU.t7_hud_race",new[]{"0","1"}},
            {"GPU.t7_hud",new[]{"0","1","2","3"}},{"GPU.t7_hud_position",new[]{"0","1","2"}},
            {"GPU.t7plus_lod_1",new[]{"0","1","2","3"}},
            {"GPU.t7plus_lod_2",new[]{"0","1","2","3"}},
            {"GPU.t7plus_lod_3",new[]{"0","1","2","3"}},
            {"GPU.t7plus_lod_4",new[]{"0","1","2","3"}},
            {"GPU.t7plus_af",new[]{"0","1","2","3","4"}},{"GPU.t7plus_texture",new[]{"0","1","2","3"}},{"GPU.t7plus_sharp",new[]{"0","1","2","3"}},
            {"GPU.t7_sharp",new[]{"0","1","2","3","4"}},{"GPU.t7_wide",new[]{"0","1","2","3","4"}},{"GPU.t7_parallel",new[]{"0","1"}},
            {"GPU.shadow_map_size",new[]{"512","1024","2048","4096","8192"}},
            {"GPU.shadow_range",new[]{"0.5","1","2","4"}},{"GPU.cube_pixels",new[]{"64","128","256","512","1024"}},
            {"GPU.wet_mirror_smooth",new[]{"0.5","1","4","8","16","32","64"}},
            {"GPU.wet_reflections",null},{"GPU.no_spectators",null},{"GPU.ps4_pro_blur",null},
            {"GPU.ps4_pro_replays60",null},{"GPU.ps4_pro_replay_blur",null},{"GPU.ps4_pro_garage60",null},{"GPU.ps4_pro_lod",null},
            {"GPU.native_resolution", new[]{"game","auto"}},
            {"General.show_fps_counter", null}, {"General.show_splash", null}
        };
        // FEAT-RT-203. Accept only canonical sizes understood by the existing renderer.
        internal static bool Accepted(string key, object value)
        {
            string[] choices;
            if(key==null || !Rules.TryGetValue(key,out choices)) return false;
            if(choices==null) return value is bool;
            if(key.StartsWith("GPU.t7plus_",StringComparison.Ordinal))return (value is int || value is string) && choices.Contains(value.ToString());
            if(key.StartsWith("GPU.t7_",StringComparison.Ordinal))return value is int && choices.Contains(value.ToString());
            string text=value as string;
            if(choices.Contains(text)) return true;
            if(key!="GPU.native_resolution" || string.IsNullOrEmpty(text) || text.Length>9 ||
                text.Any(c=>c!='x' && (c<'0' || c>'9'))) return false;
            var size=RenderResolution.NativeSize(text,Size.Empty);
            return size.HasValue && size.Value.Width<=7680 && size.Value.Height<=2160 &&
                RenderResolution.ModeKey(size.Value)==text;
        }

        // FIX-RT-351: older JSON exports also used string IDs for Graphics+.
        static object NormalizePlus(string key,object value) {
            int n;
            return key.StartsWith("GPU.t7plus_",StringComparison.Ordinal) && value is string && int.TryParse((string)value,out n)?(object)n:value;
        }
        internal static string Json(object value) { return new JavaScriptSerializer().Serialize(value); }
        internal static Map Parse(string text)
        {
            var doc = new JavaScriptSerializer { MaxJsonLength=8192, RecursionLimit=5 }.DeserializeObject(text) as Map;
            if (doc == null || !doc.ContainsKey("schema") || !doc.ContainsKey("values") || doc.Count!=2)
                throw new InvalidDataException("schema");
            // Version 0 stored the same safe keys without the section prefix.
            bool legacy = Equals(doc["schema"],0);
            if (!legacy && !Equals(doc["schema"],1)) throw new InvalidDataException("schema");
            var values = doc["values"] as Map;
            if (values==null || values.Count==0) throw new InvalidDataException("values");
            var clean = new Map();
            foreach (var item in values) {
                string key = legacy ? Rules.Keys.SingleOrDefault(k=>k.Split('.')[1]==item.Key) : item.Key;
                if(!Accepted(key,item.Value))
                    throw new InvalidDataException("values");
                clean.Add(key,NormalizePlus(key,item.Value));
            }
            return clean;
        }
        static readonly string[] GraphicSwitches={"GPU.fsr_enabled","GPU.fsr3_enabled","GPU.dlss_enabled","GPU.rcas_enabled","GPU.screen_stretch","GPU.framegen_enabled","GPU.dlssg_enabled"};
        static readonly string[] Shapes={"auto","16:9","16:10","4:3","21:9","32:9"};
        internal static readonly string[] ViewOptions={"GPU.full_screen","GPU.full_screen_mode","GPU.window_width","GPU.window_height","GPU.race_fps_lock","GPU.hdr_allowed"};
        static bool ValidView(string key,object value){
            switch(key){
                case "GPU.full_screen":case "GPU.hdr_allowed":return value is bool;
                case "GPU.full_screen_mode":return new[]{"Windowed","Borderless","Fullscreen"}.Contains(value as string);
                case "GPU.window_width":return value is int && (int)value>=320 && (int)value<=7680;
                case "GPU.window_height":return value is int && (int)value>=200 && (int)value<=4320;
                case "GPU.race_fps_lock":return value is int && LoaderForm.OfferedRaceFrameRate(value)==(int)value;
                default:return false;
            }
        }
        internal static string GraphicsJson(Map config){
            var data=Capture(config).Where(x=>x.Key.StartsWith("GPU.")).ToDictionary(x=>x.Key,x=>x.Value);
            foreach(string k in GraphicSwitches){
                var value=Get(config,k);
                data[k]=value is bool?value:(object)(k=="GPU.fsr3_enabled" || k=="GPU.rcas_enabled");
            }
            foreach(var key in ViewOptions)if(ValidView(key,Get(config,key)))data[key]=Get(config,key);
            var shape=Get(config,"GPU.screen_aspect") as string;
            data["GPU.screen_aspect"]=Shapes.Contains(shape)?shape:"auto";
            return Json(new {format="Turismo7.Graphics.1",values=data});
        }
        internal static Map GraphicsRead(string text){
            var obj=new JavaScriptSerializer{MaxJsonLength=8192,RecursionLimit=5}.DeserializeObject(text) as Map;
            if(obj==null)throw new InvalidDataException("Turismo7.Graphics.1");
            if(obj.ContainsKey("schema")){
                var old=Parse(text).Where(x=>x.Key.StartsWith("GPU.")).ToDictionary(x=>x.Key,x=>x.Value);
                if(old.Count==0)throw new InvalidDataException("GPU");
                return old;
            }
            if(obj.Count!=2 || !obj.ContainsKey("format") || !Equals(obj["format"],"Turismo7.Graphics.1"))
                throw new InvalidDataException("Turismo7.Graphics.1");
            var values=obj["values"] as Map;
            if(values==null || values.Count==0)throw new InvalidDataException("GPU");
            foreach(var kv in values){
                if(!kv.Key.StartsWith("GPU.") || !(Accepted(kv.Key,kv.Value) || ValidView(kv.Key,kv.Value) ||
                    (GraphicSwitches.Contains(kv.Key) && kv.Value is bool) ||
                    (kv.Key=="GPU.screen_aspect" && Shapes.Contains(kv.Value as string))))
                    throw new InvalidDataException(kv.Key);
            }
            foreach(var key in values.Keys.ToArray())values[key]=NormalizePlus(key,values[key]);
            if(Equals(values.ContainsKey("GPU.framegen_enabled")?values["GPU.framegen_enabled"]:null,true)
                && Equals(values.ContainsKey("GPU.dlssg_enabled")?values["GPU.dlssg_enabled"]:null,true))
                throw new InvalidDataException("DLSS-G + FSR-G");
            return values;
        }
        internal static void ApplyGraphics(Map config,string text){
            var values=GraphicsRead(text);
            if(!values.ContainsKey("GPU.t7_profile"))values["GPU.t7_profile"]=5;
            if(Equals(values.ContainsKey("GPU.dlss_enabled")?values["GPU.dlss_enabled"]:Get(config,"GPU.dlss_enabled"),true)
                && Equals(values.ContainsKey("GPU.fsr_enabled")?values["GPU.fsr_enabled"]:Get(config,"GPU.fsr_enabled"),true))
                throw new InvalidDataException("DLSS + FSR");
            Merge(config,values);
        }

        internal static string Pack(Map values) {
            string text=Json(new {schema=1,values=values});
            Parse(text);
            return text;
        }
        internal static Map Read(string path) {
            if(new FileInfo(path).Length>8192) throw new InvalidDataException("8 KiB");
            return Parse(File.ReadAllText(path));
        }
        internal static object Get(Map config,string key) {
            string[] parts=key.Split('.');
            object group,v;
            return config.TryGetValue(parts[0],out group) && group is Map && ((Map)group).TryGetValue(parts[1],out v) ? v : null;
        }
        internal static Map Capture(Map config) {
            var result=new Map();
            foreach(var rule in Rules) {
                object v=Get(config,rule.Key);
                if(rule.Key=="GPU.native_resolution" && v==null && Equals(Get(config,"GPU.native_4k"),true))
                    v="3840x2160";
                if(v==null && (rule.Key.StartsWith("GPU.ps4_pro_") || rule.Key.StartsWith("GPU.t7_") || rule.Key.StartsWith("GPU.t7plus_") || LoaderForm.PreviewKeys.Contains(rule.Key.Substring(4)) || rule.Key=="GPU.no_spectators"))continue;
                if(Accepted(rule.Key,v)) result.Add(rule.Key,NormalizePlus(rule.Key,v));
                else if(v==null) result.Add(rule.Key,rule.Value==null ? (object)(rule.Key=="General.show_splash") : rule.Value[0]);
            }
            return result;
        }
        internal static void Merge(Map config,Map values) {
            foreach(var pair in values) {
                string[] parts=pair.Key.Split('.');
                if(!config.ContainsKey(parts[0])) {
                    if(pair.Value==null) continue;
                    config.Add(parts[0],new Map());
                }
                var section=config[parts[0]] as Map;
                if(section==null) throw new InvalidDataException(parts[0]);
                if(pair.Value==null) section.Remove(parts[1]); else section[parts[1]]=NormalizePlus(pair.Key,pair.Value);
            }
        }
        internal static void Write(string path,string text) {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try {
                File.WriteAllText(tmp,text,new UTF8Encoding(false));
                if(File.Exists(path)) File.Replace(tmp,path,path+"."+Guid.NewGuid().ToString("N")+".bak");
                else File.Move(tmp,path);
            } finally { if(File.Exists(tmp)) File.Delete(tmp); }
        }
    }

    // DIAG-RT-204: independent of runtime log rotation. Never serialize arbitrary JSON,
    // exception messages, player names, profile names or paths into diagnostics.
    internal sealed class FoundationLog
    {
        static readonly object Sync=new object();
        readonly string root, prefix;
        internal FoundationLog(string folder,string area,string action)
        {
            root=folder;
            prefix="["+area+"] id="+Guid.NewGuid().ToString("N").Substring(0,12)+" action="+action+" ";
        }

        internal void Record(string detail)
        {
            try {
                lock(Sync) {
                    string dir=LogFiles.Folder(root,GameInfo.GT7.TitleId);
                    Directory.CreateDirectory(dir);
                    string path=Path.Combine(dir,"foundation.log");
                    if(File.Exists(path) && new FileInfo(path).Length>=1048576)
                        path=LogFiles.Prepare(root,"foundation.log",GameInfo.GT7.TitleId);
                    File.AppendAllText(path,DateTimeOffset.Now.ToString("o")+" "+prefix+detail+Environment.NewLine,new UTF8Encoding(false));
                }
            } catch(Exception) { /* Diagnostic I/O must not prevent saving or launching. */ }
        }

        internal void Failure(Exception ex) { Record("result=failed error="+ex.GetType().Name); }

        static string Token(string input)
        {
            using(var hash=System.Security.Cryptography.SHA256.Create())
                return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(input)),0,8).Replace("-","");
        }

        internal void Profile(string path,string role)
        {
            try { Record(role+"="+Token(Path.GetFileNameWithoutExtension(path).ToUpperInvariant())); }
            catch(Exception ex) { Failure(ex); }
        }

        static string Safe(string key,object value)
        {
            if(value==null) return "default";
            if(!PortableProfile.Accepted(key,value)) return "other";
            return Equals(value,"")?"automatic":Convert.ToString(value);
        }

        static string Snapshot(Map config)
        {
            return Token(string.Join("|",PortableProfile.Rules.Keys.OrderBy(k=>k,StringComparer.Ordinal)
                .Select(k=>k+"="+Safe(k,PortableProfile.Get(config,k)))));
        }

        internal void Preview(Map config,Map values)
        {
            foreach(var pair in values) {
                if(!PortableProfile.Rules.ContainsKey(pair.Key)) continue;
                Record("stage=preview key="+pair.Key+" before="+Safe(pair.Key,PortableProfile.Get(config,pair.Key))+
                    " proposed="+Safe(pair.Key,pair.Value));
            }
        }

        internal bool Verify(string path,Map expected)
        {
            var stored=new JavaScriptSerializer().Deserialize<Map>(File.ReadAllText(path));
            bool ok=true;
            foreach(var pair in expected) {
                if(!PortableProfile.Rules.ContainsKey(pair.Key)) continue;
                object actual=PortableProfile.Get(stored,pair.Key);
                bool same=Equals(actual,pair.Value);
                ok &= same;
                Record("stage=readback key="+pair.Key+" saved="+Safe(pair.Key,actual)+" match="+same);
            }
            Record("result="+(ok?"saved_verified":"readback_failed")+" settings="+Snapshot(stored));
            return ok;
        }

        // DIAG-RT-250: retain only the selection mode, never a hardware identifier.
        string selection="unknown";
        internal static string AdapterObservation(string requested,string line)
        {
            if (!line.StartsWith("[Render_Vulkan]",StringComparison.Ordinal) ||
                !line.Contains("vk_instance.cpp:")) return null;
            const string marker=" Instance: DIAG-RT-250 adapter=";
            int offset=line.IndexOf(marker,StringComparison.Ordinal);
            if(offset<0) return null;
            string[] pair=line.Substring(offset+marker.Length).Trim().Split(' ');
            int index;
            if(pair.Length!=2 || !pair[1].StartsWith("index=",StringComparison.Ordinal) ||
               !int.TryParse(pair[1].Substring(6),System.Globalization.NumberStyles.None,
                    System.Globalization.CultureInfo.InvariantCulture,out index)) return "unknown";
            string mode=pair[0];
            if(mode!="uuid" && mode!="index" && mode!="auto" && mode!="fallback") return "unknown";
            if(mode!="fallback" && mode!=requested) return "unknown";
            return mode+"@"+index;
        }

        internal void Launch(System.Diagnostics.ProcessStartInfo start)
        {
            try {
                string path=GameInfo.GT7.ConfigPath(root);
                var config=File.Exists(path)?new JavaScriptSerializer().Deserialize<Map>(File.ReadAllText(path)):new Map();
                var text=new StringBuilder("stage=requested settings="+Snapshot(config));
                string uuid=PortableProfile.Get(config,"Vulkan.device_uuid") as string;
                int index=PortableProfile.Get(config,"Vulkan.gpu_id") as int? ?? -1;
                selection=!String.IsNullOrEmpty(uuid)?"uuid":index>=0?"index":"auto";
                text.Append(" gpu_request="+selection);
                foreach(string key in new[]{"native_resolution","upscale_quality","texture_lod_bias","dlss_texture_detail"})
                    text.Append(" "+key+"="+Safe("GPU."+key,PortableProfile.Get(config,"GPU."+key)));
                foreach(string key in new[]{"hdr_allowed","fsr_enabled","fsr3_enabled","dlss_enabled","framegen_enabled","dlssg_enabled","full_screen"}) {
                    object value=PortableProfile.Get(config,"GPU."+key);
                    text.Append(" "+key+"="+(value is bool?value.ToString():"default"));
                }
                foreach(string name in new[]{"SHADGT_FSR_TEMPORAL","SHADGT_DLSS_TEMPORAL","SHADGT_UPSCALE_QUALITY","RYGT_TEXTURE_LOD_BIAS","SHADGT_TEXTURE_LOD_BIAS"}) {
                    string v=start.EnvironmentVariables[name];
                    if(v=="0" || v=="1" || v=="-0.5" || v=="-1" || RenderResolution.DlssModes.Contains(v))
                        text.Append(" "+name+"="+v);
                }
                Record(text.ToString());
            } catch(Exception e) { Record("stage=requested error="+e.GetType().Name); }
        }

        internal string ObservedBias = "";
        internal void Finished(string dir,int code)
        {
            try {
                string api="unverified",viewport="unverified",hdr="unverified";
                string adapter=null;
                var buffers=new List<string>();
                var evidence=new SortedSet<string>(StringComparer.Ordinal);
                using(var fs=new FileStream(Path.Combine(dir,"stdout.log"),FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
                using(var reader=new StreamReader(fs)) {
                    string line;
                    for(int i=0;i<12000 && (line=reader.ReadLine())!=null;i++) {
                        if(line.Length>2048) continue;
                        string detected=AdapterObservation(selection,line);
                        if(detected!=null) adapter=adapter==null || adapter==detected ? detected : "unknown";
                        // Record only evidence reported in this launch. An initialization
                        // message is not proof of generated frames or a performance gain.
                        // FIX-RT-251: no marker means unknown, not zero.
                        if(line.StartsWith("[Render_Vulkan]",StringComparison.Ordinal) &&
                           line.Contains("vk_rasterizer_native_images.cpp:") &&
                           line.TrimEnd().EndsWith("FIX-RT-251: explicit texture LOD bias 0",StringComparison.Ordinal))
                            evidence.Add("texture_bias_0");
                        if(line.Contains("GFX-GT7-001: LOD bias -1 on every sampler")) evidence.Add("texture_bias_-1");
                        if(line.Contains("GFX-GT7-001: LOD bias -0.5 on every sampler")) evidence.Add("texture_bias_-0.5");
                        if(line.Contains("FSR 3.1: scaling ")) evidence.Add("fsr_scaling");
                        if(line.Contains("FSR-200: temporal FSR ")) evidence.Add("fsr_temporal_init");
                        if(line.Contains("FSR-200: temporal upscaling failed")) evidence.Add("fsr_error");
                        if(line.Contains("ryGT DLSS: scaling ")) evidence.Add("dlss_scaling");
                        if(line.Contains("ryGT DLSS: Streamline input ")) evidence.Add("dlss_streamline_input");
                        if(line.Contains("Frame generation: ")) {
                            if(line.Contains(" on, ")) evidence.Add("amd_fg_init");
                            if(line.Contains("frames shown per second")) evidence.Add("amd_fg_sample");
                            if(line.Contains("failed")) evidence.Add("amd_fg_error");
                        }
                        if(line.Contains("DLSS-G: presentation sample:") &&
                           System.Text.RegularExpressions.Regex.IsMatch(line,@", [1-9][0-9]* enabled queries,"))
                            evidence.Add("dlssg_enabled_sample");
                        if(line.Contains("DLSS-G: frame inputs rejected")) evidence.Add("dlssg_input_error");
                        if(line.Contains("Graphics APIs: render=Vulkan; presentation=Vulkan")) api="Vulkan/Vulkan";
                        if(line.Contains("Graphics APIs: render=Vulkan; presentation=DXGI")) api="Vulkan/DXGI";
                        if(line.Contains("HDR: capability query (swapchain HDR true")) hdr="true";
                        if(line.Contains("HDR: capability query (swapchain HDR false")) hdr="false";
                        if(line.Contains("Ultrawide viewport:")) {
                            var match=System.Text.RegularExpressions.Regex.Match(line,@"viewport: input ([0-9]{1,5}x[0-9]{1,5}), output ([0-9]{1,5}x[0-9]{1,5}), scene ([0-9]{1,5}x[0-9]{1,5})");
                            if(match.Success) viewport=match.Groups[1].Value+"/"+match.Groups[2].Value+"/"+match.Groups[3].Value;
                        }
                        if(line.Contains("sceVideoOutSetBufferAttribute:") && buffers.Count<8) {
                            var match=System.Text.RegularExpressions.Regex.Match(line,@"width = ([0-9]{1,5}), height = ([0-9]{1,5})");
                            string size=match.Groups[1].Value+"x"+match.Groups[2].Value;
                            if(match.Success && !buffers.Contains(size)) buffers.Add(size);
                        }
                    }
                }
                var biases=new[]{"0","-0.5","-1"}.Where(x=>evidence.Contains("texture_bias_"+x)).ToArray();
                ObservedBias=biases.Length==1 ? biases[0] : "";
                Record("stage=observed render/present="+api+" input/output/scene="+viewport+
                    " gpu_selected="+(adapter??"unknown")+" buffers="+(buffers.Count==0?"unverified":string.Join(",",buffers))+" swapchain_hdr_at_query="+hdr+
                    " evidence="+(evidence.Count==0?"unverified":string.Join(",",evidence)));
            } catch(Exception e) { Record("stage=observed error="+e.GetType().Name); }
            Record("stage=exit code="+code);
        }
    }

    partial class LoaderForm
    {
        // FEAT-RT-202. Keep automatic selection ambiguous when multiple devices exist.
        internal static VulkanDevice ProfileAdapter(List<VulkanDevice> devices,string uuid,int index)
        {
            if(!string.IsNullOrEmpty(uuid))
                {
                    var matches=devices.Where(x=>string.Equals(x.Uuid,uuid,StringComparison.OrdinalIgnoreCase)).Take(2).ToList();
                    return matches.Count==1 ? matches[0] : null;
                }
            if(index>=0) return devices.FirstOrDefault(x=>x.Index==index);
            return devices.Count==1 ? devices[0] : null;
        }

        // FEAT-RT-252: the device heap is a capacity, not free or dedicated memory.
        internal static string AdapterKind(VulkanDevice gpu,Func<string,string,string> L)
        {
            if(gpu==null) return L("Not verified","Não verificado");
            string vendor=gpu.VendorId==0x10de?"NVIDIA":gpu.VendorId==0x1002?"AMD":
                gpu.VendorId==0x8086?"Intel":L("Other","Outro");
            string kind=gpu.DeviceType==1?L("Integrated","Integrada"):
                gpu.DeviceType==2?L("Discrete","Dedicada"):gpu.DeviceType==3?L("Virtual","Virtual"):
                gpu.DeviceType==4?"CPU":L("Type unknown","Tipo desconhecido");
            return vendor+" · "+kind;
        }

        internal static string HeapSize(VulkanDevice gpu,Func<string,string,string> L)
        {
            return gpu==null || gpu.LocalBytes<=0 ? L("Not verified","Não verificado") :
                (gpu.LocalBytes/1073741824.0).ToString("F1")+" GiB";
        }

        internal static string HdrState(int flags,int mode,Func<string,string,string> L)
        {
            // DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO_2 has separate user and active states.
            if(mode==2) return (flags&16)!=0?L("Active","Ativo"):L("Not verified","Não verificado");
            if(mode!=0 && mode!=1) return L("Not verified","Não verificado");
            if((flags&16)==0) return L("Unavailable","Indisponível");
            if((flags&8)!=0) return L("Limited by policy","Limitado por política");
            if((flags&32)!=0) return L("Enabled, inactive","Habilitado, inativo");
            return L("Supported, off","Suportado, desligado");
        }

        internal static string MissingComponents(Func<string,bool> has,params string[] files)
        {
            return String.Join(", ",files.Where(file=>!has(file)));
        }

        internal static bool MeetsGraphicsMinimum(VulkanDevice gpu)
        {
            return gpu!=null && (gpu.ApiVersion>>29)==0 && gpu.ApiVersion>=((1u<<22)|(3u<<12))
                && gpu.Extensions!=null && gpu.Extensions.Contains("VK_KHR_swapchain");
        }

        static string ResolutionText(Size size) {return size.Width+" × "+size.Height;}

        sealed class GraphicsReview
        {
            public readonly List<string> Issues=new List<string>();
            public readonly List<string[]> Rows=new List<string[]>();
            public string Report, Block, Reason;
            public bool Dlss, Temporal;
            public VulkanDevice Adapter;
            public Size Output;
        }

        // FEAT-RT-205. Both quality profiles keep native input. Always set the
        // bias explicitly so returning to Native undoes Maximum without DLSS.
        internal static Map QualitySettings(int mode,bool temporal,bool dlss)
        {
            if(mode<0 || mode>2) throw new ArgumentOutOfRangeException("mode");
            var values=new Map {{"GPU.texture_lod_bias",mode==2?"-1":"0"}};
            if(mode==1) return values;
            values["GPU.native_resolution"]=RenderResolution.Auto;
            if(temporal || dlss) values["GPU.upscale_quality"]="native";
            if(mode==2 && dlss) values["GPU.dlss_texture_detail"]="full";
            return values;
        }

        static GraphicsReview InspectGraphics(string folder,Map config,Func<string,string,string> L)
        {
            var review=new GraphicsReview();
            Func<string,object> get=k=>PortableProfile.Get(config,"GPU."+k);
            var active=ShownUpscaling(folder,GameKind.GT7,get);
            var output=OutputSize(get);
            review.Output=output;
            List<VulkanDevice> devices=null;
            try {devices=VulkanDevices.Enumerate(true);} catch(Exception) {}
            if(devices!=null) review.Adapter=ProfileAdapter(devices,
                PortableProfile.Get(config,"Vulkan.device_uuid") as string,
                PortableProfile.Get(config,"Vulkan.gpu_id") as int? ?? -1);
            var gpu=review.Adapter;
            var pro=get("ps4_pro_mode") as string ?? "off";
            // Custom extras without checkerboard keep the base GT7 scene.
            if(RenderResolution.UseNativeGt7Ultrawide(false,get("screen_aspect") as string??"auto",output)) pro="off";
            if(pro=="custom" && !UsesCheckerboard(pro,Equals(get("ps4_pro_checkerboard"),true))) pro="off";
            string message=null;
            if(gpu==null) message=L("Choose an available Vulkan adapter in Display.","Escolha um adaptador Vulkan disponível em Tela.");
            else if(!MeetsGraphicsMinimum(gpu)) message=L("Vulkan 1.3 and swapchain support are required.","É necessário confirmar Vulkan 1.3 e suporte a swapchain.");
            else if(!File.Exists(Path.Combine(folder,"libs","libSceVideoOut.prx")))
                message=L("Renderer missing.","Módulo de vídeo ausente.");
            else if(pro!="off" && pro!="1080p")
                message=L("Keep this Pro mode and adjust resolution manually.","Mantenha este modo Pro e ajuste a resolução manualmente.");
            else if(Equals(get("dlss_enabled"),true) && (!Equals(active("dlss_enabled"),true) || gpu.VendorId!=0x10de))
                message=L("Review DLSS components and adapter before changing quality.","Confira os componentes DLSS e o adaptador antes de alterar a qualidade.");
            else if(Equals(get("fsr_enabled"),true) && Equals(get("fsr3_enabled"),true) && !File.Exists(Path.Combine(folder,"amd_fidelityfx_vk.dll")))
                message=L("FSR 3 library missing.","Biblioteca do FSR 3 ausente.");
            review.Dlss=Equals(active("dlss_enabled"),true);
            review.Temporal=review.Dlss || (Equals(get("fsr_enabled"),true) && Equals(get("fsr3_enabled"),true));
            if(message==null) {
                var cache=new Dictionary<string,bool>();
                Func<string,bool> has=k=>cache.ContainsKey(k)?cache[k]:(cache[k]=RendererReads(folder,k));
                var current=RenderResolution.Plan(false,null,RenderResolution.SavedMode(false,get,output),pro,output,active,has);
                var native=RenderResolution.Plan(false,null,RenderResolution.Auto,pro,output,active,has);
                if(native.Refusal!=null || native.NativeMissing || native.Scene!=output || native.Kind=="stretched")
                    message=L("Native output would require scaling. Review Display.","A saída nativa exigiria escala. Confira Tela.");
                else if(current.Scene.HasValue && (current.Scene.Value.Width>output.Width || current.Scene.Value.Height>output.Height))
                    message=L("The existing scene exceeds the output. Keep the higher resolution.","A cena atual excede a saída. Mantenha a resolução maior.");
            }
            review.Block=message;
            review.Reason=message ?? (gpu.Name+"   ·   "+ResolutionText(output)+"   ·   "+
                (review.Dlss?L("Native DLSS input","Entrada DLSS nativa"):review.Temporal?L("Native FSR input","Entrada FSR nativa"):
                L("No temporal scaling change","Sem alteração de escala temporal")));
            review.Report=HardwareReport(folder,L,devices,review,config);
            return review;
        }

        // FEAT-RT-203. Translate presentation only. JSON keys are stable.
        static string PreferenceLabel(string key, Func<string,string,string> L)
        {
            switch(key){
                case "GPU.t7_profile":return L("Graphics profile","Perfil gráfico");
                case "GPU.t7_detail":return L("SDR race detail","Detalhe em corridas SDR");
                case "GPU.t7_af":return L("Anisotropic filtering","Filtragem anisotrópica");
                case "GPU.t7_tone":return L("SDR color","Cor SDR");
                case "GPU.t7_highlights":return L("SDR highlights","Altas luzes SDR");
                case "GPU.t7_sharp":return L("Sharpening","Nitidez");
                case "GPU.t7_wide":return "FSR 3.1";
                case "GPU.t7_parallel":return L("Parallel recording","Gravação paralela");
                case "GPU.native_resolution":return L("Render resolution","Resolução de renderização");
                case "GPU.texture_lod_bias":return L("Texture bias","Ajuste de textura");
                case "GPU.dlss_texture_detail":return L("DLSS texture detail","Detalhe das texturas DLSS");
                case "GPU.upscale_quality":return L("Reconstruction quality","Qualidade da reconstrução");
                case "General.weight_unit":return L("Weight","Peso");
                case "General.power_unit":return L("Power","Potência");
                case "General.torque_unit":return "Torque";
                case "General.show_splash":return L("Splash screen","Tela de abertura");
                case "General.show_fps_counter":return "Overlay T7";
                default:
                    foreach(var item in PictureSettings.For(GameKind.GT7))
                        if(key=="GPU."+item.Key || key=="GPU."+item.Flag) return LauncherText.Translate(L("en","pt-BR"),item.Label);
                    return key;
            }
        }

        static string PreferenceValue(object value, Func<string,string,string> L)
        {
            if(value==null)return L("Default","Padrão");
            if(value is bool)return (bool)value?L("On","Ligado"):L("Off","Desligado");
            switch(value as string) {
                case "":return L("Game language","Idioma do jogo");
                case "kgfm":return "kgf·m";
                case "lbft":return "lb·ft";
                case "nm":return "N·m";
                case "kw":return "kW";
                case "ps":return "cv / PS";
                case "auto":return L("Automatic","Automático");
                case "game":return L("Game default","Padrão do jogo");
                case "native":return L("Native","Nativa");
                case "quality":return L("Quality","Qualidade");
                case "balanced":return L("Balanced","Equilibrado");
                case "performance":return L("Performance","Desempenho");
                case "ultra_performance":return L("Ultra performance","Desempenho máximo");
                case "full":return L("Full","Completo");
                case "reduced":return L("Reduced","Reduzido");
                case "off":return L("Off","Desligado");
                default:return Convert.ToString(value);
            }
        }

        HomeButton overviewButton;
        string LocalText(string en,string pt) {return state.Language==LauncherText.Portuguese ? pt : (en=="en" && pt=="pt-BR" ? state.Language : LauncherText.Translate(state.Language,en));}
        // FEAT-RT-197. Open from the existing settings navigation without changing Home.
        // FEAT-RT-206. Match saved settings, never infer a renderer result from a preset.
        Label qualityStatus, qualityDelta;
        Map previousQuality;
        string qualityChanges = "";
        string lastBias;
        // FIX-RT-251: Balanced preserves resolution and can be identical to Native.
        // Keep intent separate from the renderer config and portable profiles.
        static string BalancedKey(Map config)
        {
            string[] keys={"texture_lod_bias","native_resolution","upscale_quality","dlss_texture_detail",
                           "dlss_enabled","fsr_enabled","fsr3_enabled"};
            var values=keys.Select(k=>PortableProfile.Get(config,"GPU."+k)).ToArray();
            if(!Equals(values[0],"0")) return null;
            using(var sha=System.Security.Cryptography.SHA256.Create())
                return "balanced-v1-"+Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(
                    new JavaScriptSerializer().Serialize(values))));
        }

        internal static bool IsBalanced(string path,Map config)
        {
            try {
                string key=BalancedKey(config);
                var file=new FileInfo(path+".balanced");
                return key!=null && file.Exists && file.Length==key.Length &&
                       File.ReadAllText(file.FullName)==key;
            } catch(IOException) { return false; }
              catch(UnauthorizedAccessException) { return false; }
        }

        internal static void RememberQuality(string path,Map config,int mode)
        {
            string file=path+".balanced";
            if(mode!=1) {
                if(File.Exists(file)) File.Delete(file);
                return;
            }
            string key=BalancedKey(config);
            if(key==null) throw new IOException("Balanced settings changed.");
            if(IsBalanced(path,config)) return;
            string tmp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
            try {
                File.WriteAllText(tmp,key,new UTF8Encoding(false));
                if(File.Exists(file)) File.Replace(tmp,file,null);
                else File.Move(tmp,file);
            } finally { if(File.Exists(tmp)) File.Delete(tmp); }
        }

        internal static int MatchingQuality(Map config, bool temporal, bool dlss)
        {
            foreach (int mode in new[] { 2, 0 }) {
                bool match = true;
                foreach (var pair in QualitySettings(mode, temporal, dlss)) {
                    object saved = PortableProfile.Get(config, pair.Key);
                    if (saved == null && pair.Key == "GPU.texture_lod_bias") saved = "0";
                    if (!Equals(saved, pair.Value)) { match = false; break; }
                }
                if (match) return mode;
            }
            return -1;
        }

        void QualityPanel(TableLayoutPanel page)
        {
            qualityStatus = Hint("");
            qualityStatus.Name = "QualityStatus";
            qualityDelta = Hint("");
            qualityDelta.Name = "QualityDelta";
            page.Controls.Add(qualityStatus);
            page.Controls.Add(qualityDelta);
            RefreshQuality(LoadConfig());
        }

        void RefreshQuality(Map config)
        {
            if (qualityStatus == null || qualityStatus.IsDisposed || target != GameKind.GT7) return;
            Func<string,string,string> L = LocalText;
            Func<string,object> get = k => PortableProfile.Get(config,"GPU."+k);
            var changes = new List<string>();
            var snapshot = new Map();
            foreach (string key in QualitySettings(2,true,true).Keys) {
                object value = PortableProfile.Get(config,key);
                if (value == null && key == "GPU.texture_lod_bias") value = "0";
                snapshot[key] = value;
                if (previousQuality != null && !Equals(previousQuality[key],value))
                    changes.Add(PreferenceLabel(key,L)+"  "+PreferenceValue(previousQuality[key],L)+" → "+PreferenceValue(value,L));
            }

            previousQuality = snapshot;
            if (changes.Count > 0) qualityChanges = String.Join(Environment.NewLine,changes);
            int selected=PlusMode(get,"t7plus_profile",5);
            qualityStatus.Text = "Graphics+ · "+new[]{"Original",L("Performance","Desempenho"),L("Balanced","Equilibrado"),L("Fidelity","Fidelidade"),"Ultra",L("Custom","Personalizado")}[selected]+
                "    /    LOD "+(PlusTextureBias(get)??Convert.ToString(snapshot["GPU.texture_lod_bias"]))+
                (lastBias == null ? "" : Environment.NewLine+L("Last session · ","Última sessão · ")+
                    (lastBias == "" ? L("LOD unverified","LOD não verificado") : L("Renderer confirmed LOD ","Renderer confirmou LOD ")+lastBias));
            qualityDelta.Text = qualityChanges == "" ? L("Changes apply at next launch.","Alterações entram em vigor na próxima inicialização.") :
                L("Last changes","Últimas alterações")+Environment.NewLine+qualityChanges;
            qualityStatus.ForeColor = Dark.Heading;
            qualityDelta.ForeColor = Dark.Heading; // FEAT-RT-256
        }

        void FoundationRow(TableLayoutPanel page) {
            page.Controls.Add(OpenRow(LocalText("Overview · Smart Graphics · Game Profiles","Visão geral · Gráficos inteligentes · Perfis de jogo"),
                FoundationDialog,LocalText("Explore","Explorar")));
        }

        // FEAT-RT-254: intercept command keys before the grid or default button.
        sealed class ReviewWindow : Form {
            public Func<Keys,bool> Shortcut;
            protected override bool ProcessCmdKey(ref Message msg,Keys keyData) {
                return (Shortcut!=null && Shortcut(keyData)) || base.ProcessCmdKey(ref msg,keyData);
            }
        }

        sealed class ReviewButton : Button {
            public ReviewButton(){Dark.MaskCorners(this,14f);}
            protected override void OnPaint(PaintEventArgs e) {
                // FEAT-RT-255: use the same rounded finish as the settings pages.
                Dark.PaintUnder(this,e.Graphics);
                e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                bool hover=Enabled && ClientRectangle.Contains(PointToClient(Cursor.Position));
                using(var shape=Dark.RoundedRect(new RectangleF(.5f,.5f,Width-1,Height-1),14)){
                    if(Enabled)Dark.Glass(e.Graphics,shape,BackColor==Dark.Accent?Dark.Accent:Dark.Card,hover?55:24);
                    using(var pen=new Pen(Focused?Dark.Heading:Enabled?FlatAppearance.BorderColor:Dark.Line))
                        e.Graphics.DrawPath(pen,shape);
                }
                TextRenderer.DrawText(e.Graphics,Text,Font,ClientRectangle,Enabled?Dark.Heading:Color.FromArgb(157,157,160),
                    TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);
            }
        }

        void FoundationDialog() {
            Cue("Select"); // FEAT-RT-257
            Func<string,string,string> L=LocalText;
            string folder=Path.Combine(root,"launcher","profiles","GT7");
            bool changed=false, alreadyMatched=false;
            GraphicsReview review=null;
            string reviewedSettings=null;
            using(var dialog=new ReviewWindow {Text="Turismo7  /  "+L("Overview","Visão geral"),StartPosition=FormStartPosition.CenterParent,
                AutoScaleMode=AutoScaleMode.Dpi,Size=new Size(820,590),MinimumSize=new Size(600,460),
                BackColor=Dark.Panel,ForeColor=Dark.Heading,Font=Font,ShowInTaskbar=false}) {
                var layout=new TableLayoutPanel {Dock=DockStyle.Fill,ColumnCount=1,RowCount=5,Padding=new Padding(16)};
                layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));
                for(int i=0;i<4;i++) layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
                dialog.Controls.Add(layout);
                var report=new TextBox {Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill,
                    BackColor=Dark.Field,ForeColor=Dark.Heading,BorderStyle=BorderStyle.None,Text=L("Reading hardware…","Consultando hardware…")};
                // FEAT-RT-207. Populate both views from one background check.
                var views=new Panel {Dock=DockStyle.Fill};
                var grid=CompatibilityGrid(L);
                var compatibility=CompatibilityView(grid,L);
                compatibility.Visible=false;
                views.Controls.Add(report);
                views.Controls.Add(compatibility);
                layout.Controls.Add(views,0,0);
                Func<int,FlowLayoutPanel> row=i=>{
                    var p=new FlowLayoutPanel {Dock=DockStyle.Fill,AutoSize=true,WrapContents=true,Margin=new Padding(0,6,0,0)};
                    layout.Controls.Add(p,0,i);return p;
                };
                var smart=row(1); var fields=row(2); var actions=row(3);
                // FEAT-RT-254: keep navigation available while inspecting hardware.
                var navigation=row(4);
                navigation.FlowDirection=FlowDirection.RightToLeft;
                var requiresProfile=new List<Button>();
                FoundationLog audit=null;
                Action<Control,string,string,Action> button=(parent,action,title,run)=>{
                    var b=new ReviewButton {Text=title,AutoSize=true,FlatStyle=FlatStyle.Flat,Padding=new Padding(5,2,5,2),ForeColor=Dark.Heading};
                    b.FlatAppearance.BorderColor=Dark.Line;
                    b.FlatAppearance.MouseOverBackColor=Dark.Field;
                    if(title==L("Apply","Aplicar")) {b.BackColor=Dark.Accent;b.FlatAppearance.MouseOverBackColor=Dark.AccentHover;}
                    b.Click+=delegate {
                        if(action=="close"){run();return;}
                        audit=new FoundationLog(root,parent==smart?"smart_graphics":"game_profiles",action);
                        audit.Record("stage=selected");
                        try {run();}
                        catch(Exception ex){audit.Failure(ex);MessageBox.Show(dialog,L("Operation failed. ","Falha na operação. ")+ex.Message);}
                    };
                    if(new[]{"duplicate","rename","apply","export","remove"}.Contains(action)){
                        requiresProfile.Add(b);
                        b.Enabled=false;
                    }
                    parent.Controls.Add(b);
                };
                var jump=new DarkComboBox {FlatStyle=FlatStyle.Flat,BackColor=Dark.Field,ForeColor=Dark.Heading,Width=172,DropDownStyle=ComboBoxStyle.DropDownList,AccessibleName=L("Go to","Ir para")};
                string[] targets={"Display","Units","Graphics","Shaders","Controls","Online","About","Advanced"};
                jump.Items.AddRange(new object[]{L("Go to…","Ir para…"),L("Display","Tela"),L("Units","Unidades"),L("Graphics","Gráficos"),
                    L("Shaders","Shaders"),L("Input","Controles"),"Online",L("Updates & About","Atualizações e sobre"),L("Advanced","Avançado")});
                jump.SelectedIndex=0;
                jump.SelectionChangeCommitted+=delegate {
                    if(jump.SelectedIndex>0){dialog.Tag=targets[jump.SelectedIndex-1];dialog.Close();}
                };

                var profiles=new DarkComboBox {FlatStyle=FlatStyle.Flat,BackColor=Dark.Field,ForeColor=Dark.Heading,Width=208,DropDownStyle=ComboBoxStyle.DropDownList,AccessibleName=L("Profiles","Perfis")};
                var name=new TextBox {BackColor=Dark.Field,ForeColor=Dark.Heading,BorderStyle=BorderStyle.FixedSingle,Width=190,MaxLength=48,AccessibleName=L("New name","Novo nome")};
                fields.Controls.Add(new Label {AutoSize=true,Text=L("Profiles","Perfis"),Padding=new Padding(0,6,0,0)});
                fields.Controls.Add(profiles);
                fields.Controls.Add(new Label {AutoSize=true,Text=L("New name","Novo nome"),Padding=new Padding(0,6,0,0)});
                fields.Controls.Add(name);
                Action<string> refresh=selected=>{
                    profiles.Items.Clear();
                    if(Directory.Exists(folder)) foreach(string file in Directory.GetFiles(folder,"*.json").OrderBy(x=>x))
                        profiles.Items.Add(Path.GetFileNameWithoutExtension(file));
                    profiles.SelectedItem=selected;
                    if(profiles.SelectedIndex<0 && profiles.Items.Count>0) profiles.SelectedIndex=0;
                    foreach(var item in requiresProfile)item.Enabled=profiles.SelectedIndex>=0;
                    name.Clear();
                };
                Func<string> current=()=>{
                    if(profiles.SelectedIndex<0) throw new InvalidOperationException(L("Select a profile.","Selecione um perfil."));
                    string selected=Path.Combine(folder,profiles.Text+".json");
                    audit.Profile(selected,"profile");
                    return selected;
                };
                Func<string> destination=()=>{
                    string n=name.Text.Trim();
                    if(n.Length==0 || !n.All(x=>char.IsLetterOrDigit(x)||x==' '||x=='-'||x=='_'))
                        throw new InvalidDataException(L("Enter a new name using letters, numbers, spaces, - or _.","Digite um nome com letras, números, espaços, - ou _."));
                    string path=Path.Combine(folder,n+".json");
                    if(File.Exists(path)) throw new IOException(L("Name already used.","Nome já utilizado."));
                    return path;
                };
                Action<Map> save=values=>{
                    string path=destination();
                    PortableProfile.Write(path,PortableProfile.Pack(values));
                    audit.Profile(path,"created");
                    audit.Record("result=written");
                    refresh(Path.GetFileNameWithoutExtension(path));
                };
                Action<Map,string> apply=(values,why)=>{
                    alreadyMatched=false; // FIX-RT-251: a previous preview cannot confirm a cancelled one.
                    var config=LoadConfig();
                    if(!values.ContainsKey("GPU.t7_profile") && values.ContainsKey("GPU.texture_lod_bias")) {
                        var temp=new JavaScriptSerializer().Deserialize<Map>(PortableProfile.Json(config));
                        SyncPreviewEdit(temp,"texture_lod_bias",values["GPU.texture_lod_bias"]);
                        foreach(string k in new[]{"GPU.t7_profile","GPU.t7_af"}) {
                            object v=PortableProfile.Get(temp,k);
                            if(v!=null) values[k]=v;
                        }
                    }
                    string before=PortableProfile.Json(config);
                    audit.Preview(config,values);
                    var delta=new StringBuilder(why+Environment.NewLine+L("Current → Proposed","Atual → Proposto")+Environment.NewLine);
                    object incoming;
                    if(values.TryGetValue("GPU.native_resolution",out incoming) && incoming is string &&
                       (string)incoming!="game" && (string)incoming!="auto") {
                        var output=OutputSize(k=>PortableProfile.Get(config,"GPU."+k));
                        var resolution=RenderResolution.NativeSize((string)incoming,output);
                        if(!resolution.HasValue) throw new InvalidDataException(L("Unsupported size.","Tamanho incompatível."));
                        if(resolution.Value!=output) delta.AppendLine(L("Different from the current output ","Diferente da saída atual ")+ResolutionText(output));
                    }
                    int count=0;
                    foreach(var pair in values) {
                        object previous=PortableProfile.Get(config,pair.Key);
                        if(Equals(previous,pair.Value)) continue;
                        delta.AppendLine(PreferenceLabel(pair.Key,L)+"   "+PreferenceValue(previous,L)+" → "+PreferenceValue(pair.Value,L)); count++;
                    }
                    if(count==0){alreadyMatched=true; audit.Record("result=no_change");MessageBox.Show(dialog,why+Environment.NewLine+L("No changes.","Sem alterações."));return;}
                    if(MessageBox.Show(dialog,delta+L("Apply and back up settings?","Aplicar e criar backup das configurações?"),
                        "Turismo7",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes){audit.Record("result=cancelled");return;}
                    audit.Record("stage=confirmed");
                    if(PortableProfile.Json(LoadConfig())!=before)throw new IOException(L("Settings changed.","Configurações alteradas."));
                    PortableProfile.Merge(config,values);
                    bool existing=File.Exists(ConfigPath);
                    PortableProfile.Write(ConfigPath,PortableProfile.Json(config));
                    changed=true;
                    audit.Record("stage=written backup="+existing);
                    if(!audit.Verify(ConfigPath,values))
                        throw new IOException(L("Settings readback mismatch.","Os ajustes gravados não correspondem à prévia."));
                    // FIX-RT-251: applying a profile supersedes an incompatible label.
                    if(!IsBalanced(ConfigPath,config)) RememberQuality(ConfigPath,config,-1);
                    dialog.Close();
                };
                Action<int> recommend=mode=>{
                    if(review==null){audit.Record("result=blocked reason=pending_or_failed");MessageBox.Show(dialog,L("Wait for the hardware check.","Aguarde a verificação do hardware."));return;}
                    if(review.Block!=null){audit.Record("result=blocked reason="+review.Block);MessageBox.Show(dialog,review.Block);return;}
                    if(PortableProfile.Json(LoadConfig())!=reviewedSettings)
                        throw new IOException(L("Reopen Overview to refresh settings.","Reabra Visão geral para atualizar os ajustes."));
                    audit.Record("stage=review output="+RenderResolution.ModeKey(review.Output)+" temporal="+review.Temporal+" dlss="+review.Dlss);
                    var proposed=QualitySettings(mode,review.Temporal,review.Dlss);
                    string note=mode==1 ?
                        L("Keep resolution and use neutral texture filtering to limit shimmer.","Manter resolução e usar filtragem neutra para limitar cintilação.") :
                        mode==0 ? L("Native resolution and neutral texture bias (0).","Resolução nativa e ajuste neutro de textura (0).") :
                        L("Native resolution and finer texture detail (-1). May increase GPU load and distant shimmer.",
                          "Resolução nativa e texturas mais nítidas (-1). Pode aumentar a carga da GPU e a cintilação à distância.");
                    apply(proposed,review.Reason+Environment.NewLine+note+Environment.NewLine);
                    if (changed || alreadyMatched) {
                        var saved=LoadConfig();
                        if(!proposed.All(p=>Equals(PortableProfile.Get(saved,p.Key),p.Value)))
                            throw new IOException(L("Settings changed.","Configurações alteradas."));
                        RememberQuality(ConfigPath,saved,mode);
                        RefreshQuality(saved);
                        dialog.Tag = "Graphics";
                        if (alreadyMatched) dialog.Close();
                    }
                };
                // FEAT-RT-349: keep the only preset selector on Graphics.
                if(ReadIntSetting("GPU","t7plus_profile",0)==0) {
                button(smart,"native_quality",L("Native Quality","Qualidade nativa"),()=>recommend(0));
                button(smart,"balanced",L("Balanced","Equilibrado"),()=>recommend(1));
                button(smart,"maximum_quality",L("Maximum Quality","Qualidade máxima"),()=>recommend(2));
                }
                button(smart,"custom","Graphics+",()=>{audit.Record("result=open_graphics");dialog.Tag="Graphics";dialog.Close();});
                var toggle=new ReviewButton {Text=L("Compatibility","Compatibilidade"),Enabled=false,AutoSize=true,
                    FlatStyle=FlatStyle.Flat,Padding=new Padding(5,2,5,2),ForeColor=Dark.Heading};
                toggle.FlatAppearance.BorderColor=Dark.Accent;

                toggle.Click+=delegate {
                    bool show=report.Visible;
                    Cue(show?"Move":"Back");
                    layout.SuspendLayout();
                    smart.Visible=fields.Visible=actions.Visible=!show;
                    report.Visible=!show;
                    compatibility.Visible=show;
                    dialog.Text="Turismo7  /  "+(show?L("Compatibility","Compatibilidade"):L("Overview","Visão geral"));
                    toggle.Text=show?L("Overview","Visão geral"):L("Compatibility","Compatibilidade");
                    layout.ResumeLayout(true);
                    if(show) {
                        compatibility.Controls.Find("search",true)[0].Focus();
                        new FoundationLog(root,"smart_graphics","compatibility").Record("stage=opened rows="+grid.Rows.Count);
                    } else report.Focus();
                };
                button(actions,"create",L("Create","Criar"),()=>save(PortableProfile.Capture(LoadConfig())));
                button(actions,"duplicate",L("Duplicate","Duplicar"),()=>save(PortableProfile.Read(current())));
                button(actions,"rename",L("Rename","Renomear"),()=>{
                    string path=destination();File.Move(current(),path);audit.Profile(path,"renamed");audit.Record("result=renamed");refresh(Path.GetFileNameWithoutExtension(path));
                });
                button(actions,"apply",L("Apply","Aplicar"),()=>apply(PortableProfile.Read(current()),profiles.Text));
                button(actions,"import",L("Import","Importar"),()=>{
                    using(var pick=new OpenFileDialog {Filter="Turismo7|*.json",RestoreDirectory=true})
                        if(pick.ShowDialog(dialog)==DialogResult.OK) save(PortableProfile.Read(pick.FileName)); else audit.Record("result=cancelled");
                });
                button(actions,"export",L("Export","Exportar"),()=>{
                    string text=PortableProfile.Pack(PortableProfile.Read(current()));
                    using(var pick=new SaveFileDialog {Filter="Turismo7|*.json",DefaultExt="json",RestoreDirectory=true})
                        if(pick.ShowDialog(dialog)==DialogResult.OK) {
                            if(File.Exists(pick.FileName)) throw new IOException(L("Choose a new file.","Escolha um arquivo novo."));
                            PortableProfile.Write(pick.FileName,text);
                            audit.Record("result=exported");
                        } else audit.Record("result=cancelled");
                });
                button(actions,"remove",L("Remove","Remover"),()=>{
                    string path=current();
                    if(MessageBox.Show(dialog,profiles.Text+"?",L("Remove","Remover"),MessageBoxButtons.YesNo)==DialogResult.Yes) {
                        File.Move(path,path+"."+Guid.NewGuid().ToString("N")+".bak");audit.Record("result=removed backup=true");refresh(null);
                    } else audit.Record("result=cancelled");
                });
                button(actions,"defaults",L("Defaults","Padrões"),()=>apply(PortableProfile.Rules.Keys.ToDictionary(k=>k,k=>(object)null),
                    L("Reset portable settings only.","Restaura apenas preferências portáteis.")));
                button(navigation,"close",L("Close","Fechar"),()=>dialog.Close());
                dialog.CancelButton=(Button)navigation.Controls[0];
                navigation.Controls.Add(toggle);
                navigation.Controls.Add(jump);
                Action updateProfileActions=()=>{
                    foreach(var item in requiresProfile)item.Enabled=profiles.SelectedIndex>=0;
                };
                profiles.SelectedIndexChanged+=delegate {updateProfileActions();};
                updateProfileActions();
                try {refresh(null);} catch(IOException e){MessageBox.Show(this,e.Message);return;}
                catch(UnauthorizedAccessException e){MessageBox.Show(this,e.Message);return;}
                string gameRoot=root;
                var overviewLog=new FoundationLog(root,"smart_graphics","overview");
                overviewLog.Record("stage=opened");
                dialog.Shown+=delegate {
                    var work=new System.ComponentModel.BackgroundWorker();
                    work.DoWork+=(sender,e)=>{
                        var path=GameInfo.GT7.ConfigPath(gameRoot);
                        var config=File.Exists(path)?new JavaScriptSerializer().Deserialize<Map>(File.ReadAllText(path)):new Map();
                        reviewedSettings=PortableProfile.Json(config);
                        e.Result=InspectGraphics(gameRoot,config,L);
                    };
                    work.RunWorkerCompleted+=(sender,e)=>{
                        work.Dispose();
                        if(report.IsDisposed || dialog.IsDisposed)return;
                        if(e.Error!=null){overviewLog.Failure(e.Error);report.Text=e.Error.Message;return;}
                        review=(GraphicsReview)e.Result;
                        overviewLog.Record("stage=review output="+RenderResolution.ModeKey(review.Output)+" eligible="+(review.Block==null));
                        report.Text=review.Report;
                        foreach(var rowData in review.Rows) grid.Rows.Add(rowData);
                        toggle.Enabled=true;
                    };
                    work.RunWorkerAsync();
                };
                var search=(TextBox)compatibility.Controls.Find("search",true)[0];
                dialog.Shortcut=key=>{
                    if(!compatibility.Visible)return false;
                    if(key==(Keys.Control|Keys.F)){
                        search.Focus(); search.SelectAll(); return true;
                    }
                    if(key!=Keys.Enter || !search.Focused)return false;
                    int first=grid.Rows.GetFirstRow(DataGridViewElementStates.Visible);
                    if(first>=0){
                        grid.CurrentCell=grid.Rows[first].Cells[0];
                        grid.Focus();
                    }
                    return true;
                };
                dialog.ShowDialog(this);
                if(changed) { BuildPages(); if(dialog.Tag==null) dialog.Tag="Graphics"; }
                if(dialog.Tag!=null) ShowSettings((string)dialog.Tag,false);
            }
        }

        // DIAG-RT-198. Windows SDK 26100, active DISPLAYCONFIG_PATH_INFO only.
        [DllImport("user32.dll")] static extern int GetDisplayConfigBufferSizes(uint flags,out uint paths,out uint modes);
        [DllImport("user32.dll")] static extern int QueryDisplayConfig(uint flags,ref uint paths,IntPtr pathData,ref uint modes,IntPtr modeData,IntPtr topology);
        [DllImport("user32.dll")] static extern int DisplayConfigGetDeviceInfo(IntPtr request);

        static Dictionary<string,string> DisplayHdr(Func<string,string,string> L) {
            var result=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            uint n,m;
            if(GetDisplayConfigBufferSizes(2,out n,out m)!=0 || n==0 || n>256 || m>1024)return result;
            IntPtr paths=IntPtr.Zero,modes=IntPtr.Zero,info=IntPtr.Zero;
            try {
                paths=Marshal.AllocHGlobal((int)n*72);
                modes=Marshal.AllocHGlobal((int)m*64);
                info=Marshal.AllocHGlobal(84);
                if(QueryDisplayConfig(2,ref n,paths,ref m,modes,IntPtr.Zero)!=0)return result;
                for(int i=0;i<n;i++){
                    IntPtr path=IntPtr.Add(paths,i*72);
                    // Source GDI name. The target starts after the 20-byte source.
                    Marshal.WriteInt32(info,0,1);
                    Marshal.WriteInt32(info,4,84);
                    for(int j=0;j<12;j+=4) Marshal.WriteInt32(info,8+j,Marshal.ReadInt32(path,j));
                    if(DisplayConfigGetDeviceInfo(info)!=0) continue;
                    string name=Marshal.PtrToStringUni(IntPtr.Add(info,20),32).TrimEnd((char)0);
                    for(int j=0;j<12;j+=4) Marshal.WriteInt32(info,8+j,Marshal.ReadInt32(path,20+j));
                    // Advanced color v2 distinguishes WCG and HDR. Older systems return unknown.
                    Marshal.WriteInt32(info,0,15);
                    Marshal.WriteInt32(info,4,36);
                    if(DisplayConfigGetDeviceInfo(info)!=0)continue;
                    string hdr=HdrState(Marshal.ReadInt32(info,20),Marshal.ReadInt32(info,32),L);
                    result[name]=result.ContainsKey(name)?result[name]+" / "+hdr:hdr;
                }
            } finally {
                Marshal.FreeHGlobal(paths);Marshal.FreeHGlobal(modes);Marshal.FreeHGlobal(info);
            }
            return result;
        }

        // FEAT-RT-207. Inventory, planned output and previous run are distinct evidence.
        internal static string LastGraphicsSample(string folder)
        {
            string path=Path.Combine(LogFiles.Folder(folder,GameInfo.GT7.TitleId),"foundation.log");
            string id=null, sample=null;
            try {
                using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
                using(var reader=new StreamReader(file)) {
                    if(file.Length>2097152) return null;
                    string line;
                    while((line=reader.ReadLine())!=null) {
                        if(line.Length>2048 || !line.Contains("[game] id=")) continue;
                        var fields=line.Split(' ');
                        if(fields.Length<5 || fields[1]!="[game]" || fields[3]!="action=launch") continue;
                        if(fields[4]=="stage=requested") { id=fields[2]; sample=null; }
                        if(fields[2]==id && fields[4]=="stage=observed") sample=line;
                    }
                }
            } catch(IOException) { return null; } catch(UnauthorizedAccessException) { return null; }
            return sample;
        }

        internal static string ComponentStatus(VulkanDevice gpu,bool nvidia,bool installed,Func<string,string,string> L)
        {
            if(nvidia && gpu!=null && gpu.VendorId!=0 && gpu.VendorId!=0x10de)
                return L("Incompatible","Incompatível");
            if(!installed) return L("Missing dependency","Dependência ausente");
            if(gpu!=null && gpu.Extensions!=null && !MeetsGraphicsMinimum(gpu))
                return L("Incompatible","Incompatível");
            return L("Not verified","Não verificado");
        }

        static void Matrix(string folder,GraphicsReview review,Map config,Dictionary<string,string> displays,
                           Func<string,string,string> L)
        {
            var gpu=review.Adapter;
            string unknown=L("Not verified","Não verificado"), ok=L("Supported","Suportado"),
                absent=L("Unavailable","Indisponível"), missing=L("Missing dependency","Dependência ausente");
            Action<string,string,string> add=(name,state,why)=>review.Rows.Add(new[]{name,state,why});
            Func<string,bool> on=k=>Equals(PortableProfile.Get(config,"GPU."+k),true);
            string adapter=gpu==null?L("Check adapter selection in Display","Confira o adaptador em Tela"):gpu.Name;
            bool renderer=File.Exists(Path.Combine(folder,"libs","libSceVideoOut.prx"));
            add("GPU · Vulkan",AdapterKind(gpu,L),adapter);
            add(L("Local GPU memory","Memória local da GPU"),HeapSize(gpu,L),
                gpu==null?unknown:gpu.DeviceType==1?
                L("May include shared RAM. Dedicated VRAM not verified.","Pode incluir RAM compartilhada. VRAM dedicada não verificada."):
                L("Local Vulkan heaps. Free VRAM not measured.","Capacidade local Vulkan. VRAM livre não medida."));
            add("Renderer",renderer?L("Installed","Instalado"):missing,"libs/libSceVideoOut.prx");
            add("Vulkan 1.3 + swapchain",gpu==null || gpu.Extensions==null?unknown:
                MeetsGraphicsMinimum(gpu)?ok:L("Incompatible","Incompatível"),adapter);
            foreach(string ext in new[]{"VK_KHR_swapchain","VK_EXT_hdr_metadata","VK_KHR_present_wait"})
                add(ext,gpu==null || gpu.Extensions==null?unknown:gpu.Extensions.Contains(ext)?ok:absent,adapter);
            var size=review.Output;
            int a=size.Width,b=size.Height;
            while(b>0) {int remainder=a%b;a=b;b=remainder;}
            add(L("Configured output","Saída configurada"),ResolutionText(size),
                a>0?(size.Width/a)+":"+(size.Height/a)+(RenderResolution.SupportsWideScene(size)?" · Ultrawide":""):unknown);
            add(L("Native scene","Cena nativa"),review.Block==null?L("Plan available","Plano disponível"):unknown,review.Reason);
            foreach(var display in displays)
                add("HDR · Windows",display.Value,display.Key);
            if(displays.Count==0) add("HDR · Windows",unknown,"DisplayConfig");
            add("HDR · GT7",on("hdr_allowed")?L("Allowed","Permitido"):L("Off","Desligado"),
                L("Saved setting only. HDR metadata alone cannot confirm HDR.","Ajuste salvo. Metadados sozinhos não confirmam HDR."));
            string sdk=Path.Combine(folder,"dlss");
            Func<string,bool> has=name=>File.Exists(Path.Combine(sdk,name));
            bool amd=File.Exists(Path.Combine(folder,"amd_fidelityfx_vk.dll"));
            // FEAT-RT-252: report each missing file for the selected component path.
            string dlss=File.Exists(DistributionTools.DlssPlugin(sdk))?
                MissingComponents(has,"nvngx_dlss.dll"):
                MissingComponents(has,"nvngx_dlss.dll","sl.interposer.dll","sl.common.dll","sl.dlss.dll");
            string fg=MissingComponents(has,"sl.interposer.dll","sl.common.dll","sl.dlss_g.dll","nvngx_dlssg.dll");
            Action<string,bool,bool,string> feature=(name,nvidia,enabled,needs)=>{
                bool installed=needs.Length==0;
                string status=ComponentStatus(gpu,nvidia,installed && renderer,L);
                bool otherVendor=nvidia && gpu!=null && gpu.VendorId!=0 && gpu.VendorId!=0x10de;
                string detail=otherVendor?adapter:!renderer?"libSceVideoOut.prx":
                    !installed?L("Missing ","Falta ")+needs:
                    gpu!=null && gpu.Extensions!=null && !MeetsGraphicsMinimum(gpu)?
                    L("Check Vulkan 1.3 and swapchain.","Confira Vulkan 1.3 e swapchain."):
                    L("Files present. Runtime check required.","Arquivos presentes. Requer verificação em execução.");
                if(enabled && (otherVendor || !installed || !renderer || (gpu!=null && gpu.Extensions!=null && !MeetsGraphicsMinimum(gpu))))
                    review.Issues.Add(L("Review ","Confira ")+name+" · "+status+" · "+detail);
                add(name,status,(enabled?L("Requested","Solicitado"):L("Off","Desligado"))+" · "+detail);
            };
            string amdMissing=amd?"":"amd_fidelityfx_vk.dll";
            feature("FSR 1",false,on("fsr_enabled")&&!on("fsr3_enabled"),"");
            feature("FSR 3.1",false,on("fsr_enabled")&&on("fsr3_enabled"),amdMissing);
            feature("DLSS",true,on("dlss_enabled"),dlss);
            feature("AMD Frame Generation",false,on("framegen_enabled"),amdMissing);
            feature("NVIDIA DLSS-G",true,on("dlssg_enabled"),fg);
            string sample=LastGraphicsSample(folder)??"";
            string history=L("Last launch","Última execução");
            // DIAG-RT-250: the Vulkan index belongs to the game process.
            string observed=sample.Split(' ').FirstOrDefault(x=>x.StartsWith("gpu_selected="))??"";
            string[] parts=observed.Split('@');
            int slot;
            string gpuStatus=unknown, gpuDetail=L("No device creation evidence","Sem evidência de criação do dispositivo");
            if(parts.Length==2 && int.TryParse(parts[1],out slot) && slot>=0) {
                gpuDetail=L("Game Vulkan index ","Índice Vulkan no jogo ")+slot;
                switch(parts[0]) {
                    case "gpu_selected=uuid": gpuStatus=L("Renderer UUID matched","UUID confirmado pelo renderer"); break;
                    case "gpu_selected=index": gpuStatus=L("By index","Por índice"); break;
                    case "gpu_selected=auto": gpuStatus=L("Automatic","Automático"); break;
                    case "gpu_selected=fallback": gpuStatus=L("UUID unavailable","UUID indisponível"); break;
                }
            }
            add(history+" · GPU",gpuStatus,gpuDetail);
            bool dxgi=sample.Contains("render/present=Vulkan/DXGI");
            bool vk=sample.Contains("render/present=Vulkan/Vulkan");
            add(history+" · Render",vk||dxgi?"Vulkan":unknown,"foundation.log");
            add(history+" · Present",dxgi?"DXGI":vk?"Vulkan":unknown,dxgi?"Hybrid HDR10":"foundation.log");
            add(history+" · HDR",sample.Contains("swapchain_hdr_at_query=true")?"HDR":
                sample.Contains("swapchain_hdr_at_query=false")?"SDR":unknown,
                L("At swapchain query only","Somente no instante da consulta à swapchain"));
            string seen=L("Observed","Observado"), error=L("Error","Erro");
            Action<string,string,string,string> observation=(name,marker,failure,detail)=>{
                bool failed=failure!=null && sample.Contains(failure);
                bool found=sample.Contains(marker);
                add(history+" · "+name,failed?error:found?seen:unknown,failed?failure:found?detail:
                    L("No matching log entry","Sem registro correspondente"));
            };
            observation("FSR 3.1","fsr_scaling","fsr_error",L("Scaling","Redimensionamento"));
            observation("DLSS","dlss_scaling",null,L("Scaling","Redimensionamento"));
            observation("AMD FG","amd_fg_sample","amd_fg_error",L("Presentation sample","Amostra de apresentação"));
            observation("DLSS-G","dlssg_enabled_sample","dlssg_input_error",L("Enabled queries","Consultas habilitadas"));
        }

        // FEAT-RT-253: filter the existing snapshot without querying hardware again.
        static Control CompatibilityView(DataGridView grid,Func<string,string,string> L)
        {
            var view=new TableLayoutPanel {Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,Margin=Padding.Empty};
            view.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            view.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            view.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            var bar=new TableLayoutPanel {Dock=DockStyle.Fill,AutoSize=true,ColumnCount=4,RowCount=1,Margin=Padding.Empty};
            for(int i=0;i<4;i++)bar.ColumnStyles.Add(i==1?new ColumnStyle(SizeType.Percent,100):new ColumnStyle(SizeType.AutoSize));
            string title=L("Search","Buscar")+" (Ctrl+F)";
            var input=new TextBox {Name="search",AccessibleName=title,BackColor=Dark.Field,ForeColor=Dark.Heading,
                AccessibleDescription=L("Press Enter to focus the first result.","Pressione Enter para ir ao primeiro resultado."),BorderStyle=BorderStyle.FixedSingle,Anchor=AnchorStyles.Left|AnchorStyles.Right,TabIndex=0};
            var count=new Label {Name="count",AutoSize=true,Anchor=AnchorStyles.Left,AccessibleName=L("Results","Resultados")};
            var clear=new ReviewButton {AutoSize=true,Text=L("Clear","Limpar"),FlatStyle=FlatStyle.Flat,TabIndex=1};
            clear.FlatAppearance.BorderColor=Dark.Line;
            clear.FlatAppearance.MouseOverBackColor=Dark.Field;
            bar.Controls.Add(new Label {Text=title,AutoSize=true,Anchor=AnchorStyles.Left},0,0);
            bar.Controls.Add(input,1,0);
            bar.Controls.Add(count,2,0);
            bar.Controls.Add(clear,3,0);
            view.Controls.Add(bar,0,0);
            view.Controls.Add(grid,0,1);
            grid.AccessibleName=L("Compatibility","Compatibilidade");
            Action filter=()=>{
                string term=input.Text.Trim();
                var compare=System.Globalization.CultureInfo.CurrentCulture.CompareInfo;
                const System.Globalization.CompareOptions flags=System.Globalization.CompareOptions.IgnoreCase |
                    System.Globalization.CompareOptions.IgnoreNonSpace;
                int matches=0;
                grid.CurrentCell=null;
                foreach(DataGridViewRow row in grid.Rows){
                    row.Visible=term.Length==0 || row.Cells.Cast<DataGridViewCell>().Any(cell=>
                        compare.IndexOf(Convert.ToString(cell.Value),term,flags)>=0);
                    if(row.Visible)matches++;
                }
                count.Text=matches==0?L("No matches","Sem resultados"):matches+" / "+grid.Rows.Count;
                clear.Enabled=input.TextLength>0;
            };
            input.TextChanged+=delegate {filter();};
            clear.Click+=delegate {input.Clear();input.Focus();};
            view.VisibleChanged+=delegate {if(view.Visible)filter();};
            return view;
        }

        static DataGridView CompatibilityGrid(Func<string,string,string> L)
        {
            var grid=new DataGridView {Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,
                AllowUserToDeleteRows=false,AllowUserToResizeRows=false,RowHeadersVisible=false,
                BackgroundColor=Dark.Field,GridColor=Dark.Line,BorderStyle=BorderStyle.None,
                SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false,
                EnableHeadersVisualStyles=false,AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.AllCells,
                AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill};
            grid.DefaultCellStyle.BackColor=Dark.Field;
            grid.DefaultCellStyle.ForeColor=Dark.Heading;
            grid.DefaultCellStyle.SelectionBackColor=Dark.Accent;
            grid.DefaultCellStyle.SelectionForeColor=Color.White;
            grid.DefaultCellStyle.WrapMode=DataGridViewTriState.True;
            grid.DefaultCellStyle.Padding=new Padding(4);
            grid.ColumnHeadersDefaultCellStyle.BackColor=Dark.Panel;
            grid.ColumnHeadersDefaultCellStyle.ForeColor=Dark.Heading;
            grid.ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            foreach(string title in new[]{L("Feature","Recurso"),L("Status","Estado"),L("Evidence","Evidência")})
                grid.Columns.Add(new DataGridViewTextBoxColumn {HeaderText=title,SortMode=DataGridViewColumnSortMode.NotSortable});
            grid.Columns[2].FillWeight=155;
            return grid;
        }

        // FEAT-RT-207. Recommend only changes covered by the existing preview and backup.
        static string Advice(GraphicsReview review,Map config,Func<string,string,string> L)
        {
            var text=new StringBuilder();
            if(review.Adapter!=null) {
                var device=review.Adapter;
                if(device.DeviceType==1) text.AppendLine(L("Shared memory may be in use. Check memory pressure during a race before changing quality.",
                    "A GPU pode compartilhar RAM. Confira o uso de memória em corrida antes de alterar a qualidade."));
                if(device.VendorId!=0 && device.VendorId!=0x10de &&
                   (Equals(PortableProfile.Get(config,"GPU.dlss_enabled"),true) || Equals(PortableProfile.Get(config,"GPU.dlssg_enabled"),true)))
                    text.AppendLine(L("DLSS requires an NVIDIA GPU. Review the selected adapter.",
                        "DLSS exige uma GPU NVIDIA. Confira o adaptador selecionado."));
            }
            if(review.Block!=null) {
                text.AppendLine(L("Custom · Keep the current configuration until the check above is resolved.",
                    "Personalizado · Mantenha a configuração atual até resolver a verificação acima."));
                return text.ToString();
            }
            int active=MatchingQuality(config,review.Temporal,review.Dlss);
            var gpu=review.Adapter;
            text.AppendLine(L("Output","Saída")+" · "+ResolutionText(review.Output)+" · "+
                (gpu.LocalBytes>0?(gpu.LocalBytes/1073741824.0).ToString("F1")+L(" GiB local heap"," GiB de memória local"):
                L("Local memory unknown","Memória local desconhecida")));
            text.AppendLine(active==2 ?
                L("Keep Maximum Quality for finer textures. If distant details shimmer, try Native Quality.",
                  "Mantenha Qualidade máxima para texturas mais nítidas. Se houver cintilação à distância, teste Qualidade nativa.") :
                active==0 ? L("Keep Native Quality. The saved settings already match the output with neutral filtering.",
                  "Mantenha Qualidade nativa. Os ajustes salvos já correspondem à saída com filtragem neutra.") :
                L("Try Native Quality to match the output with neutral filtering. Review the differences below.",
                  "Teste Qualidade nativa para acompanhar a saída com filtragem neutra. Confira as diferenças abaixo."));
            for(int i=0;i<3;i++) {
                var differences=new List<string>();
                foreach(var pair in QualitySettings(i,review.Temporal,review.Dlss)) {
                    object current=PortableProfile.Get(config,pair.Key);
                    if(!Equals(current,pair.Value)) differences.Add(PreferenceLabel(pair.Key,L)+" "+
                        PreferenceValue(current,L)+" → "+PreferenceValue(pair.Value,L));
                }
                string name=i==0?L("Native Quality","Qualidade nativa"):i==1?L("Balanced","Equilibrado"):L("Maximum Quality","Qualidade máxima");
                text.AppendLine(name+" · "+(differences.Count==0?L("No changes","Sem alterações"):string.Join("    /    ",differences)));
            }
            text.AppendLine(L("Balanced keeps your resolution and resets texture bias. Maximum may cost GPU time. Custom opens manual controls.",
                "Equilibrado mantém a resolução e neutraliza o LOD. Máxima pode exigir mais da GPU. Personalizado abre os controles manuais."));
            if(review.Temporal) text.AppendLine(L("Native input may increase GPU load compared with upscaling from a smaller image.",
                "A entrada nativa pode exigir mais da GPU que a reconstrução de uma imagem menor."));
            if(Equals(PortableProfile.Get(config,"GPU.framegen_enabled"),true) ||
               Equals(PortableProfile.Get(config,"GPU.dlssg_enabled"),true))
                text.AppendLine(L("Frame generation requested. Check presentation evidence in Compatibility before comparing FPS.",
                    "Geração de quadros solicitada. Confira a apresentação em Compatibilidade antes de comparar FPS."));
            return text.ToString();
        }



        // DIAG-RT-198. A component on disk does not establish device support.
        static string PreviewSummary(Map config,Func<string,string,string> L) {
            Func<string,string[],int,string> option=(key,names,fallback)=>{
                int index=PortableProfile.Get(config,"GPU."+key) as int? ?? fallback;
                return LauncherText.Translate(L("en","pt-BR"),names[index>=0 && index<names.Length?index:fallback]);
            };
            int profile=PortableProfile.Get(config,"GPU.t7_profile") as int? ?? 0;
            string follow=profile==0?"Follow profile":profile==5?"Game default":profile==1?"4x":profile==2?"8x":"16x";
            int plus=PortableProfile.Get(config,"GPU.t7plus_profile") as int? ?? 0;
            string af=FixedPlus(plus)?(plus<=2?"8x":"16x"):option("t7_af",new[]{follow,"Game default","4x","8x","16x"},0);
            if(plus==5 && PortableProfile.Get(config,"GPU.t7plus_af") is int && (int)PortableProfile.Get(config,"GPU.t7plus_af")>0)
                af=option("t7plus_af",new[]{follow,"Game default","4x","8x","16x"},0);
            return "AF · "+af+
                "   SDR · "+option("t7_tone",new[]{"Original","Soft contrast","Warm contrast"},0)+
                L("   Highlights · ","   Altas luzes · ")+option("t7_highlights",new[]{"Off","Moderate","Strong"},1)+
                L("   Detail · ","   Detalhe · ")+PreferenceValue(PortableProfile.Get(config,"GPU.t7_detail"),L)+
                Environment.NewLine+"FSR 3.1 · "+option("t7_wide",new[]{"Native (original)","Native AA (test)","Quality (test)","Adaptive (next launch)","Follow reconstruction"},0)+
                L("   Sharpening · ","   Nitidez · ")+option("t7_sharp",new[]{"Automatic","Off","Low","Medium","High"},0)+
                "   Vulkan · "+option("t7_parallel",new[]{"Off","Experimental"},0);
        }

        static string HardwareReport(string folder,Func<string,string,string> L,List<VulkanDevice> devices,GraphicsReview review,Map config) {
            var report=new StringBuilder();
            Func<string,object> read=k=>PortableProfile.Get(config,"GPU."+k);
            Func<string,string> tr=n=>LauncherText.Translate(L("en","pt-BR"),n);
            report.AppendLine("Graphics+ · "+tr(PlusName(PlusMode(read,"t7plus_profile",5))));
            read=GraphicsScene(read);
            foreach(var item in PictureSettings.For(GameKind.GT7))
                report.AppendLine(tr(item.Label)+" · "+tr(item.Items[item.Selected(read)]));
            report.AppendLine(PreviewSummary(config,L));
            report.AppendLine("PS4 Pro · "+PreferenceValue(read("ps4_pro_mode"),L)+"   HDR · "+PreferenceValue(read("hdr_allowed")??false,L)+
                L("   Frame generation · ","   Geração de quadros · ")+PreferenceValue(Equals(read("framegen_enabled"),true)||Equals(read("dlssg_enabled"),true),L));
            report.AppendLine("DLSS · "+PreferenceValue(read("dlss_enabled")??false,L)+"   FSR · "+PreferenceValue(read("fsr_enabled")??false,L)+
                "   RCAS · "+PreferenceValue(read("rcas_enabled")??false,L)+"   FPS · "+PreferenceValue(read("race_fps_lock"),L));
            report.AppendLine(L("SMART GRAPHICS","GRÁFICOS INTELIGENTES"));
            report.AppendLine(review.Reason);
            report.Append(Advice(review,config,L));
            if(review.Block==null) {
                report.AppendLine(L("Native Quality: neutral texture bias (0). Maximum Quality: sharper textures (-1), even without DLSS.",
                    "Qualidade nativa: texturas neutras (0). Qualidade máxima: texturas mais nítidas (-1), mesmo sem DLSS."));
                if(review.Dlss) report.AppendLine(L("Maximum also restores full DLSS texture detail.",
                    "Qualidade máxima também restaura o detalhe completo das texturas DLSS."));
            }
            report.AppendLine();
            report.AppendLine(L("SYSTEM AND DISPLAYS","SISTEMA E TELAS"));
            string unknown=L("Not verified","Não verificado");
            // FEAT-RT-252: keep unavailable WMI fields distinct from zero.
            string cpu=null,ram=null;
            Action<string,Func<ManagementObject,string>> query=(sql,format)=>{
                try {
                    using(var search=new ManagementObjectSearcher(sql))
                    using(var results=search.Get())
                        foreach(ManagementObject item in results) using(item) report.AppendLine(format(item));
                } catch(Exception e) {report.AppendLine(unknown+" ("+e.GetType().Name+")");}
            };
            query("SELECT Name,NumberOfCores,NumberOfLogicalProcessors FROM Win32_Processor",x=>
                {
                    string name=Convert.ToString(x["Name"]).Trim();
                    if(name.Length==0) return unknown;
                    string item=name+"  ·  "+(x["NumberOfCores"]??unknown)+L(" cores / "," núcleos / ")+(x["NumberOfLogicalProcessors"]??unknown)+" threads";
                    cpu=cpu==null?item:cpu+" / "+item;
                    return item;
                });
            query("SELECT TotalPhysicalMemory FROM Win32_ComputerSystem",x=>"RAM   "+(ram=Convert.ToDouble(x["TotalPhysicalMemory"])>0?
                (Convert.ToDouble(x["TotalPhysicalMemory"])/1073741824).ToString("F1")+" GiB":unknown));
            review.Rows.Add(new[]{"CPU",cpu==null?unknown:L("Detected","Detectada"),cpu??"Win32_Processor"});
            review.Rows.Add(new[]{"RAM",ram??unknown,L("Total physical memory","Memória física total")});
            query("SELECT Name,AdapterCompatibility,DriverVersion FROM Win32_VideoController",x=>
                x["AdapterCompatibility"]+"   "+x["Name"]+"   ·   "+x["DriverVersion"]);
            var colors=DisplayHdr(L);
            if(Equals(PortableProfile.Get(config,"GPU.hdr_allowed"),true))
                report.AppendLine(L("Check HDR on the screen used for the game. GPU metadata support alone does not confirm HDR output.",
                    "Confira o HDR na tela usada pelo jogo. O suporte a metadados na GPU, por si só, não confirma saída HDR."));
            foreach(var screen in Screen.AllScreens) {
                var mode=new DevMode {Size=(ushort)System.Runtime.InteropServices.Marshal.SizeOf(typeof(DevMode))};
                var s=screen.Bounds;
                string hdr;
                if(!colors.TryGetValue(screen.DeviceName,out hdr))hdr=unknown;
                report.AppendLine(screen.DeviceName+"   "+s.Width+" × "+s.Height+"   ·   "+((double)s.Width/s.Height).ToString("F2")+":1"+
                    (EnumDisplaySettings(screen.DeviceName,-1,ref mode)?"   "+mode.DisplayFrequency+" Hz":"")+"   ·   HDR "+hdr);
            }
            report.AppendLine();
            report.AppendLine(L("Graphics compatibility","Compatibilidade gráfica").ToUpperInvariant());

            string supported=L("Supported","Suportado");
            string incompatible=L("Incompatible","Incompatível");
            string unavailable=L("Unavailable","Indisponível");
            if(devices==null) report.AppendLine("Vulkan   "+unknown);
            else if(devices.Count==0) report.AppendLine("Vulkan   "+unavailable);
            else foreach(var gpu in devices) {
                report.AppendLine((gpu==review.Adapter?"●  ":"    ")+gpu.Name+"   ·   Vulkan "+((gpu.ApiVersion>>22)&127)+"."+((gpu.ApiVersion>>12)&1023)+"."+(gpu.ApiVersion&4095)+
                    "   ·   "+AdapterKind(gpu,L)+"   ·   "+L("local heap ","memória local ")+HeapSize(gpu,L));
                Func<string,string> extension=name=>gpu.Extensions==null?unknown:gpu.Extensions.Contains(name)?supported:unavailable;
                report.AppendLine("    Vulkan 1.3   "+((gpu.ApiVersion>>29)==0 && gpu.ApiVersion>=((1u<<22)|(3u<<12))?supported:incompatible)+"   ·   Swapchain   "+extension("VK_KHR_swapchain"));
                report.AppendLine(L("    HDR metadata   ","    Metadados HDR   ")+extension("VK_EXT_hdr_metadata")+
                    L("   ·   Present wait   ","   ·   Espera de apresentação   ")+extension("VK_KHR_present_wait"));
            }
            Matrix(folder,review,config,colors,L);
            // FEAT-RT-252: recommend checks only for requested features, never change a setting.
            foreach(string issue in review.Issues) report.AppendLine(issue);
            report.AppendLine(L("Open Compatibility for component checks and the last monitored launch.",
                "Abra Compatibilidade para conferir os componentes e a última execução monitorada."));
            return report.ToString();
        }
    }
}

namespace Turismo7 {
    // Only the four named sections are portable. No arbitrary paths, environment or credentials.
    internal static class T7Profiles {
        internal static readonly string[] Sections={"Controller","Keyboard","Wheel","Graphics","All"};
        internal static string Folder(string root,GameInfo game,int scope){
            return Path.Combine(root,"launcher","Turismo7Profiles",game.TitleId,Sections[scope]);
        }
        static bool Has(int scope,int i){return scope==4 || scope==i;}
        static Map Config(string file){
            return File.Exists(file)?new JavaScriptSerializer().Deserialize<Map>(File.ReadAllText(file)):new Map();
        }
        static Map AsMap(object value){
            var m=value as Map;
            if(m==null)throw new InvalidDataException("Turismo7 JSON");
            return m;
        }
        static Map Decode(string text){
            return AsMap(new JavaScriptSerializer{MaxJsonLength=262144,RecursionLimit=12}.DeserializeObject(text));
        }
        // FEAT-RT-365: compare snapshots without writing settings or backups.
        static void FlattenProfile(Map source,string prefix,Dictionary<string,string> rows) {
            foreach(var pair in source) {
                string key=prefix+pair.Key;
                var child=pair.Value as Map;
                if(child!=null)FlattenProfile(child,key+".",rows);
                else rows[key]=PortableProfile.Json(pair.Value);
            }
        }
        internal static string Differences(string first,string second) {
            var a=new Dictionary<string,string>();
            var b=new Dictionary<string,string>();
            FlattenProfile(AsMap(Decode(first)["settings"]),"",a);
            FlattenProfile(AsMap(Decode(second)["settings"]),"",b);
            return string.Join(Environment.NewLine,a.Keys.Union(b.Keys).OrderBy(k=>k).Select(k=>{
                string x,y;
                a.TryGetValue(k,out x);b.TryGetValue(k,out y);
                return x==y?null:k+"    "+(x??"—")+"  →  "+(y??"—");
            }).Where(x=>x!=null));
        }
        static int Number(object v,int lo,int hi){
            if(!(v is int)||(int)v<lo||(int)v>hi)throw new InvalidDataException("Turismo7 · "+lo+" – "+hi);
            return (int)v;
        }
        internal static string Capture(string root,GameInfo game,int scope,bool defaults=false){
            string src=defaults?Path.Combine(root,"launcher",Guid.NewGuid().ToString("N")):root;
            var b=new Bindings(src);
            var data=new Map();
            if(Has(scope,0)){
                var pad=new Map();
                foreach(var r in Bindings.Rows)if(!r.KeyboardOnly)pad[r.Output]=b.PadOf(r.Output);
                var feedback=new Map();
                foreach(var k in SharedControls.Keys)if(k!="keyboard_player")feedback[k]=SharedControls.ReadInt(src,k,100);
                data["Controller"]=new {buttons=pad,feedback=feedback,zones=new[]{b.LeftDeadzone,b.RightDeadzone,b.L2Deadzone,b.R2Deadzone}};
            }
            if(Has(scope,1)){
                var keys=new Map();
                foreach(var r in Bindings.Rows)if(!r.ControllerOnly)keys[r.Output]=new[]{b.KeyOf(r.Output,0),b.KeyOf(r.Output,1)};
                data["Keyboard"]=new {player=SharedControls.ReadInt(src,"keyboard_player",1),keys=keys};
            }
            if(Has(scope,2))data["Wheel"]=Decode(new Wheel(src,game).ExportRig());
            if(Has(scope,3)){
                var cfg=Config(game.ConfigPath(src));
                if(defaults)PortableProfile.Merge(cfg,LoaderForm.DefaultProfileGraphics(root));
                data["Graphics"]=Decode(PortableProfile.GraphicsJson(cfg));
            }
            return PortableProfile.Json(new {format="Turismo7.Profiles.1",game=game.TitleId,scope=Sections[scope],settings=data});
        }
        static string Input(object obj,bool pad){
            if(obj==null)return null;
            var key=obj as string;
            if(key==null || !(pad?(Bindings.PadButtons.Contains(key)||Bindings.PadAxes.Contains(key)):Bindings.Keys.Contains(key)))
                throw new InvalidDataException("Turismo7 · "+key);
            return key;
        }
        internal static void Apply(string root,GameInfo game,int scope,string text,bool checkOnly=false){
            var doc=Decode(text);
            // Also accept individual exports from Preview 2.
            if(scope==2 && doc.ContainsKey("format") && Equals(doc["format"],"Turismo7.Wheel.1"))
                doc=new Map{{"format","Turismo7.Profiles.1"},{"scope","Wheel"},{"game",game.TitleId},{"settings",new Map{{"Wheel",doc}}}};
            if(scope==3 && (doc.ContainsKey("schema") || (doc.ContainsKey("format") && Equals(doc["format"],"Turismo7.Graphics.1"))))
                doc=new Map{{"format","Turismo7.Profiles.1"},{"scope","Graphics"},{"game",game.TitleId},{"settings",new Map{{"Graphics",doc}}}};
            if(doc.Count!=4 || !Equals(doc["format"],"Turismo7.Profiles.1") || !Equals(doc["game"],game.TitleId) ||
                !Equals(doc["scope"],Sections[scope]))throw new InvalidDataException("Turismo7 · "+Sections[scope]);
            var data=AsMap(doc["settings"]);
            if(data.Count!=(scope==4?4:1))throw new InvalidDataException("Turismo7 JSON");
            var b=new Bindings(root);
            string shared=SharedControls.PathOf(root),gpu=game.ConfigPath(root);
            var input=(Has(scope,0)||Has(scope,1))?Config(shared):new Map();
            int player=SharedControls.ReadInt(root,"keyboard_player",1);
            Wheel rig=null;
            Map graphics=null;
            var files=new List<string>();
            if(Has(scope,0)){
                var pad=AsMap(data["Controller"]);
                var buttons=AsMap(pad["buttons"]);var felt=AsMap(pad["feedback"]);
                var zones=pad["zones"] as object[];
                if(pad.Count!=3 || zones==null || zones.Length!=4 || buttons.Count!=Bindings.Rows.Where(r=>!r.KeyboardOnly).Select(r=>r.Output).Distinct().Count() ||
                    felt.Count!=SharedControls.Keys.Distinct().Count()-1)throw new InvalidDataException("Controller");
                b.LeftDeadzone=Number(zones[0],1,127);b.RightDeadzone=Number(zones[1],1,127);
                b.L2Deadzone=Number(zones[2],1,127);b.R2Deadzone=Number(zones[3],1,127);
                foreach(var r in Bindings.Rows)if(!r.KeyboardOnly)b.SetPad(r.Output,Input(buttons[r.Output],true));
                foreach(string k in SharedControls.Keys)if(k!="keyboard_player")
                    PortableProfile.Merge(input,new Map{{"Input."+k,Number(felt[k],0,200)}});
            }
            if(Has(scope,1)){
                var kb=AsMap(data["Keyboard"]);var keys=AsMap(kb["keys"]);
                player=Number(kb["player"],1,PortsForm.Players);
                PortableProfile.Merge(input,new Map{{"Input.keyboard_player",player}});
                if(kb.Count!=2 || keys.Count!=Bindings.Rows.Where(r=>!r.ControllerOnly).Select(r=>r.Output).Distinct().Count())throw new InvalidDataException("Keyboard");
                b.Key.Clear();
                foreach(var r in Bindings.Rows)if(!r.ControllerOnly){
                    var pair=keys[r.Output] as object[];
                    if(pair==null || pair.Length!=2)throw new InvalidDataException(r.Output);
                    for(int i=0;i<2;i++)b.SetKey(r.Output,i,Input(pair[i],false));
                }
            }
            if(Has(scope,0)||Has(scope,1)){
                files.Add(shared);files.Add(Path.Combine(root,"user","input_config","default.ini"));
            }
            if(Has(scope,2)){
                rig=Wheel.ParseRig(PortableProfile.Json(data["Wheel"]),root,game);
                files.Add(Wheel.SettingsPath(root,game));files.Add(Path.Combine(root,"ryty-input.ini"));
            }
            if(Has(scope,3)){
                graphics=Config(gpu);
                var incoming=PortableProfile.Json(data["Graphics"]);
                PortableProfile.GraphicsRead(incoming);
                foreach(var key in PortableProfile.Rules.Keys.Where(k=>k.StartsWith("GPU.")).Concat(PortableProfile.ViewOptions))
                    PortableProfile.Merge(graphics,new Map{{key,null}});
                PortableProfile.Merge(graphics,new Map{{"GPU.native_4k",null}});
                PortableProfile.ApplyGraphics(graphics,incoming);
                files.Add(gpu);
            }
            if(checkOnly)return;
            var old=files.ToDictionary(k=>k,k=>File.Exists(k)?File.ReadAllBytes(k):null);
            var backup=Path.Combine(Folder(root,game,scope),"Previous",DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".json");
            PortableProfile.Write(backup,Capture(root,game,scope));
            try{
                if(Has(scope,0)||Has(scope,1)){b.Save(player);PortableProfile.Write(shared,PortableProfile.Json(input));}
                if(rig!=null)new Wheel(root,game).ApplyRig(rig);
                if(graphics!=null)PortableProfile.Write(gpu,PortableProfile.Json(graphics));
            }catch(Exception failure){
                var errors=new List<Exception>{failure};
                foreach(var f in old)try{
                    if(f.Value==null)File.Delete(f.Key);else File.WriteAllBytes(f.Key,f.Value);
                }catch(Exception ex){errors.Add(ex);}
                throw new AggregateException(errors);
            }
        }
    }

    partial class LoaderForm {
        internal static Map DefaultProfileGraphics(string directory){
            bool light=NeedsLightDefaults(PreviewAdapter(directory),Environment.ProcessorCount);
            var values=FirstGraphics(light);
            if(!light)foreach(var item in PreviewValues(0,k=>null,directory))values[item.Key]=item.Value;
            return values;
        }

        internal static Button ProfileButton(int index,Func<string,string> translate){
            var button=new Button{Name="T7Profiles"+index,Text=translate("Manage profiles"),AutoSize=true,
                MinimumSize=new Size(210,34),FlatStyle=FlatStyle.Flat,BackColor=Dark.Field,ForeColor=Color.White};
            button.FlatAppearance.BorderColor=Dark.ButtonHover;
            button.Click+=delegate{
                var owner=button.FindForm() as LoaderForm;
                if(owner!=null)try{owner.ManageProfiles(index);}catch(Exception ex){MessageBox.Show(owner,ex.Message,LauncherVersion.Product);}
            };
            return button;
        }
        void ManageProfiles(int page){
            Func<string,string,string,string> L=(en,pt,es)=>state.Language==LauncherText.Portuguese?pt:state.Language==LauncherText.Spanish?es:en;
            var title=L("Manage profiles","Gerenciar perfis","Gestionar perfiles");
            var tabs=new[]{L("Controller","Controle","Mando"),L("Keyboard","Teclado","Teclado"),L("Wheel and pedals","Volante e pedais","Volante y pedales"),L("Graphics","Gráficos","Gráficos"),L("All four categories","Todas as quatro categorias","Las cuatro categorías")};
            using(var win=new Form{Text="Turismo7  /  "+title,StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(620,500),BackColor=Dark.Panel,ForeColor=Color.White,Font=new Font("Segoe UI",10f),AutoScaleMode=AutoScaleMode.Dpi,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}){
                var scope=new DarkComboBox{Left=24,Top=58,Width=350,DropDownStyle=ComboBoxStyle.DropDownList};
                scope.Items.AddRange(tabs);
                var list=new ListBox{Left=24,Top=100,Width=572,Height=139,BorderStyle=BorderStyle.None,BackColor=Dark.Field,ForeColor=Color.White,IntegralHeight=false};
                var name=new TextBox{Left=24,Top=252,Width=350,MaxLength=60,BackColor=Dark.Field,ForeColor=Color.White};
                var status=new Label{Left=24,Top=436,Width=572,Height=58,ForeColor=Dark.DimText};
                win.Controls.AddRange(new Control[]{new Label{Left=24,Top=18,Width=570,Height=30,Text="TURISMO7    /    "+title,Font=new Font("Segoe UI",13,FontStyle.Bold)},scope,list,name,status});
                Func<int> current=()=>scope.SelectedIndex;
                Func<string> folder=()=>T7Profiles.Folder(root,info,current());
                Func<string,string> path=n=>Path.Combine(folder(),"T7-"+n+".json");
                Func<string> selected=()=>{
                    if(list.SelectedIndex<0)throw new InvalidDataException(L("Select a profile.","Selecione um perfil.","Selecciona un perfil."));
                    return path((string)list.SelectedItem);
                };
                Action refresh=()=>{
                    list.Items.Clear();name.Clear();
                    if(Directory.Exists(folder()))foreach(var f in Directory.GetFiles(folder(),"T7-*.json").OrderBy(x=>x))
                        list.Items.Add(Path.GetFileNameWithoutExtension(f).Substring(3));
                    status.Text=L("Auto-save is on. Named profiles are snapshots. Export uses your current settings.",
                        "Salvamento automático ativo. Perfis guardam uma cópia. Exportar usa os ajustes atuais.",
                        "Guardado automático activo. Los perfiles son copias. Exportar usa los ajustes actuales.");
                };
                scope.SelectedIndexChanged+=delegate{refresh();};
                list.SelectedIndexChanged+=delegate{if(list.SelectedItem!=null)name.Text=(string)list.SelectedItem;};
                scope.SelectedIndex=page;
                Func<string,bool> confirm=q=>MessageBox.Show(win,q,title,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes;
                Func<bool,string> capture=defaults=>{
                    string text=T7Profiles.Capture(root,info,current(),defaults);
                    T7Profiles.Apply(root,info,current(),text,true);
                    return text;
                };
                bool changed=false;
                Action<string,string> apply=(text,label)=>{
                    if(ThreadSafeRunning())throw new InvalidOperationException(L("Close the game first.","Feche o jogo primeiro.","Cierra el juego primero."));
                    T7Profiles.Apply(root,info,current(),text,true);
                    if(!confirm(label+" · "+tabs[current()]+"?\n"+L("A backup will be saved first.","Uma cópia de segurança será salva antes.","Se guardará una copia de seguridad.")))return;
                    T7Profiles.Apply(root,info,current(),text);
                    changed=true;win.Close();
                };
                Action<string,int,int,int,Action> add=(label,x,y,w,run)=>{
                    var b=new Button{Text=label,Left=x,Top=y,Width=w,Height=36,BackColor=Dark.Field,ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
                    b.FlatAppearance.BorderColor=Dark.ButtonHover;
                    b.Click+=delegate{try{run();}catch(Exception ex){MessageBox.Show(win,ex.Message,title,MessageBoxButtons.OK,MessageBoxIcon.Warning);}};
                    win.Controls.Add(b);
                };
                add(L("All settings","Todas as configurações","Todos los ajustes"),386,52,210,()=>scope.SelectedIndex=4);
                add(L("Save as","Salvar como","Guardar como"),386,247,210,()=>{
                    string n=name.Text.Trim();
                    if(n.Length==0 || n.IndexOfAny(Path.GetInvalidFileNameChars())>=0 || n.EndsWith("."))throw new InvalidDataException(L("Enter a valid name.","Digite um nome válido.","Escribe un nombre válido."));
                    if(File.Exists(path(n))&&!confirm(L("Overwrite","Substituir","Reemplazar")+" "+n+"?"))return;
                    PortableProfile.Write(path(n),capture(false));refresh();list.SelectedItem=n;
                    status.Text=L("Profile saved","Perfil salvo","Perfil guardado")+" · "+n;
                });
                Func<string,string> read=f=>{
                    if(new FileInfo(f).Length>262144)throw new InvalidDataException("256 KiB");
                    return File.ReadAllText(f);
                };
                add(L("Duplicate","Duplicar","Duplicar"),24,386,184,()=>{
                    string text=read(selected());
                    T7Profiles.Apply(root,info,current(),text,true);
                    string n=name.Text.Trim();
                    if(n.Length==0 || n.IndexOfAny(Path.GetInvalidFileNameChars())>=0 || n.EndsWith("."))throw new InvalidDataException(L("Invalid name","Nome inválido","Nombre no válido"));
                    string stem=n;
                    for(int i=2;File.Exists(path(n));i++)n=stem+" ("+i+")";
                    PortableProfile.Write(path(n),text);refresh();list.SelectedItem=n;
                });
                Action<bool> compare=other=>{
                    string text=read(selected()),right=L("Current","Atual","Actual"),second;
                    T7Profiles.Apply(root,info,current(),text,true);
                    if(other) {
                        using(var pick=new OpenFileDialog{InitialDirectory=folder(),Filter="Turismo7 |*.json",RestoreDirectory=true}){
                            if(pick.ShowDialog(win)!=DialogResult.OK)return;
                            second=read(pick.FileName);right=pick.SafeFileName;
                            T7Profiles.Apply(root,info,current(),second,true);
                        }
                    } else second=capture(false);
                    string diff=T7Profiles.Differences(text,second);
                    using(var view=new Form{Text=list.Text+"  →  "+right,Size=new Size(810,500),StartPosition=FormStartPosition.CenterParent}){
                        view.Controls.Add(new TextBox{Multiline=true,ReadOnly=true,WordWrap=false,ScrollBars=ScrollBars.Both,Dock=DockStyle.Fill,BackColor=Dark.Field,ForeColor=Color.White,Font=win.Font,Text=diff.Length==0?L("No differences","Sem diferenças","Sin diferencias"):diff});
                        view.ShowDialog(win);
                    }
                };
                add(L("Compare to current","Comparar com atual","Comparar con actual"),218,386,184,()=>compare(false));
                add(L("Compare profiles","Comparar perfis","Comparar perfiles"),412,386,184,()=>compare(true));
                add(L("Load","Carregar","Cargar"),24,294,184,()=>apply(read(selected()),list.Text));
                add(L("Delete","Excluir","Eliminar"),218,294,184,()=>{
                    string f=selected();
                    if(confirm(L("Delete","Excluir","Eliminar")+" "+list.Text+"?")){
                        string bin=Path.Combine(folder(),"Removed");Directory.CreateDirectory(bin);
                        File.Move(f,Path.Combine(bin,Guid.NewGuid().ToString("N")+".json"));refresh();
                    }
                });
                add(L("Restore defaults","Restaurar padrões","Restaurar ajustes"),412,294,184,()=>apply(capture(true),L("Reset","Restaurar padrões","Restaurar")));
                add(L("Import","Importar","Importar"),24,340,184,()=>{
                    using(var pick=new OpenFileDialog{Filter="Turismo7 |*.json",RestoreDirectory=true})
                        if(pick.ShowDialog(win)==DialogResult.OK)apply(read(pick.FileName),pick.SafeFileName);
                });
                add(L("Export","Exportar","Exportar"),218,340,184,()=>{
                    using(var pick=new SaveFileDialog{FileName="Turismo7-"+T7Profiles.Sections[current()]+"-Profile.json",DefaultExt="json",Filter="Turismo7 |*.json",RestoreDirectory=true})
                        if(pick.ShowDialog(win)==DialogResult.OK){PortableProfile.Write(pick.FileName,capture(false));status.Text=L("Exported","Exportado","Exportado")+" · "+Path.GetFileName(pick.FileName);}
                });
                add(L("Backups","Backups","Copias"),412,340,184,()=>{
                    string prev=Path.Combine(folder(),"Previous");Directory.CreateDirectory(prev);
                    using(var pick=new OpenFileDialog{InitialDirectory=prev,Filter="Turismo7 |*.json",RestoreDirectory=true})
                        if(pick.ShowDialog(win)==DialogResult.OK)apply(read(pick.FileName),pick.SafeFileName);
                });
                win.ShowDialog(this);
                if(changed)BeginInvoke((Action)delegate{
                    BuildPages();ShowSettings(page==3?"Graphics":page==2?"Rig":"Controls",false);
                    if(page<3)ShowControlsTab(page);
                });
            }
        }
        static bool ThreadSafeRunning(){return System.Threading.Volatile.Read(ref runningGames)>0;}
    }
}
