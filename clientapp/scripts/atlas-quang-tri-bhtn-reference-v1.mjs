// Exact preliminary public administrative participant counts, not employment or unemployment flows.
export const QUANG_TRI_BHTN_RAW_SHA='08a8c90af4e46c40105f3612b36fc3ac86a23476c62f729432ce0968553bd74f';
export const QUANG_TRI_BHTN_SOURCE=Object.freeze({"agency":"Thống kê tỉnh Quảng Trị","title":"Niên giám thống kê tỉnh Quảng Trị năm 2025","publishedAt":"2026-09-08T08:11:00+07:00","releaseUrl":"https://thongkequangtri.nso.gov.vn/nien-giam-thong-ke/4","pdfUrl":"https://thongkequangtri.nso.gov.vn/storage/manager/niengiam_tk/zkc11xb-d06b0bf1-7902-431c-a012-e149e12b62b2.pdf","officialBodySha256":null,"table":"Biểu 49","printedPages":[183,184,185],"referenceYear":2025,"pointAsOf":null,"unit":"người","publicationStatus":"PRELIMINARY_2025","priorEvidenceSha256":"743c14f30cb7dc6353173a7a62ed0440d06f5cd80077332ae1fa1e71dad2c4f7","sourceReadMode":"Direct published PDF extracted text, Table49 printed pages verified; original visual screenshot and raw PDF bytes not obtained; printed page offset not proven","reuseStatus":"FACTUAL_PUBLISHED_STATISTICS_REVIEW_ONLY; no blanket commercial, full-publication, automatic collection or database rights","rightsDecision":"963/QĐ-CTK 25/12/2026 Arts20–21","rightsDecisionUrl":"https://www.nso.gov.vn/wp-content/uploads/2026/12/QD-ban-hanh-quy-che-pho-bien-cung-cap-TTTK_F.pdf","statisticsLawUrl":"https://congbaocdn.chinhphu.vn/180507251028987904/2026/3/31/469122-1774862188_v1_1774919264_signed.pdf#page=30"});
export const QUANG_TRI_BHTN_GEO=Object.freeze({"scheme":"VN_ADMIN_2025_QD19","effective":"2025-07-01","level":"commune","parentProvinceCode":"44","parentProvinceName":"Tỉnh Quảng Trị","districtCode":null,"signedDirectoryUrl":"https://congbaocdn.chinhphu.vn/CongBaoCP/VanBan/2025/6/45430/57441-1-2025921-92219-2025-qd-ttg.pdf#page=1","signedDirectoryAnchor":"Công báo 921+922, trang in 3–6, mục 44","signedDirectoryBodySha256":null,"provinceMergerUrl":"https://xaydungchinhsach.chinhphu.vn/toan-van-nghi-quyet-so-202-2025-qh15-ve-sap-xep-don-vi-hanh-chinh-cap-tinh-119250612174148722.htm"});
export const QUANG_TRI_BHTN_METRIC=Object.freeze({"family":"BHTN_ADMINISTRATIVE_PARTICIPANT_STOCK","sourceLabel":"Số người tham gia bảo hiểm thất nghiệp phân theo đơn vị hành chính cấp xã","period":"2025","pointAsOf":null,"measureKind":"administrative_participant_stock","locationBasis":null,"wardDenominator":null,"provinceTable46Comparison":"2025 preliminary Table46 province 252071 differs from Table49 published locality total 120370; scope/denominator equivalence unproven; no substitution, scaling, subtraction, ratio or backcast","actualOriginDestination":false,"actualCurrentTransition":false,"actualUnemployment":false,"actualEmployment":false,"actualBenefitRecipients":false});
const schema='atlas.quang-tri-bhtn-factual-review/v1',columns=["currentCommuneCode","exactSourceLabel","reportedParticipantPersons","sourceExtractionLine","printedPage"];
const same=(a,b)=>JSON.stringify(a)===JSON.stringify(b);
const shape=(x,ks)=>x!==null&&typeof x==='object'&&!Array.isArray(x)&&Object.keys(x).length===ks.length&&ks.every(k=>Object.hasOwn(x,k));
const held=()=>({status:'HELD',rows:[],sourceRows:0,actualVerifiedRows:0,tableTotal:null});
export function normalizeQuangTriBhtnFacts(s){
 if(!shape(s,['schema','source','geography','metric','rowColumns','rows','tableTotal'])||s.schema!==schema||!same(s.source,QUANG_TRI_BHTN_SOURCE)||!same(s.geography,QUANG_TRI_BHTN_GEO)||!same(s.metric,QUANG_TRI_BHTN_METRIC)||!same(s.rowColumns,columns)||!Array.isArray(s.rows)||s.rows.length!==78||s.tableTotal!==120370)return held();
 const codes=new Set(),labels=new Set(),rows=[];let ward=0,commune=0,special=0,total=0,previousLine=0,explicitZero=0;
 for(let i=0;i<s.rows.length;i++){
  const r=s.rows[i];if(!Array.isArray(r)||r.length!==5)return held();
  const [code,label,persons,sourceLine,page]=r;
  const exactPage=i<29?183:i<56?184:185;
  if(typeof code!=='string'||!/^\d{5}$/.test(code)||typeof label!=='string'||label!==label.trim()||label.length>80||!/^(?:Xã|Phường|Đặc khu) [^<>\u0000-\u001f]+$/u.test(label)||!Number.isSafeInteger(persons)||persons<0||!Number.isSafeInteger(sourceLine)||sourceLine<=previousLine||page!==exactPage||codes.has(code)||labels.has(label))return held();
  // The one published numerical zero belongs to Cồn Cỏ; missing/blank and inferred zero are not counts.
  if((code==='19742'||label==='Đặc khu Cồn Cỏ'||persons===0)&&(code!=='19742'||label!=='Đặc khu Cồn Cỏ'||persons!==0))return held();
  codes.add(code);labels.add(label);previousLine=sourceLine;
  const kind=label.startsWith('Phường ')?'ward':label.startsWith('Đặc khu ')?'special':'commune';
  if(kind==='ward')ward++;else if(kind==='commune')commune++;else special++;
  if(persons===0)explicitZero++;total+=persons;
  rows.push({code,label,kind,persons,sourceLine,printedPage:page,sourceStatus:'PRELIMINARY_2025',sourceScope:'VN_ADMIN_2025_QD19/44/2025-07-01'});
 }
 if(ward!==8||commune!==69||special!==1||explicitZero!==1||total!==s.tableTotal||codes.size!==78)return held();
 return {status:'READY_FACTUAL_REVIEW_ONLY',sourceRows:78,numericSourceCells:78,wardRows:ward,communeRows:commune,specialRows:special,explicitZeroCells:explicitZero,tableTotal:s.tableTotal,actualVerifiedRows:0,sourceRawPayloadSha256:QUANG_TRI_BHTN_RAW_SHA,officialBodySha256:null,rows};
}
const sha=async(subtle,b)=>Array.from(new Uint8Array(await subtle.digest('SHA-256',b)),x=>x.toString(16).padStart(2,'0')).join('');
export async function loadPinnedQuangTriBhtnFacts(raw,subtle){
 try{if(typeof raw!=='string'||!subtle||typeof subtle.digest!=='function')return held();const b=new TextEncoder().encode(raw);if(b.byteLength<1||b.byteLength>50000||await sha(subtle,b)!==QUANG_TRI_BHTN_RAW_SHA)return held();return normalizeQuangTriBhtnFacts(JSON.parse(raw))}catch{return held()}
}
export function selectQuangTriBhtnRow(result,code){
 if(result?.status!=='READY_FACTUAL_REVIEW_ONLY'||typeof code!=='string'||!/^\d{5}$/.test(code))return null;
 const matches=result.rows.filter(r=>r.code===code);return matches.length===1?matches[0]:null;
}
export function filterQuangTriBhtnRows(result,query){
 if(result?.status!=='READY_FACTUAL_REVIEW_ONLY'||typeof query!=='string'||query.length>80)return [];
 const q=query.trim().toLocaleLowerCase('vi');return q?result.rows.filter(r=>r.code.includes(q)||r.label.toLocaleLowerCase('vi').includes(q)):result.rows;
}
