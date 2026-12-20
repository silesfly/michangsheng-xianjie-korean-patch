set -eu
cd "$(dirname "$0")/../.."
D=${XJ_DATA:-$HOME/workspace/무협위키/.local/graph/michangsheng-xianjie-data}
T=${XJ_QA:?Managed and base.json directory required}
W=${XJ_WORK:?}
v=$(git rev-parse --verify "$1^{commit}")
r=$W/$v
mkdir "$r"
git archive "$v" src tools tests localization assets manifests |tar -xC "$r"
mkdir "$r/.local"
cp .local/dll-audit.json "$r/.local/"
cp -r localization/workbatches "$r/localization/"
cp .local/ledger.json "$r/.local/"
cp localization/templates/*.local.json "$r/localization/templates/"
cd "$r"
export XJ_DATA="$D" PYTHONDONTWRITEBYTECODE=1
dotnet build src/XianJie.Korean/XianJie.Korean.csproj -c Release --artifacts-path "$r/build" -p:XjData="$D" -p:Managed="$T/Managed" -p:RestoreSources="$HOME/.nuget/packages" -v:q
dll="$r/build/bin/XianJie.Korean/release/XianJie.Korean.dll"
uv run --offline --with dnfile python tools/package.py --dll "$dll" --out "$r/pkg"
sha256sum "$dll"
