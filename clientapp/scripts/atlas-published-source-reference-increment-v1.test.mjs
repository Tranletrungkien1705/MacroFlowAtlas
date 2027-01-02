import assert from 'node:assert/strict';
import { test } from 'node:test';
import {
  PUBLISHED_SOURCE_REFERENCE_INCREMENT as registry,
  reviewPublishedSourceReferenceIncrement as review
} from './atlas-published-source-reference-increment-v1.mjs';

const range = n => Array.from({ length: n }, (_, i) => i);
const values = (prefix, n) => range(n).map(i => prefix + '/' + i + '/value');
const clone = () => JSON.parse(JSON.stringify(registry));

// Independent expectations from the immutable evidence identities and selected
// source pointers, not an evaluation of the artifact's numerical contents.
const expected = [
  ['hcmc-park-context', '04701DF07F79D67AC503C5FFF5CF6DF4D9CCE417935798CB93D13CA75F2A0F4B',
    'schemaVersion', 'atlas.park-employment-context.hold.v1', 'status', 'SOURCE_REFERENCE_ONLY_HOLD',
    [...values('/candidateReferences', 7), '/candidateReferences/7/bound', '/candidateReferences/8/value']],
  ['hcmc-dost-planning', '251063CD28128C249541305CFA64678A4C4362BAF1AC6A8399CA853693553E5F',
    'schemaVersion', 'atlas.hcmc-dost-labour-research-planning-leads.hold.v1', 'status', 'PLANNING_METADATA_ONLY_HOLD', []],
  ['quang-ngai-son-ha', '7D39CF2C018130AE8E2B48F6DBF94E3212F55DFF15E78864271C7B2EDAAF7621',
    'schema', 'atlas.official-published-locality-labour-stock-context.v1', 'state', 'SOURCE_ONLY_HOLD_NOT_OBSERVATION',
    values('/singleContext/facts', 5)],
  ['an-giang-thoai-son-increment', '387DCD7520BFE9CFC1D3F8BE0A6E771E0156298A70BB2F06706244B16B8DEABF',
    'schema', 'atlas.locality-sector-stock-increment.v1', 'state', 'SOURCE_ONLY_HOLD_NOT_OBSERVATIONS',
    values('/newFacts', 6)],
  ['ha-tinh-nghi-xuan', 'C6AB14128AC658412980FF4F33FFA4B576BCDA20215DECF4AC2838D4DED07276',
    'schema', 'atlas.locality-labour-reported-context.v1', 'state', 'SOURCE_ONLY_HOLD_NOT_OBSERVATIONS',
    values('/facts', 6)],
  ['vn-lfs-q3-2026', 'F84B0F293D7100ED538B36E5A41E96A2288EE56CC791DAAD56497C65974647C6',
    'schema', 'atlas.national-reported-labour-sector-context.v1', 'state', 'SOURCE_ONLY_HOLD_NOT_OBSERVATIONS',
    values('/facts', 17)],
  ['quang-ngai-son-tay-thuong', '91D2D3A6C663D52352C23FEC2E691699E8241C191CE179BA90FDA722340FE42C',
    'schemaVersion', 'atlas.source-only-locality-estimate-context.v1', 'recordState', 'SOURCE_EVIDENCE_ONLY_HOLD_NOT_INGESTED',
    values('/facts', 5)],
  ['quang-ngai-son-mai', 'F2A9DB4F168CB8881E41506FABEF68EAC523C1E2694E04271DA75FFF40419929',
    'schemaVersion', 'atlas.source-only-locality-stock-context.v1', 'recordState', 'SOURCE_EVIDENCE_ONLY_HOLD_NOT_INGESTED',
    values('/facts', 5)],
  ['quang-ngai-phuoc-giang-disclosure-hold', 'F919B7473DE70BAB16902768A02D287C76311663BB8000A1B80F08326FBC9A96',
    'schemaVersion', 'atlas.source-only-locality-occupational-subset-v1', 'recordState', 'SOURCE_EVIDENCE_ONLY_HOLD_NOT_INGESTED', []]
];
const priorHashes = [
  'EC8F6348698E294708170B6A1BC69B718D1B3E55F7595EEBA2B1B0F3370813A6',
  '4A3362BCF4501281B0F04841FF92E83A06AD62DF922872D2C79DB4DBE3487ED8',
  '4A295F4329EC320CB058D2024ACD0B9A5A91BB0B713F639F72EE10C6F614CA3E',
  'AD03D4E1945F28843EFEC255D529B7495B055C8CA1B96006206B8CB1FD2007CD'
];
const gateNames = [
  'enabled','rightsApproved','displayApproved','redistributionApproved','sourceContact','network','write',
  'database','job','timer','polling','ingestion','activation','publicRelease','modelTraining','rawDataCopied',
  'personalDataStored','forecast','flowInference','geographicAllocation'
];
function held(out, exact = false) {
  assert.equal(out.status, 'HOLD_METADATA_ONLY');
  assert.equal(out.reason, exact ? 'EXACT_PINNED_REFERENCES_MANUAL_RECEIPT_REQUIRED' : 'REGISTRY_IDENTITY_OR_SHAPE_MISMATCH');
  assert.equal(out.exactPinnedMetadata, exact);
  assert.equal(out.newEvidenceRecordCount, exact ? 9 : 0);
  assert.equal(out.selectedReferenceCount, exact ? 53 : 0);
  assert.equal(out.actualVerifiedRows, 0);
  assert.equal(out.rightsClearedFacts, 0);
  assert.equal(out.approvedReferences, 0);
  assert.equal(out.canResolveFactValues, false);
  assert.equal(out.displayApproved, false);
  assert.equal(out.manualReceiptRequired, true);
  assert.deepEqual(Object.keys(out.gates), gateNames);
  assert.ok(Object.values(out.gates).every(value => value === false));
  for (const key of ['entries','sources','observations','facts','values','resolver']) assert.ok(!Object.hasOwn(out, key));
}
const altered = change => {
  const x = clone();
  change(x);
  held(review(x));
};

