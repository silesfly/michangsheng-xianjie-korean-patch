#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/../.."
A=$PWD/tools/audit-han
D=${XJ_DATA:-$HOME/workspace/무협위키/.local/graph/michangsheng-xianjie-data}
T=${XJ_QA:?Managed and base.json directory required}
P=${UNITY_PYTHON:-python3}
assets=${XJ_ASSETS:?Data snapshot required}
v=$(git rev-parse --verify "${1:?commit}^{commit}")
XJ_WORK=$(mktemp -d "${TMPDIR:?}/han.XXXXXXXX")
export XJ_WORK PYTHONDONTWRITEBYTECODE=1
W=$XJ_WORK
echo "$v $W"
ln -s "$assets" "$W/assets"
test -f "$assets/level0"
test -f "$assets/StreamingAssets/prefab"
bash "$A/build.sh" "$v"
dotnet build "$A/Han.csproj" --artifacts-path "$W/runner" -p:XjData="$D" -p:RestoreSources="$HOME/.nuget/packages" -v:q
runner="$W/runner/bin/Han/debug/Han.dll"
dotnet "$runner" "$D" il "$T/Managed/Assembly-CSharp.dll" >"$W/il"
"$P" "$A/unity.py" "$W" "$D" |tee "$W/unity.log"
grep -q "'files': 731" "$W/unity.log"
if grep -Eq "'error':|unresolved:" "$W/unity.log";then exit 2;fi
python3 "$A/inventory.py" "$W" "$D" "$T"
r=$W/$v/pkg/plugins
# Probe the archived candidate against the same game and base map as the scorer.
dotnet build "$W/$v/tests/HookProbe" --artifacts-path "$W/probe" -p:XjData="$D" -p:RestoreSources="$HOME/.nuget/packages" -v:q
# The probe resolves Managed from XJ_MANAGED, then from XJ_GAME's folder, then the snapshot.
# It uses that folder's UnityEngine.dll, and only when that file is absent the built
# bin/UnityEngine.Forwarder/<config>/UnityEngine.dll from its working directory.
export XJ_UI_BINDINGS="$W/ui-bindings.json" XJ_GAME="$T/Managed/Assembly-CSharp.dll"
dotnet "$W/probe/bin/HookProbe/debug/HookProbe.dll" "$D" "$r/XianJie.Korean.dll" "$W/probe-fixture" "$W/$v" < "$T/base.json"
test -s "$XJ_UI_BINDINGS"
dotnet "$runner" "$D" "$r/XianJie.Korean.dll" "$r/XianJie.Korean" "$T/base.json" "$W/inputs.jsonl" >"$W/out"
dotnet "$runner" "$D" "$r/XianJie.Korean.dll" "$r/XianJie.Korean" "$T/base.json" "$W/indirect-input.jsonl" >"$W/indirect-result"
dotnet "$runner" "$D" "$r/XianJie.Korean.dll" "$r/XianJie.Korean" "$T/base.json" "$W/contract-input.jsonl" >"$W/contract-result"
XJ_WORK="$W" XJ_DATA="$D" python3 "$A/assemble.py" gen "$D" "$T"
dotnet "$runner" "$D" "$r/XianJie.Korean.dll" "$r/XianJie.Korean" "$T/base.json" "$W/assemble-input.jsonl" >"$W/assemble-result"
XJ_DATA="$D" XJ_BASE_MAP="$T/base.json" python3 "$A/score.py" "$v" "$W/out" "$W/$v"
