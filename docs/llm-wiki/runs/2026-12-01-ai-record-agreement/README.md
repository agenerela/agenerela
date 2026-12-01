# #148's agreement with the AI review record (1 December 2026)

[DR-032](../../../FRAMEWORK_BUILD_PLAN.md#dr-032--phase-4s-second-annotator-is-an-ai-assisted-review-record-not-a-blind-human-pass)
counts the AI-assisted review of the frozen cohort ([the 26 November record](../2026-11-26-cohort-review/README.md), #425)
as #148's second pass. This folder computes the agreement that follows from it. The figures and what they
mean are in [findings, 1 December](../../findings.md).

```
python docs/llm-wiki/runs/2026-12-01-ai-record-agreement/agreement.py                 # print the figures
python docs/llm-wiki/runs/2026-12-01-ai-record-agreement/agreement.py --write-labels  # and write the label files
```

The script reads committed files only. It needs Python 3 and nothing else.

- **First answer:** each prompt's stored expected answer, counted as its writer's (`labelledBy`), as
  `AgreementReport` counts it. Open choices have no single first answer and are excluded.
- **Second answer:** `currentReviewedAnswer` in `../2026-11-26-cohort-review/review.json`, the AI suggestion
  as Tigran left it after review. The AI's original suggestion is reported as its own row.
- **Kappa:** Cohen's kappa over the complete `action/target` pair, with each pair's own marginal counts, the
  formula `AnnotatorAgreement` uses. Its original rows reproduce #425's figures exactly.
- **Label files:** `--write-labels` writes `UnityProject/Assets/Evaluation/labels/AI-Codex-reviewed/<category>.json`,
  the format the Prompt Set window and Phase 4 gate rule 5 read. The name says it is an AI record. It stops
  with an error if the review and the cohort differ, or if a stored answer is not the one #425 reviewed.
