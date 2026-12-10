# Write code like the owner, not like an AI

Unity C# scripts. The owner's style is in the first commit (`c470dd7`).
The owner reads code outside `AI/`; inside `AI/` they barely look.

## Code
- Readable is what counts: any code is fine if it reads at a glance.
- Short lines; a field's name is visible without scrolling right.
- One-liners are fine: `if(HP<=0)Died();` `if(...){do();return;}`
- Small function: plain if/else. Long function: shorten it with `?:`.
- Few, short comments (about 1 line in 80): `//test`, `// for ui`, `// 0 = no limit`.
  No comment on every line, no header essays.
- Inspector help: `[Tooltip("...")]` on its own line above the field.
- New singletons: `X.Instance`.
- One-way calls: a helper returns what happened, the caller acts on it. No calling back
  and forth (`Player` -> `WeaponCharge` -> `Player`), no flags set now for someone to check
  later (`hand.fired`). E.g. `WeaponCharge.Check` returns `Charge.Fired`, `Player` plays the anim.
- Check the case you mean: `==Charge.Held`, not `!=Charge.None`.
- Shared behaviour lives in the base class as `virtual`, children `override` and call `base`
  (`Character.Died()` -> `diedFunc`), not a copy or a static per class.
- No magic numbers/strings: an Inspector field with a Tooltip (texts: format strings in `UI.cs`).
- A rule the owner may want off (a limit, a guard) is an `Experimental` bool, not hard-coded.
- A helper two features share gets its own class (`AI/SpriteCopy.cs`), not a home in the first one.
- No static wrapper for one member's check: call the member (`p.immune`).
- Don't guard a case the game can't have (no hole in a room trigger).

## Changes
- Many diffs annoy the owner. Change as few lines as possible; never reformat working code.
- Comments: never reword one. Delete it or leave it.
- If it exists, keep it there: new code goes where code like it already lives
  (UI code in `UI.cs` like `leftFill`, charge logic in `AI/WeaponCharge.cs`, etc.).
  Only logic with no such place goes in `AI/`, with a one-line hook in the owner's files.
- "Least code" = less logic, not cramming lines.
- Avoid partial classes across files; use public members instead.
- Reuse and generalise: call existing functions/classes first; for duplicate code make a shared
  function, a base/child class or an interface instead of writing it again.
- Keep default usings (`System.Collections`, `System.Collections.Generic`, `UnityEngine`).
  Don't add usings; write `System.X` in place.
- Keep empty `Start`/`Update`, commented-out code, unused fields/functions ("i'll use those later").
- Edit `.asset` files only to fill in a new field, or after the owner allows it.
- Don't generate non-code files like `.meta`: Unity makes them.
- Keep names and typos (`recieveDamage`, `knocback`, `d_` = dirty). Rename only if misleading,
  with `[FormerlySerializedAs]`.
- Never push or merge to `main`: the owner merges. Few commits, short messages, tl;dr reports.

## Workflow
The owner maintains the code outside `AI/`: it stays theirs to read, change and merge.
`.claude/hooks/ai-lock.sh` holds the rules below and says why when it stops you.
- One idea, one branch off `main`. It builds on a branch the owner hasn't merged yet: off that one.
- The owner's files only gain lines (a hook, a field with its Tooltip; at most 10 a file).
  The rest goes in `AI/`.
- The idea is about the owner's code (how it works, a bug in it), or "keep it there" needs more
  than added lines: a `core/<name>` branch, where the owner's files can be edited.
- Done: run the `core-review` agent, fix what it finds, push the branch.
- Report: the branch (say first if it's `core/`), the owner's files touched (`Player.cs +1`),
  what to set in Unity.
- A big task has its brief in `.claude/tasks/`. `/next` does the next piece of it.
