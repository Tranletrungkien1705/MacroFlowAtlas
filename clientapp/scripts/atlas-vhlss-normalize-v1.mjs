// Pure source-shape normalization shared by the pinned Node review and browser digest gate.
import {gates,observationKey,validateGeoReviewBundle,planGeoReview} from './atlas-geo-review-model-v2.mjs';
import {VHLSS_REFERENCE,VHLSS_PERIOD,VHLSS_LABELS,VHLSS_IDS,VHLSS_GROUPS,makeVhlssSource,vhlssScope,vhlssIndicator,vhlssCellSpec,vhlssRowRef} from './atlas-vhlss-reference-contract-v1.mjs';
const check=(b,r)=>{if(!b)throw Error(r)};
const rawGateNames=['paperLicenseConfirmed','rawSourceHash','rawMicrodataAccess','sourceRightsForAutomatedIngest','applicationMount','runtime','hostedAuth','production','ingest','write','scheduledRefresh','forecast','currentWorkerFlow','geographicEdges'];
export function normalizeVhlssArtifact(s){
  check(s.schema==='miniapps.vn-vhlss-2012-migrant-sector-conditional-reference/v1'&&s.asOf==='2026-12-30'&&s.source?.id===VHLSS_REFERENCE.family&&s.source.officialPdf===VHLSS_REFERENCE.url&&s.source.publicationMonth==='2015-11'&&s.source.publicationDay===null&&s.source.publisher===VHLSS_REFERENCE.publisher&&s.source.rawBodySha256===null&&s.source.license?.name==='CC BY 3.0 IGO'&&s.source.license.url==='https://creativecommons.org/licenses/by/3.0/igo/','source-identity-rights-held');
  check(Object.keys(s.gates).length===rawGateNames.length&&rawGateNames.every(k=>s.gates[k]===(k==='paperLicenseConfirmed')),'source-gates-held');
  check(s.period.surveyYear===2012&&s.period.recallYearsMaximum===10&&s.period.table3ExactUnweightedN===null&&s.period.table3ExactWeightedN===null&&s.period.weightsOrCellCountsReported===false&&s.geography.modernBoundaryCrosswalk===null&&s.geography.sourceGeoCode===null&&s.classification.edition===null&&s.classification.labels.length===4&&s.classification.labels.every((x,i)=>x.id===VHLSS_IDS[i]&&x.sourceLabel===VHLSS_LABELS[x.id]&&x.code===null),'source-period-scope-held');
  check(s.observations.length===32&&s.margins.length===8,'source-cardinality-held');
  const src=makeVhlssSource(),indicators=VHLSS_GROUPS.map(g=>vhlssIndicator(g.basis,g.condition)),rows=[];
  const all=[...s.observations,...s.margins],seen=new Set();
  for(const g of VHLSS_GROUPS){
   const i=vhlssIndicator(g.basis,g.condition);
   for(const numerator of VHLSS_IDS){
    const c=vhlssCellSpec(g.basis,g.condition,numerator),matches=all.filter(x=>x.id===c.id);
    check(matches.length===1&&!seen.has(c.id),'source-cell-duplicate-or-missing');
    const cell=matches[0],margin=g.condition===null;seen.add(c.id);
    check(cell.panel===c.panel&&cell.pdfPage===c.pdfPage&&cell.printedPage===c.pdfPage-2&&typeof cell.sourceDisplay==='string'&&Number(cell.sourceDisplay)===cell.value&&Number.isFinite(cell.value)&&cell.value>=0&&cell.value<=100,'source-cell-shape-held');
    if(margin)check(cell.side===(g.basis==='home-margin'?'home':'destination')&&cell.sector===numerator&&cell.unit==='percent-of-table3-migrant-sample','source-margin-denominator-held');
    else if(g.basis==='forward')check(cell.home===g.condition&&cell.destination===numerator&&cell.denominatorRef==='forward-home-sector:'+g.condition&&cell.unit==='percent-of-home-sector-migrants','source-forward-denominator-held');
    else check(cell.destination===g.condition&&cell.home===numerator&&cell.denominatorRef==='reverse-destination-sector:'+g.condition&&cell.unit==='percent-of-destination-sector-migrants','source-reverse-denominator-held');
    const row={sourceKey:src.key,indicatorKey:i.key,period:{...VHLSS_PERIOD},scope:vhlssScope(numerator),unit:'%',denominator:i.denominator,value:cell.value,status:'source_reported',method:'DIRECT_PUBLISHED_SHARE',origin:null,destination:null,cohort:null,sourceRef:vhlssRowRef(c,cell.sourceDisplay),evidenceStatus:'METADATA_ONLY_CANDIDATE'};
    rows.push({id:observationKey(row),...row});
   }
  }
  check(seen.size===40&&new Set(rows.map(r=>r.id)).size===40,'source-normalized-identity-held');
  const base={schema:'atlas.geo-observation-review/v2',bundleVersion:'20261230-VHLSS-2012-source-review-baseline-v1',asOf:s.asOf,mode:'CANDIDATE_OBSERVATIONS',coverage:'PARTIAL_NOT_COMPLETE',sources:[src],geographies:[],industries:[],indicators,boundaryCases:[],observations:[],gates:{...gates}};
  const candidate={...structuredClone(base),bundleVersion:'20261230-VHLSS-2012-source-review-candidate-v1',observations:rows};
  const review=planGeoReview(base,candidate);
  check(validateGeoReviewBundle(base).status==='READY_LOCAL_REVIEW'&&review.status==='READY_LOCAL_REVIEW'&&review.changes.added_rows===40&&review.counts.metadataOnlyCandidates===40&&review.counts.potentialODCandidates===0&&review.counts.actualVerifiedRows===0,'typed-v2-review-held');
  return {baseline:base,candidate,review};
}
