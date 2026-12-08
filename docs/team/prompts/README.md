# SafeGo - 12 Prompts (after Phase 0)

These are 12 work packages. Each package is a complete prompt: context, exact files, task, tests and
git steps. Phase 0 is already pushed to `main`, so start with P01.

## How to use

1. `git pull origin main` (always, before you start).
2. Copy **one prompt at a time** and paste it into Cursor (Agent mode).
3. Run the tests listed under "Definition of done".
4. Commit and push **straight to `main`** (the exact commands are at the end of every file).
5. Post in the group: "main updated, please pull".
6. Give the next prompt only after the current one is tested and pushed.

> If a prompt has **Part 1 / Part 2**, do not paste the whole file at once.
> Finish Part 1 -> test -> push -> then start Part 2.

> Working directly on `main` means no review gate. So the rules are strict:
> always pull before you start, always pull before you push, and never push a red test.

## The 12 prompts

- **P01** - Abdullah - Analysis Phase A: data layer + synthetic data
- **P02** - Abdullah - Analysis Phase B: cleaning + EDA
- **P03** - Abdullah - Analysis Phase C + D: charts, run_analysis, dashboard API (2 parts)
- **P04** - Aliyan - Mobile Phase A: login, home, start journey, route result (mock)
- **P05** - Aliyan - Mobile Phase B: active journey, SOS, safety check, timeline (mock)
- **P06** - Aliyan - Mobile Phase C: real API on phone + polish
- **P07** - Aimen - Mobile Phase A + B: history, journey detail, dashboard (mock, 2 parts)
- **P08** - Aimen - Mobile Phase C: real API on phone + polish
- **P09** - Aimen - Computer Networks report + latency tool (2 parts)
- **P10** - Huzaifa - Backend Phase 2 + 3: event queue, priority queue, linked-list timeline (2 parts)
- **P11** - Huzaifa - Backend Phase 4: merge sort + binary search history
- **P12** - Huzaifa - Phase 7: SignalR, latency log, scripts, final polish

> Note: Phase 2 was still a stub in the repo, so P10 covers both Phase 2 and Phase 3.

## Dependency order (waves)

### Wave 1 - today, all in parallel
- P01 (Abdullah A)
- P04 (Aliyan A)
- P07 (Aimen A+B) - already pushed (`c0c596a`)
- P10 (Huzaifa Phase 2+3)

### Wave 2 - after Wave 1
- P02 (Abdullah B) - after P01
- P05 (Aliyan B) - after P04
- P11 (Huzaifa Phase 4) - after P10

### Wave 3 - after Wave 2
- P03 (Abdullah C+D) - after P02
- P06 (Aliyan C, real API) - after P10 is on `main`
- P08 (Aimen C, real API) - after P11 + P03 are on `main`
- P09 (Aimen CN report, part 1) - any time

### Wave 4 - after everything is pushed
- P12 (Huzaifa Phase 7)
- P09 part 2 (finish the CN report) - after P12, when `latency.csv` exists

## If only 2 people are available

Person A (backend + journey):
`P10 -> P04 -> P05 -> P11 -> P06 -> P12`

Person B (analysis + history/dashboard + report):
`P01 -> P02 -> P03 -> P07 -> P08 -> P09`

This order keeps the dependencies safe: P06 needs P10, P08 needs P11 + P03, and P12 always comes
last.

## Important rules

- Run `git pull origin main` before every prompt, and again right before you push.
- If the push is rejected: `git pull --rebase origin main`, fix any conflict, then push again.
- Never commit `.env`, the connection string, `node_modules`, `bin`, `obj`, `__pycache__`,
  data CSV files or chart PNGs.
- Commit with your own name and email (`git config user.name`, `git config user.email` in this
  clone). Never push from someone else's account.
- Run the tests after every prompt; do not push with a red test.
- After a push, post in the group: "main updated, everyone pull".
