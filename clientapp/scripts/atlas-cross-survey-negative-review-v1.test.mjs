// Source-only regression of the existing local review model; not an import, calculation or release.
// Native dependencies pinned at MacroFlowAtlas 38c0b41141958bc668d2af642e4a058dc6c4fd74:
// atlas-geo-review-model-v2.mjs 2AFD0C24E4F09E50AB7CD9226D496398112B39557087BC8E4634A58D4C3ABD36
// atlas-vhlss-reference-contract-v1.mjs F241D2DD3FF778FB5C3B5982C35A244E63DE2294122F0D8AFE9A3F156403FD07
// No source numerics or attachments are copied. All values, dates, geography codes and
// classification assignments inside syntheticBundle() are test-only sentinels.
// The official metadata below identifies two distinct scopes in the same report;
// the prior evidence hashes are NOT source-PDF hashes, rights grants or ingestion receipts.

import test from 'node:test';
import assert from 'node:assert/strict';
import {
  gates, sourceKey, geoKey, industryKey, indicatorKey, observationKey,
  validateGeoReviewBundle, compareGeoIdentity, resolveExactGeography, planGeoReview,
} from './atlas-geo-review-model-v2.mjs';

const priorFig43 = Object.freeze({
  sourceId: 'nso-unfpa-internal24',
  scopeId: 'fig24',
  evidenceArtifactSha256: 'B1B4D5C78068850F8A3DA87CB97C0C6C45CBCFFBDEB08970A74B553774021A7A',
  referenceIds: Object.freeze([
    'fig43-migrant-services',
    'fig43-nonmigrant-agriculture-forestry-fishery',
    'fig43-nonmigrant-industry-and-construction',
    'fig43-nonmigrant-services',
  ]),
  figure: '43',
  printedPage: '75',
  canonicalUrl: 'https://www.nso.gov.vn/wp-content/uploads/2025/12/Bao-cao-di-cu-noi-dia-vn-final.pdf',
  periodLabel: '2024 LFS survey-year',
  geographyLabel: 'Viet Nam, national published survey group',
  denominator: 'employed in named migration group',
  interpretation: 'Source sector composition only; no individual sector transition or joint residence/industry distribution.',
});
const indexedFig10 = Object.freeze({
  leadId: 'fig10-old-ha-nam-ha-noi-residence-indexed-hold',
  relatedEarlierEvidenceSha256: 'D3D848CEB67C4FF1D2517F67D54D1CF2C83D34DCE4E479CF2E42055DC972469F',
  // Earlier artifact contains OTHER Figure 10 OD rows; this lead is not an existing cell in it.
  figure: '10',
  printedPage: '30',
  canonicalUrl: 'https://www.nso.gov.vn/wp-content/uploads/2025/12/Di-cu-noi-dia-vn-final.pdf#page=30',
  periodLabel: '2019–2024 retrospective residence endpoints; exact individual movement dates unknown',
  geographyLabel: 'Historical Ha Nam province to historical Ha Noi; source vintage, not a current ward',
  denominator: 'residents in the published residence-endpoint scope, all motives',
  state: 'INDEXED_SOURCE_HOLD_NO_NEW_VISUAL_OR_SOURCE_BODY_PIN',
  interpretation: 'Residence endpoint count is not labour migration, annual movement, hires or industry transition.',
});
const expectedGates = Object.freeze({
  network:false, database:false, write:false, publish:false, forecast:false,
  automaticIngest:false, timer:false, sourceRightsDeployment:false,
});
const noAuthority = (r) => {
  assert.equal(r.authority, 'LOCAL_REVIEW_ONLY');
  assert.deepEqual(r.gates, expectedGates);
  for (const key of [
    'actualSourceBodyVerified','officialPublicationChecked','actualTimerStarted',
    'actuallyScheduled','allowDatabase','allowWrites','allowNetwork',
    'allowForecast','allowODPublication','canInferFlowFromStock',
  ]) assert.equal(r[key], false, key);
  assert.equal(r.appliedChanges, 0);
  if (r.counts) assert.equal(r.counts.actualVerifiedRows, 0);
};
const ready = (b, expectedCounts = {}) => {
  const r = validateGeoReviewBundle(b);
  assert.equal(r.status, 'READY_LOCAL_REVIEW', JSON.stringify(r));
  assert.equal(r.reason, 'metadata-shape-and-provenance-contract-only');
  assert.equal(r.requiresHumanReview, true);
  noAuthority(r);
  for (const [key,value] of Object.entries(expectedCounts)) assert.equal(r.counts[key],value,key);
  return r;
};
const held = (b, reason) => {
  const r = validateGeoReviewBundle(b);
  assert.equal(r.status, 'HELD', JSON.stringify(r));
  assert.equal(r.reason, reason);
  assert.equal(r.requiresHumanReview, true);
  noAuthority(r);
  return r;
};
const addKey = (value, keyFn) => ({...value, key:keyFn(value)});
function makeSource(family,version,role,url,publisher,rights,bodySha256=null) {
  return addKey({family,version,role,url,publisher,documentDate:null,
    referencePeriod:'2024',bodySha256,rights}, sourceKey);
}
function bundle(mode,sources) {
  return {
    schema:'atlas.geo-observation-review/v2',bundleVersion:'cross-survey-regression-fixture-v1',
    asOf:'2027-01-02',mode,coverage:'PARTIAL_NOT_COMPLETE',
    sources,geographies:[],industries:[],indicators:[],boundaryCases:[],observations:[],
    gates:{...gates},
  };
}
function officialMetadataOnly() {
  const rights='HOLD: no verified source-body SHA, reuse licence, operational review or permission.';
  return bundle('METADATA_REFERENCE', [
    makeSource(priorFig43.sourceId,'indexed-fig43-lfs24-employment-group-'+priorFig43.scopeId,
      'DATA_PUBLICATION',priorFig43.canonicalUrl,'Viet Nam statistics authority, UNFPA-supported publication',rights),
    makeSource(priorFig43.sourceId,indexedFig10.leadId,'DATA_PUBLICATION',
      indexedFig10.canonicalUrl,'Viet Nam statistics authority, UNFPA-supported publication',rights),
  ]);
}
const fixturePrefix='SYNTHETIC_REGRESSION_ONLY_NOT_A_PUBLISHED_ROW';
const syntheticBodyToken='0'.repeat(64); // Structural placeholder only; never a real source-body fingerprint.
const retrospective=()=>({start:'2019-07-01',endExclusive:'2024-07-01',
  basis:'retrospective_window',sourceLabel:'Synthetic five-year interval, not source reference dates'});
