// One pinned historical reference mapped to the existing disabled-by-default V2 local review job.
import {createHash} from 'node:crypto';
import {gates} from './atlas-geo-review-model-v2.mjs';
import {disabledOutcome,disabledConfig,planGeoReviewTick} from './atlas-geo-review-job-v2.mjs';
import {normalizeVhlssArtifact} from './atlas-vhlss-normalize-v1.mjs';
import {VHLSS_PACK_BASENAME,VHLSS_PACK_SHA,VHLSS_NORMALIZED_CANDIDATE_SHA} from './atlas-vhlss-reference-contract-v1.mjs';
export {VHLSS_PACK_BASENAME,VHLSS_PACK_SHA,VHLSS_NORMALIZED_CANDIDATE_SHA};
const hash=b=>createHash('sha256').update(b).digest('hex');
const check=(b,r)=>{if(!b)throw Error(r)};
const held=(reason,extra={})=>({status:'HELD',authority:'LOCAL_REVIEW_ONLY',reason,requiresHumanReview:true,actualSourceBodyVerified:false,officialPublicationChecked:false,actualTimerStarted:false,actuallyScheduled:false,allowDatabase:false,allowWrites:false,allowNetwork:false,allowForecast:false,allowODPublication:false,appliedChanges:0,rawPackReads:0,gates:{...gates},...extra});
export function buildPinnedVhlssReview(bytes){
 try{
  check(bytes instanceof Uint8Array&&bytes.byteLength>=1&&bytes.byteLength<=50000,'source-artifact-size-held');
  check(hash(bytes)===VHLSS_PACK_SHA,'source-artifact-hash-held');
  const s=JSON.parse(Buffer.from(bytes).toString('utf8'));
  const {baseline:base,candidate,review}=normalizeVhlssArtifact(s);
  check(hash(Buffer.from(JSON.stringify(candidate)+'\n','utf8'))===VHLSS_NORMALIZED_CANDIDATE_SHA,'normalized-candidate-pin-held');
  return {status:'READY_LOCAL_REVIEW_ONLY',sourcePackSha256:VHLSS_PACK_SHA,baseline:base,candidate,review};
 }catch(e){return held(typeof e.message==='string'&&/^[a-z0-9-]{1,100}$/.test(e.message)?e.message:'source-artifact-invalid')}
}
const encode=x=>Buffer.from(JSON.stringify(x)+'\n','utf8');
export function runPinnedVhlssReview({enabled=false,replay=false,atUtc=null,lastTickUtc=null}={},loadRaw){
 if(enabled===false)return {...disabledOutcome(),rawPackReads:0,sourceReferenceRows:0,actualVerifiedRows:0};
 if(enabled!==true||typeof replay!=='boolean'||typeof loadRaw!=='function')return held('explicit-local-review-required');
 let bytes;try{bytes=loadRaw()}catch{return held('local-source-input-held',{rawPackReads:1})}
 const built=buildPinnedVhlssReview(bytes);
 if(built.status!=='READY_LOCAL_REVIEW_ONLY')return {...built,rawPackReads:1};
 const baseline=encode(replay?built.candidate:built.baseline),candidate=encode(built.candidate);
 const candRef={basename:'vhlss-candidate-memory-v1.json',sha256:hash(candidate)},baseRef=replay?candRef:{basename:'vhlss-baseline-memory-v1.json',sha256:hash(baseline)};
 // Memory references are exact SHA-pinned normalized payloads, not claimed disk/official source files.
 const contents=new Map([[baseRef.basename,baseline],[candRef.basename,candidate]]);
 const config={...disabledConfig(),enabled:true,baseline:baseRef,candidate:candRef};
 const tick=planGeoReviewTick(config,atUtc,lastTickUtc,ref=>{const b=contents.get(ref.basename);if(!b||hash(b)!==ref.sha256)throw Error('memory-input-unverified');return JSON.parse(b.toString('utf8'))});
 const canShow=['READY_LOCAL_REVIEW','UNCHANGED'].includes(tick.status);
 return {...tick,rawPackReads:1,sourcePackSha256:VHLSS_PACK_SHA,normalizedBaselineSha256:baseRef.sha256,normalizedCandidateSha256:candRef.sha256,normalizedInputsAreMemoryOnly:true,sourceReferenceRows:canShow?40:0,actualVerifiedRows:0,candidate:canShow?built.candidate:null};
}
