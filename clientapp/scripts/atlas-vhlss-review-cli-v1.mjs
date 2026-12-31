// Explicit local VHLSS review CLI. No implicit collection, scheduler, file writes or host.
import {readFileSync,lstatSync,realpathSync} from 'node:fs';
import {fileURLToPath} from 'node:url';
import path from 'node:path';
import {VHLSS_PACK_BASENAME,runPinnedVhlssReview} from './atlas-vhlss-pinned-review-adapter-v1.mjs';
import {renderVhlssReviewHtml} from './atlas-vhlss-review-html-v1.mjs';
const same=(a,b)=>process.platform==='win32'?a.toLowerCase()===b.toLowerCase():a===b;
function loadRaw(){
 const base=path.resolve(fileURLToPath(new URL('./review-inputs/',import.meta.url))),di=lstatSync(base);
 if(!di.isDirectory()||di.isSymbolicLink())throw Error('unsafe directory');
 const dir=realpathSync(base),expected=path.join(realpathSync(path.dirname(base)),path.basename(base));
 if(!same(dir,expected))throw Error('directory escape');
 const f=path.join(dir,VHLSS_PACK_BASENAME),info=lstatSync(f);
 if(!info.isFile()||info.isSymbolicLink()||info.size<1||info.size>50000)throw Error('unsafe file');
 const resolved=realpathSync(f);if(!same(path.dirname(resolved),dir))throw Error('file escape');
 const b=readFileSync(resolved);if(b.length!==info.size)throw Error('size mismatch');return b;
}
const args=process.argv.slice(2),replay=args[0]==='--replay';let result,format='json';
if(!args.length)result=runPinnedVhlssReview();
else if(args.length!==7||!['--review','--replay'].includes(args[0])||args[1]!=='--at-utc'||args[3]!=='--last-tick-utc'||args[5]!=='--format'||!['json','html'].includes(args[6]))result={...runPinnedVhlssReview(),status:'HELD',reason:'explicit-local-review-and-clock-required'};
else{format=args[6];result=runPinnedVhlssReview({enabled:true,replay,atUtc:args[2],lastTickUtc:args[4]==='none'?null:args[4]},loadRaw)}
process.stdout.write((format==='html'?renderVhlssReviewHtml(result):JSON.stringify(result,null,2))+'\n');
if(result.status==='HELD')process.exitCode=1;
