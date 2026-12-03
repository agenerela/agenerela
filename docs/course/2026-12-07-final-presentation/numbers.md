# Every number in the final deck, and where it came from

Read on **3 December 2026**, from `origin/test` at `72acd640` (after #442 closed Phase 4) and the GitHub API; the GitHub numbers again in the evening, at `6f031833`, after #436 merged. Re-run the
commands before presenting and change `build-deck.js` and this page together if anything moved.
GitHub numbers come from [`numbers/fetch_gh.py`](numbers/fetch_gh.py) (pulls every pull request with
its reviews and every issue through `gh api graphql` into `numbers/data/`, not committed) and
[`numbers/stats.py`](numbers/stats.py) (prints the counts) and [`numbers/months.py`](numbers/months.py) (merged a month,
distinct branches, PRs into `main`).

## Measured results (speaker notes of slides 7 and 21)

No slide shows a measured result since the lead's corrections of 24 November; they are in the
speaker notes, for questions. Hard rule 2 still applies: say n, the control and the noise floor.

| Slide | Number | Source |
|---|---|---|
| 21 notes | Phase 2 gate: 0.23 to 0.56 s a warm decision, `qwen3.5:2b`, RTX 5080, bar under 5 s | Build plan §3, Phase 2 row; findings, 25 October |
| — | Phase 3 gate: 19/20 guards on, 18/20 with `CheckTarget = false`; impossible requests 6/6 against 5/6; n = 20; RTX 4060 Laptop, Ollama 0.40.14 | Build plan §3, Phase 3 row; findings, "The Phase 3 gate passed live" (3 November) |
| 7, 21 notes | Phase 4 gate A/B on today's defaults, all guards on against none: 184/184 on `qwen3.5:4b` (88.0%), 149/149 on `qwen3.5:2b` (71.3%), +0.0 in every category, floor 4.9 at n = 209; the guards stopped 2 answers on the 4B and 9 on the 2B, every one wrong | `docs/llm-wiki/runs/2026-12-01-phase4-gate-report.md`, request 008b; findings, 1 December; home server RTX 4070 SUPER, interleaved arms |
| 21 notes | Median 0.50 s a decision on the Phase 4 A/B, `qwen3.5:2b` | findings, "The Phase 4 gate's live A/B" (23 November) |
| 10 notes, 21 notes | Agreement (#148, DR-032): Maxim / AI record 55 of 58, kappa 0.931; Yevhen / AI record 15 of 15. Not blind. Blind AI passes over all 209: Claude Opus 5.5 203 (kappa 0.968), Sonnet 5.5 197 (kappa 0.935) | Gate report above; findings, 1 and 3 December |
| 21 notes | #443, the last four of #151's A/B runs: in progress on the home server, no result claimed | GitHub #151 (closed 3 December, 19 of 23 measured) and #443 |
| — | 3.10 characters a token (sd 0.05) over 6,304 logged decisions; no model run | findings, "Characters a token on `qwen3.5:4b`" (24 November) |

## The framework and the plan

| Slide | Number | Source |
|---|---|---|
| 5, 6, 10 | Phase gates and dates: Phase 1 closed 11 Oct (due 5 Oct), Phase 2 closed 25 Oct (due moved 19 → 29 Oct), Phase 3 closed 3 Nov (due 9 Nov), Phase 4 closed 3 Dec (due 7 Dec; gate #150, #442, 72acd64); Phase 5 due 22 Feb 2027 with 8 of 13 issues closed (open: #169, #170, #171, #173 and the gate #176); Phases 6–8 due 8 Mar to 26 Apr 2027 | `AGENTS.md` "Current state"; `gh issue list -m "Phase 5 — Editor tooling" --state all`; GitHub milestones (`gh api repos/agenerela/agenerela/milestones?state=all`); `docs/course/2026-10-20-github-roadmap/README.md` for the moved date |
| 6 | Six initial requirements and their owners | Build plan §6.6 (the SRS of 10 September); issue numbers checked as closed by their assignees |
| 7 | Status of each added framework requirement, 3 Dec | Build plan §7 for each record; PR #195 (outcomes, DR-018), #243 (decision rounds, DR-021), #342 (typed parameters, DR-023; free text DR-030), #392 (prompt budget), #395 (retry and profiles, DR-026), #394 (image provider, DR-025) and #414 (local image models, DR-028) merged into `test`; Phase 4 closed (evaluation harness); speech is DR-024, its PR #436 merged on 3 December, so Built. Game-only features (the game's use of images, map naming) are left out on purpose |
| 9 | 24 decision records, DR-009 to DR-032: September 7, October 2, November 14 (DR-018 to DR-031; DR-027 to DR-031 on 24 and 25 November), December 1 (DR-032, 1 December) | Build plan §7, each record's Status line |

## GitHub (slides 13, 14, 17, 18)

| Slide | Number | Source |
|---|---|---|
| 14 | 339 merged pull requests: 307 into `test`, 26 into demo branches (19 `69-living-vale`, 5 `153-gbv-v2`, 2 `gbv-lab`), 6 into `main` | `stats.py` |
| 14 notes | Into `main`: #1 (CODEOWNERS and PR template), #95 (phases 0 and 1), releases #100, #114, #132, #339. Off the slide since the lead's edit of 25 November | `months.py` |
| 14 | Merged a month: 28 Sep, 46 Oct, 251 Nov, 14 Dec (to 3 Dec) | `months.py`, by `mergedAt` |
| 14 | 1,032 commits on `test`, merges excluded, before this page's own commit | `git rev-list --count origin/test --no-merges` |
| 14, 16 | 97 issues, 64 closed as completed, 33 open | `stats.py` |
| 13, 14 | 4 release tags: v0.2.0 (18 Oct), v0.3.0 (25 Oct), v0.4.0-preview.1 (29 Oct), v0.4.0-preview.2 (16 Nov) | `git tag -l`; `git log -1 --format=%ad <tag>`. `pre-rebase-209` is a backup tag, not a release |
| 13 | Protection: `test` requires the "Hygiene checks" status, no force-push, no deletion, no required reviews; `main` also restricts pushes to Draganoider and requires one approving review | `gh api repos/agenerela/agenerela/branches/{main,test}/protection` |
| 13 | 333 distinct pull-request branches; 178 branches on GitHub on 3 December | `months.py` (unique `headRefName`); `git ls-remote --heads origin \| wc -l` |
| 15 | 17 hygiene checks | `grep -c "^def check_" tools/ci/hygiene.py` |
| 17 | Commits per member, every commit that reached GitHub: on `test`, on any other branch, and in any pull request, open, closed or merged, so commits a squash merge folded away count too; merges excluded. Yevhen 954, Maxim 57, Tim 28, Hero 20, Tigran 11, Hunter 5, "Claude" 4 (total 1,079). On `test` alone: 920, 57, 23, 20, 6, 5, 1 (1,032). Counted this way at the lead's request, 3 December | [`numbers/commits.py`](numbers/commits.py), authors matched to logins by e-mail (table below) |
| 17 | Merged PRs by author: Draganoider 306, phupanawat 10, MaximGolubitsky 8, TimBrustinov 8, JaySlifer 5, Hunaveli 2 | `stats.py` |
| 17 | Issues closed as completed, by assignee: Draganoider 27, phupanawat 11, TimBrustinov 8, MaximGolubitsky 6, JaySlifer 6, Hunaveli 2, none 4 | `stats.py` |
| 17, 18 | Formal reviews of someone else's PR: 29 by Draganoider on 18 PRs (16 approvals, 12 changes requested, 1 comment); none by others; 18 of 339 merged PRs had one | `stats.py`. Reviews written as plain PR comments are not counted |

### Git authors and GitHub logins

| Member | GitHub login | Git author names and e-mails seen |
|---|---|---|
| Yevhen Mishchenko | Draganoider | "Yevhen Mishchenko", "Yevhen" (`…+Draganoider@users.noreply.github.com`) |
| Hero Jaiyen | phupanawat | "phupanawat", "Hero Jaiyen" (same e-mail) |
| Maxim Goloubitsky | MaximGolubitsky | "Maxim Goloubitsky", "MaximGolubitsky" (same e-mail) |
| Timothy Brustinov | TimBrustinov | "Timothy Brustinov", "TimBrustinov" (noreply) |
| Tigran Kolsuzyan | JaySlifer | "JaySlifer" (two e-mails) |
| Hunter Hudson | Hunaveli | "Hunaveli" |

**AI-assisted commits.** Work done by AI coding agents is committed under the git identity of the
member who ran them, and hard rule 7 forbids attribution trailers, so git cannot separate it. Four
commits carry the author "Claude", one on `test` (c8e2507, 8 October) and three in pull requests, and
are left out of the per-member table.

## Group work (slide 18)

Risks R01, R05, R08 and R12 and their planned actions are from the risk management plan of
29 October (`docs/course/2026-10-29-risk-management/discussion-reply.md`). Research areas and
their owners (27 October) are build plan §6.6. The follow-up pairs #61 → #62 and #65 → #66 are
GitHub pull request and issue numbers.

R05's result: the Prompt Set window is #134 and the AI-written interim set is
`UnityProject/Assets/Evaluation/Interim/` (AGENTS.md, repo layout); the 209-prompt set is the one the Phase 4
A/B ran on (findings, 23 November). R08's result: GreyBox2D and CompanionRPG are listed as planned, not
started, in `Demos/README.md`.
