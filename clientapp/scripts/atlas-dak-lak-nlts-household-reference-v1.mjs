// Published Table49 household-type labour stock; source-only, no cross-table join.
export const DAK_LAK_NLTS_SHA='9b79b088db33c7b350d12c82183da9dad21045e511ed6f802f4e60924b84f172';
export const DAK_LAK_NLTS_PRIOR_SHA='59ac238928db87cae394f4931d3ee0baee8ea290f22291c2b5d42d47e5cd6a67';
export const DAK_LAK_NLTS_SCHEMA='atlas.dak-lak-nlts-household-factual-review/v1';
export const DAK_LAK_NLTS_URL='https://thongkedaklak.nso.gov.vn/storage/manager/an_pham/mG8xnzl-b1d8dd26-b537-422e-b524-5f12285d5d0e.pdf';
export const DAK_LAK_NLTS_GEO_URL='https://congbaocdn.chinhphu.vn/CongBaoCP/VanBan/2025/6/45430/57441-1-2025921-92219-2025-qd-ttg.pdf#page=27';
export const DAK_LAK_NLTS_COLUMNS=Object.freeze(['Tổng lao động nông, lâm nghiệp và thủy sản','Trong đó: Hộ nông nghiệp','Trong đó: Hộ lâm nghiệp','Trong đó: Hộ thủy sản']);
const unjoined=[['24217','Xã Ea Rốk'],['24250','Xã Ea Nuôl']];
const namesHeld=[{serial:50,sourceLabel:'Xã Ea Rók',status:'HOLD_ALIAS_UNVERIFIED'},{serial:55,sourceLabel:'Xã Ea Nuôi',status:'HOLD_ALIAS_UNVERIFIED'}];
const expectedTotals=[980973,816371,21853,32655],expectedCoded=[954401,792375,21843,32617];
const same=(a,b)=>JSON.stringify(a)===JSON.stringify(b);
const shape=(x,ks)=>x!==null&&typeof x==='object'&&!Array.isArray(x)&&Object.keys(x).length===ks.length&&ks.every(k=>Object.hasOwn(x,k));
const hold=()=>({status:'HELD',rows:[],heldSourceRows:[],unjoinedOfficialCodes:[],provinceContext:[],sourceRows:0,codedRows:0,numericSourceCells:0,codedNumericCells:0,blankCells:0,actualVerifiedWorkerFlowRows:0});
const sums=rs=>Array.from({length:4},(_,i)=>rs.reduce((s,r)=>s+(Number.isSafeInteger(r.values[i])?r.values[i]:0),0)); // observed cells only; null stays null, not an imputed zero
function normalize(s){
 if(!shape(s,['schema','priorEvidenceSha256','source','table','geography','rowColumns','rows','provinceContext','unjoinedOfficialCodes','heldSourceLabels','limits','gates'])||s.schema!==DAK_LAK_NLTS_SCHEMA||s.priorEvidenceSha256!==DAK_LAK_NLTS_PRIOR_SHA||
 s.source?.url!==DAK_LAK_NLTS_URL||s.source.coverEdition!=='2026-06'||s.source.publicationDay!==null||s.source.referenceDate!=='2025-07-01'||s.source.bodySha256!==null||s.source.officialFinalStatus!=='FINAL_PUBLISHED; exact release day unknown'||s.table?.number!==49||s.table.anchor!==DAK_LAK_NLTS_URL+'#page=180'||
 !same(s.table.columns,['totalPeople','agricultureHouseholdPeople','forestryHouseholdPeople','fisheryHouseholdPeople'])||!same(s.table.units,['người','người','người','người'])||
 !same(s.rowColumns,['sourceSerial','rawSourceLabelOverrideOrNull','validatedGeographyDirectoryIndex1BasedOrNull','sourceTextLine','observations'])||
 s.geography?.scheme!=='VN_ADMIN_2025_QD19'||s.geography.level!=='commune'||s.geography.parentProvinceCode!=='66'||s.geography.effective!=='2025-07-01'||s.geography.legalGazette!==DAK_LAK_NLTS_GEO_URL||s.geography.legalBodySha256!==null||
 !Array.isArray(s.geography.directoryRows)||s.geography.directoryRows.length!==102||!Array.isArray(s.rows)||s.rows.length!==102||!same(s.provinceContext,expectedTotals)||!same(s.unjoinedOfficialCodes,unjoined)||!same(s.heldSourceLabels,namesHeld)||!s.gates||Object.keys(s.gates).length!==11||Object.values(s.gates).some(x=>x!==false))return hold();
 const dir=s.geography.directoryRows,codes=new Set(),labels=new Set();let ward=0,commune=0;
 for(const d of dir){if(!Array.isArray(d)||d.length!==5)return hold();const [code,name,indexed,legalLine,legalPage]=d;
  if(typeof code!=='string'||!/^\d{5}$/.test(code)||typeof name!=='string'||!name.trim()||codes.has(code)||labels.has(name)||!Number.isSafeInteger(legalLine)||!Number.isSafeInteger(legalPage)||legalPage<29||legalPage>33)return hold();
  if(name.startsWith('Phường '))ward++;else if(name.startsWith('Xã '))commune++;else return hold();
  if(indexed!==null&&!same([code,name,indexed],['24313','Xã Cư Pơng','Xã Cư Pong'])&&!same([code,name,indexed],['24316','Xã Pơng Drang','Xã Pong Drang']))return hold();
  codes.add(code);labels.add(name);
 }
 if(ward!==14||commune!==88||dir.filter(x=>x[2]!==null).length!==2)return hold();
 const mapped=[],heldSourceRows=[],indexes=new Set(),sourceLines=new Set();let numeric=0,blank=0,codedNumeric=0;
 for(let i=0;i<s.rows.length;i++){
  const raw=s.rows[i];if(!Array.isArray(raw)||raw.length!==5)return hold();const [serial,override,index,line,values]=raw;
  if(serial!==i+1||!Number.isSafeInteger(line)||sourceLines.has(line)||line<7262||line>7385||!Array.isArray(values)||values.length!==4||!Number.isSafeInteger(values[0])||values[0]<=0)return hold();
  if(values.some((v,j)=>v===null?j===0:!Number.isSafeInteger(v)||v<0||v>values[0]))return hold();
  const observed=values.filter(Number.isSafeInteger);numeric+=observed.length;blank+=values.filter(x=>x===null).length;
  if(observed.slice(1).reduce((a,b)=>a+b,0)>values[0])return hold();sourceLines.add(line);
  if(index===null){const h=namesHeld.find(x=>x.serial===serial&&x.sourceLabel===override);if(!h)return hold();heldSourceRows.push({id:'source-'+serial,sourceSerial:serial,sourceLabel:override,code:null,sourceLine:line,values:[...values],status:'HOLD_ALIAS_UNVERIFIED'});continue}
  if(override!==null||!Number.isSafeInteger(index)||index<1||index>dir.length||indexes.has(index))return hold();const [code,label,indexed,legalLine,legalPage]=dir[index-1];
  if(unjoined.some(x=>x[0]===code))return hold();indexes.add(index);codedNumeric+=observed.length;
  mapped.push({code,label,kind:label.startsWith('Phường ')?'ward':'commune',sourceSerial:serial,sourceLine:line,legalLine,legalPage,values:[...values],sourceState:'PUBLISHED_FINAL',scope:'VN_ADMIN_2025_QD19/66/2025-07-01',legalMatch:indexed===null?'EXACT_TEXT':'OFFICIAL_IMAGE_CORROBORATION'});
 }
 if(indexes.size!==100||heldSourceRows.length!==2||numeric!==390||codedNumeric!==382||blank!==18||!same(sums([...mapped,...heldSourceRows]),expectedTotals)||!same(sums(mapped),expectedCoded)||!same(dir.filter((_,i)=>!indexes.has(i+1)).map(x=>[x[0],x[1]]),unjoined))return hold();
 return {status:'READY_FACTUAL_REVIEW_ONLY',rows:mapped,heldSourceRows,unjoinedOfficialCodes:unjoined.map(([code,label])=>({code,label,values:null,status:'NO_VERIFIED_SOURCE_ROW'})),provinceContext:expectedTotals.map((value,index)=>({index,value,scope:'province',state:'PUBLISHED_FINAL'})),sourceRows:102,codedRows:100,numericSourceCells:390,codedNumericCells:382,heldNumericCells:8,blankCells:18,sourceRawPayloadSha256:DAK_LAK_NLTS_SHA,actualVerifiedWorkerFlowRows:0};
}
export async function loadPinnedDakLakNltsFacts(raw,subtle){
 try {if(typeof raw!=='string'||!subtle||typeof subtle.digest!=='function')return hold();const b=new TextEncoder().encode(raw);if(!b.byteLength||b.byteLength>50000)return hold();const digest=Array.from(new Uint8Array(await subtle.digest('SHA-256',b)),x=>x.toString(16).padStart(2,'0')).join('');return digest===DAK_LAK_NLTS_SHA?normalize(JSON.parse(raw)):hold()}catch{return hold()}
}
export function selectDakLakNltsRow(result,code){if(result?.status!=='READY_FACTUAL_REVIEW_ONLY'||typeof code!=='string'||!/^\d{5}$/.test(code))return null;const matches=result.rows.filter(x=>x.code===code);return matches.length===1?matches[0]:null}
export function filterDakLakNltsRows(result,query){if(result?.status!=='READY_FACTUAL_REVIEW_ONLY'||typeof query!=='string'||query.length>80)return [];const q=query.trim().toLocaleLowerCase('vi');return q?result.rows.filter(r=>r.code.includes(q)||r.label.toLocaleLowerCase('vi').includes(q)):result.rows}