const shareWindow=()=>({start:'2023-05-01',endExclusive:'2024-05-01',
  basis:'retrospective_window',sourceLabel:'Synthetic survey control interval, not source calendar annual data'});
const residenceDenom='Synthetic residents in endpoint scope, all motives';
const migrantDenom='Synthetic employed members of the migrant survey group';
const nonmigrantDenom='Synthetic employed members of the nonmigrant survey group';
const unresolved=(label,industry=null)=>({geoKey:null,geoAsOf:null,
  sourceGeoLabel:label,sourceGeoEdition:'synthetic-source-vintage',industryKey:null,
  industryAsOf:null,sourceIndustryLabel:industry});
const geoScope=(geo,date,industry=null,industryDate=null)=>({geoKey:geo.key,geoAsOf:date,
  sourceGeoLabel:null,sourceGeoEdition:null,industryKey:industry?.key??null,
  industryAsOf:industryDate,sourceIndustryLabel:null});
const withId=(r)=>({...r,id:observationKey(r)});
function changeRow(b,index,f) {
  const copy=structuredClone(b);
  f(copy.observations[index]);
  copy.observations[index].id=observationKey(copy.observations[index]);
  return copy;
}
function indicator(b,source,{code,metric,measureKind,geographyRole,periodicity,unit,denominator,sourceRef}) {
  const i=addKey({definitionEdition:'synthetic-definition-v1',code,metric,measureKind,
    geographyRole,periodicity,unit,denominator,definitionSourceKey:source.key,sourceRef},indicatorKey);
  b.indicators.push(i);
  return i;
}
function row(b,source,i,{period,scope,value,method,origin=null,destination=null,cohort=null,
    evidenceStatus='METADATA_ONLY_CANDIDATE',sourceRef=fixturePrefix}) {
  const r=withId({sourceKey:source.key,indicatorKey:i.key,period,scope,unit:i.unit,
    denominator:i.denominator,value,status:'source_reported',method,origin,destination,
    cohort,sourceRef,evidenceStatus});
  b.observations.push(r);
  return r;
}
function syntheticBundle({pinnedStructure=false}={}) {
  const source=(name,role='DATA_PUBLICATION',body=null)=>makeSource(
    'fixture-'+name,'fixture-v1',role,'https://synthetic.invalid/'+name,
    'Synthetic test publisher; no real authority','synthetic-only',body);
  const res=source('residence','DATA_PUBLICATION',pinnedStructure?syntheticBodyToken:null);
  const lfs=source('lfs');
  const gs=source('geography','GEOGRAPHY_AUTHORITY');
  const cs=source('classification','INDUSTRY_CLASSIFICATION');
  const b=bundle('SYNTHETIC_FIXTURE',[res,lfs,gs,cs]);
  const geo=(edition,level,unitType,code,label,parentKey,validFrom,validToExclusive)=>
    addKey({edition,level,unitType,code,label,parentKey,validFrom,validToExclusive,
      validityBasis:'OPERATIONAL_INTERVAL',observedPeriod:null,sourceKeys:[gs.key],
      sourceRef:fixturePrefix},geoKey);
  const oldOrigin=geo('synthetic-old','province','province','11','Synthetic old origin',null,'2010-01-01','2025-07-01');
  const oldDestination=geo('synthetic-old','province','municipality','12','Synthetic old destination',null,'2010-01-01','2025-07-01');
  const newProvince=geo('synthetic-new','province','province','11','Synthetic different vintage same code',null,'2025-07-01',null);
  const currentWard=geo('synthetic-new','commune','ward','00001','Synthetic current ward',newProvince.key,'2025-07-01',null);
  b.geographies.push(oldOrigin,oldDestination,newProvince,currentWard);
  const classify=(code,label)=>addKey({scheme:'VSIC',edition:'VSIC-2018',level:1,code,label,
    validFrom:'2018-01-01',validToExclusive:null,sourceKey:cs.key,sourceRef:fixturePrefix},industryKey);
  const classA=classify('A','Synthetic class A');
  const classC=classify('C','Synthetic class C');
  b.industries.push(classA,classC);
  const stock=indicator(b,res,{code:'fixture-res-stock',metric:'Synthetic residence stock',
    measureKind:'residence_migration_stock_5y',geographyRole:'RESIDENCE',
    periodicity:'SOURCE_INTERVAL',unit:'thousand synthetic people',denominator:residenceDenom,
    sourceRef:fixturePrefix+' '+indexedFig10.leadId});
  row(b,res,stock,{period:retrospective(),scope:unresolved('Synthetic historic residence scope'),
    value:13.125,method:'DIRECT_PUBLISHED_STOCK',sourceRef:fixturePrefix+' '+indexedFig10.leadId});
  const migrantService=indicator(b,lfs,{code:'fixture-migrant-service',metric:'Synthetic migrant subgroup service share',
    measureKind:'reported_share',geographyRole:'SOURCE_REPORT_GEOGRAPHY',periodicity:'OTHER',
    unit:'%',denominator:migrantDenom,sourceRef:fixturePrefix+' '+priorFig43.referenceIds[0]});
  row(b,lfs,migrantService,{period:shareWindow(),scope:unresolved('Synthetic national migrant subgroup','Synthetic service sector'),
    value:17.75,method:'DIRECT_PUBLISHED_SHARE',sourceRef:fixturePrefix+' '+priorFig43.referenceIds[0]});
  // Invented nonmigrant composition. Never normalize the source-labelled margin.
  const syntheticShares=[20.3,30.3,49.5];
  for (const [n,value] of syntheticShares.entries()) {
    const i=indicator(b,lfs,{code:'fixture-sector-share-'+n,metric:'Synthetic subgroup share '+n,
      measureKind:'reported_share',geographyRole:'SOURCE_REPORT_GEOGRAPHY',
      periodicity:'OTHER',unit:'%',denominator:nonmigrantDenom,
      sourceRef:fixturePrefix+' '+priorFig43.referenceIds[n+1]});
    row(b,lfs,i,{period:shareWindow(),scope:unresolved('Synthetic national survey scope','Synthetic source sector '+n),
      value,method:'DIRECT_PUBLISHED_SHARE',sourceRef:fixturePrefix+' '+priorFig43.referenceIds[n+1]});
  }
  return {b,res,lfs,oldOrigin,oldDestination,newProvince,currentWard,classA,classC};
}
function syntheticOd({kind='od_residence_migration',metadataOnly=false}={}) {
  const f=syntheticBundle({pinnedStructure:!metadataOnly});
  const {b,res,oldOrigin,oldDestination,classA,classC}=f;
  const worker=kind==='od_worker_transition';
  const i=indicator(b,res,{code:'fixture-od',metric:'Synthetic positive structural OD control',
    measureKind:kind,geographyRole:'OD_ENDPOINTS',periodicity:'SOURCE_INTERVAL',
    unit:'synthetic people',denominator:'Synthetic matched endpoints only',sourceRef:fixturePrefix});
  row(b,res,i,{
    period:retrospective(),scope:unresolved('Synthetic cohort scope'),value:42,
    method:'DIRECT_PUBLISHED_OD',cohort:'Synthetic matched cohort only',
    origin:geoScope(oldOrigin,'2020-01-01',worker?classA:null,worker?'2024-01-01':null),
    destination:geoScope(oldDestination,'2024-01-01',worker?classC:null,worker?'2024-01-01':null),
    evidenceStatus:metadataOnly?'METADATA_ONLY_CANDIDATE':'BODY_PINNED_REVIEW',
  });
  return {...f,index:b.observations.length-1};
}

