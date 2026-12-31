// Explicit local metadata inspection only. No actual network transport or persistent scheduler.
import {readFileSync,lstatSync,realpathSync} from 'node:fs';
import {fileURLToPath} from 'node:url';
import path from 'node:path';
import {NSO_LOCAL_METADATA_BASENAME,runNsoLocalDiscovery,disabledNsoDiscovery} from './atlas-nso-labour-discovery-v1.mjs';
const same=(a,b)=>process.platform==='win32'?a.toLowerCase()===b.toLowerCase():a===b;
function loadRaw(){
 const base=path.resolve(fileURLToPath(new URL('./review-inputs/',import.meta.url))),di=lstatSync(base);
 if(!di.isDirectory()||di.isSymbolicLink())throw Error('unsafe directory');
 const dir=realpathSync(base);if(!same(dir,path.join(realpathSync(path.dirname(base)),path.basename(base))))throw Error('directory escape');
 const p=path.join(dir,NSO_LOCAL_METADATA_BASENAME),info=lstatSync(p);
 if(!info.isFile()||info.isSymbolicLink()||info.size<1||info.size>524288)throw Error('unsafe input');
 const resolved=realpathSync(p);if(!same(path.dirname(resolved),dir))throw Error('file escape');
 const b=readFileSync(resolved);if(b.length!==info.size)throw Error('size mismatch');return b;
}
const args=process.argv.slice(2);
const result=!args.length?disabledNsoDiscovery():args.length===5&&['--review','--replay'].includes(args[0])&&args[1]==='--at-utc'&&args[3]==='--last-tick-utc'?runNsoLocalDiscovery({enabled:true,replay:args[0]==='--replay',atUtc:args[2],lastAttemptUtc:args[4]==='none'?null:args[4]},loadRaw):{...disabledNsoDiscovery(),status:'HELD',reason:'explicit-local-metadata-review-only'};
process.stdout.write(JSON.stringify(result,null,2)+'\n');if(result.status==='HELD')process.exitCode=1;
