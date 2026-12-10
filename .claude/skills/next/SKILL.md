---
name: next
description: Do the next piece of the owner's task in .claude/tasks/. Use when the owner says "next", "continue", "go on", or names a task there. Builds what needs no answer, has it reviewed, pushes the branch, reports, then asks the open details with answers to tap.
argument-hint: [task file, if there is more than one]
---

Do the next piece of the owner's task. The owner wants to tap answers and nothing else: don't stop to ask
before the piece is pushed.

1. Read `.claude/CLAUDE.md` and the brief in `.claude/tasks/` ($ARGUMENTS names it if there are several).
   Not in this checkout: the owner hasn't merged `core/workflow` yet. `git fetch origin core/workflow` and read
   them with `git show FETCH_HEAD:<path>`.
2. A cloud clone knows only `main` and its last commit. Make it whole first:
   `git config remote.origin.fetch '+refs/heads/*:refs/remotes/origin/*'`, then `git fetch origin`
   (`--unshallow` if it's shallow). The next piece is the first in the brief's order that origin doesn't show
   as done. A piece with work left comes before a new one.
3. Its branch: the name and the start the brief gives. Never work on `main`: look at
   `git branch --show-current` before the first edit.
   The branch has no `.claude/hooks/guard.sh`: merge `origin/main` in if that has it, else
   `origin/core/workflow` (the brief and the guard come with it: say so in the report).
4. Build what needs no answer. An open detail: the brief's default, behind an Inspector field or an
   `Experimental` bool.
5. Run the `core-review` agent and fix what it finds. No such agent in this session: give a fresh subagent
   `.claude/agents/core-review.md` as its task. Nothing compiles here: this is the only check.
6. Push the branch. Never `main`.
7. Report, short: the branch (say first if it's `core/`), the owner's files touched (`Player.cs +1`), what to
   set in Unity, the defaults you took, and that the code never ran.
8. Ask the open details of this piece and the next one, with answers to tap, four at most. Write each answer
   in the brief where its Open line was ("Owner: ..."), push, and go on with the next piece. No answer: stop.
