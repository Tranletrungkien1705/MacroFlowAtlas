import assert from 'node:assert/strict';
import { test } from 'node:test';
import {
  PUBLISHED_FACT_PILOT_REGISTRY as registry,
  reviewPublishedFactPilotRegistry
} from './atlas-published-fact-pilot-registry-v1.mjs';

const clone = () => JSON.parse(JSON.stringify(registry));
const range = n => Array.from({ length: n }, (_, i) => i);
const grid = (prefix, rows, columns, field) =>
  range(rows).flatMap(row => range(columns).map(column => `${prefix}/${row}/${field}/${column}`));
const expected = [
  {
    id: 'ha-tinh-battery',
    evidenceId: 'vn.ha_tinh.42.industrial_battery_output.2026h1.report_176_20260630',
    sha: 'EC8F6348698E294708170B6A1BC69B718D1B3E55F7595EEBA2B1B0F3370813A6',
    schema: ['schemaVersion', 1],
    status: 'SOURCE_ONLY_REVIEW_HOLD',
    refs: [...grid('/selectedTables/0/rows', 2, 5, 'cells'), ...grid('/selectedTables/1/rows', 2, 4, 'cells')]
  },
  {
    id: 'hcmc-retail',
    evidenceId: 'minivehicle-hcmc-79-retail-table10-202608-hold',
    sha: '4A3362BCF4501281B0F04841FF92E83A06AD62DF922872D2C79DB4DBE3487ED8',
    schema: ['schema', 'vn-official-factual-source-evidence-v1'],
    status: 'SOURCE_ONLY_HOLD',
    refs: grid('/table/rows', 3, 5, 'values')
  },
  {
    id: 'vn-lfs',
    evidenceId: 'minihr-atlas-vn-lfs-q1-2026-core-digital-hold',
    sha: '4A295F4329EC320CB058D2024ACD0B9A5A91BB0B713F639F72EE10C6F614CA3E',
    schema: ['schema', 'vn-official-factual-source-evidence-v1'],
    status: 'SOURCE_ONLY_HOLD',
    refs: [
      ...grid('/broadSectorSeries/rows', 9, 3, 'values'),
      ...range(3).flatMap(i => [`/coreDigitalIndustries/rows/${i}/personsMillion`, `/coreDigitalIndustries/rows/${i}/sharePercent`]),
      '/q1Context/labourForce/value', '/q1Context/employedTotal/value',
      ...range(3).map(i => `/q1Context/broadSectorShares/values/${i}`)
    ]
  },
  {
    id: 'hcmc-iip',
    evidenceId: 'atlas-hcmc-79-iip-nov2026-industrial-labour-context-hold',
    sha: 'AD03D4E1945F28843EFEC255D529B7495B055C8CA1B96006206B8CB1FD2007CD',
    schema: ['schema', 'vn-official-factual-source-evidence-v1'],
    status: 'SOURCE_ONLY_HOLD',
    refs: grid('/productionIndex/rows', 8, 4, 'values')
  }
];

function assertHeld(out, exact = false) {
  assert.equal(out.status, 'HOLD_METADATA_ONLY');
  assert.equal(out.exactPinnedMetadata, exact);
  assert.equal(out.reason, exact ? 'EXACT_PINNED_REFERENCES_MANUAL_RECEIPT_REQUIRED' : 'REGISTRY_IDENTITY_OR_SHAPE_MISMATCH');
  assert.equal(out.sourceCount, exact ? 4 : 0);
  assert.equal(out.factReferenceCount, exact ? 103 : 0);
  assert.equal(out.actualVerifiedRows, 0);
  assert.equal(out.rightsClearedFacts, 0);
  assert.equal(out.displayApproved, false);
  assert.equal(out.manualReceiptRequired, true);
  assert.deepEqual(out.gates, registry.gates);
  assert.ok(Object.values(out.gates).every(value => value === false));
  assert.equal(Object.hasOwn(out, 'sources'), false);
  assert.equal(Object.hasOwn(out, 'observations'), false);
}

const altered = change => {
  const input = clone();
  change(input);
  assertHeld(reviewPublishedFactPilotRegistry(input));
};

