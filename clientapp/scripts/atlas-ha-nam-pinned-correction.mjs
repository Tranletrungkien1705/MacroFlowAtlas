// Exact pinned Hà Nam/Duy Tiên evidence correction, separate from frozen v2.
// A superseding reference review is not an additive accepted replacement; no trusted indexed-code join.
import {createHash} from 'node:crypto';
import {geoKey,sourceKey,boundaryKey,validateGeoReviewBundle,planGeoReview,resolveExactGeography,gates} from './atlas-geo-review-model-v2.mjs';
export const pins=Object.freeze({baseline:'d1bec90f8810afd1be1774d86d160da226cc1ddca652bbd0feee9cc15a2fda65',haNam:'8cbb90538f0bba5ac289fe4f772680e54fe1d9b7112193ce3dbb1b8ca3c6eafc'});
const fail=(b,r)=>{if(!b)throw Error(r)};
const eq=(a,b)=>JSON.stringify(a)===JSON.stringify(b);
const txt=(s,max=500)=>typeof s==='string'&&s.trim()===s&&s.length>0&&s.length<=max&&!/[\u0000-\u001f\u007f]/.test(s);
const held=reason=>({status:'HELD',reason,authority:'LOCAL_REVIEW_ONLY',actualVerifiedRows:0,codeJoinAllowed:false,allowNetwork:false,allowDatabase:false,allowWrites:false,allowForecast:false,allowODPublication:false,appliedChanges:0,gates:{...gates}});
function read(bytes,expected){fail(bytes instanceof Uint8Array&&bytes.byteLength>0&&bytes.byteLength<=2_000_000,'local-artifact-size');fail(createHash('sha256').update(bytes).digest('hex')===expected,'local-artifact-hash-mismatch');return JSON.parse(Buffer.from(bytes).toString('utf8'));}
function packSources(a){
 fail(eq(a.sourceColumns,['id','issuer','title','url','documentDate','anchor','accessStatus'])&&a.sources.length===20,'source-registry-shape');
 const sources=new Map();
 for(const s of a.sources){fail(Array.isArray(s)&&s.length===7&&/^S\d+$/.test(s[0])&&!sources.has(s[0])&&s[3].startsWith('https://')&&txt(s[1],240)&&txt(s[2],400)&&txt(s[5],800)&&txt(s[6],100),'source-registry-entry');sources.set(s[0],s)}
 fail(sources.get('S1')[6]==='direct_table'&&sources.get('S2')[6]==='signed_pages'&&sources.get('S3')[6]==='indexed_hold'&&sources.get('S5')[6]==='signed_pages'&&sources.get('S6')[6]==='official_text_discrepancy'&&sources.get('S7')[6]==='signed_pages','source-status-correction');
 return sources;
}
export function reviewHaNamCorrection({baseline,haNam}){
 try{
  const base=read(baseline,pins.baseline),a=read(haNam,pins.haNam);
  fail(validateGeoReviewBundle(base).status==='READY_LOCAL_REVIEW'&&base.mode==='METADATA_REFERENCE','baseline-v2-held');
  fail(a.schema==='vn-local-geography-evidence.v1'&&a.generatedOn==='2026-12-30'&&Object.entries(a.gates).every(([k,v])=>k==='actualAppCountIncrement'?v===0:v===false),'source-activation-gates');
  const sourceMap=packSources(a),g=a.geography;
  fail(eq(g.rowColumns,['code','type','name'])&&g.old2016.length===18&&g.old2020.length===4&&g.new2025.length===7&&g.oldUnits2025.length===18&&g.edges.length===23,'geo-source-cardinality');
  fail(eq(g.transitionDates,{provinceLegalEffective:'2025-06-12',wardLegalEffective:'2025-06-16',newAuthoritiesOperate:'2025-07-01',newDirectoryEffective:'2025-07-01'})&&g.signedConflict.clause===102&&g.signedConflict.signedOldEntity==='xã Tiên Sơn'&&g.signedConflict.officialHtmlOldEntity==='phường Tiên Sơn','legal-date-or-signed-conflict');
  const oldEdition='NSO-2016-H349-T35-SNAPSHOT',indexedEdition='TCTK-120-2020',currentEdition='QD19-2025-07-01';
  const oldRoots=base.geographies.filter(x=>x.edition===oldEdition||x.edition===indexedEdition);
  const oldProvince=oldRoots.find(x=>x.edition===oldEdition&&x.level==='province'&&x.code==='35');
  const oldIndexed=oldRoots.find(x=>x.edition===indexedEdition&&x.level==='commune'&&x.code==='13330');
  fail(oldProvince&&oldIndexed,'expected-frozen-correction-anchor');
  const corrected=structuredClone(base);corrected.bundleVersion='20261230-HaNam-corrected-reference-supersession-review';
  const removed=new Set(oldRoots.filter(x=>x.key!==oldProvince.key).map(x=>x.key));
  corrected.geographies=corrected.geographies.filter(x=>!removed.has(x.key));
  const removedBoundary=corrected.boundaryCases.filter(x=>[...x.fromKeys,...x.toKeys].some(k=>removed.has(k))).map(x=>x.key);
  corrected.boundaryCases=corrected.boundaryCases.filter(x=>!removedBoundary.includes(x.key));
  // Keep original source evidence; only superseding reference view excludes indexed authority keys.
  const nso=corrected.sources.find(x=>x.url===sourceMap.get('S1')[3]),nq=corrected.sources.find(x=>x.url===sourceMap.get('S5')[3]),qd=corrected.sources.find(x=>x.url.startsWith(sourceMap.get('S7')[3].split('#')[0]));
  fail(nso&&nq&&qd,'same-official-source-identity');
  const district={edition:oldEdition,level:'district',unitType:'district',code:'349',label:'Huyện Duy Tiên',parentKey:oldProvince.key,validFrom:null,validToExclusive:null,validityBasis:'SOURCE_SNAPSHOT_ONLY',observedPeriod:'2016',sourceKeys:[nso.key],sourceRef:'S1 Census 2016 direct directory H=349,T=35; date start/end of legal interval unproven.'};
  district.key=geoKey(district);corrected.geographies.push(district);
  const seen=new Set();
  for(const r of g.old2016){
   fail(Array.isArray(r)&&r.length===3&&/^\d{5}$/.test(r[0])&&!seen.has(r[0])&&['xã','thị trấn'].includes(r[1])&&txt(r[2],120),'old2016-direct-code-row');
   seen.add(r[0]);
   const node={edition:oldEdition,level:'commune',unitType:r[1]==='xã'?'commune':'township',code:r[0],label:(r[1]==='xã'?'Xã ':'Thị trấn ')+r[2],parentKey:district.key,validFrom:null,validToExclusive:null,validityBasis:'SOURCE_SNAPSHOT_ONLY',observedPeriod:'2016',sourceKeys:[nso.key],sourceRef:'S1 direct Census2016 directory province35/district349, '+r[0]+'; snapshot, no continuity or period join.'};
   node.key=geoKey(node);corrected.geographies.push(node);
  }
  fail(g.old2016.some(r=>eq(r,['13330','xã','Châu Giang'])),'old-direct-chau-giang-code');
  // S3 indexed codes are preserved as unresolved code candidates, NEVER registered geography keys.
  const indexed2020=g.old2020.map(r=>{fail(Array.isArray(r)&&r.length===3&&/^\d{5}$/.test(r[0])&&r[1]==='phường'&&txt(r[2],120),'indexed-code-candidate');return{codeCandidate:r[0],type:r[1],name:r[2],geoKey:null,identityStatus:'INDEXED_CODE_HOLD',legalEntitySource:'S2 signed legal type/date',codeSource:'S3 indexed; raw page unavailable',validityNote:'Legal change 01/01/2020, code not independently verified. No join or code continuity.'}});
  fail(indexed2020.some(x=>x.codeCandidate==='13330'&&x.name==='Châu Giang'),'indexed-chau-giang-candidate');
  const currentProvince=corrected.geographies.find(x=>x.edition===currentEdition&&x.level==='province'&&x.code==='37');
  fail(currentProvince,'current-ninh-binh-parent');
  const newByCode=new Map(),priorCurrent=new Map(corrected.geographies.map(x=>[x.key,x]));
  for(const r of g.new2025){
   fail(Array.isArray(r)&&r.length===4&&/^\d{5}$/.test(r[0])&&!newByCode.has(r[0])&&r[1]==='phường'&&txt(r[2],120)&&[98,99,100,101,102,109,112].includes(r[3]),'new-qd19-ward-code');
   const node={edition:currentEdition,level:'commune',unitType:'ward',code:r[0],label:'Phường '+r[2],parentKey:currentProvince.key,validFrom:'2025-07-01',validToExclusive:null,validityBasis:'OPERATIONAL_INTERVAL',observedPeriod:null,sourceKeys:[nq.key,qd.key],sourceRef:'S5 NQ1674 Điều 1.'+r[3]+', signed pages; S7 QĐ19 PDF59 current register from 01/07/2025; no legal predecessor metric allocation.'};node.key=geoKey(node);
   if(priorCurrent.has(node.key)){const prior=priorCurrent.get(node.key);fail(prior.label===node.label&&prior.parentKey===currentProvince.key&&prior.unitType===node.unitType,'current-prior-identity-conflict')}
   else corrected.geographies.push(node);
   newByCode.set(r[0],{key:node.key,clause:r[3]});
  }
  const oldLabels=new Map();
  for(const r of g.oldUnits2025){
   fail(Array.isArray(r)&&r.length===4&&txt(r[0],120)&&!oldLabels.has(r[0])&&['xã','phường'].includes(r[1])&&(r[2]===null||r[2]==='349')&&(r[3]===null||/^\d{5}$/.test(r[3])),'premerger-label-row');
   oldLabels.set(r[0],{name:r[0],type:r[1],districtCodeCandidate:r[2],indexedCodeCandidate:r[3],geoKey:null,identityStatus:'SOURCE_LABEL_ONLY'});
  }
  fail(oldLabels.get('Tiên Sơn')?.type==='xã'&&oldLabels.get('Mộc Hoàn')?.indexedCodeCandidate===null,'signed-and-unresolved-name');
  const links=[],targetGroups=new Map(),splitNames=new Set(),pairSet=new Set();
  for(const r of g.edges){
   fail(Array.isArray(r)&&r.length===4&&oldLabels.has(r[0])&&newByCode.has(r[1])&&newByCode.get(r[1]).clause===r[2]&&txt(r[3],80),'territorial-link-target');
   const predecessor=oldLabels.get(r[0]),target=newByCode.get(r[1]),key=JSON.stringify(r);fail(!pairSet.has(key),'duplicate-territorial-link');pairSet.add(key);
   if(r[3]!=='whole')splitNames.add(r[0]);
   const label=predecessor.type+' '+predecessor.name+(predecessor.districtCodeCandidate===null?' (Phủ Lý – mã lịch sử chưa xác minh)':' (Duy Tiên – mã lịch sử chỉ tham chiếu)')+' / '+r[3];
   const group=targetGroups.get(r[1])||[];group.push(label);targetGroups.set(r[1],group);
   links.push({predecessorName:predecessor.name,predecessorType:predecessor.type,predecessorKey:null,currentWardKey:target.key,clause:r[2],territorialRelation:r[3],allocation:null,weight:null,workerFlow:null});
  }
  for(const [code,labels] of targetGroups){
   const target=newByCode.get(code),b={sourceKey:nq.key,effectiveDate:'2025-07-01',fromKeys:[],toKeys:[target.key],unresolvedLabels:labels,relation:'BOUNDARY_CHANGE',complete:false,allocation:null,numericComparisonAllowed:false,sourceRef:'S5 signed NQ1674 Art1.'+target.clause+' territorial links; original old codes not verified.'};b.key=boundaryKey(b);corrected.boundaryCases.push(b);
  }
  fail(links.length===23&&targetGroups.size===7&&splitNames.size===5&&[...oldLabels.keys()].every(k=>links.some(l=>l.predecessorName===k)),'territorial-link-coverage');
  const review=validateGeoReviewBundle(corrected),nonAdditive=planGeoReview(base,corrected);
  fail(review.status==='READY_LOCAL_REVIEW'&&review.counts.numericCandidates===0&&nonAdditive.status==='HELD','correction-must-not-auto-replace');
  // Preserve published metrics EXACTLY as source candidates; no generic V2 metric mapping, no body hash, no geographic join.
  fail(eq(a.observationColumns,['id','sourceId','geoRef','period','originalMetric','statisticalType','value','unit','publishedSecondaryValue','publishedSecondaryBasis','denominatorOrLimitation','sourceStatus'])&&a.observations.length===26,'observation-compact-shape');
  const metricIds=new Set(),metrics=[];
  for(const r of a.observations){
   fail(Array.isArray(r)&&r.length===12&&txt(r[0],40)&&!metricIds.has(r[0])&&sourceMap.has(r[1])&&Object.hasOwn(a.geoRefs,r[2])&&txt(r[3],80)&&txt(r[4],200)&&txt(r[5],100)&&typeof r[6]==='number'&&Number.isFinite(r[6])&&txt(r[7],80)&&(r[8]===null||typeof r[8]==='number'&&Number.isFinite(r[8]))&&(r[9]===null||txt(r[9],100))&&(r[10]===null||txt(r[10],240))&&['indexed_hold','direct_estimate','direct_report','direct_approximate'].includes(r[11]),'metric-candidate-shape');
   metricIds.add(r[0]);const [id,sourceId,geoRef,period,originalMetric,statisticalType,value,unit,publishedSecondaryValue,publishedSecondaryBasis,denominatorOrLimitation,sourceStatus]=r;
   metrics.push({id,sourceId,sourceUrl:sourceMap.get(sourceId)[3],geoRef,period,originalMetric,statisticalType,value,unit,publishedSecondaryValue,publishedSecondaryBasis,denominatorOrLimitation,sourceStatus,reviewStatus:sourceStatus==='indexed_hold'?'INDEXED_HELD':'DIRECT_SOURCE_CANDIDATE_BODY_HASH_UNAVAILABLE',sourceGeo:a.geoRefs[geoRef],geoKey:null,industryKey:null,origin:null,destination:null,workerFlow:null,bodySha256:null});
  }
  const direct=metrics.filter(x=>x.sourceStatus!=='indexed_hold').length,indexed=metrics.length-direct;
  fail(direct===12&&indexed===14&&metrics.filter(x=>x.publishedSecondaryValue!==null).length===9&&metrics.filter(x=>x.geoRef==='new-ward-13330').every(x=>x.reviewStatus==='INDEXED_HELD')&&metrics.filter(x=>x.geoRef==='new-ward-13330').length===4,'source-status-counts');
  return {status:'SUPERSEDING_REFERENCE_REVIEW_REQUIRED',authority:'LOCAL_REVIEW_ONLY',actualVerifiedRows:0,codeJoinAllowed:false,allowNetwork:false,allowDatabase:false,allowWrites:false,allowForecast:false,allowODPublication:false,appliedChanges:0,gates:{...gates},pins:{...pins},
    correction:{reason:'Frozen original 2020 code was indexed-only, not verified. 2016 source is a snapshot without legal interval. Keep old V2 exact but do not activate as authority.',supersededGeoKeys:[...removed],supersededBoundaryKeys:removedBoundary,oldV2IndexedKey:oldIndexed.key,oldV2CodeStatus:'INDEXED_CODE_HOLD',autoReplacement:nonAdditive.status,autoReplacementReason:nonAdditive.reason,requiresExplicitHumanSupersession:true},
    correctedReference:{candidate:corrected,review,old2016DirectCodeRows:18,new2025DirectCodeRows:7,currentProvince:'37',indexed2020,oldSourceLabels:[...oldLabels.values()],territorialLinks:links,splitPredecessorCount:splitNames.size,signedConflict:g.signedConflict,earlierChanges:g.earlierChanges,transitionDates:g.transitionDates},
    sourceMetricReview:{metrics,directCandidates:direct,indexedHeld:indexed,secondaryValues:9,wardIndexedHeld:4,actualMeasuredOD:0,referenceIndicators:a.referenceIndicators,sourceRegistry:a.sources,reason:'Original source metrics and limitations only; no name/code, industry, worker-flow, cross-version or even ward numerical join.'}}
 }catch(e){return held(typeof e.message==='string'&&/^[a-z0-9-]{1,100}$/.test(e.message)?e.message:'pinned-correction-unverified')}
}
