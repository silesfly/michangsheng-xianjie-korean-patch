# 한자 잔여 감사

프로젝트 루트에서 `bash tools/audit-han/audit.sh <commit>`을 실행한다.
검사기는 **체크아웃된 tools**를, 검사 대상 DLL은 **지정 커밋**을 쓴다.
두 버전을 대조할 때는 같은 검사기·원본·캡처를 사용하고 각 작업 디렉터리의
`inputs.jsonl`, `indirect-input.jsonl`, `inventory.jsonl`, `indirect-review.jsonl`을 비교한다.
필수: XJ_QA(Managed 및 base.json), XJ_ASSETS(Unity 데이터 사본), TMPDIR.
XJ_DATA, UNITY_PYTHON(UnityPy), XJ_CAPTURE(캡처 및 screen-counts.tsv)도 지정할 수 있다.
로컬 원문, 작업 배치, ledger, 스크린샷과 보고서는 배포 금지.

- 기본 25,833행, 실제 완문 23행과 게임 간접 IL 참조 525곳을 합산한다. 서로 다른 호출 위치와
  컨텍스트를 보존하므로 고유 문구 수나 실화면 수가 아니다.
- 보존 토큰은 개수와 토큰 전체를 먼저 대조한 뒤 검증된 대화·NPC 3개 문맥에서만
  ImmortalAddress.Speech의 명칭 치환 후 한자를 센다. 토큰 외 한자, 토큰 변경,
  화면 대조 실패, 미검증 출처는 통과하지 않는다. 원본 입력을 바꾸지 않는다.
- pattern은 한 줄 안의 모든 인용부를 12로 이어 만든 부정확한 근사치다.
  예를 들어 UI 오브젝트명과 본문, 서로 배타적인 선택지, 날짜 포맷과 설명문을 합친다.
  review.json의 synthetic은 이런 **조합물만** 제외한다. 입력 SHA-256, 모든 출처,
  각 디컴파일 줄 SHA-256, 같은 DLL의 개별 실제 리터럴 판정을 전부 확인한다.
  실제 라벨이나 임의의 숫자 12는 이 규칙으로 제외하지 않는다.
- 간접 참조는 게임 DLL 해시, 메서드 전체 서명+IL 오프셋, 원문 SHA-256과
  디컴파일 근거를 묶는다. 소비처가 로그·경로 등 해당 사유와 일치하는지 확인한다.
  consumers.json은 리터럴 다음 호출을 분기·저장·종료 경계까지만 추적한다. 완전한 데이터 흐름
  분석이 아니다. 두 진단 예외와 버퍼·키 근거는 고정 빌드의 디컴파일 결과에 의존한다.
  InitAvatarBackpack @101은 Debug.LogError, @127은 실제 ID를 붙인 팝업으로 검사한다.
  별도 완문은 영전 4행, 조우 13행, 군선록 배달 수량 1행, 물품 10000 오류 3행, 금단 143·144번 2행이다. 간접 진단 문자열을 위치 무관하게 허용하지 않는다.
  기존 비표시 근거는 e79b377과 동일하게 원문이 그대로 남은 경우 적용한다.
  결과는 *.counts.json, *.indirect.jsonl, *.residual.jsonl, indirect-pending.jsonl 참조.
- 성공은 정적 추출 및 DLL의 순수 번역 호출에 한정한다. UI 후크 실행, 문자열 조립 후
  모든 분기, 저장된 편지와 장비, 임의의 사용자명, 반사 호출, 그림 문자는 별도 검증한다.
- 전투 중 직접 작명은 한자 보존이 정답일 수 있으므로 행별 한자 수가 아니라 HookProbe에서
  ID·원명과 완성된 전투 로그를 대조한다. 본편 KoreanUIFixes.dll의 고정 SHA를 확인하고
  순수 AddTextPrefix만 호출한다. 애드온은 ShowScroll의 이름을 읽을 뿐 AddText를 패치하지 않는다.
- 회귀: `python3 -m unittest discover -s tools/audit-han -v`.
