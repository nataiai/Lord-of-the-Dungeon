#!/bin/bash
# ai-lock: the owner's code stays the owner's. A Claude Code hook (.claude/settings.json).
#   1. never push or merge to main: the owner merges
#   2. work on a branch, not on main
#   3. outside AI/ files only gain lines (a hook, a field): at most MAX a file. No edits, no deletes, no new files
#   4. a core/<name> branch may edit the owner's files: the idea is about that code
#   5. never a .meta file (Unity makes them), never a change to this lock (.claude/, but CLAUDE.md and tasks/)
# A branch made on another pushed branch is judged from that one: only its own lines count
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
      AI/*|.claude/CLAUDE.md|.claude/tasks/*) ;;
      .claude/*) echo "  $p: the lock is the owner's";;
      *) if [ "$a" = new ] || ! git cat-file -e "$BASE:$p" 2>/dev/null; then echo "  $p: a new file outside AI/"
         elif [ "$a" = - ]; then echo "  $p: a binary file changed"
         elif [ "$d" != 0 ]; then echo "  $p: $d of the owner's lines edited or deleted"
         elif [ "${p##*.}" != asset ] && [ "$a" -gt $MAX ]; then echo "  $p: +$a lines (max $MAX)"; fi;;
    esac
  done
}

judge(){ # BAD = what this branch itself breaks. $1 as in bad()
  BAD=; BASE=$(git merge-base origin/main HEAD 2>/dev/null); [ -z "$BASE" ] && return
  UNDER=$(git for-each-ref --merged HEAD --no-merged "$BASE" --format='%(refname)' refs/remotes/origin 2>/dev/null |
    grep -vxF "refs/remotes/origin/$BRANCH" | while read -r r; do echo "$(git rev-list --count "$r"..HEAD) $r"; done | sort -n | head -1)
  [ -n "$UNDER" ] && BASE=$(git rev-parse "${UNDER#* }") # the nearest pushed branch under this one
  WAS=origin/$BRANCH; git rev-parse -q --verify "$WAS" >/dev/null || WAS=$BASE
  BAD=$(bad "$1" | grep -vxFf <(bad "$WAS")) # what's pushed already stays as it is
}

fresh(){ # origin as it is now. A cloud clone knows only main and its last commits
  local deep=; [ "$(git rev-parse --is-shallow-repository 2>/dev/null)" = true ] && deep=--unshallow
  timeout 30 git fetch -q $deep origin '+refs/heads/*:refs/remotes/origin/*' 2>/dev/null
}

gate(){ # $1 as in bad()
  case "$BRANCH" in core/*) return;; esac
  judge "$1"
  if [ -z "$BASE" ] || [ -n "$BAD" ]; then fresh; judge "$1"; fi # look again before saying no
  if [ -z "$BASE" ]; then
    [ -n "$1" ] && no "can't tell what this branch changed since main. Run: git fetch origin '+refs/heads/*:refs/remotes/origin/*'"
    return
  fi
  [ "$BRANCH" = main ] && [ -n "$(git status --porcelain; git rev-list -1 origin/main..HEAD)" ] &&
    no "you're on main. Work on a branch: git switch -c <name>"
  [ -z "$BAD" ] && return
  no "outside AI/ the owner's files only gain lines (a hook, a field with its Tooltip)
$BAD
Yours: move the logic into AI/ and undo them (git restore --source=$WAS <file>)
Not yours (they came with the branch under this one): merge that branch in again, or main once it's there.
  Still listed: leave them and tell the owner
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
