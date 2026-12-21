# 한자 잔여 감사

## v0.2.2 검사 기준

- `0db5dc3`부터 [제외와 미확인 경계](v022-exclusions.md)를 함께 확인한다. 입력의 `site`는 식 확장뿐 아니라 검증한 생성기 태그·실행 경로, `real2.py`의 명시적 경로, 실제 분기식으로 구성한 `runtime` 표본에도 부여한다. `covered`는 귀속된 입력 중 지정한 검사 경로에서 complete가 된 행이 해당 원문 분기를 충족한다는 뜻이다. 실제 Unity 호출·등록 및 모든 중간 문자열을 보증하지 않는다. `PanelFragments`는 등록 체인 및 허용된 IL 원문 읽기를 HookProbe가 확인한 경우에만 보고한다. 이전 수치나 과거의 비차단 승인은 현재 후보 판정 근거가 아니다.

- 아래 v0.2.1 수치 및 예외 승인은 이 후보에 적용하지 않는다. `audit.sh`가 대상 커밋의 HookProbe를 빌드해 UI 등록 근거를 `ui-bindings.json`에 기록한다. 검사기와 대상 커밋에 같은 스키마가 필요하다. 구 커밋은 해당 버전 검사기로 재현한다.
- `ui-sites.json`은 디컴파일 위치·원문 SHA-256별 필수 훅이며 공백으로 구분한 항목은 모두 필요하다. `assemble.py:ui_requirements`는 전체 지점→훅 조합에도 지문을 적용해 이미 등록된 다른 훅으로 옮겨도 차단한다. HookProbe가 CoreSites/WorldSites의 MethodDef와 IL에서 확인한 표시 호출 종류, 기타 등록 처리기와 필드 읽기를 검사한다. `assembly-sites.jsonl`은 생성 단계가 아니라 결과 채점 때 기록한다. `replayed`에는 지점·입력·처리 경로가 일치하고 출력이 complete인 경우만 포함한다. 미검토·지문 불일치·훅 누락·표시 분기 누락은 차단한다. 정적 연결과 렌더러 재생이며 실제 Unity 화면에 대한 증명은 아니다.
- f028d31의 지점 귀속 realm 1,621행은 ID·종류·이름이 필수다. 내장 1,610행은 설정 ID로 RealmRow, 자작 11행은 PersonalRows에 모의 JSONObject.str 행을 제공한 뒤 양쪽 모두 Skill로 읽는다. 실제 게시자 실행은 아니다. X:20542는 8500005, X:20575는 860001–860005의 1·5층이다. HookProbe는 Personal 관찰자 연결과 ID·원문·저장 교체 경계를 확인한다. 비귀속 구 회귀 308행의 직접 Realm 호출은 렌더러 검사일 뿐 covered 근거가 아니다.
- X:19568은 실제 비급 설명·경지로 RealmRow → RealmCodex → Skill, X:19670은 등록 후 CodexQuality. X:7565·21976은 ImmortalItems 등록 후 View, X:11107·11113·11117·11160은 완성된 GetDesc1 형식으로 표시 조건을 확인한다. 실기 및 잔여 범위는 HANDOFF.md 참조.
- X:5213–5219 및 24393–24399의 허용 범위는 본편 1–10 + 상계 201–203이다. 본편 21·22는 제외한다. 두 테이블에서 13개 주제를 읽고 7개 품계·효율과 조합한다. HookProbe는 게임 SiXuData.Init / LingGuangMag.ClickLingGuangCell의 ldstr를 확인하고 etc.txt의 중복 항목 양쪽과 실제 KoreanUIFixes.SiXuEffect.Rewrite를 적용한다. 사념·설명 접두사, 점 상승 접미사와 상계 두 글자 어간을 포함한다. EngTranslatorMod 전체 실행이 아닌 해당 피연산자 치환 재생이다. 예외 접두사 표본은 임의의 예외 본문이나 사용자 데이터를 수집하지 않는다.
- H:33915의 세 종류 및 H:6172의 세 전투 안내는 문자열 합성 밖의 표시 선택식도 포함한다. H:32486·32089·34019는 원문 조각이나 일반 panel/msg가 아니라 NPC 접두사를 보존한 완성 Row를 `PanelHooks.AbilityRow`로 재생한다. 신문 지면은 헤더와 본문 양쪽의 증거가 필요하다. X:19670은 툴팁이 아니라 도감의 두 PinJiData 읽기다. X:20915 손실은 현재값 < 최대값이며 두 압축값이 같을 때만 생성한다.

