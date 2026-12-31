// Cao Bằng published 2025 BHTN participant counts, not unemployment or worker flows.
export const CAO_BANG_BHTN_SHA='25ae44c6403be76a12ccd913bbf94cb76ec3527c41b5936877b65bdf42024029';
export const CAO_BANG_BHTN_PRIOR_SHA='0fad56b4785079dea3f7c75fe4d936db88581936268a25c53dded36756654330';
export const CAO_BANG_BHTN_SCHEMA='atlas.cao-bang-bhtn-factual-review/v1';
export const CAO_BANG_RELEASE='https://thongkecaobang.nso.gov.vn/nien-giam-thong-ke/nien-giam-thong-ke-tinh-cao-bang-nam-2025-1487.html';
export const CAO_BANG_PDF=CAO_BANG_RELEASE+'?download=1&id=0';
export const CAO_BANG_GEO_URL='https://congbaocdn.chinhphu.vn/CongBaoCP/VanBan/2025/6/45430/57438-1-2025919-92019-2025-qd-ttg.pdf';
const missing={code:'01636',label:'Xã Bế Văn Đàn',persons:null},rawHeld={sourceLabel:'Xã Bé Văn Đàn',persons:210,communeCode:null,printedPage:163,sourceTextLine:7241};
const hist=[[2021,26953,'PUBLISHED'],[2022,27345,'PUBLISHED'],[2023,27587,'PUBLISHED'],[2024,27825,'PUBLISHED'],[2025,28830,'PRELIMINARY']];
const same=(a,b)=>JSON.stringify(a)===JSON.stringify(b),shape=(x,ks)=>x!==null&&typeof x==='object'&&!Array.isArray(x)&&Object.keys(x).length===ks.length&&ks.every(k=>Object.hasOwn(x,k));
const hold=()=>({status:'HELD',rows:[],heldSourceRow:null,unjoinedLegalDirectory:null,provinceContext:[],sourceRows:0,codedRows:0,numericSourceCells:0,codedNumericCells:0,tableTotal:null,codedSubtotal:null,actualVerifiedWorkerFlowRows:0});
function normalize(s){
 if(!shape(s,['schema','priorEvidenceSha256','source','geography','metric','rowColumns','rows','summary','held','provinceContext','gates'])||s.schema!==CAO_BANG_BHTN_SCHEMA||s.priorEvidenceSha256!==CAO_BANG_BHTN_PRIOR_SHA||s.source?.releaseDateTime!=='2026-06-30T05:03:00+07:00'||s.source.publicationUrl!==CAO_BANG_RELEASE||s.source.attachmentUrl!==CAO_BANG_PDF||s.source.table!=='49'||!same(s.source.printedPages,[162,163])||s.source.originalBodySha256!==null||s.source.rightsStatus!=='HOLD_AUTO_FETCH_AND_BULK_REUSE'||
 s.geography?.scheme!=='QD19/2025/QD-TTg Annex II'||s.geography.validFrom!=='2025-07-01'||s.geography.provinceCode!=='04'||s.geography.level!=='commune'||s.geography.legalPdfUrl!==CAO_BANG_GEO_URL||s.geography.legalBodySha256!==null||!same(s.geography.legalPrintedPages,[13,14,15])||
 s.metric?.referenceYear!==2025||s.metric.status!=='PRELIMINARY'||s.metric.unit!=='person'||s.metric.observationType!=='ADMINISTRATIVE_PARTICIPANT_STOCK'||s.metric.pointAsOf!==null||s.metric.locationBasis!==null||s.metric.denominator!==null||s.metric.sectorCode!==null||
 !same(s.rowColumns,['communeCodeOrNull','rawSourceLabel','reportedParticipantPersons','sourceTextLine','sourcePrintedPage'])||!Array.isArray(s.geography.directoryRows)||s.geography.directoryRows.length!==56||!Array.isArray(s.rows)||s.rows.length!==56||
 !same(s.held?.rawSourceRow,rawHeld)||!same(s.held.unjoinedLegalDirectory,missing)||s.held.status!=='HOLD_ALIAS_UNVERIFIED'||s.held.historicalLocalityValues!==null||s.held.originDestination!=='NOT_PUBLISHED'||!same(s.provinceContext?.rows,hist)||s.provinceContext.table!=='46'||s.provinceContext.printedPage!==156||!s.gates||Object.keys(s.gates).length!==7||Object.values(s.gates).some(v=>v!==false))return hold();
 const dir=new Map(),names=new Set();let ward=0,commune=0;
 for(const d of s.geography.directoryRows){if(!Array.isArray(d)||d.length!==3)return hold();const [code,name,page]=d;if(typeof code!=='string'||!/^\d{5}$/.test(code)||typeof name!=='string'||!name.trim()||dir.has(code)||names.has(name)||![13,14,15].includes(page))return hold();if(name.startsWith('Phường '))ward++;else if(name.startsWith('Xã '))commune++;else return hold();dir.set(code,{name,page});names.add(name)}
 if(ward!==3||commune!==53||dir.get('01636')?.name!==missing.label)return hold();
 const rows=[],codes=new Set(),sourceLabels=new Set();let total=0,coded=0,held=null;
 for(let i=0;i<s.rows.length;i++){
  const r=s.rows[i];if(!Array.isArray(r)||r.length!==5)return hold();const [code,label,persons,line,page]=r;
  if(typeof label!=='string'||sourceLabels.has(label)||!Number.isSafeInteger(persons)||persons<=0||line!==(i<28?7191+i:7232+i-28)||page!==(i<28?162:163))return hold();total+=persons;sourceLabels.add(label);
  if(code===null){if(held||!same(r,[null,rawHeld.sourceLabel,rawHeld.persons,rawHeld.sourceTextLine,rawHeld.printedPage]))return hold();held={...rawHeld,status:'HOLD_ALIAS_UNVERIFIED'};continue}
  if(typeof code!=='string'||codes.has(code)||code==='01636'||dir.get(code)?.name!==label)return hold();codes.add(code);coded+=persons;rows.push({code,label,persons,kind:label.startsWith('Phường ')?'ward':'commune',sourceLine:line,printedPage:page,legalPage:dir.get(code).page,sourceStatus:'PRELIMINARY_2025',historicalValue:null,sourceScope:'VN_ADMIN_2025_QD19/04/2025-07-01'});
 }
 if(!held||rows.length!==55||total!==28830||coded!==28620||!same([...dir.keys()].filter(code=>!codes.has(code)),['01636'])||s.summary.sourceTotal2025!==total||s.summary.exactCodedSubsetTotal!==coded||s.summary.sourceTotalIncludesHeld!==true)return hold();
 return {status:'READY_FACTUAL_REVIEW_ONLY',rows,heldSourceRow:held,unjoinedLegalDirectory:{...missing,status:'NO_VERIFIED_SOURCE_ROW'},provinceContext:hist.map(([year,persons,state])=>({year,persons,state,geoLevel:'province'})),tableTotal:total,codedSubtotal:coded,sourceRows:56,codedRows:55,numericSourceCells:56,codedNumericCells:55,heldNumericCells:1,sourceRawPayloadSha256:CAO_BANG_BHTN_SHA,actualVerifiedWorkerFlowRows:0};
}
export async function loadPinnedCaoBangBhtnFacts(raw,subtle){try{if(typeof raw!=='string'||!subtle||typeof subtle.digest!=='function')return hold();const b=new TextEncoder().encode(raw);if(!b.byteLength||b.byteLength>50000)return hold();const h=Array.from(new Uint8Array(await subtle.digest('SHA-256',b)),x=>x.toString(16).padStart(2,'0')).join('');return h===CAO_BANG_BHTN_SHA?normalize(JSON.parse(raw)):hold()}catch{return hold()}}
export function selectCaoBangBhtnRow(result,code){if(result?.status!=='READY_FACTUAL_REVIEW_ONLY'||typeof code!=='string'||!/^\d{5}$/.test(code))return null;const matches=result.rows.filter(r=>r.code===code);return matches.length===1?matches[0]:null}
export function filterCaoBangBhtnRows(result,query){if(result?.status!=='READY_FACTUAL_REVIEW_ONLY'||typeof query!=='string'||query.length>80)return [];const q=query.trim().toLocaleLowerCase('vi');return q?result.rows.filter(r=>r.code.includes(q)||r.label.toLocaleLowerCase('vi').includes(q)):result.rows}
