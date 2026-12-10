#!/bin/bash
# guard: the owner's code stays the owner's. A Claude Code hook (.claude/settings.json).
#   1. never push or merge to main: the owner merges
#   2. work on a branch, not on main
#   3. outside AI/ files only gain lines (a hook, a field): at most MAX a file. No edits, no deletes, no new files
#   4. a core/<name> branch may edit the owner's files: the idea is about that code
#   5. never a .meta file (Unity makes them), never a change to this guard (.claude/, but CLAUDE.md and tasks/)
# Counted against main. A branch built on other pushed branches (made on one, merged one in): their lines aren't its own
MAX=10

IN=$(cat)
EVENT=$(jq -r '.hook_event_name // ""' <<<"$IN" 2>/dev/null)
cd "${CLAUDE_PROJECT_DIR:-.}" 2>/dev/null || exit 0
git rev-parse --git-dir >/dev/null 2>&1 || exit 0
BRANCH=$(git symbolic-ref --short -q HEAD)
no(){ echo "guard: $*" >&2; exit 2; } # exit 2: blocked, and Claude reads why

lines(){ # the lines a file gained (+) and lost (-)
  git diff -U0 --no-renames --no-color --no-ext-diff "$@" | sed '1,/^@@/d' | grep '^[-+]'
}

own(){ # "<gained> <lost>": the lines of file $1 that this branch itself added and removed. $2 as in bad()
  local n=0 c
  { lines "$MAIN" $2 -- "$1" | sed 's/^/0\t/'
    for c in $UNDER; do n=$((n+1)); lines "$(git merge-base "$MAIN" "$c")" "$c" -- "$1" | sed "s/^/$n\t/"; done
  } | awk '{i=index($0,"\t"); b=substr($0,1,i-1); l=substr($0,i+1)} b==0{h[l]++; next} {if(++c[b,l]>m[l])m[l]=c[b,l]}
      END{for(l in h){o=h[l]-m[l]; if(o>0){if(l~/^\+/)a+=o; else d+=o}} print a+0, d+0}'
}

came(){ # file $1, just as it is, is in a branch this one is built on. $2 as in bad()
  local h c
  if [ -n "$2" ]; then h=$(git rev-parse -q --verify "$2:$1"); else h=$(git hash-object -- "$1" 2>/dev/null); fi
  [ -n "$h" ] || return 1
  for c in $UNDER; do [ "$(git rev-parse -q --verify "$c:$1")" = "$h" ] && return 0; done
  return 1
}

has(){ local c; for c in $UNDER; do git cat-file -e "$c:$1" 2>/dev/null && return 0; done; return 1; } # one of them has file $1

bad(){ # what breaks rule 3 or 5. $1 = HEAD or a branch: what's committed. Empty: the files as they are now
  { git -c core.quotepath=off diff --numstat --no-renames -z "$MAIN" $1 --
    [ -z "$1" ] && git ls-files --others --exclude-standard -z | sed -z 's/^/new\t0\t/'
  } | while IFS=$'\t' read -r -d '' a d p; do
    case "$p" in
      *.meta) came "$p" "$1" || echo "  $p: .meta files are Unity's";;
      AI/*|.claude/CLAUDE.md|.claude/tasks/*) ;;
      .claude/*) came "$p" "$1" || echo "  $p: .claude/ is the owner's";;
      *) if [ "$a" = - ]; then came "$p" "$1" || echo "  $p: a binary file changed"
         elif [ "$a" = new ] || { ! git cat-file -e "$MAIN:$p" 2>/dev/null && ! has "$p"; }; then echo "  $p: a new file outside AI/"
         else
           [ -n "$UNDER" ] && { [ "$d" != 0 ] || [ "$a" -gt $MAX ]; } && read -r a d < <(own "$p" "$1")
           if [ "$d" != 0 ]; then echo "  $p: $d of the owner's lines edited or deleted"
           elif [ "${p##*.}" != asset ] && [ "$a" -gt $MAX ]; then echo "  $p: +$a lines (max $MAX)"; fi
         fi;;
    esac
  done
}

judge(){ # BAD = what this branch itself breaks. $1 as in bad()
  BAD=; UNDER=; MAIN=$(git merge-base origin/main HEAD 2>/dev/null); [ -z "$MAIN" ] && return
  UNDER=$(git for-each-ref --merged HEAD --no-merged "$MAIN" --format='%(objectname) %(refname)' refs/remotes/origin 2>/dev/null |
    awk -v own="refs/remotes/origin/$BRANCH" '$2!=own{print $1}' | sort -u) # the pushed branches it's built on
  WAS=origin/$BRANCH; git rev-parse -q --verify "$WAS" >/dev/null || WAS=
  BAD=$(bad "$1" | grep -vxFf <([ -n "$WAS" ] && bad "$WAS")) # what's pushed already stays as it is
}

fresh(){ # origin as it is now. A cloud clone knows only main and its last commits
  local deep=; [ "$(git rev-parse --is-shallow-repository 2>/dev/null)" = true ] && deep=--unshallow
  timeout 30 git fetch -q $deep origin '+refs/heads/*:refs/remotes/origin/*' 2>/dev/null
}

gate(){ # $1 as in bad()
  case "$BRANCH" in core/*) return;; esac
  judge "$1"
  if [ -z "$MAIN" ] || [ -n "$BAD" ]; then fresh; judge "$1"; fi # look again before saying no
  if [ -z "$MAIN" ]; then
    [ -n "$1" ] && no "can't tell what this branch changed since main. Run: git fetch origin '+refs/heads/*:refs/remotes/origin/*'"
    return
  fi
  [ "$BRANCH" = main ] && [ -n "$(git status --porcelain; git rev-list -1 origin/main..HEAD)" ] &&
    no "you're on main. Work on a branch: git switch -c <name>"
  [ -z "$BAD" ] && return
  no "outside AI/ the owner's files only gain lines (a hook, a field with its Tooltip)
$BAD
Yours: move the logic into AI/ and put the owner's lines back (git diff ${MAIN:0:8} -- <file> shows them)
Not yours (they came with a branch this one is built on): merge that branch in again, or main once it's there.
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
