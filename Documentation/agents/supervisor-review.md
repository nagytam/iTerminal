# Supervisor review of the agents

## How to use this document

The supervisor agent (`.claude/agents/supervisor.md`) audits the agent definitions in `.claude/agents/` against the commit history, the GitHub Actions results and the model changes, and writes suggestions here. Each suggestion is independent: apply any subset, in any order. The document holds open suggestions only (status Proposed); an applied, rejected or obsolete one is removed. The supervisor never edits the agents, skills, `CLAUDE.md` or any other file; the user decides. Suggestion IDs (`S<n>`) are never reused: the highest number used is S17.

## Suggestion index

| ID | Title | Kind | Effort | Status |
| --- | --- | --- | --- | --- |
| S2 | Use the remote `origin`, not `github`; `fixer` ignores cancelled runs | Revise agent and skill | S | Proposed |
| S3 | `fixer`: add a suite-wide slowdown class for mass end-to-end timeouts | Revise agent | S | Proposed |
| S4 | `incremental-improvement`: add a narrow-terminal check to the review gate | Change to a skill | S | Proposed |
| S7 | `fixer`, `qa`, `fix-main`: replace stale pipeline and test-project facts | Revise agent and skill | S | Proposed |
| S8 | `integrator`: align the merge authority with `CLAUDE.md` | Revise agent | S | Proposed |
| S9 | `fixer`, `qa`, `fix-main`: read job logs through the API when `--log-failed` is empty | Revise agent and skill | S | Proposed |
| S10 | Agents never switch branches in a shared checkout | Revise agent | M | Proposed |
| S11 | Search every source project and the `.xaml` pages | Revise agent | M | Proposed |
| S12 | Regenerate the XAML schemas when a control changes | Change to a skill and CLAUDE.md | S | Proposed |
| S13 | Merge only after both CI jobs have finished green | Change to a skill and CLAUDE.md | S | Proposed |
| S14 | `CLAUDE.md`: list `xaml.md` and correct the agent paragraph | Change to CLAUDE.md | S | Proposed |
| S15 | Review documents hold active findings only | Revise agent | M | Proposed |
| S16 | New agent `researcher-file-managers` for the comparison documents | New agent | S | Proposed |
| S17 | Give the licence check of shipped packages to one agent | Revise agent | S | Proposed |

## Current review: 2026-12-31 all 17 agents

Window: `ecd1c8c3` (previous review) to `c6678dab` (`origin/main`), 53 commits, 33 without merges. Reviewed in a worktree on branch `claude/review-agents-file-managers-3d0dee`; its head was `61bf425c` at the start and `c6678dab` later in the run. The worktree holds uncommitted changes, among them `researcher-legal.md`, `researcher-home-automation.md` and the `CLAUDE.md` paragraph that lists them. All 17 agent definitions and the skills `incremental-improvement` and `fix-main` were read. Sources: git history and reflog, `gh` (read-only), workflow files. GitHub holds only 33 `build.yml` and 15 `release.yml` runs, all created on 2026-12-31 from 05:59 UTC; run IDs from before that return HTTP 404, so evidence citing them was measured by the previous review and cannot be re-checked. Not run: the app, the test suites, web searches. "Not found" means the command named returned nothing.

### Evidence summary