프로젝트 루트에서 `bash tools/audit-han/audit.sh <commit>`을 실행한다.
검사기는 **체크아웃된 tools**를, 검사 대상 DLL은 **지정 커밋**을 쓴다.
두 버전을 대조할 때는 같은 검사기·원본·캡처를 사용하고 각 작업 디렉터리의
`inputs.jsonl`, `indirect-input.jsonl`, `inventory.jsonl`, `indirect-review.jsonl`을 비교한다.
필수: XJ_QA(Managed 및 base.json), XJ_ASSETS(Unity 데이터 사본), TMPDIR.
XJ_DATA, UNITY_PYTHON(UnityPy), XJ_CAPTURE(캡처 및 screen-counts.tsv)도 지정할 수 있다.
로컬 원문, 작업 배치, ledger, 스크린샷과 보고서는 배포 금지.

- 기본 25,833행에서 합성식 402행을 뺀 25,431행, 완문 3,821행, 게임 간접 IL 참조 525곳, 기존 예외 168건의 소비처 판정까지 총 29,945건이다. 검토자 입력 1,577건은 완문에 포함한다. 서로 다른 호출 위치와
  컨텍스트를 보존하므로 고유 문구 수나 실화면 수가 아니다.
- 보존 토큰은 개수와 토큰 전체를 먼저 대조한 뒤 검증된 대화·NPC 3개 문맥에서만
  ImmortalAddress.Speech의 명칭 치환 후 한자를 센다. 토큰 외 한자, 토큰 변경,
  화면 대조 실패, 미검증 출처는 통과하지 않는다. 원본 입력을 바꾸지 않는다.
- pattern은 한 줄 안의 모든 인용부를 12로 이어 만든 부정확한 근사치다.
  예를 들어 UI 오브젝트명과 본문, 서로 배타적인 선택지, 날짜 포맷과 설명문을 합친다.
  부정확한 인용부 결합 자체는 번역으로 세지 않는다. 기존 예외 168건은 원래 식별자별로 반드시 집계한다.
  review.json의 synthetic 168건은 입력 SHA-256과 출처, 각 줄 SHA-256, 같은 DLL의 실제 리터럴을
  확인한다. consumer는 원래 식의 표시 용도(162) 또는 조건식·설정·내부키(6) 분류다.
  표시 162건은 원문 위치 169곳의 대표 완문을 contracts.jsonl과 contract-input.jsonl로 묶어 DLL 실행한다.
  하나라도 빠지거나 경로가 바뀌면 중단하며 미번역·혼합·예외 처리 시 실패한다. 같은 완문이 다른 근거를 검증하기도 한다.
  *.contracts.jsonl은 사이트별 결과, counts.contract는 168건의 최악 판정이다. 그 외 234개 보조 회귀의
  미번역·혼합도 실패다. DLC 전체 IL 위치·소비 경로와 완문 출처·컨텍스트·원문 해시가 바뀌면 실패한다.
- 간접 참조는 게임 DLL 해시, 메서드 전체 서명+IL 오프셋, 원문 SHA-256과
  디컴파일 근거를 묶는다. 소비처가 로그·경로 등 해당 사유와 일치하는지 확인한다.
  consumers.json은 리터럴 다음 호출을 분기·저장·종료 경계까지만 추적한다. 완전한 데이터 흐름
  분석이 아니다. 두 진단 예외와 버퍼·키 근거는 고정 빌드의 디컴파일 결과에 의존한다.
  InitAvatarBackpack @101은 Debug.LogError, @127은 실제 ID를 붙인 팝업으로 검사한다.
  기존 23건 외 실설정 완문은 XJ_DATA 옆 michangsheng-data/Res/Effect/json 원본도 필요하다.
  msg(팝업·확인창), story.choice(선택지), action-info(페이지 분리 전 안내문), panel(레이블),
  finished와 item-error를 구분한다. 수량·등급·시간 등은 표본 값이며 모든 조합을 열거하지 않는다.
  간접 진단 문자열을 위치 무관하게 허용하지 않는다.
  기존 비표시 근거는 e79b377과 동일하게 원문이 그대로 남은 경우 적용한다.
  결과는 *.counts.json, *.indirect.jsonl, *.residual.jsonl, indirect-pending.jsonl 참조.
