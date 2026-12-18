# 인계 — 선계 한국어 애드온

## RA19FDC2A · 2026-12-19 · 0.1.0 릴리스 후보 (현재)

**독립 검토 `REQUEST_CHANGES` 8건 반영. 재검토·공개 승인 대기.** 위치는 `.local/release_staging/Workshop/`이다. 첫 커밋 전 `main`에서 작업했다. Git 스테이징·커밋·푸시, 위키 푸시, Workshop 업로드, Windows 원격 쓰기, 원본 변경 없음. 아래 이전 단계의 수치·미실행 목록은 당시 기록이다. 현재 절차는 [README](README.md)를 따른다.

### 산출물

| `Workshop/` 아래 파일 | 바이트 | SHA-256 |
|---|---:|---|
| `plugins/XianJie.Korean.dll` | 54,272 | `bb90b4a6893a4d18374edb04dea346d4ffbf1954830816be7c5d5de0644f6ddd` |
| `plugins/XianJie.Korean/catalog.ko.json` | 1,425,108 | `3a53fdf21d31d59bb9efee48556bd811293977185269abf498b5c7d1ee049f0f` |
| `plugins/XianJie.Korean/templates.ko.json` | 2,787,755 | `357cecfc2aabf47d2c8a2917a7466b0166b676939c3f97af3da9ecbfb02db21e` |
| `plugins/XianJie.Korean/compatibility.json` | 1,273 | `30d4baef27f0209913c8c9503751acafcb867fc1e999eabb51a4ea25ff05a1d8` |

- 총 **4파일 · 4,268,408바이트**. `check_tree`, 파일명·필드 허용 목록, 링크 없음, 원장·검수 배치 대비 JSON 내용, 자체 DLL 일치 확인. Git `check-ignore -v` 확인: `.gitignore:2` 원장·감사 자료·RC 4파일, `:3` 검수 배치 8개, `:4` 생성 템플릿 2개. 이 자료는 Git 복제본에 없다. 원문·비공개 자료를 강제로 추가하지 않는다.
- 검수 대상 19,615건 중 18,957건을 수록했다. 일반 카탈로그 6,545 = 비DLL 5,168 + DLL 1,377. DLL 일반 후보 1,988개에 대해 디컴파일된 Core/HeTi C#과 IL의 원문 해시·MVID·타입·전체 메서드 서명·오프셋을 대조했다. 총 IL 참조 2,227곳 중 표시 근거로 1,499곳 등록. 내부용·표시 근거 불충분 611건은 번역을 비우고 `excluded`, 진단 후보 47건은 기존 제외 유지. `.local/dll-audit.json`은 비배포 추적 자료로, 사전 번역과 모든 후보 참조를 표시 허용 목록으로 간주하지 않는다.
- 기존 한패 충돌 14개: `legacy.base` 7개·효과 3개·버튼 2개(`前往` 이동하기, `进入` 진입하기)를 채택했다. `XianTi.HeTi.decompiled.cs:13200,25937`의 선택지 경로만 해당한다. `XianTi.decompiled.cs:5975,23149`의 `RecordShengPing` 인수 `渡劫飞升`과 `XianTi.HeTi.decompiled.cs:21771`의 `Kind` 비교값 `采集`은 제외했다. 원장의 추가 문맥 행은 필요하지 않아 0건이다.
- 템플릿 12,412 = 수치 8,270 + 전승 이름 2,069 + 설명 2,073. 수치 규칙 1,143개가 계열별 골격 1,146개를 처리한다. 숫자·부호·단위·태그·자리표시자·조합 의존성을 검사하고 배포용 한자·가나 잔류 0(보호 변수 제외)을 확인했다.

### 검토 요청별 조치

