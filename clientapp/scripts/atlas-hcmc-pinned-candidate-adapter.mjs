// Pinned compact HCMC artifacts -> local candidate review only.
// No filesystem, network, DB, timer or production hook. Caller supplies four exact byte arrays.
import {createHash} from 'node:crypto';
import {geoKey,sourceKey,indicatorKey,boundaryKey,observationKey,validateGeoReviewBundle,planGeoReview,gates} from './atlas-geo-review-model-v2.mjs';
export const pins=Object.freeze({
 baseline:'d1bec90f8810afd1be1774d86d160da226cc1ddca652bbd0feee9cc15a2fda65',
 geography:'c9bd68461ed4ad8101ddddc00b8c38c843187fb294f19ccb6273dcb084213a0a',
 household:'be36c4f93e45acfa751f617bf5d1022eb4d1c9b4c9c74cf53b8a754154532b9f',
 enterprise:'d81201a836f6ea8d031644ac14cd6b60617b55587621bf64418985fad9eb881d'
});
const eq=(a,b)=>JSON.stringify(a)===JSON.stringify(b);
const fail=(condition,reason)=>{if(!condition)throw Error(reason)};
const txt=(s,max=400)=>typeof s==='string'&&s.trim()===s&&s.length>0&&s.length<=max&&!/[\u0000-\u001f\u007f]/.test(s);
const int=n=>Number.isSafeInteger(n)&&n>=0;
const officialQd='https://datafiles.chinhphu.vn/cpp/files/vbpq/2025/7/19ttg.signed.pdf';
const officialNq='https://xaydungchinhsach.chinhphu.vn/toan-van-nghi-quyet-so-1685-nq-ubtvqh15-sap-xep-cac-dvhc-cap-xa-cua-thanh-pho-ho-chi-minh-nam-2025-119250616211341304.htm';
const yearbookUrl='https://thongkehochiminh.gso.gov.vn/Niengiam/2024/Gui%20duyet_NIEN%20GIAM%20TPHCM%2025.7.25_In-171-252.pdf';
const expectedActivation=['applicationMount','productionIngestion','databaseWrite','modelTraining','automatedAnalysisOrDecision','crossVersionAllocation','labourODFlow','personalData'];
const held=reason=>({status:'HELD',reason,authority:'LOCAL_REVIEW_ONLY',actualVerifiedRows:0,allowDatabase:false,allowNetwork:false,allowWrites:false,allowForecast:false,allowODPublication:false,appliedChanges:0,gates:{...gates}});
function read(bytes,pin){
 fail(bytes instanceof Uint8Array&&bytes.byteLength>0&&bytes.byteLength<=2_000_000,'local-artifact-size');
 fail(createHash('sha256').update(bytes).digest('hex')===pin,'local-artifact-hash-mismatch');
 return JSON.parse(Buffer.from(bytes).toString('utf8'));
}
function baseArtifact(a){
 fail(a.artifactDate==='2026-12-30'&&eq(Object.keys(a.activation).sort(),[...expectedActivation].sort())&&expectedActivation.every(k=>a.activation[k]===false)&&a.sourceIntegrity.sourceBodiesPinned===false&&Array.isArray(a.sourceRegistry)&&a.sourceRegistry.every(s=>s.bodySha256===null),'artifact-gates-or-body-pin');
}
function geometry(base,compact){
 baseArtifact(compact);
 fail(compact.schemaVersion==='hcmc-administration-crosswalk-v1'&&compact.provinceNode.code==='79'&&compact.provinceNode.edition==='VN-QD19-2025-07-01'&&compact.geoNodeDefaults.edition===compact.provinceNode.edition&&compact.geoNodeDefaults.keyRecipe==='JSON.stringify([edition,level,code,validFrom,validToExclusive])'&&compact.geoNodeDefaults.validFrom==='2025-07-01'&&compact.geoNodeDefaults.validToExclusive===null&&compact.geoNodeDefaults.parentKey===compact.provinceNode.key,'geo-edition-or-parent');
 fail(eq(compact.directoryColumns,['code','label','unitType','annexPage','annexTextLine','crosswalkClause','crosswalkTextLine','relationStatus','partialOrRemainder','originGroups'])&&eq(compact.originGroupColumns,['relation','originLabelGroup','priorClauseRefs'])&&compact.crosswalkDefaults.originKey===null&&compact.crosswalkDefaults.allocation===null&&compact.crosswalkDefaults.oldCodeVerified===false,'compact-contract');
 const qd=compact.sourceRegistry.find(s=>s.key==='QĐ19-2025-PLII'),nq=compact.sourceRegistry.find(s=>s.key==='NQ1685-2025-ART1');
 fail(qd?.url===officialQd&&nq?.url===officialNq,'source-url-mismatch');
 const candidate=structuredClone(base);candidate.bundleVersion='20261230-HCMC-current-registry-additive-metadata';
 const province=candidate.geographies.find(x=>x.edition==='QD19-2025-07-01'&&x.level==='province'&&x.code==='79');
 const qdRef=candidate.sources.find(x=>x.url===officialQd&&x.role==='GEOGRAPHY_AUTHORITY');
 fail(province&&qdRef&&province.label===compact.provinceNode.label&&province.validFrom===compact.provinceNode.validFrom&&province.validToExclusive===compact.provinceNode.validToExclusive,'same-official-edition-alias-unverified');
 // Explicit alias from the exact same QĐ19 signed annex, not a boundary equivalence across different editions.
 const nqRef={family:'nq1685-admin-fulltext',version:nq.version,role:'GEOGRAPHY_AUTHORITY',url:nq.url,publisher:nq.publisher,documentDate:nq.documentDate,referencePeriod:null,bodySha256:null,rights:nq.rights};
 nqRef.key=sourceKey(nqRef);candidate.sources.push(nqRef);
 fail(compact.directoryRows.length===168,'registry-cardinality');
 const seen=new Set(),clauses=new Set(),types={ward:0,commune:0,special_zone:0};let partial=0,entire=0,unchanged=0,added=0,reused=0;
 const existing=new Map(candidate.geographies.map(x=>[x.key,x]));
 for(const row of compact.directoryRows){
  fail(Array.isArray(row)&&row.length===10,'registry-row-shape');
  const [code,label,unitType,page,line,clause,nqLine,status,partialFlag,groups]=row;
  fail(typeof code==='string'&&/^\d{5}$/.test(code)&&!seen.has(code)&&txt(label,200)&&Object.hasOwn(types,unitType)&&Number.isInteger(page)&&page>0&&int(line)&&Number.isInteger(clause)&&clause>=1&&clause<=164&&(clause===164||!clauses.has(clause))&&int(nqLine)&&typeof partialFlag==='boolean'&&Array.isArray(groups)&&groups.length>=1,'registry-identity');
  let groupPartial=false,groupUnchanged=false;
  const unresolved=[];
  for(const x of groups){
   fail(Array.isArray(x)&&x.length===3&&['ENTIRE_GROUP','PARTIAL_GROUP','REMAINDER_GROUP','UNCHANGED_GROUP'].includes(x[0])&&txt(x[1],160)&&Array.isArray(x[2])&&x[2].every(n=>Number.isInteger(n)&&n>=1&&n<=163&&n!==clause),'origin-group-unresolved');
   groupPartial||=['PARTIAL_GROUP','REMAINDER_GROUP'].includes(x[0]);groupUnchanged||=x[0]==='UNCHANGED_GROUP';
   unresolved.push(x[0]+': '+x[1]+(x[2].length?' (điều khoản trước '+x[2].join(',')+')':''));
  }
  fail(partialFlag===groupPartial&&(
    status==='BOUNDARY_CHANGE_WITH_PARTIAL_OR_REMAINDER'&&partialFlag&&!groupUnchanged&&clause<=163||
    status==='ENTIRE_GROUP_CLAUSE'&&!partialFlag&&!groupUnchanged&&clause<=163||
    status==='UNCHANGED_DECLARED'&&!partialFlag&&groupUnchanged&&clause===164
  ),'crosswalk-declaration-mismatch');
  seen.add(code);if(clause<=163)clauses.add(clause);types[unitType]++;
  if(groupPartial)partial++;else if(groupUnchanged)unchanged++;else entire++;
  const node={edition:province.edition,level:'commune',unitType,code,label,parentKey:province.key,validFrom:'2025-07-01',validToExclusive:null,validityBasis:'OPERATIONAL_INTERVAL',observedPeriod:'2025-07-01',sourceKeys:[qdRef.key,nqRef.key],sourceRef:'QĐ19 phụ lục II tỉnh79, mã '+code+', PDF trang '+page+', dòng '+line+'; NQ1685 Điều 1.'+clause+', dòng '+nqLine+' (metadata, body SHA chưa có).'};
  node.key=geoKey(node);
  if(existing.has(node.key)){const prior=existing.get(node.key);fail(prior.label===label&&prior.unitType===unitType&&prior.parentKey===province.key,'prior-geography-conflict');reused++;}
  else{candidate.geographies.push(node);added++;}
  const boundary={sourceKey:nqRef.key,effectiveDate:'2025-07-01',fromKeys:[],toKeys:[node.key],unresolvedLabels:unresolved,relation:groupUnchanged?'SAME_BOUNDARY':'BOUNDARY_CHANGE',complete:false,allocation:null,numericComparisonAllowed:false,sourceRef:'NQ1685 Điều 1.'+clause+', dòng '+nqLine+'; '+status+'; nhãn nhóm nguồn chưa phải khóa đơn vị cũ.'};boundary.key=boundaryKey(boundary);candidate.boundaryCases.push(boundary);
 }
 fail(types.ward===113&&types.commune===54&&types.special_zone===1&&partial===70&&entire===93&&unchanged===5&&clauses.size===163&&reused===2&&added===166,'registry-count-crosscheck');
 fail(compact.coverage.oldOriginKeysResolved===0&&compact.coverage.labourODRows===0&&compact.coverage.villageRows===0,'unsupported-coverage-claim');
 const review=planGeoReview(base,candidate);fail(review.status==='READY_LOCAL_REVIEW'&&review.changes.added_geos===166&&review.changes.added_boundaries===168&&review.counts.numericCandidates===0,'generic-v2-geo-review-held');
 return {candidate,review,count:{current:168,types,partial,entire,unchanged,added,reused,oldOriginKeysResolved:0},statusReport:compact.sourceRegistry.find(x=>x.key==='HCMC-retain-2026-09-11')};
}
const stocks=[
 {schema:'hcmc-historical-household-stock-2020-2024.v1',years:[2020,2021,2022,2023,2024],ids:['establishments','workers','female_workers'],tables:[114,116,118],kinds:['establishment_stock','workplace_stock','workplace_stock'],sourceUniverse:'Non-farm individual establishments as reported; no VSIC code assignment'},
 {schema:'hcmc-historical-enterprise-stock-2019-2023.v1',years:[2019,2020,2021,2022,2023],ids:['enterprises','enterprise_workers','enterprise_female_workers'],tables:[74,77,80],kinds:['enterprise_stock','workplace_stock','workplace_stock'],sourceUniverse:'Acting enterprises as reported; no VSIC code assignment'}
];
function stockRows(artifact,expected,dataSource){
 baseArtifact(artifact);
 fail(artifact.schemaVersion===expected.schema&&artifact.sourceIntegrity.sourceLabelJoinOnly===true&&artifact.periods.length===5&&artifact.metrics.length===3&&artifact.districtRows.length===22&&artifact.coverage.actualDistrictCells===330&&artifact.coverage.currentWardCells===0&&artifact.coverage.odRows===0,'stock-artifact-scope');
 const publication=artifact.sourceRegistry.find(s=>s.key==='HCMC-NGTK-2024-T74-77-80-114-116-118');
 fail(publication?.url===yearbookUrl,'stock-source-identity');
 const indicators=artifact.metrics.map((m,i)=>{
   fail(m.id===expected.ids[i]&&m.table===expected.tables[i]&&m.periodBasis==='year_end_stock'&&txt(m.label,200)&&txt(m.unit,100)&&txt(m.denominator,300)&&int(m.page),'exact-stock-metric');
   const ind={definitionEdition:'HCMC-NGTK-2024-T'+m.table,code:null,metric:m.label,measureKind:expected.kinds[i],geographyRole:'WORKPLACE',periodicity:'ANNUAL',unit:m.unit,denominator:m.denominator,definitionSourceKey:dataSource.key,sourceRef:'Yearbook 2024 table '+m.table+', printed page '+m.page+'; stock at 31 December.'};
   return {key:indicatorKey(ind),...ind};
 });
 const periods=artifact.periods;for(let i=0;i<5;i++)fail(periods[i].year===expected.years[i]&&periods[i].asOf===expected.years[i]+'-12-31'&&periods[i].status===(i===4?'PRELIMINARY':'PUBLISHED_NON_PRELIMINARY'),'exact-stock-period');
 const groupKeys=new Set(),labels=new Set(),rows=[],annotations=[],totals=expected.ids.map(()=>[0,0,0,0,0]);let subgroups=0;
 for(const d of artifact.districtRows){
  fail(txt(d.groupKey,200)&&txt(d.publishedLabel,200)&&!groupKeys.has(d.groupKey)&&!labels.has(d.publishedLabel)&&d.level==='district'&&d.periodGeographyBasis==='SOURCE_SNAPSHOT_ONLY'&&d.currentWardKey===null&&d.allocation===null,'historical-source-label-only');
  groupKeys.add(d.groupKey);labels.add(d.publishedLabel);
  if(d.historicalCodeAnnotation!==null){const a=d.historicalCodeAnnotation;fail(a.sourceSnapshotOnly===true&&a.notARecordKey===true&&typeof a.code==='string'&&/^\d{3}$/.test(a.code),'historical-annotation-not-key')}
  annotations.push({groupKey:d.groupKey,label:d.publishedLabel,historicalCodeAnnotation:d.historicalCodeAnnotation,codeUse:'SOURCE_ANNOTATION_ONLY',currentGeoKey:null});
  for(let i=0;i<3;i++){
   const metric=artifact.metrics[i],values=d.values[metric.id],ref=d.sourceRefs[metric.id];
   fail(Array.isArray(values)&&values.length===5&&values.every(int)&&ref.table===metric.table&&ref.printedPage===metric.page&&int(ref.sourceTextLine)&&txt(ref.sourceLabel,220),'stock-cell-shape');
   for(let j=0;j<5;j++){
    totals[i][j]+=values[j];const year=periods[j].year;
    const row={sourceKey:dataSource.key,indicatorKey:indicators[i].key,period:{start:year+'-01-01',endExclusive:(year+1)+'-01-01',basis:'annual',sourceLabel:'31/12/'+year+' (year-end stock)'},scope:{geoKey:null,geoAsOf:null,sourceGeoLabel:d.publishedLabel,sourceGeoEdition:'HCMC-NGTK-2024-published-district-group',industryKey:null,industryAsOf:null,sourceIndustryLabel:expected.sourceUniverse},unit:metric.unit,denominator:metric.denominator,value:values[j],status:j===4?'preliminary':'published',method:'DIRECT_PUBLISHED_STOCK',origin:null,destination:null,cohort:null,evidenceStatus:'METADATA_ONLY_CANDIDATE',sourceRef:'Yearbook table '+metric.table+', printed page '+ref.printedPage+', text line '+ref.sourceTextLine+', group '+d.groupKey+', year-end '+periods[j].asOf};
    rows.push({id:observationKey(row),...row});
   }
  }
  for(let j=0;j<5;j++){fail(d.values[expected.ids[2]][j]<=d.values[expected.ids[1]][j],'female-subgroup-not-within-total');subgroups++;}
 }
 for(let i=0;i<3;i++)for(let j=0;j<5;j++)fail(totals[i][j]===artifact.publishedCityTotals[expected.ids[i]].values[j],'district-city-total-mismatch');
 fail(rows.length===330&&new Set(rows.map(r=>r.id)).size===330,'stock-cell-cardinality');
 return {rows,indicators,annotations,crossChecks:{sums:15,subgroups}};
}
export function reviewPinnedHcmcArtifacts({baseline,geography,household,enterprise}){
 try{
  const base=read(baseline,pins.baseline),geo=read(geography,pins.geography),hh=read(household,pins.household),ent=read(enterprise,pins.enterprise);
  fail(validateGeoReviewBundle(base).status==='READY_LOCAL_REVIEW'&&base.mode==='METADATA_REFERENCE','baseline-v2-unverified');
  const current=geometry(base,geo);
  const ys=hh.sourceRegistry.find(x=>x.key==='HCMC-NGTK-2024-T74-77-80-114-116-118'),ys2=ent.sourceRegistry.find(x=>x.key===ys?.key);fail(ys&&ys2&&eq(ys,ys2)&&ys.url===yearbookUrl,'exact-yearbook-source');
  const ds={family:'hcmc-statistical-yearbook',version:'2024-edition',role:'DATA_PUBLICATION',url:ys.url,publisher:ys.publisher,documentDate:ys.documentDate,referencePeriod:'2024',bodySha256:null,rights:ys.rights};ds.key=sourceKey(ds);
  const h=stockRows(hh,stocks[0],ds),e=stockRows(ent,stocks[1],ds);
  const observations=[...h.rows,...e.rows];fail(new Set(observations.map(r=>r.id)).size===660,'combined-stock-identity');
  // Original V2 source host allowlist was sealed before this exact official yearbook host was found.
  // Preserve URL and source identity, never substitute a different official host just to pass.
  const historical={schema:'atlas.geo-observation-review/v2',bundleVersion:'HCMC-2024-yearbook-source-label-stock-review',asOf:'2026-12-30',mode:'CANDIDATE_OBSERVATIONS',coverage:'PARTIAL_NOT_COMPLETE',sources:[ds],geographies:[],industries:[],indicators:[...h.indicators,...e.indicators],boundaryCases:[],observations,gates:{...gates}};
  const generic=validateGeoReviewBundle(historical);
  fail(generic.status==='HELD'&&generic.reason==='source-identity','historical-host-gate-must-remain-held');
  return {status:'READY_SEPARATE_LOCAL_CANDIDATE_REVIEW',authority:'LOCAL_REVIEW_ONLY',actualVerifiedRows:0,allowDatabase:false,allowNetwork:false,allowWrites:false,allowForecast:false,allowODPublication:false,actualSourceBodyVerified:false,appliedChanges:0,gates:{...gates},pins:{...pins},
    geography:{...current,sourceEditionAlias:'VN-QD19-2025-07-01 -> QD19-2025-07-01 (same signed QĐ19 source and effective date only)',observedCurrentUnits:168},
    historical:{candidate:historical,genericV2Review:generic,reason:'Exact official yearbook host not in sealed V2 host allowlist; keep separate source-label candidates pending source-specific registry review. Body hashes unavailable; no actual verification or production.',householdCells:h.rows.length,enterpriseCells:e.rows.length,numericCandidates:observations.length,preliminaryCandidates:observations.filter(x=>x.status==='preliminary').length,crossChecks:{districtCityTotals:h.crossChecks.sums+e.crossChecks.sums,femaleSubgroups:h.crossChecks.subgroups+e.crossChecks.subgroups},historicalAnnotations:h.annotations,geoKeyJoins:0,industryCodeJoins:0,odCandidates:0}}
 }catch(e){return held(typeof e.message==='string'&&/^[a-z0-9-]{1,100}$/.test(e.message)?e.message:'pinned-artifact-unverified')}
}