- 성공은 정적 추출 및 DLL의 순수 번역 호출에 한정한다. UI 후크 실행, 문자열 조립 후
  모든 분기, 저장된 편지와 장비, 임의의 사용자명, 반사 호출, 그림 문자는 별도 검증한다.
- 전투 중 직접 작명은 한자 보존이 정답일 수 있으므로 행별 한자 수가 아니라 HookProbe에서
  ID·원명과 완성된 전투 로그를 대조한다. 본편 KoreanUIFixes.dll의 고정 SHA를 확인하고
  순수 AddTextPrefix만 호출한다. 애드온은 ShowScroll의 이름을 읽을 뿐 AddText를 패치하지 않는다.
- 회귀: `python3 -m unittest discover -s tools/audit-han -v`.

- `assemble.py` + `sitegen.py` (v0.2.1): 디컴파일 한자 문자열 조립식 426곳을 찾아 검토된 내부 키 7곳만 제외하고 **419곳 전부를 표시 의무**로 둔다(키워드 '실패' 분류 없음).
  각 표시 식은 리터럴/홀과 삼항 분기로 풀고, 홀은 대응하는 실제 설정 필드 풀에만 결박한다. `RealmArtInfo` 사이트(`item.IsTechnique`+`item.Name`, `captured.Name`/`captured.Description`, `领悟《item.Name》`)는 `XianTi.RealmTechniques.json`의 실제 공법/신통 이름·설명 풀에만 결박하며 제작 아이템 풀을 쓰지 않는다. 리터럴 문자열 주입, 범용 풀 대입, 입력 없는 사이트용 가짜 대표 입력은 없다. `Trail()` 구분자는 실제 코드와 같은 `'  ›  '`이며, 경매장 편지는 설정의 10개 경매 레코드(이름·일정·장소·담당 NPC·수수료*1000+`灵石`)를 짝지어 생성한다.
  - **커버리지:** covered는 해당 사이트에 귀속된 생성 입력 ≥1건 AND 원문 줄의 모든 리터럴 분기가 귀속 입력들에 모두 출현할 때만이다. 결박 근거가 없는 복합 식·난수/연산 식·사용자 작명/가문명·리스트 조립식은 uncovered로 남긴다. `assembly-sites.jsonl`에 site/status/digest/segments/generated_inputs/missing_literals/coverage를 기록하고, uncovered가 있으면 감사는 종료 코드 1로 실패한다(수치 보고). 현재 표시 419 = covered 323 + uncovered 96(입력 0 79 + 리터럴 분기 누락 17), partial 0, 내부 7. 144개 중 48개는 실제 설정 필드(기술·아이템 설명, 장/보상·발견지·조사기록, 제련로, 수련 기록, 전투 기록/수배열, 생산 라벨, 사망 표시, 지역 이름 등)에만 결박해 채웠고, 설정 필드가 아닌 런타임 계산·사용자 작명·조건 비교 리터럴 등은 uncovered로 남겼다.
  - `XJ_WORK=<W> XJ_DATA=<data> python3 tools/audit-han/assemble.py gen <data> <qa>`:
    `assemble-generated.jsonl`(큐레이션 패밀리 17,480 + 사이트 귀속 확장 6,572 = 24,052)·`assemble-meta.jsonl`(5번째 필드=귀속 site, real2 행은 6번째 필드=사용자명 슬롯, synthetic 회귀 행은 7번째 필드=`synthetic`)·`assemble-input.jsonl`·`assembly-sites.jsonl`을 만든다. `cover()`를 실제 호출하고 수치 슬롯은 설정/레벨표 수치와 万/亿/兆/京 단위 분기(1.2亿/1.5亿 등)를 포함한다.
  - 회귀 세트 23,510행 = `reviewer-17549.jsonl.gz`(17,549) + `reviewer-2903.jsonl.gz`(2,903) + `reviewer-17549/2903`의 리뷰어 확인 실패 `reviewer-verified.jsonl.gz`(1,007) + 리뷰어 소유 `real2.py`를 수정 없이 실행한 2,050행 + sitegen 가상 입력으로 분리한 synthetic 회귀 1행(`功法·鸿始·废丹（已领悟）`). 전체 입력 47,562행.
  - **synthetic-input 면제:** 명시적 사용자명 슬롯(meta 6번째 필드) 하나만 예외다. 그 슬롯을 제거한 출력에 한자가 남지 않고 나머지 표시가 번역된 경우에만 `synthetic-input`으로 분류한다. 문장 전체 면제나 게임 데이터 어휘 기반 면제는 없다. 별도로 7번째 필드가 `synthetic`인 회귀 행은 표시 의무가 아니므로 출력과 무관하게 `synthetic`으로 고정해 완료·미번역·실패 어디에도 세지 않는다. 2026-12-21 리뷰 수정(7f2d5d4) 최종: 입력 47,562 = complete 47,397 · mixed 6 · unchanged 149 · synthetic-input 9(전부 X:1641 天衍诀=사용자 작명 슬롯 9행) · synthetic 1(가상 입력 1행). real2 2,050 입력 중 비-사용자명 유출 0, 사용자명 슬롯 9, raw Han 출력 9.
  - **기존 검수 번역 보존:** 879a42a의 `DisplayPatterns.cs` 신규 수기 한국어 45개 패턴을 제거하고 기능/조회 조합만 남겼다. 578cfec 기준 DLL과 현 DLL을 47,561 입력에 각각 실행했을 때 **기준선에서 한자 없는 완료 출력이 바뀐 행은 0**이다(기존 검토 번역 보존 회귀). `ReviewedDisplay.cs`는 기존 검수 조각(카탈로그·작업배치·기본 사전)만 조합하며 새 한국어 문구를 쓰지 않고, 조각이 없으면 원문을 남겨 큐로 보낸다.
  - 잔여 원문 조각은 `.local/kopatch-queue/xianjie-v021-untranslated.jsonl`(원문·키·소비 경로·문맥·패밀리·SHA; 2026-12-21 rerun-next 반영 후 0건, 7f2d5d4 재감사 후 0건, 이전 262건은 기록), 용어 불일치는 `.local/kopatch-queue/xianjie-v021-repolish.jsonl`(rerun-next 반영 후 0건, 7f2d5d4 재감사 후 0건, 이전 71건은 기록)로 뽑는다. 감사 도구는 번역문을 직접 쓰지 않는다.
  - **KOPATCH 입력 준비 (통일 용어·템플릿·글리프):**
  - `localization/glossary.json` `terms`에 추가한 결정과 검수 빈도 근거:
    - `交付`: 물품 26 workbatch 행에서 `납품` 15(58%) > `보고` 4·`전달` 4·`납부` 1·`건네` 2, base `材料交付`도 `납품` → `"납품"`. 宗务·임무는 workbatch 8 + base 7행 합계에서 `보고` 7(47%) > `납품` 5·`제출` 1·`전달` 1·`완수` 1 → `"보고"`(`交付(宗务·임무)`).
    - `掌门`: workbatch 13/13 표기 행이 `장문`(0 `장문인`), base는 단독 `장문` 256행/281회 vs `장문인` 11행/12회 → `"장문"`.
    - `进阶`: workbatch 12/13 `진급`(0 `승급`), base 9행에도 `승급` 없음 → `"진급"`.
    - `晋升`: workbatch 13/13 `승급`, base 10/17 `승급`(0 `진급`), 합계 23행 `승급` → `"승급"`.
    - `升任`: 직위 임명 문맥 → `"승진"`; `提升为`: 물품 등급 상승 문맥(`XianTi.decompiled.cs:10000`, `DisplayPatterns.cs:235`) → `"상승"`(직위 `승진`과 분리). `交付宗务`=`"보고"`, `主线酬谢`=`"주선 보상"`, `诸宗共守`=`"제종 공수"`.
  - `kopatch_input.py`가 원본 큐를 건드리지 않고 `*.kopatch-input.jsonl`과 `xianjie-v021-kopatch-mapping.jsonl`을 만든다. `@` 슬롯은 순서대로 `{0}`, `{1}` … 템플릿으로 바꾸고 `raw_source`·원본 SHA-256·슬롯별 `raw_offset`/`placeholder` 매핑을 기록한다(현재 repolish의 `@进攻@，...` → `{0}进攻{1}，...`, 슬롯 2개).
  - KOPATCH GLYPH_UNSUPPORTED(`【】［］「」『』《》〈〉〔〕〖〗｜（）；`)는 번역할 세그먼트에서 제거하고, 글리프 앞뒤 문맥을 별도 세그먼트 행으로 분리한다. 매핑에는 `pieces`(텍스트/글리프 순서), `glyphs`(raw_offset), 세그먼트별 `template_source`와 슬롯을 기록해 글리프를 그대로 재삽입할 수 있게 한다. `apply_rerun_next.py`는 글리프 경계에서 생긴 `.；`/`。；` 중복 문장부호를 `. `로 정리하고, 중복 raw_id·workbatch key·entry/segment/result row_id·repolish key·label hash 덮어쓰기를 거부하며, glossary 용어 충돌을 파일 저장 전에 검사한다. `SYNTHETIC_REGRESSION` 가상 입력(`960cc3934cc03c85`)은 `SYNTHETIC_QUARANTINE`으로 명시 격리해 저장된 PASS 결과를 재적용해도 `KopatchLabels.Korean`에 쓰지 않고, 큐 행에 `quarantined`+`quarantine_reason=synthetic-input`을 표시하며 `rerun-next-quarantined.jsonl`에 기록한다. `assemble.py`는 synthetic 회귀 입력 해시가 라벨 사전에 있으면 `SYNTHETIC_LABEL_LEAK`로 감사를 실패시킨다. rerun-next 반영 후 잔여 untranslated 0건·repolish 0건(입력 0행)이고, 이전 262건→386행(72건 글리프 분리)·repolish 71건→71행 기록은 이전 라운드 근거다.
  - 회귀: `python3 -m unittest discover -s tools/audit-han -v` (18/18): 입력 없는 표시 사이트 uncovered/fail, `expand_site`의 `cover()`/수치 단위, `@`→`{n}` 템플릿 보존, 글리프 문맥 분리·매핑 `pieces` 순서, `RealmArtInfo` 실제 공법/신통 이름 결박, synthetic 회귀 격리, synthetic 라벨 사전 누출 검출, 저장된 PASS 결과 재적용 시 synthetic 격리, `apply_rerun_next` 중복 ID·glossary 선검사·문장부호 정리를 검증한다.
