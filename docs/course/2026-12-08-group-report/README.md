# Group report — 8 December 2026

The COMP 490 group report: the project-board (JIRA/GitHub Project) report and the GitHub repository
report, graded on a 50-point rubric (summary of group work 10, workload and time 20, GitHub work 20).

| File | What it is |
|---|---|
| [`Agenerela-Group-Report.pdf`](Agenerela-Group-Report.pdf) | The submission |
| [`report.html`](report.html) | The page the PDF is printed from |
| [`numbers.json`](numbers.json) | Every count the report uses, as `numbers/build.py` read them |
| [`numbers/build.py`](numbers/build.py) | Reads git and the GitHub API, writes `numbers.json` and draws `figures/` |
| [`figures/`](figures) | The charts and the roadmap; Figure 2 is the 20 October roadmap screenshot in `../2026-10-20-github-roadmap/figures/` |

**Choices made for this report (the lead's, 8 December).**

- **Sprints are the phase milestones.** We never ran time-boxed sprints. Phases 0 to 4 count as five
  completed sprints and Phase 5 as one in progress. The board's four two-week Iterations are mentioned
  but not used.
- **Time spent is active days.** GitHub logs no hours, so the time chart counts the days a member
  committed on any branch or opened a pull request. The report says it is a proxy.
- **The uneven workload is explained plainly.** Most of the work was the lead's, and the report says so.
- **No JIRA.** The JIRA charts the assignment names are given as their GitHub equivalents: issues by
  assignee, issue status, labels.

**Roadmap.** The project's Start date and Target date fields are empty now, so the Roadmap view has
nothing new to screenshot. Figure 1 is drawn from the milestones instead. Claude in Chrome was not
connected when this was built, so no fresh screenshot of the private board was taken.

**Rebuilding.** Run `python numbers/build.py`, then edit `report.html` wherever a number moved, then print:

```bash
msedge --headless=new --no-pdf-header-footer --print-to-pdf=Agenerela-Group-Report.pdf report.html
```
