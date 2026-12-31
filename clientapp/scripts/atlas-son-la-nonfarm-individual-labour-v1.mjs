// Same-year local establishment employment stock and a separate provincial source-sector marginal. No joint cells or flows.
export const SON_LA_LABOUR_RAW_SHA='4e28eafb2ae7d0b7c099c6fd71e1606e15f9b41405771be45310c6d571731227';
export const SON_LA_LABOUR_SOURCE=Object.freeze({"agency":"Thống kê tỉnh Sơn La","title":"Niên giám Thống kê tỉnh Sơn La năm 2025","publisherImprint":"Nhà xuất bản Kinh tế - Tài chính, 2026","publicationYear":2026,"publishedAt":null,"referenceDate":"2025-12-31","publicationStatus":"PRELIMINARY_2025","pdfUrl":"https://thongkesonla.nso.gov.vn/storage/manager/news/dix9m7u-43563494-1e1d-456e-8bd0-6024f109ad6c.pdf","officialBodySha256":null,"table111":{"printedPages":[338,339,340],"pdfPages":[159,160,161]},"table110":{"printedPages":[336,337],"pdfPages":[157,158]},"priorPack111Sha256":"aa01ee8c4095230e0de8dd3d685da257929adf9f18fdeecfe13db5b7e63e4ee1","priorPack110Sha256":"00bae7cc8d50190a078e9271de696bce23ec6e189ea76ab566e32ae449b75f7e","sourceReadMode":"Direct official PDF extracted table cells and prior verified factual packs; raw body bytes not retained; exact release day not verified","reuseStatus":"FACTUAL_PUBLISHED_STATISTICS_REVIEW_ONLY; no blanket commercial, full publication, automated collection or database rights","rightsDecision":"963/QĐ-CTK 25/12/2026 Arts20–21","rightsDecisionUrl":"https://www.nso.gov.vn/wp-content/uploads/2026/12/QD-ban-hanh-quy-che-pho-bien-cung-cap-TTTK_F.pdf","statisticsLawUrl":"https://congbaocdn.chinhphu.vn/180507251028987904/2026/3/31/469122-1774862188_v1_1774919264_signed.pdf#page=30"});
export const SON_LA_LABOUR_GEO=Object.freeze({"scheme":"VN_ADMIN_2025_QD19","effective":"2025-07-01","level":"commune","provinceCode":"14","provinceName":"Tỉnh Sơn La","districtCode":null,"signedDirectoryUrl":"https://congbaocdn.chinhphu.vn/CongBaoCP/VanBan/2025/6/45430/57438-1-2025919-92019-2025-qd-ttg.pdf#page=26","signedDirectoryAnchor":"Phụ lục II, tỉnh14, printed Công báo pages27–30 (919+920, 18/07/2025)","signedDirectoryBodySha256":null,"unitCount":75,"wardCount":8,"communeCount":67,"boundaryHistoricalRecast":null});
export const SON_LA_LABOUR_METRIC=Object.freeze({"family":"NONFARM_INDIVIDUAL_ESTABLISHMENT_LABOUR_STOCK","sourceLabel":"Số lao động trong các cơ sở kinh tế cá thể phi nông, lâm nghiệp và thủy sản tại thời điểm 31/12","period":"2025-12-31","measureKind":"employment_stock_in_specified_establishments","unit":"person","locationBasis":null,"wardDenominator":null,"sectorClassification":null,"sectorEdition":null,"sectorLevel":null,"sectorCode":null,"wardSectorJointCells":false,"actualOriginDestination":false,"actualCurrentTransition":false,"allEmployment":false,"actualUniqueIndividuals":false,"historicalWard":"2020–2024 source ellipses, 375 missing; do not replace with zero or backcast","dashMeaning":"Source foreword: no occurrence; '-' preserved in mining sector, used only as no contribution in arithmetic verification of published group sums","table110Scope":"Province-only separate marginal; no ward-sector distribution or sum of group/detail totals; total 59438 is corroborating same source, not additional stock","table72":"Different enterprise employment, preliminary 31/12/2024 on current labels with recast uncertainty, excluded"});
const schema='atlas.son-la-nonfarm-individual-labour-reference/v1',columns=["currentCommuneCode","exactSourceLabel","reportedPersons","printedPage","pdfPage"],marginColumns=["sourceGroup","level","rawSourceSectorLabel","reportedPersonsOrDash","printedPage","pdfPage"];
const expectedMargins=[["industry","group","Công nghiệp và xây dựng"],["industry","detail","Khai khoáng"],["industry","detail","Công nghiệp chế biến, chế tạo"],["industry","detail","Sản xuất và phân phối điện, khí đốt, nước nóng, hơi nước và điều hòa không khí"],["industry","detail","Cung cấp nước; hoạt động quản lý và xử lý rác thải"],["industry","detail","Xây dựng"],["trade-service","group","Thương mại, dịch vụ"],["trade-service","detail","Bán buôn; bán lẻ; sửa chữa ô tô, mô tô, xe máy và xe có động cơ khác"],["trade-service","detail","Vận tải, kho bãi"],["trade-service","detail","Dịch vụ, lưu trú và ăn uống"],["trade-service","detail","Thông tin truyền thông"],["trade-service","detail","Hoạt động tài chính, ngân hàng, bảo hiểm"],["trade-service","detail","Hoạt động kinh doanh bất động sản"],["trade-service","detail","Hoạt động chuyên môn, khoa học và công nghệ"],["trade-service","detail","Hoạt động hành chính và dịch vụ hỗ trợ"],["trade-service","detail","Giáo dục và đào tạo"],["trade-service","detail","Y tế và hoạt động cứu trợ xã hội"],["trade-service","detail","Nghệ thuật, vui chơi và giải trí"],["trade-service","detail","Hoạt động dịch vụ khác"]];
const shape=(x,ks)=>x!==null&&typeof x==='object'&&!Array.isArray(x)&&Object.keys(x).length===ks.length&&ks.every(k=>Object.hasOwn(x,k));
const same=(a,b)=>JSON.stringify(a)===JSON.stringify(b);
const exactCode=x=>typeof x==='string'&&/^\d{5}$/.test(x);
const held=()=>({status:'HELD',rows:[],provinceMargins:[],sourceRows:0,numericSourceCells:0,actualVerifiedRows:0,provinceTotal:null});
export function normalizeSonLaLabourFacts(s){
 if(!shape(s,['schema','source','geography','metric','rowColumns','rows','provinceMarginColumns','provinceMargins','provinceTotal'])||s.schema!==schema||!same(s.source,SON_LA_LABOUR_SOURCE)||!same(s.geography,SON_LA_LABOUR_GEO)||!same(s.metric,SON_LA_LABOUR_METRIC)||!same(s.rowColumns,columns)||!same(s.provinceMarginColumns,marginColumns)||!Array.isArray(s.rows)||s.rows.length!==75||!Array.isArray(s.provinceMargins)||s.provinceMargins.length!==19||s.provinceTotal!==59438)return held();
 const codes=new Set(),labels=new Set(),rows=[];let ward=0,commune=0,total=0;
 for(let i=0;i<s.rows.length;i++){
  const r=s.rows[i];if(!Array.isArray(r)||r.length!==5)return held();
  const [code,label,count,printedPage,pdfPage]=r,expectedPage=i<28?338:i<57?339:340;
  if(!exactCode(code)||typeof label!=='string'||label!==label.trim()||label.length>80||!/^(?:Xã|Phường) [^<>\u0000-\u001f]+$/u.test(label)||!Number.isSafeInteger(count)||count<=0||printedPage!==expectedPage||pdfPage!==printedPage-179||codes.has(code)||labels.has(label))return held();
  codes.add(code);labels.add(label);const kind=label.startsWith('Phường ')?'ward':'commune';if(kind==='ward')ward++;else commune++;total+=count;
  rows.push({code,label,kind,count,printedPage,pdfPage,sourceStatus:'PRELIMINARY_2025',sourceScope:'VN_ADMIN_2025_QD19/14/2025-07-01',metricFamily:'NONFARM_INDIVIDUAL_ESTABLISHMENT_LABOUR_STOCK'});
 }
 if(ward!==8||commune!==67||total!==s.provinceTotal)return held();
 const margins=[];let numeric=0,dashes=0;const groups=new Map(),sum=new Map();
 for(let i=0;i<s.provinceMargins.length;i++){
  const r=s.provinceMargins[i];if(!Array.isArray(r)||r.length!==6||!same(r.slice(0,3),expectedMargins[i]))return held();
  const [group,level,label,value,printedPage,pdfPage]=r,expectedPage=i<13?336:337;
  if(printedPage!==expectedPage||pdfPage!==printedPage-179)return held();
  if(value==='-'){if(i!==1||level!=='detail')return held();dashes++}else{if(i===1||!Number.isSafeInteger(value)||value<=0)return held();numeric++}
  if(level==='group'){groups.set(group,value)}else if(value!=='-'){sum.set(group,(sum.get(group)||0)+value)}
  margins.push({group,level,label,value,printedPage,pdfPage,kind:value==='-'?'source-dash':'published-count',scope:'PROVINCE_ONLY_SEPARATE_MARGIN'});
 }
 if(numeric!==18||dashes!==1||groups.size!==2||groups.get('industry')!==8059||groups.get('trade-service')!==51379||groups.get('industry')!==sum.get('industry')||groups.get('trade-service')!==sum.get('trade-service')||groups.get('industry')+groups.get('trade-service')!==s.provinceTotal)return held();
 return {status:'READY_FACTUAL_REVIEW_ONLY',rows,provinceMargins:margins,sourceRows:75,wardRows:ward,communeRows:commune,wardNumericCells:75,provinceMarginNumericCells:18,provinceMarginDashCells:1,numericSourceCells:93,provinceTotal:s.provinceTotal,actualVerifiedRows:0,sourceRawPayloadSha256:SON_LA_LABOUR_RAW_SHA,officialBodySha256:null};
}
const sha=async(subtle,b)=>Array.from(new Uint8Array(await subtle.digest('SHA-256',b)),x=>x.toString(16).padStart(2,'0')).join('');
export async function loadPinnedSonLaLabourFacts(raw,subtle){
 try{if(typeof raw!=='string'||!subtle||typeof subtle.digest!=='function')return held();const b=new TextEncoder().encode(raw);if(b.byteLength<1||b.byteLength>50000||await sha(subtle,b)!==SON_LA_LABOUR_RAW_SHA)return held();return normalizeSonLaLabourFacts(JSON.parse(raw))}catch{return held()}
}
export function selectSonLaLabourRow(result,code){
 if(result?.status!=='READY_FACTUAL_REVIEW_ONLY'||!exactCode(code))return null;
 const matches=result.rows.filter(r=>r.code===code);return matches.length===1?matches[0]:null;
}
export function filterSonLaLabourRows(result,query){
 if(result?.status!=='READY_FACTUAL_REVIEW_ONLY'||typeof query!=='string'||query.length>80)return [];
 const q=query.trim().toLocaleLowerCase('vi');return result.rows.filter(r=>!q||r.code.includes(q)||r.label.toLocaleLowerCase('vi').includes(q));
}
