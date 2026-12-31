// Versioned geographic observation sidecar. Pure REVIEW ONLY: no source fetch, DB, scheduler, export or forecast.
import {VHLSS_FAMILY,isVhlssSource,isVhlssReviewObservation} from './atlas-vhlss-reference-contract-v1.mjs';
const schema='atlas.geo-observation-review/v2';
export const gates=Object.freeze({network:false,database:false,write:false,publish:false,forecast:false,automaticIngest:false,timer:false,sourceRightsDeployment:false});
const hosts=new Set(['portal.thongke.gov.vn','www.nso.gov.vn','thongkehcm.nso.gov.vn','www.gso.gov.vn','www.hochiminhcity.gov.vn','hochiminhcity.gov.vn','congbao.chinhphu.vn','datafiles.chinhphu.vn','congbaocdn.chinhphu.vn','xaydungchinhsach.chinhphu.vn','molisa.gov.vn','ts1.vieclamhcm.com.vn','webapps.ilo.org']);
const roles=new Set(['GEOGRAPHY_AUTHORITY','INDUSTRY_CLASSIFICATION','INDICATOR_DEFINITION','DATA_PUBLICATION']);
const modes=new Set(['METADATA_REFERENCE','CANDIDATE_OBSERVATIONS','SYNTHETIC_FIXTURE']);
const kinds=new Set(['establishment_stock','enterprise_stock','workplace_stock','financial_value','gross_local_production','advertised_vacancy_count','registered_jobseeker_count','reported_share','event_attendance','residence_migration_stock_5y','residence_migration_annual_count','origin_only_transition','od_worker_transition','od_residence_migration']);
const geoRoles=new Set(['WORKPLACE','LOCAL_PRODUCTION','ADVERTISED_WORKPLACE','REGISTERED_JOBSEEKER_GROUP','EVENT_VENUE','RESIDENCE','ORIGIN_ONLY','OD_ENDPOINTS','SOURCE_REPORT_GEOGRAPHY']);
const levels={country:new Set(['country']),province:new Set(['province','municipality']),district:new Set(['district','town','city','urban_district']),commune:new Set(['commune','ward','township','special_zone'])};
const periodicity=new Set(['FIVE_YEAR_CENSUS','ANNUAL','QUARTERLY','MONTHLY','SOURCE_INTERVAL','EVENT','OTHER']);
const bases=new Set(['annual','quarter','month','ytd','five_year_census_round','as_of','event_interval','retrospective_window','matched_cohort','survey_year_anchor']);
const object=x=>x!==null&&typeof x==='object'&&!Array.isArray(x);
const shape=(x,keys)=>object(x)&&Object.keys(x).length===keys.length&&keys.every(k=>Object.hasOwn(x,k));
const txt=(x,max=800)=>typeof x==='string'&&x.trim()===x&&x.length>0&&x.length<=max&&!/[\u0000-\u001f\u007f]/.test(x);
const opt=(x,max)=>x===null||txt(x,max);
const sha=x=>typeof x==='string'&&/^[a-f0-9]{64}$/.test(x);
const day=x=>typeof x==='string'&&/^\d{4}-\d{2}-\d{2}$/.test(x)&&Number.isFinite(Date.parse(x+'T00:00:00Z'))&&new Date(x+'T00:00:00Z').toISOString().slice(0,10)===x;
const periodLabel=x=>typeof x==='string'&&/^\d{4}(?:-\d{2}(?:-\d{2})?)?$/.test(x)&&(x.length===4||x.length===7&&Number(x.slice(5,7))>=1&&Number(x.slice(5,7))<=12||x.length===10&&day(x));
const eq=(a,b)=>Object.is(a,b)||(Array.isArray(a)&&Array.isArray(b)&&a.length===b.length&&a.every((v,i)=>eq(v,b[i])))||(object(a)&&object(b)&&Object.keys(a).length===Object.keys(b).length&&Object.keys(a).every(k=>Object.hasOwn(b,k)&&eq(a[k],b[k])));
const gkey=g=>JSON.stringify([g.edition,g.level,g.code,g.validFrom,g.validToExclusive]);
export const geoKey=gkey,sourceKey=s=>JSON.stringify([s.family,s.version,s.role]),industryKey=c=>JSON.stringify([c.scheme,c.edition,c.level,c.code,c.validFrom,c.validToExclusive]);
export const indicatorKey=i=>JSON.stringify([i.definitionEdition,i.code,i.metric,i.measureKind,i.geographyRole]);
export const boundaryKey=c=>JSON.stringify([c.sourceKey,c.effectiveDate,c.fromKeys,c.toKeys,c.unresolvedLabels,c.relation]);
const endpointKey=e=>e===null?null:!object(e)?['INVALID']:[e.geoKey,e.geoAsOf,e.industryKey,e.industryAsOf,e.sourceGeoLabel,e.sourceGeoEdition,e.sourceIndustryLabel];
export const observationKey=r=>JSON.stringify([r.sourceKey,r.indicatorKey,r.period.start,r.period.endExclusive,r.period.basis,endpointKey(r.scope),r.unit,r.denominator,r.method,endpointKey(r.origin),endpointKey(r.destination),r.cohort]);
const result=(status,extra={})=>({schema:'atlas.geo-review-outcome/v2',status,authority:'LOCAL_REVIEW_ONLY',actualSourceBodyVerified:false,officialPublicationChecked:false,actualTimerStarted:false,actuallyScheduled:false,allowDatabase:false,allowWrites:false,allowNetwork:false,allowForecast:false,allowODPublication:false,canInferFlowFromStock:false,gates:{...gates},appliedChanges:0,...extra});
const held=reason=>result('HELD',{reason,requiresHumanReview:true});
const codeOk=(g)=>typeof g.code==='string'&&((g.level==='country'&&g.code==='VN')||(g.level==='province'&&/^\d{2}$/.test(g.code))||(g.level==='district'&&/^\d{3}$/.test(g.code))||(g.level==='commune'&&/^\d{5}$/.test(g.code)));
const interval=(from,to)=>day(from)&&(to===null||day(to)&&to>from);
const inInterval=(n,t)=>n.validityBasis==='OPERATIONAL_INTERVAL'&&day(t)&&t>=n.validFrom&&(n.validToExclusive===null||t<n.validToExclusive);
const industryAt=(n,t)=>day(t)&&t>=n.validFrom&&(n.validToExclusive===null||t<n.validToExclusive);
const legalScope=(n,t,geos)=>{const seen=new Set();while(n){if(seen.has(n.key)||!inInterval(n,t))return false;seen.add(n.key);if(n.parentKey===null)return n.level==='province'||n.level==='country';n=geos.get(n.parentKey)}return false};
const sourceFields=['key','family','version','role','url','publisher','documentDate','referencePeriod','bodySha256','rights'];
const geoFields=['key','edition','level','unitType','code','label','parentKey','validFrom','validToExclusive','validityBasis','observedPeriod','sourceKeys','sourceRef'];
const industryFields=['key','scheme','edition','level','code','label','validFrom','validToExclusive','sourceKey','sourceRef'];
const indicatorFields=['key','definitionEdition','code','metric','measureKind','geographyRole','periodicity','unit','denominator','definitionSourceKey','sourceRef'];
const boundaryFields=['key','sourceKey','effectiveDate','fromKeys','toKeys','unresolvedLabels','relation','complete','allocation','numericComparisonAllowed','sourceRef'];
const obsFields=['id','sourceKey','indicatorKey','period','scope','unit','denominator','value','status','method','origin','destination','cohort','sourceRef','evidenceStatus'];
const endpointFields=['geoKey','geoAsOf','sourceGeoLabel','sourceGeoEdition','industryKey','industryAsOf','sourceIndustryLabel'];
const periodFields=['start','endExclusive','basis','sourceLabel'];
function urlOk(s,mode){try{const u=new URL(s.url);if(u.protocol!=='https:'||u.username||u.password||u.port)return false;if(s.family===VHLSS_FAMILY)return mode==='CANDIDATE_OBSERVATIONS'&&isVhlssSource(s);return mode==='SYNTHETIC_FIXTURE'?u.hostname==='synthetic.invalid':hosts.has(u.hostname)}catch{return false}}
function exactDefinition(i){
 if(i.definitionEdition!=='TT148-2026-TT-BTC-ANNEX-II')return true;
 const allowed={
 X0201:[['establishment_stock','WORKPLACE','FIVE_YEAR_CENSUS'],['workplace_stock','WORKPLACE','FIVE_YEAR_CENSUS']],
 X0204:[['enterprise_stock','WORKPLACE','ANNUAL'],['workplace_stock','WORKPLACE','ANNUAL'],['financial_value','WORKPLACE','ANNUAL']],
 X0209:[['gross_local_production','LOCAL_PRODUCTION','ANNUAL']]
 };
 return allowed[i.code]?.some(x=>eq(x,[i.measureKind,i.geographyRole,i.periodicity]))===true;
}
function periodBounds(period){
 const a=new Date(period.start+'T00:00:00Z'),b=new Date(period.endExclusive+'T00:00:00Z'),month=a.getUTCMonth(),dom=a.getUTCDate(),year=a.getUTCFullYear();
 const next=(m)=>new Date(Date.UTC(year,month+m,1)).toISOString().slice(0,10);
 if(period.basis==='annual')return month===0&&dom===1&&period.endExclusive===next(12);
 if(period.basis==='quarter')return month%3===0&&dom===1&&period.endExclusive===next(3);
 if(period.basis==='month')return dom===1&&period.endExclusive===next(1);
 if(period.basis==='ytd')return month===0&&dom===1&&period.endExclusive<=next(12);
 if(period.basis==='as_of')return b-a===86400000;
 return true;
}
function parsed(bundle){
 if(!shape(bundle,['schema','bundleVersion','asOf','mode','coverage','sources','geographies','industries','indicators','boundaryCases','observations','gates'])||bundle.schema!==schema||!txt(bundle.bundleVersion,160)||!day(bundle.asOf)||!modes.has(bundle.mode)||bundle.coverage!=='PARTIAL_NOT_COMPLETE'||!eq(bundle.gates,gates))return {reason:'bundle-identity-or-gates'};
 if(!Array.isArray(bundle.sources)||bundle.sources.length<1||bundle.sources.length>120||!Array.isArray(bundle.geographies)||bundle.geographies.length>5000||!Array.isArray(bundle.industries)||bundle.industries.length>2000||!Array.isArray(bundle.indicators)||bundle.indicators.length>200||!Array.isArray(bundle.boundaryCases)||bundle.boundaryCases.length>10000||!Array.isArray(bundle.observations)||bundle.observations.length>20000)return {reason:'bundle-cardinality'};
 const sources=new Map(),geos=new Map(),industries=new Map(),indicators=new Map(),boundaries=new Map(),rows=new Map();
 for(const s of bundle.sources){
  if(!shape(s,sourceFields)||!txt(s.family,120)||!txt(s.version,160)||!roles.has(s.role)||s.key!==sourceKey(s)||sources.has(s.key)||!txt(s.url,1800)||!urlOk(s,bundle.mode)||!txt(s.publisher,240)||!(s.documentDate===null||day(s.documentDate)&&s.documentDate<=bundle.asOf)||!(s.referencePeriod===null||periodLabel(s.referencePeriod))||s.documentDate===null&&s.referencePeriod===null||!(s.bodySha256===null||sha(s.bodySha256))||!txt(s.rights,500))return {reason:'source-identity'};
  sources.set(s.key,s);
 }
 const geoSource=k=>sources.get(k)?.role==='GEOGRAPHY_AUTHORITY';
 for(const g of bundle.geographies){
  if(!shape(g,geoFields)||!txt(g.edition,160)||!Object.hasOwn(levels,g.level)||!levels[g.level].has(g.unitType)||!codeOk(g)||!txt(g.label,200)||!(g.parentKey===null||txt(g.parentKey,1000))||
   !['OPERATIONAL_INTERVAL','SOURCE_SNAPSHOT_ONLY'].includes(g.validityBasis)||(g.validityBasis==='OPERATIONAL_INTERVAL'?!interval(g.validFrom,g.validToExclusive):g.validFrom!==null||!(g.validToExclusive===null||day(g.validToExclusive))||!periodLabel(g.observedPeriod))||
   !(g.observedPeriod===null||periodLabel(g.observedPeriod))||!Array.isArray(g.sourceKeys)||!g.sourceKeys.length||g.sourceKeys.length>8||new Set(g.sourceKeys).size!==g.sourceKeys.length||!g.sourceKeys.every(geoSource)||!txt(g.sourceRef,700)||g.key!==geoKey(g)||geos.has(g.key))return {reason:'geography-identity-or-validity'};
  geos.set(g.key,g);
 }
 // No inferred parent or same-code match: same edition and legal hierarchy, each actual key distinct.
 for(const g of geos.values()){
  const parent=g.parentKey===null?null:geos.get(g.parentKey);
  if(g.level==='country'&&g.parentKey!==null||g.level==='province'&&g.parentKey!==null&&parent?.level!=='country'||g.level==='district'&&parent?.level!=='province'||g.level==='commune'&&!['district','province'].includes(parent?.level)||parent&&parent.edition!==g.edition||parent&&parent.key===g.key)return {reason:'geography-parent'};
  if(parent&&g.validityBasis==='OPERATIONAL_INTERVAL'&&parent.validityBasis==='OPERATIONAL_INTERVAL'&&(g.validFrom<parent.validFrom||parent.validToExclusive!==null&&(g.validToExclusive===null||g.validToExclusive>parent.validToExclusive)))return {reason:'geography-parent-validity'};
 }
 // Within a single edition, code+level cannot cover simultaneous legal intervals.
 const byIdentity=new Map();
 for(const g of geos.values()){const k=JSON.stringify([g.edition,g.level,g.code]);const old=byIdentity.get(k)||[];for(const x of old)if(g.validityBasis!=='OPERATIONAL_INTERVAL'||x.validityBasis!=='OPERATIONAL_INTERVAL'||(x.validToExclusive===null||g.validFrom<x.validToExclusive)&&(g.validToExclusive===null||x.validFrom<g.validToExclusive))return {reason:'overlapping-geography-identity'};old.push(g);byIdentity.set(k,old)}
 for(const c of bundle.industries){
  if(!shape(c,industryFields)||c.scheme!=='VSIC'||!['VSIC-2018','VSIC-2025'].includes(c.edition)||!Number.isInteger(c.level)||c.level<1||c.level>5||typeof c.code!=='string'||!(c.level===1?/^[A-Z]$/.test(c.code):new RegExp('^\\d{'+c.level+'}$').test(c.code))||!txt(c.label,200)||!interval(c.validFrom,c.validToExclusive)||sources.get(c.sourceKey)?.role!=='INDUSTRY_CLASSIFICATION'||!txt(c.sourceRef,700)||c.key!==industryKey(c)||industries.has(c.key))return {reason:'industry-edition-level-code'};
  industries.set(c.key,c);
 }
 for(const i of bundle.indicators){
  if(!shape(i,indicatorFields)||!txt(i.definitionEdition,160)||!opt(i.code,80)||!txt(i.metric,200)||!kinds.has(i.measureKind)||!geoRoles.has(i.geographyRole)||!periodicity.has(i.periodicity)||!opt(i.unit,120)||!opt(i.denominator,400)||!['INDICATOR_DEFINITION','DATA_PUBLICATION'].includes(sources.get(i.definitionSourceKey)?.role)||!txt(i.sourceRef,700)||i.key!==indicatorKey(i)||indicators.has(i.key)||!exactDefinition(i))return {reason:'indicator-definition-or-stock-flow-kind'};
  const expected={workplace_stock:'WORKPLACE',establishment_stock:'WORKPLACE',enterprise_stock:'WORKPLACE',gross_local_production:'LOCAL_PRODUCTION',advertised_vacancy_count:'ADVERTISED_WORKPLACE',registered_jobseeker_count:'REGISTERED_JOBSEEKER_GROUP',event_attendance:'EVENT_VENUE',residence_migration_stock_5y:'RESIDENCE',residence_migration_annual_count:'RESIDENCE',origin_only_transition:'ORIGIN_ONLY',od_worker_transition:'OD_ENDPOINTS',od_residence_migration:'OD_ENDPOINTS'}[i.measureKind];
  if(expected&&i.geographyRole!==expected)return {reason:'indicator-geography-role'};
  indicators.set(i.key,i);
 }
 for(const c of bundle.boundaryCases){
  if(!shape(c,boundaryFields)||!geoSource(c.sourceKey)||!day(c.effectiveDate)||!Array.isArray(c.fromKeys)||!Array.isArray(c.toKeys)||c.fromKeys.length+c.toKeys.length<1||c.fromKeys.length>100||c.toKeys.length>100||new Set([...c.fromKeys,...c.toKeys]).size!==c.fromKeys.length+c.toKeys.length||![...c.fromKeys,...c.toKeys].every(k=>geos.has(k))||!Array.isArray(c.unresolvedLabels)||c.unresolvedLabels.length>100||!c.unresolvedLabels.every(x=>txt(x,300))||!['SPLIT','MERGE','BOUNDARY_CHANGE','SAME_BOUNDARY','UNKNOWN'].includes(c.relation)||typeof c.complete!=='boolean'||c.complete&&(!c.fromKeys.length||!c.toKeys.length||c.unresolvedLabels.length)||c.allocation!==null||c.numericComparisonAllowed!==false||!txt(c.sourceRef,700)||c.key!==boundaryKey(c)||boundaries.has(c.key))return {reason:'boundary-crosswalk-identity-or-allocation'};
  for(const k of c.fromKeys){const g=geos.get(k);if(g.validityBasis==='OPERATIONAL_INTERVAL'&&g.validToExclusive!==c.effectiveDate)return {reason:'boundary-source-interval'}}
  for(const k of c.toKeys){const g=geos.get(k);if(g.validityBasis==='OPERATIONAL_INTERVAL'&&g.validFrom!==c.effectiveDate)return {reason:'boundary-target-interval'}}
  boundaries.set(c.key,c);
 }
 const exactEndpoint=(e,flow=false,worker=false)=>{
   if(!shape(e,endpointFields)||!opt(e.geoKey,1000)||!opt(e.sourceGeoLabel,250)||!opt(e.sourceGeoEdition,160)||!(e.geoAsOf===null||day(e.geoAsOf))||!opt(e.industryKey,1000)||!(e.industryAsOf===null||day(e.industryAsOf))||!opt(e.sourceIndustryLabel,200))return false;
   if(e.geoKey!==null){const geo=geos.get(e.geoKey);if(!geo||!day(e.geoAsOf)||!legalScope(geo,e.geoAsOf,geos)||e.sourceGeoLabel!==null||e.sourceGeoEdition!==null)return false;}
   else if(flow||!txt(e.sourceGeoLabel,250)||!txt(e.sourceGeoEdition,160)||e.geoAsOf!==null)return false;
   if(e.industryKey!==null){const c=industries.get(e.industryKey);if(!c||!day(e.industryAsOf)||!industryAt(c,e.industryAsOf)||e.sourceIndustryLabel!==null)return false;}
   if(e.industryKey===null&&e.industryAsOf!==null||worker&&e.industryKey===null)return false;
   return true;
 };
 if(bundle.mode==='METADATA_REFERENCE'&&bundle.observations.length)return {reason:'metadata-reference-has-observations'};
 for(const r of bundle.observations){
  if(!shape(r,obsFields)||sources.get(r.sourceKey)?.role!=='DATA_PUBLICATION'||!indicators.has(r.indicatorKey)||!shape(r.period,periodFields)||!interval(r.period.start,r.period.endExclusive)||r.period.endExclusive===null||!bases.has(r.period.basis)||!periodBounds(r.period)||!txt(r.period.sourceLabel,160)||!txt(r.unit,120)||!txt(r.denominator,400)||typeof r.value!=='number'||!Number.isFinite(r.value)||!['published','preliminary','estimated','source_reported'].includes(r.status)||!txt(r.sourceRef,700)||!['BODY_PINNED_REVIEW','METADATA_ONLY_CANDIDATE'].includes(r.evidenceStatus)||r.evidenceStatus==='BODY_PINNED_REVIEW'&&!sha(sources.get(r.sourceKey).bodySha256)||
   r.id!==observationKey(r)||rows.has(r.id))return {reason:'observation-identity-period-source'};
  const i=indicators.get(r.indicatorKey),kind=i.measureKind;
  // Only this pinned, source-labelled historical share family may use a survey-year anchor; no transfer dates, geo/VSIC or OD.
  const isVhlss=sources.get(r.sourceKey)?.family===VHLSS_FAMILY;
  if((isVhlss||r.period.basis==='survey_year_anchor')&&(!isVhlss||!isVhlssSource(sources.get(r.sourceKey))||!isVhlssReviewObservation(r,i)))return {reason:'vhlss-source-survey-anchor-held'};
  if(r.scope.geoKey!==null&&(r.scope.geoAsOf<r.period.start||r.scope.geoAsOf>=r.period.endExclusive))return {reason:'geographic-reference-outside-observation-period'};
  if(i.unit!==null&&i.unit!==r.unit||i.denominator!==null&&i.denominator!==r.denominator||kind!=='financial_value'&&r.value<0||kind==='reported_share'&&r.unit==='%'&&r.value>100||!exactEndpoint(r.scope))return {reason:'observation-unit-scope-value'};
  if(i.periodicity==='ANNUAL'&&r.period.basis!=='annual'||i.periodicity==='FIVE_YEAR_CENSUS'&&r.period.basis!=='five_year_census_round'||i.periodicity==='QUARTERLY'&&r.period.basis!=='quarter'||i.periodicity==='MONTHLY'&&r.period.basis!=='month')return {reason:'observation-period-definition'};
  if(['od_worker_transition','od_residence_migration','origin_only_transition'].includes(kind)){
   const worker=kind==='od_worker_transition';
   if(!txt(r.cohort,300)||!exactEndpoint(r.origin,true,worker)||r.evidenceStatus!=='BODY_PINNED_REVIEW'||
     (kind==='origin_only_transition'?r.destination!==null||r.method!=='DIRECT_PUBLISHED_ORIGIN_ONLY':!exactEndpoint(r.destination,true,worker)||!['DIRECT_PUBLISHED_OD','DIRECT_MATCHED_COHORT'].includes(r.method)))return {reason:'flow-endpoints-or-method-unproven'};
   if(r.origin.geoAsOf<r.period.start||r.origin.geoAsOf>=r.period.endExclusive||r.destination!==null&&(r.destination.geoAsOf<r.origin.geoAsOf||r.destination.geoAsOf>=r.period.endExclusive))return {reason:'flow-endpoint-time-mismatch'};
   if(worker){const a=industries.get(r.origin.industryKey),b=industries.get(r.destination.industryKey);if(a.edition!==b.edition||a.level!==b.level||r.origin.industryAsOf!==r.destination.industryAsOf)return {reason:'flow-industry-edition-mismatch'}}
  }else{
   const method=['reported_share'].includes(kind)?'DIRECT_PUBLISHED_SHARE':['advertised_vacancy_count','registered_jobseeker_count','event_attendance'].includes(kind)?'DIRECT_PUBLISHED_EVENT':'DIRECT_PUBLISHED_STOCK';
   if(r.origin!==null||r.destination!==null||r.cohort!==null||r.method!==method)return {reason:'nonflow-cannot-create-od'};
  }
  rows.set(r.id,r);
 }
 return {sources,geos,industries,indicators,boundaries,rows};
}
function safeParsed(bundle){try{return parsed(bundle)}catch{return {reason:'malformed-bundle'}}}
function stats(b,m){
 const rows=[...m.rows.values()],exactGeo=new Set(rows.filter(r=>r.scope.geoKey!==null).map(r=>r.scope.geoKey));
 return {sourceCount:m.sources.size,geographyRegistryCount:m.geos.size,exactLegalRegistryCount:[...m.geos.values()].filter(g=>g.validityBasis==='OPERATIONAL_INTERVAL').length,
   industryCount:m.industries.size,indicatorDefinitions:m.indicators.size,boundaryCases:m.boundaries.size,
   numericCandidates:rows.length,metadataOnlyCandidates:rows.filter(r=>r.evidenceStatus==='METADATA_ONLY_CANDIDATE').length,bodyPinnedCandidates:rows.filter(r=>r.evidenceStatus==='BODY_PINNED_REVIEW').length,
   registeredGeographiesWithCandidates:exactGeo.size,registeredGeographiesWithoutCandidates:m.geos.size-exactGeo.size,sourceLabelOnlyCandidates:rows.filter(r=>r.scope.geoKey===null).length,
   potentialODCandidates:rows.filter(r=>['od_worker_transition','od_residence_migration'].includes(m.indicators.get(r.indicatorKey).measureKind)).length,
   actualVerifiedRows:0,mode:b.mode,coverage:'PARTIAL_NOT_COMPLETE'};
}
export function validateGeoReviewBundle(bundle){const m=safeParsed(bundle);return m.reason?held(m.reason):result('READY_LOCAL_REVIEW',{requiresHumanReview:true,counts:stats(bundle,m),reason:'metadata-shape-and-provenance-contract-only'})}
export function resolveExactGeography(bundle,query){
 const m=safeParsed(bundle);if(m.reason)return held(m.reason);
 if(!shape(query,['edition','level','code','validFrom','validToExclusive','asOf'])||!day(query.asOf))return held('exact-edition-level-code-validity-date-required');
 const g=m.geos.get(geoKey(query));if(!g)return held('geography-key-not-registered');
 if(!legalScope(g,query.asOf,m.geos))return result('REFERENCE_ONLY',{geographyKey:g.key,label:g.label,reason:'legal-interval-or-parent-unverified'});
 return result('EXACT_METADATA_REFERENCE',{geographyKey:g.key,label:g.label,reason:'identity-only-no-data-or-boundary-equivalence'});
}
export function compareGeoIdentity(bundle,left,right){
 const m=safeParsed(bundle);if(m.reason)return held(m.reason);
 if(!m.geos.has(left)||!m.geos.has(right))return held('explicit-geography-keys-required');
 if(left!==right)return result('HELD',{reason:'different-edition-level-code-or-validity-no-numeric-crosswalk',delta:null,requiresHumanReview:true});
 return result('SAME_GEO_METADATA_ONLY',{delta:null,reason:'identity-alone-not-comparable-data'});
}
export function planGeoReview(previous,candidate){
 const a=safeParsed(previous),b=safeParsed(candidate);if(a.reason||b.reason)return held(a.reason?'baseline-'+a.reason:'candidate-'+b.reason);
 if(candidate.asOf<previous.asOf||candidate.mode!==previous.mode)return held('snapshot-time-or-mode-changed');
 const counts={};
 for(const k of ['sources','geos','industries','indicators','boundaries','rows']){
  for(const [id,old] of a[k])if(!b[k].has(id)||!eq(old,b[k].get(id)))return held('frozen-'+k+'-identity-removed-or-changed');
  counts['added_'+k]=b[k].size-a[k].size;
 }
 return result(Object.values(counts).some(x=>x>0)?'READY_LOCAL_REVIEW':'UNCHANGED',{changes:counts,counts:stats(candidate,b),requiresHumanReview:true,delta:null,reason:'immutable-additive-review-no-interpolation'});
}
