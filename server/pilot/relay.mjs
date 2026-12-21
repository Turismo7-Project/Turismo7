// SPDX-License-Identifier: GPL-2.0-only
// FEAT-RT-266. Private test relay. No arbitrary dial target, storage or payload logging.
export default {
  async fetch(req,env) {
    if (req.method!=="GET" || new URL(req.url).pathname!=="/t7" ||
        req.headers.get("Upgrade")?.toLowerCase()!=="websocket" ||
        !env.ACCESS || (req.headers.get("X-T7-Access")!==env.ACCESS &&
        !/^[A-F0-9]{32}$/.test(req.headers.get("X-T7-Room")||"")))
      return new Response("Unavailable",{status:403})
    return env.HUB.get(env.HUB.idFromName("pilot")).fetch(req)
  }
}
const id=()=>crypto.randomUUID().replaceAll("-","").toUpperCase()
const send=(s,line)=>s.ws.send(new TextEncoder().encode(line+"\n"))
export class Hub {
  constructor(ctx,env){this.access=env.ACCESS;this.rooms=new Map();this.pending=new Map();this.count=0}
  close(s){
    if(!s || s.done)return
    s.done=true;this.count--
    clearTimeout(s.timer)
    clearInterval(s.tick)
    if(s.key)this.pending.delete(s.key)
    if(s.room){
      this.rooms.delete(s.room)
      for(const child of s.children)this.close(child)
    }
    s.owner?.children.delete(s)
    try{s.ws.close(1000,"")}catch{}
    this.close(s.peer)
  }
  message(s,data){
    if(s.done)return
    if(!(data instanceof ArrayBuffer) || data.byteLength>65536)return this.close(s)
    if(s.peer){
      const now=Date.now()
      if(now-s.since>=1000){s.since=now;s.bytes=0}
      s.bytes+=data.byteLength
      if(s.bytes>4*1024*1024)return this.close(s)
      s.peer.ws.send(data)
      return
    }
    if(data.byteLength>80 || s.key)return this.close(s)
    const cmd=new TextDecoder().decode(data)
    if(s.room){
      if(cmd==="PONG\n"){s.last=Date.now();return}
      return this.close(s)
    }
    if(s.restricted && cmd!=="JOIN "+s.restricted+"\n")return this.close(s)
    if(cmd==="HOST\n" && this.rooms.size<8){
      s.room=id();s.children=new Set();this.rooms.set(s.room,s)
      clearTimeout(s.timer);s.timer=setTimeout(()=>this.close(s),6*3600000)
      s.last=Date.now()
      s.tick=setInterval(()=>{
        try{if(Date.now()-s.last>35000)this.close(s);else send(s,"PING")}catch{this.close(s)}
      },15000)
      send(s,"ROOM "+s.room);return
    }
    const code=cmd.slice(5,-1)
    if(/^JOIN [A-F0-9]{32}\n$/.test(cmd)){
      const owner=this.rooms.get(code)
      if(owner && owner.children.size<40){
        s.key=id();this.pending.set(s.key,s)
        s.owner=owner;owner.children.add(s)
        send(owner,"OPEN "+s.key);return
      }
    }
    if(/^LINK [A-F0-9]{32}\n$/.test(cmd)){
      const other=this.pending.get(code)
      if(other){
        this.pending.delete(code);clearTimeout(other.timer);clearTimeout(s.timer)
        s.peer=other;other.peer=s
        const pair=!s.restricted && s.ip && other.ip && other.restricted
        send(s,pair?"PAIRED "+s.ip+" "+other.ip:"PAIRED")
        send(other,"PAIRED");return
      }
    }
    send(s,"UNAVAILABLE");this.close(s)
  }
  async fetch(req){
    if(this.count>=192)return new Response("Busy",{status:503})
    if(req.headers.get("X-T7-Access")!==this.access && !this.rooms.has(req.headers.get("X-T7-Room")))
      return new Response("Unavailable",{status:403})
    const [client,ws]=Object.values(new WebSocketPair())
    ws.accept()
    this.count++
    const restricted=req.headers.get("X-T7-Access")===this.access?null:req.headers.get("X-T7-Room")
    // FEAT-RT-268. Return edge-observed addresses only to the authenticated
    // host on a mutually opted-in channel. Never use a client candidate.
    const ip=req.headers.get("X-T7-Hybrid")==="1"?req.headers.get("CF-Connecting-IP"):null
    const s={ws,restricted,since:Date.now(),bytes:0,ip}
    s.timer=setTimeout(()=>this.close(s),12000)
    ws.addEventListener("message",e=>{try{this.message(s,e.data)}catch{this.close(s)}})
    for(const type of ["close","error"])ws.addEventListener(type,()=>this.close(s))
    return new Response(null,{status:101,webSocket:client})
  }
}
