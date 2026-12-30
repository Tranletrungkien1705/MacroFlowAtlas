// Additive V2 review cadence only, independent of frozen V1 and live Atlas scanner.
import {validateGeoReviewBundle,planGeoReview,gates} from './atlas-geo-review-model-v2.mjs';
const jobId='atlas-geo-reference-review-v2',schema='atlas.geo-review-job/v2';
const shape=(x,keys)=>x!==null&&typeof x==='object'&&!Array.isArray(x)&&Object.keys(x).length===keys.length&&keys.every(k=>Object.hasOwn(x,k));
export const localRef=x=>shape(x,['basename','sha256'])&&typeof x.basename==='string'&&/^[A-Za-z0-9][A-Za-z0-9._-]{0,99}\.json$/.test(x.basename)&&typeof x.sha256==='string'&&/^[a-f0-9]{64}$/.test(x.sha256);
const sameGates=x=>shape(x,Object.keys(gates))&&Object.keys(gates).every(k=>x[k]===false);
export const disabledConfig=()=>({schema,jobId,authority:'LOCAL_REVIEW_ONLY',enabled:false,intervalMinutes:60,baseline:null,candidate:null,gates:{...gates}});
const outcome=(status,extra={})=>({schema:'atlas.geo-review-job-outcome/v2',jobId,status,authority:'LOCAL_REVIEW_ONLY',actuallyScheduled:false,actualTimerStarted:false,network:false,actualSourceBodyVerified:false,officialPublicationChecked:false,nextCheckAtUtc:null,nextCheckIsPlan:false,localInputsRead:0,appliedChanges:0,gates:{...gates},...extra});
export const disabledOutcome=()=>outcome('DISABLED',{reason:'explicit-opt-in-required'});
const hold=(reason,extra={})=>outcome('HELD',{reason,requiresHumanReview:true,...extra});
export function parseUtc(x){
 if(typeof x!=='string'||!/^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(?:\.\d{3})?Z$/.test(x))return null;
 const n=Date.parse(x);if(!Number.isFinite(n))return null;
 const iso=new Date(n).toISOString();if(x!==iso&&x!==iso.slice(0,19)+'Z')return null;
 const year=Number(iso.slice(0,4));return year>=2000&&year<=2100?{n,iso}:null;
}
const iso=n=>new Date(n).toISOString();
const validConfig=c=>shape(c,['schema','jobId','authority','enabled','intervalMinutes','baseline','candidate','gates'])&&c.schema===schema&&c.jobId===jobId&&c.authority==='LOCAL_REVIEW_ONLY'&&typeof c.enabled==='boolean'&&Number.isInteger(c.intervalMinutes)&&c.intervalMinutes>=10&&c.intervalMinutes<=1440&&sameGates(c.gates)&&(c.enabled?localRef(c.baseline)&&(c.candidate===null||localRef(c.candidate)):c.baseline===null&&c.candidate===null);
export function planGeoReviewTick(config,atUtc,lastTickUtc,loadLocal){
 if(config===null||config===undefined)return disabledOutcome();
 if(!validConfig(config))return hold('invalid-config');
 if(!config.enabled)return outcome('DISABLED',{reason:'disabled-config'});
 const at=parseUtc(atUtc),last=lastTickUtc===null?null:parseUtc(lastTickUtc);
 if(!at||lastTickUtc!==null&&!last||last&&last.n>at.n)return hold('explicit-clock-required');
 const interval=config.intervalMinutes*60000;
 const common={tickAtUtc:at.iso,previousTickAtUtc:last?.iso??null,nextCheckAtUtc:iso(at.n+interval),nextCheckIsPlan:true};
 if(last&&at.n<last.n+interval)return outcome('NOT_DUE',{...common,nextCheckAtUtc:iso(last.n+interval),reason:'interval-not-elapsed'});
 if(typeof loadLocal!=='function')return hold('explicit-local-loader-required',common);
 let baseline,candidate,reads=0;
 const localDate=iso(at.n+7*3600000).slice(0,10);
 try{baseline=loadLocal(config.baseline);reads++}catch{return hold('baseline-unverified',{...common,localInputsRead:reads})}
 const val=validateGeoReviewBundle(baseline);
 if(val.status!=='READY_LOCAL_REVIEW'||baseline.asOf>localDate)return hold('baseline-contract-or-date',{...common,localInputsRead:reads});
 if(config.candidate===null)return outcome('HELD_NO_SOURCE',{...common,localInputsRead:reads,reason:'explicit-candidate-not-supplied',requiresHumanReview:true,baselineCounts:val.counts});
 try{if(config.baseline.basename===config.candidate.basename&&config.baseline.sha256===config.candidate.sha256)candidate=baseline;else{candidate=loadLocal(config.candidate);reads++}}catch{return hold('candidate-unverified',{...common,localInputsRead:reads})}
 if(candidate?.asOf>localDate)return hold('candidate-from-future',{...common,localInputsRead:reads});
 const review=planGeoReview(baseline,candidate);
 return review.status==='HELD'?hold(review.reason,{...common,localInputsRead:reads,review}):outcome(review.status,{...common,localInputsRead:reads,requiresHumanReview:true,review});
}
