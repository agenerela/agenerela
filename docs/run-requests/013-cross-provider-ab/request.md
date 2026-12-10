# 013: qwen and Claude on one commit, in one sitting

Status: open, 10 December 2026. Queued with phase4-runs, the home server's card owner. It waits for the laptop to
be back on the home LAN or VPN, since the gate is unreachable from outside it.

**Why.** The stats page comparing Claude with qwen (the lead's dashboard of 9 December) says it is not an A/B:
- Claude ran on 9 December, from the laptop, at the Claude provider's branch (#453);
- qwen ran on 30 November, on the home server, at test `9858f190`, with older code and an older set commit.

Hard rule 2 wants the same set and code, in the same session. This request runs all four models on one commit, the
same set and agent, in one chain of blocks, so the comparison on that page can be made as an A/B. The tech lead
asked for it on 10 December.

## What to run

| | |
|---|---|
| Code and set | test **`ce4a023a`**, the head of `test` when this was written, for every block. The 209-prompt set and `Assets/Evaluation/agent.json` at that commit, with `VillageGuard`. Record the commit and the set commit the report gives |
| Options | guards on and every other setting at its default, except that the Claude arms set `TargetRule = TargetRuleMode.Off` (below) |
| Entry point | [`CrossProviderRun.cs.txt`](../../llm-wiki/runs/2026-12-10-cross-provider/CrossProviderRun.cs.txt), copied into `Tests/Editor/` of a detached copy at `ce4a023a` as `CrossProviderRun.cs`, run in batch mode with `-testFilter Agenerela.Tests.CrossProviderRun` |

| Model | Arm | Provider and settings | Where |
|---|---|---|---|
| `qwen3.5:4b` | `q4` | `OllamaProvider` with its defaults: token probabilities on, temperature 0, three warm-ups. The grounding guard reads the probabilities, so `TargetRule` `Auto` sends no rule | the home server (RTX 4070 SUPER) through its gate, from the laptop |
| `qwen3.5:2b` | `q2` | same | same |
| `claude-haiku-5-5` | `haiku` | `ClaudeProvider` with its defaults (effort `Low`, thinking `ModelDefault`), one warm-up, and **`TargetRule = Off`** | the laptop, over the internet |
| `claude-sonnet-5-5` | `sonnet` | same | same |

**Why Claude has `TargetRule = Off`.** Request 012 found the rule costs Haiku 7.7 points and helps no Claude model.
The tech lead decided on 10 December that Claude stops getting it by default. Either way 012's qwen half comes
out, the default it leads to sends Claude no rule: `Auto` stops sending it everywhere, or a per-provider default
turns it off for Claude. So `Off` here is the coming default, set by hand because the code at `ce4a023a` still
sends it. With it, all four arms send the same system prompt, and the harness fails a block if any decision
carried the rule. What still differs between the providers is the guard: on qwen the grounding guard reads token
probabilities, while Claude reports none, so its status there is `NoProbabilities`. That is each provider's own
default, and the comparison is of the providers as a game would use them.

### Blocks

`EvalRunner` takes two arms, so a block holds two models:

- **The `qwen` block** runs `q4`, then unloads it, then runs `q2` (`EvalArmOrder.Sequential`, so only one model is
  ever resident). It runs under one clean lease.
- **The `claude` block** runs `haiku` and `sonnet` interleaved prompt by prompt. It needs no GPU, and interleaving
  shares any drift in the API between the two.

Each model gets one arm a block, so each answers the 209 once a round.

| Round | Blocks, in this order |
|---|---|
| 1 | `qwen` (q4, then q2), then `claude` (haiku and sonnet) |
| 2 | same |
| 3 | same |

**One sitting.** All six blocks are played by phase4-runs in one chain, in this order, with nothing between them
but #443's runs if one is due. The Claude blocks run in the chain, right after their round's `qwen` block, never
ahead of time.

### For the card owner

**Environment:**
- Every block: `AGENERELA_XP_ROUND` = `1`, `2` or `3`.
- `qwen` blocks: `AGENERELA_XP_BLOCK=qwen`, plus `AGENERELA_OLLAMA_URL` and `AGENERELA_OLLAMA_API_KEY` as for
  every live run.
- `claude` blocks: `AGENERELA_XP_BLOCK=claude` and `AGENERELA_XP_CAP=0.75`. Run Unity through
  `tools/live-runs/with_env.py --env <repo root>/.env --require AGENERELA_ANTHROPIC_API_KEY -- <Unity command>`,
  which puts the key into that one process. Never put the key on a command line or in a log, and never open or
  print `.env`.

**Each `qwen` block** runs under its own clean lease on `agenerela-runs`, checked at the start and the end. Inside
the lease, unload every model before the run (hard rule 3).

**Time.**
- A `qwen` block is about 6 minutes of prompts. On 30 November the 4B's 209 took about 2.5 minutes and the 2B's
  about 2, plus warm-ups and the unload, and Unity's start comes on top.
- A `claude` block is about 7 minutes. On 9 and 10 December Haiku answered in 0.83 s a decision and Sonnet in 1.08 s.
- About 45 minutes for the six blocks, plus any #443 run between them. Never cut one of those.

**Budget.**
- The estimate is **about $1.75**, from 012's own costs:
  - Haiku: $0.028 for 209 decisions, so $0.08 for three rounds;
  - Sonnet: $0.545 for 209 decisions, so $1.64 for three rounds.
- `AGENERELA_XP_CAP=0.75` cancels a `claude` block once its own decisions cost that much. A block is expected to
  cost about $0.58.
- **Hard cap: $5 for the request.** Before each `claude` block, add up the earlier blocks' `XP-COST` lines. If that
  sum plus $0.75 would pass $4, stop and tell the tech lead rather than start it.

**Check each block's log:**
- `XP-RULE-SENT 0`.
- `XP-COST`: the qwen blocks cost $0.
- No `BUDGET reached` line.

**Record:**
- the Ollama version, `size_vram` against `size` and the lease id of each `qwen` block, and each block's start and
  end time;
- each block's `report.md`, `report.json` and `decisions.csv`, under
  `docs/llm-wiki/runs/2026-12-10-cross-provider/<block>-<round>/`, such as `qwen-1/` and `claude-1/`.

The session that wrote this request writes `results.md`, unless the card owner would rather.

## Measures, written before any run

[`analyse.py`](../../llm-wiki/runs/2026-12-10-cross-provider/analyse.py) computes them from the six folders:

```
python analyse.py qwen-1 claude-1 qwen-2 claude-2 qwen-3 claude-3
```

- **Per model:** correct of 209 and the five outcomes (correct, wrong but legal, contained by a guard, rejected when
  an action was expected, pipeline error), for each round and as the mean of the three.
- **Against `qwen3.5:4b`, paired by prompt:**
  - Each prompt's share of rounds answered correctly, the model's minus the 4B's, over the 209.
  - The mean of those, with a 95% interval of ± 1.96 standard errors. This is the stats page's method, with the
    rounds averaged first; the same is reported for each round alone.
  - An interval that excludes 0 is a difference beyond chance on this set.
  - The 4B is deterministic at temperature 0, so its rounds should agree. Claude's API takes no temperature or
    seed, so its rounds show its own spread.
- **Per category:** each model's correct share, averaged over the rounds.
- **Latency:** median and 90th percentile a decision, per model and per provider.
  - **The network caveat:** qwen's time includes the home LAN and the gate, and Claude's the internet to
    `api.anthropic.com`. Neither is what a player's own GPU would take, and only the order of the numbers carries
    over to a game.
- **Tokens and cost:** mean tokens in and out a decision, and dollars per 1,000 decisions. Costs come from the
  decisions' own usage, at Anthropic's list prices as #452 used them. Haiku is $0.10 / $0.50 per million tokens in
  and out, and Sonnet $2 / $10. qwen has no charge per decision.

**What would make a comparison unsafe.** Each is reported, and the model it touches is left out of the comparison:
- any decision sending the target rule;
- a model other than the arm's answering, or resident during a `qwen` arm;
- more than 2 pipeline errors in an arm;
- a `claude` block cancelled by its cap;
- a block played on a commit other than `ce4a023a`.

**No default changes.** This request measures. What it shows goes to the tech lead.

## Template for results.md

- **Conditions:**
  - the commit and the set commit;
  - each block's start and end;
  - for qwen: the lease ids, the Ollama version, and `size_vram` against `size`;
  - for Claude: the cost of each block and in all.
- **Table:** correct and the five outcomes per model and round, and the mean.
- **Against the 4B:** the paired difference with its interval, averaged and per round, and the prompts each side
  answered better.
- **Per category.**
- **Latency, tokens and cost**, with the network caveat.
- **What changed from the stats page:** the numbers it showed, and the same numbers measured together.
