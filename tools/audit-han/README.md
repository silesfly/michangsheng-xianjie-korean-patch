# 한자 잔여 감사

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

- `assemble.py` + `sitegen.py` (v0.2.1 신규): 디컴파일 소스의 한자 문자열 조립식 426곳을
  찾아 검토된 내부 키 7곳만 제외하고 **419곳 전부를 표시 의무**로 둔다(이전 키워드 '진단'
  17곳은 사용자 표시 오류문·정상 표시식이므로 표시로 재분류; '失败' 키워드 분류 없음).
  키워드·legacy 재고 매칭은 쓰지 않는다. `sitegen.py`가 각 표시 조립식의 식을 리터럴/홀과
  삼항 분기로 펼치고, 게임 JSON/테이블의 실제 값 풀(수치 풀은 설정·레벨표의 실제 수치를
  `compact()`의 万亿兆京 단위로 포맷; 1.2亿/1.5亿 같은 단위 분기 포함)을 `cover()`로 조합해
  그 조립식에 귀속된 입력을 만든다.
  - **covered 판정:** 그 조립식에 귀속된 생성 입력이 1건 이상 있고, 원문 줄의 모든 리터럴
    분기(문자열 리터럴을 보간/개행에서 나눈 한자 조각)가 귀속 입력들에 모두 나타날 때만
    covered다. 아니면 `partial`(입력은 있으나 누락 리터럴) 또는 `uncovered`(귀속 입력 0)로
    `assembly-sites.jsonl`에 숫자 그대로 기록하고 감사는 실패한다.
  - `XJ_WORK=<W> python3 tools/audit-han/assemble.py gen <XJ_DATA> <XJ_QA>`:
    `assemble-generated.jsonl`·`assemble-meta.jsonl`(5번째 필드=귀속 site)·`assemble-input.jsonl`·
    `assembly-sites.jsonl`을 만든다. 조립식별 확장 외에 기존 큐레이션 패밀리(war/gazette/
    tasks/own/advancement/grid/other)도 함께 생성한다.
  - 회귀 세트: `reviewer-17549.jsonl.gz`(17,549) + `reviewer-2903.jsonl.gz`(2,903) +
    `reviewer-verified.jsonl.gz`(리뷰어가 확인한 679문구 35개 조립식, 라우트별 1,007행)을
    `assemble-input.jsonl`에 포함한다. 패키지 DLL 러너 결과를 `*.assemble.jsonl`·
    `*.assemble.counts.json`에 남기고 `*.counts.json`의 `assemble` 및 `total`에 합산한다.
  - 회귀 잔여 중 게임 데이터 어디에도 없는 한자 토큰(리뷰어 가짜 인명·무효 선택지·비설정
    사용자명)은 `synthetic-input`으로 분리하고, 실제 데이터 기반 잔여는 실패로 남긴다.
    생성 입력·실제 회귀 잔여가 하나라도 있으면 감사 종료 코드는 1이다.
  - 잔여 원문 조각은 `.local/kopatch-queue/xianjie-v021-untranslated.jsonl`(원문·키·소비
    경로·문맥·패밀리)로, 용어 불일치(납품/완료 보고, 승급/진급, 장문인/장문, 主线酬谢,
    화진교을, 제종 공수)는 `.local/kopatch-queue/xianjie-v021-repolish.jsonl`로 뽑는다.
    감사 도구는 번역문을 직접 쓰지 않는다.
  - 회귀: `python3 -m unittest discover -s tools/audit-han -v` (생성 입력 없는 표시
    조립식이 uncovered/fail이 되는지, `expand_site`가 `cover()`를 실제 호출하고 실제 수치
    단위 분기를 쓰는지 검증한다).
