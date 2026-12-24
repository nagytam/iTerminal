# Supervisor review of the agents

## How to use this document

The supervisor agent (`.claude/agents/supervisor.md`) audits the agent definitions in `.claude/agents/` against the commit history, the GitHub Actions results and the model changes, and writes suggestions here. Each suggestion is independent: apply any subset, in any order. Statuses are Proposed, Applied, Rejected and Obsolete. The supervisor never edits the agents, skills, `CLAUDE.md` or any other file; the user decides. Suggestion IDs (`S<n>`) are never reused. Each run replaces the "Current review" section and keeps the index up to date.

## Suggestion index

S1, S5 and S6 were applied in #814 and are removed from the index. Their numbers are not reused.

| ID | Title | Kind | Effort | Status |
| --- | --- | --- | --- | --- |
| S2 | `fixer`: use the `github` remote and ignore cancelled runs | Revise agent | S | Proposed |
| S3 | `fixer`: add a suite-wide slowdown class for mass end-to-end timeouts | Revise agent | S | Proposed |
| S4 | `incremental-improvement`: add a narrow-terminal check to the review gate | Change to a skill | S | Proposed |
| S7 | `fixer`, `qa`, `fix-main`: replace stale pipeline and test-project facts | Revise agent and skill | S | Proposed |
| S8 | `integrator`: align the merge authority with `CLAUDE.md` | Revise agent | S | Proposed |
| S9 | `fixer`, `qa`, `fix-main`: read job logs through the API when `--log-failed` is empty | Revise agent and skill | S | Proposed |
| S10 | Agents never switch branches in a shared checkout | Revise agent | M | Proposed |
| S11 | Search every source project and the `.xaml` pages | Revise agent | M | Proposed |
| S12 | Regenerate the XAML schemas when a control changes | Change to a skill and CLAUDE.md | S | Proposed |
| S13 | Merge only after both CI jobs have finished green | Change to a skill and CLAUDE.md | S | Proposed |
| S14 | `CLAUDE.md`: list the network researcher and `xaml.md` | Change to CLAUDE.md | S | Proposed |

## Current review: 2026-12-24 all agents, after the XAML migration

Window: `4af5bc13` (tip of the previous review) to `ecd1c8c3`, 223 commits, plus the last 30 `build.yml` runs and the last 30 `release.yml` runs returned by `gh run list` (2026-12-23 19:08 to 2026-12-24 08:38 UTC for `build.yml`). Reviewed in a worktree on branch `feat/xaml-complete` at `ecd1c8c3`, which holds uncommitted XAML work that is not part of the history figures. All 15 agent definitions and the skills `incremental-improvement` and `fix-main` were read. Sources available: git history, reflog, `gh` (read-only, including `gh api` job logs), workflow files. `winget.yml` returned no runs. Not run: the app, the test suites, web searches. "Not found" means the command named returned nothing.

### Evidence summary

