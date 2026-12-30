// Explicit one-read collection adapter for a FUTURE authorized caller. No default transport, no live allowlist,
// no registration, background timer, publication or DB. Test with injected synthetic GET only.
import {createHash} from 'node:crypto';
import {validateGeoReviewBundle,planGeoReview,gates} from './atlas-geo-review-model-v2.mjs';
import {parseUtc} from './atlas-geo-review-job-v2.mjs';
export const productionCollectionAllowlist=Object.freeze([]);
const result=(status,extra={})=>({schema:'atlas.geo-collection-review/v2',status,authority:'LOCAL_CANDIDATE_REVIEW_ONLY',actualScheduled:false,networkRunVerified:false,transportMode:'DEPENDENCY_INJECTED_NOT_PROVEN_NETWORK',transportInvoked:false,sourceBodyHash:null,appliedChanges:0,automaticPublication:false,nextCheckAtUtc:null,nextCheckIsPlan:false,gates:{...gates},...extra});
const held=(reason,extra={})=>result('HELD',{reason,requiresHumanReview:true,...extra});
const shape=(x,keys)=>x!==null&&typeof x==='object'&&!Array.isArray(x)&&Object.keys(x).length===keys.length&&keys.every(k=>Object.hasOwn(x,k));
const sha=x=>typeof x==='string'&&/^[a-f0-9]{64}$/.test(x);
const iso=n=>new Date(n).toISOString();
const actualUrl=s=>{try{const u=new URL(s);if(u.protocol!=='https:'||u.username||u.password||u.port)return null;u.hash='';return u.href}catch{return null}};
const contentTypes=new Set(['application/json','text/csv','text/html','application/pdf','application/vnd.openxmlformats-officedocument.spreadsheetml.sheet']);
const validRule=(r,s)=>shape(r,['sourceKey','requestUrl','rightsBasisSha256','rightsStatus','acceptedContentTypes','maxBytes','timeoutMs','cadenceMinutes','parserId'])&&r.sourceKey===s.key&&actualUrl(r.requestUrl)===r.requestUrl&&actualUrl(s.url)===r.requestUrl&&r.rightsStatus==='EXPLICIT_PUBLIC_GET_APPROVED'&&sha(r.rightsBasisSha256)&&Array.isArray(r.acceptedContentTypes)&&r.acceptedContentTypes.length>=1&&r.acceptedContentTypes.length<=3&&r.acceptedContentTypes.every(x=>contentTypes.has(x))&&Number.isInteger(r.maxBytes)&&r.maxBytes>=1&&r.maxBytes<=16_000_000&&Number.isInteger(r.timeoutMs)&&r.timeoutMs>=100&&r.timeoutMs<=15000&&Number.isInteger(r.cadenceMinutes)&&r.cadenceMinutes>=60&&r.cadenceMinutes<=10080&&typeof r.parserId==='string'&&/^[A-Za-z0-9._-]{1,100}$/.test(r.parserId);
const rulesFor=(allow,s)=>Array.isArray(allow)?allow.filter(x=>x?.sourceKey===s.key):[];
async function boundedBytes(response,maxBytes,signal){
 const length=response.headers.get('content-length');
 if(length!==null&&(!/^[0-9]+$/.test(length)||Number(length)>maxBytes))throw Error('declared-size');
 if(!response.body?.getReader)throw Error('bounded-stream-required');
 const reader=response.body.getReader(),parts=[];let size=0,done=false;
 try{
   for(;;){if(signal.aborted)throw Error('deadline');const next=await reader.read();if(signal.aborted)throw Error('deadline');if(next.done){done=true;break}if(!(next.value instanceof Uint8Array))throw Error('byte-stream');size+=next.value.byteLength;if(size>maxBytes)throw Error('byte-limit');parts.push(Buffer.from(next.value))}
 }finally{if(!done)try{await reader.cancel()}catch{}reader.releaseLock()}
 if(size<1||length!==null&&size!==Number(length))throw Error('empty-or-size-mismatch');
 return Buffer.concat(parts,size);
}
const tokenSet=(arr,key)=>new Set(arr.map(x=>x[key]));
function newSourceBound(previous,candidate,source,bodySha,requestUrl){
 const old=tokenSet(previous.sources,'key'),added=candidate.sources.filter(x=>!old.has(x.key));
 if(added.length!==1)return false;
 const next=added[0];
 if(next.family!==source.family||next.role!==source.role||next.bodySha256!==bodySha||actualUrl(next.url)!==requestUrl)return false;
 for(const [name,id,linked] of [
    ['geographies','key',x=>x.sourceKeys.includes(next.key)],['industries','key',x=>x.sourceKey===next.key],
    ['indicators','key',x=>x.definitionSourceKey===next.key],['boundaryCases','key',x=>x.sourceKey===next.key],
    ['observations','id',x=>x.sourceKey===next.key]
 ]){const known=tokenSet(previous[name],id);if(candidate[name].some(x=>!known.has(x[id])&&!linked(x)))return false;}
 return true;
}
export async function reviewOneSource({bundle,sourceKey,atUtc,lastAttemptUtc},deps={}){
 let baseline;try{baseline=structuredClone(bundle)}catch{return held('bundle-unverified')}
 const validated=validateGeoReviewBundle(baseline);if(validated.status!=='READY_LOCAL_REVIEW')return held('bundle-unverified');
 const source=baseline.sources.find(s=>s.key===sourceKey);
 if(!source)return held('source-not-registered');
 // Allowlist comes only from explicitly provisioned trusted host configuration, never a user URL or remote response.
 // This module itself provisions ZERO real entries. Synthetic fixture adds its own local mock.
 const allow=deps.trustedAllowlist??productionCollectionAllowlist,matching=rulesFor(allow,source);
 if(matching.length!==1||!validRule(matching[0],source))return held('source-get-rights-or-exact-target-not-authorized');
 const rule=structuredClone(matching[0]),at=parseUtc(atUtc),last=lastAttemptUtc===null?null:parseUtc(lastAttemptUtc);
 if(!at||lastAttemptUtc!==null&&!last||last&&last.n>at.n)return held('explicit-source-cadence-clock-required');
 const cadence=rule.cadenceMinutes*60000,common={sourceKey,requestAtUtc:at.iso,nextCheckAtUtc:iso(at.n+cadence),nextCheckIsPlan:true};
 if(last&&at.n<last.n+cadence)return result('NOT_DUE',{...common,nextCheckAtUtc:iso(last.n+cadence),reason:'source-cadence-not-elapsed'});
 if(typeof deps.get!=='function'||typeof deps.parseCandidate!=='function'||deps.parserId!==rule.parserId)return held('explicit-trusted-get-and-parser-required',common);
 const controller=new AbortController();let timer;
 const timeout=new Promise((_,reject)=>{timer=setTimeout(()=>{controller.abort();reject(Error('deadline'))},rule.timeoutMs)});
 let invoked=false,bodySha=null;
 try{
   const work=(async()=>{
     invoked=true;
     const response=await deps.get(rule.requestUrl,{method:'GET',redirect:'error',credentials:'omit',cache:'no-store',referrerPolicy:'no-referrer',signal:controller.signal,headers:{Accept:rule.acceptedContentTypes.join(', ')}});
     if(controller.signal.aborted)return held('source-timeout',{...common,transportInvoked:true});
     if(!response||response.url!==rule.requestUrl||response.redirected!==false||!response.headers?.get)return held('transport-target-or-redirect-unverified',{...common,transportInvoked:true});
     if(response.status!==200){
       const retry=response.headers.get('retry-after'),seconds=typeof retry==='string'&&/^\d{1,6}$/.test(retry)?Math.min(Number(retry),604800):0;
       return held('source-unavailable-no-retry',{...common,transportInvoked:true,sourceHttpStatus:Number.isInteger(response.status)?response.status:null,nextCheckAtUtc:iso(at.n+Math.max(cadence,seconds*1000))});
     }
     const type=(response.headers.get('content-type')||'').split(';')[0].trim().toLowerCase();
     if(!rule.acceptedContentTypes.includes(type))return held('source-content-type-held',{...common,transportInvoked:true});
     const bytes=await boundedBytes(response,rule.maxBytes,controller.signal);if(controller.signal.aborted)return held('source-timeout',{...common,transportInvoked:true});
     bodySha=createHash('sha256').update(bytes).digest('hex');
     if(source.bodySha256===bodySha)return result('UNCHANGED',{...common,transportInvoked:true,sourceBodyHash:bodySha,reason:'same-pinned-body-no-parser-or-write'});
     const candidate=await deps.parseCandidate({source:structuredClone(source),contentType:type,bodySha256:bodySha,bytes:Buffer.from(bytes),baseline:structuredClone(baseline),signal:controller.signal,parserId:rule.parserId});
     if(controller.signal.aborted)return held('source-timeout',{...common,transportInvoked:true});
     const review=planGeoReview(baseline,candidate);
     if(review.status!=='READY_LOCAL_REVIEW'||!newSourceBound(baseline,candidate,source,bodySha,rule.requestUrl))return held('typed-candidate-or-source-binding-held',{...common,transportInvoked:true,sourceBodyHash:bodySha,review});
     return result('READY_LOCAL_REVIEW',{...common,transportInvoked:true,sourceBodyHash:bodySha,requiresHumanReview:true,review,candidate});
   })();
   return await Promise.race([work,timeout]);
 }catch{return held(controller.signal.aborted?'source-timeout':'source-unavailable-or-size-held',{...common,transportInvoked:invoked,sourceBodyHash:bodySha})}
 finally{clearTimeout(timer);controller.abort();}
}
