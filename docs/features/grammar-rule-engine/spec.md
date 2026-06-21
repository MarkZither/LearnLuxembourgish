# Feature Specification: Luxembourgish Grammar Rule Engine

**Created on**: 2026-06-21  
**Status**: Draft

## Executive Summary

- **Objective**: Add a three-layer grammar rule engine that uses structured LLM annotations to deterministically validate Eifeler Regel and inversion rules, producing machine-readable per-finding results alongside the existing prose grammar explanation
- **Primary user**: Luxembourgish language learner submitting text for grammar feedback; developer extending the rule set
- **Value delivered**: Deterministic, explainable grammar corrections for rules with known logical structure (Eifeler Regel, V2 verb placement), removing reliance on LLM confidence for verifiable grammar facts and enabling testable, auditable feedback
- **Scope**: (1) Structured LLM pre-analysis call returning JSON with POS tags, lemmas, and rule-candidate positions; (2) deterministic C# rule engine consuming those annotations; (3) JSON schema contract that fine-tuning training data must conform to. Excludes modifications to `ExplainGrammarAsync` and its prose output.
- **Primary success criterion**: The Eifeler Regel rule correctly classifies 100% of deterministic candidate pairs in unit tests with no LLM dependency

## Non-Scope

- Modifications to the existing `ExplainGrammarAsync` method signature or its prose markdown output — the rule engine runs as an additive layer only
- UI changes — rule engine results are delivered via API; rendering is a separate concern
- Automatic fine-tuning data generation — the structured output schema is defined here; actual dataset population and training belong to the RunPod Fine-Tune feature
- Grammar rules beyond Eifeler Regel and inversion in the initial implementation — the engine is designed to be extensible but no additional rules are committed to in this spec
- Translation service integration — the rule engine validates Luxembourgish input text only, not DeepL output
- Per-user rule configuration, rule opt-out, or user-facing rule toggle
- Real-time streaming of rule engine results
- Subordinate clause analysis — verb-final order in subordinate clauses requires deeper syntactic parsing and is deferred

## Assumptions

- The structured analysis LLM call is a separate HTTP request from the prose explanation call; the two calls are independent and can fail independently
- The fine-tuned RunPod model (defined in the RunPod Fine-Tune feature) will eventually replace the general-purpose provider for structured analysis calls, but the schema contract defined here is model-agnostic
- Character-level offsets are sufficient for identifying token positions in the source text; no third-party parser or tokeniser library is required
- The UNITED ZOHA rule is fully deterministic given the first letter of the word following the candidate: **U, N, I, T, E, D, Z, O, H, A → keep -n; all other initial letters → drop -n**. Applying the rule is deterministic; however, **detecting** whether -n was incorrectly dropped requires knowing the canonical (lemma) form — particularly for double-n verbs such as `hunn`, `sinn`, `ginn`, which drop **both** n's before a non-UNITED-ZOHA word (`hunn` → `hu`, `sinn` → `si`, `ginn` → `gi`). Forms such as `hun` or `sin` do not occur in standard Luxembourgish. When a learner writes `hu` before a UNITED-ZOHA-initial word (where `hunn` is required), the surface form does not end in -n and `GetEifelerRegelCandidates` cannot flag it
- "Inversion" means V2 order in main clauses only: when any non-subject element is fronted, the finite verb must occupy position 2 in the clause
- `GetEifelerRegelCandidates(text)` provides the initial candidate set from the written surface text (words ending in -n). For double-n verbs incorrectly written without any -n before a UNITED-ZOHA-initial word (e.g. `hu` where `hunn` is required, `si` where `sinn` is required) — the surface form no longer ends in -n so pre-computation cannot flag it. Detection in this case relies on the LLM annotation's `lemma` field. The two candidate sources are additive: pre-computation catches standard candidates; lemma-based detection catches the missed error cases.
- The structured analysis prompt is designed to work with current general-purpose providers (Groq, Mistral, Ollama) and will also work with the fine-tuned RunPod model once deployed