1. **화자** — HeTi 35983의 `ui_041`은 원문 `沈青禾`로 유지한다. `StoryHooks.cs:45–49,87–109`에서 NPC와 초상화 판별 후 HeTi 13297의 이름표 입력만 ‘심청화’로 처리한다. 플레이어 이름은 대상이 아니다.
2. **버튼** — Core 17734–17765에서 같은 값이 버튼 오브젝트 이름과 표시 라벨에 쓰인다. `PresentationHooks.cs:80,114`의 라벨 텍스트만 번역한다.
3. **등록 경로** — `RegistrationHooks.cs:19–121`이 원본 등록 시점과 표시 읽기를 연결한다. `RegisteredText.cs`는 등록된 문자열과 ID만 색인하고 `TranslationCatalog.Registered`는 검토된 도메인의 완전 일치만 사용한다. HP 치환 전후, 사용자 지정 이름, 오도 수식과 원본 불변을 검사했다. 등록을 강제하거나 DB·원본 결과를 한국어로 덮어쓰지 않는다.
4. **페이지** — HeTi 13021–13049, 13208–13233에 맞춰 `ShowInformation` 진입 시 제목·본문을 번역한다. 분할기 훅을 제거하고 `ShowSequence(information: true)`는 건너뛴다. 일반 대사는 분할 전 복사본만 번역한다.
5. **슬롯** — Core 15052–15068과 본편 `YSNewSaveSystem.cs:519`의 동일 원본 메서드에 `after=local.michangsheng.xianti`를 지정했다. `PresentationHooks.cs:56–65`는 소유자·메서드와 실제 정렬된 후처리 목록을 검사한다. `SaveDisplayHooks.cs:16–52`는 비어 있지 않은 슬롯의 원본 1~27단계 라벨만 바꾼다.
6. **승인** — `tools/generate.py:76–88,164–168`의 규칙·원장·초안 지문을 모두 요구한다. `tools/validate.py:153–158`에서 상태를 포함한 완전 일치로 변경했다. 지문 하나씩 누락, 원장 출처 변경, 조합 규칙 변경 시 기존 검수 승계를 차단하는 회귀 검사를 추가했다.
7. **공개 경계** — 규칙 v2의 수치 키는 원문 골격 대신 SHA-256 64자리다. 실제 원문을 담은 이전 규칙과 비공개 대조표는 Git에서 제외했다.
8. **조사** — 수치 규칙 2개에서 ‘흡수량가’를 ‘흡수량이’로 수정했다. 이전 전체 생성본 대비 문장 10건만 바뀌고 다른 내용과 승인 대상은 같았다.

### 실행 결과

- `uv run --offline --with dnfile python tools/validate.py` → **PASS CONTENT 6545 12412**. Python 3.14.8 / dnfile 0.18.0. `XJ_DLL`을 지정해 단위 테스트 21/21 통과. SDK 8.0.428, `net472` Release 및 `net8.0` HookProbe 모두 경고 0·오류 0. 빌드 파일은 `$TMPDIR`에만 생성했다.
- `tests/HookProbe/Program.cs:29–184,186–323`: 직접 지정 시그니처 33종·호출점 15곳·등록 10경로, UI 21개 메서드·표시 읽기 47곳, 합성 조회 8건, 표시 IL 1,499곳 확인. RC DLL과 두 JSON으로 18,957건 조회 및 4,136건 동적 전개 확인(이름 6개는 고정 보정). 본편 사전의 단일값만 표준 입력으로 공급했다. 원본 JSON 표에서 만든 표시 색인으로 템플릿 12,412건과 오도 효과 33건을 확인했다. 고정 HarmonyX 정렬기에 역순의 시험 패치를 공급해 선계 → 애드온 순서를 확인했다. 게임이나 모드 초기화·실제 패치 설치 결과가 아니다.
- 별도 `$TMPDIR` 경로로 재빌드·재패키징했다. 새 출력 4파일 모두 보관본과 `cmp` 일치. `git status -sb --untracked-files=all`: 첫 커밋 전 `main`, 비무시 파일 31개 전부 `??`. `git diff --check` 및 `git diff --cached --check` 대상 없음.
- Duplication Guard: `NO_NEW_DUPLICATION`(신규 중복 후보 0). 이번 검사 결과·빌드/테스트 로그·Git 상태와 무시 확인은 `.local/rc-evidence/review-fixes/`에 있다. 이전 RC와 원문 키가 들어 있던 이전 규칙·생성본은 그 아래 `previous-workshop/`, `previous-templates/`에 따로 보존했다. 이 폴더는 배포 대상이 아니다.
- **NOT_RUN: in-game live test**. Windows 게임과 실제 전체 Managed 빌드, 원본·애드온 비교, EN·한패·Harmony 순서, UI 누락, 주선·지선·경매·군선록·오도·기원, 슬롯·재로드·제거 등 계약 A7의 11개 실게임 시나리오는 승인된 복사 환경에서 별도로 확인한다. 독립 비작성자의 재승인과 배포 권리 확인, 공개 승인 전에는 배포하지 않는다. 신규 Workshop ID 미발급.