test('immutable manifest identity and original 78-file queue remain HOLD', () => {
  assert.deepEqual(registry.sourceManifest, {
    schema: 'atlas-published-fact-pilot-eligibility-manifest-v1',
    manifestId: 'atlas-factual-registry-pilot-eligibility-20270102-hold',
    sha256: '80D5A1FC0FA0CD55B76914D90C1576DB0AD9A7332F9BC76E432E0FC4651632DD',
    asOfLocalDate: '2027-01-02',
    status: 'SOURCE_ONLY_ELIGIBILITY_REVIEW_HOLD',
    evidenceKind: 'IMMUTABLE_ELIGIBILITY_MANIFEST_NOT_RAW_PUBLICATION'
  });
  assert.equal(registry.schema, 'atlas.published-fact-pilot-registry/v1');
  assert.equal(registry.version, 1);
  assert.equal(registry.status, 'HOLD_METADATA_ONLY');
  assert.deepEqual(registry.queueSummary, {
    priorEvidenceFiles: 78, pilotFiles: 4, secondaryOfficialAggregateReviewFiles: 25,
    metadataLegalDesignQaOnlyFiles: 14, otherSourceSpecificHoldFiles: 35,
    rightsClearedFiles: 0, rightsClearedFacts: 0, appActivatedFacts: 0
  });
});

test('four immutable evidence identities and distinct raw PDF hold', () => {
  assert.equal(registry.sources.length, 4);
  for (const [i, e] of expected.entries()) {
    const s = registry.sources[i];
    assert.equal(s.sourceId, e.id);
    assert.deepEqual(s.immutableEvidence, {
      evidenceId: e.evidenceId, schemaField: e.schema[0], schemaIdentifier: e.schema[1],
      sha256: e.sha, status: e.status
    });
    assert.equal(s.sourceRawPdfSha256, null);
    assert.equal(s.signatureCryptographicallyVerified, false);
    assert.equal(s.sourceAcquisitionClass, 'PUBLIC_OFFICIAL_PUBLICATION_OBSERVED_NOT_DATABASE_SUPPLIED');
  }
});

test('exact 103 unique source-bound JSON pointer IDs, no excluded subgroup', () => {
  assert.equal(registry.sourceCount, 4);
  assert.equal(registry.factReferenceCount, 103);
  const refs = [];
  for (const [i, e] of expected.entries()) {
    const s = registry.sources[i];
    assert.deepEqual(s.selectedFactIds, e.refs.map(ref => e.id + '#' + ref));
    assert.equal(s.selectedFactCount, e.refs.length);
    for (const ref of s.selectedFactIds) {
      const pointer = ref.split('#')[1];
      assert.ok(!s.excludedSubtrees.some(ex => pointer === ex || pointer.startsWith(ex + '/')));
    }
    refs.push(...s.selectedFactIds);
  }
  assert.equal(new Set(refs).size, 103);
  assert.equal(refs.length, 103);
  assert.deepEqual(expected.map(e => e.refs.length), [18, 15, 38, 32]);
});

test('no local paths, data cells or numeric observations in the reference contract', () => {
  const forbidden = new Set(['path', 'filePath', 'immutableEvidenceFile', 'value', 'values', 'cells', 'literalValue', 'observations', 'sourceBody', 'rawPdf', 'rawBody', 'rawImage']);
  function walk(value) {
    if (typeof value === 'string') assert.doesNotMatch(value, /[A-Z]:[\\/]/);
    if (!value || typeof value !== 'object') return;
    for (const [key, child] of Object.entries(value)) {
      assert.ok(!forbidden.has(key), key);
      walk(child);
    }
  }
  walk(registry);
  assert.equal(registry.numericValuesIncluded, false);
  assert.equal(registry.actualVerifiedRows, 0);
  assert.equal(registry.rightsClearedFacts, 0);
});

