// SPDX-License-Identifier: GPL-2.0-only
// FEAT-RT-270: optional local read-only account analytics. Never distribute credentials.
import {readFileSync} from 'node:fs'
try{
 const [id,token]=readFileSync(new URL('../../user/cloudflare-analytics.txt',import.meta.url),'utf8').trim().split(/\r?\n/)
 if(!/^[a-f0-9]{32}$/.test(id)||!token)throw Error()
 const day=new Date().toISOString().slice(0,10)
 const filter='(limit:1,filter:{date:"'+day+'"})'
 const query='query { viewer { accounts(filter:{accountTag:"'+id+'"}) { w:workersInvocationsAdaptive'+filter+'{sum{requests}} d:durableObjectsInvocationsAdaptiveGroups'+filter+'{sum{requests}} p:durableObjectsPeriodicGroups'+filter+'{sum{inboundWebsocketMsgCount duration}} } } }'
 const r=await fetch('https://api.cloudflare.com/client/v4/graphql',{redirect:'error',signal:AbortSignal.timeout(10000),method:'POST',headers:{Authorization:'Bearer '+token,'Content-Type':'application/json'},body:JSON.stringify({query})})
 if(!r.ok)throw Error()
 const data=await r.json()
 if(data.errors?.length)throw Error()
 const a=data.data.viewer.accounts[0]
 function value(group,field){
   if(!Array.isArray(group))throw Error()
   if(!group.length)return 0
   const v=group[0].sum[field]
   if(!Number.isFinite(v)||v<0)throw Error()
   return v
 }
 console.log([day,value(a.w,'requests'),value(a.d,'requests'),value(a.p,'inboundWebsocketMsgCount'),value(a.p,'duration')].join('|'))
}catch{process.exitCode=1}
