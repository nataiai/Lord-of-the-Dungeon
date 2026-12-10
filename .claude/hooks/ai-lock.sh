#!/bin/bash
# ai-lock: the owner's code stays the owner's. A Claude Code hook (.claude/settings.json).
#   1. never push or merge to main: the owner merges
#   2. work on a branch, not on main
#   3. outside AI/ files only gain lines (a hook, a field): at most MAX a file. No edits, no deletes, no new files
#   4. a core/<name> branch may edit the owner's files: the idea is about that code
#   5. never a .meta file (Unity makes them), never a change to this lock
MAX=10

IN=$(cat)
EVENT=$(jq -r '.hook_event_name // ""' <<<"$IN" 2>/dev/null)
cd "${CLAUDE_PROJECT_DIR:-.}" 2>/dev/null || exit 0
git rev-parse --git-dir >/dev/null 2>&1 || exit 0
BRANCH=$(git symbolic-ref --short -q HEAD)
no(){ echo "ai-lock: $*" >&2; exit 2; } # exit 2: blocked, and Claude reads why

bad(){ # what breaks rule 3 or 5. $1 = HEAD: what's committed. Empty: the files as they are now
  { git -c core.quotepath=off diff --numstat --no-renames -z "$BASE" $1 --
    [ -z "$1" ] && git ls-files --others --exclude-standard -z | sed -z 's/^/new\t0\t/'
  } | while IFS=$'\t' read -r -d '' a d p; do
    case "$p" in
      *.meta) echo "  $p: .meta files are Unity's";;
      AI/*|.claude/CLAUDE.md) ;;
      .claude/*) echo "  $p: the lock is the owner's";;
      *) if [ "$a" = new ] || ! git cat-file -e "$BASE:$p" 2>/dev/null; then echo "  $p: a new file outside AI/"
         elif [ "$a" = - ]; then echo "  $p: a binary file changed"
         elif [ "$d" != 0 ]; then echo "  $p: $d of the owner's lines edited or deleted"
         elif [ "${p##*.}" != asset ] && [ "$a" -gt $MAX ]; then echo "  $p: +$a lines (max $MAX)"; fi;;
    esac
  done
}

gate(){ # $1 as in bad()
  case "$BRANCH" in core/*) return;; esac
  git rev-parse -q --verify origin/main >/dev/null || timeout 30 git fetch -q origin main 2>/dev/null
  BASE=$(git merge-base origin/main HEAD 2>/dev/null)
  if [ -z "$BASE" ]; then
    [ -n "$1" ] && no "can't tell what this branch changed since main. Run: git fetch origin main"
    return
  fi
  [ "$BRANCH" = main ] && [ -n "$(git status --porcelain; git rev-list -1 origin/main..HEAD)" ] &&
    no "you're on main. Work on a branch: git switch -c <name>"
  WAS=origin/$BRANCH; git rev-parse -q --verify "$WAS" >/dev/null || WAS=$BASE
  BAD=$(bad "$1" | grep -vxFf <(bad "$WAS")) # what's pushed already stays as it is
  [ -z "$BAD" ] && return
  no "outside AI/ the owner's files only gain lines (a hook, a field with its Tooltip)
$BAD
Yours: move the logic into AI/ and undo them (git restore --source=$WAS <file>)
Not yours (the branch came with them): leave them and tell the owner
About the owner's code on purpose: that's a core/<name> branch, CLAUDE.md > Workflow"
}

# git, its options, then push: `git push`, `git -C x push`, not `git commit -m push`
GITPUSH='(^|[^[:alnum:]_.-])git([[:space:]]+-[cC][[:space:]]+[^[:space:]]+|[[:space:]]+-[^[:space:]]+)*[[:space:]]+push([[:space:]]|$)'

case "$EVENT" in
  PreToolUse)
    TOOL=$(jq -r '.tool_name // ""' <<<"$IN")
    [[ $TOOL == *merge_pull_request* ]] && no "merging is the owner's"
    [ "$TOOL" = Bash ] || exit 0
    CMD=$(jq -r '.tool_input.command // ""' <<<"$IN")
    grep -Eq '(^|[^[:alnum:]_.-])gh[[:space:]]+pr[[:space:]]+merge' <<<"$CMD" && no "merging is the owner's"
    PUSH=$(grep -Eo "$GITPUSH"'[^;&|)]*' <<<"$CMD" | tr -d "\"'") # each push with its arguments
    [ -z "$PUSH" ] && exit 0
    [ "$BRANCH" = main ] && no "you're on main. Work on a branch: git switch -c <name>"
    grep -Eq '(^|[[:space:]:+])(refs/heads/)?main([[:space:]]|$)|--all|--mirror' <<<"$PUSH" &&
      no "never push to main: the owner merges. Push your branch"
    gate HEAD;;
  PostToolUse) gate;;
  Stop) [ "$(jq -r '.stop_hook_active // false' <<<"$IN")" = true ] || gate;; # says it once, a push is where it holds
esac
exit 0