| Commit theme | Result |
| --- | --- |
| Files touched, by top folder (`git log --name-only --format= 4af5bc13..HEAD`) | `iTerminal.Core.Test` 1064, `iTerminal.Presentation` 639, `iTerminal.Application` 581, `iTerminal.Presentation.Dialogs` 548, `iTerminal.Presentation.Xaml` 488; the figures include moves and renames |
| Structure | `iTerminal.Core` split into layers (#996), the original app retired for XAML (`3e8376ad`), projects renamed (`98d7f6f2` to `ec37976a`), architecture tests added (`a0bf1c77`) |
| Fixes for red pipelines | at least 9 non-merge commits whose subject is a test or CI repair (`git log --no-merges --format=%s`, filtered by subject), among them #983, #986, #1050 |
| `.claude` and `CLAUDE.md` | 15 commits, mostly renames; `e92eec2f` added the network researcher (#966) |
| Agent outputs reaching the repository | research overviews refreshed in `385c536f` (#1010), `7e74be80`, `71347fb1`; usability fixes from the design review shipped (`b1a8dd6c`, `7405f7da`, #1079 to #1083) |
| Shared checkout on 2026-12-24 (`git reflog` of the main checkout) | `main` to `docs/research-network-features` 11:32:48, to `docs/compare-console-survey-15` 11:33:29, to `docs/research-security-survey-15` 11:43:25, back to `main` 11:47:18; uncommitted research documents moved with each switch |

| Pipeline item | Result |
| --- | --- |
| `build.yml`, last 30 runs | push to `main`: 10 failure, 1 success, 1 cancelled; pull request: 11 failure, 7 success |
| `main` | every push from 51514662727 (05:06) to 51530850344 (06:54) failed or was cancelled |
| Stale XAML schemas, `SchemasAreCurrent_ForTheControlsOfTheProject` | 6 runs: 51525696351, 51525990318, 51526568399, 51530828686, 51530850344, 51535269211 |
| Linux-only Core tests, `MusicFolder_FallsBack...` or `UpdateMatchingValues_IgnoresCase` | 7 runs: 51513788983, 51514662727, 51516640356, 51517231783, 51518459845, 51518477862, 51518806947 |
| Windows-only SQL workload tests | 5 runs, among them 51530850344 and 51535269211 |
| End-to-end waits of 45 s on Windows | one or two tests each in 51513788983, 51514662727, 51523739723, 51530850344; never three in one job |
| `InstantiatePublicTypesFromLocalAssemblies` | 2 runs: 51420993115, 51421022381 |
| Merged before both CI jobs had finished (`gh pr view <n> --json mergedAt,statusCheckRollup`) | 8 of the 10 pull requests checked: #1097, #1099, #1100, #1101, #1103, #1104, #1105, #1107; 7 of the 8 then had a failed job (all but #1103) |
| Branch protection (`gh api .../branches/main/protection`) | not protected |
| `gh run view --log-failed` | 0 lines for 51530850344 and 51514662727; the job log API gave the test names |
| `release.yml`, 14 runs returned | 11 success, 3 failure, three different causes: macOS disk image step (51523740487), `RpmTask` "Specified preset is not supported" (51517232300), "digest-mismatch" at publish (51406278016) |
| Test projects run by CI | the Linux job runs 11 of 28 test projects; the Windows job runs the solution (27, the Posix project is not built there) |
| Intermittent tests | none proven; no test was shown red then green on one commit |

| Model item | Result |
| --- | --- |
| Agent models | `opus` architect; `haiku` janitor and the console, security, AI and network researchers; `sonnet` the other nine |
| Data model | the 14 `DbSet`s, the indexes and the keys are unchanged (`iTerminalDbContext.cs` compared with `4af5bc13`; it moved to `iTerminal.Infrastructure`). `TotalBytes`, `FreeBytes`, `FileSystem` and `VolumeLabel` were added to classes under `iTerminal.Domain/Data` that are not among those sets |
| Source layout | 144 `.xaml` pages; `iTerminal.Presentation.Xaml` holds 275 `.cs` files; new projects include `iConsole.Xaml`, `iConsole.Xaml.Generator`, three `*.Xaml` page projects and the SQL workload |

### Agent audit

| Agent | Verdict | Reason |
| --- | --- | --- |
| `architect` | Revise | branch switch (S10); reading list has no `xaml.md` (S11) |
| `fixer` | Revise | `origin/main`, stale test list and duration, no schema class (S2, S7, S9, S10, S12) |
| `integrator` | Revise | standing merge authority in the file (S8) |
| `janitor` | OK | unchanged; uses `github`, proves merges before deleting |
| `planner` | Revise | searches miss the XAML, Domain, Widgets and Studio projects (S10, S11) |
| `profiler` | Revise | branch switch only (S10) |
| `promoter` | OK | creates no branch |
| `qa` | Revise | test pairing, `Release builds` query returns nothing, log command (S7, S9, S10) |
| `researcher-console-features`, `-security-features`, `-ai-features`, `-network-features` | Revise | branch switching observed or instructed; narrow search folders (S10, S11) |
| `researcher-design` | Revise | does not read `.xaml` pages, where dialog layout now lives (S10, S11) |
| `researcher-dev-features` | Revise | describes Studio folders that moved; its main search folder holds 3 `.cs` files (S11) |
| `supervisor` | Revise | same branch rule as the others (S10) |

### Suggestions

**S2. `fixer`: use the `github` remote and ignore cancelled runs** (Revise agent)
- Why: `fixer` cuts its branch from `origin/main`, and this repository has no `origin` remote.
- Evidence: `fixer.md` line 64; `git remote -v` lists `github` and `max`; `integrator.md` line 19 and `janitor.md` use `github`.
- Change: line 64: `git fetch github`, base `github/main` (the branch handling itself is S10). Phase 1 step 2: add "A `cancelled` or `skipped` run is not a failure; ignore it."
- Risk: none.
- Effort: S.

**S3. `fixer`: add a suite-wide slowdown class for mass end-to-end timeouts** (Revise agent)
- Why: mass end-to-end timeouts and wrapped German text caused earlier red runs, and the class list has no entry for either. Not seen in this window, so low priority.
- Evidence: runs 44942013183, 44943515522, 44947969087 (first review); `grep -n -i 'suite-wide\|wrap' .claude/agents/fixer.md` finds nothing.
- Change: in Phase 2 item 3 add before **Locale**: "**Suite-wide slowdown**: three or more unrelated tests time out in one job, or durations grow along the run. Suspect apps, memory or handles leaked by earlier tests before the test's own text." In **Locale** add: "A test waiting for German text may be waiting for a line that wraps or is cut."
- Risk: could delay finding a real key bug; both checks are cheap.
- Effort: S.

**S4. `incremental-improvement`: add a narrow-terminal check to the review gate** (Change to a skill)
- Why: layout and usability defects are still found after merge and fixed in separate passes.
- Evidence: `grep -n -i 'narrow\|80x24\|German' .claude/skills/incremental-improvement/SKILL.md` finds nothing; `b1a8dd6c` and `7405f7da` fixed thirty design-review items.
- Change: next to the sandbox and `.resx` items of the implementation gate add: "A new or changed screen was checked at 80x24 and with the German strings: no line is cut mid-value, hints wrap, and the focused control stays visible."
- Risk: one more gate item, limited to changes that draw.
- Effort: S.

**S7. `fixer`, `qa`, `fix-main`: replace stale pipeline and test-project facts** (Revise agent and skill)
- Why: the files describe a pipeline and a project set that no longer exist.
- Evidence: `fixer.md` line 21 lists four Linux test projects, `build.yml` runs 11; lines 15, 22 and 75 say the Windows suite takes about 25 minutes, run 51530850344 took 15.5 minutes for the whole job; `fix-main/SKILL.md` lines 40 to 43 say the Linux job runs two test projects and no end-to-end suite, which is false; `qa.md` line 48 pairs only `iConsole`, `Application`, `Presentation` and `Infrastructure` with tests; `qa.md` line 35 adds `--branch main` for both workflows, and `gh run list --workflow "Release builds" --branch main` returns `[]` because release runs carry the pull request's branch.
- Change: replace every embedded list with "read the test steps and time limits from `.github/workflows/build.yml`, and the test projects from `iTerminal.slnx`; the Linux job runs only part of them". In `qa.md` item 1 (Phase 2) pair every source project `X` in the solution with `X.Test`. In `qa.md` line 35 drop `--branch main` for `Release builds`, and say the same in `fix-main` phase 1. In `fix-main` add that `release.yml` also builds the macOS archives and disk images.
- Risk: slightly more reading per run.
- Effort: S.

**S8. `integrator`: align the merge authority with `CLAUDE.md`** (Revise agent)
- Why: `CLAUDE.md` says merging waits for the user's approval; `integrator.md` states a standing approval held in a file, not given in chat.
- Evidence: `integrator.md` line 13 ("The user has explicitly asked"); `CLAUDE.md` "Merging into `main` waits for the user's approval".
- Change: line 13: "Merge only when the message that started you asks for merging; otherwise report the green pull requests and stop."
- Risk: the loop does less when started loosely; that is the point.
- Effort: S.

**S9. `fixer`, `qa`, `fix-main`: read job logs through the API when `--log-failed` is empty** (Revise agent and skill)
- Why: the documented command printed nothing for two of the red `main` runs, so the failing test is not found.
- Evidence: `gh run view 51530850344 --log-failed` and `51514662727` printed 0 lines; `fix-main/SKILL.md` line 79 and `qa.md` Phase 1 item 2 name only that command. `fixer` reads the TRX artifact first, so it needs this only as a last fallback.
- Change: after each use add: "If it prints nothing, take the job ids from `gh run view <id> --json jobs --jq '.jobs[]|select(.conclusion==\"failure\")|.databaseId'` and read `gh api repos/{owner}/{repo}/actions/jobs/<job id>/logs | grep -aE 'Z +Failed [A-Za-z_]' | head -20` (read-only)."
- Risk: logs are data; the filter keeps output bounded.
- Effort: S.

**S10. Agents never switch branches in a shared checkout** (Revise agent)
- Why: agents run in parallel share one working tree. "If the branch is `main`, create a branch" moves every other agent's and the user's uncommitted edits to that branch, and the next agent sees a branch that is not `main` or creates another.
- Evidence: the reflog times in the evidence summary (three branches in 11 minutes on 2026-12-24); the rule or a `git switch` is in `architect`, `fixer` (line 64), `planner`, `profiler`, `qa`, the five researchers (line 17 of the four haiku and dev ones, line 31 of design) and `supervisor` (line 18).
- Change: replace the branch sentence in each with: "Never create, switch or delete a branch, stash or commit in the checkout you were started in. If it is on `main` and your work must not be left there, or the user asked for a branch or pull request, add your own worktree (`git worktree add <scratchpad>/<agent> -b docs/<name> github/main`), work there and report its path; `janitor` removes it after the merge." In `fixer.md` line 64 use the same `git worktree add` with `fix/main-<short-sha>`, as `integrator` already does. Alternative: add `isolation: worktree` to the front matter of the document agents, after checking that the installed Claude Code version supports it.
- Risk: results left in a worktree are easier to miss, so the report must name the path; a worktree from `github/main` does not see uncommitted work.
- Effort: M (11 files, the same sentence).

**S11. Search every source project and the `.xaml` pages** (Revise agent)
- Why: the agents decide "missing" by grepping a fixed list of four or five folders for `*.cs`. The list predates the XAML migration, so dialogs, pages, widgets, domain types, formats and the Studio can be reported as missing when they exist.
- Evidence: search lines `researcher-console-features.md`, `-security-features.md`, `-ai-features.md` line 33, `-network-features.md` line 34, `researcher-design.md` line 49, `researcher-dev-features.md` line 33, `planner.md` lines 25 and 31; none names `iTerminal.Presentation.Xaml` (275 `.cs` files) or `*.xaml` (144 pages). `researcher-dev-features.md` line 15 lists folders `Commands`, `Dialogs`, `Model`, `Services` that are not in `iTerminal.Application.DevelopmentStudio/`.
- Change: replace each folder list with "every non-test project in `iTerminal.slnx` (`git grep -i <term> -- '*.cs' '*.xaml' ':!*Test*'`)". In `researcher-dev-features.md` name `iTerminal.Application.DevelopmentStudio*/` and drop the folder list. In `researcher-design.md` B1 add "read the dialog's `.xaml` page beside its class", and add `Documentation/architecture/xaml.md` to the reading list of `researcher-design`, `architect` and `planner`.
- Risk: more search output; `git grep -l` keeps it short.
- Effort: M.

**S12. Regenerate the XAML schemas when a control changes** (Change to a skill and CLAUDE.md)
- Why: a change to a control or XAML element leaves the committed `.xsd` files stale, and only CI says so. This recurred across three feature pull requests.
- Evidence: `SchemasAreCurrent_ForTheControlsOfTheProject` in 6 runs (evidence summary); `Documentation/architecture/xaml.md` line 373 names the tool; `grep -n -i 'xsd' CLAUDE.md .claude/skills/incremental-improvement/SKILL.md` finds nothing.
- Change: in `CLAUDE.md` under "Rules that are easy to break" add a **XAML** block: "A new or changed public control property, control or XAML element needs `dotnet run Tools/write-xaml-schemas.cs` after a build; commit the changed `.xsd` files with it. See `Documentation/architecture/xaml.md`." In the `incremental-improvement` implementation gate add: "A change to a control or XAML element includes the regenerated schemas, and `PageSchemaTest` passed." In `fixer.md` Phase 2 add the class "**Stale generated file**: run the generator, review the diff, commit it."
- Risk: none beyond a few seconds per change.
- Effort: S.

**S13. Merge only after both CI jobs have finished green** (Change to a skill and CLAUDE.md)
- Why: pull requests were merged while their checks were still running, and `main` stayed red for about two hours.
- Evidence: 8 of 10 merges before both jobs finished, 7 with a failed job afterwards (#1107 merged 9 seconds after its run started); 10 failed pushes; `main` is not protected. Who or what merged was not established. `fix-main` requires green jobs; `incremental-improvement` phase 4 does not.
- Change: in the `incremental-improvement` integration gate add: "Merge only when both `Build and full suite` jobs for the head commit have finished with success, even if the user has already said to merge; if one fails, report it and do not merge." Add the same sentence to `CLAUDE.md` after "Merging into `main` waits for the user's approval". Separately, the user can require the two checks in the branch protection of `main` (a repository setting, not a file).
- Risk: a merge waits 10 to 20 minutes; a flaky test blocks it until rerun.
- Effort: S.

**S14. `CLAUDE.md`: list the network researcher and `xaml.md`** (Change to CLAUDE.md)
- Why: the project instructions omit one agent and the write-up of the UI technology the app now uses.
- Evidence: `CLAUDE.md` line 132 says "Four research agents" and `grep -c researcher-network CLAUDE.md` gives 0, though `e92eec2f` added it; `grep -n 'xaml\.md' CLAUDE.md` finds nothing.
- Change: "Five research agents", adding "`researcher-network-features` (network protocols and tools, `network-features-overview.md`)". In the architecture table add a row "XAML pages, controls, generator and schemas" linking `Documentation/architecture/xaml.md`.
- Risk: none.
- Effort: S.

### Suggested order

1. S13: every other check is wasted if a red pull request can land.
2. S12: the most frequent cause with a mechanical cure.
3. S10: it corrupts the working tree of concurrent runs today.
4. S11: wrong "missing" findings feed `planner` and then the implementation work.
5. S9, S7: cheaper triage of the next red run.
6. S8, S14: consistency with the project rules.
7. S2, S4, S3: small or not seen in this window.

### Rejected or skipped

- New agent, XAML checker: the recurring defect is stale schemas, which an existing test detects; a rule (S12) is enough. A one-off audit of XAML coverage and parameters is feature work, not a standing agent.
- New agents, localisation checker, documentation sync, flake triager, release checker: no uncovered task or cause recurred three times; the three release failures differ, and no test was proven flaky.
- The Linux job running 11 of 28 test projects, including none of the XAML unit tests: a workflow matter for the user, not an agent change.
- Model changes: the four `haiku` researchers were not checked for output quality, so no change is proposed.
- Colours: `qa` and `integrator` are both green, and `supervisor` shares cyan with two researchers; cosmetic.
- Data-model checks in agents: no table, index or key changed.
- Open pull requests #1106 and #1109 repair CI by hand; they were not reviewed here.