### 재현용 입력 지문 (SHA-256)

- `localization/templates/rules.json`: `a585ad0d8c781a75d1f097c4b154764c0e65e18593c86d2c3223f0dab54b8620`
- 규칙 본문 `reviewedRulesSha256`: `5e1881e0c93a6af7c2d593ed989cb766bdab4003496daa6638a3a8e501f59f62`
- 정규화 원장 `reviewedSourcesSha256`: `528213542b5ad8f2efd8020f7fabd8d7f8fa270921e9fa08696c77fbb1b2a93a`
- 검수 전 정규화 초안 `reviewedDraftSha256`: `cbc8b6f450c13969517c6f731c31db45bcf6654842579b44ce46e62ef9ed15bf`
- `localization/templates/skeletons.local.json`: `2f9aa60f68161138e4b0088cc826286cc10f16ee3120a0a52b93196c5444f375`
- `localization/templates/preview.local.json`: `f96dca2aff295f44ef90a1977970e795afd0a682b62c90a79f6e764a907513ec`
- `localization/exclusions.json`: `ec859504ef30225a2dba662fb6d52e61b7776e8d25f8a69ec12a45d38aff50a4`
- `.local/dll-audit.json`: `465ee3e49b109ceec8e5fec495903d3150b1df9e12d9eedb39b7cac5874189ab`
- `localization/workbatches/01_realms_ui_upperdao.json`: `6c186604ce00f71e5bd4f7443a0e2befbfadf837aefd92fd02aac03ade1d9fda`
- `localization/workbatches/08_dll_ui_misc.json`: `6ec2e423bec7042a40c6c20ffde7ce3f8f530c986cab766e344dbcfbfc041e2a`
- `tools/generate.py`: `8ad6abf9bf77f19afa927b560f010a724a24d80e18a2d18e2fe10a039726b733`
- `tools/validate.py`: `b5fb1ab899dfa719eaa65bd9229caa7f06dfc87908aa8ce2e206907f427aedaa`
- `tests/HookProbe/Program.cs`: `be18ab54143aae45ca2c058d9836e3d865e462ba70e6bc05a97d508e993f2694`
- `manifests/supported-versions.json`: `3cc6195b38e4f37cd4231cdf8be7ef12f7b1e4a4292e390f78d3d1f39aa85140`
- 본편 `Assembly-CSharp.dll`: `b21484ea3764de825dcdc2cac27d72246d625a189b139137656bd4642cad36af` · MVID `8e743e72-3fa9-4e41-a334-f42d8cff4e75`. 원장·용어집 파일 지문은 이전 단계와 동일하다.

### 현재 코드·문서 대조