## User Scenarios & Tests

### User Story 1 — Eifeler Regel Errors Detected Deterministically (Priority: P1)

As a Luxembourgish learner, when I submit text containing an Eifeler Regel error — such as keeping -n before a consonant-initial word or dropping -n before a UNITED ZOHA word — the system identifies the exact word pair, reports the violation with the expected correct form, and does so without depending on LLM interpretation of the rule.

**Why this priority**: The Eifeler Regel is the most frequent verifiable rule in written Luxembourgish. Deterministic detection makes the correction authoritative rather than probabilistic, building learner trust.

**Independent Test**: Submit `"hien ginn gäre"`. The pre-computation finds `ginn` + `gäre` as a candidate. `g` is NOT in UNITED ZOHA → rule says DROP -n → written form `ginn` incorrectly kept the -n. Confirm the rule engine returns a finding with `status = incorrect` and expected form `gi gäre`.

**Note on double-n verbs**: For verbs like `hunn`, `sinn`, `ginn`, the Eifeler Regel drops **both** n's before a non-UNITED-ZOHA word (`hunn` → `hu`, `sinn` → `si`, `ginn` → `gi`). Forms such as `hun` or `sin` do not occur. If a learner writes `hu` before a UNITED-ZOHA-initial word (where `hunn` is required), the surface form no longer ends in -n and `GetEifelerRegelCandidates` will not flag it. Detection in this case relies on the LLM annotation providing the lemma (`hunn`) so the rule engine can identify the error. Scenario 6 below covers this case.

**Acceptance Scenarios**:

1. **Given** a sentence where a word ending in -n is followed by a word whose initial letter is not in UNITED ZOHA, **When** the rule engine processes the annotation, **Then** it returns a finding with `status = incorrect` and the expected form without -n
2. **Given** a sentence where a double-n verb (e.g. `hunn`, `sinn`) has been written without any -n before a UNITED-ZOHA-initial word (e.g. `hunn` written as `hu` before `eng`), **When** the rule engine processes the annotation using the LLM-provided lemma, **Then** it returns a finding with `status = incorrect` and the expected form with both n's restored (`hunn`)
3. **Given** a sentence where all Eifeler Regel candidates are correctly formed, **When** the rule engine processes the annotation, **Then** it returns findings with `status = correct` for each candidate pair and no `incorrect` findings
4. **Given** a word ending in -n appears at the end of a sentence with no following word, **When** the rule engine processes the annotation, **Then** that word is NOT flagged as an Eifeler Regel candidate
5. **Given** the structured analysis call fails or times out, **When** a grammar explanation is requested, **Then** `ExplainGrammarAsync` still returns a normal prose response; the rule engine returns an error status indicating analysis was unavailable
6. **Given** a double-n verb (e.g. `hunn`, `sinn`) written without any -n before a UNITED-ZOHA-initial word (e.g. `hu` before `eng`, where `hunn` is required), **When** the LLM annotation returns the correct lemma for that token, **Then** the rule engine uses the lemma to identify the error, emits a finding with `status = incorrect`, and states the correct surface form (`hunn` / `sinn` / `ginn`) as the expected form

---

### User Story 2 — V2 Inversion Violations Detected (Priority: P2)

As a Luxembourgish learner, when I write a main clause where the finite verb is not in position 2 (e.g., the subject is displaced to position 3 after a fronted adverb without inversion), the system flags the exact verb token and shows the expected position.

**Why this priority**: V2 word order is a defining feature of Luxembourgish main clauses and a common error for learners. It is structurally verifiable once POS and clause-type annotation are available.

**Independent Test**: Submit a main clause with a fronted temporal adverb and a subject directly after it (verb in position 3). Confirm the rule engine returns a finding for the finite verb with `status = incorrect` and a description of the expected V2 position.

**Acceptance Scenarios**:

