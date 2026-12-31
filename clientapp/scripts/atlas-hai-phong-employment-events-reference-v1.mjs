// Public factual review only, no OD, operational hiring or automated collection.
export const HAI_PHONG_EVENT_SHA='357c0e6cf82271333337bbd9c26c10fc817eb6cc04d9b05c535d417039263b1c';
export const HAI_PHONG_EVENT_SCHEMA='atlas.hai-phong-employment-provider-events-factual-review/v1';
export const HAI_PHONG_EVENT_PRIOR_SHA='dd82720a0fe245a87b549f8e035ac5161b0ac1889f731c7cbaa38fd0fb4ae3d8';
export const HAI_PHONG_EVENT_URLS=Object.freeze({
 S1:'https://vieclamhaiphong.net/tin-tuc-su-kien/thi-truong-lao-dong-hai-phong-thang-10-2026-nhu-cau-tuyen-dung-cong-nghiep-va-trien-vong-thang-11-52197676.html',
 S2:'https://vieclamhaiphong.net/tin-tuc-su-kien/ninh-giang-thanh-cong-ngay-hoi-ket-noi-viec-lam-vung-buoc-tuong-lai-51776727.html',
 S3:'https://vieclamhaiphong.net/site/event-detail?id=35251084',
 S4:'https://baotintuc.vn/ket-noi-viec-lam-de-doanh-nghiep-tiep-can-nguon-nhan-luc-phu-hop-post1400990.html',
 G1:'https://congbaocdn.chinhphu.vn/CongBaoCP/VanBan/2025/6/45430/57438-1-2025919-92019-2025-qd-ttg.pdf#page=62'
});
const expected=[
 ['OCT-PROVIDER','S1','provider_activity','Reporting month 2026-10',null,null,null,null,null,
 [['oct-employer-appearances',280,'eq','employer_appearances','L42'],['oct-recruitment-demand',89686,'eq','recruitment_demand_slots','L42'],['oct-no-tech-qualification-slots',77216,'eq','recruitment_demand_slots','L42'],['oct-no-tech-qualification-published-share',86.1,'published_rounded_share','percent','L42'],['oct-job-referrals',6869,'eq','people_reported','L42'],['oct-found-work-after-referral',728,'eq','people_reported','L42'],['oct-bhtn-applicants',2336,'eq','people_reported','L43'],['oct-bhtn-referrals',1002,'eq','people_reported','L43'],['oct-bhtn-skill-support',163,'eq','people_reported','L43']]],
 ['NINH-GIANG-EVENT','S2','event_outcome','Single event outcome reported 06/10/2026',null,'2026-10-04','S3','11203',['industrial production','garment','logistics','technology','communications','services'],
 [['ninh-recruiting-units',20,'eq','recruiting_units','L54'],['ninh-position-types',95,'eq','reported_job_positions','L54'],['ninh-vacancies',18000,'strictly_greater_than','vacancies','L54'],['ninh-attendees',700,'approximate','attendees','L54']]],
 ['MAO-DIEN-EVENT','S4','event_outcome','Single event 08/11/2026','2026-11-08',null,null,'10930',['electricity/electronics','textiles/garment','footwear','mechanical','construction'],
 [['mao-companies',45,'eq','companies','L188'],['mao-college',1,'eq','college','L188'],['mao-position-types',192,'eq','reported_job_positions','L188'],['mao-vacancies',5298,'eq','vacancies','L188'],['mao-fdi-companies',22,'eq','companies','L188'],['mao-nonstate-companies',23,'eq','companies','L188'],['mao-attendees',1000,'approximate_with_inconsistent_lower_bound_wording','attendees','L187 and L190']]]
];
const sourceDates=['2026-11-12T10:10:00+07:00','2026-10-06T11:55:00+07:00',null,'2026-11-08T19:08:00+07:00','2025-07-18'];
const venues=[{label:'Xã Ninh Giang',code:'11203',legalType:'xã'},{label:'Xã Mao Điền',code:'10930',legalType:'xã'}];
const gates=['sourceBytesPinned','licenseVerified','automatedAccess','redistribution','appActivation','sourceIngest','dbWrite','schedulerRunning','production','canonicalModification'];
const shape=(s,keys)=>s!==null&&typeof s==='object'&&!Array.isArray(s)&&Object.keys(s).length===keys.length&&keys.every(k=>Object.hasOwn(s,k));
const same=(a,b)=>JSON.stringify(a)===JSON.stringify(b);
const hold=()=>({status:'HELD',contexts:[],sourceFacts:0,actualVerifiedWorkerFlowRows:0,newLocalityCoverage:0});
function normalize(s){
 if(!shape(s,['schema','priorEvidenceSha256','sources','references','geography','metricColumns','contexts','rightsStatus','gates'])||s.schema!==HAI_PHONG_EVENT_SCHEMA||s.priorEvidenceSha256!==HAI_PHONG_EVENT_PRIOR_SHA||s.rightsStatus!=='HOLD_AUTO_FETCH_AND_REDISTRIBUTION'||!shape(s.gates,gates)||Object.values(s.gates).some(v=>v!==false))return hold();
 if(!Array.isArray(s.sources)||s.sources.length!==5||!same(s.references,[{identifier:'198/BC-TTDVVL',date:'2026-10-27'},{identifier:'205/BC-TTDVVL',date:'2026-11-04'}]))return hold();
 for(let i=0;i<5;i++){const v=s.sources[i],id=Object.keys(HAI_PHONG_EVENT_URLS)[i];if(!shape(v,['id','issuer','url','publicationLocal','status','anchor','bodySha256'])||v.id!==id||v.url!==HAI_PHONG_EVENT_URLS[id]||v.publicationLocal!==sourceDates[i]||v.bodySha256!==null||![v.issuer,v.status,v.anchor].every(x=>typeof x==='string'&&x.trim()))return hold()}
 if(!shape(s.geography,['edition','effectiveFrom','provinceCode','provinceName','venueOnly','venues','residentOrWorksiteLocationEstablished'])||s.geography.edition!=='QD19-2025'||s.geography.effectiveFrom!=='2025-07-01'||s.geography.provinceCode!=='31'||s.geography.provinceName!=='Thành phố Hải Phòng'||s.geography.venueOnly!==true||s.geography.residentOrWorksiteLocationEstablished!==false||!same(s.geography.venues,venues))return hold();
 if(!same(s.metricColumns,['metricId','reportedValue','qualifier','unit','sourceAnchor'])||!Array.isArray(s.contexts)||s.contexts.length!==3)return hold();
 const contexts=[];
 for(let i=0;i<3;i++){const v=s.contexts[i],e=expected[i];if(!shape(v,['id','sourceId','kind','periodLabel','actualEventDate','scheduledEventDate','scheduleSourceId','venueCode','reportingIntervalStart','reportingIntervalEnd','originDestination','vsicCode','sectorCounts','sectorLabelsQualitative','metrics'])||!same([v.id,v.sourceId,v.kind,v.periodLabel,v.actualEventDate,v.scheduledEventDate,v.scheduleSourceId,v.venueCode,v.sectorLabelsQualitative,v.metrics],e)||['reportingIntervalStart','reportingIntervalEnd','originDestination','vsicCode','sectorCounts'].some(k=>v[k]!==null))return hold();
 const venue=v.venueCode===null?null:venues.find(x=>x.code===v.venueCode);
 contexts.push({id:v.id,kind:v.kind,periodLabel:v.periodLabel,source:s.sources.find(x=>x.id===v.sourceId),scheduleSource:s.sources.find(x=>x.id===v.scheduleSourceId)??null,actualEventDate:v.actualEventDate,scheduledEventDate:v.scheduledEventDate,venue,reportingIntervalStart:null,reportingIntervalEnd:null,sectorLabelsQualitative:v.sectorLabelsQualitative,metricRows:v.metrics.map(([id,value,qualifier,unit,anchor])=>({id,value,qualifier,unit,anchor})),originDestination:null,vsicCode:null,sectorCounts:null});}
 return {status:'READY_FACTUAL_REVIEW_ONLY',contexts,sourceFacts:20,actualVerifiedWorkerFlowRows:0,newLocalityCoverage:0,sourceRawPayloadSha256:HAI_PHONG_EVENT_SHA,sourceRightsStatus:s.rightsStatus,references:s.references};
}
export async function loadPinnedHaiPhongEvents(raw,subtle){
 try{if(typeof raw!=='string'||!subtle||typeof subtle.digest!=='function')return hold();const b=new TextEncoder().encode(raw);if(!b.byteLength||b.byteLength>30000)return hold();const hash=Array.from(new Uint8Array(await subtle.digest('SHA-256',b)),x=>x.toString(16).padStart(2,'0')).join('');return hash===HAI_PHONG_EVENT_SHA?normalize(JSON.parse(raw)):hold()}catch{return hold()}
}
export function selectHaiPhongContext(result,id){if(result?.status!=='READY_FACTUAL_REVIEW_ONLY'||typeof id!=='string')return null;const matches=result.contexts.filter(c=>c.id===id);return matches.length===1?matches[0]:null}
export function haiPhongDisplayToken(row){if(!row||typeof row.value!=='number'||!Number.isFinite(row.value))return null;const n=new Intl.NumberFormat('vi-VN').format(row.value);switch(row.qualifier){case 'eq':return n;case 'published_rounded_share':return n+'%';case 'strictly_greater_than':return '>'+n;case 'approximate':case 'approximate_with_inconsistent_lower_bound_wording':return '≈'+n;default:return null}}
