# Final presentation: the assignment and its rubric

COMP 490 final group presentation, in the week of **7 to 11 December 2026**. This page is the
assignment as the course gives it, reformatted but not reworded, so every session and teammate
works from the same text. The deck, its figures and who presents what are in this folder,
described in [The deck](#the-deck-up-to-date-on-3-december) below.

**Our own notes so far** (not the course's):

- The demo is in two steps (the lead, 5 December). Slide 11 shows Painted Realm (`Demos/GreyBoxStrategy/`)
  itself, as an 18-second loop the presenter talks over. Slide 12 is then the **narrated explainer video**,
  4:34, about how Agenerela runs that game, with shots from a replay of a game played live on 1 December,
  so it has no model waits. It is on YouTube in 4K, <https://youtu.be/TU3PhVGPMEA> (unlisted, 5 December).
  Slide 12 is its poster alone, the link is in its speaker notes, and the presenter plays it in the
  browser. It replaced the captioned demo video of 4 December (see "The demo video").
- What the demo should show: **how the framework serves the game**, every decision and tool in it
  that goes through the framework (rulers, personas, storyteller, advisor, guards, memory,
  observations, the decision inspector), not the game for its own sake.

## The deck (up to date on 3 December)

| File | What it is |
|---|---|
| `Agenerela-Final-Presentation.pptx` | The deck, 21 slides with a spoken script in the speaker notes (about 22 MB, nearly all of it slide 11's loop). Slide 12 is the explainer video's poster, filling the slide; the first line of its speaker notes is the YouTube link, and the presenter plays the video in the browser, where **F** plays it full screen |
| `Agenerela-Final-Presentation.pdf` | A preview exported from PowerPoint. Reference [11] gives the video's address; slide 11's loop shows its first frame, the court. Submit the PDF you export after the team's edits, not this one |
| `contact-sheet.png` | All 21 slides on one page |
| `build-deck.js` | Builds the .pptx. Every figure and chart is drawn here as shapes, so it stays editable after the import |
| `figures/painted-realm-loop.gif` | Figure 4, on slide 11: Painted Realm as a silent 18.4 s loop, 960 × 540 at 15 fps, 21 MB (see "The game loop") |
| `figures/agenerela-explainer-poster.png` | The explainer's poster: its end card at 4:32, the logo and "The model chooses. The game decides." It fills slide 12 |
| `figures/agenerela-logo-wordmark.png` | The logo and the name, for the title and Q & A slides: drawn from `tools/branding`'s traced geometry, the name in Bahnschrift as in the logo animation |
| `numbers.md` | Every number on the slides and the command or page it came from |
| `numbers/` | `fetch_gh.py`, `stats.py` and `months.py`, which pull and count the GitHub data |
| `notes_timing.py` | Times the scripts in the speaker notes, slide by slide and part by part |
| `render-deck.ps1`, `contact_sheet.py` | Export the .pptx to PDF and slide PNGs with PowerPoint, and draw the contact sheet |

**Style and template.** The deck uses our own style, the one from the October deck
(`../2026-10-15-design-presentation/build-deck.js`):

- title and Q & A slides on the logo's navy, with the logo and the name
- a blue kicker over each title, and the presenter in a pill at the top right
- a source line at the bottom of each slide
- except slide 12, which is the explainer video's poster, linked to the video: no title, pill or page number
- figures drawn the way `docs/design/` draws them
- Arial only, so Google Slides doesn't reflow the text; code names are bold, not in a code font.
  The name on the title and Q & A slides is part of the logo image, so it keeps its Bahnschrift

Titles are 26 pt, as in October. Body text is 14 pt (October used 11.5), tables are 11 to 12 pt and
sources 10 pt.

The deck does not use the course template's design. We read the template for its instructions: its
`/export/pptx` and `/export/txt` URLs both downloaded with a plain GET and no sign-in on
24 November. Every instruction in it is listed below, with where the deck meets it.

### The template's instructions, and where each is met

The template has 13 slides. Most of its instructions are in the callout on the outline slide and in
the placeholder text on each section slide.

| # | The template says | Where the deck meets it |
|---|---|---|
| 1 | Title slide: "COMP 490 Senior Design Project", "Project Report for &lt;project name&gt;", the members' names, Department of Computer Science, California State University, Northridge | Slide 1: the logo and the name Agenerela as the title (the lead's choice, in place of "Project Report for Agenerela"), then the members, "COMP 490 Senior Design Project", the department and the university |
| 2 | Outline: Introduction, Updates on Requirements, Updates on Design, Demo of Project Prototype, GitHub Repository, Group Management, Acknowledgement, References. Names need not match, and a section may take several slides | Slide 2, drawn like the October deck's outline, then the same order through slide 20 |
| 3 | Total time 15–21 minutes plus 3 minutes of Q & A | About 18:00 by the scripts (see the slide map below), with a Q & A slide (21) |
| 4 | About 1–2 minutes a slide; practise to control the time | The slide map gives each slide's time, from 15 seconds to 1:15; the video runs 4:34 |
| 5 | Less text: use diagrams, images, tables and keywords | Figures 1–5, two charts, and tables on slides 6, 7, 14, 15, 17 and 18 |
| 6 | Format text consistently | One type scale in `build-deck.js` (`S`), used on every slide |
| 7 | Capitalise the first word of a sentence | Every phrase on the slides starts with a capital, except names like `test` and `main` |
| 8 | Use a larger font size for slide text (> 24 pt) | **Not met, by choice.** Titles are 26 pt, body text 14 pt and tables 11–12 pt, close to our October deck. At 24 pt, the tables the rubric's content needs would not fit. This is for the lead to decide |
| 9 | Increase the text size in figures | Figure text is set on the slide at 10 to 14 pt rather than shrunk from an image. The one image, Figure 4, is the game itself, a loop of the recording |
| 10 | Dark text; no light colours (yellow, light green, pink) in figures | Text is near-black, or white on dark. There are no yellow, light-green or pink fills |
| 11 | Add reference information for others' work | References on slide 20, a source line on every content slide, and where the game's pictures came from in Figure 4's caption |
| 12 | Questions may come before the end; prepare for questions on each slide | "Likely questions, by part" below gives a short answer for each part, and slide 21's notes hold the spoken answers to the likely questions |
| 13 | The presenter's name on each content slide (a "Presenter:" box) | The pill on slides 2–20 except 12, the full-screen video, and the outline's cards; slide 12's presenter is in the slide map |
| 14 | A source line at the bottom of a slide | On every content slide except 12, the full-screen video; its source is slide 11's |
| 15 | Speaking notes: the time, the presenter, and keywords to mention | **Partly, by choice.** At the lead's request (3 December) the notes are the script, the words to say and nothing else; each slide's presenter and time are in the slide map below and on the slide's pill |
| 16 | Introduction: the project's background, with data, figures or tables from articles or reports showing why the topic matters | **Partly, by choice.** Our October presentation gave the background and the prototype's data; slide 3 is a short recap, at the lead's request |
| 17 | Introduction: the problem to solve, in one sentence | Slide 3, the blue box |
| 18 | Introduction: goals and approach, possibly on a following slide; explain why the work is interesting | Slide 5 gives the goals with their status and the approach; slide 3 says what it gives a developer |
| 19 | Introduction in 1–2 slides, 1–2 minutes | Slides 3–5, about 2:25 (the assignment allows 2–3 minutes) |
| 20 | Background knowledge (optional): key terms and technologies, explainable to someone new in a minute or two | Slide 4, "Background knowledge": one decision through the framework, and the same flow in our strategy demo |
| 21 | Goals and approach: list the goals, perhaps as a diagram, and a short approach linking goals to design | Slide 5 |
| 22 | Requirements: summarise the major user requirements and key system requirements; mark the new ones and the major changes; don't list every detailed requirement; 1–2 minutes | Slide 6 has the initial six, slide 7 the framework features added since, with their status. Requirements and design together take about 3:55, inside the assignment's 3–4 minutes |
| 23 | Design: the major changes, with figures that highlight the modified part (by colour or a bounding box) | Slide 8: the September design in grey, the additions in blue chips |
| 24 | Design: captions and numbers on figures | Figures 1 to 5, each with a caption |
| 25 | Design: why the changes were made, and how they support the requirements | Slide 8's script, and slide 9's decision records |
| 26 | Design: animation is allowed | Not used |
| 27 | Demo of about 5 minutes; an embedded video is better than a live demo | Slide 11 shows the game on a loop; slide 12 is the narrated explainer, 4:34, on YouTube in 4K, played full screen in the browser from slide 12; with slides 11 and 12's spoken lines the demo takes about 5:45 |
| 28 | Demo: the features, how to use the software, and how it responds to user actions | Slide 11 shows what the game looks like and how it responds, turn by turn; the explainer then shows what the framework does for each part of it |
| 29 | Demo without a finished system: each member's component, partial results and resources | Not needed, because the system works. Slide 10's phase plan shows what is left |
| 30 | GitHub: how many branches, and the purpose of each | Slide 13: 333 pull-request branches, and what `test`, `main`, feature and demo branches are for |
| 31 | GitHub: the work shown by commits on the branches | Slide 14: commits, merged pull requests by month and by base branch |
| 32 | GitHub: merge rules and the merges done | Slide 13's rules and releases, and slide 14's merge counts by base branch |
| 33 | GitHub: problems with git or GitHub, the solutions and their results; 2–3 minutes | Slide 15; part E takes about 2:20 |
| 34 | Project management: experience with tools (for example Jira or GitHub Projects) | Slide 16: GitHub Projects, issues and milestones |
| 35 | Project management: pie charts or tables of the work done, the workload and each member's contribution | Slide 17: a table and two pie charts |
| 36 | Project management: problems in group work, the strategies used and their results; 2–3 minutes | Slide 18; part F takes about 2:55 |
| 37 | Acknowledgement: thank the people and organisations that helped; list them, with no need to read them out | Slide 19 |
| 38 | References: a list | Slide 20 |
| 39 | Q & A: "Thank you!" | Slide 21, with the logo as on the title slide |

**What the rubric asks for, and where it is.**

| Rubric line | Slides |
|---|---|
| Title and acknowledgement slides | 1, 19 |
| Introduction (2 pts) | 3–5: what Agenerela is, one decision through it, goals |
| Requirements and design updates (5 pts) | 6 the six initial requirements, 7 the framework features added since; 8 design then and now, 9 decision records, 10 phase plan |
| Demo (5 pts), about 5 minutes | 11 the game on a loop, 12 the explainer video (4:34, from YouTube, full screen) |
| GitHub (4 pts) | 13 branches and merge rules, 14 pull requests and commits, 15 git problems and fixes |
| Group management (4 pts) | 16 tools (GitHub Projects), 17 contribution table and two pie charts, 18 group-work problems |
| Figures captioned and cited | Every figure has a caption and a source line; References on slide 20. Slide 12's video has neither on screen: slide 11 introduces it, its poster names it, and reference [11] cites it |
| Accuracy | Every number is in `numbers.md`. The rubric doesn't ask for measured results, so no slide shows one; they are in the slide map's answers for questions, with n, the control and the noise floor (hard rule 2) |

### Slide map: who presents, for how long, and what to be ready for

**The speaker notes are the script** (the lead, 3 December). Each slide's notes hold only the words
its presenter says, in spoken English, to be read as they are. A slide that changes speaker ends on
the spoken hand-off ("Now Hunter will…"), and the next speaker opens with a thanks ("Thanks, Tigran.",
added 5 December). Everything else that used to be in the notes is here: times, sources, stage
directions and reminders in the slide map, and the answers to questions someone may ask under
"Likely questions, by part".

Times are each script at about 130 words a minute, rounded to 5 s (`python notes_timing.py
Agenerela-Final-Presentation.pptx`). Presenters were decided on 1 December, and part D (Yevhen) on
3 December. To change one, edit `PRESENTER` in `build-deck.js`, which also fills slide 2's cards
and the pill on each slide, and this table.

| Part | Slides | Section | Presenter | Time |
|---|---|---|---|---|
| A | 1–5 | Introduction (title and outline included) | Tigran Kolsuzyan | ≈ 3:00 |
| B | 6–7 | Requirements: then and now | Hunter Hudson | ≈ 1:45 |
| C | 8–10 | Design updates | Maxim Goloubitsky | ≈ 2:15 |
| D | 11–12 | Demo: about 70 s of speaking and the 4:34 video | Yevhen Mishchenko | ≈ 5:45 |
| E | 13–15 | GitHub repository | Timothy Brustinov | ≈ 2:20 |
| F | 16–19 | Group management, acknowledgement | Hero Jaiyen | ≈ 2:55 |
| Everyone | 21 | Questions | | 3:00 |

The estimate is about **18 minutes**, inside the 15 to 21 the course allows; part D is
mostly the video.

| Slide | Title | Presenter | Time | Sources, directions and reminders (not said) |
|---|---|---|---|---|
| 1 | Agenerela | Tigran | 0:20 | |
| 2 | Outline | Tigran | 0:15 | Point at the cards; don't read them |
| 3 | What Agenerela is | Tigran | 0:25 | Source: our design presentation of 15 October; build plan §0. |
| 4 | One decision, start to finish | Tigran | 1:10 | Follow the numbered steps on the figure. Source: build plan §2. |
| 5 | Goals and where they stand | Tigran → Hunter | 0:50 | Status on test, 3 December: goal 5 partly (Ollama only), goal 8 is Phase 5. |
| 6 | Our six starting requirements | Hunter | 0:35 | Source: the SRS of 10 September; build plan §6.6. |
| 7 | Requirements we added, and why | Hunter → Maxim | 1:10 | The speech provider is Built: #436 merged on 3 December. |
| 8 | What the design gained | Maxim | 0:40 | Sources: build plan §2, DR-012 to DR-032. |
| 9 | Twenty-four design decisions | Maxim | 0:50 | October's record is DR-016; December's is DR-032. |
| 10 | Phases: planned and done | Maxim → Yevhen | 0:45 | Phase 4 closed on 3 December (gate #150); Phase 5 has 8 of 13 issues closed, due 22 February. |
| 11 | Painted Realm, our strategy game | Yevhen | 0:50 | The loop plays by itself, in Google Slides and in PowerPoint; talk over it. "An event like this one" is the event card, which comes about 12 s into the loop |
| 12 | Demo: the explainer (not on screen: the slide is the video alone) | Yevhen → Tim | 4:55 | The slide shows the explainer's poster, full size; the notes' first line is the link. Say the first paragraph, then switch to the browser with the video open (open it before the talk); press **F** for full screen and check the quality is 2160p or Auto. When it ends, press Esc, switch back to the slide show, say the second paragraph and press Next for slide 13. The video is narrated, with music and subtitles, so don't talk over it; check the room's speakers before the talk. If the room has no internet, play the backup .mp4 (see "The demo video"). |
| 13 | Branches, and the rules for merging | Tim | 0:55 | 333 pull-request branches so far, 178 on GitHub on 3 December; the four releases are v0.2.0, v0.3.0 and two 0.4.0 previews. |
| 14 | Pull requests and commits | Tim | 0:20 | 1,032 commits on test, merges excluded. |
| 15 | Git problems, and our fixes | Tim → Hero | 1:05 | Sources: AGENTS.md "Lessons"; pull requests #37, #38, #41, #61, #62, #342; commit c9d6160. |
| 16 | How we tracked the work | Hero | 0:40 |  |
| 17 | Who did what, from GitHub | Hero | 0:45 | Counts from `numbers.md`. |
| 18 | Group-work problems | Hero | 1:15 | Risks R01, R12, R05 and R08 of the risk plan of 29 October; the follow-up pairs are #61 → #62 and #65 → #66. |
| 19 | Acknowledgement | Hero → everyone | 0:15 | Don't read the list |
| 20 | References | | — | Not presented; on screen while questions start, if needed |
| 21 | Thank you! Questions? | Everyone | 3:00 | Whoever owns the topic answers; the list below |

### Likely questions, by part

What someone may ask during or after each part, and a short answer. Say n, the control and the
noise floor with any measured number (hard rule 2).

**Part A, Introduction (Tigran)**

- **Why not a cloud model?** (slide 3) The same provider interface takes one (Phase 6, 2027). Local first, because a shipped game can't send every decision to a paid API.
- **Does it replace behaviour trees?** (slide 3) No: only the top-level choice; the game's own code still does the how, every frame.
- **What if the model writes something outside the list?** (slide 4) The request carries a JSON schema whose enums hold only the legal options, so it can't; and the guards check again anyway.
- **What is a phase gate?** (slide 5) An issue listing the tests a phase must pass before it closes; Phase 3's needed 19 of 20 with a 2B model.

**Part B, Requirements (Hunter)**

- **Why is the in-process provider so late?** (slide 6) It needs a grammar serializer and a model a player can legally ship, and the plan measures first: the evaluation harness comes before it.
- **What did you measure?** (slide 7) On the 209 prompts, guards on against none, both arms scored the same: 184 on `qwen3.5:4b` and 149 on `qwen3.5:2b`, and every answer a guard stopped was wrong; noise floor 4.9 points.
- **How did you decide what to add?** (slide 7) From the demo games: the gaps they hit are logged in #190 and became framework features.

**Part C, Design updates (Maxim)**

- **Did the core change shape?** (slide 8) No. The game asks, Agenerela offers legal options, the model picks, the guards check and the game acts; everything new plugs into that loop through an interface.
- **Who decides a record?** (slide 9) The lead or the framework tech lead proposes it with the measurement, and the team lead accepts it.
- **What about DR-001 to DR-008?** (slide 9) They came with the build plan from the prototype, before the course; DR-001, the in-process model, stays "probable" until Phase 6b.
- **Why the evaluation harness before editor tools?** (slide 10) Every later accuracy claim depends on it: DR-006, the rule we won't cut.

**Part D, Demo (Yevhen)**

- **Can I play it?** (slide 12) Yes: open `Demos/GreyBoxStrategy` in Unity 6000.3.23f1 with Ollama running. A player build is a Phase 8 deliverable.

**Part E, GitHub (Tim)**

- **Why not require reviews on test?** (slide 13) We agreed review before merge but didn't make GitHub enforce it; slide 18 covers what that cost us.
- **Why so many in November?** (slide 14) Smaller pull requests, one slice of a game at a time, and AI coding agents doing the mechanical work, each slice still a tested pull request.
- **What's in the 17 checks?** (slide 15) Missing or changed `.meta` files, broken JSON, committed generated files, files that skipped Git LFS, the wrong Unity version, the framework loaded from outside the repository, attribution trailers and the changelog.

**Part F, Group management (Hero)**

- **Why no Jira?** (slide 16) A second tool means links between two systems; GitHub's board, milestones and issues did what we needed, and a pull request closes its issue.
- **Is this a fair picture?** (slide 17) Not entirely: commits don't measure labelling prompts, testing, research or design review.
- **How did you use AI?** (slide 17) Claude Code and Codex, as coding agents and as a second reviewer; every change still went through a pull request and the same checks.
- **Did the research areas work?** (slide 18) They gave each person a place to build without touching the core, and a clear owner for questions; each area has one research issue (#119 to #122, #138).

**Questions and answers (slide 21).** Slide 21's speaker notes hold the same answers as spoken lines, without sources or model ids; these are the full ones.

- **Why a small local model?** It fits beside a game on an 8 GB card, and a shipped game can't pay
  per decision. The provider interface takes a bigger or cloud model with no framework change.
- **How fast is a decision?** 0.23 to 0.56 s warm on the Phase 2 gate (`qwen3.5:2b`, RTX 5080);
  a median of 0.50 s on the Phase 4 A/B (home server).
- **How accurate is it?** On our 209-prompt set, 88.0% with `qwen3.5:4b` and 71.3% with
  `qwen3.5:2b`; the noise floor is 4.9 points (findings, 1 December). The set is deliberately hard:
  impossible requests, situations, several turns.
- **Do the guards help?** Not on the score: on and off scored the same on both models, 184 and 149
  of 209. What they do is stop bad answers: 2 on the 4B and 9 on the 2B, every one of them wrong.
- **How do you know the labels are right?** A second pass agreed with 55 of 58 of Maxim's labels
  (kappa 0.93) and all 15 of Yevhen's. It is an AI-assisted record, not a blind pass, and we say so
  (DR-032). Two blind AI passes agree with 203 and 197 of the 209.
- **What if the model ignores the schema?** Providers are untrusted: the guards check every answer,
  and Execute checks again before any handler runs.
- **Is this a chatbot framework?** No: most calls come from the game itself, like turns, events and
  timers. A player's line is one kind of input.
- **Why so many commits by one person?** Yevhen ran AI coding agents under that account; see
  slide 17. The others own research areas.
- **What's next?** Phase 5's editor tools, due 22 February, with 8 of 13 issues done; then cloud and
  in-process providers, samples and polished demos in COMP 491. Four more A/B runs (#443) are in
  progress on our GPU server, with no results yet.

**Removed on 24 November, at the lead's request:** "What we measured" (the rubric doesn't ask
for it; its results are in the slide map, slides 7 and 21) and "What you saw, and what is still
open" after the video (its hand-off is now slide 12's script, and the "Can I play it?" answer is in the slide map).

### Still to do before presenting

- **Rehearse from the scripts.** Each presenter reads their slides' notes aloud once with a timer; if
  a part runs long, shorten its script rather than speaking faster, and re-run `notes_timing.py`.
- **Slide 7's speech provider is Built**: #436 merged on 3 December, in the evening. Slides 7 and 8 list
  framework features only, the ones any game can use; a game's own features belong in the demo.
- **Re-run the numbers** (`numbers.md` says how) if more merges land, and change the slides with them.
- **#443**, the last four of #151's A/B runs, was queued on the home GPU server on 3 December. The answers
  for slide 21 call it in progress; if results land, they go in findings first, and on no slide
  without a control arm and the noise floor (hard rule 2).
- **Play the video once on the room's computer**, from the link in slide 12's notes, and check YouTube offers
  2160p (it adds 4K some time after the upload). If the room has no internet, the backup is the
  .mp4 on a USB stick: `agenerela-explainer-v2-4k60.mp4` (321 MB) or `agenerela-explainer-v2-preview-1080p.mp4`
  (28 MB), in `.scratch/explainer-animation/v2/out/` on the RTX 5080 machine, to be copied to the lead's laptop.
- **Check slide 11's loop moves after importing the .pptx into Google Slides.** Google Slides plays
  animated GIFs; if the import ever shows it still, insert `figures/painted-realm-loop.gif` on the slide
  by hand (Insert → Image), in the same place.

### The game loop

Slide 11's Figure 4, `figures/painted-realm-loop.gif`, is cut from `framework-3840x2160.mp4`, run request 009's
recording without callouts (`docs/run-requests/009-explainer-footage/`): the same seed-7 replay as the videos,
with every picture painted. Four pieces, joined by short fades:

| Loop | Recording | What it shows |
|---|---|---|
| 0:00–0:05.5 | 46.0–51.5 s | The court closing on turn 1, rulers' quotes, the first armies |
| 0:05–0:12 | 150–172 s, at 3× | The war of turns 14 to 19: armies, borders and an event card (The Fever's March) |
| 0:12–0:15 | 81.0–84.6 s | The storyteller's event on turn 3, The Shadow at the Gates |
| 0:15–0:18.4 | 23.4–26.8 s | The court opening, so the loop wraps to its first frame with no jump |

It is a GIF, not a video, because the team presents from Google Slides, and a GIF loops by itself
there and in PowerPoint alike. Cut at 1920 × 1080, 30 fps, then 960 × 540 at 15 fps with one palette per frame
(`palettegen=stats_mode=diff`); a 1280-wide GIF was 35 MB. The cut and its 1080p .mp4 are in
`.scratch/deck-game-loop/` on the RTX 5080 machine; the ffmpeg command is in that folder's README.

### The explainer video

`agenerela-explainer-v2-4k60.mp4`, 4:34 (274.4 s), 3840 × 2160 at 60 fps, narrated, with music and
sound effects, -14.5 LUFS: <https://youtu.be/TU3PhVGPMEA>, uploaded by the lead on 5 December as
unlisted and cited on slide 20 as [11]. It explains the framework first, a decision loop drawn as
flat-vector animation, and uses Painted Realm's recorded shots as the proof, then closes on what
other games could do with it. Narration, music and sound effects are ElevenLabs; the animation is code;
its game shots come from run request 009. It is made in `.scratch/explainer-animation/` on the RTX 5080
machine, with the `explainer-video` skill. It replaced the demo video below on slide 12 on 5 December.

### The demo video (until 5 December)

`realm-v2-1080p60.mp4`, the revised cut of 1 December: 4:31 (270.6 s), 1920 × 1080 at 60 fps,
H.264, silent, 50 MB, with a 4K60 master of the same cut (488 MB). Made by the realm-demo-video session from a replay of a rule game played
live on 1 December (seed 7, five `qwen3.5:4b` rulers, your realm played by its advisor). Its
chapters, which slide 11 followed until 5 December:

| Time | Chapter | What the callouts point at |
|---|---|---|
| 0:00 | Title | Six realms; five ruled by `qwen3.5:4b` through Agenerela, the sixth yours |
| 0:07 | Rulers | Each realm is an agent with a persona |
| 0:28 | Pictures | Portraits and banners painted by the image provider, from personas and your words |
| 0:57 | Advisor | Your advisor's plan, and what it was told |
| 1:30 | Storyteller | An invented event, whose story became its picture's prompt |
| 1:52 | A ruler's turn | Mornath declares war: the answer field by field, the legal moves, its memory |
| 2:35 | War | Turns 14 to 19, sped up |
| 3:00 | Guards | A peace offer the model was unsure of, stopped by a guard |
| 3:20 | A tale | "The Weeping Crown": each stage follows from the last and from your choice |
| 4:22 | Closing | "All of this is powered by Agenerela." |

The times are the storyboard's, within a few seconds of this encode. The cut on YouTube is its final
version, made on 3 December: the same cut with the war chapter opening on the whole map, the one-line
close, and a sound track (an original score and the game's six sounds, -14.1 LUFS), 4:30 (270.4 s),
3840 × 2160 at 60 fps, <https://youtu.be/poYqnJrgunY>, uploaded by the lead on 4 December as unlisted,
and cited on slide 20 as [11]. It replaced the silent upload of 3 December
(<https://youtu.be/m4adPIhzYlY>). No .mp4 is committed: the deck links to YouTube (until 3 December
it embedded the 1080p file), and the files stay on the lead's machine, `.scratch/final-deck/`:
`demo-video-4k60-sound.mp4` (the uploaded file), `demo-video.mp4` (1080p60, silent) and
`demo-video-4k60.mp4` (the silent 4K60 master).

### Rebuilding

```powershell
# in any scratch folder, once
npm install pptxgenjs react react-dom react-icons sharp
```

```powershell
$env:NODE_PATH = "<that folder>\node_modules"; node build-deck.js
```

The build needs no video: slide 11's loop is a GIF in `figures/`, slide 12 is the poster, and its notes give `DEMO_URL`, set at the top of
`build-deck.js`.

```powershell
.\render-deck.ps1 -Pptx Agenerela-Final-Presentation.pptx -OutDir <scratch>\png -Pdf "$PWD\Agenerela-Final-Presentation.pdf"
```

The render script drives PowerPoint through COM, so it needs PowerPoint installed. It closes only
the deck it opened, and quits PowerPoint only if no other presentation is open;
`python contact_sheet.py <scratch>\png contact-sheet.png` draws the contact sheet.

## The assignment

Each group member takes part in the presentation, in the week of 7 to 11 December 2026.

Each group has **15 to 21 minutes**, depending on its size, so each member prepares to present
for **about 3 minutes**. The grading rubric is below; refer to it while preparing.

Template: [COMP490_L Final Presentation Template](https://docs.google.com/presentation/d/1SRnesCNS7u3JGw5XdChP_uTRGOOimzDthaxlJObOmdo/edit?usp=sharing)

### What the presentation covers

1. **Introduction (2 to 3 min):** a brief introduction of the system's background and goals.
2. **Updates on requirements and/or design (3 to 4 min):**
   - Briefly introduce the major requirements in the initial version (the major features, not
     every detailed requirement).
   - The new requirements added to the product.
   - How the design was modified to support the requirements (if applicable).
3. **Demo of the software, system or project (about 5 min):** the work done for the project.
   - A live demo or a recorded video.
   - With a workable system: demonstrate the features it supports, how to use the software, and
     how the system responds when users act (pressing a button, clicking a tab, and so on).
   - If the system is not integrated yet: demo the workable components or preliminary results.
   - The resources or data gathered for the project can also be explained.
   - If the work is delayed: explain why, and the plan to catch up with the timeline.
4. **GitHub repository, or other mechanisms used for code collaboration (2 to 3 min):**
   - How the repository or repositories are managed: how many branches were created and the
     purpose of each.
   - Work reflected by the commits on the branches, merge rules, and merge PR numbers.
   - If applicable: problems met in collaborating with git or GitHub, the solutions applied, and
     their results.
5. **Group management (2 to 3 min):**
   - Experience using project management tools (for example JIRA) to manage the group's work.
   - Pie charts or tables showing the work accomplished, the workload distribution, and each
     member's contribution.
   - Problems met in group work, the strategies applied, and the results or experience.

Submit the final presentation slides to the assignment.

### Rules

- **Time counts toward the grade.** Each member practises beforehand and keeps to the team's
  time limit.
- A presentation may be recorded in a personal Zoom meeting and replayed to find improvements.
  The recording can be used if there is a technical problem during the presentation, or if a
  member cannot present in class.
- **The demo is graded on how the finished work is presented, not on how complete the project
  is.** With a workable system, demo it; if not, show the work that is finished.
- Depending on the project's state, one person may demo the whole project, or each member may
  talk about their own work.

### Deadline and submission

- Section 01: Monday or Wednesday (7 or 9 December).
- Section 04: Tuesday or Thursday (8 or 10 December).
- Upload the group's slides as **a single PDF file** to the assignment.

### Suggestions from the course

- Put the presenter's name on each slide, except the title slide.
- Use consistent font sizes across all slides: choose a template and keep its default sizes.
- Use figures, images, screenshots and videos for the demo.
- Caption figures and images, and cite any that are not ours.
- Add connecting sentences between slides, naming the next presenter and whoever controls the
  slides (for example, "&lt;name&gt; will introduce feature 1 of our project").
- Review each other's slides and give feedback as questions in the speaker notes.
- Keep the key information on the slides, and present from the speaker notes.
- Each member's grade depends on the whole group's presentation and on their own work: the
  slides they prepared and the part they present.

## Rubric (50 points)

Each criterion is graded full marks or no marks.

| Criterion | What earns it | Points |
|---|---|---:|
| Content accuracy | (1) Content is accurate and cited properly. (2) Relevant information about the topic. | 5 |
| Length of presentation | (1) Great detail. (2) Right on the target minutes (15 to 21 min). (3) The demo is about 5 minutes. | 5 |
| Slides, text, colour | (1) Title and acknowledgement slides. (2) Good font size for text. (3) Good colour, contrast, creativity. | 5 |
| Contents | (1) Introduction, 2 points. (2) Updates on requirements and/or design, 5 points. (3) Demo of the current version of the software, 5 points. (4) GitHub repository or other code repository, 4 points. (5) Group management, 4 points. | 20 |
| Slides and presentation, graded per member | (1) Font size consistent with the other slides. (2) Images and graphs clear, captioned, and cited when not our own. (3) Text balanced, not heavy, with enough to explain the topic, problem or results. (4) No spelling or grammar errors. (5) Tables, diagrams and the like for complex information. (6) Unused information removed. (7) Clear voice, using the slides as a reference rather than reading them. (8) Good connection from one slide to the next. (9) Engages the audience. (10) Right on the target minutes, about 3 minutes a person. | 10 |
| Questions and answers | (1) Can answer questions from the audience. (2) Answers are clear and detailed. | 5 |
| **Total** | | **50** |