test('two report scopes remain separate metadata references; zero source values or verified rows',()=>{
  assert.deepEqual(gates,expectedGates);
  const b=officialMetadataOnly();
  assert.notEqual(b.sources[0].key,b.sources[1].key);
  assert(b.sources.every(s=>s.bodySha256===null));
  ready(b,{sourceCount:2,numericCandidates:0,potentialODCandidates:0,metadataOnlyCandidates:0});
});
test('native positive synthetic residence-stock and survey-share controls are nonflow review only',()=>{
  const {b}=syntheticBundle();
  ready(b,{sourceCount:4,numericCandidates:5,metadataOnlyCandidates:5,potentialODCandidates:0});
  assert.notEqual(b.observations[0].sourceKey,b.observations[1].sourceKey);
  assert.notEqual(b.observations[0].denominator,b.observations[1].denominator);
  assert.equal(b.observations[1].sourceKey,b.observations[2].sourceKey);
  assert.notEqual(b.observations[1].denominator,b.observations[2].denominator);
});
test('non-VHLSS Fig43-linked survey anchor cannot be silently accepted as a calendar series',()=>{
  const {b}=syntheticBundle();
  ready(b);
  held(changeRow(b,1,r=>{r.period.basis='survey_year_anchor'}),'vhlss-source-survey-anchor-held');
});
test('arbitrary residence denominator cannot replace employed subgroup denominator',()=>{
  const {b}=syntheticBundle();
  ready(b);
  held(changeRow(b,1,r=>{r.denominator=residenceDenom}),'observation-unit-scope-value');
});
test('cross-survey multiplication method is not a published stock or share method',()=>{
  const {b}=syntheticBundle();
  ready(b);
  for (const index of [0,1]) {
    held(changeRow(b,index,r=>{r.method='DERIVED_CROSS_SURVEY_MULTIPLICATION'}),'nonflow-cannot-create-od');
  }
});
test('published residence stock or employment share cannot acquire OD endpoints or a joined cohort',()=>{
  const {b,oldOrigin,oldDestination}=syntheticBundle();
  ready(b);
  for (const index of [0,1]) {
    held(changeRow(b,index,r=>{r.origin=geoScope(oldOrigin,'2020-01-01')}),'nonflow-cannot-create-od');
    held(changeRow(b,index,r=>{r.destination=geoScope(oldDestination,'2024-01-01')}),'nonflow-cannot-create-od');
    held(changeRow(b,index,r=>{r.cohort='Invented cross-survey cohort'}),'nonflow-cannot-create-od');
  }
});
test('metadata-only indexed residence lead cannot become published residence or worker OD',()=>{
  for (const kind of ['od_residence_migration','od_worker_transition']) {
    // An otherwise structurally valid synthetic control demonstrates the precise guard.
    const control=syntheticOd({kind});
    ready(control.b,{potentialODCandidates:1,bodyPinnedCandidates:1});
    const attempted=syntheticOd({kind,metadataOnly:true});
    held(attempted.b,'flow-endpoints-or-method-unproven');
  }
});
test('synthetic OD structural pin alone cannot permit a cross-survey product or invented cohort',()=>{
  for (const kind of ['od_residence_migration','od_worker_transition']) {
    const {b,index}=syntheticOd({kind});
    ready(b,{potentialODCandidates:1});
    held(changeRow(b,index,r=>{r.method='DERIVED_CROSS_SURVEY_MULTIPLICATION'}),'flow-endpoints-or-method-unproven');
    held(changeRow(b,index,r=>{r.cohort=null}),'flow-endpoints-or-method-unproven');
  }
});
test('retrospective endpoint cannot be assigned a later synthetic geography date',()=>{
  const {b,index,currentWard}=syntheticOd();
  ready(b);
  held(changeRow(b,index,r=>{r.destination=geoScope(currentWard,'2026-01-01')}),'flow-endpoint-time-mismatch');
});
test('historical stock cannot be relabelled as a current ward outside its observation interval',()=>{
  const {b,currentWard}=syntheticBundle();
  ready(b);
  held(changeRow(b,0,r=>{r.scope=geoScope(currentWard,'2026-01-01')}),'geographic-reference-outside-observation-period');
});
test('old and current geography identities are not numeric crosswalks even when code text matches',()=>{
  const {b,oldOrigin,newProvince,currentWard}=syntheticBundle();
  ready(b);
  assert.equal(oldOrigin.code,newProvince.code);
  for (const right of [newProvince,currentWard]) {
    const r=compareGeoIdentity(b,oldOrigin.key,right.key);
    assert.equal(r.status,'HELD');
    assert.equal(r.reason,'different-edition-level-code-or-validity-no-numeric-crosswalk');
    assert.equal(r.delta,null);
    noAuthority(r);
  }
  const same=compareGeoIdentity(b,oldOrigin.key,oldOrigin.key);
  assert.equal(same.status,'SAME_GEO_METADATA_ONLY');
  assert.equal(same.delta,null);
  noAuthority(same);
  const resolved=resolveExactGeography(b,{edition:oldOrigin.edition,level:oldOrigin.level,
    code:oldOrigin.code,validFrom:oldOrigin.validFrom,validToExclusive:oldOrigin.validToExclusive,
    asOf:'2026-01-01'});
  assert.equal(resolved.status,'REFERENCE_ONLY');
  assert.equal(resolved.reason,'legal-interval-or-parent-unverified');
  noAuthority(resolved);
});
test('immutable published rounding cannot be replaced by a retrospectively normalized synthetic row',()=>{
  const {b}=syntheticBundle();
  ready(b,{numericCandidates:5});
  const same=planGeoReview(b,structuredClone(b));
  assert.equal(same.status,'UNCHANGED');
  assert.equal(same.changes.added_rows,0);
  assert.equal(same.delta,null);
  noAuthority(same);
  // Replace one invented displayed share to force a rounded composition to 100.
  // This is NOT a calculation on either official source.
  const normalized=changeRow(b,4,r=>{r.value=49.4});
  assert.equal(normalized.observations[4].id,b.observations[4].id);
  ready(normalized,{numericCandidates:5}); // Shape alone cannot verify published truth.
  const result=planGeoReview(b,normalized);
  assert.equal(result.status,'HELD');
  assert.equal(result.reason,'frozen-rows-identity-removed-or-changed');
  assert.equal(result.requiresHumanReview,true);
  noAuthority(result);
  assert.equal(b.observations[4].value,49.5);
});
