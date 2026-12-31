import{test}from'node:test';import assert from'node:assert/strict';import{readFileSync}from'node:fs';import{webcrypto,createHash}from'node:crypto';
import{NORTHERN_LOCALITY_SHA,loadPinnedNorthernLocality,selectNorthernLocalityContext,northernLocalityToken}from'./atlas-northern-locality-labour-reference-v1.mjs';
const raw=readFileSync(new URL('./review-inputs/atlas-northern-locality-labour-20261231.json',import.meta.url),'utf8'),src=JSON.parse(raw),subtle=webcrypto.subtle;
const load=()=>loadPinnedNorthernLocality(raw,subtle),fake={digest:async()=>Uint8Array.from(Buffer.from(NORTHERN_LOCALITY_SHA,'hex')).buffer};
test('exact digest, 4 disjoint contexts, 9 ready facts and separate held1',async()=>{assert.equal(createHash('sha256').update(raw).digest('hex'),NORTHERN_LOCALITY_SHA);const r=await load();assert.equal(r.status,'READY_FACTUAL_REVIEW_ONLY');assert.deepEqual(r.contexts.map(x=>x.metrics.length),[3,2,3,1]);assert.equal(r.sourceFacts,9);assert.equal(r.heldFacts,1);assert.equal(r.actualVerifiedWorkerFlowRows,0);assert.equal(r.newLocalityCoverage,0);assert.equal(r.heldContext.reportedValue,853)});
test('exact three current locality pairs, no default/fuzzy selector',async()=>{const r=await load();assert.deepEqual(r.contexts.map(c=>c.locality.id),['22/06979','22/06979','24/07543','24/07682']);for(const v of ['',null,'06979','Kỳ Thượng','KT-PLACEMENT','22/06979'])assert.equal(selectNorthernLocalityContext(r,v),null);assert.equal(selectNorthernLocalityContext(r,'SH-H1-REPORT-2026').locality.communeCode,'07543')});
test('placement parent and reported destination label children only, no geographic assignment',async()=>{const c=(await load()).contexts[0];assert.deepEqual(c.metrics.map(x=>[x.value,x.parentMetric,x.destinationLabel]),[[104,null,null],[99,'KT-placements','Dự án Hạ Long Xanh'],[5,'KT-placements','Khu công nghiệp Đông Mai']]);assert.equal(c.periodEnd,null);assert.equal(c.originDestination,null);assert.equal(c.sectorCode,null)});
test('training shares published and denominator unknown',async()=>{const c=(await load()).contexts[1];assert.deepEqual(c.metrics.map(northernLocalityToken),['81,5%','50,97%']);assert.equal(c.denominator,null);assert.equal(c.periodEnd,null)});
test('report date vs observation cutoff, separate 250/102/89 figures',async()=>{const c=(await load()).contexts[2];assert.equal(c.source.documentDate,'2026-06-10');assert.equal(c.source.publishedAt,null);assert.equal(c.periodEnd,null);assert.deepEqual(c.metrics.map(x=>x.value),[250,102,89])});
test('Tân An approx18701 and quarantined credit 853 never ready count',async()=>{const r=await load(),c=r.contexts[3];assert.equal(northernLocalityToken(c.metrics[0]),'≈18.701');assert.equal(c.source.documentDate,'2026-04-24');assert.equal(c.denominator,null);assert.equal(c.periodEnd,null);assert.equal(r.contexts.flatMap(c=>c.metrics).some(x=>x.value===853),false);assert.equal(r.heldContext.sourcePeriod,null);assert.equal(r.heldContext.status,'HOLD_EXACT_CREDIT_SUPPORT_PERIOD')});
test('rights and missing source body evidence explicit',async()=>{const r=await load();assert.equal(r.rightsStatus,'HOLD_AUTO_FETCH_AND_REDISTRIBUTION');assert.ok(r.contexts.every(c=>c.source.bodySha256===null));assert.equal(r.heldContext.source.bodySha256,null)});
test('modified raw bytes, missing digest, malformed raw held',async()=>{for(const [v,s] of [[raw.replace('18701','18702'),subtle],[raw+' ',subtle],[raw,null],[null,subtle]])assert.equal((await loadPinnedNorthernLocality(v,s)).status,'HELD')});
for(const [name,edit] of [
 ['same-name Kỳ Thượng in other province',s=>{s.geography.localities[0].communeCode='18844'}],
 ['no destination geocode',s=>{s.contexts[0].depictedDestinationGeo='22/07135'}],
 ['no cross-sum',s=>{s.contexts[0].metrics[0][1]=208}],
 ['no training denominator assumption',s=>{s.contexts[1].denominator=104}],
 ['no false complete H1 cutoff',s=>{s.contexts[2].periodEnd='2026-06-30'}],
 ['no source-report event timestamp substitute',s=>{s.contexts[0].periodEnd='2026-04-04'}],
 ['no estimate exactification',s=>{s.contexts[3].metrics[0][2]='eq'}],
 ['no credit numeric ready promotion',s=>{s.contexts[3].metrics.push(['TA-credit-support',853,'eq','reported_persons','READY','L226–229',null,null])}],
 ['no credit guessed period',s=>{s.heldContext[0].sourcePeriod='2026-Q1'}],
 ['no auto rights',s=>{s.gates.automaticAccess=true}],
 ['no source redirect',s=>{s.sources[1].url='https://fake.invalid/'}],
 ['no worker flow',s=>{s.contexts[0].depictedOrigin='24/07682'}]
])test(name+' held even with trusted digest',async()=>{const d=structuredClone(src);edit(d);assert.equal((await loadPinnedNorthernLocality(JSON.stringify(d),fake)).status,'HELD')});
