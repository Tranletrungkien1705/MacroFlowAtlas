// Standalone explicit hash-pinned local inputs only; no timer, network, DB, or writes.
import {readFileSync,lstatSync,realpathSync} from 'node:fs';
import {createHash} from 'node:crypto';
import {fileURLToPath} from 'node:url';
import path from 'node:path';
import {disabledOutcome,localRef,planGeoReviewTick} from './atlas-geo-review-job-v2.mjs';
const same=(a,b)=>process.platform==='win32'?a.toLowerCase()===b.toLowerCase():a===b;
function read(ref,maxBytes){
 if(!localRef(ref))throw Error('exact ref required');
 const base=path.resolve(fileURLToPath(new URL('./review-inputs/',import.meta.url))),d=lstatSync(base);
 if(!d.isDirectory()||d.isSymbolicLink())throw Error('unsafe directory');
 const dir=realpathSync(base),expected=path.join(realpathSync(path.dirname(base)),path.basename(base));
 if(!same(dir,expected))throw Error('directory escape');
 const f=path.join(dir,ref.basename),info=lstatSync(f);
 if(info.isSymbolicLink()||!info.isFile()||info.size<1||info.size>maxBytes)throw Error('unsafe file');
 const resolved=realpathSync(f);if(!same(path.dirname(resolved),dir))throw Error('file escape');
 const bytes=readFileSync(resolved);
 if(bytes.length!==info.size||createHash('sha256').update(bytes).digest('hex')!==ref.sha256)throw Error('content hash mismatch');
 return JSON.parse(bytes.toString('utf8'));
}
const args=process.argv.slice(2),held=reason=>({...disabledOutcome(),status:'HELD',reason,requiresHumanReview:true});
let result;
if(!args.length)result=disabledOutcome();
else if(args.length!==8||args[0]!=='--job'||args[2]!=='--job-sha256'||args[4]!=='--at-utc'||args[6]!=='--last-tick-utc')result=held('explicit-local-config-and-clock-required');
else try{
 const config=read({basename:args[1],sha256:args[3]},64000);
 result=planGeoReviewTick(config,args[5],args[7]==='none'?null:args[7],ref=>read(ref,16_000_000));
}catch{result=held('local-input-unverified')}
process.stdout.write(JSON.stringify(result,null,2)+'\n');
if(result.status==='HELD')process.exitCode=1;