test('prior four-source 103-reference pilot stays immutable; 78 + manifest + 9 inventory distinction', () => {
  assert.equal(registry.schema, 'atlas.published-source-reference-increment/v1');
  assert.equal(registry.version, 1);
  assert.equal(registry.status, 'HOLD_METADATA_ONLY');
  const p = registry.previousPilot;
  assert.equal(p.schema, 'atlas.published-fact-pilot-registry/v1');
  assert.equal(p.moduleSha256, '354A22498D4D0AB2809096C18DCC1778487CC3EAA249438F0303EAFAFFFA69BF');
  assert.equal(p.testSha256, 'EB7C5D7CB1A5D80A72FFC5F676B6C91EE88E25F853575EA4D22FFC55AE0DD6FF');
  assert.equal(p.eligibilityManifestSha256, '80D5A1FC0FA0CD55B76914D90C1576DB0AD9A7332F9BC76E432E0FC4651632DD');
  assert.equal(p.sourceCount, 4);
  assert.equal(p.factReferenceCount, 103);
  assert.deepEqual(p.sourceIds, ['ha-tinh-battery','hcmc-retail','vn-lfs','hcmc-iip']);
  assert.deepEqual(p.evidenceSha256s, priorHashes);
  assert.deepEqual(p.legalReferenceIds, ['statistics-vbhn37-2026','ip-vbhn160-2026','electronic-transactions-vbhn185-2026','decree194-2025','nso-decision1043','nso-decision963-2026']);
  assert.equal(p.unchangedRequired, true);
  assert.equal(p.rightsTransferAllowed, false);
  assert.deepEqual(registry.inventoryBasis, {
    previousEvidenceQueueFiles:78, previousEligibilityManifestFile:1, newEvidenceRecordFiles:9,
    checkedFiles:88, independentPublicationCount:null, canonicalDuplicateEvidenceShaCount:0,
    canonicalCatalogueUrlOnlyOverlapCount:1, selectedReferenceDuplicates:0, rightsClearedFiles:0
  });
});

