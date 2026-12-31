// These are separate attributed local administrative measures, never a worker OD table.
export const NORTHERN_LOCALITY_SHA='e3ff8d37d8b14c6ab2e0ba1a0ffe1e1c69a01e4b7701da3fd110b745eb9978f1';
export const NORTHERN_LOCALITY_PRIOR_SHA='12009427483c7c082a505d155e01123094d6637deb81af13c270a574f145c040';
export const NORTHERN_LOCALITY_SCHEMA='atlas.northern-locality-labour-factual-review/v1';
export const NORTHERN_LOCALITY_URLS=Object.freeze({
 S1:'https://www.quangninh.gov.vn/chuyen-de/tangtruong/Trang/ChiTietTinTuc.aspx?nid=164242',
 S2:'https://sonhai.bacninh.gov.vn/documents/110982/124298324/3.%20b%C3%A1o%20c%C3%A1o%20c%C3%B4ng%20t%C3%A1c%20vh-xh%206%20th%C3%A1ng__10062026160845_signed.pdf#page=3',
 S3:'https://tanan.bacninh.gov.vn/documents/135695/110415891/1._tan_an_bao_cao_ban__ai_dien_nhcsxh__28042026075100_signed.pdf#page=1',
 G1:'https://congbaocdn.chinhphu.vn/CongBaoCP/VanBan/2025/6/45430/57438-1-2025919-92019-2025-qd-ttg.pdf'
});
const geoRows=[
 {id:'22/06979',provinceCode:'22',provinceLabel:'Quảng Ninh',communeCode:'06979',label:'Xã Kỳ Thượng',printedPage:47,pdfPage:46},
 {id:'24/07543',provinceCode:'24',provinceLabel:'Bắc Ninh',communeCode:'07543',label:'Xã Sơn Hải',printedPage:50,pdfPage:49},
 {id:'24/07682',provinceCode:'24',provinceLabel:'Bắc Ninh',communeCode:'07682',label:'Phường Tân An',printedPage:48,pdfPage:47}
];
const expected=[
 ['KT-PLACEMENT-2026-YTD-REPORT','S1','22/06979','LOCAL_ADMINISTRATIVE_JOB_PLACEMENT_REPORT',"From beginning of 2026 to source-reported 'as of now'; article published 4 Apr 2026",'2026-01-01',[
 ['KT-placements',104,'eq','reported_persons','REPORTED_ADMINISTRATIVE_OUTCOME','L54',null,null],['KT-project-halong-xanh',99,'eq','reported_persons','REPORTED_DESTINATION_LABEL_SUBGROUP','L54','KT-placements','Dự án Hạ Long Xanh'],['KT-kcn-dong-mai',5,'eq','reported_persons','REPORTED_DESTINATION_LABEL_SUBGROUP','L54','KT-placements','Khu công nghiệp Đông Mai']]],
 ['KT-TRAINING-SHARES-REPORT','S1','22/06979','SOURCE_REPORTED_TRAINING_SHARES','Article 4 Apr 2026, source-reported current / exact date unknown',null,[
 ['KT-trained-pct',81.5,'published_share','percent','REPORTED_SHARE_DENOMINATOR_UNKNOWN','L54',null,null],['KT-credential-pct',50.97,'published_share','percent','REPORTED_SHARE_DENOMINATOR_UNKNOWN','L54',null,null]]],
 ['SH-H1-REPORT-2026','S2','24/07543','LOCAL_ADMINISTRATIVE_LABOUR_SERVICE_REPORT','H1 2026 report dated 10 Jun, exact observation cutoff unknown',null,[
 ['SH-job-addressed',250,'eq','reported_persons','REPORTED_ADMINISTRATIVE_OUTCOME','printed p3 footnote2',null,null],['SH-job-referrals',102,'eq','reported_persons','REPORTED_ADMINISTRATIVE_REFERRALS','printed p3 footnote2',null,null],['SH-overseas-workers',89,'eq','reported_persons','REPORTED_OVERSEAS_WORK_CONTEXT','printed p3 footnote2',null,null]]],
 ['TA-LABOUR-CONTEXT-2026-Q1-REPORT','S3','24/07682','BROAD_SOURCE_REPORTED_LABOUR_ESTIMATE','Current broad labour context in Q1 report dated 24 Apr 2026',null,[
 ['TA-labour-broad-estimate',18701,'approximate','reported_persons','SOURCE_ESTIMATE_DEFINITION_UNKNOWN','printed p1 L23–25',null,null]]]
];
const heldExpected={id:'TA-credit-support',sourceId:'S3',reportingLocality:'24/07682',reportedValue:853,qualifier:'eq',unit:'reported_persons',sourcePeriod:null,status:'HOLD_EXACT_CREDIT_SUPPORT_PERIOD',anchor:'L226–229'};
const sourceMeta=[['2026-04-04T09:15:00+07:00',null,null,'DIRECT_PUBLIC_OFFICIAL_REPORTING_ARTICLE'],[null,'2026-06-10','09/BC-VHXH','DIRECT_PUBLIC_OFFICIAL_PDF_TEXT'],[null,'2026-04-24','138/BC-BĐD','DIRECT_PUBLIC_OFFICIAL_PDF_TEXT'],['2025-07-18','2025-06-30','19/2025/QĐ-TTg','DIRECT_PUBLIC_OFFICIAL_DIRECTORY']];
const gates=['sourceBytesPinned','licenceVerified','automaticAccess','redistribution','appActivation','sourceIngest','dbWrite','schedulerRunning','production','canonicalModification'];
const shape=(s,keys)=>s!==null&&typeof s==='object'&&!Array.isArray(s)&&Object.keys(s).length===keys.length&&keys.every(k=>Object.hasOwn(s,k)),same=(a,b)=>JSON.stringify(a)===JSON.stringify(b);
const hold=()=>({status:'HELD',contexts:[],heldContext:null,sourceFacts:0,actualVerifiedWorkerFlowRows:0,newLocalityCoverage:0});
function normalize(s){
 if(!shape(s,['schema','priorEvidenceSha256','sources','geography','metricColumns','contexts','heldContext','rightsStatus','gates'])||s.schema!==NORTHERN_LOCALITY_SCHEMA||s.priorEvidenceSha256!==NORTHERN_LOCALITY_PRIOR_SHA||s.rightsStatus!=='HOLD_AUTO_FETCH_AND_REDISTRIBUTION'||!shape(s.gates,gates)||Object.values(s.gates).some(x=>x!==false))return hold();
 if(!Array.isArray(s.sources)||s.sources.length!==4)return hold();
 for(let i=0;i<4;i++){const v=s.sources[i],id=Object.keys(NORTHERN_LOCALITY_URLS)[i];if(!shape(v,['id','issuer','url','publishedAt','documentDate','documentNumber','reference','status','bodySha256'])||v.id!==id||v.url!==NORTHERN_LOCALITY_URLS[id]||v.bodySha256!==null||!same([v.publishedAt,v.documentDate,v.documentNumber,v.status],sourceMeta[i])||![v.issuer,v.reference].every(x=>typeof x==='string'&&x.trim()))return hold()}
 const geo=s.geography;
 if(!shape(geo,['edition','validFrom','sourceId','currentDistrict','scope','localities','nonAliases'])||geo.edition!=='QD19/2025/QD-TTg Annex II'||geo.validFrom!=='2025-07-01'||geo.sourceId!=='G1'||geo.currentDistrict!==null||!same(geo.localities,geoRows)||!Array.isArray(geo.nonAliases)||geo.nonAliases.length!==2)return hold();
 if(!same(s.metricColumns,['metricId','reportedValue','qualifier','unit','sourceStatus','anchor','parentMetricOrNull','destinationLabelOrNull'])||!Array.isArray(s.contexts)||s.contexts.length!==4||!same(s.heldContext,[heldExpected]))return hold();
 const contexts=[];
 for(let i=0;i<4;i++){const v=s.contexts[i],e=expected[i];if(!shape(v,['id','sourceId','reportingLocality','metricFamily','sourcePeriod','periodStart','periodEnd','publicationDateNotCutoff','denominator','depictedOrigin','depictedDestinationGeo','vsicEdition','vsicCode','personDeduplication','metrics'])||!same([v.id,v.sourceId,v.reportingLocality,v.metricFamily,v.sourcePeriod,v.periodStart,v.metrics],e)||v.publicationDateNotCutoff!==true||['periodEnd','denominator','depictedOrigin','depictedDestinationGeo','vsicEdition','vsicCode','personDeduplication'].some(k=>v[k]!==null))return hold();
 const locality=geoRows.find(x=>x.id===v.reportingLocality);
 contexts.push({id:v.id,source:s.sources.find(x=>x.id===v.sourceId),locality,metricFamily:v.metricFamily,sourcePeriod:v.sourcePeriod,periodStart:v.periodStart,periodEnd:null,denominator:null,originDestination:null,sectorCode:null,metrics:v.metrics.map(([id,value,qualifier,unit,status,anchor,parentMetric,destinationLabel])=>({id,value,qualifier,unit,status,anchor,parentMetric,destinationLabel}))});}
 return {status:'READY_FACTUAL_REVIEW_ONLY',contexts,heldContext:{...heldExpected,source:s.sources.find(x=>x.id==='S3')},sourceFacts:9,heldFacts:1,actualVerifiedWorkerFlowRows:0,newLocalityCoverage:0,sourceRawPayloadSha256:NORTHERN_LOCALITY_SHA,rightsStatus:s.rightsStatus};
}
export async function loadPinnedNorthernLocality(raw,subtle){try{if(typeof raw!=='string'||!subtle||typeof subtle.digest!=='function')return hold();const b=new TextEncoder().encode(raw);if(!b.byteLength||b.byteLength>30000)return hold();const h=Array.from(new Uint8Array(await subtle.digest('SHA-256',b)),x=>x.toString(16).padStart(2,'0')).join('');return h===NORTHERN_LOCALITY_SHA?normalize(JSON.parse(raw)):hold()}catch{return hold()}}
export function selectNorthernLocalityContext(result,id){if(result?.status!=='READY_FACTUAL_REVIEW_ONLY'||typeof id!=='string')return null;const matches=result.contexts.filter(c=>c.id===id);return matches.length===1?matches[0]:null}
export function northernLocalityToken(row){if(!row||typeof row.value!=='number'||!Number.isFinite(row.value))return null;const n=new Intl.NumberFormat('vi-VN').format(row.value);switch(row.qualifier){case'published_share':return n+'%';case'approximate':return'≈'+n;case'eq':return n;default:return null}}
