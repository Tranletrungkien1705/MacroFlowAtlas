// Exact published statistical facts only, separate from VHLSS; no native API, geocoding or derived flows.
export const PHU_THO_RAW_PAYLOAD_SHA='d9d3559a5facc5f041b44225a120b904f8c64711ef290d06093ebca71cc8655d';
export const PHU_THO_SOURCE=Object.freeze({"agency":"Thống kê tỉnh Phú Thọ","title":"Kết quả Tổng điều tra nông thôn, nông nghiệp tỉnh Phú Thọ năm 2025","coverEdition":"2026-07","publishedAt":"2026-08-28T15:22:00+07:00","releaseUrl":"https://thongkephutho.nso.gov.vn/bao-cao-so-lieu-thong-ke/D%C3%A2n-s%E1%BB%91-v%C3%A0-Lao-%C4%91%E1%BB%99ng/7","pdfUrl":"https://thongkephutho.nso.gov.vn/storage/manager/baocao_sltk/9mofpGl-f5d43a66-152c-4ad1-bc3a-59ae73a35ce4.pdf","officialBodySha256":null,"table":"Biểu 8","printedPages":[111,118],"referenceDate":"2025-07-01","unit":"người","publicationStatus":"PUBLISHED_CENSUS_TABLE","priorEvidenceSha256":"ad8b8251c8f8a0220add2ae152d39b565ab4cb55c4a9a9427a9c3b7ee2ccb992","sourceReadMode":"Indexed published aggregate table and confirmed public release; raw PDF body not obtained","reuseStatus":"FACTUAL_PUBLISHED_STATISTICS_REVIEW_ONLY; no blanket commercial, full-publication, automatic collection or database rights","rightsDecision":"963/QĐ-CTK 25/12/2026 Arts20–21","rightsDecisionUrl":"https://www.nso.gov.vn/wp-content/uploads/2026/12/QD-ban-hanh-quy-che-pho-bien-cung-cap-TTTK_F.pdf","statisticsLawUrl":"https://congbaocdn.chinhphu.vn/180507251028987904/2026/3/31/469122-1774862188_v1_1774919264_signed.pdf#page=30"});
export const PHU_THO_GEO=Object.freeze({"scheme":"VN_ADMIN_2025_QD19","effective":"2025-07-01","level":"commune","parentProvinceCode":"25","parentProvinceName":"Tỉnh Phú Thọ","signedDirectoryUrl":"https://congbaocdn.chinhphu.vn/CongBaoCP/VanBan/2025/6/45430/57438-1-2025919-92019-2025-qd-ttg.pdf?download=1","signedDirectoryBodySha256":null});
export const PHU_THO_METRIC=Object.freeze({"family":"RURAL_LABOUR_STOCK","sourceScope":"Số lao động nông thôn tại thời điểm 01/7/2025 phân theo ngành kinh tế","categoryEdition":"2025 rural census, 2026-07 publication, Biểu 8 source labels","vsicEdition":null,"vsicCode":null,"historicalComparison":"HOLD_DIFFERENT_SOURCE_SCOPE_PRINTED_PAGE_37","actualOriginDestination":false,"actualCurrentTransition":false});
export const PHU_THO_KEYS=Object.freeze(["total","agriculture","forestry","fishery","industry","construction","trade","transport","otherServices"]);
export const PHU_THO_LABELS=Object.freeze(["Tổng số","Nông nghiệp","Lâm nghiệp","Thủy sản","Công nghiệp","Xây dựng","Thương mại","Vận tải","Dịch vụ khác còn lại"]);
const rowColumns=["sourceSerial","currentCommuneCode","sourceLabel","printedPage","legalGazettePdfPage","legalGazetteTextLine","values"],schema='atlas.phu-tho-rural-stock-factual-review/v1';
const same=(a,b)=>JSON.stringify(a)===JSON.stringify(b);
const shape=(x,ks)=>x!==null&&typeof x==='object'&&!Array.isArray(x)&&Object.keys(x).length===ks.length&&ks.every(k=>Object.hasOwn(x,k));
const count=x=>Number.isSafeInteger(x)&&x>=0;
const held=()=>({status:'HELD',rows:[],province:null,sourceRows:0,actualVerifiedRows:0});
export function normalizePhuThoFacts(s){
 if(!shape(s,['schema','source','geography','metric','columnKeys','columnLabels','rowColumns','rows','province'])||s.schema!==schema||!same(s.source,PHU_THO_SOURCE)||!same(s.geography,PHU_THO_GEO)||!same(s.metric,PHU_THO_METRIC)||!same(s.columnKeys,PHU_THO_KEYS)||!same(s.columnLabels,PHU_THO_LABELS)||!same(s.rowColumns,rowColumns)||!Array.isArray(s.rows)||s.rows.length!==148||!same(s.province,[1530023,750940,15487,5433,317333,136663,103922,38293,161952]))return held();
 const codes=new Set(),labels=new Set(),serials=new Set(),sums=Array(9).fill(0),rows=[];let numeric=0,dash=0,blank=0,communes=0,wards=0;
 for(const r of s.rows){
  if(!Array.isArray(r)||r.length!==7)return held();
  const [serial,code,label,page,legalPage,legalLine,values]=r;
  if(typeof serial!=='string'||!/^\d{3}$/.test(serial)||Number(serial)<1||Number(serial)>148||typeof code!=='string'||!/^\d{5}$/.test(code)||typeof label!=='string'||label!==label.trim()||label.length>80||!/^(?:Xã|Phường) [^<>\u0000-\u001f]+$/u.test(label)||!Number.isInteger(page)||page<111||page>118||!Number.isInteger(legalPage)||legalPage<51||legalPage>57||!Number.isInteger(legalLine)||legalLine<1||!Array.isArray(values)||values.length!==9||codes.has(code)||labels.has(label)||serials.has(serial))return held();
  codes.add(code);labels.add(label);serials.add(serial);
  const ward=label.startsWith('Phường ');
  if(ward){wards++;if(values.some(v=>v!==null))return held()}
  else{communes++;if(!count(values[0])||values.some(v=>!count(v)&&v!=='-')||values.slice(1).reduce((n,v)=>typeof v==='number'?n+v:n,0)!==values[0])return held()}
  for(const [i,v] of values.entries()){if(count(v)){numeric++;sums[i]+=v}else if(v==='-')dash++;else if(v===null)blank++;else return held()}
  rows.push({serial,code,label,kind:ward?'ward':'commune',printedPage:page,pdfPage:page+2,legalGazettePdfPage:legalPage,legalGazetteTextLine:legalLine,values:[...values],sourceStatus:ward?'SOURCE_BLANK_ALL_FIELDS':'PUBLISHED_RURAL_STOCK',sourceScope:'VN_ADMIN_2025_QD19/25/2025-07-01'});
 }
 if(codes.size!==148||communes!==133||wards!==15||numeric!==1177||dash!==20||blank!==135||!same(sums,s.province))return held();
 return {status:'READY_FACTUAL_REVIEW_ONLY',sourceRows:148,numericSourceCells:numeric,explicitDashCells:dash,blankSourceCells:blank,communeNumericRows:communes,wardBlankRows:wards,actualVerifiedRows:0,sourceRawPayloadSha256:PHU_THO_RAW_PAYLOAD_SHA,officialBodySha256:null,province:[...s.province],rows};
}
const sha=async(subtle,b)=>Array.from(new Uint8Array(await subtle.digest('SHA-256',b)),x=>x.toString(16).padStart(2,'0')).join('');
export async function loadPinnedPhuThoFacts(raw,subtle){
 try{if(typeof raw!=='string'||!subtle||typeof subtle.digest!=='function')return held();const b=new TextEncoder().encode(raw);if(b.byteLength<1||b.byteLength>50000||await sha(subtle,b)!==PHU_THO_RAW_PAYLOAD_SHA)return held();return normalizePhuThoFacts(JSON.parse(raw))}catch{return held()}
}
export function selectPhuThoStockRow(result,code){
 if(result?.status!=='READY_FACTUAL_REVIEW_ONLY'||typeof code!=='string'||!/^\d{5}$/.test(code))return null;
 const matches=result.rows.filter(r=>r.code===code);return matches.length===1?matches[0]:null;
}
export function filterPhuThoStockRows(result,query){
 if(result?.status!=='READY_FACTUAL_REVIEW_ONLY'||typeof query!=='string'||query.length>80)return [];
 const q=query.trim().toLocaleLowerCase('vi');return q?result.rows.filter(r=>r.code.includes(q)||r.label.toLocaleLowerCase('vi').includes(q)):result.rows;
}
export function phuThoDisplayValue(value){
 if(count(value))return {kind:'published-integer',token:String(value),display:new Intl.NumberFormat('vi-VN').format(value)};
 if(value==='-')return {kind:'source-dash',token:'-',display:'-'};
 if(value===null)return {kind:'source-blank',token:null,display:'Chưa có số'};
 return {kind:'held',token:null,display:'Chưa xác minh'};
}
