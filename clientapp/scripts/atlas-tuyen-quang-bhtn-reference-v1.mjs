// Exact preliminary 2025 public-source participant stock; unresolved source identity held.
export const TUYEN_QUANG_BHTN_RAW_SHA='5c4742f01915e032162afcb83189889983166ea6eb5c1603c5b68fd8048badf2';
export const TUYEN_QUANG_BHTN_SOURCE=Object.freeze({"agency":"Thống kê tỉnh Tuyên Quang","title":"Niên giám thống kê tỉnh Tuyên Quang năm 2025","publishedAt":"2026-08-12T13:32:00+07:00","releaseUrl":"https://thongketuyenquang.nso.gov.vn/nien-giam-thong-ke/11","pdfUrl":"https://thongketuyenquang.nso.gov.vn/storage/manager/niengiam_tk/dPYWX1p-7e39415e-e3ae-44e5-bf13-7b0a22d57e3f.pdf","officialBodySha256":null,"table":"Biểu 49","printedPages":[194,195,196,197,198],"referenceYear":2025,"pointAsOf":null,"unit":"người","publicationStatus":"PRELIMINARY_2025","priorEvidenceSha256":"d852d41749808db4627762b318a82cd5ea565e9d1f8b8ba49b3e2c3d6e2da75a","sourceReadMode":"Direct published PDF extracted text, Table49 printed pages verified; original raw PDF bytes and physical page offset not proven","reuseStatus":"FACTUAL_PUBLISHED_STATISTICS_REVIEW_ONLY; no blanket commercial, full-publication, automatic collection or database rights","rightsDecision":"963/QĐ-CTK 25/12/2026 Arts20–21","rightsDecisionUrl":"https://www.nso.gov.vn/wp-content/uploads/2026/12/QD-ban-hanh-quy-che-pho-bien-cung-cap-TTTK_F.pdf","statisticsLawUrl":"https://congbaocdn.chinhphu.vn/180507251028987904/2026/3/31/469122-1774862188_v1_1774919264_signed.pdf#page=30"});
export const TUYEN_QUANG_BHTN_GEO=Object.freeze({"scheme":"VN_ADMIN_2025_QD19","effective":"2025-07-01","level":"commune","parentProvinceCode":"08","parentProvinceName":"Tỉnh Tuyên Quang","districtCode":null,"currentOfficialUnitCount":124,"signedDirectoryUrl":"https://congbaocdn.chinhphu.vn/CongBaoCP/VanBan/2025/6/45430/57438-1-2025919-92019-2025-qd-ttg.pdf#page=15","signedDirectoryAnchor":"Công báo919+920 18/07/25 printed16–21, section08 Tuyên Quang 124 current units, exact name/code","signedDirectoryBodySha256":null,"provinceMergerUrl":"https://xaydungchinhsach.chinhphu.vn/toan-van-nghi-quyet-so-202-2025-qh15-ve-sap-xep-don-vi-hanh-chinh-cap-tinh-119250612174148722.htm","historical2024GeographyEdition":null});
export const TUYEN_QUANG_BHTN_METRIC=Object.freeze({"family":"BHTN_ADMINISTRATIVE_PARTICIPANT_STOCK","sourceLabel":"Số người tham gia bảo hiểm thất nghiệp phân theo đơn vị hành chính cấp xã","period":"2025","pointAsOf":null,"measureKind":"administrative_participant_stock","locationBasis":null,"wardDenominator":null,"historical2024PublishedTotal":92054,"historical2024GeographyEdition":null,"historicalComparisonAllowed":false,"earlierYearsUnavailable":[2020,2021,2022,2023],"earlierYearsValue":null,"provinceTable46Preliminary2025":96142,"provinceTable46Comparability":"same annual source totals alone do not prove historical geography, address or denominator equivalence","vsicEdition":null,"actualOriginDestination":false,"actualCurrentTransition":false,"actualUnemployment":false,"actualEmployment":false,"actualBenefitRecipients":false,"actualRecruitment":false});
export const TUYEN_QUANG_BHTN_UNMAPPED=Object.freeze({"sourceLabel":"Xã Phó Bảng","legalLabel":"Xã Phố Bảng","possibleOfficialCodeNotLinked":"00745","assignedCurrentCode":null,"reportedSourcePersonsNotAssigned":302,"sourceExtractionLine":6892,"printedPage":194,"state":"HELD_SOURCE_LABEL_MISMATCH"});
const schema='atlas.tuyen-quang-bhtn-factual-review/v1',columns=['currentCommuneCode','exactSourceLabel','reportedParticipantPersons','sourceExtractionLine','printedPage'];
const same=(a,b)=>JSON.stringify(a)===JSON.stringify(b);
const shape=(x,ks)=>x!==null&&typeof x==='object'&&!Array.isArray(x)&&Object.keys(x).length===ks.length&&ks.every(k=>Object.hasOwn(x,k));
const held=()=>({status:'HELD',rows:[],sourceRows:0,codedRows:0,numericSourceCells:0,tableTotal:null});
export function normalizeTuyenQuangBhtnFacts(s){
 if(!shape(s,['schema','source','geography','metric','rowColumns','rows','unmappedSourceRow','tableTotal'])||s.schema!==schema||!same(s.source,TUYEN_QUANG_BHTN_SOURCE)||!same(s.geography,TUYEN_QUANG_BHTN_GEO)||!same(s.metric,TUYEN_QUANG_BHTN_METRIC)||!same(s.rowColumns,columns)||!same(s.unmappedSourceRow,TUYEN_QUANG_BHTN_UNMAPPED)||!Array.isArray(s.rows)||s.rows.length!==123||s.tableTotal!==96142)return held();
 const codes=new Set(),labels=new Set(),rows=[];let ward=0,commune=0,total=0,previousLine=0;
 for(let i=0;i<s.rows.length;i++){
  const r=s.rows[i];if(!Array.isArray(r)||r.length!==5)return held();
  const [code,label,persons,sourceLine,page]=r,exactPage=i<24?194:i<50?195:i<76?196:i<102?197:198;
  if(typeof code!=='string'||!/^\d{5}$/.test(code)||code==='00745'||typeof label!=='string'||label!==label.trim()||label.length>80||!/^(?:Xã|Phường) [^<>\u0000-\u001f]+$/u.test(label)||label===TUYEN_QUANG_BHTN_UNMAPPED.sourceLabel||label===TUYEN_QUANG_BHTN_UNMAPPED.legalLabel||!Number.isSafeInteger(persons)||persons<=0||!Number.isSafeInteger(sourceLine)||sourceLine<=previousLine||sourceLine===TUYEN_QUANG_BHTN_UNMAPPED.sourceExtractionLine||page!==exactPage||codes.has(code)||labels.has(label))return held();
  const kind=label.startsWith('Phường ')?'ward':'commune';if(kind==='ward')ward++;else commune++;
  codes.add(code);labels.add(label);total+=persons;previousLine=sourceLine;
  rows.push({code,label,kind,persons,sourceLine,printedPage:page,sourceStatus:'PRELIMINARY_2025',sourceScope:'VN_ADMIN_2025_QD19/08/2025-07-01'});
 }
 if(ward!==7||commune!==116||codes.size!==123||total!==95840||total+s.unmappedSourceRow.reportedSourcePersonsNotAssigned!==s.tableTotal)return held();
 // The uncoded source row is intentionally not returned as a selectable observation.
 return {status:'READY_FACTUAL_REVIEW_ONLY',sourceRows:124,codedRows:123,numericSourceCells:123,wardRows:ward,communeRows:commune,unmappedCount:1,tableTotal:s.tableTotal,actualVerifiedRows:0,sourceRawPayloadSha256:TUYEN_QUANG_BHTN_RAW_SHA,officialBodySha256:null,rows};
}
const sha=async(subtle,b)=>Array.from(new Uint8Array(await subtle.digest('SHA-256',b)),x=>x.toString(16).padStart(2,'0')).join('');
export async function loadPinnedTuyenQuangBhtnFacts(raw,subtle){
 try{if(typeof raw!=='string'||!subtle||typeof subtle.digest!=='function')return held();const b=new TextEncoder().encode(raw);if(b.byteLength<1||b.byteLength>50000||await sha(subtle,b)!==TUYEN_QUANG_BHTN_RAW_SHA)return held();return normalizeTuyenQuangBhtnFacts(JSON.parse(raw))}catch{return held()}
}
export function selectTuyenQuangBhtnRow(result,code){
 if(result?.status!=='READY_FACTUAL_REVIEW_ONLY'||typeof code!=='string'||!/^\d{5}$/.test(code)||code==='00745')return null;
 const matches=result.rows.filter(r=>r.code===code);return matches.length===1?matches[0]:null;
}
export function filterTuyenQuangBhtnRows(result,query){
 if(result?.status!=='READY_FACTUAL_REVIEW_ONLY'||typeof query!=='string'||query.length>80)return [];const q=query.trim().toLocaleLowerCase('vi');
 return q?result.rows.filter(r=>r.code.includes(q)||r.label.toLocaleLowerCase('vi').includes(q)):result.rows;
}
