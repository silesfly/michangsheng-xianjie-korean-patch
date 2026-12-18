# 멱장생: 선계 한국어 애드온

**0.1.0 릴리스 후보(RC) · 미공개** — 《멱장생》(Steam `1189490`)의 선계 모드에 한국어 표시를 추가하는 BepInEx 플러그인이다. 기존 한글패치 사전·설정·세이브를 수정하지 않는다. 오프라인 검증을 통과한 카탈로그는 일반 6,545건과 템플릿 12,412건이다.

**NOT_RUN: in-game live test** — 실제 게임에서 설치·표시·호환성·제거를 확인하지 않았다. 카탈로그 조회 건수는 게임에서 번역되는 화면 수가 아니다. 첫 독립 검토의 수정 요청 8건을 반영했다. 재승인과 실게임 검증 전에는 공개하지 않는다. 아직 이 애드온의 Workshop ID나 구독 링크는 없다.

## 설치와 확인 (승인된 Windows 테스트 환경)

1. Windows x64, Unity 2018.4 계열 본편과 아래 네 항목을 준비한다. 구 고계경계확장과 선계를 함께 설치하지 않는다.

   | 필수 항목 | Steam Workshop ID |
   |---|---|
   | BepInEx WorkshopLoader 5.4.17 / 0Harmony 2.5.5.0 | [2824349934](https://steamcommunity.com/sharedfiles/filedetails/?id=2824349934) |
   | EN Translation [Final] | [2826780370](https://steamcommunity.com/sharedfiles/filedetails/?id=2826780370) |
   | 본편 한글패치 | [3827506524](https://steamcommunity.com/sharedfiles/filedetails/?id=3827506524) |
   | 선계 `standalone-integrated` | [3800759391](https://steamcommunity.com/sharedfiles/filedetails/?id=3800759391) |

2. 게임을 종료하고 복사 세이브를 준비한다. 검증된 `Workshop` 안의 **`plugins` 폴더 전체**를 빈 `<게임 루트>\本地Mod测试\XianJie.Korean\`에 넣는다. `Workshop`을 한 단계 더 중첩하거나 기존 구독 폴더에 덮어쓰지 않는다. 최종 구조는 다음과 같다.

   ```text
   XianJie.Korean/
   └── plugins/
       ├── XianJie.Korean.dll
       └── XianJie.Korean/
           ├── catalog.ko.json
           ├── templates.ko.json
           └── compatibility.json
   ```

3. Steam에서 실행한다. `steamapps\workshop\content\1189490\2824349934\BepInEx\LogOutput.log`의 **이번 실행 기록**에서 `Verified display hooks installed`를 확인한다. `Unsupported installation`이면 원래 UI를 유지한다. `Korean base not active`이면 기존 한국어 사전 조회가 꺼져 전승명·설명이 원문으로 남을 수 있다. 필수 구독과 [지원 지문](manifests/supported-versions.json)을 먼저 확인한다.
4. 제거 시험은 게임 종료 후 **이 애드온 폴더만** 로더의 검색 경로 밖으로 옮기고 재시작한다. 향후 구독판 전환 시에도 로컬판을 중복 로드하지 않는다.

### 지원 범위와 한계

- 선계 플러그인 버전 `1.50.3 / 2.58.2`와 CLR 어셈블리 버전 `1.49.2.0 / 2.57.1.0`을 구분한다. 매니페스트·선계 DLL과 본편 `Assembly-CSharp.dll`의 SHA-256·MVID, 대상 시그니처를 검사한다. 애드온 자체는 Next를 요구하지 않는다. EN의 Next 메타데이터가 구독 환경에 주는 영향은 미확인이다.
- 기존 한국어 경로와 공법·오도·신식 값을 확인한다. EN 0.5가 신식 키를 누락할 때만 설치본의 스캔 키로 보완한다. 공유 사전 병합이나 `Populate` 강제 호출은 하지 않는다.
- 대화와 선택지는 표시용 복사본을 사용하고 분기 키와 실행 동작을 보존한다. 화자 `ui_041`은 원문으로 NPC·초상화를 찾은 뒤 이름표에만 ‘심청화’로 표시한다. 정보창은 분할 전 번역하고 이미 나뉜 페이지를 재조회하지 않는다. 돌파 버튼은 오브젝트 이름 대신 라벨 값만 바꾼다.
- 전승·제작·성장·오도는 등록 결과에서 표시용 문자열과 ID만 색인한다. 툴팁·슬롯·도감·전투·돌파 등 지정한 UI에서 원문을 읽을 때만 조합식을 적용한다. 등록을 강제하거나 DB·저장 데이터에 번역을 쓰지 않는다. `Display index unavailable`이 기록되면 해당 경로의 등록 여부를 확인한다.
- 군선록은 원문 섹션 검색 후 본문을 처리한다. 세이브 **목록 조회**는 선계와 같은 `GetAvatarSaveData`의 후처리 순서를 검사하고 1~27단계의 경지 라벨만 바꾼다. 순서를 확인할 수 없으면 애드온 훅을 해제한다. 저장 쓰기 훅과 전역 UI 검색은 없다.
- DLL 표시 근거 목록은 오프라인 검수 자료다. 1,499개 `ldstr`을 일괄 패치하지 않는다. 설치된 표시 훅을 통과하지 않거나 동적으로 합쳐져 완전한 문구가 일치하지 않는 경우 원문이 남을 수 있다.

## 오프라인 빌드와 검증

Linux 저장소 루트에서 Bash, `uv` 오프라인 캐시(Python 3.14.8, [dnfile](https://github.com/malwarefrank/dnfile) 0.18.0/MIT), .NET SDK 8.0.428 및 로컬 NuGet `net472` 참조 팩 1.0.3을 사용했다. `XJ_DATA`에는 승인된 `raw_mod`(config·StoryPacks·embedded_resources·plugins·release-manifest.json), `raw_koreapatch`, `raw_bepinex`, `raw_xunity_en` 스냅샷이 필요하다. HookProbe에는 별도 본편 스냅샷의 `Assembly-CSharp.dll`도 필요하다. 라이브러리와 검사 입력은 로컬 참조만 하며 배포하지 않는다.

**Git 사본만으로는 RC를 재현할 수 없다.** 검수된 `localization/workbatches/*.json` 8개는 비공개 입력이다. `generate.py`는 일반 번역이 비어 있는 작업 배치를 만들므로 기존 배치를 대체하면 안 된다. 아래 명령은 새 임시 폴더에 생성하고, 비공개 원장·템플릿은 없을 때만 설치한다. 기존 파일과 다르면 검토가 필요하다.

```bash
set -euo pipefail
export XJ_DATA="${XJ_DATA:-$HOME/workspace/무협위키/.local/graph/michangsheng-xianjie-data}"
export XJ_GAME="${XJ_GAME:-$XJ_DATA/../michangsheng-data/raw/Managed/Assembly-CSharp.dll}"
test -f "$XJ_GAME"
export PYTHONDONTWRITEBYTECODE=1
export BUILD="$(mktemp -d "${TMPDIR:?}/xjko.XXXXXXXX")"
mkdir -p .local
if [[ ! -e .local/ledger.json ]]; then
  uv run --offline --with dnfile python tools/extract.py
fi
uv run --offline --with dnfile python tools/generate.py --out "$BUILD/regenerated"
for name in skeletons.local.json preview.local.json; do
  src="$BUILD/regenerated/templates/$name"
  dst="localization/templates/$name"
  if [[ ! -e "$dst" ]]; then cp --no-clobber "$src" "$dst"; fi
  cmp "$src" "$dst"
done
uv run --offline --with dnfile python tools/validate.py
```

기대값: **`PASS CONTENT 6545 12412`**. `--structural`은 작성 중 공란을 허용하므로 배포 판정에 쓰지 않는다.

```bash
dotnet build src/XianJie.Korean/XianJie.Korean.csproj -c Release \
  --artifacts-path "$BUILD/build" --no-incremental --disable-build-servers \
  -p:XjData="$XJ_DATA" -p:RestoreSources="$HOME/.nuget/packages" -v:q --nologo
export XJ_DLL="$BUILD/build/bin/XianJie.Korean/release/XianJie.Korean.dll"
uv run --offline --with dnfile python -m unittest discover -s tests -v
dotnet build tests/HookProbe/HookProbe.csproj -c Release \
  --artifacts-path "$BUILD/probe" --no-incremental --disable-build-servers \
  -p:XjData="$XJ_DATA" -p:RestoreSources="$HOME/.nuget/packages" -v:q --nologo
```

애드온은 `net472`용이다. 선계의 두 DLL은 `net48`을 선언하며 직접 API를 호출하지 않는다. 현 스냅샷은 UnityEngine.CoreModule.dll만 있어 형식 4개를 전달하는 빌드 전용 프로젝트를 사용했다. `XJ_GAME`은 검사할 본편 DLL 경로다. 일부 DLL만 있는 폴더를 `MANAGED`로 내보내지 않는다(MSBuild의 `Managed` 설정과 충돌). 실제 게임의 전체 참조가 있으면 첫 빌드에 `-p:Managed="/path/to/Managed"`를 지정해 별도 검증한다.

### 패키지와 실제 카탈로그 검사

`package.py`는 엄격 검증을 다시 실행하고 **새 폴더에만** 쓴다. RC 보관 위치는 `.local/release_staging/Workshop`이다. 재현 검사에서는 아래처럼 `$BUILD/Workshop`을 사용해 보관본을 보존한다. 처음 보관할 때만 `WORKSHOP`을 아직 없는 해당 경로로 지정한다.

```bash
export WORKSHOP="$BUILD/Workshop"
uv run --offline --with dnfile python tools/package.py --dll "$XJ_DLL" --out "$WORKSHOP"
PYTHONPATH=tools uv run --offline --with dnfile python -c '
import json
from extract import parse_base, DEFAULT_DATA
base, _ = parse_base(DEFAULT_DATA / "raw_koreapatch")
print(json.dumps({k: next(iter(v)) for k, v in base.items() if len(v) == 1}))
' | dotnet "$BUILD/probe/bin/HookProbe/release/HookProbe.dll" \
  "$XJ_DATA" "$WORKSHOP/plugins/XianJie.Korean.dll" "$BUILD/fixture" "$PWD"
(cd "$WORKSHOP" && sha256sum plugins/XianJie.Korean.dll plugins/XianJie.Korean/*.json)
```

검사 입력인 기존 사전의 단일 번역 키는 로컬 파이프로만 전달한다. 패키지에는 들어가지 않는다. 두 빌드 경고·오류 0, 단위 테스트 21/21, 별도 재빌드 4파일 바이트 일치를 확인했다. 파일별 크기와 SHA-256은 [인계 기록](HANDOFF.md) 참조.

- HookProbe: 직접 지정 시그니처 33종, 호출점 15곳, 등록 경로 10개, UI 메서드 21개·표시 읽기 47곳, 표시용 리터럴 1,377개·IL 위치 1,499곳을 검사했다.
- 합성 조회 8건과 **패키지 조회 18,957건**(동적 전개 4,136건 포함), 원본 등록 표본에서 만든 색인을 통한 템플릿 12,412건, 오도 효과 33건이 통과했다.
- 로컬 HarmonyX 정렬기에 역순으로 넣은 시험 패치가 선계 → 애드온 순으로 정렬됐다. 실제 게임에 패치를 설치하거나 세이브를 읽은 것은 아니다. 게임에서의 훅 적용·순서와 실제 표시 범위는 별도로 확인한다.

## 번역 데이터와 업데이트

- 활성 원문 23,153개 → 표시 후보 22,838개 → 기존 일치 제외 19,601개 + 기존 충돌 14개 = 검수 대상 19,615개. 기존 사전 합집합은 56,068개다. `.local/ledger.json`은 원문 해시·문맥·별칭·출처를 보존한다.
- 일반 7,203건 중 표시 번역 5,168건과 DLL 1,377건을 수록했다. 내부용 또는 표시 근거가 부족한 DLL 611건과 진단 후보 47건은 제외했다. 검증한 MVID·메서드 서명·IL 위치는 [제외 기준](localization/exclusions.json)의 `verifiedCallsites`에 원문 해시별로 기록한다. 배치의 `callsite`는 대표 위치다.
- [용어집](localization/glossary.json)의 충돌 14건은 전승명 7개, 효과 3개, 선택지 2개로 결정했다. 생애 기록 키 `渡劫飞升`과 장소 종류 비교값 `采集`은 배포하지 않는다. 이 판에 별도 문맥 분리는 없다. 향후 분리는 원장의 실제 별칭과 문맥을 확인한 뒤 검수한다.
- [규칙](localization/templates/rules.json)으로 수치 8,270건과 전승 조합식 4,142건(이름 2,069·설명 2,073)을 생성한다. 수치 골격은 전승 501·신통 413·공법 232개다. `@`는 숫자 슬롯이며 태그·링크 ID는 보호한다. 이름 6건은 본편 아이템 `sourceId`로 보정했다. 공개 규칙 v2는 원문 골격 대신 SHA-256 전체값을 키로 쓴다. 원문은 Git에 포함되지 않는 `skeletons.local.json`에서만 대조한다. 규칙 본문·비공개 원장·생성 초안의 정규화된 SHA-256 세 값이 모두 일치해야 검수 상태가 재현된다. 미리보기의 `reviewed`만으로는 승인되지 않는다. 규칙·원문·문맥이 바뀌면 별도 생성 후 다시 검수한다.

```bash
uv run --offline --with dnfile python tools/extract.py --candidate --data /path/to/new-snapshot --output "$BUILD/candidate.json"
uv run --offline --with dnfile python tools/compare.py .local/ledger.json "$BUILD/candidate.json" > "$BUILD/diff.json"
```

`unchanged`·`moved`만 유지 후보로 보고 `changed`는 재검수한다. `added`·`removed`·`collision`·`hook-drift`는 따로 검토한다. 지원 지문과 훅, 게임 시나리오를 재확인하기 전에는 새 버전을 지원하지 않는다.

## 출시 전 확인과 Workshop 업로드 절차 (미실행)

1. 독립 검토와 [권리 확인](LICENSE)을 마친다. MIT는 자체 코드와 소프트웨어 문서에 한정한다. 번역·원저작물은 별도 허가가 필요하다.
2. 승인된 격리 환경에서 기존 한패만, 선계 추가, 애드온 추가 순으로 비교한다. EN 초기화·Harmony 순서, 주선 분기와 전투, 지선 조사와 양쪽 결말, 슬롯 0~5·27단계, 군선록·경매·오도·기원, 재로드·재시작·제거 복원을 시험한다.
3. 공개 승인 후 검증된 `plugins/` 4파일을 별도 업로드 작업 폴더에 복사해 해시를 확인한다. 저장소·원장·원본 DLL/JSON·제3자 사전·스크립트·미디어를 넣지 않는다. 기존 모드의 `Mod.bin`, ID, 작성자, 이미지 경로를 복사하지 않는다.
4. 게임의 창작마당 업로드 화면에서 **새 애드온 항목**으로 해당 작업 폴더를 선택한다. 자체 제목·설명·허가된 미리보기, 필수 항목 4개와 공개 범위를 확인한다. 도구가 생성하는 게시 메타데이터는 RC 보관본과 분리한다. 발급받은 애드온 ID만 후속 업데이트에 사용한다. 구독본 설치와 로컬판 중복 여부를 재검증한다.

참조: [BepInEx 5](https://docs.bepinex.dev/articles/dev_guide/plugin_tutorial/2_plugin_start.html) · [HarmonyX](https://github.com/BepInEx/HarmonyX) · [Harmony transpiler](https://harmony.pardeike.net/articles/patching-transpiler.html).