test('nine exact distinct immutable evidence identities, not nine independent publication counts', () => {
  assert.equal(registry.newEvidenceRecordCount, 9);
  assert.equal(registry.entries.length, 9);
  for (const [i,[id,sha,schemaField,schemaIdentifier,stateField,state]] of expected.entries()) {
    const e = registry.entries[i], pin = e.immutableEvidence;
    assert.equal(e.sourceId, id);
    assert.equal(pin.identityKind, 'PINNED_EXTERNAL_EVIDENCE_NOT_RAW_PUBLICATION');
    assert.equal(pin.evidenceId, id + '-20270102');
    assert.equal(pin.sha256, sha);
    assert.equal(pin.schemaField, schemaField);
    assert.equal(pin.schemaIdentifier, schemaIdentifier);
    assert.equal(pin.stateField, stateField);
    assert.equal(pin.state, state);
    assert.ok(!priorHashes.includes(sha));
    assert.ok(!registry.previousPilot.sourceIds.includes(id));
  }
  assert.equal(new Set(registry.entries.map(e => e.immutableEvidence.sha256)).size, 9);
  assert.equal(new Set(registry.entries.map(e => e.sourceId)).size, 9);
  assert.equal(registry.entries[2].immutableEvidence.upstreamRecordId, 'son-ha-21292-reported-employed-labour-broad-2026');
  assert.equal(registry.entries[6].immutableEvidence.upstreamRecordId, 'VN-51-21334-Q4-2025-BC124-HOLD');
  assert.equal(registry.entries[7].immutableEvidence.upstreamRecordId, 'VN-51-21349-2025-PRELIM-LABOUR-HOLD');
  assert.equal(registry.entries[8].immutableEvidence.upstreamRecordId, 'VN-51-21370-2025-RURAL-BUSINESS-BC384-HOLD');
});

test('53 unique source-bound pointers in seven records; exact zero selection for other two', () => {
  assert.equal(registry.selectedReferenceCount, 53);
  assert.equal(registry.referenceBearingEvidenceRecordCount, 7);
  assert.equal(registry.metadataOnlyHoldEvidenceRecordCount, 2);
  const all = [];
  for (const [i,[id,,,,,,refs]] of expected.entries()) {
    const e = registry.entries[i];
    assert.equal(e.selectedReferenceCount, refs.length);
    assert.deepEqual(e.selectedReferenceIds, refs.map(ref => id + '#' + ref));
    assert.equal(e.disposition, refs.length ? 'REFERENCE_ONLY_HOLD' : 'METADATA_ONLY_HOLD');
    for (const ref of refs) {
      assert.match(ref, /\/(?:value|bound)$/);
      assert.ok(!e.excludedFromSelection.some(ex => ref === ex || ref.startsWith(ex + '/')));
    }
    all.push(...e.selectedReferenceIds);
  }
  assert.deepEqual(expected.map(e => e[6].length), [9,0,5,6,6,17,5,5,0]);
  assert.equal(all.length, 53);
  assert.equal(new Set(all).size, 53);
});