1. **Given** a main clause where a non-subject element is fronted and the finite verb is in position 2, **When** the rule engine processes the annotation, **Then** the inversion finding is `status = correct`
2. **Given** a main clause where a non-subject element is fronted and the subject immediately follows (verb displaced to position 3 or later), **When** the rule engine processes the annotation, **Then** the rule engine returns `status = incorrect` for the inversion finding, identifying the finite verb token
3. **Given** a subordinate clause (verb-final order), **When** the rule engine processes the annotation, **Then** no inversion finding is emitted for that clause — subordinate clauses are excluded from the V2 rule
4. **Given** a main clause with canonical SVO order (subject in position 1, verb in position 2), **When** the rule engine processes the annotation, **Then** the inversion rule returns `status = correct`

---

### User Story 3 — Structured Annotation Available via Dedicated Method (Priority: P3)

As a developer building a client or integration test, I can request a full structured annotation for a Luxembourgish sentence — receiving a JSON document with token list, POS tags, lemmas, sentence type, and flagged rule-candidate positions — without triggering the prose grammar explanation.

**Why this priority**: Structured annotation is the foundation for future rule additions and for fine-tuning evaluation. Exposing it independently enables unit-testing and downstream integrations without the cost of the prose call.

**Independent Test**: Call the new service method directly with `"Hien geet heem"`. Confirm the response includes three annotated tokens (each with surface form, lemma, POS tag, and character offset), sentence type `main-clause`, and zero rule-candidate flags.

**Acceptance Scenarios**:

1. **Given** a valid Luxembourgish sentence, **When** the structured annotation method is called, **Then** the response includes a token array where every token has: `surface`, `lemma`, `pos`, `start` (character offset), `end` (character offset)
2. **Given** a sentence containing Eifeler Regel candidates, **When** the structured annotation method is called, **Then** each candidate pair is flagged with `ruleType = eifeler-regel`, the following word's initial letter, and the current -n status of the candidate word
3. **Given** a sentence classified as a main clause with a fronted element, **When** the structured annotation method is called, **Then** the sentence-level annotation includes `sentenceType = main-clause-fronted` and the index of the finite verb
4. **Given** the LLM returns structurally invalid JSON for the annotation, **When** the structured annotation method is called, **Then** it returns a typed error result; the method does NOT throw an unhandled exception and does NOT affect `ExplainGrammarAsync`

---

### User Story 4 — Rule Engine Testable Without LLM (Priority: P4)

As a developer adding a new grammar rule, I can construct a `SentenceAnnotation` object in test code, pass it directly to the rule engine, and assert on the `RuleEngineResult` — with no network calls, no LLM, and deterministic output.

**Why this priority**: Testability without LLM dependency is what makes the rule engine trustworthy and maintainable. It also enables CI-safe unit tests.

**Independent Test**: Write a unit test that builds a `SentenceAnnotation` with one Eifeler Regel candidate (surface `"hun"`, next-word initial `"d"`) and asserts the rule engine returns `status = incorrect`. The test must pass with the LLM provider removed from DI.

**Acceptance Scenarios**:

1. **Given** a hand-crafted `SentenceAnnotation` with a known Eifeler Regel violation, **When** the rule engine is invoked directly, **Then** it returns the expected `RuleFinding` without any LLM call
2. **Given** a hand-crafted `SentenceAnnotation` with a known inversion violation, **When** the rule engine is invoked directly, **Then** it returns the expected `RuleFinding` without any LLM call
3. **Given** a `SentenceAnnotation` with no rule violations, **When** the rule engine is invoked, **Then** all findings have `status = correct` and the overall result is `pass`

---

### Edge Cases

- What happens when a word ending in -n is followed by punctuation rather than a word? (The punctuation-adjacent token must not be treated as a candidate following-word.)
- What happens when the Eifeler Regel candidate word is a proper noun or loanword whose base form is ambiguous? (Finding should be emitted with `status = needs-review`, not `incorrect`.)
- What happens when the structured analysis returns more candidate positions than `GetEifelerRegelCandidates` pre-computed? (The pre-computation is authoritative; extra positions from the LLM must be reconciled, not silently used.)
- What happens when a sentence contains no finite verb? (No inversion finding is emitted; sentence type is classified as `fragment`.)
- What happens when the text contains multiple sentences? (Each sentence is annotated and rule-checked independently; findings are associated with their sentence index.)