- **KOPATCH 2단계 결과 반영 (7f8d571 이후):** `apply_kopatch.py`가 원본 큐를 보존한 채 매핑의 `pieces`와 stage2 결과 세그먼트로 원문/번역을 재조립했다. stage2 PASS 248/252 원문(=372 PASS 세그먼트) 전건이 `stage2-assembled.jsonl`과 바이트 일치했고, 글리프(`｜`·`【】` 등) 재삽입 누락 0, 슬롯 `{n}`→`@` 역변환 왕복 검증 2(war-attack 격리 행)를 통과했다. stage1 PASS 81행 중 stage2 rereview와 겹치는 1행은 stage2로 대체해 **untranslated PASS 258행**(고유 해시 256 + 동일 원문 1건의 문맥별 번역 2개)을 추적 C# 해시 사전 `KopatchLabels.cs`와 `TranslationCatalog` 보조 조회(`__kopatch`, context fallback)로 반영했습니다. repolish 70 PASS 중 69행은 workbatch `ko`를 교체했고, 1행(`HeTi.us_116cf...`: `20千灵石`→`2만 영석` 수/단위 불일치)은 로컬 `check_pair`가 거부해 기존 검수 번역을 유지하며 `rerun-local-contract.jsonl`에 기록했습니다. stage2 quarantined 4행은 `rerun-4.jsonl`(사유 포함: U+FF1B, 시간 용어, thinking_exhausted+`{1}을` 슬롯 문법)로 분리했고, stage1 격리 1행(`功法·鸿始·废丹（已领悟）`, U+FF08/U+FF09)은 잔여 untranslated 큐에 남겼습니다.
  - 적용 후 감사: 입력 47,561 = **complete 47,392 · mixed 6 · unchanged 154 · synthetic 9**(이전 47,089/41/422/9). 생성 입력 실패는 295→5행으로 줄고 남은 5행은 모두 위 격리/미처리 사유(질리 행 2사이트 + 31b6 + 17c + 960cc)에 해당합니다. covered 323/uncovered 96 변동 없음. real2 비-사용자명 유출 0, 사용자명 슬롯 9. 잔여 큐 `untranslated` 262→4, `repolish` 71→11(용어 결정 반영 필터: faction 4·promotion 3·mainline reward 2·delivery 1·war 문법 1), `rerun-4.jsonl` 4, `rerun-local-contract.jsonl` 1.

