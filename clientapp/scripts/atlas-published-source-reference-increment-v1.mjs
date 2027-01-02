// Dormant incremental source-reference metadata only; no observation values or permission to use them.
// No imports, source resolver, filesystem, network, scheduler, application entry point or rights promotion.
const freeze = value => {
  if (value && typeof value === 'object') {
    Object.values(value).forEach(freeze);
    Object.freeze(value);
  }
  return value;
};

export const PUBLISHED_SOURCE_REFERENCE_INCREMENT = freeze({
  "schema": "atlas.published-source-reference-increment/v1",
  "version": 1,
  "status": "HOLD_METADATA_ONLY",
  "identityBasis": "Additive, independently frozen source-reference identities; no app entry point or source resolver.",
  "previousPilot": {"schema":"atlas.published-fact-pilot-registry/v1","moduleSha256":"354A22498D4D0AB2809096C18DCC1778487CC3EAA249438F0303EAFAFFFA69BF","testSha256":"EB7C5D7CB1A5D80A72FFC5F676B6C91EE88E25F853575EA4D22FFC55AE0DD6FF","eligibilityManifestSha256":"80D5A1FC0FA0CD55B76914D90C1576DB0AD9A7332F9BC76E432E0FC4651632DD","sourceCount":4,"factReferenceCount":103,"evidenceSha256s":["EC8F6348698E294708170B6A1BC69B718D1B3E55F7595EEBA2B1B0F3370813A6","4A3362BCF4501281B0F04841FF92E83A06AD62DF922872D2C79DB4DBE3487ED8","4A295F4329EC320CB058D2024ACD0B9A5A91BB0B713F639F72EE10C6F614CA3E","AD03D4E1945F28843EFEC255D529B7495B055C8CA1B96006206B8CB1FD2007CD"],"sourceIds":["ha-tinh-battery","hcmc-retail","vn-lfs","hcmc-iip"],"legalReferenceIds":["statistics-vbhn37-2026","ip-vbhn160-2026","electronic-transactions-vbhn185-2026","decree194-2025","nso-decision1043","nso-decision963-2026"],"unchangedRequired":true,"rightsTransferAllowed":false},
  "inventoryBasis": {"previousEvidenceQueueFiles":78,"previousEligibilityManifestFile":1,"newEvidenceRecordFiles":9,"checkedFiles":88,"independentPublicationCount":null,"canonicalDuplicateEvidenceShaCount":0,"canonicalCatalogueUrlOnlyOverlapCount":1,"selectedReferenceDuplicates":0,"rightsClearedFiles":0},
  "newEvidenceRecordCount": 9,
  "referenceBearingEvidenceRecordCount": 7,
  "metadataOnlyHoldEvidenceRecordCount": 2,
  "selectedReferenceCount": 53,
  "numericValuesIncluded": false,
  "actualVerifiedRows": 0,
  "rightsClearedFacts": 0,
  "approvedReferences": 0,
  "sourceStatuses": ["CITED_PUBLISHED_FACT_CANDIDATE","OPEN_LICENSE_VERIFIED","DATABASE_SUPPLIED_RESTRICTED","HOLD"],
  "actualOpenLicenseVerifiedRecords": 0,
  "entries": [
    {
      "sourceId": "hcmc-park-context",
      "immutableEvidence": {"identityKind":"PINNED_EXTERNAL_EVIDENCE_NOT_RAW_PUBLICATION","evidenceId":"hcmc-park-context-20270102","upstreamRecordId":null,"schemaField":"schemaVersion","schemaIdentifier":"atlas.park-employment-context.hold.v1","stateField":"status","state":"SOURCE_REFERENCE_ONLY_HOLD","sha256":"04701DF07F79D67AC503C5FFF5CF6DF4D9CCE417935798CB93D13CA75F2A0F4B"},
      "disposition": "REFERENCE_ONLY_HOLD",
      "candidateClass": "HOLD",
      "priorSourceRightsStatus": "HOLD",
      "actualRightsDecision": "HOLD_UNREVIEWED",
      "actualOpenLicenceId": null,
      "actualOpenLicenceUrl": null,
      "publisherDatasetId": null,
      "termsStatus": "NO_EXPLICIT_OPEN_DATA_LICENCE_VERIFIED",
      "sourceAcquisitionClass": "OFFICIAL_PUBLIC_SOURCE_OBSERVED_NOT_DATABASE_SUPPLIED",
      "publicationAnchors": [
        {"publisher":"Ban Quản lý Khu Công nghệ cao Thành phố Hồ Chí Minh","url":"https://shtp.hochiminhcity.gov.vn/khu-cong-nghe-cao-tphcm-dong-hanh-cung-doanh-nghiep-thuc-day-khoa-hoc-cong-nghe-va-doi-moi-sang-tao-1268.htm","publicationDate":"2026-12-29","role":"OWN_AUTHORITY_MEETING_CONTEXT","locator":"2026 annual meeting report, park labour and projects; source anchor /sources/0","catalogueUrl":null,"catalogueDate":null,"documentNumber":null,"rawSha256":null,"signatureCryptographicallyVerified":false,"documentDate":null,"catalogueDocumentNumber":null},
        {"publisher":"Phòng Cảnh sát PCCC và CNCH, Công an Thành phố Hồ Chí Minh","url":"https://pccc-congan.hochiminhcity.gov.vn/w/kcn-dat-do-i-dam-bao-dam-antt-an-toan-2701010110","publicationDate":"2027-01-01","role":"OWN_AUTHORITY_MEETING_CONTEXT","locator":"2026 year-end park meeting report; source anchor /sources/1","catalogueUrl":null,"catalogueDate":null,"documentNumber":null,"rawSha256":null,"signatureCryptographicallyVerified":false,"documentDate":null,"catalogueDocumentNumber":null},
        {"publisher":"HĐND xã Đất Đỏ via HĐND Thành phố Hồ Chí Minh","url":"https://hdnd.hochiminhcity.gov.vn/tin-tuc/tin-hoat-dong-hdnd-cap-xa/hdnd-xa-dat-do-khoa-ii-to-chuc-ky-hop-thu-tam-ky-hop-thuong-le-cuoi-nam-2026","publicationDate":"2026-12-18","role":"OWN_AUTHORITY_MEETING_CONTEXT","locator":"2026 socioeconomic review meeting; work context, not commune stock; source anchor /sources/2","catalogueUrl":null,"catalogueDate":null,"documentNumber":null,"rawSha256":null,"signatureCryptographicallyVerified":false,"documentDate":null,"catalogueDocumentNumber":null}
      ],
      "geography": {"level":"named_park_context_not_commune","country":"VN","provinceCode":"79","localityCode":null,"contextLocalityCodes":["26842","26857","26680"],"directoryVersion":"19/2025/QĐ-TTg","directoryAnchor":"https://datafiles.chinhphu.vn/cpp/files/vbpq/2025/7/19ttg.signed.pdf","directoryPdfPages":[114,118],"allocatedLocalityCode":null,"provinceLabel":"Thành phố Hồ Chí Minh"},
      "measureContext": {"periodContext":"2026 annual and year-end meeting contexts; differing authorities and dates","referenceInstant":null,"measureScope":"Reported named park labour, partial named occupation groups, project/investor counts, strict lower bound","unitScope":"persons, projects, investors; threshold bound is not exact count","quality":"REPORTED_AUTHORITY_MEETING_CONTEXT_NOT_FORMAL_CENSUS","review":"No exhaustive occupation categories, division of park quantities by ward, residual totals, additions across project/investor universes, inferred hires, or occupancy without denominator."},
      "selectedReferenceCount": 9,
      "selectedReferenceIds": [
        "hcmc-park-context#/candidateReferences/0/value",
        "hcmc-park-context#/candidateReferences/1/value",
        "hcmc-park-context#/candidateReferences/2/value",
        "hcmc-park-context#/candidateReferences/3/value",
        "hcmc-park-context#/candidateReferences/4/value",
        "hcmc-park-context#/candidateReferences/5/value",
        "hcmc-park-context#/candidateReferences/6/value",
        "hcmc-park-context#/candidateReferences/7/bound",
        "hcmc-park-context#/candidateReferences/8/value"
      ],
      "metadataPointerRules": ["/candidateReferences/{row}/{id,sourceId,parkId,measure,unit,comparison,period,referenceInstant,method,classificationSystem}","/sources/{sourceIndex}/{id,publisher,url,publishedDate,referencePeriod}"],
      "excludedFromSelection": ["/candidateReferences/9","/geography","/unverifiedOrExcluded","/observationRows","/derivedRows","/approvedRows"],
      "nonSelectionAnchors": [{"kind":"PARK_BOUNDARY_LEGAL_AND_IMPLEMENTATION_CONTEXT_NOT_LABOUR","evidencePointers":["/sources/3","/sources/4","/sources/5"],"allocationApproved":false}],
      "noValuesCopied": true,
      "canResolveFactValues": false,
      "displayApproved": false,
      "redistributionApproved": false,
      "ingestionApproved": false,
      "activationApproved": false
    },
    {
      "sourceId": "hcmc-dost-planning",
      "immutableEvidence": {"identityKind":"PINNED_EXTERNAL_EVIDENCE_NOT_RAW_PUBLICATION","evidenceId":"hcmc-dost-planning-20270102","upstreamRecordId":null,"schemaField":"schemaVersion","schemaIdentifier":"atlas.hcmc-dost-labour-research-planning-leads.hold.v1","stateField":"status","state":"PLANNING_METADATA_ONLY_HOLD","sha256":"251063CD28128C249541305CFA64678A4C4362BAF1AC6A8399CA853693553E5F"},
      "disposition": "METADATA_ONLY_HOLD",
      "candidateClass": "HOLD",
      "priorSourceRightsStatus": "HOLD",
      "actualRightsDecision": "HOLD_UNREVIEWED",
      "actualOpenLicenceId": null,
      "actualOpenLicenceUrl": null,
      "publisherDatasetId": null,
      "termsStatus": "SOURCE_COPYRIGHT_NOTICE_OBSERVED_NOT_OPEN_LICENCE",
      "sourceAcquisitionClass": "OFFICIAL_PUBLIC_SOURCE_OBSERVED_NOT_DATABASE_SUPPLIED",
      "publicationAnchors": [
        {"publisher":"Sở Khoa học và Công nghệ Thành phố Hồ Chí Minh","url":"https://dost.hochiminhcity.gov.vn/documents/2446/TB_dat_hang_thuc_hien_10_nhiem_vu_2026.signed.signed.signed.signed.signed.pdf","publicationDate":null,"role":"PLANNING_AND_SELECTION_NOTICE_NOT_AWARD_OR_RESULT","locator":"Official catalogue and visually observed attachment; metadata anchor /sources/0","catalogueUrl":"https://dost.hochiminhcity.gov.vn/thong-bao/tuyen-chon-to-chuc-ca-nhan-thuc-hien-nhiem-vu-khoa-hoc-va-cong-nghe-thuc-hien-nam-2026-thong-bao-so-5208tb-skhcn-ngay-0362026/","catalogueDate":"2026-06-03","documentNumber":null,"rawSha256":null,"signatureCryptographicallyVerified":false,"documentDate":null,"catalogueDocumentNumber":"5208/TB-SKHCN"},
        {"publisher":"Sở Khoa học và Công nghệ Thành phố Hồ Chí Minh","url":"https://dost.hochiminhcity.gov.vn/documents/2616/TB_Tuy%E1%BB%83n_ch%E1%BB%8Dn_l%E1%BA%A7n_2.signed.signed.pdf","publicationDate":null,"role":"PLANNING_AND_SELECTION_NOTICE_NOT_AWARD_OR_RESULT","locator":"Official catalogue and visually observed attachment; metadata anchor /sources/1","catalogueUrl":"https://dost.hochiminhcity.gov.vn/thong-bao/thong-bao-so-10261tb-skhcn-ngay-1892026-cu-so-khcn-tuyen-chon-to-chuc-ca-nhan-thuc-hien-nhiem-vu-khoa-hoc-va-cong-nghe-lan-2/","catalogueDate":"2026-09-18","documentNumber":null,"rawSha256":null,"signatureCryptographicallyVerified":false,"documentDate":null,"catalogueDocumentNumber":"10261/TB-SKHCN"}
      ],
      "geography": {"level":"province_level_municipality_research_proposal","country":"VN","provinceCode":"79","localityCode":null,"directoryVersion":null,"allocatedLocalityCode":null,"provinceLabel":"Thành phố Hồ Chí Minh"},
      "measureContext": {"periodContext":"2026 research selection notices","referenceInstant":null,"measureScope":"Planning/selection lead metadata only; no observation or research result","unitScope":null,"quality":"PLANNING_METADATA_ONLY_HOLD","review":"Notice date/body-year ambiguity and outcome unverified; no award, contractor, completed research, forecast, actual employment or polling."},
      "selectedReferenceCount": 0,
      "selectedReferenceIds": [],
      "metadataPointerRules": [],
      "excludedFromSelection": ["/planningLeads","/statusEvidence","/employmentObservations","/forecastValues","/derivedValues","/approvedRecords"],
      "nonSelectionAnchors": [],
      "noValuesCopied": true,
      "canResolveFactValues": false,
      "displayApproved": false,
      "redistributionApproved": false,
      "ingestionApproved": false,
      "activationApproved": false
    },
    {
      "sourceId": "quang-ngai-son-ha",
      "immutableEvidence": {"identityKind":"PINNED_EXTERNAL_EVIDENCE_NOT_RAW_PUBLICATION","evidenceId":"quang-ngai-son-ha-20270102","upstreamRecordId":"son-ha-21292-reported-employed-labour-broad-2026","schemaField":"schema","schemaIdentifier":"atlas.official-published-locality-labour-stock-context.v1","stateField":"state","state":"SOURCE_ONLY_HOLD_NOT_OBSERVATION","sha256":"7D39CF2C018130AE8E2B48F6DBF94E3212F55DFF15E78864271C7B2EDAAF7621"},
      "disposition": "REFERENCE_ONLY_HOLD",
      "candidateClass": "HOLD",
      "priorSourceRightsStatus": "HOLD_CITED_FACT_REVIEW_PENDING",
      "actualRightsDecision": "HOLD_UNREVIEWED",
      "actualOpenLicenceId": null,
      "actualOpenLicenceUrl": null,
      "publisherDatasetId": null,
      "termsStatus": "SOURCE_COPYRIGHT_NOTICE_OBSERVED_NOT_OPEN_LICENCE",
      "sourceAcquisitionClass": "OFFICIAL_PUBLIC_SOURCE_OBSERVED_NOT_DATABASE_SUPPLIED",
      "publicationAnchors": [
        {"publisher":"UBND xã Sơn Hạ","url":"https://sha.quangngai.gov.vn/upload/2007040/20260625/BC%20KT-XH%206%20thang%20dau%20nam%202026%20%28chinh%20sua%29.pdf","publicationDate":null,"role":"PRIMARY_REPORTED_CONTEXT","locator":"PDF page 12 section 2.1; body number/date blank","catalogueUrl":"https://sha.quangngai.gov.vn/van-ban/vv-tinh-hinh-thuc-hien-nhiem-vu-phat-trien-kinh-te-xa-hoi-quoc-phong-an-ninh-6-thang-dau-nam-nhung-nhiem-vu-chu-yeu-6-th2.html","catalogueDate":"2026-06-24","documentNumber":null,"rawSha256":null,"signatureCryptographicallyVerified":false,"documentDate":null,"catalogueDocumentNumber":"285/BC-UBND"},
        {"publisher":"UBND xã Sơn Hạ","url":"https://sha.quangngai.gov.vn/upload/2007040/20261026/BC%20KTXH%20NAM%202026.pdf","publicationDate":null,"role":"REPEATED_CITATION_NOT_SECOND_OBSERVATION","locator":"PDF page 14 section 2.1; body number/date blank","catalogueUrl":"https://sha.quangngai.gov.vn/van-ban/v-v-tinh-hinh-uoc-thuc-hien-phat-trien-kinh-te-xa-hoi-quoc-phong-an-ninh-nam-2026-nhiem-vu-va-giai-phap-nam-2027.html","catalogueDate":"2026-10-23","documentNumber":null,"rawSha256":null,"signatureCryptographicallyVerified":false,"documentDate":null,"catalogueDocumentNumber":"522/BC-UBND"}
      ],
      "geography": {"level":"commune","country":"VN","provinceCode":"51","localityCode":"21292","directoryVersion":"19/2025/QĐ-TTg","directoryAnchor":"https://datafiles.chinhphu.vn/cpp/files/vbpq/2025/7/19ttg.signed.pdf#page=89","directoryPdfPages":[89],"allocatedLocalityCode":null,"provinceLabel":"Quảng Ngãi","localityLabel":"Xã Sơn Hạ"},
      "measureContext": {"periodContext":"2026 H1 and annual report context repeated","referenceInstant":null,"measureScope":"One reported broad workers context repeated in two local reports","unitScope":"persons; source-reported percentages of reported employed total","quality":"REPORTED_CONTEXT_REFERENCE_INSTANT_UNKNOWN","review":"No separate observation from repeated citation, no formal census/LFS, unknown forestry classification and exact scope/age/method."},
      "selectedReferenceCount": 5,
      "selectedReferenceIds": [
        "quang-ngai-son-ha#/singleContext/facts/0/value",
        "quang-ngai-son-ha#/singleContext/facts/1/value",
        "quang-ngai-son-ha#/singleContext/facts/2/value",
        "quang-ngai-son-ha#/singleContext/facts/3/value",
        "quang-ngai-son-ha#/singleContext/facts/4/value"
      ],
      "metadataPointerRules": ["/singleContext/{measure,scope,reportStatus,referenceInstant,ageScope,sectorDefinitionEdition,forestryClassification}","/singleContext/facts/{row}/{id,sourceLabel,sourceDefinition,kind,unit,denominatorFactId}"],
      "excludedFromSelection": ["/singleContext/repeatedCorroboration","/quarantine"],
      "nonSelectionAnchors": [],
      "noValuesCopied": true,
      "canResolveFactValues": false,
      "displayApproved": false,
      "redistributionApproved": false,
      "ingestionApproved": false,
      "activationApproved": false
    },
    {
      "sourceId": "an-giang-thoai-son-increment",
      "immutableEvidence": {"identityKind":"PINNED_EXTERNAL_EVIDENCE_NOT_RAW_PUBLICATION","evidenceId":"an-giang-thoai-son-increment-20270102","upstreamRecordId":null,"schemaField":"schema","schemaIdentifier":"atlas.locality-sector-stock-increment.v1","stateField":"state","state":"SOURCE_ONLY_HOLD_NOT_OBSERVATIONS","sha256":"387DCD7520BFE9CFC1D3F8BE0A6E771E0156298A70BB2F06706244B16B8DEABF"},
      "disposition": "REFERENCE_ONLY_HOLD",
      "candidateClass": "HOLD",
      "priorSourceRightsStatus": "HOLD",
      "actualRightsDecision": "HOLD_UNREVIEWED",
      "actualOpenLicenceId": null,
      "actualOpenLicenceUrl": null,
      "publisherDatasetId": null,
      "termsStatus": "NO_EXPLICIT_OPEN_DATA_LICENCE_VERIFIED",
      "sourceAcquisitionClass": "OFFICIAL_PUBLIC_SOURCE_OBSERVED_NOT_DATABASE_SUPPLIED",
      "publicationAnchors": [
        {"publisher":"UBND xã Thoại Sơn","url":"https://thoaison.angiang.gov.vn/tom-tat-phuong-thoai-son","publicationDate":null,"role":"PUBLIC_ADMINISTRATIVE_PROPOSAL_REPORTED_2025_NOT_ENACTMENT","locator":"Section 11.4.2; prior total/nonag corroborated at section 2.11.5(c)","catalogueUrl":null,"catalogueDate":null,"documentNumber":null,"rawSha256":null,"signatureCryptographicallyVerified":false,"documentDate":null,"catalogueDocumentNumber":null}
      ],
      "geography": {"level":"commune","country":"VN","provinceCode":"91","localityCode":"30682","directoryVersion":"19/2025/QĐ-TTg","directoryAnchor":"https://datafiles.chinhphu.vn/cpp/files/vbpq/2025/7/19ttg.signed.pdf#page=134","directoryPdfPages":[134],"allocatedLocalityCode":null,"provinceLabel":"An Giang","localityLabel":"Xã Thoại Sơn"},
      "measureContext": {"periodContext":"2025 reference year; undated public administrative proposal summary","referenceInstant":null,"measureScope":"Only three new broad sector counts and corresponding reported shares; prior total/nonag anchors not duplicated","unitScope":"persons; percent of reported employed","quality":"REPORTED_PROPOSAL_CONTEXT_NOT_ENACTED_WARD_OR_FINAL_CENSUS","review":"No population denominator transfer, legal retype, recoding, VSIC, LFS or independent worksite/residence assertion."},
      "selectedReferenceCount": 6,
      "selectedReferenceIds": [
        "an-giang-thoai-son-increment#/newFacts/0/value",
        "an-giang-thoai-son-increment#/newFacts/1/value",
        "an-giang-thoai-son-increment#/newFacts/2/value",
        "an-giang-thoai-son-increment#/newFacts/3/value",
        "an-giang-thoai-son-increment#/newFacts/4/value",
        "an-giang-thoai-son-increment#/newFacts/5/value"
      ],
      "metadataPointerRules": ["/newFacts/{row}/{id,sourceLabel,kind,unit,denominatorPointer,sourceDecimalPrecision}","/metric/{referenceYear,referenceInstant,kind,method,residenceVsWorkplace,classificationEdition}"],
      "excludedFromSelection": ["/priorContextReferences","/verification"],
      "nonSelectionAnchors": [{"kind":"REPEATED_PRIOR_REPORTED_TOTAL_NONAG_CONTEXT_NOT_NEW_REFERENCE","priorEvidenceSha256":"22EDCCB1127C839A375AE2ED103C08EBC0226EB138142793F86131EF4E85A794","priorSourceUrl":"https://tanhiep.angiang.gov.vn/tom-tat-de-an-thanh-lap-cac-phuong-thuoc-tinh-an-giang","priorPointers":["/rows/10/4","/rows/10/5","/rows/10/6"],"newSelectionAllowed":false}],
      "noValuesCopied": true,
      "canResolveFactValues": false,
      "displayApproved": false,
      "redistributionApproved": false,
      "ingestionApproved": false,
      "activationApproved": false
    },
    {
      "sourceId": "ha-tinh-nghi-xuan",
      "immutableEvidence": {"identityKind":"PINNED_EXTERNAL_EVIDENCE_NOT_RAW_PUBLICATION","evidenceId":"ha-tinh-nghi-xuan-20270102","upstreamRecordId":null,"schemaField":"schema","schemaIdentifier":"atlas.locality-labour-reported-context.v1","stateField":"state","state":"SOURCE_ONLY_HOLD_NOT_OBSERVATIONS","sha256":"C6AB14128AC658412980FF4F33FFA4B576BCDA20215DECF4AC2838D4DED07276"},
      "disposition": "REFERENCE_ONLY_HOLD",
      "candidateClass": "HOLD",
      "priorSourceRightsStatus": "HOLD",
      "actualRightsDecision": "HOLD_UNREVIEWED",
      "actualOpenLicenceId": null,
      "actualOpenLicenceUrl": null,
      "publisherDatasetId": null,
      "termsStatus": "ATTRIBUTION_REQUIRED_NOT_OPEN_LICENCE",
      "sourceAcquisitionClass": "OFFICIAL_PUBLIC_SOURCE_OBSERVED_NOT_DATABASE_SUPPLIED",
      "publicationAnchors": [
        {"publisher":"UBND xã Nghi Xuân","url":"https://nghixuan.hatinh.gov.vn/vi/bai-viet/tinh-hinh-lao-dong-viec-lam-va-cac-hoat-dong-ket-noi-cung---cau-lao-dong-xa-nghi-xuan-trong-6-thang-dau-nam-2026-","publicationDate":"2026-07-13","role":"LOCAL_AUTHORITY_H1_REPORTED_EMPLOYMENT_CONTEXT","locator":"HTML lines 5–11, 18, 20; underlying survey updates incomplete","catalogueUrl":null,"catalogueDate":null,"documentNumber":null,"rawSha256":null,"signatureCryptographicallyVerified":false,"documentDate":null,"catalogueDocumentNumber":null}
      ],
      "geography": {"level":"commune","country":"VN","provinceCode":"42","localityCode":"18352","directoryVersion":"19/2025/QĐ-TTg","directoryAnchor":"https://datafiles.chinhphu.vn/cpp/files/vbpq/2025/7/19ttg.signed.pdf#page=77","directoryPdfPages":[77],"allocatedLocalityCode":null,"provinceLabel":"Hà Tĩnh","localityLabel":"Xã Nghi Xuân"},
      "measureContext": {"periodContext":"2026 H1; combined external-working stock approximate survey month June","referenceInstant":null,"measureScope":"Reported force and employment plus separate enterprise context, combined external-working stock","unitScope":"persons, enterprises; preserve source approximations","quality":"LOCAL_REPORTED_STOCK_WITH_INCOMPLETE_METHOD_AND_UPDATES","review":"No outside-province versus foreign split, destination, migration, hires, unemployment from differing scopes, derived rates, sector assignment, or enterprise active-status inference."},
      "selectedReferenceCount": 6,
      "selectedReferenceIds": [
        "ha-tinh-nghi-xuan#/facts/0/value",
        "ha-tinh-nghi-xuan#/facts/1/value",
        "ha-tinh-nghi-xuan#/facts/2/value",
        "ha-tinh-nghi-xuan#/facts/3/value",
        "ha-tinh-nghi-xuan#/facts/4/value",
        "ha-tinh-nghi-xuan#/facts/5/value"
      ],
      "metadataPointerRules": ["/facts/{row}/{id,label,measure,unit,precision,scope,referenceMonth,referenceInstant,measurementMethod,ageScope}"],
      "excludedFromSelection": ["/quarantine"],
      "nonSelectionAnchors": [],
      "noValuesCopied": true,
      "canResolveFactValues": false,
      "displayApproved": false,
      "redistributionApproved": false,
      "ingestionApproved": false,
      "activationApproved": false
    },
    {
      "sourceId": "vn-lfs-q3-2026",
      "immutableEvidence": {"identityKind":"PINNED_EXTERNAL_EVIDENCE_NOT_RAW_PUBLICATION","evidenceId":"vn-lfs-q3-2026-20270102","upstreamRecordId":null,"schemaField":"schema","schemaIdentifier":"atlas.national-reported-labour-sector-context.v1","stateField":"state","state":"SOURCE_ONLY_HOLD_NOT_OBSERVATIONS","sha256":"F84B0F293D7100ED538B36E5A41E96A2288EE56CC791DAAD56497C65974647C6"},
      "disposition": "REFERENCE_ONLY_HOLD",
      "candidateClass": "CITED_PUBLISHED_FACT_CANDIDATE",
      "priorSourceRightsStatus": "HOLD_CITED_FACT_REVIEW_PENDING",
      "actualRightsDecision": "HOLD_UNREVIEWED",
      "actualOpenLicenceId": null,
      "actualOpenLicenceUrl": null,
      "publisherDatasetId": null,
      "termsStatus": "ATTRIBUTION_REQUIRED_NOT_OPEN_LICENCE",
      "sourceAcquisitionClass": "OFFICIAL_PUBLIC_SOURCE_OBSERVED_NOT_DATABASE_SUPPLIED",
      "publicationAnchors": [
        {"publisher":"Cục Thống kê, Bộ Tài chính","url":"https://www.nso.gov.vn/tin-tuc-thong-ke/2026/10/thong-cao-bao-chi-ve-tinh-hinh-lao-dong-viec-lam-quy-iii-va-9-thang-nam-2026/","publicationDate":"2026-10-03","role":"NATIONAL_OFFICIAL_STATISTICAL_RELEASE","locator":"Sections a, b; HTML lines 63–76, 143–145","catalogueUrl":null,"catalogueDate":null,"documentNumber":null,"rawSha256":null,"signatureCryptographicallyVerified":false,"documentDate":null,"catalogueDocumentNumber":null}
      ],
      "geography": {"level":"national","country":"VN","provinceCode":null,"localityCode":null,"directoryVersion":null,"allocatedLocalityCode":null},
      "measureContext": {"periodContext":"2026 Q3 and Jan–Sep national period","referenceInstant":null,"measureScope":"Source-reported national force/employment, three broad sectors, sector shares and distinct informal rates","unitScope":"source-rounded million_persons; percent with original distinct denominators","quality":"NATIONAL_STATISTICAL_RELEASE_ROUNDED_COUNTS_AND_RATES_AS_PUBLISHED","review":"No source recomputation, temporal subtraction, rates or shares rederived, person transitions, provincial/commune allocation or VSIC/occupation recoding."},
      "selectedReferenceCount": 17,
      "selectedReferenceIds": [
        "vn-lfs-q3-2026#/facts/0/value",
        "vn-lfs-q3-2026#/facts/1/value",
        "vn-lfs-q3-2026#/facts/2/value",
        "vn-lfs-q3-2026#/facts/3/value",
        "vn-lfs-q3-2026#/facts/4/value",
        "vn-lfs-q3-2026#/facts/5/value",
        "vn-lfs-q3-2026#/facts/6/value",
        "vn-lfs-q3-2026#/facts/7/value",
        "vn-lfs-q3-2026#/facts/8/value",
        "vn-lfs-q3-2026#/facts/9/value",
        "vn-lfs-q3-2026#/facts/10/value",
        "vn-lfs-q3-2026#/facts/11/value",
        "vn-lfs-q3-2026#/facts/12/value",
        "vn-lfs-q3-2026#/facts/13/value",
        "vn-lfs-q3-2026#/facts/14/value",
        "vn-lfs-q3-2026#/facts/15/value",
        "vn-lfs-q3-2026#/facts/16/value"
      ],
      "metadataPointerRules": ["/facts/{row}/{id,period,measure,sector,unit,sourcePrecision,sourceQualifier,line,denominator}","/periods","/denominators"],
      "excludedFromSelection": ["/review","/denominators","/scope"],
      "nonSelectionAnchors": [{"kind":"EXISTING_CANONICAL_CATALOGUE_URL_ONLY_NO_FACTS","catalogueMetadataSha256":"87C732D3904CFFF172D6FC81F3831EA6D8FA39EA80D6534296E661CDFFAECAAD","catalogueRowPointer":"/rows/0","priorFactReferenceCount":0}],
      "noValuesCopied": true,
      "canResolveFactValues": false,
      "displayApproved": false,
      "redistributionApproved": false,
      "ingestionApproved": false,
      "activationApproved": false
    },
    {
      "sourceId": "quang-ngai-son-tay-thuong",
      "immutableEvidence": {"identityKind":"PINNED_EXTERNAL_EVIDENCE_NOT_RAW_PUBLICATION","evidenceId":"quang-ngai-son-tay-thuong-20270102","upstreamRecordId":"VN-51-21334-Q4-2025-BC124-HOLD","schemaField":"schemaVersion","schemaIdentifier":"atlas.source-only-locality-estimate-context.v1","stateField":"recordState","state":"SOURCE_EVIDENCE_ONLY_HOLD_NOT_INGESTED","sha256":"91D2D3A6C663D52352C23FEC2E691699E8241C191CE179BA90FDA722340FE42C"},
      "disposition": "REFERENCE_ONLY_HOLD",
      "candidateClass": "HOLD",
      "priorSourceRightsStatus": "SOURCE_RIGHTS_UNVERIFIED_HOLD",
      "actualRightsDecision": "HOLD_UNREVIEWED",
      "actualOpenLicenceId": null,
      "actualOpenLicenceUrl": null,
      "publisherDatasetId": null,
      "termsStatus": "NO_EXPLICIT_OPEN_DATA_LICENCE_VERIFIED",
      "sourceAcquisitionClass": "OFFICIAL_PUBLIC_SOURCE_OBSERVED_NOT_DATABASE_SUPPLIED",
      "publicationAnchors": [
        {"publisher":"Thống kê cơ sở Sơn Hà, Thống kê tỉnh Quảng Ngãi","url":"https://sontaythuong.quangngai.gov.vn/upload/2007044/20260415/5.%20BC%20124%20Thong%20ke%20Son%20Ha%20%28Bieu%203c%29.pdf","publicationDate":null,"role":"PRIMARY_STATISTICAL_ESTIMATE","locator":"Visually observed signed report dated 2025-12-18, PDF page 1 sections 5–6; visible stamp but cryptographic verification remains HOLD","catalogueUrl":"https://sontaythuong.quangngai.gov.vn/van-ban/ve-viec-cho-y-kien-hoan-thien-ho-so-phan-loai-don-vi-hanh-chinh-xa-son-tay-thuong-tinh-quang-ngai-trinh-thuong-truc-btv-.html","catalogueDate":"2026-04-14","documentNumber":"124/BC-TKCS","rawSha256":null,"signatureCryptographicallyVerified":false,"documentDate":"2025-12-18","catalogueDocumentNumber":"63/TTr-UBND"}
      ],
      "geography": {"level":"commune","country":"VN","provinceCode":"51","localityCode":"21334","directoryVersion":"19/2025/QĐ-TTg","directoryAnchor":"https://datafiles.chinhphu.vn/cpp/files/vbpq/2025/7/19ttg.signed.pdf","directoryPdfPages":[89],"allocatedLocalityCode":null,"provinceLabel":"Quảng Ngãi","localityLabel":"Xã Sơn Tây Thượng"},
      "measureContext": {"periodContext":"Q4 2025 estimate, source signed 2025-12-18","referenceInstant":null,"measureScope":"Workforce total with sex margins; separate source-labelled sector margins, not joined","unitScope":"person (estimated, or reported within estimate)","quality":"ESTIMATED_PRIMARY_COUNTS_ONLY_HELD_SHARE_DENOMINATORS","review":"No LFS age/weights inference; exclude published shares and secondary administrative mismatch; no sex×sector, rate repair or reference date inherited from admin context."},
      "selectedReferenceCount": 5,
      "selectedReferenceIds": [
        "quang-ngai-son-tay-thuong#/facts/0/value",
        "quang-ngai-son-tay-thuong#/facts/1/value",
        "quang-ngai-son-tay-thuong#/facts/2/value",
        "quang-ngai-son-tay-thuong#/facts/3/value",
        "quang-ngai-son-tay-thuong#/facts/4/value"
      ],
      "metadataPointerRules": ["/facts/{row}/{id,section,group,dimension,unit,reportedQualifier,scope,denominator}","/source/{period,isEstimated,instantReferenceDate,method}"],
      "excludedFromSelection": ["/reportedSharesHeld","/quarantinedSecondaryContext"],
      "nonSelectionAnchors": [],
      "noValuesCopied": true,
      "canResolveFactValues": false,
      "displayApproved": false,
      "redistributionApproved": false,
      "ingestionApproved": false,
      "activationApproved": false
    },
    {
      "sourceId": "quang-ngai-son-mai",
      "immutableEvidence": {"identityKind":"PINNED_EXTERNAL_EVIDENCE_NOT_RAW_PUBLICATION","evidenceId":"quang-ngai-son-mai-20270102","upstreamRecordId":"VN-51-21349-2025-PRELIM-LABOUR-HOLD","schemaField":"schemaVersion","schemaIdentifier":"atlas.source-only-locality-stock-context.v1","stateField":"recordState","state":"SOURCE_EVIDENCE_ONLY_HOLD_NOT_INGESTED","sha256":"F2A9DB4F168CB8881E41506FABEF68EAC523C1E2694E04271DA75FFF40419929"},
      "disposition": "REFERENCE_ONLY_HOLD",
      "candidateClass": "HOLD",
      "priorSourceRightsStatus": "SOURCE_RIGHTS_UNVERIFIED_HOLD",
      "actualRightsDecision": "HOLD_UNREVIEWED",
      "actualOpenLicenceId": null,
      "actualOpenLicenceUrl": null,
      "publisherDatasetId": null,
      "termsStatus": "NO_EXPLICIT_OPEN_DATA_LICENCE_VERIFIED",
      "sourceAcquisitionClass": "OFFICIAL_PUBLIC_SOURCE_OBSERVED_NOT_DATABASE_SUPPLIED",
      "publicationAnchors": [
        {"publisher":"UBND xã Sơn Mai","url":"https://sonmai.quangngai.gov.vn/upload/2007046/20260416/BIEU%20TONG%20HOP%20LAO%20DONG%20X%C3%83.pdf","publicationDate":null,"role":"PRELIMINARY_YEARBOOK_PREPARATION_TABLE","locator":"PDF page 1, row 1, provider Thống kê cơ sở Nghĩa Hành; administrative proposal corroboration is not a second observation","catalogueUrl":"https://sonmai.quangngai.gov.vn/van-ban/xa/de-an-phan-loai-don-vi-hanh-chinh-xa-son-mai.html","catalogueDate":"2026-04-16","documentNumber":null,"rawSha256":null,"signatureCryptographicallyVerified":false,"documentDate":null,"catalogueDocumentNumber":"01/UBND"}
      ],
      "geography": {"level":"commune","country":"VN","provinceCode":"51","localityCode":"21349","directoryVersion":"19/2025/QĐ-TTg","directoryAnchor":"https://datafiles.chinhphu.vn/cpp/files/vbpq/2025/7/19ttg.signed.pdf","directoryPdfPages":[89],"allocatedLocalityCode":null,"provinceLabel":"Quảng Ngãi","localityLabel":"Xã Sơn Mai"},
      "measureContext": {"periodContext":"Preliminary yearbook preparation 2025","referenceInstant":null,"measureScope":"Reported labour age 15+ and two source broad labour count/share margins; not LFS force/employed","unitScope":"person; percent of same source column total","quality":"PRELIMINARY_YEARBOOK_PREPARATION_DATA_NOT_FINAL","review":"No conflicting population join, derived rates, temporal change, source recoding or assumed exact reference instant."},
      "selectedReferenceCount": 5,
      "selectedReferenceIds": [
        "quang-ngai-son-mai#/facts/0/value",
        "quang-ngai-son-mai#/facts/1/value",
        "quang-ngai-son-mai#/facts/2/value",
        "quang-ngai-son-mai#/facts/3/value",
        "quang-ngai-son-mai#/facts/4/value"
      ],
      "metadataPointerRules": ["/facts/{row}/{id,column,sourceLabel,measure,unit,denominatorRef}","/source/{referenceYear,tableReferenceDate,sourceQuality,sourceDataProvider}"],
      "excludedFromSelection": ["/quarantinedPopulationContext","/corroboration"],
      "nonSelectionAnchors": [],
      "noValuesCopied": true,
      "canResolveFactValues": false,
      "displayApproved": false,
      "redistributionApproved": false,
      "ingestionApproved": false,
      "activationApproved": false
    },
    {
      "sourceId": "quang-ngai-phuoc-giang-disclosure-hold",
      "immutableEvidence": {"identityKind":"PINNED_EXTERNAL_EVIDENCE_NOT_RAW_PUBLICATION","evidenceId":"quang-ngai-phuoc-giang-disclosure-hold-20270102","upstreamRecordId":"VN-51-21370-2025-RURAL-BUSINESS-BC384-HOLD","schemaField":"schemaVersion","schemaIdentifier":"atlas.source-only-locality-occupational-subset-v1","stateField":"recordState","state":"SOURCE_EVIDENCE_ONLY_HOLD_NOT_INGESTED","sha256":"F919B7473DE70BAB16902768A02D287C76311663BB8000A1B80F08326FBC9A96"},
      "disposition": "METADATA_ONLY_HOLD",
      "candidateClass": "HOLD",
      "priorSourceRightsStatus": "SOURCE_RIGHTS_UNVERIFIED_AND_DISCLOSURE_REVIEW_HOLD",
      "actualRightsDecision": "HOLD_UNREVIEWED",
      "actualOpenLicenceId": null,
      "actualOpenLicenceUrl": null,
      "publisherDatasetId": null,
      "termsStatus": "NO_EXPLICIT_OPEN_DATA_LICENCE_VERIFIED_AND_DISCLOSURE_HOLD",
      "sourceAcquisitionClass": "OFFICIAL_PUBLIC_SOURCE_OBSERVED_NOT_DATABASE_SUPPLIED",
      "publicationAnchors": [
        {"publisher":"UBND xã Phước Giang","url":"https://phuocgiang.quangngai.gov.vn/upload/2007032/20251205/Ph%E1%BB%A5%20bieu%20kem%20b%C3%A1o%20c%C3%A1o%20ng%C3%A0nh%20ngh%E1%BB%81.pdf","publicationDate":null,"role":"WHOLE_RECORD_DISCLOSURE_HOLD","locator":"Appendix 1, PDF page 1; no fact pointers permitted pending disclosure/complement review","catalogueUrl":"https://phuocgiang.quangngai.gov.vn/van-ban/ubnd-xa/bao-cao-ket-qua-thuc-hien-nhiem-vu-trong-linh-vuc-phat-trien-lang-nghe-nganh-nghe-nong-thon..html","catalogueDate":"2025-12-03","documentNumber":"384/BC-UBND","rawSha256":null,"signatureCryptographicallyVerified":false,"documentDate":"2025-12-02","catalogueDocumentNumber":null},
        {"publisher":"UBND xã Phước Giang","url":"https://phuocgiang.quangngai.gov.vn/upload/2007032/20251205/2.%20B%C3%81O%20NG%C3%80NH%20NGH%E1%BB%80%20KINH%20DOANH%20THEO%20CV%20S%C3%94%206441.pdf","publicationDate":null,"role":"DISCLOSURE_HOLD_CORROBORATING_CONTEXT","locator":"Main report dated 2025-12-02, PDF page 2 section II.1; no joint or separate release","catalogueUrl":"https://phuocgiang.quangngai.gov.vn/van-ban/ubnd-xa/bao-cao-ket-qua-thuc-hien-nhiem-vu-trong-linh-vuc-phat-trien-lang-nghe-nganh-nghe-nong-thon..html","catalogueDate":"2025-12-03","documentNumber":"384/BC-UBND","rawSha256":null,"signatureCryptographicallyVerified":false,"documentDate":"2025-12-02","catalogueDocumentNumber":null}
      ],
      "geography": {"level":"commune","country":"VN","provinceCode":"51","localityCode":"21370","directoryVersion":"19/2025/QĐ-TTg","directoryAnchor":"https://datafiles.chinhphu.vn/cpp/files/vbpq/2025/7/19ttg.signed.pdf","directoryPdfPages":[89],"allocatedLocalityCode":null,"provinceLabel":"Quảng Ngãi","localityLabel":"Xã Phước Giang"},
      "measureContext": {"periodContext":"2025 rural business activity review under 52/2018/NĐ-CP context","referenceInstant":null,"measureScope":"Entire rural business/craft subset and whole-commune context withheld from reference selection","unitScope":null,"quality":"SMALL_CELL_AND_COMPLEMENT_DISCLOSURE_HOLD","review":"No row-set, total, small cell, whole-context pointer or complement reconstruction; no unique-person inference, entity/VSIC/revenue or denominator/rate; entire record reference HOLD."},
      "selectedReferenceCount": 0,
      "selectedReferenceIds": [],
      "metadataPointerRules": [],
      "excludedFromSelection": ["/sourceGroupRows","/reportedSubsetTotal","/quarantinedSmallCell","/wholeCommuneContext","/excludedDataAndCaveats"],
      "nonSelectionAnchors": [],
      "noValuesCopied": true,
      "canResolveFactValues": false,
      "displayApproved": false,
      "redistributionApproved": false,
      "ingestionApproved": false,
      "activationApproved": false
    }
  ],
  "manualReview": {"status":"REQUIRED_NOT_RECEIVED","receiptId":null,"reviewDecision":null,"reviewedAt":null,"reviewerRole":null,"licenceProof":null,"sourceImmutableRawBytesProof":null,"approvedAudience":null,"approvedReferenceIds":[],"currentLawAndTermsRecheckRequired":true,"priorLegalReferencesAreNotRightsGrants":true,"requiredEvidence":["Exact independent primary source retrieval and immutable source-byte fingerprint separate from evidence metadata SHA","Verifiable publication date/version, source locator, definition, units, comparison basis, quality and denominators","Geographic vintage and scope, no source category recoding or unauthorized joins","Confirm repeated citations and earlier metadata-only pointers are not new independent observations","Privacy and combination-risk review; Phước Giang whole-record and complement disclosure HOLD","Source-specific legal/terms/attribution and actual authorized reuse disposition, not implied by public access or prior pilot","Independent receipt for exact reviewed reference IDs, purpose and audience; separate approval for any display, bulk distribution or integration","Fail closed on missing, changed, ambiguous, conflicting or unauthorized provenance, rights, scope, disclosure risk or reviewer receipt"]},
  "gates": {"enabled":false,"rightsApproved":false,"displayApproved":false,"redistributionApproved":false,"sourceContact":false,"network":false,"write":false,"database":false,"job":false,"timer":false,"polling":false,"ingestion":false,"activation":false,"publicRelease":false,"modelTraining":false,"rawDataCopied":false,"personalDataStored":false,"forecast":false,"flowInference":false,"geographicAllocation":false},
  "negativeCases": ["Do not promote official HTML authority reports or administrative drafts to formal survey/census stock","Do not treat park workforce or project context as an allocated commune count","Do not convert bound to exact count or reconstruct held occupancy denominator","Do not convert planning notice into award, contractor, research result or forecast","Do not count repeated local citations as temporal changes or second observation","Do not duplicate earlier total/nonag pointers or infer ratios from conflicting population","Do not split combined external-working stock into destinations, movement or hires","Do not transfer Q1 figures, infer period subtraction or round source rates into exact people","Do not repair held estimate shares or cross-join sex and sector margins","Do not expose any Phước Giang numeric pointer, totals or complements","No rights, display, resolver, ingestion, app data, automatic collection, jobs, timers or model training"]
});

