// Exact preliminary public administrative participant counts, not employment or unemployment flows.
export const CAN_THO_BHTN_RAW_SHA='2e8a05215eedc6061a1e45b0a8ffe3407aa945824e1b347679b7cb37401db352';
export const CAN_THO_BHTN_SOURCE=Object.freeze({"agency":"Thống kê thành phố Cần Thơ","title":"Niên giám Thống kê thành phố Cần Thơ năm 2025","publishedAt":"2026-08-28T13:44:00+07:00","releaseUrl":"https://thongkecantho.nso.gov.vn/nien-giam-thong-ke?classify=1","pdfUrl":"https://thongkecantho.nso.gov.vn/storage/manager/niengiam_tk/nWAf21G-fb239512-02e9-434b-ba12-560dda2f8f83.pdf","officialBodySha256":null,"table":"Biểu 49","printedPages":[182,183,184,185],"referenceYear":2025,"pointAsOf":null,"unit":"người","publicationStatus":"PRELIMINARY_2025","priorEvidenceSha256":"3e1e8331e46af6b58b71bcdf000cb8338e3432c87d8be7d697bf08b8288c6252","sourceReadMode":"Indexed published aggregate Table49; raw PDF body not obtained; current release listing inaccessible on recheck","reuseStatus":"FACTUAL_PUBLISHED_STATISTICS_REVIEW_ONLY; no blanket commercial, full-publication, automatic collection or database rights","rightsDecision":"963/QĐ-CTK 25/12/2026 Arts20–21","rightsDecisionUrl":"https://www.nso.gov.vn/wp-content/uploads/2026/12/QD-ban-hanh-quy-che-pho-bien-cung-cap-TTTK_F.pdf","statisticsLawUrl":"https://congbaocdn.chinhphu.vn/180507251028987904/2026/3/31/469122-1774862188_v1_1774919264_signed.pdf#page=30"});
export const CAN_THO_BHTN_GEO=Object.freeze({"scheme":"VN_ADMIN_2025_QD19","effective":"2025-07-01","level":"commune","parentProvinceCode":"92","parentProvinceName":"Thành phố Cần Thơ","districtCode":null,"signedDirectoryUrl":"https://congbaocdn.chinhphu.vn/CongBaoCP/VanBan/2025/6/45430/57441-1-2025921-92219-2025-qd-ttg.pdf#page=72","signedDirectoryBodySha256":null,"provinceMergerUrl":"https://xaydungchinhsach.chinhphu.vn/toan-van-nghi-quyet-so-202-2025-qh15-ve-sap-xep-don-vi-hanh-chinh-cap-tinh-119250612174148722.htm"});
export const CAN_THO_BHTN_METRIC=Object.freeze({"family":"BHTN_ADMINISTRATIVE_PARTICIPANT_STOCK","sourceLabel":"Số người tham gia bảo hiểm thất nghiệp phân theo đơn vị hành chính cấp xã","period":"2025","pointAsOf":null,"measureKind":"administrative_participant_stock","locationBasis":null,"wardDenominator":null,"cityTable46Comparison":"2025 total corroborates Table49; historical 2024 city total not ward history, comparability held","actualOriginDestination":false,"actualCurrentTransition":false,"actualUnemployment":false,"actualEmployment":false,"actualBenefitRecipients":false});
const schema='atlas.can-tho-bhtn-factual-review/v1',columns=["currentCommuneCode","exactSourceLabel","reportedParticipantPersons","sourceExtractionLine","printedPage"];
const same=(a,b)=>JSON.stringify(a)===JSON.stringify(b);
const shape=(x,ks)=>x!==null&&typeof x==='object'&&!Array.isArray(x)&&Object.keys(x).length===ks.length&&ks.every(k=>Object.hasOwn(x,k));
const count=x=>Number.isSafeInteger(x)&&x>0;
const held=()=>({status:'HELD',rows:[],sourceRows:0,actualVerifiedRows:0,cityTotal:null});
export function normalizeCanThoBhtnFacts(s){
 if(!shape(s,['schema','source','geography','metric','rowColumns','rows','cityTotal'])||s.schema!==schema||!same(s.source,CAN_THO_BHTN_SOURCE)||!same(s.geography,CAN_THO_BHTN_GEO)||!same(s.metric,CAN_THO_BHTN_METRIC)||!same(s.rowColumns,columns)||!Array.isArray(s.rows)||s.rows.length!==103||s.cityTotal!==294483)return held();
 const codes=new Set(),labels=new Set(),rows=[];let ward=0,commune=0,total=0;
 for(const r of s.rows){
  if(!Array.isArray(r)||r.length!==5)return held();
  const [code,label,persons,sourceLine,page]=r;
  if(typeof code!=='string'||!/^\d{5}$/.test(code)||typeof label!=='string'||label!==label.trim()||label.length>80||!/^(?:Xã|Phường) [^<>\u0000-\u001f]+$/u.test(label)||!count(persons)||!Number.isInteger(sourceLine)||sourceLine<1||!Number.isInteger(page)||page<182||page>185||codes.has(code)||labels.has(label))return held();
  codes.add(code);labels.add(label);const kind=label.startsWith('Phường ')?'ward':'commune';if(kind==='ward')ward++;else commune++;total+=persons;
  rows.push({code,label,kind,persons,sourceLine,printedPage:page,pdfPage:page,sourceStatus:'PRELIMINARY_2025',sourceScope:'VN_ADMIN_2025_QD19/92/2025-07-01'});
 }
 if(ward!==31||commune!==72||total!==s.cityTotal||codes.size!==103)return held();
 return {status:'READY_FACTUAL_REVIEW_ONLY',sourceRows:103,numericSourceCells:103,wardRows:ward,communeRows:commune,cityTotal:s.cityTotal,actualVerifiedRows:0,sourceRawPayloadSha256:CAN_THO_BHTN_RAW_SHA,officialBodySha256:null,rows};
}
const sha=async(subtle,b)=>Array.from(new Uint8Array(await subtle.digest('SHA-256',b)),x=>x.toString(16).padStart(2,'0')).join('');
export async function loadPinnedCanThoBhtnFacts(raw,subtle){
 try{if(typeof raw!=='string'||!subtle||typeof subtle.digest!=='function')return held();const b=new TextEncoder().encode(raw);if(b.byteLength<1||b.byteLength>50000||await sha(subtle,b)!==CAN_THO_BHTN_RAW_SHA)return held();return normalizeCanThoBhtnFacts(JSON.parse(raw))}catch{return held()}
}
export function selectCanThoBhtnRow(result,code){
 if(result?.status!=='READY_FACTUAL_REVIEW_ONLY'||typeof code!=='string'||!/^\d{5}$/.test(code))return null;
 const matches=result.rows.filter(r=>r.code===code);return matches.length===1?matches[0]:null;
}
export function filterCanThoBhtnRows(result,query){
 if(result?.status!=='READY_FACTUAL_REVIEW_ONLY'||typeof query!=='string'||query.length>80)return [];
 const q=query.trim().toLocaleLowerCase('vi');return q?result.rows.filter(r=>r.code.includes(q)||r.label.toLocaleLowerCase('vi').includes(q)):result.rows;
}