- **RESOLVED** 이전 RC의 README ‘지원 범위와 한계’·‘번역 데이터와 업데이트’와 계약 A4–5(325–369, 430–450, 464–486행)가 요구하는 원문 유지·등록 경로·후처리 순서·재현 승인 조건에 기존 구현이 미치지 못했다. 위 1–7번 원본·구현 위치대로 고치고 코드와 README·CHANGELOG·산출물 지문을 갱신했다. 정렬 검사와 실게임 검증은 구분한다.
- **RESOLVED** 이전 README ‘오프라인 재현’·‘플러그인 빌드 및 검사’ 및 CHANGELOG `0.1.0-dev`의 수치 492건·나머지 미작성·합성 검사만 가능하다는 내용은 현재 `rules.json`, `generate.py:149–157`, `tests/HookProbe/Program.cs:113–165` 및 실행값과 달랐다. RC 문서로 교체했다. `generate.py:161–180`이 기존 검수 배치 덮어쓰기를 거부하므로 재현 경로도 새 폴더로 정정했다.
- **PENDING** 계약 A5-5(454–462행)·A5-7(502–513행)의 동적 표시 문장 처리와 `PresentationHooks.Install`, `StoryHooks.Sequence`, `TemplateFormatter.Lines`, `TranslationCatalog.Translate`, `RegisteredText.View`, `SaveDisplayHooks.JournalBody` 대조: 현재는 지정한 훅에서 완전 일치·줄 단위 조회 및 일부 특수 처리만 한다. `verifiedCallsites`는 검수 근거이지 IL 일괄 치환 목록이 아니다. `Press.Sections` 등은 원문으로 두며 표시용 라벨과 본문만 처리한다. 동적으로 합쳐진 문장이나 훅 밖 UI의 미번역 가능성을 명시했다. 실제 표시 범위는 독립 검토·게임 시험 후 별도 보완한다.
- 이전 단계의 버전·신식 대조는 **RESOLVED** 유지. 전체 Managed, 원본 안내서 차이 및 EN의 Next 메타데이터 영향은 아래 근거대로 **PENDING**이다.

---

## RA19FDC2A · 2026-12-18 · Phase 0–1 (이전 기록)

새 저장소 main(최초 커밋 전), 로컬 구현만 완료. 커밋·푸시·릴리스·5090 쓰기·원본 변경 없음. 위키는 이 작업의 푸시 금지에 따라 동기화하지 않았다. 다음 작업은 아래 8개 배치와 미완 수치 골격의 번역·검수다. 비배포 로컬 데이터는 .gitignore에 있으므로 작업 위치를 바꾸면 README 순서대로 다시 생성한다.

- 고정 입력: 계약 A §§1–7, 게임 1189490, Workshop 3800759391, 위키 origin/main 5109c4efa8cb1ff13bfa02ce2bbf4780cb09a24e. 새 프로젝트의 선행 Duplication Guard 0파일·0후보. 참조 라이브러리는 로컬 설치본을 사용했다. 구현 예상 Python 5개·플러그인 6개·통합 테스트에 더해 빌드 전용 형식 전달 및 메타데이터 검사 프로젝트를 추가했다.
- 로컬 결과: 기존 사전 56,068개. 활성 23,153 → 표시 후보 22,838. 신규 19,601 + 기존 충돌 14 = 검수 19,615. A1-5 후보 12,412 / 한자 278,391자. 조합식 4,142, 수치 29종/492개 유효 초안, 나머지 수치 7,778개 미작성. 전체 번역 완료로 간주하지 않는다.
- 실행 PASS: Python 3.14.4 재추출 동일성 및 생성 반복, unittest 18/18, validate --structural, SDK 8.0.428 net472 Release 빌드(경고 0·오류 0), HookProbe 시그니처 28종·호출점 10·순수 카탈로그 8개, 합성 표본+자체 DLL 4파일 패키지. 미완 원장으로 package CLI를 호출해 최초 공란에서 거부 및 미생성 확인.
- NOT_RUN: Windows 실게임·Harmony 패치 적용/순서 및 UI, 원본 전체 Managed로 재빌드, 단계·슬롯·고유 이벤트 회귀, 실번역 배포물 생성 및 업로드, 독립 검토. 승인된 복사 환경에서 계약 A7의 11개 시나리오를 실행해야 한다.