- **KOPATCH rerun4 반영:** `apply_rerun4.py`가 CSV 따옴표·멀티라인을 올바로 읽어 rerun4 PASS 4원문(14세그먼트)을 매핑/원문에 맞춰 재조립했습니다. 191(`；` 포함 전각 글리프 분리)은 세그먼트 11개를 원문 순서대로 이어붙여 글리프(`【】`, `；`) 재삽입 누락 0을 확인하고, 230·231(太乙/混沌道祖 领域 설명)은 원문 개행까지 복원해 `KopatchLabels.Korean`에 3해시(256→259)로 추가했습니다. `rerun-4`의 repolish war-attack entry 1은 `DisplayPatterns` 패턴에 KOPATCH 공통 앞절 `{0}이 {1}을 공격, `을 적용하고 outcome별 기존 검수 꼬리는 유지했으며, `KoreanParticles` 헬퍼(한글 받침 `(code-AC00)%28`, 숫자 0/1/3/6/7/8 받침)로 `이/가`·`을/를`을 선택합니다(HookProbe에 순수 헬퍼·전투 4케이스 회귀 추가). war-attack synthetic repolish 항목은 코드 처리로 큐에서 제외했습니다. 글리프 분리기에는 `（）`·`；`를 추가해 stage1 격리 960cc(`功法·鸿始·废丹（已领悟）`)를 다음 KOPATCH용 세그먼트 2행으로 준비했습니다.
  - 적용 후 감사: **complete 47,396 · mixed 6 · unchanged 150 · synthetic 9**(직전 47,392/6/154/9); 생성 실패 5→**1행**(남은 1행은 960cc 1사이트), covered 323/uncovered 96 유지, real2 누수 0·사용자 슬롯 9. 잔여 큐 `untranslated` 4→**1**, `repolish` 11→**10**, `rerun-4.jsonl` 4건은 반영/코드 처리 완료(기록 보존), `rerun-local-contract.jsonl` 1, 새 `rerun-next.jsonl` **12건**(untranslated 1 + repolish 10 + local-contract 1)과 `remaining-actions.json` 생성. 잔여 12건은 전부 KOPATCH 재처리(960cc 전각 괄호 분리 후 재번역, delivery/faction/mainline/promotion 용어 재검토, local-contract 수/단위 보존 재시도)이며, 코드 처리 항목은 war-attack 1건뿐입니다.
