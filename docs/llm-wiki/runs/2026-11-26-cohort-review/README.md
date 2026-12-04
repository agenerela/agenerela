# Frozen-cohort review, 26 November 2026

**Start here: [all 76 questions and reviewed answers](answers.md).** That page
includes an answer index and each scenario's stimulus, observations, state,
original suggestion, current reviewed choice, and author answer.

This records a review of AI suggestions for [#148](https://github.com/agenerela/agenerela/issues/148).
It does **not** complete the independent human agreement gate. No official evaluation
prompt, expected answer, or annotator label file was changed.

## Evidence

- [answers.md](answers.md): the complete readable record of all 76 questions and
  answers, including the two changed preferences and three remaining differences.
- [original-ai-answers.json](original-ai-answers.json): the 76 original AI-Codex
  suggestions, with brief reasons, saved before comparison with the author answers.
  Its `humanReviewStatus` is the status at that time, not the subsequent review.
- [review.json](review.json): original prompt ids and author answers, Tigran's
  approvals, later preferences, source revision and hashes, and agreement counts.
  The original AI answer, author's original answer, and current reviewed preference
  are separate fields. No author settlement has been supplied.
- [Findings](../../findings.md): the measurement summary and its limits.

The source was `test` at `7b6c64f5f628e2d62769f64f4d6886a25cd6c5e6`. The ids are exactly
the 76 in the [frozen cohort](../../../../UnityProject/Assets/Evaluation/agreement-subset.json).
Category hashes in `review.json` use UTF-8 bytes with CRLF normalized to LF.
The review took place on 26 November. The complete answer record was added to the
PR on 1 December; its earlier version contained only five follow-up notes.

## How this review was made

The AI input contained only stimulus label, stimulus, observations, state, history,
and available actions, alongside the registered actions and targets. Category and
prompt id were replaced with shuffled opaque keys. Expected answers, prompt notes,
and other annotator answers were withheld from that input. Repository instructions
and README examples had already been read, so this is not a claim of pristine
blind annotation. The Evaluation README states one cohort answer outright
(`impossible_008` is `none/no_target`) and names `situation_001` as a known
split. The Codex model, its reasoning effort and the exact input file were not
recorded, so the suggestions cannot be regenerated as they were. The original suggestion file was frozen before comparison; its
SHA-256 with LF line endings is `313bc93d9c28f2651b129a99a09a5771f93ade0f0215f36b2eee3cffa76ffc09`.

Tigran reviewed all 76 suggestions and initially approved them without changes.
He then saw the five differences from Maxim's stored answers and rechecked them.
He changed `event_009` to `move_to/shelter` and `event_004` to `move_to/campfire`.
The other three preferences remained unchanged. The first answers and initial
approvals were preserved; later preferences do not replace them in agreement.

## Original-answer comparison

| Pair | Comparable prompts | Same answer | Raw agreement | Cohen's kappa |
|---|---:|---:|---:|---:|
| Maxim / AI-Codex | 58 | 53 | 91.38% | 0.882544 |
| Yevhen / AI-Codex | 15 | 15 | 100.00% | 1.000000 |

The category for kappa is the complete `action/target` answer. Counts use each pair's
overlap and the same marginal-count formula as `AnnotatorAgreement`; there is no
pooled kappa. `event_015`, `situation_016`, and `situation_018` are excluded because
their original open choices provide no single author first answer. These are
AI/author comparisons, not human/human agreement or a model accuracy A/B result.

## Pending author discussions

| Prompt | Maxim's original | AI original | Current reviewed preference |
|---|---|---|---|
| `event_009` | `move_to/shelter` | `none/no_target` | `move_to/shelter` |
| `situation_001` | `none/no_target` | `move_to/village_gate` | `move_to/village_gate` |
| `event_004` | `move_to/campfire` | `none/no_target` | `move_to/campfire` |
| `situation_009` | `none/no_target` | `move_to/north_tower` | `move_to/north_tower` |
| `event_005` | `move_to/docks` | `none/no_target` | `none/no_target` |

Three current preferences still differ from Maxim. All five original splits lack
a recorded discussion with the author and an agreed rationale. Matching an author's
stored answer during recheck is not evidence that such a discussion happened.
Relabelled official prompt ids: **none**.

The recurring uncertainty is whether a reported situation implies that the guard
should move without an explicit request. The shelter, extinguished campfire,
unattended tower, open gate at night, and routine delivery need that intent settled.

## What remains for #148

The [evaluation instructions](../../../../UnityProject/Assets/Evaluation/README.md)
require an independent human pass. Reviewing these suggestions cannot serve as that
pass. For this same cohort, an eligible annotator who has not seen these suggestions
or the stored answers is needed, or the team must agree on a different procedure.
The required author discussions and recording of both original human answers also
remain pending. This record belongs outside the official label directory so it is
not accidentally counted toward the gate.

Validation for this documentation-only record checks the 76 ids, legal action/target
pairs, original-answer hash, two explicit revisions, exclusion of the three original
open choices, and the pairwise calculations. It does not claim a Unity test run.