### 일반 작업 배치

| localization/workbatches/ | 항목 | 한자 | 전체 문자 |
|---|---:|---:|---:|
| 01_realms_ui_upperdao.json | 873 | 11,991 | 15,537 |
| 02_world_maps_sects.json | 1,479 | 20,817 | 23,145 |
| 03_items_alchemy_craft.json | 680 | 15,882 | 25,142 |
| 04_npcs_residents.json | 853 | 19,702 | 22,480 |
| 05_mainline_spirit.json | 670 | 11,218 | 12,664 |
| 06_mainline_immortal.json | 626 | 10,957 | 12,463 |
| 07_sideline_storypacks.json | 522 | 15,429 | 17,277 |
| 08_dll_ui_misc.json | 1,500 | 17,582 | 21,208 |
| 합계 | 7,203 | 123,578 | 149,916 |

필드 key/source_sha256/context/zh/tokens는 변경하지 않는다. 진단 후보 47개는 표시 근거 확인 전 제외한다. 나머지 DLL 리터럴도 A5-5의 표시 호출점 검증 없이는 배포하지 않는다. 수정한 배치를 재생성으로 덮어쓰지 않는다.

### 지문 (SHA-256)

- 지원 버전 JSON: aaec9908b3e13bf683e1bd86e283ee621cc3a990083f6a945226184425649c06
- 용어집: 60a11ba1ce8ed8fc4a8a86f185b460195b9c7bcd8559cb17d978a7bea4856d47
- 비배포 추출 원장: 6acb36f9b814dc0bd269d00fc4e38e144c9f0910685a53ca7f7b161a0489ff7a
- 생성 미리보기: 48b25a31b4c053055e734526ab3419f90e83826d819d70149ffa5063cac48d2d
- 검증한 XianJie.Korean.dll: ee23f0c8acf2e69697557da01209ccf11138e75341ba59a7ec320c68e06a5026 (임시 빌드, 재생성은 README)

### 코드·문서 대조

- **RESOLVED** 계약 A3(207–215행)의 버전 기준과 raw_mod/plugins/XianTi*.dll CLR 메타데이터: BepInPlugin 1.50.3/2.58.2(Core 27076, HeTi 4344)와 AssemblyVersion 1.49.2.0/2.57.1.0을 분리해서 검사한다. 원본 TargetFramework는 net48, 애드온은 net472이며 원본 API 직접 링크 없이 메타데이터로 제한한다.
- **RESOLVED** 계약 A3 243–274행의 TextAssetDict 신식 기준과 EngTranslatorMod.decompiled.cs 252–290행: FileToDictionary의 pattern12가 神识을 거른다. 두 라이브 키 일치 후 신식이 누락될 때만 설치본 KoreanFixes_Scan.txt:2223으로 확인하며 상충하면 차단한다. 기존 KoreanAddon.decompiled.cs 69–73행의 정적 Populate 검색은 EN 362행의 인스턴스 메서드와 다르므로 강제 실행하지 않는다.
- **PENDING** 계약 A3 207–215행 전체 Managed 검증: raw_bepinex/BepInEx/DumpedAssemblies/觅长生에는 CoreModule만 있다. 실제 CoreModule을 대상으로 TypeForwardedTo 파사드를 빌드 전용으로 사용했다. 실제 게임 Managed와 실행은 미검증이다.
- **PENDING** 계약 1399–1401행의 원본 안내서와 실제 기술 지급·화로 메뉴·EN Next 요구 여부: 기존 차단 사항 유지. 주선 실행은 HeTi 29794–29826, 30026–30061, 35201–35229의 현행 JSON 4개로 고정했다.
