import {test} from 'node:test';
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {webcrypto,createHash} from 'node:crypto';
import {loadPinnedHaiPhongEvents,selectHaiPhongContext,haiPhongDisplayToken,HAI_PHONG_EVENT_SHA,HAI_PHONG_EVENT_URLS} from './atlas-hai-phong-employment-events-reference-v1.mjs';
const raw=readFileSync(new URL('./review-inputs/atlas-hai-phong-employment-events-20261231.json',import.meta.url),'utf8');
const pin=JSON.parse(raw),subtle=webcrypto.subtle,load=()=>loadPinnedHaiPhongEvents(raw,subtle),fake={digest:async()=>Uint8Array.from(Buffer.from(HAI_PHONG_EVENT_SHA,'hex')).buffer};
test('exact raw byte pin, all 20 facts three independent contexts',async()=>{assert.equal(createHash('sha256').update(raw).digest('hex'),HAI_PHONG_EVENT_SHA);const r=await load();assert.equal(r.status,'READY_FACTUAL_REVIEW_ONLY');assert.deepEqual(r.contexts.map(c=>c.metricRows.length),[9,4,7]);assert.equal(r.sourceFacts,20);assert.equal(r.actualVerifiedWorkerFlowRows,0);assert.equal(r.newLocalityCoverage,0)});
test('source attribution and units exact',async()=>{const r=await load();for(const c of r.contexts){assert.equal(c.source.url,HAI_PHONG_EVENT_URLS[c.source.id]);assert.equal(c.source.bodySha256,null);assert.equal(c.originDestination,null);assert.equal(c.sectorCounts,null);assert.equal(c.vsicCode,null)}assert.equal(r.sourceRightsStatus,'HOLD_AUTO_FETCH_AND_REDISTRIBUTION')});
test('no default context or partial/alias selection',async()=>{const r=await load();for(const x of ['',null,'11203','NINH','ninh-giang-event','OCT-PROVIDER '])assert.equal(selectHaiPhongContext(r,x),null);assert.equal(selectHaiPhongContext(r,'OCT-PROVIDER').metricRows.length,9)});
test('dates and geography preserve source-specific scope',async()=>{const r=await load();const [o,n,m]=r.contexts;assert.equal(o.venue,null);assert.equal(o.reportingIntervalEnd,null);assert.equal(n.actualEventDate,null);assert.equal(n.scheduledEventDate,'2026-10-04');assert.equal(n.venue.code,'11203');assert.equal(n.scheduleSource.url,HAI_PHONG_EVENT_URLS.S3);assert.equal(m.actualEventDate,'2026-11-08');assert.equal(m.scheduledEventDate,null);assert.equal(m.venue.code,'10930')});
test('numeric display keeps > and approx and published share, not derived rates',async()=>{const r=await load();const rows=r.contexts.flatMap(c=>c.metricRows);const get=id=>rows.find(x=>x.id===id);assert.equal(haiPhongDisplayToken(get('ninh-vacancies')),'>18.000');assert.equal(haiPhongDisplayToken(get('ninh-attendees')),'≈700');assert.equal(haiPhongDisplayToken(get('mao-attendees')),'≈1.000');assert.equal(haiPhongDisplayToken(get('oct-no-tech-qualification-published-share')),'86,1%');assert.equal(rows.filter(x=>x.unit==='percent').length,1);assert.equal(haiPhongDisplayToken({value:0,qualifier:'unknown'}),null)});
test('tampered raw or missing subtle held',async()=>{for(const [data,crypto] of [[raw.replace('89686','89687'),subtle],[raw,null],[raw+' ',subtle],['',subtle],[null,subtle]])assert.equal((await loadPinnedHaiPhongEvents(data,crypto)).status,'HELD')});
for(const [name,edit] of [
 ['source venue not workforce',s=>{s.geography.residentOrWorksiteLocationEstablished=true}],
 ['no fake exact count',s=>{s.contexts[1].metrics[2][2]='eq'}],
 ['no new actor data',s=>{s.contexts[0].candidateIds=[]}],
 ['no actual date substituted from schedule',s=>{s.contexts[1].actualEventDate='2026-10-04'}],
 ['no unknown city population/geo cast',s=>{s.contexts[0].venueCode='11203'}],
 ['no derived OD',s=>{s.contexts[2].originDestination='NINH-GIANG-EVENT'}],
 ['no fake VSIC',s=>{s.contexts[2].vsicCode='C'}],
 ['no rights promotion',s=>{s.gates.automatedAccess=true}],
 ['no source URL redirect',s=>{s.sources[0].url='https://fake.invalid/'}],
 ['no source rewrite',s=>{s.contexts[0].metrics[0][1]=281}],
 ['no college+company combined',s=>{s.contexts[2].metrics[0][1]=46}],
 ['no ambiguous attendee duplicate',s=>{s.contexts[2].metrics.push(s.contexts[2].metrics[6])}]
])test(name+' even if digest trusted',async()=>{const d=structuredClone(pin);edit(d);assert.equal((await loadPinnedHaiPhongEvents(JSON.stringify(d),fake)).status,'HELD')});
