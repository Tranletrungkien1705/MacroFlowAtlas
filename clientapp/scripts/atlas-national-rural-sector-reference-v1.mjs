// Pinned published rural labour stock only: no ward inference, cross-source joins or worker flows.
export const NATIONAL_RURAL_RAW_SHA='82ed43231ebce7e087cf91ff37d14e876d45c3302f52b07e1978d51fb52a3f9d';
export const NATIONAL_RURAL_SOURCE=Object.freeze({"issuer":"Ban Chỉ đạo TĐTNN 2025 Trung ương / Cục Thống kê","title":"Kết quả Tổng điều tra nông thôn, nông nghiệp năm 2025","coverEdition":"2026-03","releaseDay":null,"releaseUrl":"https://www.nso.gov.vn/default/2026/03/ket-qua-tong-dieu-tra-nong-thon-nong-nghiep-nam-2025/","pdfUrl":"https://www.nso.gov.vn/wp-content/uploads/2026/03/Ket-qua-chinh-thuc-Tong-dieu-tra-NTNN2025.pdf","table":8,"printedPages":[78,79,80],"referenceDate":"2025-07-01","unit":"người","officialStatus":"OFFICIAL_FINAL_PUBLISHED","officialBodySha256":null,"priorEvidenceSha256":"d64a56905dceaeb1f89bf78597a1f157338ca51261650f0754143b534fa27254","sourceReadMode":"Published official aggregate Table 8 extracted text, printed pages 78–80; raw PDF bytes and physical page offset not pinned","scopeNote":"Foreword printed4 explicitly distinguishes pre-July-1 units for historic comparison and supplementary collection for new units at July1. Table8 PartII SectionI and 34 current province labels. National publication as source, exact local questionnaire age/coverage unresolved; do not equate to LFS.","reuseStatus":"FACTUAL_PUBLISHED_STATISTICS_REVIEW_ONLY; HOLD commercial redistribution, complete-publication, automatic collection or database rights","rightsDecision":"963/QĐ-CTK 25/12/2026 Arts20–21","rightsDecisionUrl":"https://www.nso.gov.vn/wp-content/uploads/2026/12/QD-ban-hanh-quy-che-pho-bien-cung-cap-TTTK_F.pdf","statisticsLawUrl":"https://congbaocdn.chinhphu.vn/180507251028987904/2026/3/31/469122-1774862188_v1_1774919264_signed.pdf#page=30"});
export const NATIONAL_RURAL_GEO=Object.freeze({"scheme":"VN_ADMIN_2025_QD19","effective":"2025-07-01","level":"province","officialLegalUrl":"https://congbaocdn.chinhphu.vn/CongBaoCP/VanBan/2025/6/45430/57438-1-2025919-92019-2025-qd-ttg.pdf?download=1","annex":"I","legalTextLines":[91,126],"officialBodySha256":null,"sourceNormalization":"Remove initial legal Tỉnh/Thành phố and PDF footer only; exact case/accents; TP. Hồ Chí Minh explicit source abbreviation; code values as strings.","legacyGeographyEdition":null});
export const NATIONAL_RURAL_METRIC=Object.freeze({"family":"RURAL_LABOUR_STOCK","sourceScope":"Số lao động nông thôn tại thời điểm 01/7/2025 phân theo ngành kinh tế","categoryScheme":"SOURCE_TABLE8_CATEGORY_LABELS","categoryEdition":"Census 2025 official national publication 2026-03","categoryLevel":"source group","vsicEdition":null,"vsicCode":null,"ageCoverage":null,"lfsDenominator":null,"actualOriginDestination":false,"actualCurrentTransition":false,"wardDerivedNumbers":false,"actualRecruitment":false,"crossPublicationComparison":false,"automaticRefresh":false,"dbIngest":false});
export const NATIONAL_RURAL_KEYS=Object.freeze(["total","agriculture","forestry","fishery","industry","construction","trade","transport","otherServices"]);
export const NATIONAL_RURAL_LABELS=Object.freeze(["Tổng số","Nông nghiệp","Lâm nghiệp","Thủy sản","Công nghiệp","Xây dựng","Thương mại","Vận tải","Dịch vụ khác còn lại"]);
export const NATIONAL_RURAL_COMPARISON=Object.freeze([{"provinceCode":"25","existingPack":"AD8B8251C8F8A0220ADD2AE152D39B565AB4CB55C4A9A9427A9C3B7EE2CCB992","nationalSourceTotal":1483987,"provincialCurrentTable8Total":1530023,"provincialComparisonPartIIP37":1483987,"reason":"Source scope/version/recast equivalence unverified; do not assume revision or correction; no use for normalization or provincial/ward scaling. Retain both independent evidence."},{"provinceCode":"37","sourceTotal":1454154,"requestedLocality":"Phường Duy Tân, Ninh Bình (former Châu Giang part)","localMetric":null,"reason":"Province aggregate isn't ward data; rural table cannot infer urban ward values."},{"provinceCode":"79","sourceTotal":1366452,"localMetric":null,"reason":"Citywide rural segment is not old city all workers or actual ward data."}]);
const schema='atlas.national-rural-sector-factual-review/v1',columns=["provinceCode","sourceLabel","legalFullName","gazetteTextLine","gazettePdfPageZeroBased","sourceRegionLabel","9observations"],regionLabels=["Đồng bằng sông Hồng","Trung du và miền núi phía Bắc","Bắc Trung Bộ","Duyên hải Nam Trung Bộ và Tây Nguyên","Đông Nam Bộ","Đồng bằng sông Cửu Long"],provinceCodes=["01","24","22","31","33","37","04","08","15","19","20","25","11","12","14","38","40","42","44","46","48","51","52","56","66","68","80","75","79","86","82","91","92","96"];
const same=(a,b)=>JSON.stringify(a)===JSON.stringify(b);
const shape=(x,ks)=>x!==null&&typeof x==='object'&&!Array.isArray(x)&&Object.keys(x).length===ks.length&&ks.every(k=>Object.hasOwn(x,k));
const count=x=>Number.isSafeInteger(x)&&x>=0;
const values=x=>Array.isArray(x)&&x.length===9&&x.every(count)&&x.slice(1).reduce((a,b)=>a+b,0)===x[0];
const add=(a,b)=>a.map((x,i)=>x+b[i]);
const held=()=>({status:'HELD',rows:[],regions:[],national:null,provinceRows:0,provinceNumericCells:0,contextNumericCells:0,actualVerifiedRows:0});
function normalize(s){
 if(!shape(s,['schema','source','geography','metric','columnKeys','columnLabels','rowColumns','provinceRows','regionalContext','countryContext','comparisonHolds'])||s.schema!==schema||!same(s.source,NATIONAL_RURAL_SOURCE)||!same(s.geography,NATIONAL_RURAL_GEO)||!same(s.metric,NATIONAL_RURAL_METRIC)||!same(s.columnKeys,NATIONAL_RURAL_KEYS)||!same(s.columnLabels,NATIONAL_RURAL_LABELS)||!same(s.rowColumns,columns)||!same(s.comparisonHolds,NATIONAL_RURAL_COMPARISON)||!Array.isArray(s.provinceRows)||s.provinceRows.length!==34||!Array.isArray(s.regionalContext)||s.regionalContext.length!==6||!values(s.countryContext))return held();
 const byRegion=new Map(regionLabels.map(x=>[x,Array(9).fill(0)])),codes=new Set(),names=new Set(),lines=new Set(),rows=[];
 for(const r of s.provinceRows){
  if(!Array.isArray(r)||r.length!==7)return held();
  const [code,sourceLabel,legalLabel,line,page,region,v]=r;
  if(typeof code!=='string'||!provinceCodes.includes(code)||codes.has(code)||typeof legalLabel!=='string'||!(/^(?:Tỉnh|Thành phố) [^<>\u0000-\u001f]+$/u.test(legalLabel))||names.has(legalLabel)||typeof sourceLabel!=='string'||sourceLabel!==(code==='79'?'TP. Hồ Chí Minh':legalLabel.replace(/^(?:Tỉnh|Thành phố) /u,''))||!Number.isSafeInteger(line)||line<91||line>126||lines.has(line)||page!==(line<=111?3:4)||!byRegion.has(region)||!values(v))return held();
  codes.add(code);names.add(legalLabel);lines.add(line);byRegion.set(region,add(byRegion.get(region),v));
  rows.push({code,sourceLabel,legalLabel,gazetteTextLine:line,gazettePdfPageZeroBased:page,regionLabel:region,values:v.slice(),geoLevel:'province',referenceDate:'2025-07-01'});
 }
 if(codes.size!==34)return held();
 const regions=[];let total=Array(9).fill(0);
 for(let i=0;i<regionLabels.length;i++){
  const r=s.regionalContext[i];if(!Array.isArray(r)||r.length!==2||r[0]!==regionLabels[i]||!values(r[1])||!same(r[1],byRegion.get(r[0])))return held();
  regions.push({label:r[0],values:r[1].slice(),geoLevel:'source-region-label'});total=add(total,r[1]);
 }
 if(!same(total,s.countryContext)||s.countryContext[0]!==31772505)return held();
 return {status:'READY_FACTUAL_REVIEW_ONLY',rows,regions,national:{label:'Toàn quốc',values:s.countryContext.slice(),geoLevel:'country'},provinceRows:34,provinceNumericCells:306,contextNumericCells:63,actualVerifiedRows:0,sourceRawPayloadSha256:NATIONAL_RURAL_RAW_SHA,officialBodySha256:null};
}
export async function loadPinnedNationalRuralFacts(raw,subtle){
 try{if(typeof raw!=='string'||!subtle||typeof subtle.digest!=='function')return held();const b=new TextEncoder().encode(raw);if(b.byteLength<1||b.byteLength>40000)return held();const sha=Array.from(new Uint8Array(await subtle.digest('SHA-256',b)),x=>x.toString(16).padStart(2,'0')).join('');
  return sha===NATIONAL_RURAL_RAW_SHA?normalize(JSON.parse(raw)):held();
 }catch{return held()}
}
export function selectNationalRuralProvince(result,code){
 if(result?.status!=='READY_FACTUAL_REVIEW_ONLY'||typeof code!=='string'||!provinceCodes.includes(code))return null;
 const r=result.rows.filter(x=>x.code===code);return r.length===1?r[0]:null;
}
export function selectNationalRuralRegion(result,label){
 if(result?.status!=='READY_FACTUAL_REVIEW_ONLY'||typeof label!=='string'||!regionLabels.includes(label))return null;
 const r=result.regions.filter(x=>x.label===label);return r.length===1?r[0]:null;
}
export function filterNationalRuralProvinces(result,query){
 if(result?.status!=='READY_FACTUAL_REVIEW_ONLY'||typeof query!=='string'||query.length>80)return [];
 const q=query.trim().toLocaleLowerCase('vi');
 return q?result.rows.filter(r=>r.code.includes(q)||r.legalLabel.toLocaleLowerCase('vi').includes(q)||r.sourceLabel.toLocaleLowerCase('vi').includes(q)):result.rows;
}
