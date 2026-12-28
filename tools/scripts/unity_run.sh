#!/bin/bash
# Refreshes Unity, stops if any script is broken, then runs menu items and waits. Needs tools/unity/ClaudeQueue.cs in the project.
#   bash unity_run.sh "path/to/Unity project" "Tools/The Liquor/1 Build and add to avatar" "Tools/The Liquor/2 Test build and stills"
# Stopping matters: with a broken script Unity runs the old version, and the result looks like the new one.
cd "$1" || exit 1; shift; mkdir -p ClaudeQueue; touch ClaudeQueue/log.txt; q0=$(wc -l < ClaudeQueue/log.txt)
new() { tail -n +$((q0+1)) ClaudeQueue/log.txt; }
finish() { for i in $(seq 1 90); do sleep 2; [ "$(new | grep -c 'status written')" -ge "$1" ] && return; done; echo "STILL RUNNING after 3 minutes"; new; exit 1; }
printf 'Assets/Refresh\nwait 4\nstatus\n' > ClaudeQueue/queue.txt; finish 1
if grep -q "script errors True" ClaudeQueue/status.txt; then echo "SCRIPT ERRORS, nothing was run"; grep -oE "[A-Za-z0-9_]+\.cs\([0-9,]+\): error CS[^\\\"]*" Library/Bee/tundra.log.json | sort -u | head; exit 1; fi
{ for m in "$@"; do echo "$m"; echo "wait 2"; done; echo status; } > ClaudeQueue/queue.txt; finish 2; new