### Failure Modes

- If the structured analysis LLM call returns HTTP 429 or exceeds the timeout, the rule engine returns a result with `analysisStatus = unavailable`; `ExplainGrammarAsync` is unaffected and continues normally
- If the structured analysis JSON is valid but missing required fields (e.g., no `tokens` array), the annotation is rejected with a typed parse-error result; no partial annotations are used by the rule engine
- If `GetEifelerRegelCandidates` and the LLM annotation disagree on candidate positions, the pre-computed candidates are used as the authoritative set and the discrepancy is logged

## Requirements

### Functional Requirements

- **FR-001**: The system MUST expose a new service method that accepts Luxembourgish text and returns a `RuleEngineResult` without modifying the existing `ExplainGrammarAsync` method signature or return value
- **FR-002**: The structured analysis call MUST return, for each token: its surface form, lemma, POS tag, character start offset, and character end offset in the source text
- **FR-003**: The structured analysis call MUST return a sentence-level classification (e.g., `main-clause`, `main-clause-fronted`, `subordinate-clause`, `fragment`) and the index of the finite verb within the token list
- **FR-004**: The Eifeler Regel rule MUST produce a deterministic `correct`, `incorrect`, or `needs-review` status for every candidate pair identified by the pre-computation, given the POS annotation
- **FR-005**: The inversion rule MUST detect whether the finite verb occupies position 2 in main clauses where a non-subject element is fronted, producing a `correct` or `incorrect` finding
- **FR-006**: The rule engine MUST accept a pre-built `SentenceAnnotation` as direct input, with no dependency on an LLM provider at invocation time
- **FR-007**: Every `RuleFinding` with `status = incorrect` MUST include the expected correct form of the affected token(s) and a human-readable explanation of the rule applied
- **FR-008**: When the structured analysis call fails or returns invalid JSON, the system MUST return a typed error result; `ExplainGrammarAsync` MUST NOT be affected
- **FR-009**: The system MUST define and publish a versioned JSON schema for `SentenceAnnotation` that fine-tuning training examples must conform to; the schema version MUST be included in every annotation response
- **FR-010**: The Eifeler Regel rule MUST flag candidates where -n appears before a punctuation token (not a word) as `needs-review`, not `incorrect`
- **FR-011**: The rule engine MUST support addition of new grammar rules without requiring changes to existing Eifeler Regel or inversion rule implementations

### Key Entities

- **`AnnotatedToken`**: A single token from the input text — carries surface form, lemma, POS tag (noun, verb, adverb, preposition, article, particle, etc.), character start/end offsets, and any rule-candidate flags attached by the analysis step
- **`SentenceAnnotation`**: The full structured output of the LLM pre-analysis call — contains the ordered token list, sentence type classification, finite verb index, Eifeler Regel candidate pairs, and inversion candidate markers; versioned by schema version field
- **`RuleFinding`**: One finding produced by the rule engine for a specific rule — carries rule name, token indices involved, status (`correct` / `incorrect` / `needs-review`), expected form (when `incorrect`), and a human-readable explanation
- **`RuleEngineResult`**: The aggregate output of running all active rules against a `SentenceAnnotation` — contains the list of `RuleFinding` items, an overall pass/fail status, the analysis status (`ok` / `unavailable` / `parse-error`), and a reference to the source `SentenceAnnotation`

## Success Criteria

### Measurable Outcomes