| Commit theme | Result |
| --- | --- |
| Files touched, by top folder (`git log --name-only --format= ecd1c8c3..origin/main`) | `iTerminal.Presentation.Xaml` 80, `iTerminal.Presentation.Widgets.Xaml` 49, `Documentation` 42, `iTerminal.Application` 40, `iTerminal.Application.DevelopmentStudio.Xaml` 32, `iTerminal.Infrastructure` 25 |
| `.claude` and `CLAUDE.md` | 2 commits (`d9fe2fc3`, `26253978`); neither applies a suggestion below |
| Agent outputs reaching the repository | research, QA, profiling, design and plan documents refreshed in `d9fe2fc3` |
| Repairs of red pipelines | `1d13c2d2`, `4cf0fbde`, `ad62797b` (#1133), `f8e0bde5` (#1132), `b93b29d5` (#1131) |

| Pipeline item (`gh run list`, `gh run view --log-failed`) | Result |
| --- | --- |
| `build.yml`, pull requests | 8 success, 7 failure, 1 cancelled, 2 in progress |
| `build.yml`, pushes to `main` | 3 success, 4 failure, 7 cancelled, 1 in progress |
| `Viewer_Video_PlaysAFile` | 10 of 11 failed runs, first on #1125 (`16fd196a`, run 52917483863); still failing on `main` at `125d7905` (run 52925964456) |
| Stale XAML schemas, `SchemasAreCurrent_ForTheControlsOfTheProject` | 2 runs: 52922476563, 52922666774 (the paste test failed in the same two) |
| Other failed tests | `ToolsTheme_MarksTheThemeInUse...` 1 run (52924206503), `UsersAndGroups_AddsAUser...` 1 run (52917512869) |
| Merged before both CI jobs had finished (`gh pr view <n> --json mergedAt,statusCheckRollup`) | 11 of the 15 pull requests #1120 to #1134; 8 of the 15 had a failed job, two of them (#1126, #1129) already finished red at the merge |
| Branch protection of `main` | not protected |
| Job times in the failed runs | Linux 8 to 11 minutes, Windows 10 to 16 minutes |
| `gh run view --log-failed` | returned the failed tests for all 11 failed runs |
| `gh api .../actions/jobs/<id>/logs` | with `gh` 2.108.0 refuses to print without `--allow-escape-sequences` |
| `release.yml`, 15 runs | 11 success, 3 cancelled, 1 in progress |
| Test projects | 28 in `iTerminal.slnx`; the Linux job runs 11 |
| Intermittent tests | none proven by a red then green run on one commit |
| Open pull requests | #1135 moves the Linux job to a self-hosted runner (`build.yml`) |

| Model item | Result |
| --- | --- |
| Agent models | `opus` architect; `haiku` janitor and the console, security, AI and network researchers; `sonnet` the other eleven |
| Data model | no `DbContext` change in the window; `iTerminal.Domain` changed in `Settings.cs`, `DocumentKind.cs` and the remote-connection models |
| Other | no new project and no workflow change in the window; the git remote is `origin` only (`git remote -v`); 145 `.xaml` pages |

### Agent audit

| Agent | Verdict | Reason |
| --- | --- | --- |
| `architect` | Revise | branch rule (S10), Resolved list (S15), no `xaml.md` (S11), licence overlap (S17) |
| `fixer` | Revise | stale test list and duration, no cancelled or schema class (S2, S7, S9, S10, S12) |
| `integrator` | Revise | fetches a remote that does not exist (S2); standing merge authority (S8) |
| `janitor` | Revise | `git fetch github` fails, and the agent stops when the fetch fails (S2) |
| `planner` | Revise | narrow searches, keeps old rounds (S10, S11, S15) |
| `profiler` | Revise | keeps old runs (S10, S15) |
| `promoter` | Revise | appends to the overview (S15) |
| `qa` | Revise | keeps old runs, stale pipeline facts (S7, S9, S10, S15) |
| `researcher-console-features`, `-security-features`, `-ai-features`, `-network-features` | Revise | append surveys, narrow searches, branch rule (S10, S11, S15) |
| `researcher-design` | Revise | Resolved list, does not read `.xaml` pages (S10, S11, S15) |
| `researcher-dev-features` | Revise | appends surveys, names Studio folders that do not exist (S10, S11, S15) |
| `researcher-home-automation` | Revise | valid and keeps open items only; branch rule (S10) |
| `researcher-legal` | Revise | valid and keeps open findings only; branch rule (S10), licence overlap (S17) |
| `supervisor` | Revise | branch rule and closed statuses in the index (S10, S15) |

### Suggestions

**S2. Use the remote `origin`, not `github`; `fixer` ignores cancelled runs** (Revise agent and skill)
- Why: two agents and one skill name a remote that the repository does not have. `fixer` inspects the latest five runs, which can be mostly cancelled ones.
- Evidence: `git remote -v` lists `origin` only; `integrator.md` lines 19, 20, 72, 73; `janitor.md` lines 11, 15 to 41; `incremental-improvement/SKILL.md` lines 109, 120, 161. Of the five pushes to `main` before the running one, 3 were cancelled.
- Change: replace `github` as a remote name with `origin` in those lines, and in `integrator.md` line 19 delete "not `origin`" (or write "the remote whose URL is the GitHub repository, from `git remote -v`"). In `fixer.md` Phase 1 step 1 add: "A `cancelled` or `skipped` run is not a failure; take the latest five runs that completed with success or failure."
- Risk: a clone with another remote name; the "from `git remote -v`" wording covers it.
- Effort: S.

**S3. `fixer`: add a suite-wide slowdown class for mass end-to-end timeouts** (Revise agent)
- Why: mass end-to-end timeouts and wrapped German text have caused red runs, and the class list has no entry for either. Not seen in this window, so low priority.
- Evidence: runs 44942013183, 44943515522, 44947969087 (recorded by the first review, since deleted); `grep -n -i 'suite-wide\|wrap' .claude/agents/fixer.md` finds nothing.
- Change: in Phase 2 item 3 add before **Locale**: "**Suite-wide slowdown**: three or more unrelated tests time out in one job, or durations grow along the run. Suspect apps, memory or handles leaked by earlier tests before the test's own text." In **Locale** add: "A test waiting for German text may be waiting for a line that wraps or is cut."
- Risk: could delay finding a real key bug; both checks are cheap.
- Effort: S.

**S4. `incremental-improvement`: add a narrow-terminal check to the review gate** (Change to a skill)
- Why: layout and usability defects are found after merge and fixed in separate passes.
- Evidence: `grep -n -i 'narrow\|80x24\|German' .claude/skills/incremental-improvement/SKILL.md` finds nothing; `b1a8dd6c` and `7405f7da` fixed thirty design-review items.
- Change: next to the sandbox and `.resx` items of the implementation gate add: "A new or changed screen was checked at 80x24 and with the German strings: no line is cut mid-value, hints wrap, and the focused control stays visible."
- Risk: one more gate item, limited to changes that draw.
- Effort: S.

**S7. `fixer`, `qa`, `fix-main`: replace stale pipeline and test-project facts** (Revise agent and skill)
- Why: the files describe a pipeline and a project set that no longer exist.
- Evidence: `fixer.md` "Which tests run where" lists four Linux test projects, `build.yml` runs 11; lines 15, 22 and 75 say the Windows suite takes about 25 minutes, the Windows jobs took 10 to 16 minutes; `fix-main/SKILL.md` lines 40 to 43 say the Linux job runs two test projects and no end-to-end suite, which is false; `qa.md` Phase 2 item 1 pairs only `iConsole`, `Application`, `Presentation` and `Infrastructure` with tests; `gh run list --workflow "Release builds" --branch main` returns `[]`, and `qa.md` Phase 1 item 1 adds `--branch main` for both workflows.
- Change: replace every embedded list with "read the test steps and time limits from `.github/workflows/build.yml`, and the test projects from `iTerminal.slnx`; the Linux job runs only part of them". In `qa.md` pair every source project `X` in the solution with `X.Test`, and drop `--branch main` for `Release builds`; say the same in `fix-main` phase 1. In `fix-main` add that `release.yml` also builds the macOS archives and disk images.
- Risk: slightly more reading per run.
- Effort: S.

**S8. `integrator`: align the merge authority with `CLAUDE.md`** (Revise agent)
- Why: `CLAUDE.md` says merging waits for the user's approval; `integrator.md` states a standing approval held in a file, not given in chat.
- Evidence: `integrator.md` line 13 ("The user has explicitly asked"); `CLAUDE.md` "Merging into `main` waits for the user's approval".
- Change: line 13: "Merge only when the message that started you asks for merging; otherwise report the green pull requests and stop."
- Risk: the loop does less when started loosely; that is the point.
- Effort: S.

**S9. `fixer`, `qa`, `fix-main`: read job logs through the API when `--log-failed` is empty** (Revise agent and skill)
- Why: the documented command has printed nothing for red runs, so the failing test was not found.
- Evidence: the previous review got 0 lines for two `main` runs (since deleted); the case did not recur in the 11 failed runs of this window. `fix-main/SKILL.md` line 79 and `qa.md` Phase 1 item 2 name only that command. `fixer` reads the TRX artifact first, so it needs this only as a last fallback.
- Change: after each use add: "If it prints nothing, take the job ids from `gh run view <id> --json jobs --jq '.jobs[]|select(.conclusion==\"failure\")|.databaseId'` and read `gh api --allow-escape-sequences repos/{owner}/{repo}/actions/jobs/<job id>/logs | grep -aE 'Z +Failed [A-Za-z_]' | head -20` (read-only)."
- Risk: logs are data; the filter keeps output bounded and drops other escape sequences.
- Effort: S.

**S10. Agents never switch branches in a shared checkout** (Revise agent)
- Why: agents run in parallel share one working tree. "If the branch is `main`, create a branch" moves every other agent's and the user's uncommitted edits to that branch.
- Evidence: the previous review recorded three branches in 11 minutes in one checkout. The rule, or a `git switch`, is in `architect`, `fixer` (line 64), `planner`, `profiler`, `qa`, all eight `researcher-*` agents and `supervisor` (14 files).
- Change: replace the branch sentence in each with: "Never create, switch or delete a branch, stash or commit in the checkout you were started in. If it is on `main` and your work must not be left there, or the user asked for a branch or pull request, add your own worktree (`git worktree add <scratchpad>/<agent> -b docs/<name> origin/main`), work there and report its path; `janitor` removes it after the merge." In `fixer.md` use the same `git worktree add` with `fix/main-<short-sha>`. Alternative: add `isolation: worktree` to the front matter of the document agents, after checking that the installed Claude Code version supports it.
- Risk: results left in a worktree are easier to miss, so the report must name the path; a worktree from `origin/main` does not see uncommitted work.
- Effort: M.

**S11. Search every source project and the `.xaml` pages** (Revise agent)
- Why: the agents decide "missing" by grepping a fixed list of four or five folders for `*.cs`. The list predates the XAML migration, so dialogs, pages, widgets, domain types, formats and the Studio can be reported as missing when they exist.
- Evidence: search lines `researcher-console-features.md`, `-security-features.md`, `-ai-features.md` line 33, `-network-features.md` line 34, `researcher-design.md` line 49, `researcher-dev-features.md` line 33, `planner.md` lines 25 and 31; none names `iTerminal.Presentation.Xaml` or `*.xaml` (145 pages). `researcher-dev-features.md` line 15 lists folders `Commands`, `Dialogs`, `Model`, `Services`; `iTerminal.Application.DevelopmentStudio/` holds `Application`, `Contributions` and `Workloads`.
- Change: replace each folder list with "every non-test project in `iTerminal.slnx` (`git grep -i <term> -- '*.cs' '*.xaml' ':!*Test*'`)". In `researcher-dev-features.md` name `iTerminal.Application.DevelopmentStudio*/` and drop the folder list. In `researcher-design.md` B1 add "read the dialog's `.xaml` page beside its class", and add `Documentation/architecture/xaml.md` to the reading list of `researcher-design`, `architect` and `planner`.
- Risk: more search output; `git grep -l` keeps it short.
- Effort: M.

**S12. Regenerate the XAML schemas when a control changes** (Change to a skill and CLAUDE.md)
- Why: a change to a control or XAML element leaves the committed `.xsd` files stale, and only CI says so.
- Evidence: runs 52922476563 and 52922666774, repaired by `ad62797b` (branch `fix/schemas-after-dialog-merge`); the previous review counted 6 more runs; `grep -n -i 'xsd' CLAUDE.md .claude/skills/incremental-improvement/SKILL.md` finds nothing; the tool is `Tools/write-xaml-schemas.cs`.
- Change: in `CLAUDE.md` under "Rules that are easy to break" add a **XAML** block: "A new or changed public control property, control or XAML element needs `dotnet run Tools/write-xaml-schemas.cs` after a build; commit the changed `.xsd` files with it. See `Documentation/architecture/xaml.md`." In the `incremental-improvement` implementation gate add: "A change to a control or XAML element includes the regenerated schemas, and `PageSchemaTest` passed." In `fixer.md` Phase 2 add the class "**Stale generated file**: run the generator, review the diff, commit it."
- Risk: none beyond a few seconds per change.
- Effort: S.

**S13. Merge only after both CI jobs have finished green** (Change to a skill and CLAUDE.md)
- Why: pull requests are merged while their checks are running or red, and `main` is red.
- Evidence: 11 of 15 merges on 2026-12-31 before both jobs finished, 8 of the 15 with a failed job; #1125 was merged before its jobs ended and brought the video test failure that 10 of 11 failed runs show. Who or what merged was not established. `fix-main` requires green jobs; `incremental-improvement` phase 4 does not.
- Change: in the `incremental-improvement` integration gate add: "Merge only when both `Build and full suite` jobs for the head commit have finished with success, even if the user has already said to merge; if one fails, report it and do not merge." Add the same sentence to `CLAUDE.md` after "Merging into `main` waits for the user's approval". Separately, the user can require the two checks in the branch protection of `main` (a repository setting, not a file).
- Risk: a merge waits 10 to 20 minutes; a flaky test blocks it until rerun.
- Effort: S.

**S14. `CLAUDE.md`: list `xaml.md` and correct the agent paragraph** (Change to CLAUDE.md)
- Why: the write-up of the UI technology is not linked, and the uncommitted paragraph says something that is not true of two of the agents it now lists.
- Evidence: `grep -n 'xaml\.md' CLAUDE.md` finds nothing. "Seven research agents ... each add a survey" includes `researcher-legal` and `researcher-home-automation`, which update their document in place. The paragraph omits PyCharm from `researcher-dev-features`. "Further reference" lists the `mc-parity.md` managers without Finder, which the document now names.
- Change: in the architecture table add a row "XAML pages, controls, generator and schemas" linking `Documentation/architecture/xaml.md`. Write "each keep a document in `Documentation/research/` current" (with S15, for all seven). Add PyCharm, and add macOS Finder to the `mc-parity.md` line. Commit the paragraph with the two new agent files.
- Risk: none.
- Effort: S.

**S15. Review documents hold active findings only** (Revise agent)
- Why: the user asked that review documents keep only active findings. Most definitions order the opposite, so the next run of each agent would append history again.
- Evidence: the rules to append, never rewrite, or keep closed items are in `architect.md` lines 11, 17; `planner.md` 11, 16, 45, 59; `profiler.md` 11, 67 to 83; `promoter.md` 13, 53; `qa.md` 11, 84; `researcher-console-features.md`, `-security-features.md`, `-ai-features.md` 11, 41, 49; `-network-features.md` 11, 42, 50; `-dev-features.md` 11, 42, 53; `researcher-design.md` 16, 57, 65, 113; `supervisor.md` 17, 69, 84. `researcher-legal` and `researcher-home-automation` already follow the new rule.
- Change: put this block in each of those files and delete the lines that contradict it (rounds, survey or run headings, "Status after the pull", "Status of earlier findings", Resolved lists, Built and Rejected rows): "The document is one current-state document. Each run updates it in place and keeps only open items. Delete an item only after the source, CI or git log shows it done or no longer applicable; if that cannot be checked, keep it and mark it unverified. Rewrite a partly done item to say what is missing. Keep the numbers of the remaining items, never reuse one, and state the highest number used near the top."
  - `researcher-security-features.md` and `-ai-features.md`: also give them `Documentation/security-tools.md` and `ai-integration-opportunities.md` to maintain under the same rule; both are called read-only now and still hold opportunities.
  - `profiler.md`: drop the `P<n>` run headings (they collide with the `P<n>` proposal numbers of `planner`).
  - `promoter.md`: keep pending user actions, not a dated activity log.
  - `CLAUDE.md`: replace "each add a survey to a document" (see S14).
- Risk: the reason for rejecting an idea is lost, so a later run can propose it again; git history keeps it. A wrong deletion is harder to notice than a stale entry, hence the check before deleting.
- Effort: M.

**S16. New agent `researcher-file-managers` for the comparison documents** (New agent)
- Why: `mc-parity.md` and `file-manager-comparison.md` are read by `planner`, `qa`, `fixer` and two researchers, and no agent writes them; adding Finder was a hand request.
- Evidence: `git log --oneline` shows 6 commits to `mc-parity.md` and 4 to `file-manager-comparison.md`; `grep -l` over `.claude/agents/` finds readers only.
- Change: add `.claude/agents/researcher-file-managers.md` with `name: researcher-file-managers`, `description: Compares iTerminal with other file managers (mc, Total Commander, Far, Double Commander, Directory Opus, Explorer, macOS Finder and others), checks each feature against the source, and keeps Documentation/mc-parity.md and file-manager-comparison.md current. Use when the user asks to compare file managers or refresh the parity gaps.`, `tools: Read, Grep, Glob, Bash, Edit, Write, WebSearch, WebFetch`, `model: sonnet`, `color: blue`. Steps: read both documents; check the open gaps against every non-test project; read official documentation for the managers in scope; update the two documents in place under the rule of S15; stop when the named managers are checked. List it in `CLAUDE.md`.
- Risk: one more agent to keep current; overlap with `researcher-design`, which covers layout and usability only.
- Effort: S.

**S17. Give the licence check of shipped packages to one agent** (Revise agent)
- Why: `architect` and `researcher-legal` both check shipped package licences and the notice file, and report the same problem in two documents.
- Evidence: `architect.md` Phase 3 step 9 and `researcher-legal.md` Phase 1; finding 96 of `architecture-overview.md` and LC-5 of `legal-compliance-overview.md` both describe the licence of `Microsoft.Data.SqlClient.SNI.runtime`.
- Change: replace `architect.md` Phase 3 step 9 with: "Licences and notices belong to `researcher-legal` (`legal-compliance-overview.md`). Reference its finding numbers; do not repeat them." Set the package table's `Licence` column to the legal document's value. In `researcher-legal.md` add: "Read each shipped package's `license` element from its nuspec under `~/.nuget/packages`, per runtime target in `obj/project.assets.json`."
- Risk: an architecture run alone no longer reports a new licence problem.
- Effort: S.

### Suggested order

1. S13: `main` is red from a change merged before its checks ended.
2. S15: what the user asked for; the next run of any of these agents would otherwise append history.
3. S2: `janitor` and `integrator` fail on their first command.
4. S12: a repeated failure with a mechanical cure.
5. S10: it can disturb the working tree of concurrent runs.
6. S11: wrong "missing" findings feed `planner` and then the implementation work.
7. S14: goes with the commit of the two new agents.
8. S17, S16: remove one overlap and fill one gap.
9. S7, S9: cheaper triage of the next red run.
10. S8, S4, S3: consistency, and small or unseen problems.