- **KOPATCH rerun-next 반영 (6853c0c):** KOPATCH v3.2.4(Windows exe SHA-256 `f2ab5e9072b4b39e3e39e99a18988f2b8769c1074c9fb341e67dafdde8b7535a`, Linux `32cfe163447b642b1313a0b6e8a18d282e72e930f70a31f2d790245d4dd9b7bb`)로 5090 :8080 초벌(muse-glimmer-unc) → gemma4-31b-kopatch 검수 `translate --draft-split=on --polish --limit 40`을 2회 실행(1차 17행 17/17 PASS, 2차 용어 지정 3행 3/3 PASS, exit 5·실패 행 0). `apply_rerun_next.py`가 12원문/17세그먼트를 매핑 `pieces`로 재조립해 960cc 전각 괄호(`（）`) 1원문을 `KopatchLabels.Korean`에 추가(해시 259→260), 11개 repolish `ko`를 교체(delivery `수령, 종무 보고`, faction `제종 공수`, mainline `주선 보상`·끝 공백 보존, promotion `승진`/`올랐습니다`/`승진`, local-contract `20천영석`·`5천영석` 수/단위 보존)하고 `glossary.json` terms에 `交付宗务`·`主线酬谢`·`诸宗共守`·`升任`·`提升为`를 추가했다. `assemble.py` repolish 필터는 mainline/faction에서 목표 용어가 빠진 경우만 큐에 넣도록 정정했다.
  - 적용 후 감사(6853c0c): 입력 47,561 = **complete 47,397 · mixed 6 · unchanged 149 · synthetic 9**(직전 47,396/6/150/9); covered 323/uncovered 96 유지(감사 종료 코드 1은 기존 uncovered 96 때문), real2 누수 0·사용자 슬롯 9·raw Han 9. 잔여 큐 `untranslated` 1→**0**, `repolish` 10→**0**, 생성 실패 1→**0행**. 감사 패키지 DLL SHA-256 `839bf6fc02dd4d0c5f5f720fb58d4c222be4e48d3b5f389407c5b9d070f62658`.