- **SC-001**: The Eifeler Regel rule produces the correct `status` for 100% of deterministic candidate pairs in the unit test suite, with no LLM calls required
- **SC-002**: The inversion rule produces the correct `status` for 100% of test sentences covering main-clause V2 patterns, with no LLM calls required
- **SC-003**: The structured analysis LLM call adds no more than 2 seconds of additional latency to a grammar request under normal conditions (p95)
- **SC-004**: A grammar request that triggers a structured analysis failure returns a valid prose response from `ExplainGrammarAsync` within the same latency envelope as before this feature was deployed
- **SC-005**: A developer can add a new grammar rule and write passing unit tests for it without modifying any existing rule class or the structured analysis prompt
- **SC-006**: The structured analysis JSON schema is documented and versioned such that a fine-tuning training example can be validated against it programmatically

## Compliance Criteria

### Compliance Cases

| ID | Scenario | Input | Expected Output |
|----|----------|-------|-----------------|
| CC-001 | Eifeler Regel — -n incorrectly kept before non-UNITED ZOHA initial (detectable via pre-computation) | `"hien ginn gäre"` (`ginn` before `g`, g not UNITED ZOHA → DROP) | Finding: rule=`eifeler-regel`, tokens=`["ginn","gäre"]`, status=`incorrect`, expected=`"gi gäre"` |
| CC-001b | Eifeler Regel — both -n's over-dropped from double-n verb before UNITED ZOHA initial (requires lemma) | `"ech hu eng Stonn"` (surface `hu`, lemma `hunn`, E is UNITED ZOHA → KEEP → should be `hunn`) | Finding: rule=`eifeler-regel`, detectedViaLemma=`true`, tokens=`["hu","eng"]`, status=`incorrect`, expected=`"hunn eng"` |
| CC-002 | Eifeler Regel — double-n verb incorrectly kept before non-UNITED ZOHA initial | `"ech hunn gelies"` (`hunn` before `g`, g not UNITED ZOHA → DROP both n's → `hu`) | Finding: rule=`eifeler-regel`, tokens=`["hunn","gelies"]`, status=`incorrect`, expected=`"hu gelies"` |
| CC-003 | Eifeler Regel — all candidates correct | `"hien huet en Hond"` (no -n issues) | RuleEngineResult: overall=`pass`, no `incorrect` findings |
| CC-004 | Inversion violation — verb displaced to position 3 | Main clause with fronted adverb, subject in P2, verb in P3 | Finding: rule=`inversion`, status=`incorrect`, identifies finite verb token |
| CC-005 | Structured analysis call fails | Network timeout on pre-analysis LLM call | RuleEngineResult: `analysisStatus=unavailable`; `ExplainGrammarAsync` returns full prose response unmodified |
| CC-006 | Word ending in -n at sentence end | `"Ech iessen."` (no following word) | No Eifeler Regel candidate flagged for `"iessen"` |
| CC-007 | Must NOT: prose output altered | Any valid Luxembourgish text processed through the new rule engine path | `ExplainGrammarAsync` return value is byte-for-byte identical to the value it would return without the rule engine active |
| CC-008 | Must NOT: partial annotation used | LLM returns annotation JSON missing the `tokens` array | Rule engine does NOT emit findings based on the incomplete annotation; returns `analysisStatus=parse-error` |

## Invariants

- The return value of `ExplainGrammarAsync` for any given input must be identical before and after this feature is deployed — the rule engine is purely additive
- Every `RuleFinding` with `status = incorrect` must include a non-empty `expectedForm` field — a finding must never declare an error without stating the correct alternative
- The `SentenceAnnotation` schema version field must be present in every annotation response — consumers must never receive an unversioned annotation
- The rule engine must never mutate a `SentenceAnnotation` in place — findings are produced as new objects; the input annotation is read-only
- Eifeler Regel candidate detection (the set of candidate pairs) must remain identical whether pre-computed by `GetEifelerRegelCandidates` or re-derived from the annotation — the two sources must agree on the candidate set

## Related Specs

- [RunPod Fine-Tune Provider & Leaderboard Journey](../runpod-finetune/spec.md) — The fine-tuned model is the intended long-term provider for the structured analysis call; the `SentenceAnnotation` JSON schema defined here is the schema that fine-tuning training examples must conform to
