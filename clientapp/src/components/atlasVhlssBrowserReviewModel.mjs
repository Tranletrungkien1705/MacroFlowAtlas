import {VHLSS_PACK_SHA,VHLSS_NORMALIZED_CANDIDATE_SHA,VHLSS_IDS,VHLSS_GROUPS,vhlssReviewDetails} from '../../scripts/atlas-vhlss-reference-contract-v1.mjs';
import {normalizeVhlssArtifact} from '../../scripts/atlas-vhlss-normalize-v1.mjs';
const held=()=>({status:'HELD',groups:[],sourceReferenceRows:0,actualVerifiedRows:0});
const bytes=x=>new TextEncoder().encode(x);
const sha=async (subtle,b)=>Array.from(new Uint8Array(await subtle.digest('SHA-256',b)),x=>x.toString(16).padStart(2,'0')).join('');
export async function loadVhlssBrowserReview(raw,subtle){
 try{
  if(typeof raw!=='string'||!subtle||typeof subtle.digest!=='function')return held();
  const input=bytes(raw);
  if(input.byteLength>50000||await sha(subtle,input)!==VHLSS_PACK_SHA)return held();
  const {candidate}=normalizeVhlssArtifact(JSON.parse(raw));
  if(await sha(subtle,bytes(JSON.stringify(candidate)+'\n'))!==VHLSS_NORMALIZED_CANDIDATE_SHA)return held();
  const groups=VHLSS_GROUPS.map(g=>({...g,cells:[]}));
  for(const row of candidate.observations){
   const indicator=candidate.indicators.find(x=>x.key===row.indicatorKey);
   const d=vhlssReviewDetails(row,indicator);
   if(!d)return held();
   const group=groups.find(g=>g.basis===d.basis&&g.condition===d.condition);
   if(!group)return held();
   group.cells.push({...d,denominator:row.denominator,sourceRef:row.sourceRef});
  }
  if(groups.some(g=>g.cells.length!==4||g.cells.some((c,i)=>c.numerator!==VHLSS_IDS[i])))return held();
  return {status:'READY_LOCAL_REVIEW_ONLY',groups,sourceReferenceRows:40,actualVerifiedRows:0,sourcePackSha256:VHLSS_PACK_SHA,normalizedCandidateSha256:VHLSS_NORMALIZED_CANDIDATE_SHA};
 }catch{return held()}
}
