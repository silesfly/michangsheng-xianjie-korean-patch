# 멱장생: 선계 한국어 애드온

**v0.2.3 · 2026-12-22** — 《멱장생》(Steam `1189490`)의 선계 모드에 한국어 표시를 추가하는 BepInEx 플러그인이다. 애드온은 기존 한글패치 사전·설정·세이브에 번역을 쓰지 않는다. 오프라인 검증을 통과한 카탈로그는 일반 6,816건과 템플릿 12,412건이다.

- **Steam 창작마당**: [멱장생: 선계 (仙界) 한국어 패치 (`3858664520`)](https://steamcommunity.com/sharedfiles/filedetails/?id=3858664520) — 공개(`visibility=0`), AppID `1189490`, 태그 `plugin`
- **GitHub 저장소**: [silesfly/michangsheng-xianjie-korean-patch](https://github.com/silesfly/michangsheng-xianjie-korean-patch) (`v0.2.2`)

**Windows 실게임에서 설치·일부 화면·저장/로드·제거 후 재시작을 확인했다.** 카탈로그 조회 수는 번역된 화면 수가 아니다. 신규 구독·자동 선행 설치·구독본과 로컬판 중복 로드 검증 및 전체 진행(주선·지선 등) 검증은 미실행 상태다.

> **실행 전 게임을 종료하고 `MCSSave` 전체를 별도 위치에 백업한다.** 테스트는 복사본으로 진행한다. 애드온을 뺀 대조군에서도 본편이 불러오기만으로 NPC 외형·소지품 파일을 다시 썼다. 애드온 제거는 저장본을 이전 상태로 되돌리지 않는다.

## v0.2.3 · 소스 릴리스 (미배포)

한자로 남아 있던 상계 논도 주제(시간의 도·공간의 도·윤회의 도)와 논도 안내문, 임무 목록·진행 상황·추적창, 경계 창 안내문을 한국어로 표시합니다. 임무 제목은 새 임무 표시에 가리지 않도록 두 줄로 나누고, 추적창 제목은 화면 밖으로 잘리지 않게 줄였습니다. 기존 구독자는 같은 창작마당 항목을 업데이트해 주세요.

- 추적창 제목은 화면 오른쪽의 임무 두루마리 아이콘에 가리지 않도록 실제 보이는 폭(235)에 맞춰 줄이고, 넘치면 장 번호를 빼고 제목만 표시합니다. 의뢰·종문 제목도 이름만 남깁니다.

## v0.2.2 · 소스 릴리스

논도에서 얻는 오도 점수와 감오 설명, 상계 논도 내용을 한국어로 번역했습니다. 공법 진척도와 비급·아이템 설명에서 한국어 표시가 빠지던 부분을 보완하고, 일부 화면에서 글자가 칸 밖으로 넘치던 문제를 고쳤습니다. 기존 구독자는 같은 창작마당 항목을 업데이트해 주세요.

- 정정: v0.2.2에는 상계 논도 주제 세 개(시간의 도·공간의 도·윤회의 도), 임무 목록의 장 제목, 논도 안내문 일부에 한자가 남아 있었고, v0.2.3에서 수정했습니다.

## v0.2.1 · 이전 소스 릴리스

선계의 임무·대화·지역 메뉴와 군선록 등 동적 문구의 한국어 표시를 보완했습니다. 한자 감사에서 원문 그대로 남은 항목은 149건이며, 일부 혼합 문구와 미검증 화면에는 한자가 남을 수 있습니다. 기존 설치자는 같은 창작마당 항목을 업데이트하세요.

- 배포 폴더 7파일 9,788,830 B. DLL SHA-256 `bf2aad0d0e4e95f3c50568409aa0a9c1fc27adf21632a184f7d39ab9024b96b4`.
- Windows 실게임에서 메인 메뉴, 월드, 청람성, 객잔, 일지 진입과 표시 훅 설치를 확인했다. 전체 진행과 신규 구독 검증은 하지 않았다.

## v0.2.0 · 이전 소스 릴리스

일반 6,816건 + 템플릿 12,412건 = 19,228건. 09 후보 447건 중 비표시 176건, 수록 271건(복원 130·동적 141). v0.1.0의 6,545건 중 6,544건 동일, 08의 母만 암→암컷. 템플릿 바이트 동일.

- 선계가 등록한 임무의 주선 제목, 일반 NPC 8행과 요수 5행, 군선록 기사 19건을 표시 단계에서 처리한다. 종문 정보의 이름 두 곳은 조회하지 않는다. 군선록은 저장된 줄을 바꾸지 않고 `Press.Draw`에서 제목·본문을 다시 묶어 조회한 뒤 줄바꿈을 복원한다.
- [7파일 지문 및 회귀 근거](HANDOFF.md) · 9,617,800 B. 실제 Managed 168개 대조 후 독립 Release 빌드 2회에서 7파일이 일치했다. DLL SHA-256 `80c26073f15cb82dba89034a6dbba4edaf66d1f5bdf23249bc983a19e89f0040`.
- 5090 실게임 스모크 PASS(p7 저장 사본): 메인·슬롯·공법창, HUD 5종(태허수연·태허 법칙·비법기원·수위 은닉·개파전도), 대도본원, 신통 5단계 본문(`NativeSkillGrowth`), 비승 신화 임무·추적기(리터럴 `\n` 없음)를 확인했다. BepInEx·Unity 로그 오류·예외·애드온 경고는 0건이다. `powers.png`의 `만象图鉴` 탭과 `炼气期:`~`化神期:` 접두사는 본편 및 기존 한패(`3827506524`) 범위로, 선계 패치에서 수정하지 않는다. **NOT_RUN:** 영계·선계 씬 진입, 해당 NPC·표지판 및 지도 3종 실로드(`Unity LoadImage`), 신규 구독과 전체 진행.

## 설치와 확인 (v0.2.3)

1. Windows x64, Unity 2018.4 계열 본편과 아래 필수 의존성 4종을 준비한다. 구 고계경계확장과 선계를 함께 설치하지 않는다. **`Next`는 필요하지 않다.** (공개 페이지 필수 항목 검증 완료)

   | 필수 항목 | Steam Workshop ID |
   |---|---|
   | BepInEx WorkshopLoader 5.4.17 / 0Harmony 2.5.5.0 | [2824349934](https://steamcommunity.com/sharedfiles/filedetails/?id=2824349934) |
   | EN Translation [Final] | [2826780370](https://steamcommunity.com/sharedfiles/filedetails/?id=2826780370) |
   | 본편 한국어 패치 | [3827506524](https://steamcommunity.com/sharedfiles/filedetails/?id=3827506524) |
   | 선계 `standalone-integrated` (仙界) | [3800759391](https://steamcommunity.com/sharedfiles/filedetails/?id=3800759391) |

2. 게임을 종료하고 `MCSSave`를 백업한 뒤, 아래 두 방식 중 하나만 선택해 설치한다. **구독본과 로컬 테스트본을 동시에 두지 않는다.**
   - **Steam 창작마당 구독(권장)**: [멱장생: 선계 (仙界) 한국어 패치 (`3858664520`)](https://steamcommunity.com/sharedfiles/filedetails/?id=3858664520)를 구독한다. (신규 구독·자동 선행 설치·구독본과 로컬판 중복 로드는 아직 실게임 검증 미실행 상태다.)
   - **로컬 테스트 설치**: 검증된 `Workshop` 안의 **`plugins` 폴더 전체**를 빈 `<게임 루트>\本地Mod测试\XianJie.Korean\`에 넣는다. `Workshop`을 한 단계 더 중첩하거나 기존 구독 폴더에 덮어쓰지 않는다. 최종 구조는 다음과 같다.

   ```text
   XianJie.Korean/
   └── plugins/
       ├── XianJie.Korean.dll
       └── XianJie.Korean/
           ├── catalog.ko.json
           ├── templates.ko.json
           ├── compatibility.json
           └── assets/local-maps/  (PNG 3개)
   ```

3. Steam에서 실행한다. `steamapps\workshop\content\1189490\2824349934\BepInEx\LogOutput.log`의 **이번 실행 기록**에서 다음 두 줄과 `Chainloader startup complete`를 확인한다. 첫 줄의 괄호는 신식 확인 출처이며 아래는 실제 테스트 환경의 예다.

   ```text
   Korean base verified: 功法→공법, 悟道→오도, 神识→신식 (KoreanFixes_Scan.txt).
   Verified display hooks installed. No shared dictionary merge.
   ```

   `Unsupported installation`이면 원래 UI를 유지한다. `Korean base not active`이면 기존 한국어 사전 조회가 꺼져 전승명·설명이 원문으로 남을 수 있다. 필수 구독과 [지원 지문](manifests/supported-versions.json)을 먼저 확인한다.
4. 제거 시험은 게임 종료 후 **이 애드온 폴더만** 로더의 검색 경로 밖으로 옮기고 재시작한다. 향후 구독판 전환 시에도 로컬판을 중복 로드하지 않는다.

### 실게임에서 확인한 범위

- Steam 본편 `1.0.042`(빌드 `14198577`), 기존 네 구독, 로컬 애드온, 1280×720에서 시험했다. **배포판(`v0.1.0` / p7)**에서 이전 수동 저장의 복제본을 열었다. 저장·설정 화면의 ‘제목으로 돌아가기’가 한 줄로 들어가고, 창을 닫았다 다시 열어도 크기와 좌우 여백이 유지된다. 이 버튼의 한국어 라벨만 실행 중에 맞춘다. 기존 한패 파일과 번역 문구는 바꾸지 않는다.
- p7에서 수명 11.67억·신식 15.92만·수련 속도 4.35만/월을 확인했다. 대도본원은 선계 원래의 두 줄 표시를 유지한다. 긴 숫자는 작지만 이 해상도에서 좌우로 넘치지 않았다. 태허수연은 한 화면에 네 줄이 보이며 휠을 굴리면 마지막 여섯째 줄까지 볼 수 있다. 드래그 경계와 점수 상점의 쪽 이동·복귀는 p5에서 확인했다. 구매·도전은 실행하지 않았다.
- 이전 후보(p4)에서 기존 저장과 새 수동 저장을 모두 다시 열고, 혼돈도조 초기·대도본원·수위 단위, 시간·공간·윤회 오도 탭과 첫 노드의 설명·습득 조건, 법칙·수위 은닉 창을 확인했다. 새 캐릭터 생성·혼돈도조 선택·금단·화신 선택과 튜토리얼 전투 승리는 p3에서 확인했다. 전투 중 저장은 거부됐고 승리 후 중국어 업적 알림이 나타났다.
- p4의 6개 슬롯에 나누어 넣은 별도 복제본으로 1~27단계 **목록 표시**와 빈 슬롯을 확인했다. 모든 경지를 실제로 돌파하거나 각 복제본으로 플레이한 것은 아니다. p4 제거 후 재실행하자 본편 한패는 유지되고 선계 경지·HUD·던전이 원문으로 돌아왔다. p5~p7도 시험 후 제거했으나 제거 대조 실행을 반복하지는 않았다.

### 지원 범위와 한계

- 선계 플러그인 버전 `1.50.3 / 2.58.2`와 CLR 어셈블리 버전 `1.49.2.0 / 2.57.1.0`을 구분한다. 매니페스트·선계 DLL과 본편 `Assembly-CSharp.dll`의 SHA-256·MVID, 대상 시그니처를 검사한다. 애드온 자체는 Next를 요구하지 않는다. 기존 설치에서는 Next 없이 실행됐지만 EN의 Next 메타데이터가 신규 구독에 주는 영향은 미확인이다.
- 기존 한국어 경로와 공법·오도·신식 값을 확인한다. EN 0.5가 신식 키를 누락할 때만 설치본의 스캔 키로 보완한다. 공유 사전 병합이나 `Populate` 강제 호출은 하지 않는다.
- 대화와 선택지는 표시용 복사본을 사용하고 분기 키와 실행 동작을 보존한다. 화자 `ui_041`은 원문으로 NPC·초상화를 찾은 뒤 이름표에만 ‘심청화’로 표시한다. 정보창은 분할 전 번역하고 이미 나뉜 페이지를 재조회하지 않는다. 돌파 버튼은 오브젝트 이름 대신 라벨 값만 바꾼다.
- 전승·제작·성장·오도는 등록 결과에서 표시용 문자열과 ID만 색인한다. 툴팁·슬롯·도감·전투·돌파 등 지정한 UI에서 원문을 읽을 때만 조합식을 적용한다. 등록을 강제하거나 DB·저장 데이터에 번역을 쓰지 않는다. `Display index unavailable`이 기록되면 해당 경로의 등록 여부를 확인한다.
- 군선록은 원문 섹션 검색 후 본문을 처리한다. 세이브 **목록 조회**는 선계와 같은 `GetAvatarSaveData`의 후처리 순서를 검사하고 1~27단계의 경지 라벨만 바꾼다. 순서를 확인할 수 없으면 애드온 훅을 해제한다. 저장 쓰기 훅과 전역 UI 검색은 없다.
- DLL 표시 근거 목록은 오프라인 검수 자료다. v0.2.0 기준 1,770개 `ldstr`을 일괄 패치하지 않는다. 설치된 표시 훅을 통과하지 않거나 동적으로 합쳐져 완전한 문구가 일치하지 않는 경우 원문이 남을 수 있다.

## 오프라인 빌드와 검증 (v0.2.0)

Linux 저장소 루트에서 Bash, `uv` 오프라인 캐시(Python 3.14.8, [dnfile](https://github.com/malwarefrank/dnfile) 0.18.0/MIT), .NET SDK 8.0.428 및 로컬 NuGet `net472` 참조 팩 1.0.3을 사용했다. `XJ_DATA`에는 승인된 `raw_mod`(config·StoryPacks·embedded_resources·plugins·release-manifest.json), `raw_koreapatch`, `raw_bepinex`, `raw_xunity_en` 스냅샷이 필요하다. 실게임 후보를 재현하려면 같은 버전 본편의 `觅长生_Data/Managed` 전체 사본이 필요하다. 라이브러리와 검사 입력은 로컬 참조만 하며 배포하지 않는다.

`UnityEngine.dll` 전달 어셈블리는 `src/UnityEngine.Forwarder`가 빌드한다. 전체 Managed 사본이 없으면 `UnityEngine.dll` 참조만 이 빌드 산출물로 대체되고, `UnityEngine.CoreModule.dll`은 스냅샷의 `DumpedAssemblies/觅长生`을 쓴다. 실제 Managed 사본으로 빌드하면 전달 어셈블리는 만들지 않고 그 사본의 `UnityEngine.dll`을 쓴다. HookProbe는 `XJ_MANAGED` 폴더, `XJ_GAME` 파일이 있는 폴더, 스냅샷 순으로 Managed를 찾고, 그 폴더에 `UnityEngine.dll`이 없을 때만 빌드 산출물에서 찾으므로 `XJ_UNITY`를 지정할 필요가 없다. 훅 적중 진단은 `BepInEx/config/…`의 `Diagnostics.HookHits=true`일 때만 켜진다(기본 꺼짐, 추가 패치 없음).

**Git 사본만으로는 배포 패키지를 재현할 수 없다.** 검수된 `localization/workbatches/*.json` 9개는 비공개 입력이다. `generate.py`는 일반 번역이 비어 있는 작업 배치를 만들므로 기존 배치를 대체하면 안 된다. 아래 명령은 새 임시 폴더에 생성하고, 비공개 원장·템플릿은 없을 때만 설치한다. 기존 파일과 다르면 검토가 필요하다.

```bash
set -euo pipefail
export XJ_DATA="${XJ_DATA:-$HOME/workspace/무협위키/.local/graph/michangsheng-xianjie-data}"
export XJ_MANAGED="${XJ_MANAGED:?본편 Managed 전체 사본의 절대 경로를 지정하세요}"
export XJ_GAME="$XJ_MANAGED/Assembly-CSharp.dll"
for dll in Assembly-CSharp UnityEngine.CoreModule; do
  test -f "$XJ_MANAGED/$dll.dll"
done
# HookProbe는 XJ_MANAGED 폴더, XJ_GAME 파일이 있는 폴더, 스냅샷 순으로 Managed를 찾는다.
# 그 폴더에 UnityEngine.dll이 있으면 그것을, 없으면 빌드가 만든
# bin/UnityEngine.Forwarder/<config>/UnityEngine.dll을 스스로 찾으므로 XJ_UNITY는 필요 없다.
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

기대값: **`PASS CONTENT 6816 12412`**. `--structural`은 작성 중 공란을 허용하므로 배포 판정에 쓰지 않는다.

```bash
dotnet build src/XianJie.Korean/XianJie.Korean.csproj -c Release \
  --artifacts-path "$BUILD/build" --no-incremental --disable-build-servers \
  -p:XjData="$XJ_DATA" -p:Managed="$XJ_MANAGED" \
  -p:RestoreSources="$HOME/.nuget/packages" -v:q --nologo
export XJ_DLL="$BUILD/build/bin/XianJie.Korean/release/XianJie.Korean.dll"
uv run --offline --with dnfile python -m unittest discover -s tests -v
dotnet build tests/HookProbe/HookProbe.csproj -c Release \
  --artifacts-path "$BUILD/probe" --no-incremental --disable-build-servers \
  -p:XjData="$XJ_DATA" -p:RestoreSources="$HOME/.nuget/packages" -v:q --nologo
```

애드온은 `net472`용이다. 선계의 두 DLL은 `net48`을 선언하며 직접 API를 호출하지 않는다. 공개판 v0.1.0 최종 후보는 실제 Managed DLL 168개를 해시 대조한 뒤 `UnityEngine.dll`과 `UnityEngine.CoreModule.dll`을 직접 참조해 빌드했다. `UnityEngine.dll`이 없으면 프로젝트가 빌드 전용 형식 전달 프로젝트를 쓰므로 최종 후보 재현으로 간주하지 않는다.

### 패키지와 실제 카탈로그 검사

`package.py`는 엄격 검증을 다시 실행하고 **새 폴더에만** 쓴다. 로컬 패키지 보관 위치는 `.local/release_staging/Workshop`이다. 재현 검사에서는 아래처럼 `$BUILD/Workshop`을 사용해 보관본을 보존한다. 처음 보관할 때만 `WORKSHOP`을 아직 없는 해당 경로로 지정한다.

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
(cd "$WORKSHOP" && sha256sum plugins/XianJie.Korean.dll plugins/XianJie.Korean/*.json plugins/XianJie.Korean/assets/local-maps/*.png)
```

검사 입력인 기존 사전은 패키지에 들어가지 않는다. 로컬 Forwarder 빌드 2회 경고·오류 0, 단위 테스트 31/31, 7파일 바이트 일치. 4파일 외에 `plugins/XianJie.Korean/assets/local-maps/` 아래 RGB PNG 3개가 포함된다. 실제 Managed 168개를 사용한 두 빌드에서도 같은 패키지를 확인했다.

- HookProbe: 직접 지정 시그니처 65종, 호출점 검사 42건, 등록 경로 13개, UI 메서드 55개·표시 읽기 92곳, 패널 메서드 14개·표시 조각 36곳, 리터럴 1,648개·IL 위치 1,770곳. 09 배치 첫 소비 지점은 UI 호출 35개와 중간 소비 236개로 구분한다. 실제 화면 도달 개수가 아니다.
- 합성 조회 8건과 **패키지 조회 19,228건**(동적 전개 4,136건 포함), 원본 등록 표본에서 만든 색인을 통한 템플릿 12,412건, 오도 효과 33건이 통과했다.
- 로컬 HarmonyX 정렬기에 역순으로 넣은 시험 패치가 선계 → 애드온 순으로 정렬됐다. 공개판 v0.1.0은 게임 안에서 슬롯 후처리의 소유자·정렬 검사를 통과했고 실제 저장 목록에서도 번역을 확인했다.

## 번역 데이터와 업데이트

- 활성 원문 23,153개 → 표시 후보 22,838개. 기존 사전(합집합 56,068개) 미일치 19,601개 + 충돌 14개 + 기존 단일 번역이 있는 DLL 209개 = 원장 19,824개. 추출 후보에는 내부용도 포함된다.
- 템플릿 외 7,412건 중 일반 표시 번역 5,168건과 DLL 1,648건을 수록하고 기존 제외 420건과 비표시 176건을 뺐다. [제외 기준](localization/exclusions.json)의 `verifiedCallsites`, `uiCallsites`, `dynamicCallsites`에 MVID·메서드·IL 위치를 기록한다.
- [용어집](localization/glossary.json)의 충돌 14건은 전승명 7개, 효과 3개, 선택지 2개로 결정했다. 생애 기록 키 `渡劫飞升`과 장소 종류 비교값 `采集`은 배포하지 않는다. 이 판에 별도 문맥 분리는 없다. 향후 분리는 원장의 실제 별칭과 문맥을 확인한 뒤 검수한다.
- [규칙](localization/templates/rules.json)으로 수치 8,270건과 전승 조합식 4,142건(이름 2,069·설명 2,073)을 생성한다. 수치 골격은 전승 501·신통 413·공법 232개다. `@`는 숫자 슬롯이며 태그·링크 ID는 보호한다. 이름 6건은 본편 아이템 `sourceId`로 보정했다. 공개 규칙 v2는 원문 골격 대신 SHA-256 전체값을 키로 쓴다. 원문은 Git에 포함되지 않는 `skeletons.local.json`에서만 대조한다. 규칙 본문·비공개 원장·생성 초안의 정규화된 SHA-256 세 값이 모두 일치해야 검수 상태가 재현된다. 미리보기의 `reviewed`만으로는 승인되지 않는다. 규칙·원문·문맥이 바뀌면 별도 생성 후 다시 검수한다.

```bash
uv run --offline --with dnfile python tools/extract.py --candidate --data /path/to/new-snapshot --output "$BUILD/candidate.json"
uv run --offline --with dnfile python tools/compare.py .local/ledger.json "$BUILD/candidate.json" > "$BUILD/diff.json"
```

`unchanged`·`moved`만 유지 후보로 보고 `changed`는 재검수한다. `added`·`removed`·`collision`·`hook-drift`는 따로 검토한다. 지원 지문과 훅, 게임 시나리오를 재확인하기 전에는 새 버전을 지원하지 않는다.

## 공개 현황, 미검증 범위 및 향후 업데이트 절차

1. **최초 공개 (`v0.1.0`)**: 최종 독립 검토(APPROVE)와 [권리 확인](LICENSE)을 마친 뒤 `2026-12-19 14:18 KST`에 Steam 창작마당 ID [`3858664520`](https://steamcommunity.com/sharedfiles/filedetails/?id=3858664520)(제목: `멱장생: 선계 (仙界) 한국어 패치`, 공개 `visibility=0`, AppID `1189490`, 파일 크기 `4,292,022`B, 태그 `plugin`)으로 공식 공개했다. 공개 페이지의 필수 의존성 4종(`2824349934`, `2826780370`, `3827506524`, `3800759391`)과 `Next` 미포함을 확인했다. MIT 라이선스는 자체 코드와 소프트웨어 문서에 한정하며 번역·원저작물은 별도 권리 범위를 따른다.
2. **남은 미검증 범위 (`NOT_RUN`)**: 신규 구독·자동 선행 설치·구독본과 로컬판 중복 로드 검증, 1280×720 외 해상도·폰트, 본편 한패 단독 대조, 배포판 기준 캐릭터 생성·전투 재확인, 주선 분기·등선대, 전투 취소·도주·패배·재진입, 지선 조사와 양쪽 결말, 군선록·경매·오도 재개·기원, 설정 재로드는 아직 실게임에서 검증하지 않았다.
3. **향후 업데이트 유의**: 수정·갱신 시 **새 창작마당 항목을 생성하지 않는다.** 반드시 발급된 ID `3858664520`과 비공개 보관 중인 `Mod.bin`(Git 미포함, 계정·경로 정보 포함 가능)만 사용해 기존 항목을 업데이트한다.
4. **패키지 구성**: v0.1.0은 4파일, v0.2.0은 지도 3개를 포함해 7파일이다. 실제 Managed 빌드와 일부 화면을 확인했다. 원장·원본 DLL/JSON·제3자 사전·스크립트·기타 미디어는 포함하지 않는다.

참조: [BepInEx 5](https://docs.bepinex.dev/articles/dev_guide/plugin_tutorial/2_plugin_start.html) · [HarmonyX](https://github.com/BepInEx/HarmonyX) · [Harmony transpiler](https://harmony.pardeike.net/articles/patching-transpiler.html).