test('publication attribution, exact reference locators and source quality separate from rights', () => {
  const [ht, retail, lfs, iip] = registry.sources.map(s => s.publication);
  assert.equal(ht.publisher, 'Thống kê tỉnh Hà Tĩnh');
  assert.equal(ht.reportNumber, '176/BC-TKT');
  assert.equal(ht.issueDate, '2026-06-30');
  assert.equal(ht.catalogueDate, '2026-08-06');
  assert.deepEqual(ht.locators.map(l => [l.table, l.pdfPages, l.printedPages]), [['12', [16, 17], [43, 44]], ['13', [18, 19], [45, 46]]]);
  assert.deepEqual(ht.qualityStatusGroups.map(g => g.statuses), [
    ['REPORTED_PERFORMED_NOT_FINAL','ESTIMATE','CUMULATIVE_WITH_ESTIMATED_JUNE_NOT_FINAL','SOURCE_REPORTED_INDEX','SOURCE_REPORTED_INDEX'],
    ['REPORTED_PERFORMED_NOT_FINAL','ESTIMATE','SOURCE_REPORTED_INDEX','SOURCE_REPORTED_INDEX']
  ]);
  assert.equal(retail.issueDate, null);
  assert.equal(retail.catalogueDate, '2026-09-04');
  assert.deepEqual(retail.locators, [{ table: '10', pdfPages: [10], printedPages: [30] }]);
  assert.deepEqual(retail.qualityStatusGroups[0].statuses, ['reported','estimated','estimated','estimated_period_index','estimated_period_index']);
  assert.equal(lfs.issueDate, '2026-04-04');
  assert.equal(lfs.geography.level, 'national');
  assert.equal(lfs.geography.provinceCode, null);
  assert.deepEqual(lfs.qualityStatusGroups[0].statuses, ['NOT_EXPLICITLY_SPECIFIED_FOR_SELECTED_CHARTS']);
  assert.equal(iip.issueDate, '2026-11-30');
  assert.equal(iip.catalogueDate, '2026-12-01');
  assert.deepEqual(iip.locators, [{ table: '3', pdfPages: [3], printedPages: [23] }]);
  assert.deepEqual(iip.qualityStatusGroups[0].statuses, ['NOT_EXPLICIT_IN_TABLE','ESTIMATED_NOVEMBER_PER_NARRATIVE','ESTIMATED_NOVEMBER_PER_NARRATIVE','NOT_EXPLICIT_IN_TABLE']);
  for (const s of registry.sources) {
    assert.equal(s.publication.geography.communeCode, null);
    assert.ok(s.publication.publisher && s.publication.unitScope);
    assert.match(s.publication.catalogueUrl, /^https:\/\//);
    assert.match(s.publication.attachmentUrl, /^https:\/\//);
  }
});

test('four eligibility classes are not four grants; six legal instruments and source-term anchors remain evidence only', () => {
  assert.deepEqual(registry.eligibilityClasses.map(c => c.id), [
    'CITED_PUBLISHED_FACT_CANDIDATE', 'OPEN_LICENSE_VERIFIED', 'DATABASE_SUPPLIED_RESTRICTED', 'HOLD'
  ]);
  for (const c of registry.eligibilityClasses) {
    assert.equal(c.requiresManualApproval, true);
    assert.equal(c.accessOrDisplayAllowed, false);
  }
  assert.deepEqual(registry.legalReferences.map(l => [l.id, l.provisions.length]), [
    ['statistics-vbhn37-2026', 3], ['ip-vbhn160-2026', 2], ['electronic-transactions-vbhn185-2026', 1],
    ['decree194-2025', 3], ['nso-decision1043', 4], ['nso-decision963-2026', 5]
  ]);
  const qd963 = registry.legalReferences[5];
  assert.equal(qd963.effective, '2026-12-25');
  assert.equal(qd963.notOpenLicence, true);
  assert.equal(qd963.directPdfBytesAndVisualProof, 'HOLD_INACCESSIBLE');
  assert.equal(qd963.provisions[3].article, 'Regulation 20,21(1–3)');
  assert.match(qd963.provisions[3].url, /#page=15$/);
  assert.equal(registry.legalReferences[3].latestAmendmentRecheckRequiredBeforeUse, true);
  assert.equal(registry.legalReferences[4].actualDatasetLicenceObserved, false);
  for (const legal of registry.legalReferences) {
    assert.match(legal.officialRegisterUrl, /^https:\/\//);
    assert.equal(legal.rawSha256, null);
    assert.equal(legal.cryptographicVerification, false);
    for (const provision of legal.provisions) assert.equal(provision.url, legal.sourceUrl + '#page=' + provision.pdfPage);
  }
  assert.equal(registry.websiteTermsEvidence.length, 4);
  for (const s of registry.sources) {
    assert.equal(s.candidateClass, 'CITED_PUBLISHED_FACT_CANDIDATE');
    assert.equal(s.actualRightsDecision, 'HOLD_UNREVIEWED');
    assert.equal(s.actualOpenLicenceId, null);
    assert.equal(s.actualOpenLicenceUrl, null);
    assert.equal(s.publisherDatasetId, null);
    assert.equal(s.noValuesCopied, true);
    assert.equal(s.displayApproved, false);
    assert.equal(s.redistributionApproved, false);
    assert.equal(s.ingestionApproved, false);
    assert.ok(registry.websiteTermsEvidence.some(t => t.sourceId === s.termsEvidenceSourceId && t.notOpenLicence));
  }
});

test('missing manual receipt and all gates remain false on exact candidate', () => {
  const m = registry.manualReview;
  assert.equal(m.status, 'REQUIRED_NOT_RECEIVED');
  for (const key of ['receiptId','reviewDecision','reviewedAt','reviewerRole','licenceProof','sourceImmutableRawBytesProof','approvedAudience']) {
    assert.equal(m[key], null);
  }
  assert.equal(m.currentLawAndTermsRecheckRequired, true);
  assert.deepEqual(m.approvedFactIds, []);
  assert.equal(m.requiredEvidence.length, 8);
  assertHeld(reviewPublishedFactPilotRegistry(registry), true);
  assertHeld(reviewPublishedFactPilotRegistry(clone()), true);
});

test('reference graph cannot be mutated after import or review', () => {
  function check(value) {
    if (!value || typeof value !== 'object') return;
    assert.equal(Object.isFrozen(value), true);
    Object.values(value).forEach(check);
  }
  check(registry);
  check(reviewPublishedFactPilotRegistry(clone()));
  assert.throws(() => { registry.sources[0].selectedFactIds.push('FORGED'); }, TypeError);
  assert.throws(() => { registry.gates.displayApproved = true; }, TypeError);
});

test('malformed or unrecognized registry identity is held with zero references', () => {
  for (const value of [undefined, null, '', [], {}, 1, JSON.stringify(registry)]) {
    assertHeld(reviewPublishedFactPilotRegistry(value));
  }
  for (const change of [
    x => { x.schema = 'atlas.other/v1'; },
    x => { x.sourceManifest.sha256 = 'A'.repeat(64); },
    x => { x.sources.reverse(); },
    x => { x.sources.pop(); },
    x => { x.sources.push(x.sources[0]); },
    x => { x.sources[0].immutableEvidence.sha256 = 'A'.repeat(64); },
    x => { x.sources[0].immutableEvidence.schemaIdentifier = 'other'; },
    x => { x.sources[0].sourceRawPdfSha256 = x.sources[0].immutableEvidence.sha256; },
    x => { x.sources[0].signatureCryptographicallyVerified = true; },
    x => { x.sources[0].path = 'synthetic-local-path'; }
  ]) altered(change);
});

test('duplicate, moved, substituted, excluded or appended fact IDs are held', () => {
  for (const change of [
    x => { x.factReferenceCount = 102; },
    x => { x.sources[0].selectedFactCount = 19; },
    x => { x.sources[0].selectedFactIds.pop(); },
    x => { x.sources[0].selectedFactIds[0] = x.sources[0].selectedFactIds[1]; },
    x => { x.sources[0].selectedFactIds[0] = x.sources[1].selectedFactIds[0]; },
    x => { x.sources[0].selectedFactIds[0] = 'ha-tinh-battery#/separateNarrative/0'; },
    x => { x.sources[2].selectedFactIds[0] = 'vn-lfs#/negativeEvidence/0'; },
    x => { x.sources[3].selectedFactIds[0] = 'hcmc-iip#/heldDetailedLabourStatements/0'; },
    x => { x.sources[0].selectedFactIds.push('ha-tinh-battery#/selectedTables/0/rows/0/cells/99'); },
    x => { x.sources[0].value = 123; }
  ]) altered(change);
});

test('source quality, receipt, rights and every activation gate cannot be promoted', () => {
  for (const candidateClass of ['OPEN_LICENSE_VERIFIED','DATABASE_SUPPLIED_RESTRICTED','HOLD']) {
    altered(x => { x.sources[0].candidateClass = candidateClass; });
  }
  for (const change of [
    x => { x.sources[1].publication.issueDate = x.sources[1].publication.catalogueDate; },
    x => { x.sources[2].publication.qualityStatusGroups[0].statuses[0] = 'official'; },
    x => { x.sources[3].publication.qualityStatusGroups[0].statuses[0] = 'estimated'; },
    x => { x.sources[0].actualRightsDecision = 'APPROVED'; },
    x => { x.sources[0].actualOpenLicenceId = 'UNVERIFIED'; },
    x => { x.sources[0].sourceAcquisitionClass = 'DATABASE_SUPPLIED'; },
    x => { x.sources[0].displayApproved = true; },
    x => { x.sources[0].redistributionApproved = true; },
    x => { x.sources[0].ingestionApproved = true; },
    x => { x.eligibilityClasses[0].accessOrDisplayAllowed = true; },
    x => { x.legalReferences[5].notOpenLicence = false; },
    x => { x.manualReview.receiptId = 'SYNTHETIC-NOT-APPROVED'; },
    x => { x.manualReview.approvedFactIds = [x.sources[0].selectedFactIds[0]]; },
    x => { x.manualReview.approvedAudience = 'ALL'; },
    x => { x.numericValuesIncluded = true; }
  ]) altered(change);
  for (const key of Object.keys(registry.gates)) {
    altered(x => { x.gates[key] = true; });
    altered(x => { delete x.gates[key]; });
  }
});

test('unknown own fields, accessor, sparse array and non-plain shape held', () => {
  altered(x => { x[Symbol('extra')] = false; });
  altered(x => { Object.defineProperty(x, 'hiddenExtra', { value: false }); });
  altered(x => { delete x.sources[0].selectedFactIds[0]; });
  altered(x => { Object.setPrototypeOf(x, { x: 1 }); });
  let touched = 0;
  const input = clone();
  Object.defineProperty(input, 'sources', { enumerable: true, get() { touched++; return registry.sources; } });
  assertHeld(reviewPublishedFactPilotRegistry(input));
  assert.equal(touched, 0);
});
