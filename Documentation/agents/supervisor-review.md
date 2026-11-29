# Supervisor review of the agents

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

## Current review: 2026-11-29 all agents, follow-up

Window: `b9b81269` (tip of the previous review) to `6e467c64`, 102 commits, plus `build.yml` runs from 2026-11-28 08:41 to 2026-11-29 07:18 UTC. Reviewed on branch `docs/agents-review-2026-11-29` cut from `main` at `6e467c64`. Sources available: git history, `gh` (read-only, including `gh api` job logs), workflow files. Not run: the app and the test suites. "Not found" means a grep returned nothing.

### Evidence summary

| Theme | Result |
| --- | --- |
| Commits by top path (`git log --name-only`) | `iTerminal.Core` 799 file touches, `iConsole` 263, `iTerminal.Core.Test` 137, `iTerminal.DevelopmentStudio` 114 (24 commits), `Documentation` 108, `iTerminal.Widgets` 103 |
| Repeated hand work | 31 commits touch `.resx` files (feature work, no missing-key defect found; `LocalizationResourcesTest` exists); 22 Sonar fixes (S-rule commits, one campaign, #840 to #842); 38 commits touch `Documentation/architecture` inside feature PRs |
| Fixes after features | 12 of 102 subjects match fix/repair/revert; #870 (two Windows-only failures on main), #865 (path separator in expected Development studio paths) |
| Agent outputs used | research and QA documents shipped as features (#827, #829, #835, #836, #837, #847); `design-reviewer` merged into `researcher-design` and `researcher-dev-features` added (#860, #893) |
| Changes to `.claude`, `CLAUDE.md` | #893 (agents), #860, #828 (janitor remote deletion), #818 |

| Pipeline item | Result |
| --- | --- |
| `build.yml`, last 30 runs (`gh run list`) | pull_request: 6 success, 9 failure, 1 in progress; push: 6 success, 8 failure; none cancelled |
| Failed `main` pushes | 46142368258, 46146400035 (`SeveralHungProbes_FinishThePassWithinOneBudget`, Windows); 46177474346, 46180326065, 46182681756, 46183677436, 46186237572, 46188486189 (`Find_NamesTheSdkByHostAndVersion_OrTheFirstOfTheHostWhenNoVersionIsGiven`, `iTerminal.Core.Test/Model/Dotnet/DotnetSdkTest.cs`, Windows only, six pushes in a row from 18:44 to 20:50 on 2026-11-28) |
| Cause tally | 8 of 8 failed pushes: Windows job, unit test, Linux job green; no end-to-end failure, no timeout, no packaging failure |
| `gh run view <id> --log-failed` | returned nothing for all 8; `gh api repos/:owner/:repo/actions/jobs/<job id>/logs` returned the log |
| `release.yml`, last 15 runs | 15 success; `winget.yml` is listed as active, runs not queried |
| Timing (run 46188486189) | Linux 9.3 min, Windows 14.6 min; `fixer.md` lines 15 and 75 still say about 25 minutes |
| Workflow files | `build.yml` jobs have `timeout-minutes` (30, 45) and upload artefacts; now uses `global.json` (#887) and runs 10 `dotnet test` lines |

| Model item | Result |
| --- | --- |
| Agent models | `opus`: architect; `sonnet`: fixer, integrator, planner, profiler, promoter, qa, researcher-design, researcher-dev-features, supervisor; `haiku`: three researchers, janitor. No evidence of poor output; no suggestion |
| Data model (`git log -p -- iTerminal.Core/Data`) | added `DevelopmentBreakpointEntry` (#872) and `RecipeEntry` (#862), changed `Drive` (#858); both new entities have tests (`BreakpointStoreTest`, `RecipeManagerDialogTest`); the cached tables are dropped by the model hash, as `CLAUDE.md` says |
| Other | `iTerminal.slnx` gained `iTerminal.Widgets`, `iTerminal.DevelopmentStudio`, `iTerminal.Security` and their test projects; no new workflow |

### Agent audit

| Agent | Verdict | Reason |
| --- | --- | --- |
| `architect` | OK | unchanged |
| `researcher-console-features`, `-security-features`, `-ai-features`, `-dev-features` | OK | outputs used; dev-features is new and consistent with the others |
| `researcher-design` | OK | absorbed the design review in #893; the audit no longer lists `design-reviewer` |
| `planner` | OK | has run: `Documentation/plans/feature-proposals.md` exists and was edited in #898 |
| `fixer` | Revise | `origin/main`, stale test list, 25-minute claim, empty `--log-failed` (S2, S3, S7, S9) |
| `integrator` | Revise | standing merge authority in the file; 8 of 14 finished push runs were red, 6 in a row (S8) |
| `qa` | Revise | test pairing covers two projects, log command (S7, S9) |
| `profiler` | OK | the list now defers to `iTerminal.slnx` |
| `janitor`, `promoter`, `supervisor` | OK | unchanged |

### Suggestions

**S2. `fixer`: use the `github` remote and skip cancelled runs** (Revise agent)
- Why: `fixer.md` line 64 cuts the branch from `origin/main`, while the skill and `integrator.md` use `github`.
- Evidence: `fixer.md` line 64; `incremental-improvement/SKILL.md` (`git push -u github`); `janitor.md` lines 11 to 20 use `github`. Cancelled runs: none in the last 30, 14 of 40 earlier, so the second part is optional.
- Change: line 64: use `git fetch github` and `github/main`, or "the remote whose URL is the GitHub repository". Optionally, Phase 1 step 1: "Ignore runs whose conclusion is `cancelled` or `skipped`."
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
- Evidence: `integrator.md` line 13; `CLAUDE.md` "Merging into `main` waits for the user's approval"; `incremental-improvement/SKILL.md`. Line 114 stops merging while `main` is red, yet main stayed red for six consecutive pushes (46177474346 to 46188486189) while PRs landed; whether the integrator ran then is not known.
- Change: `integrator.md` line 13: "Merge only when the message that started you asks for merging; otherwise report the green pull requests and stop." In `CLAUDE.md`, one sentence: "`integrator` merges only when the user starts it for that purpose."
- Risk: the loop does less when started loosely; that is the point.
- Effort: S.

**S9. `fixer`, `qa`, `fix-main`: read job logs through the API when `--log-failed` is empty** (Revise agent and skill)
- Why: on all 8 failed pushes `gh run view --log-failed` printed nothing, so the failing test name is not found by the documented command.
- Evidence: runs 46142368258, 46146400035, 46177474346, 46180326065, 46182681756, 46183677436, 46186237572, 46188486189; `gh api repos/:owner/:repo/actions/jobs/<job id>/logs` with `grep -E "^\S+\s+Failed [A-Za-z_]"` returned the test name each time. `fixer.md` line 31, `qa.md` line 36 and `fix-main/SKILL.md` line 79 name only `--log-failed`.
- Change: after each of those commands add: "If it prints nothing, take the job ids from `gh run view <id> --json jobs --jq '.jobs[]|select(.conclusion==\"failure\")|.databaseId'` and read `gh api repos/:owner/:repo/actions/jobs/<job id>/logs | grep -E 'Failed [A-Za-z_]' | head -20` (read-only)." In `fixer.md` Phase 2 add that a red Windows job with a green Linux job and only unit-test failures is the **Platform-only** class, and that the same test failing on consecutive pushes means fix it first, ahead of other findings.
- Risk: logs are data; the grep keeps output bounded.
- Effort: S.

### Suggested order

1. S9: every failed run in this window needed it; cheapest way to cut triage time.
2. S8: the one place an agent file overrides a stated project rule, and main sat red for about two hours.
3. S7, S2: stale facts in `fixer` and `qa`.
4. S3, S4: no recurrence in this window; apply when a layout or timeout failure returns.

### Rejected or skipped

- New agents: localisation checker (31 `.resx` commits, no missing-key fix, `LocalizationResourcesTest` exists), documentation sync (done inside feature PRs), Sonar fixes (one campaign, `qa` covers warnings), Development studio work (24 commits, normal `/incremental-improvement` flow), flake triager (no intermittent test seen: each red test failed on consecutive pushes), WinGet checker (`winget.yml` runs not queried). None reaches three independent occurrences of an uncovered task.
- Model changes: no evidence of poor output from any agent.
- Data-model checks in agents: the two new entities have tests; no gap found.
