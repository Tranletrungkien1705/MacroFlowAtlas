// Metadata discovery only; no production GET, article retrieval, data ingestion or scheduler.
import {createHash} from 'node:crypto';
import {gates} from './atlas-geo-review-model-v2.mjs';
import {parseUtc} from './atlas-geo-review-job-v2.mjs';
export const NSO_CATALOG_URL='https://www.nso.gov.vn/lao-dong/thong-cao-bao-chi/';
export const NSO_SOURCE_ID='nso-vn-labour-press-catalogue';
export const NSO_LOCAL_METADATA_BASENAME='atlas-nso-labour-catalog-metadata-20261231.json';
export const NSO_LOCAL_METADATA_SHA='87c732d3904cfff172d6fc81f3831ea6d8fa39ea80d6534296e661cdffaecaad';
export const NSO_DISCOVERY_PRODUCTION_ALLOWLIST=Object.freeze([]);
const schema='atlas.nso-labour-catalog-metadata/v1',publisher='Cục Thống kê - Bộ Tài chính';
const rights=Object.freeze({"decision":"963/QĐ-CTK 25/12/2026","decisionUrl":"https://www.nso.gov.vn/wp-content/uploads/2026/12/QD-ban-hanh-quy-che-pho-bien-cung-cap-TTTK_F.pdf","statisticalLawUrl":"https://congbaocdn.chinhphu.vn/180507251028987904/2026/3/31/469122-1774862188_v1_1774919264_signed.pdf#page=30","basis":"Published statistic source attribution and accurate metadata only; not a database transfer or automated collection permission.","automationStatus":"HOLD_ROBOTS_AND_HTML_SELECTOR_UNVERIFIED"});
const day=86400000, maxRows=5, maxBytes=524288;
const hash=b=>createHash('sha256').update(b).digest('hex'), iso=n=>new Date(n).toISOString();
const shape=(x,ks)=>x!==null&&typeof x==='object'&&!Array.isArray(x)&&Object.keys(x).length===ks.length&&ks.every(k=>Object.hasOwn(x,k));
const text=(x,max=220)=>typeof x==='string'&&x.length>=1&&x.length<=max&&x===x.trim()&&!/[\u0000-\u001f\u007f<>]/u.test(x);
const validDate=x=>typeof x==='string'&&/^\d{4}-\d{2}-\d{2}$/.test(x)&&parseUtc(x+'T00:00:00Z')!==null;
const articleURL=x=>{try{const u=new URL(x);return u.href===x&&u.origin==='https://www.nso.gov.vn'&&!u.username&&!u.password&&!u.port&&!u.hash&&!u.search&&/^\/(?:tin-tuc-thong-ke|du-lieu-va-so-lieu-thong-ke|bai-top)\/20\d{2}\/(?:0[1-9]|1[0-2])\/[a-z0-9][a-z0-9-]{0,349}\/$/.test(u.pathname)}catch{return false}};
const metadataKey=r=>hash(JSON.stringify([r.url,r.title,r.postedDate,r.sourcePeriodLabel,r.nextPublicationLabel])+'\n');
const result=(status,extra={})=>({schema:'atlas.nso-labour-discovery-outcome/v1',status,scope:'PUBLICATION_METADATA_REVIEW_ONLY',sourceId:NSO_SOURCE_ID,catalogUrl:NSO_CATALOG_URL,actuallyScheduled:false,actualTimerStarted:false,networkRunVerified:false,liveTransportPermitted:false,actualCatalogBodyVerified:false,actualArticleBodyVerified:false,articleReads:0,localInputsRead:0,transportInvoked:false,appliedChanges:0,observationRows:0,actualVerifiedRows:0,recordDeleted:0,nextCheckAtUtc:null,nextCheckIsPlan:false,gates:{...gates},...extra});
const held=(reason,extra={})=>result('HELD',{reason,requiresHumanReview:true,...extra});
export function disabledNsoDiscovery(){return result('DISABLED',{reason:'explicit-review-required'})}
function validated(s,localDate,mode){
 if(!shape(s,['schema','sourceId','catalogUrl','publisher','observedDate','scope','access','catalogBodySha256','sourceRights','rows'])||s.schema!==schema||s.sourceId!==NSO_SOURCE_ID||s.catalogUrl!==NSO_CATALOG_URL||s.publisher!==publisher||s.scope!=='FIRST_PUBLIC_CATALOGUE_PAGE_ONLY'||s.catalogBodySha256!==null||s.access!==mode||!validDate(s.observedDate)||s.observedDate>localDate||!shape(s.sourceRights,Object.keys(rights))||Object.keys(rights).some(k=>s.sourceRights[k]!==rights[k])||!Array.isArray(s.rows)||s.rows.length<1||s.rows.length>maxRows)return null;
 const seen=new Set(),rows=[];
 for(const r of s.rows){
  if(!shape(r,['url','title','postedDate','sourcePeriodLabel','nextPublicationLabel'])||!articleURL(r.url)||seen.has(r.url)||!text(r.title)||!validDate(r.postedDate)||r.postedDate>s.observedDate||!(r.sourcePeriodLabel===null||text(r.sourcePeriodLabel,50))||!(r.nextPublicationLabel===null||text(r.nextPublicationLabel,50)))return null;
  seen.add(r.url);rows.push({...r,publisher,catalogUrl:NSO_CATALOG_URL,metadataVersionSha256:metadataKey(r),documentVersionSha256:null,status:'DISCOVERED_REVIEW_ONLY'});
 }
 return rows.sort((a,b)=>a.url.localeCompare(b.url,'en'));
}
function compare(previous,next){
 const old=new Map(previous.map(x=>[x.url,x])),current=new Map(next.map(x=>[x.url,x])),records=[];
 for(const row of next){const prior=old.get(row.url);records.push({change:!prior?'NEW_METADATA_CANDIDATE':prior.metadataVersionSha256===row.metadataVersionSha256?'UNCHANGED':'METADATA_REVISION_REVIEW',current:row,previous:prior??null})}
 for(const row of previous)if(!current.has(row.url))records.push({change:'OUT_OF_CURRENT_FIRST_PAGE_WINDOW',current:null,previous:row});
 const count=change=>records.filter(x=>x.change===change).length;
 return {records,counts:{new:count('NEW_METADATA_CANDIDATE'),revision:count('METADATA_REVISION_REVIEW'),unchanged:count('UNCHANGED'),outOfWindow:count('OUT_OF_CURRENT_FIRST_PAGE_WINDOW')}};
}
function clock(atUtc,lastAttemptUtc){
 const at=parseUtc(atUtc),last=lastAttemptUtc===null?null:parseUtc(lastAttemptUtc);
 if(!at||lastAttemptUtc!==null&&!last||last&&last.n>at.n)return null;
 return {at,last,localDate:iso(at.n+7*3600000).slice(0,10),common:{checkedAtUtc:at.iso,previousAttemptUtc:last?.iso??null,nextCheckAtUtc:iso((last&&at.n<last.n+day?last.n:at.n)+day),nextCheckIsPlan:true}};
}
function reviewSnapshots(previous,candidate,cl,mode,extra={}){
 const next=validated(candidate,cl.localDate,mode),old=previous===null?[]:validated(previous,cl.localDate,mode);
 if(!next||!old||previous&&previous.observedDate>candidate.observedDate)return held('invalid-catalog-metadata-or-observed-date',{...cl.common,...extra});
 const delta=compare(old,next),changed=delta.counts.new+delta.counts.revision+delta.counts.outOfWindow;
 return result(changed?'READY_REVIEW':'UNCHANGED',{...cl.common,...extra,requiresHumanReview:changed>0,observedDate:candidate.observedDate,metadataRows:next.length,metadataSetSha256:hash(JSON.stringify(next.map(r=>[r.url,r.metadataVersionSha256]))+'\n'),...delta});
}
export function readPinnedMetadata(bytes){
 if(!(bytes instanceof Uint8Array)||bytes.byteLength<1||bytes.byteLength>maxBytes||hash(bytes)!==NSO_LOCAL_METADATA_SHA)throw Error('pinned-metadata-hash-held');
 return JSON.parse(new TextDecoder('utf-8',{fatal:true}).decode(bytes));
}
export function runNsoLocalDiscovery({enabled=false,replay=false,atUtc=null,lastAttemptUtc=null}={},loadRaw){
 if(enabled===false)return disabledNsoDiscovery();
 if(enabled!==true||typeof replay!=='boolean')return held('explicit-review-required');
 const cl=clock(atUtc,lastAttemptUtc);if(!cl)return held('invalid-explicit-clock');
 if(cl.last&&cl.at.n<cl.last.n+day)return result('NOT_DUE',cl.common);
 if(typeof loadRaw!=='function')return held('pinned-local-loader-required',cl.common);
 let data;try{data=readPinnedMetadata(loadRaw())}catch{return held('local-metadata-pin-held',{...cl.common,localInputsRead:1})}
 return reviewSnapshots(replay?data:null,data,cl,'PUBLIC_RENDERED_METADATA_REFERENCE',{localInputsRead:1,sourceMetadataFileSha256:NSO_LOCAL_METADATA_SHA,transportMode:'LOCAL_PINNED_METADATA_ONLY'});
}
// The test-only transport does not include a production parser or live allowlist.
// It exercises HTTP contract checks using explicitly synthetic injected responses.
async function bounded(response,limit,signal){
 const length=response.headers.get('content-length');
 if(length!==null&&(!/^\d+$/.test(length)||Number(length)>limit))throw Error('size');
 if(!response.body?.getReader)throw Error('stream');
 const reader=response.body.getReader(),parts=[];let size=0,done=false;
 try{for(;;){const item=await reader.read();if(signal.aborted)throw Error('deadline');if(item.done){done=true;break}if(!(item.value instanceof Uint8Array))throw Error('bytes');size+=item.value.byteLength;if(size>limit)throw Error('size');parts.push(Buffer.from(item.value))}}
 finally{if(!done)try{await reader.cancel()}catch{}reader.releaseLock()}
 if(!size||length!==null&&size!==Number(length))throw Error('size');
 return Buffer.concat(parts,size);
}
export async function reviewInjectedNsoCatalogue({enabled=false,mode='PRODUCTION',atUtc=null,lastAttemptUtc=null,previous=null},deps={}){
 if(enabled===false)return disabledNsoDiscovery();
 if(enabled!==true||mode!=='SYNTHETIC_FIXTURE'||deps.transportKind!=='INJECTED_SYNTHETIC_NO_NETWORK'||typeof deps.get!=='function')return held('live-catalogue-transport-held-robots-selector-unverified');
 const cl=clock(atUtc,lastAttemptUtc);if(!cl)return held('invalid-explicit-clock');
 if(cl.last&&cl.at.n<cl.last.n+day)return result('NOT_DUE',cl.common);
 const transportMode='INJECTED_SYNTHETIC_ONLY',controller=new AbortController();
 const timeoutMs=deps.timeoutMs??8000;if(!Number.isInteger(timeoutMs)||timeoutMs<100||timeoutMs>8000)return held('invalid-synthetic-timeout',cl.common);
 const limit=deps.maxBytes??maxBytes;if(!Number.isInteger(limit)||limit<1||limit>maxBytes)return held('invalid-synthetic-max-bytes',cl.common);
 let invoked=false,timer;
 try{
  const deadline=new Promise((_,reject)=>{timer=setTimeout(()=>{controller.abort();reject(Error('deadline'))},timeoutMs)});
  const work=(async()=>{
   invoked=true;
   // Fixed reserved synthetic target, never the actual official host from this test-only seam.
   const url='https://atlas-nso-catalog-fixture.invalid/lao-dong/thong-cao-bao-chi/';
   const response=await deps.get(url,{method:'GET',redirect:'error',credentials:'omit',cache:'no-store',referrerPolicy:'no-referrer',signal:controller.signal,headers:{Accept:'application/json'}});
   const base={...cl.common,transportInvoked:true,transportMode};
   if(controller.signal.aborted)return held('synthetic-timeout',base);
   if(!response||response.url!==url||response.redirected!==false||!response.headers?.get)return held('synthetic-redirect-or-target-held',base);
   if(response.status!==200){const retry=response.headers.get('retry-after'),seconds=typeof retry==='string'&&/^\d{1,6}$/.test(retry)?Math.min(Number(retry),604800):0;return held('synthetic-unavailable-no-retry',{...base,httpStatus:Number.isInteger(response.status)?response.status:null,nextCheckAtUtc:iso(cl.at.n+Math.max(day,seconds*1000))})}
   if((response.headers.get('content-type')||'').split(';')[0].trim().toLowerCase()!=='application/json')return held('synthetic-content-type-held',base);
   const bytes=await bounded(response,limit,controller.signal);if(controller.signal.aborted)return held('synthetic-timeout',base);
   const candidate=JSON.parse(new TextDecoder('utf-8',{fatal:true}).decode(bytes));
   return reviewSnapshots(previous,candidate,cl,'SYNTHETIC_METADATA_FIXTURE',{...base,syntheticResponseSha256:hash(bytes)});
  })();
  return await Promise.race([work,deadline]);
 }catch{return held(controller.signal.aborted?'synthetic-timeout':'synthetic-body-or-transport-held',{...cl.common,transportInvoked:invoked,transportMode})}
 finally{clearTimeout(timer);controller.abort()}
}
