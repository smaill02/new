#!/usr/bin/env bash
# Quick test poker — send single commands to EVE
# usage:
#   ./poke.sh joy 0.8
#   ./poke.sh say "hello world" joy 0.6
#   ./poke.sh wave
set -e
URL=http://127.0.0.1:8766/cmd
case "$1" in
  say)    curl -s $URL -H 'content-type: application/json' \
            -d "{\"type\":\"say\",\"text\":\"$2\",\"emotion\":\"${3:-neutral}\",\"intensity\":${4:-0.6},\"hold\":3}";;
  wave|nod|shake|idle)
          curl -s $URL -H 'content-type: application/json' \
            -d "{\"type\":\"gesture\",\"gesture\":\"$1\"}";;
  *)      curl -s $URL -H 'content-type: application/json' \
            -d "{\"type\":\"emotion\",\"emotion\":\"$1\",\"intensity\":${2:-0.7},\"hold\":3}";;
esac
echo