// Like the earlier pilot, this accepts already-parsed metadata only. Even an exact
// identity remains HOLD; there is intentionally no receipt application or resolver.
function sameJson(actual, expected) {
  if (Object.is(actual, expected)) return true;
  if (!actual || !expected || typeof actual !== 'object' || typeof expected !== 'object' ||
      Object.getPrototypeOf(actual) !== Object.getPrototypeOf(expected)) return false;
  const keys = Reflect.ownKeys(expected);
  if (Reflect.ownKeys(actual).length !== keys.length) return false;
  return keys.every(key => {
    const got = Object.getOwnPropertyDescriptor(actual, key);
    const want = Object.getOwnPropertyDescriptor(expected, key);
    return got && Object.hasOwn(got, 'value') && got.enumerable === want.enumerable &&
      sameJson(got.value, want.value);
  });
}

export function reviewPublishedSourceReferenceIncrement(candidate) {
  let exact = false;
  try { exact = sameJson(candidate, PUBLISHED_SOURCE_REFERENCE_INCREMENT); } catch { /* fail closed */ }
  return freeze({
    status: 'HOLD_METADATA_ONLY',
    reason: exact ? 'EXACT_PINNED_REFERENCES_MANUAL_RECEIPT_REQUIRED' : 'REGISTRY_IDENTITY_OR_SHAPE_MISMATCH',
    exactPinnedMetadata: exact,
    newEvidenceRecordCount: exact ? PUBLISHED_SOURCE_REFERENCE_INCREMENT.newEvidenceRecordCount : 0,
    selectedReferenceCount: exact ? PUBLISHED_SOURCE_REFERENCE_INCREMENT.selectedReferenceCount : 0,
    actualVerifiedRows: 0,
    rightsClearedFacts: 0,
    approvedReferences: 0,
    canResolveFactValues: false,
    displayApproved: false,
    manualReceiptRequired: true,
    gates: { ...PUBLISHED_SOURCE_REFERENCE_INCREMENT.gates }
  });
}
