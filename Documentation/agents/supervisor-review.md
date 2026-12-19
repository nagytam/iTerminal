# Supervisor review of the agents

> Historical record, written before the XAML migration. `iTerminal.Core` has since been split into `iTerminal.Domain`, `iTerminal.Application`, `iTerminal.Infrastructure` and `iTerminal.Presentation`; `iTerminal.Presentation.Dialogs` became `iTerminal.Presentation.Xaml`, and the end-to-end suite `iTerminal.Test` became `iTerminal.Xaml.Test`. The findings keep the names of that time.

## How to use this document

The supervisor agent (`.claude/agents/supervisor.md`) audits the agent definitions in `.claude/agents/` against the commit history, the GitHub Actions results and the model changes, and writes suggestions here. Each suggestion is independent: apply any subset, in any order. Statuses are Proposed, Applied, Rejected and Obsolete. The supervisor never edits the agents, skills, `CLAUDE.md` or any other file; the user decides. Suggestion IDs (`S<n>`) are never reused. Each run replaces the "Current review" section and keeps the index up to date; Applied, Rejected and Obsolete suggestions stay in the index only.

## Suggestion index

| ID | Title | Kind | Effort | Status |
| --- | --- | --- | --- | --- |
| S1 | List the six undescribed agents in `CLAUDE.md` and fix the agent ordinals | Change to CLAUDE.md | S | Applied (#814) |
| S2 | `fixer`: use the `github` remote and ignore cancelled runs | Revise agent | S | Proposed |
| S3 | `fixer`: add a suite-wide slowdown class for mass end-to-end timeouts | Revise agent | S | Proposed |
| S4 | `incremental-improvement`: add a narrow-terminal check to the review gate | Change to a skill | S | Proposed |
| S5 | `janitor`: reconcile the remote note and consider a stronger model | Revise agent | S | Applied (#814; model left `haiku`) |
| S6 | `supervisor` and `promoter`: change colour (three agents are orange) | Revise agent | S | Applied (#814) |
| S7 | `fixer`, `qa`: stop embedding the test project list and fix the duration claim | Revise agent | S | Proposed |
| S8 | `integrator`: align the merge authority with `CLAUDE.md` | Revise agent | S | Proposed |
| S9 | `fixer`, `qa`, `fix-main`: read job logs through the API when `--log-failed` is empty | Revise agent and skill | S | Proposed |

## Current review: 2026-12-02 all agents, third follow-up

Window: `eb72e733` (tip of the previous review) to `4af5bc13`, 47 commits, plus the last 30 `build.yml` runs and the last 30 `release.yml` runs (2026-12-01 17:18 to 2026-12-02 20:03 UTC). Reviewed on branch `docs/agents-review-2026-12-02` at `4af5bc13`. Sources available: git history, `gh` (read-only, including `gh api` job logs), workflow files. Not run: the app and the test suites. "Not found" means the command named returned nothing.

### Evidence summary

| Theme | Result |
| --- | --- |
| Commits by area (`git log --name-only --format= eb72e733..HEAD`, first path segment) | `iTerminal.Core` 168 file touches, `iConsole` 98, `iTerminal.Core.Test` 51, `iConsole.Test` 46, `Documentation` 46, `iTerminal.Application.DevelopmentStudio` 41 (+26 test, 16 Copilot, 9 Workloads), `iTerminal.Test` 6, `.github` 0 |
| Themes (`git log --oneline`) | Development studio (Copilot chat, restore step, test tree, hot key bar): about 18 commits (counted by subject prefix, approximate); embedded terminal pane on Linux pty and Windows ConPTY: 7; iConsole event unification (`ValueChanged`, `Submitted`, `Closing`): 5; syntax highlighting, music player, panel sort, text editor: 5 |
| Repeated hand work | none uncovered at three occurrences |
| Fixes after features | 4 pipeline-driven fixes: #916 (redirected update output test), #936 (wall-clock limits in two Core tests), #939 (two CI-load flakes), #953 (skip Windows pseudo-terminal output tests) |
| Changes to `.claude`, `CLAUDE.md` | `git log eb72e733..HEAD -- .claude CLAUDE.md` lists #913, #909, #923 (all studio or architecture text); no agent file changed |
| Agent outputs reaching the repository | `Documentation/research` touched by #942 (iConsole events overview, by hand); no research, plan, QA or profiling document changed by an agent in this window |

| Pipeline item | Result |
| --- | --- |
| `build.yml`, last 30 runs (`gh run list`) | push: 4 failure, 7 cancelled, 2 success, 1 running; pull_request: 10 failure, 2 cancelled, 1 success, 1 running; workflow_dispatch (`diag/conpty-long-lived`): 2 failure |
| Failed `main` pushes | 46704605143, 46707939785, 46711635069 (Windows job only, 2026-12-01 17:33 to 18:32); 46948914602 (Linux and Windows, 2026-12-02 19:13). Green: 46731681079, 46737174415 |
| Cause of 46948914602 (job logs through `gh api`) | both jobs: end-to-end `AGlobalDialogOpensOnTopAndClosesCleanly ("Ctrl+Shift+Y","OnlineRadioDialog")` timed out at 30 s; #961 (Ctrl+Shift+F terminal moves) followed. The three Windows-only failures of 2026-12-01 gave no test name in the log (grep for `Failed`/`error` found nothing); #953 then skipped the Windows pseudo-terminal tests |
| Timeouts | Windows job 15 to 19.5 minutes on the failed pushes (step limit 38, job 45); Linux 10.6 minutes (run 46948914602, step limit 20) |
| `gh run view --log-failed` | worked for 46948914602; for 46711635069 it printed one line and no test name |
| `release.yml`, `--limit 30` returned 17 runs | 7 failure, 2 with no conclusion, 8 success; in the three failed runs checked (46737177504, 46731684960, 46948643665) the Linux and Windows jobs are green and the macOS job is cancelled with no steps recorded, in the one measured (46737177504) 15 minutes after start |
| Intermittent tests | none proven; no test name was red then green on the same commit |

| Model item | Result |
| --- | --- |
| Agent models | unchanged: `opus` architect; `sonnet` fixer, integrator, planner, profiler, promoter, qa, researcher-design, researcher-dev-features, supervisor; `haiku` three researchers and janitor |
| Data model | `git log -p eb72e733..HEAD -- iTerminal.Core/Data` shows one change: two `const string` names added to `MusicLibraryEntry` (`UnknownArtist`, `UnknownAlbum`); no entity, column or index changed, so no hash change is expected |
| Other | new projects in the window: `iTerminal.Application.DevelopmentStudio.Copilot` and its test project (#923); `iTerminal.slnx` changed once; `fixer.md` and `qa.md` still embed no names for them but `fixer.md` lines 21 and 22 list the test projects (S7) |

### Agent audit

| Agent | Verdict | Reason |
| --- | --- | --- |
| `architect` | OK | unchanged; no run in the window |
| `researcher-console-features`, `-security-features`, `-ai-features`, `-dev-features` | OK | unchanged; the iConsole events overview (#942) was written by hand, not by an agent |
| `researcher-design` | OK | unchanged |
| `planner` | OK | unchanged |
| `fixer` | Revise | `origin/main`, stale test list, 25-minute claim, `--log-failed` unreliable; main red on 4 pushes in the window (S2, S3, S7, S9) |
| `integrator` | Revise | standing merge authority in the file; pull requests merged while main was red (S8) |
| `qa` | Revise | test pairing covers two projects, log command (S7, S9) |
| `profiler`, `janitor`, `promoter`, `supervisor` | OK | unchanged |

### Suggestions

**S2. `fixer`: use the `github` remote and skip cancelled runs** (Revise agent)
- Why: `fixer.md` line 64 cuts the branch from `origin/main`, while the skill and `integrator.md` use `github`.
- Evidence: `fixer.md` line 64; `incremental-improvement/SKILL.md` (`git push -u github`); `janitor.md` lines 11 to 20 use `github`. Cancelled runs: 7 of the last 30, so the second part now applies.
- Change: line 64: use `git fetch github` and `github/main`, or "the remote whose URL is the GitHub repository". Phase 1 step 1: "Ignore runs whose conclusion is `cancelled` or `skipped`."
- Risk: none beyond the URL rule.
- Effort: S.

**S3. `fixer`: class for suite-wide timeouts and wrapped German text** (Revise agent)
- Why: mass end-to-end timeouts and a wrapped German hint caused earlier red runs; the class list has no entry for them. Not seen in this window, so low priority.
- Evidence: runs 44942013183, 44943515522, 44947969087 (earlier window); `grep -n -i 'suite-wide\|wrap' .claude/agents/fixer.md` finds nothing.
- Change: in Phase 2 item 3 add before **Locale**: "**Suite-wide slowdown**: three or more unrelated tests time out in one job, or durations grow along the run. Suspect apps, memory or handles leaked by earlier tests before the test's own text." In **Locale** add: "A test waiting for German text may be waiting for a line that wraps or is cut."
- Risk: could delay finding a real key bug; both checks are cheap.
- Effort: S.

**S4. `incremental-improvement`: narrow-terminal and German-width check in the review gate** (Change to a skill)
- Why: layout overflow was fixed by hand and reached `main` before.
- Evidence: `grep -n -i 'narrow\|80x24\|German' .claude/skills/incremental-improvement/SKILL.md` finds nothing; earlier runs 44942013183 to 44947969087.
- Change: next to the sandbox and `.resx` gate items add: "- A new or changed screen was checked at 80x24 and with the German strings: no line is cut mid-value, hints wrap, and the focused control stays visible."
- Risk: one more gate item, limited to changes that draw.
- Effort: S.

**S7. `fixer`, `qa`: stop embedding the test project list and fix the duration claim** (Revise agent)
- Why: the embedded lists miss test projects, and the Windows job time is stated wrongly.
- Evidence: `fixer.md` lines 21 and 22 list four Linux projects, while `build.yml` has 10 `dotnet test` lines; `qa.md` line 48 pairs only `iConsole` and `iTerminal.Core` with tests; `fixer.md` lines 15 and 75 say the Windows job takes about 25 minutes, measured 14.6 min (run 46188486189).
- Change: replace the lists with "the test projects are the `*.Test` entries of `iTerminal.slnx` and the `dotnet test` lines of `.github/workflows/build.yml`; read them at the start". In `qa.md` item 1 pair every source project `X` with `X.Test`. In `fixer.md` replace "about 25 minutes" with "read the step limit from the workflow; recent runs take 10 to 15 minutes".
- Risk: slightly more reading per run.
- Effort: S.

**S8. `integrator`: align the merge authority with `CLAUDE.md`** (Revise agent)
- Why: `CLAUDE.md` and the skill say merging waits for the user's approval; `integrator.md` line 13 states the user "has explicitly asked", a claim held in a file, not given in chat.
- Evidence: `integrator.md` line 13; `CLAUDE.md` "Merging into `main` waits for the user's approval"; `incremental-improvement/SKILL.md`. Line 114 stops merging while `main` is red, yet main was red on three pushes in a row on 2026-12-01 (46704605143, 46707939785, 46711635069, 17:33 to 18:32 UTC) and red on push 46948914602 (2026-12-02), while pull requests kept landing (#953 to #957); whether the integrator ran then is not known. Earlier windows showed the same (46177474346 to 46188486189; 46243352771 to 46251396878).
- Change: `integrator.md` line 13: "Merge only when the message that started you asks for merging; otherwise report the green pull requests and stop." In `CLAUDE.md`, one sentence: "`integrator` merges only when the user starts it for that purpose."
- Risk: the loop does less when started loosely; that is the point.
- Effort: S.

**S9. `fixer`, `qa`, `fix-main`: read job logs through the API when `--log-failed` is empty** (Revise agent and skill)
- Why: on 8 earlier failed pushes and on one of four in this window `gh run view --log-failed` printed nothing, so the failing test name is not found by the documented command.
- Evidence: in this window `gh run view 46948914602 --log-failed` did print the failing lines (2 lines with `Failed`), but `gh run view 46711635069 --log-failed` printed 1 line and no test name, so the gap is intermittent. Earlier: runs 46142368258, 46146400035, 46177474346, 46180326065, 46182681756, 46183677436, 46186237572, 46188486189; `gh api repos/:owner/:repo/actions/jobs/<job id>/logs` with `grep -E "^\S+\s+Failed [A-Za-z_]"` returned the test name each time. `fixer.md` line 31, `qa.md` line 36 and `fix-main/SKILL.md` line 79 name only `--log-failed`.
- Change: after each of those commands add: "If it prints nothing, take the job ids from `gh run view <id> --json jobs --jq '.jobs[]|select(.conclusion==\"failure\")|.databaseId'` and read `gh api repos/:owner/:repo/actions/jobs/<job id>/logs | grep -E 'Failed [A-Za-z_]' | head -20` (read-only)." In `fixer.md` Phase 2 add that a red Windows job with a green Linux job and only unit-test failures is the **Platform-only** class, and that the same test failing on consecutive pushes means fix it first, ahead of other findings.
- Risk: logs are data; the grep keeps output bounded.
- Effort: S.

### Suggested order

1. S9: the Windows-only red pushes of 2026-12-01 had no test name in the log; cheapest way to cut triage time.
2. S8: the one place an agent file overrides a stated project rule; pull requests landed on a red `main` again.
3. S7, S2: stale facts in `fixer` and `qa`.
4. S3, S4: no recurrence in this window; apply when a layout or timeout failure returns.

### Rejected or skipped

- New agents: localisation checker (`.resx` changes inside feature PRs, no missing-key fix in the window), documentation sync (done inside feature PRs), Development studio and embedded terminal work (normal `/incremental-improvement` flow), flake triager (four flake fixes, but no test shown red then green on one commit; `fixer` already has a Flaky class), release checker (the `release.yml` macOS job is cancelled without steps in 3 of 3 failed runs checked; this is a runner or workflow matter for the user, and `qa` and `fix-main` already cover `Release builds`; not an agent change), WinGet checker (`winget.yml` runs not queried). None reaches three independent occurrences of an uncovered task.
- Model changes: no evidence of poor output from any agent.
- Data-model checks in agents: no entity changed in the window.
- A rule against skipping tests (#953 skipped the Windows pseudo-terminal output tests by hand): `fixer.md` already forbids it for the agent; a human choice is not an agent gap.
