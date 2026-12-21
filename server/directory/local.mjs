// SPDX-License-Identifier: GPL-2.0-only
// FEAT-RT-270: per-install account authority, loopback only.
import {generateKeyPairSync} from 'node:crypto'
import {readFileSync as read,writeFileSync as write,mkdirSync,existsSync} from 'node:fs'
import {DatabaseSync} from 'node:sqlite'
import {createServer} from 'node:http'
import {Accounts,ServerList} from '../list-worker/worker.js'
import {fileURLToPath} from 'node:url'
const folder=fileURLToPath(new URL('../../user/accounts/',import.meta.url))
mkdirSync(folder,{recursive:true})
process.chdir(folder)
const host='127.0.0.1:17891', origin='http://'+host
if(!existsSync('key.json')){
 if(existsSync('accounts.db'))throw Error('Restore account files from backup.')
 const {privateKey}=generateKeyPairSync('ec',{namedCurve:'prime256v1'})
 write('key.json',JSON.stringify(privateKey.export({format:'jwk'})),{flag:'wx',mode:0o600})
}
const key=JSON.parse(read('key.json','utf8'))
write('public.txt',key.x+'\n'+key.y)
const db=new DatabaseSync('accounts.db')
const sql={exec(q,...args){const st=db.prepare(q); const rows=st.all(...args);return {toArray:()=>rows}}}
const accounts=new Accounts({storage:{sql}},{PASS_KEY:JSON.stringify(key)})
const list=new ServerList()
export const service=createServer(async(req,res)=>{
 try{
 const path=req.url
 if(req.headers.host!==host || (req.headers.origin && req.headers.origin!==origin)){res.writeHead(403).end();return}
 if(!['/servers','/names','/announce','/account/register','/account/check'].includes(path)){res.writeHead(404).end();return}
 let body=''
 req.setEncoding('utf8')
 for await(const chunk of req){body+=chunk;if(body.length>8192){res.writeHead(413).end();return}}
 const request=new Request(origin+path,{method:req.method,headers:{'cf-connecting-ip':'127.0.0.1'},body:body||undefined})
 const result=await (path.startsWith('/account/')?accounts:list).fetch(request)
 res.writeHead(result.status,{...Object.fromEntries(result.headers),'Cache-Control':'no-store'}).end(await result.text())
 }catch{res.writeHead(400).end()}
})
// FEAT-RT-259: report readiness only after binding, stop when the launcher exits.
if(process.argv.includes('--launcher')){
 process.stdin.on('end',()=>{service.close();service.closeAllConnections()})
 process.stdin.resume()
 service.once('listening',()=>console.log('Turismo7 ready'))
}
service.listen(17891,'127.0.0.1')