test('reference contract contains no observations, source body, absolute path or source resolver', () => {
  const forbidden = new Set(['path','filePath','immutableEvidenceFile','value','values','cells','bound','literalValue',
    'observationRows','derivedRows','observations','rawPdf','rawBody','rawImage','sourceBody','contact','phone','email','resolver']);
  const numericMetadata = new Set(['version','sourceCount','factReferenceCount','previousEvidenceQueueFiles',
    'previousEligibilityManifestFile','newEvidenceRecordFiles','checkedFiles','canonicalDuplicateEvidenceShaCount',
    'canonicalCatalogueUrlOnlyOverlapCount','selectedReferenceDuplicates','rightsClearedFiles','newEvidenceRecordCount',
    'referenceBearingEvidenceRecordCount','metadataOnlyHoldEvidenceRecordCount','selectedReferenceCount','actualVerifiedRows',
    'rightsClearedFacts','approvedReferences','actualOpenLicenseVerifiedRecords','directoryPdfPages','priorFactReferenceCount']);
  function visit(value, key = '') {
    if (typeof value === 'string') assert.doesNotMatch(value, /(?:^|[\s("'=])[A-Za-z]:[\\/]|file:\/\//i);
    if (typeof value === 'number') assert.ok(numericMetadata.has(key), key);
    if (!value || typeof value !== 'object') return;
    if (Array.isArray(value)) { for (const child of value) visit(child, key); return; }
    for (const [childKey, child] of Object.entries(value)) {
      assert.ok(!forbidden.has(childKey), childKey);
      visit(child, childKey);
    }
  }
  visit(registry);
  assert.equal(registry.numericValuesIncluded, false);
  assert.equal(registry.actualVerifiedRows, 0);
  assert.equal(registry.approvedReferences, 0);
  assert.equal(registry.rightsClearedFacts, 0);
});

test('attribution anchors and source issue dates remain distinct from catalogue dates and geography scope', () => {
  assert.deepEqual(registry.entries.map(e => e.publicationAnchors.length), [3,2,2,1,1,1,1,1,2]);
  for (const e of registry.entries) {
    for (const p of e.publicationAnchors) {
      assert.ok(p.publisher && p.locator && p.role);
      assert.match(p.url, /^https:\/\//);
      assert.equal(p.rawSha256, null);
      assert.equal(p.signatureCryptographicallyVerified, false);
    }
    assert.equal(e.geography.allocatedLocalityCode, null);
    assert.equal(e.measureContext.referenceInstant, null);
  }
  const [park,plan,sonha,thoai,nghi,nat,stt,sonmai,phuoc] = registry.entries;
  assert.deepEqual(park.publicationAnchors.map(p => p.publicationDate), ['2026-12-29','2027-01-01','2026-12-18']);
  assert.deepEqual(plan.publicationAnchors.map(p => [p.documentNumber,p.catalogueDocumentNumber,p.catalogueDate]), [[null,'5208/TB-SKHCN','2026-06-03'],[null,'10261/TB-SKHCN','2026-09-18']]);
  assert.deepEqual(sonha.publicationAnchors.map(p => [p.documentNumber,p.catalogueDocumentNumber,p.catalogueDate]), [[null,'285/BC-UBND','2026-06-24'],[null,'522/BC-UBND','2026-10-23']]);
  assert.equal(thoai.publicationAnchors[0].publicationDate, null);
  assert.equal(nghi.publicationAnchors[0].publicationDate, '2026-07-13');
  assert.equal(nat.publicationAnchors[0].publicationDate, '2026-10-03');
  assert.equal(stt.publicationAnchors[0].documentDate, '2025-12-18');
  assert.equal(stt.publicationAnchors[0].catalogueDate, '2026-04-14');
  assert.equal(sonmai.publicationAnchors[0].documentDate, null);
  assert.equal(sonmai.publicationAnchors[0].catalogueDate, '2026-04-16');
  assert.equal(phuoc.publicationAnchors[0].documentDate, '2025-12-02');
  assert.equal(phuoc.publicationAnchors[0].catalogueDate, '2025-12-03');
  assert.deepEqual(registry.entries.map(e => [e.geography.provinceCode,e.geography.localityCode]), [
    ['79',null],['79',null],['51','21292'],['91','30682'],['42','18352'],[null,null],
    ['51','21334'],['51','21349'],['51','21370']
  ]);
});

test('park bound, planning-only and whole-record small-cell/complement HOLD cannot be merged or released', () => {
  const [park,plan,,,,,,,phuoc] = registry.entries;
  assert.equal(park.geography.level, 'named_park_context_not_commune');
  assert.deepEqual(park.geography.contextLocalityCodes, ['26842','26857','26680']);
  assert.ok(park.selectedReferenceIds.includes('hcmc-park-context#/candidateReferences/7/bound'));
  assert.ok(!park.selectedReferenceIds.includes('hcmc-park-context#/candidateReferences/7/value'));
  assert.ok(park.excludedFromSelection.includes('/candidateReferences/9'));
  assert.deepEqual(park.nonSelectionAnchors[0].evidencePointers, ['/sources/3','/sources/4','/sources/5']);
  assert.equal(park.nonSelectionAnchors[0].allocationApproved, false);
  assert.deepEqual(plan.selectedReferenceIds, []);
  assert.ok(plan.excludedFromSelection.includes('/planningLeads'));
  assert.deepEqual(plan.metadataPointerRules, []);
  assert.deepEqual(phuoc.selectedReferenceIds, []);
  assert.deepEqual(phuoc.metadataPointerRules, []);
  assert.deepEqual(phuoc.excludedFromSelection, ['/sourceGroupRows','/reportedSubsetTotal','/quarantinedSmallCell','/wholeCommuneContext','/excludedDataAndCaveats']);
  assert.equal(phuoc.measureContext.quality, 'SMALL_CELL_AND_COMPLEMENT_DISCLOSURE_HOLD');
});

test('repeated citations, prior context and native catalogue URL-only overlap never add observations', () => {
  const sonha = registry.entries[2], thoai = registry.entries[3], nghi = registry.entries[4],
    nat = registry.entries[5], stt = registry.entries[6], sonmai = registry.entries[7];
  assert.equal(sonha.publicationAnchors[1].role, 'REPEATED_CITATION_NOT_SECOND_OBSERVATION');
  assert.ok(sonha.excludedFromSelection.includes('/singleContext/repeatedCorroboration'));
  assert.deepEqual(thoai.nonSelectionAnchors[0].priorPointers, ['/rows/10/4','/rows/10/5','/rows/10/6']);
  assert.equal(thoai.nonSelectionAnchors[0].priorEvidenceSha256, '22EDCCB1127C839A375AE2ED103C08EBC0226EB138142793F86131EF4E85A794');
  assert.equal(thoai.nonSelectionAnchors[0].newSelectionAllowed, false);
  assert.ok(nghi.excludedFromSelection.includes('/quarantine'));
  assert.match(nghi.measureContext.review, /No outside-province versus foreign split/);
  assert.equal(nat.nonSelectionAnchors[0].catalogueMetadataSha256,'87C732D3904CFFF172D6FC81F3831EA6D8FA39EA80D6534296E661CDFFAECAAD');
  assert.equal(nat.nonSelectionAnchors[0].catalogueRowPointer,'/rows/0');
  assert.equal(nat.nonSelectionAnchors[0].priorFactReferenceCount, 0);
  assert.ok(stt.excludedFromSelection.includes('/reportedSharesHeld'));
  assert.ok(stt.excludedFromSelection.includes('/quarantinedSecondaryContext'));
  assert.ok(sonmai.excludedFromSelection.includes('/quarantinedPopulationContext'));
  assert.match(nat.measureContext.quality,/ROUNDED_COUNTS/);
  assert.match(sonmai.measureContext.quality,/NOT_FINAL/);
});

test('only national release is a cited-fact review candidate; no licence or receipt or activation', () => {
  assert.deepEqual(registry.sourceStatuses, ['CITED_PUBLISHED_FACT_CANDIDATE','OPEN_LICENSE_VERIFIED','DATABASE_SUPPLIED_RESTRICTED','HOLD']);
  assert.deepEqual(registry.entries.map(e => e.candidateClass), ['HOLD','HOLD','HOLD','HOLD','HOLD','CITED_PUBLISHED_FACT_CANDIDATE','HOLD','HOLD','HOLD']);
  for (const e of registry.entries) {
    assert.equal(e.actualRightsDecision, 'HOLD_UNREVIEWED');
    assert.equal(e.actualOpenLicenceId, null);
    assert.equal(e.actualOpenLicenceUrl, null);
    assert.equal(e.publisherDatasetId, null);
    assert.equal(e.sourceAcquisitionClass, 'OFFICIAL_PUBLIC_SOURCE_OBSERVED_NOT_DATABASE_SUPPLIED');
    assert.equal(e.noValuesCopied, true);
    for (const key of ['canResolveFactValues','displayApproved','redistributionApproved','ingestionApproved','activationApproved']) assert.equal(e[key], false);
  }
  assert.equal(registry.actualOpenLicenseVerifiedRecords, 0);
  assert.equal(registry.manualReview.status,'REQUIRED_NOT_RECEIVED');
  for (const key of ['receiptId','reviewDecision','reviewedAt','reviewerRole','licenceProof','sourceImmutableRawBytesProof','approvedAudience']) assert.equal(registry.manualReview[key],null);
  assert.equal(registry.manualReview.currentLawAndTermsRecheckRequired,true);
  assert.equal(registry.manualReview.priorLegalReferencesAreNotRightsGrants,true);
  assert.deepEqual(registry.manualReview.approvedReferenceIds,[]);
  assert.equal(registry.manualReview.requiredEvidence.length,8);
  held(review(registry), true);
  held(review(clone()), true);
});

test('reference graph and exact review result are deeply frozen', () => {
  function check(x) {
    if (!x || typeof x !== 'object') return;
    assert.ok(Object.isFrozen(x));
    for (const child of Object.values(x)) check(child);
  }
  check(registry);
  check(review(clone()));
  assert.throws(() => { registry.entries[0].selectedReferenceIds.push('FORGED'); }, TypeError);
  assert.throws(() => { registry.gates.enabled = true; }, TypeError);
});

test('unknown identity, duplicate, moved, substituted, suppressed or appended references fail closed', () => {
  for (const x of [undefined,null,'',[],{},1,JSON.stringify(registry)]) held(review(x));
  for (const change of [
    x => { x.schema = 'atlas.other/v1'; },
    x => { x.previousPilot.moduleSha256 = 'A'.repeat(64); },
    x => { x.previousPilot.factReferenceCount = 104; },
    x => { x.entries.reverse(); },
    x => { x.entries.pop(); },
    x => { x.entries.push(x.entries[0]); },
    x => { x.entries[0].immutableEvidence.sha256 = priorHashes[0]; },
    x => { x.entries[0].immutableEvidence.schemaIdentifier = 'other'; },
    x => { x.entries[0].publicationAnchors[0].rawSha256 = x.entries[0].immutableEvidence.sha256; },
    x => { x.entries[0].publicationAnchors[0].signatureCryptographicallyVerified = true; },
    x => { x.entries[0].selectedReferenceIds[0] = x.entries[0].selectedReferenceIds[1]; },
    x => { x.entries[0].selectedReferenceIds[0] = x.entries[5].selectedReferenceIds[0]; },
    x => { x.entries[0].selectedReferenceIds[7] = 'hcmc-park-context#/candidateReferences/7/value'; },
    x => { x.entries[0].selectedReferenceIds.push('hcmc-park-context#/candidateReferences/9/value'); },
    x => { x.entries[1].selectedReferenceIds.push('hcmc-dost-planning#/planningLeads/0'); },
    x => { x.entries[3].selectedReferenceIds.push('an-giang-thoai-son-increment#/priorContextReferences'); },
    x => { x.entries[6].selectedReferenceIds.push('quang-ngai-son-tay-thuong#/reportedSharesHeld/0/value'); },
    x => { x.entries[8].selectedReferenceIds.push('quang-ngai-phuoc-giang-disclosure-hold#/sourceGroupRows/0/reportedTotal'); },
    x => { x.entries[8].selectedReferenceIds.push('quang-ngai-phuoc-giang-disclosure-hold#/reportedSubsetTotal/reportedTotal'); },
    x => { x.entries[8].selectedReferenceIds.push('quang-ngai-phuoc-giang-disclosure-hold#/wholeCommuneContext/value'); },
    x => { x.selectedReferenceCount++; },
    x => { x.entries[0].value = 'SYNTHETIC'; },
    x => { x.entries[0].filePath = 'synthetic-local-path'; }
  ]) altered(change);
});

test('changed scope, rights, receipt, confidentiality or any gate cannot turn metadata into use', () => {
  for (const change of [
    x => { x.previousPilot.rightsTransferAllowed = true; },
    x => { x.entries[0].geography.localityCode = x.entries[0].geography.contextLocalityCodes[0]; },
    x => { x.entries[1].candidateClass = 'CITED_PUBLISHED_FACT_CANDIDATE'; },
    x => { x.entries[6].measureContext.quality = 'FINAL'; },
    x => { x.entries[5].candidateClass = 'OPEN_LICENSE_VERIFIED'; },
    x => { x.entries[5].candidateClass = 'DATABASE_SUPPLIED_RESTRICTED'; },
    x => { x.entries[5].actualRightsDecision = 'APPROVED'; },
    x => { x.entries[5].actualOpenLicenceId = 'SYNTHETIC'; },
    x => { x.entries[5].publisherDatasetId = 'SYNTHETIC'; },
    x => { x.entries[5].sourceAcquisitionClass = 'DATABASE_SUPPLIED'; },
    x => { x.entries[8].excludedFromSelection = []; },
    x => { x.entries[8].disposition = 'REFERENCE_ONLY_HOLD'; },
    x => { x.entries[0].canResolveFactValues = true; },
    x => { x.entries[0].displayApproved = true; },
    x => { x.entries[0].redistributionApproved = true; },
    x => { x.entries[0].ingestionApproved = true; },
    x => { x.entries[0].activationApproved = true; },
    x => { x.numericValuesIncluded = true; },
    x => { x.manualReview.receiptId = 'SYNTHETIC'; },
    x => { x.manualReview.approvedAudience = 'ALL'; },
    x => { x.manualReview.approvedReferenceIds = [x.entries[0].selectedReferenceIds[0]]; }
  ]) altered(change);
  for (const key of gateNames) {
    altered(x => { x.gates[key] = true; });
    altered(x => { delete x.gates[key]; });
  }
});

test('unknown own properties, sparse arrays, accessor and non-plain shape remain held', () => {
  altered(x => { x[Symbol('extra')] = false; });
  altered(x => { Object.defineProperty(x,'hidden',{value:false}); });
  altered(x => { delete x.entries[0].selectedReferenceIds[0]; });
  altered(x => { Object.setPrototypeOf(x,{other:true}); });
  let invoked = 0;
  const candidate = clone();
  Object.defineProperty(candidate,'entries',{enumerable:true,get(){invoked++;return registry.entries;}});
  held(review(candidate));
  assert.equal(invoked, 0);
  held(review(new Proxy(clone(), {ownKeys(){throw new Error('synthetic');}})));
});
