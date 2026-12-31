// Exact published VHLSS Table 3 reference semantics. Review-only; no new source/collection authority.
const family='wb-vhlss-2012-migration-table3';
export const VHLSS_REFERENCE=Object.freeze({
 family,version:'2015-11-discussion-paper-2-table3-c-d',role:'DATA_PUBLICATION',
 url:'https://documents.worldbank.org/curated/en/969411468197949288/pdf/102310-NWP-Migration-in-Vietnam-Nov-18-clean-Box-394830B-PUBLIC.pdf',
 publisher:'World Bank, Vietnam Country Office',documentDate:null,referencePeriod:'2012',bodySha256:null,
 rights:'CC BY 3.0 IGO (published paper; previously verified repository). Attribution and disclosed translation/adaptation; no endorsement. Raw microdata and automated ingestion rights not established.'
});
export const VHLSS_FAMILY=family;
export const VHLSS_SOURCE_KEY=JSON.stringify([family,VHLSS_REFERENCE.version,VHLSS_REFERENCE.role]);
export const VHLSS_PERIOD=Object.freeze({start:'2012-01-01',endExclusive:'2013-01-01',basis:'survey_year_anchor',sourceLabel:'VHLSS 2012 survey-year anchor; retrospective recall up to 10 years; individual dates unknown, not calendar-year transitions.'});
export const VHLSS_LABELS=Object.freeze({'agri':'Agriculture','industry':'Industry','service':'Service','not-working':'Not working'});
export const VHLSS_IDS=Object.freeze(Object.keys(VHLSS_LABELS));
export const VHLSS_GEO_LABEL='VHLSS 2012 Vietnam origin-household survey frame; national sample aggregate';
export const VHLSS_GEO_EDITION='VHLSS-2012-all-migration-module-source-label-only';
export const VHLSS_DEFINITION='VHLSS-2012-TABLE3-CD-2015-11';
const fallbackDenom='All Table 3 migrant observations; exact weighted and unweighted sample size not published.';
const same=(a,b)=>a!==null&&b!==null&&typeof a==='object'&&typeof b==='object'&&Object.keys(a).length===Object.keys(b).length&&Object.keys(a).every(k=>a[k]===b[k]);
export const makeVhlssSource=()=>({key:VHLSS_SOURCE_KEY,...VHLSS_REFERENCE});
export const isVhlssSource=s=>same(s,makeVhlssSource());
export const vhlssScope=id=>({geoKey:null,geoAsOf:null,sourceGeoLabel:VHLSS_GEO_LABEL,sourceGeoEdition:VHLSS_GEO_EDITION,industryKey:null,industryAsOf:null,sourceIndustryLabel:VHLSS_LABELS[id]});
export const VHLSS_GROUPS=Object.freeze([...VHLSS_IDS.map(id=>({basis:'forward',condition:id})),...VHLSS_IDS.map(id=>({basis:'reverse',condition:id})),{basis:'home-margin',condition:null},{basis:'dest-margin',condition:null}]);
export function vhlssIndicator(basis,condition){
 const label=condition===null?null:VHLSS_LABELS[condition];let metric,denominator,sourceRef;
 if(basis==='forward'&&label){metric='Table 3(c): destination sector given home '+label;denominator='Table 3(c) migrant observations with home sector '+label+'; work and non-work motives; exact weighted/unweighted n unknown.';sourceRef='Table 3(c), PDF page 15; conditional on home sector.'}
 else if(basis==='reverse'&&label){metric='Table 3(d): home sector given destination '+label;denominator='Table 3(d) migrant observations with destination sector '+label+'; exact weighted/unweighted n unknown; not temporal reversal.';sourceRef='Table 3(d), PDF pages 15–16; conditional on destination sector.'}
 else if(condition===null&&(basis==='home-margin'||basis==='dest-margin')){metric=basis==='home-margin'?'Table 3(d): home sector margin':'Table 3(c): destination-sector margin';denominator=fallbackDenom;sourceRef=basis==='home-margin'?'Table 3(d), PDF pages 15–16; whole Table 3 migrant sample margin.':'Table 3(c), PDF page 15; whole Table 3 migrant sample margin.'}
 else return null;
 const i={definitionEdition:VHLSS_DEFINITION,code:null,metric,measureKind:'reported_share',geographyRole:'SOURCE_REPORT_GEOGRAPHY',periodicity:'OTHER',unit:'%',denominator,definitionSourceKey:VHLSS_SOURCE_KEY,sourceRef};
 return {key:JSON.stringify([i.definitionEdition,i.code,i.metric,i.measureKind,i.geographyRole]),...i};
}
export function vhlssCellSpec(basis,condition,numerator){
 if(!VHLSS_IDS.includes(numerator))return null;
 if(basis==='forward'&&VHLSS_IDS.includes(condition))return {id:'forward-'+condition+'-'+numerator,panel:'c',pdfPage:15};
 if(basis==='reverse'&&VHLSS_IDS.includes(condition))return {id:'reverse-'+numerator+'-'+condition,panel:'d',pdfPage:['agri','industry'].includes(numerator)?15:16};
 if(basis==='home-margin'&&condition===null)return {id:'home-margin-'+numerator,panel:'d',pdfPage:['agri','industry'].includes(numerator)?15:16};
 if(basis==='dest-margin'&&condition===null)return {id:'dest-margin-'+numerator,panel:'c',pdfPage:15};
 return null;
}
const refPrefix=c=>'Table 3('+c.panel+'), PDF page '+c.pdfPage+' / printed page '+(c.pdfPage-2)+'; source cell '+c.id+'; published ';
export const vhlssRowRef=(c,display)=>refPrefix(c)+display+'%';
export function vhlssReviewDetails(r,i){
 const group=VHLSS_GROUPS.find(g=>same(i,vhlssIndicator(g.basis,g.condition)));
 const numerator=VHLSS_IDS.find(id=>same(r?.scope,vhlssScope(id)));
 if(!group||!numerator||r.sourceKey!==VHLSS_SOURCE_KEY||r.indicatorKey!==i.key||!same(r.period,VHLSS_PERIOD)||r.unit!=='%'||r.denominator!==i.denominator||r.status!=='source_reported'||r.method!=='DIRECT_PUBLISHED_SHARE'||r.evidenceStatus!=='METADATA_ONLY_CANDIDATE'||r.origin!==null||r.destination!==null||r.cohort!==null)return null;
 const cell=vhlssCellSpec(group.basis,group.condition,numerator),prefix=refPrefix(cell);
 if(typeof r.sourceRef!=='string'||!r.sourceRef.startsWith(prefix)||!r.sourceRef.endsWith('%'))return null;
 const display=r.sourceRef.slice(prefix.length,-1);
 if(!/^(?:0|[1-9][0-9]?|100)(?:\.\d{1,2})?$/.test(display)||!Number.isFinite(r.value)||Number(display)!==r.value||r.value>100)return null;
 return {...cell,basis:group.basis,condition:group.condition,numerator,display};
}
export const isVhlssReviewObservation=(r,i)=>vhlssReviewDetails(r,i)!==null;
export const VHLSS_PACK_BASENAME='atlas-vhlss-sector-evidence-2012-20261230.json';
export const VHLSS_PACK_SHA='563738ec6c4a9269ede793869654cd0521412bdbbea36c332ae0159e6d5a61c1';
// Exact deterministic normalized candidate from the pinned raw source and scoped adapter, not a raw paper hash.
export const VHLSS_NORMALIZED_CANDIDATE_SHA='ac8b2d3c666700031bca54bd4a7c16a75b678c428eeccdb28304f001afbf030c';
