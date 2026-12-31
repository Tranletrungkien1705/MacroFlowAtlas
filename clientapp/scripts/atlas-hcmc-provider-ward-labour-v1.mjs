// Published DVVL provider-recorded locality signals, not a complete labour census, worker flows or vacancy/seekers matching.
export const HCMC_LABOUR_RAW_SHA='62fd017f92c4cd34b4d9612c829d5dfea123a330d8590785780592e2df9d3836';
export const HCMC_LABOUR_METADATA=Object.freeze({"priorEvidenceSha256":"5fcb21856e05d241ed191c918e2778000e6ae5e84cc32df63324f0a0861597fc","sourceReadMode":"Official provider publication HTML and prior directly visually transcribed published chart facts; raw body bytes not retained, direct image recheck through web tool unavailable","reuseStatus":"FACTUAL_PUBLISHED_PROVIDER_REFERENCE_ONLY; no blanket commercial, full publication, automated collection or database rights","rightsScope":"No raw article/image, personal record, job advertisements, contact or microdata; published source facts only with attribution; automated reuse and database rights unknown","classification":null,"observedUniquePeople":false,"actualOriginDestination":false,"actualNewHires":false,"actualCurrentTransition":false,"actualWorksite":false,"actualResidence":false,"actualIndustryStock":false,"reportingCompletenessVerified":false});
export const HCMC_LABOUR_SOURCES=Object.freeze([{"id":"Q1","publisher":"Trung tâm DVVL TP.HCM, Phòng Thông tin thị trường lao động","url":"https://ts1.vieclamhcm.com.vn/News/NewsDetail/90258","releaseDate":"2026-03-23","sourceAnchor":"source category list L603–604; data L33–42, L64–77,L114–138,L190","bodySha256":null,"proof":"direct primary HTML"},{"id":"Q1-DEMAND","publisher":"same Q1 report","url":"https://ts1.vieclamhcm.com.vn/uploads/news/8b6d3b4d-0afe-414d-8143-94c508a4d438.jpg","releaseDate":"2026-03-23","sourceAnchor":"10 bars; true label Xã Phước Thành despite title 10 phường","bodySha256":null,"proof":"direct primary original image visually read; text corroboration"},{"id":"Q1-SUPPLY","publisher":"same Q1 report","url":"https://ts1.vieclamhcm.com.vn/uploads/news/0b13f5aa-cee9-47d3-a147-8db257331311.jpg","releaseDate":"2026-03-23","sourceAnchor":"30 bars top10 of each of 3 economic groups; chart truncated names paired with full text L74–77 in same sequence, arithmetic verified","bodySha256":null,"proof":"direct primary original image visually read"},{"id":"YTD","publisher":"Sở Nội vụ TP.HCM, Trung tâm DVVL TP.HCM, Phòng Thông tin thị trường lao động","url":"https://ts1.vieclamhcm.com.vn/News/NewsDetail/130398","releaseDate":"2026-10-15","sourceAnchor":"list 15/10 L84–86; body rendered original jpg booklet","bodySha256":null,"proof":"direct primary report HTML and visually read pages"},{"id":"YTD5","publisher":"same YTD booklet","url":"https://ts1.vieclamhcm.com.vn/uploads/news/accdef3e-1511-41b8-b7b5-0f6caf5230ae.jpg","releaseDate":"2026-10-15","sourceAnchor":"printed p5 top10 supply ward chart","bodySha256":null,"proof":"direct original image visually read"}]);
export const HCMC_LABOUR_GEO=Object.freeze({"scheme":"VN_ADMIN_2025_QD19","effective":"2025-07-01","level":"commune","provinceCode":"79","provinceName":"Thành phố Hồ Chí Minh","districtCode":null,"officialDirectory":"https://datafiles.chinhphu.vn/cpp/files/vbpq/2025/7/19ttg.signed.pdf","directoryPrintedPages":[109,110,111,112,113,114,115],"directoryBodySha256":null,"coverage":"39 locality codes observed in selected provider reports only; not complete city directory (168 current units); omission does not imply zero; no historic recast or old district mapping"});
export const HCMC_LABOUR_SERIES=Object.freeze([{"key":"q1-demand","period":"Q1_SOURCE_REPORTED_2026","nominalStart":"2026-01-01","nominalEnd":"2026-03-31","publishedDate":"2026-03-23","observedCutoff":null,"metric":"REPORTED_ADVERTISED_VACANT_POSITIONS","unit":"positions","geoRole":"provider-reported demand geography; workplace/residence not independently established","sourceReportId":"Q1","sourceChartId":"Q1-DEMAND","scope":"10 localities shown by source; provider top demand, not complete city","count":10,"reportedShareDenominator":82762,"reportedShareBasis":"all vacancy positions collected by provider in same reported Q1; not citywide actual total","groups":["top10-demand"]},{"key":"q1-supply","period":"Q1_SOURCE_REPORTED_2026","nominalStart":"2026-01-01","nominalEnd":"2026-03-31","publishedDate":"2026-03-23","observedCutoff":null,"metric":"REPORTED_PERSONS_SEEKING_WORK","unit":"persons_reported","geoRole":"provider-reported supply geography; residence/workplace and unique persons not independently established","sourceReportId":"Q1","sourceChartId":"Q1-SUPPLY","scope":"three provider-defined economic-area groups, ten localities each; not administrative areas or complete partition","count":30,"reportedShareDenominator":null,"reportedShareBasis":null,"groups":["urban","industry","sea"]},{"key":"ytd-supply","period":"YTD9M_SOURCE_REPORTED_2026","nominalStart":"2026-01-01","nominalEnd":"2026-09-30","publishedDate":"2026-10-15","observedCutoff":null,"metric":"REPORTED_PERSONS_SEEKING_WORK","unit":"persons_reported","geoRole":"provider-reported supply geography; residence/workplace and unique persons not independently established","sourceReportId":"YTD","sourceChartId":"YTD5","scope":"ten localities shown by source, not complete city; do not subtract from Q1","count":10,"reportedShareDenominator":null,"reportedShareBasis":null,"groups":["top10-supply"]}]);
const schema='atlas.hcmc-provider-ward-labour-reference/v1',geoColumns=["currentCommuneCode","exactQd19Name","unitType"],columns=["sourceObservationId","seriesKey","currentCommuneCode","sourcePlaceLabel","reportedCount","reportedSharePct","sourceGroup"];
const same=(a,b)=>JSON.stringify(a)===JSON.stringify(b);
const shape=(x,ks)=>x!==null&&typeof x==='object'&&!Array.isArray(x)&&Object.keys(x).length===ks.length&&ks.every(k=>Object.hasOwn(x,k));
const exactCode=x=>typeof x==='string'&&/^\d{5}$/.test(x);
const held=()=>({status:'HELD',series:[],rows:[],sourceRows:0,sourceLocalities:0,numericSourceCells:0,actualVerifiedRows:0});
const sourceMap=new Map(HCMC_LABOUR_SOURCES.map(s=>[s.id,s]));
const seriesMap=new Map(HCMC_LABOUR_SERIES.map(s=>[s.key,s]));
export function normalizeHcmcLabourFacts(s){
 if(!shape(s,['schema','metadata','sources','geography','series','geographyColumns','geographies','rowColumns','rows'])||s.schema!==schema||!same(s.metadata,HCMC_LABOUR_METADATA)||!same(s.sources,HCMC_LABOUR_SOURCES)||!same(s.geography,HCMC_LABOUR_GEO)||!same(s.series,HCMC_LABOUR_SERIES)||!same(s.geographyColumns,geoColumns)||!same(s.rowColumns,columns)||!Array.isArray(s.geographies)||s.geographies.length!==39||!Array.isArray(s.rows)||s.rows.length!==50)return held();
 const geos=new Map(),labels=new Set();let ward=0,commune=0;
 for(const g of s.geographies){
  if(!Array.isArray(g)||g.length!==3)return held();
  const [code,label,kind]=g,expectedPrefix=kind==='ward'?'Phường ':kind==='commune'?'Xã ':null;
  if(!exactCode(code)||typeof label!=='string'||label!==label.trim()||label.length>80||/[<>\u0000-\u001f]/u.test(label)||!expectedPrefix||!label.startsWith(expectedPrefix)||label.length===expectedPrefix.length||geos.has(code)||labels.has(label))return held();
  geos.set(code,{code,label,kind,reportLabel:label.slice(expectedPrefix.length)});labels.add(label);if(kind==='ward')ward++;else commune++;
 }
 if(ward!==33||commune!==6)return held();
 const rows=[],ids=new Set(),keys=new Set(),used=new Set(),bySeries=new Map(),byGroup=new Map();let shares=0;
 for(const x of s.rows){
  if(!Array.isArray(x)||x.length!==7)return held();
  const [id,seriesKey,code,sourceLabel,count,share,group]=x,series=seriesMap.get(seriesKey),geo=geos.get(code),key=seriesKey+':'+code;
  if(typeof id!=='string'||!/^HCM-LM-\d{3}$/.test(id)||!series||!geo||geo.reportLabel!==sourceLabel||!Number.isSafeInteger(count)||count<=0||!series.groups.includes(group)||ids.has(id)||keys.has(key))return held();
  if(seriesKey==='q1-demand'){
   if(typeof share!=='number'||!Number.isFinite(share)||share<=0||share>100||Math.abs(share*100-Math.round(share*100))>1e-8||Math.round(count*10000/series.reportedShareDenominator)!==Math.round(share*100))return held();
   shares++;
  }else if(share!==null)return held();
  ids.add(id);keys.add(key);used.add(code);bySeries.set(seriesKey,(bySeries.get(seriesKey)||0)+1);const groupKey=seriesKey+':'+group;byGroup.set(groupKey,(byGroup.get(groupKey)||0)+1);
  rows.push({id,seriesKey,code,label:geo.label,kind:geo.kind,sourceLabel,count,reportedSharePct:share,group,metric:series.metric,unit:series.unit,sourceReportUrl:sourceMap.get(series.sourceReportId).url,sourceChartUrl:sourceMap.get(series.sourceChartId).url,sourceScope:'VN_ADMIN_2025_QD19/79/2025-07-01'});
 }
 if(shares!==10||used.size!==39||ids.size!==50||HCMC_LABOUR_SERIES.some(a=>bySeries.get(a.key)!==a.count||a.groups.some(k=>byGroup.get(a.key+':'+k)!==10)))return held();
 return {status:'READY_FACTUAL_REVIEW_ONLY',series:HCMC_LABOUR_SERIES,rows,sourceRows:50,sourceLocalities:39,wardRows:ward,communeRows:commune,numericSourceCells:60,countCells:50,shareCells:10,actualVerifiedRows:0,sourceRawPayloadSha256:HCMC_LABOUR_RAW_SHA,officialBodySha256:null};
}
const sha=async(subtle,b)=>Array.from(new Uint8Array(await subtle.digest('SHA-256',b)),x=>x.toString(16).padStart(2,'0')).join('');
export async function loadPinnedHcmcLabourFacts(raw,subtle){
 try{if(typeof raw!=='string'||!subtle||typeof subtle.digest!=='function')return held();const b=new TextEncoder().encode(raw);if(b.byteLength<1||b.byteLength>50000||await sha(subtle,b)!==HCMC_LABOUR_RAW_SHA)return held();return normalizeHcmcLabourFacts(JSON.parse(raw))}catch{return held()}
}
export function selectHcmcLabourSeries(result,key){
 if(result?.status!=='READY_FACTUAL_REVIEW_ONLY'||typeof key!=='string'||!seriesMap.has(key))return null;return result.series.find(x=>x.key===key)||null;
}
export function selectHcmcLabourRow(result,key,code){
 if(!selectHcmcLabourSeries(result,key)||!exactCode(code))return null;
 const matches=result.rows.filter(r=>r.seriesKey===key&&r.code===code);return matches.length===1?matches[0]:null;
}
export function filterHcmcLabourRows(result,key,query){
 if(!selectHcmcLabourSeries(result,key)||typeof query!=='string'||query.length>80)return [];
 const q=query.trim().toLocaleLowerCase('vi');return result.rows.filter(r=>r.seriesKey===key&&(!q||r.code.includes(q)||r.label.toLocaleLowerCase('vi').includes(q)));
}