- **리뷰 수정 반영 (7f2d5d4):** P1 960cc `功法·鸿始·废丹（已领悟）`는 `sitegen.py`가 제작 아이템 풀을 `RealmArtInfo.Name`에 결박해 만든 가상 입력이었다. `KopatchLabels.cs` 라벨 추가를 철회하고(해시 260→259), 이 입력은 `assemble.py`의 `SYNTHETIC_REGRESSION` 회귀 1행으로 분리해 출력과 무관하게 `synthetic`으로 고정한다(완료·미번역·실패 제외). `sitegen.py`는 `item.IsTechnique` 분기에서 `RealmTechniques.json`의 실제 공법/신통 이름 풀을 각각 결박하고, `item.Name`(领悟《》)·`captured.Name`/`captured.Description` 사이트도 실제 기술·신통 이름/설명 풀에만 결박한다. 14142(48행)·14148(28행)·19362(13행) 가상 입력이 실설정 입력으로 교체됐고 생성 실패 0·잔여 큐 0/0을 유지한다. `glossary.json` `提升为`=`승진`은 물품 등급 상승 문맥(XianTi.decompiled.cs:10000, DisplayPatterns.cs:235)에 맞게 `상승`으로 조정하고(`升任`=`승진` 직위 유지), workbatch ` 提升为`와 `rerun-next-applied.jsonl`도 동기화했다. `.；`가 남은 workbatch 4행(07 3·08 1)을 `. `로 정리하고 `apply_rerun_next.py`에 정리·가드·저장 전 glossary 검사를 추가했다. 7f2d5d4 감사: `audit.sh` 종료 1(uncovered 96 + 혼합 6·불변 149 = 155건 실패, `assemble.py:1086-1087,1130`), assemble 입력 47,562 = complete 47,397 · mixed 6 · unchanged 149 · synthetic-input 9 · synthetic 1, generated complete 24,052, regression 23,510, covered 323/uncovered 96, real2 누수 0·사용자 슬롯 9·raw Han 9, 총계 complete 75,293 · excluded 2,049. 감사 패키지 DLL SHA-256 `a800e4efa7d9c9782142cf239dae0a68167e70ce75cd2907922605254047a83a`, catalog `1374a68cd77bb14028a79b5aef363663b940e66430e0804e40d5af61fc738018`, templates `357cecfc2aabf47d2c8a2917a7466b0166b676939c3f97af3da9ecbfb02db21e`. Release net472 빌드(작업트리) 경고 0·오류 0, 작업트리 DLL SHA-256 `4ddb2a57af524b2b1bddada400d0c995ab129afcff3dd2018759bfffaa639f1b`; HookProbe 전체 PASS; `validate.py PASS CONTENT 6816 12412`; 감사 단위 16/16, Python 31/31. 이후 과거 절의 6853c0c 감사 수치는 960cc 가상 입력 1건을 완료로 센 수치였으므로 이 절을 현재 정본으로 둔다.
- **적용 단계 synthetic 격리·라벨 누출 검사 (5e7e417):** `apply_rerun_next.py`가 저장된 PASS 결과의 `960cc3934cc03c85`를 `quarantined`/`quarantine_reason=synthetic-input`으로 표시하고 `rerun-next-quarantined.jsonl`로 분리해 `KopatchLabels.Korean`에 넣지 않으며, `assemble.py`의 `SYNTHETIC_LABEL_LEAK` 검사가 라벨 사전 내 synthetic 해시를 거부한다. 감사 단위 18/18, `audit.sh 5e7e417` 종료 1(uncovered 96 + 혼합 6·불변 149 = 155건 실패, `assemble.py:1086-1087,1130`), `validate.py PASS CONTENT 6816 12412`, Python 단위 31/31, Release 경고·오류 0, HookProbe PASS.
