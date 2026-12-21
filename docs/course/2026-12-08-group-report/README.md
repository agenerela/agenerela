# Group report — 8 December 2026

The COMP 490 group report: the project-board (JIRA/GitHub Project) report and the GitHub repository
report, graded on a 50-point rubric (summary of group work 10, workload and time 20, GitHub work 20).

| File | What it is |
|---|---|
| [`Agenerela-Group-Report.pdf`](Agenerela-Group-Report.pdf) | The submission |
| [`Agenerela-Group-Report.docx`](Agenerela-Group-Report.docx) | The same report as a Word document, for teammates to edit or comment on |
| [`report.html`](report.html) | The page the PDF is printed from |
| [`numbers.json`](numbers.json) | Every count the report uses, as `numbers/build.py` read them |
| [`numbers/build.py`](numbers/build.py) | Reads git and the GitHub API, writes `numbers.json` and draws `figures/` |
| [`figures/`](figures) | The charts, the roadmap drawn from the milestones, and the Roadmap view screenshot |

**Choices made for this report (the lead's, 8 December).**

- **Sprints are the phase milestones.** We never ran time-boxed sprints. Phases 0 to 4 count as five
  completed sprints and Phase 5 as one in progress. The board's four two-week Iterations are mentioned
  but not used.
- **Time spent is active days.** GitHub logs no hours, so the time chart counts the days a member
  committed on any branch or opened a pull request. The report says it is a proxy.
- **The uneven workload is explained plainly.** Most of the work was the lead's, and the report says so.
- **No JIRA.** The JIRA charts the assignment names are given as their GitHub equivalents: issues by
  assignee, issue status, labels.

**Roadmap.** Figure 1 is drawn from the milestones by `build.py`. Figure 2, `figures/roadmap-screenshot.png`, is
the project's Roadmap view printed to PDF from the browser by the lead on 8 December and rendered at 150 dpi. To give the
view bars, every issue's Start date and Target date were filled in that day: start = opened, target = closed, or the
milestone's due date while open, or 26 April 2027 with no milestone (the 20 October rule). They are issue fields, set with
the `updateIssueFieldValue` GraphQL mutation; `updateProjectV2ItemFieldValue` refuses them.

**Rebuilding.** Run `python numbers/build.py`, then edit `report.html` wherever a number moved, then print:

```bash
msedge --headless=new --no-pdf-header-footer --print-to-pdf=Agenerela-Group-Report.pdf report.html
```

**The Word version** is made by Microsoft Word itself: a copy of `report.html` with captions as their own
paragraphs is opened in Word through COM, its images are embedded and fitted to the page, code blocks set to
single spacing, and it is saved as `.docx`. It is 13 pages to the PDF's 15 because Word sets tables tighter.
If the PDF changes, make the `.docx` again rather than editing the two apart.
