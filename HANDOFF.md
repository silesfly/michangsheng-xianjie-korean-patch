## RCD7E0158 · 2026-12-23 KST · v0.2.3 배포 완료

- Owner 승인 후 `0b4aae5`에서 README·CHANGELOG만 확정해 main에 fast-forward. 원격 main(배포 시점)·태그 `v0.2.3` 모두 `e96f6f4e6ce76e7b43e3bda81a9ade4ab9725877` 확인. [GitHub 소스 릴리스](https://github.com/silesfly/michangsheng-xianjie-korean-patch/releases/tag/v0.2.3) 공개, 별도 자산 없음.
- `bbf9247` 소스·v023h 실기 합격 package-final7 그대로 사용(재빌드 없음). 7파일 9,813,918 B SHA 일치, DLL SHA-256 `82ef9d4c6d705aabcbbcdbcc50f686e91f621a35a9d6996bb05649fc743022f0`.
- 5090 숨김 Steamworks에서 계정·AppID·기존 항목·보관 메타 확인. 첫 시도는 Steam이 게시 프로세스 자체를 실행 중으로 표시해 제출 전 중단. 공개 API 미변경 확인 후 게시 PID와 다른 게임 부재를 대조하고 기존 [창작마당 3858664520](https://steamcommunity.com/sharedfiles/filedetails/?id=3858664520)에 한 번만 제출(`k_EResultOK`). 공개 API 08:34:43 KST(1797982483), 9,816,540 B(메타 2,622 B 포함), visibility=0, 제목·plugin 태그 유지. 익명 웹에서 필수 항목 4개 유지와 한국어 변경 노트 일치 확인.
- 게임 실행·설치본·세이브 조작 없이 예약 작업·스테이징 정리 확인. 메타와 제출 표시는 소유자 전용 보관. 증거 `.local/rc-evidence/live-5090/workshop-publish-v023/` 8개 파일 검증, SHA256SUMS SHA-256 `405f30d72240554d9f5b0346b012391fee54bce95d64c1ae45e84604f953e080`.
- NOT_RUN: 신규 구독·구독본 대조, 설치본·세이브 전후 해시 대조, 아래 v023h의 남은 실기 항목. 코드·문서 충돌 없음. 배포 전 승인 대기 표기는 실제 배포 결과로 대체(RESOLVED). 아래 후보별 기록은 각 검증 당시 기준이다.

## RCD7E0158 · 2026-12-23 KST · v0.2.3 후보 실기 합격(v023h) · 리뷰 APPROVE (검증 당시 브랜치 `fix/xj-v023-display`)

- **v023h 실기 합격**: `package-final7`, DLL `82ef9d4c6d705aabcbbcdbcc50f686e91f621a35a9d6996bb05649fc743022f0`(`0.2.3+bbf9247`), BepInEx 로드 0.2.3, 1280×720 창 모드, Steam AppID `1189490` 등록, 시험용 사본(Avatar2/Slot2)에서 QA 호출. 후보 7/7 전송·설치 일치. 근거 `.local/rc-evidence/live-5090/v023h/verification.md`·`SHA256SUMS`·`labels.tsv`·`diff.tsv`·`tracker-*.png`.
  - 등록 임무 59개·`labels.tsv` 600행(목록 59·상세 413·추적 118·상태 9·논도 1) **한자 0행**, 예외 문구 0. `../v023g/labels.tsv`와 (id, screen, path) 600키 일치, `diff.tsv`에서 추적 Title 9행만 current·OriginalText·preferredWidth가 바뀌고 나머지 591행은 전 열 동일(최종 이용자 문장 diff 기준 v023g→v023h).
  - 추적 제목 59장 `tracker-*.png` 원배율·3배 확대 육안 대조: 임무 두루마리 아이콘과 접촉·겹침 **0**, 최대 폭 **232.5/300**(`981447`). 목록 4개(`list540` 만상귀로·`list630` 만법입도·`list900` 만상선종·`list1000` 만송문) 두 줄·신 배지 분리, 59개 목록 문구 `titles-final.tsv` 일치.
  - 논도 논제 13개(시간의 도·공간의 도·윤회의 도 포함)·안내문 두 줄, 경계 날짜 안내 `date-first.png`·`date-again.png` 모두 «유효한 연·월·일 정수를 입력하세요.».
  - `first.bep.log`·`first.unity.log` Error/Exception 0, «XUnity translation state unavailable» 경고 0. 182프레임 동안 `frame-changes.tsv` 변화 없음, `samples.tsv` 명부 5.6초·29개 동일.
  - 천겁·혼돈도조·회고·(현행) 오도 탭·툴팁·폐관 감오는 v023g(final6) 결과를 인용하며 **final7에서는 NOT_RUN**(아래 "남은 확인").
- **리뷰 결과**: `ed12668..57a978b` **APPROVE**, `57a978b..bbf9247` **APPROVE**, P0/P1 없음. P3 두 건(아래)만 정정했고 P2 두 건(규칙 재생 도구 경로·실측 라벨 검사 경로)은 앞 절에서 이미 반영했다.
- **리뷰 P3 정정**: (a) `1003828` 폭은 실측 `252.0`(계산 253.5)임을 앞 절 표에 구분해 적었다. (b) 여러 덤프를 한 번에(`A;B`) 넣는 것은 스캔 경로만 되고 음성 시험(`XJ_SCAN_NEGATIVE=1`)은 폴더 하나만 받으므로, 앞 절 사용법 서술을 실제로 되는 형태로 고쳤다(코드는 그대로다).
- **알려진 한계**: `1025213` 첫 단계의 추적 본문 7번째 줄은 게임 추적창이 6줄 높이에서 잘려 끝까지 보이지 않는다(중국어 원문도 7줄, 중국어 화면 실기는 NOT_RUN). 제목과 아이콘 사이에는 여백이 있고 본문만 잘린다. 상세 창에는 전문이 나온다.
- **남은 확인(NOT_RUN)**: 구버전 오도 창, 폐관 중요 사건(감오) 내용, 다른 해상도(1280×720 외), 전체 스토리 진행, 진행도 1/2·2/2의 실제 화면(스캔 표로만 확인), 중국어 원문 화면과의 7줄 대조, 천겁·혼돈도조·회고·오도·폐관의 final7 재실행.
- 후속 배포: 최상단 v0.2.3 배포 완료 절 참조.
- 코드·문서 충돌: 없음. 이번 커밋은 `HANDOFF.md`만 바꿨고 소스·DLL·패키지(final7, `bbf9247` 기준)·README·CHANGELOG는 그대로다. 앞 절의 NOT_RUN·사용법·폭 수치 서술은 위와 같이 정정했고 남은 모순은 없다.

## RCD7E0158 · 2026-12-23 KST · v0.2.3 후보 추적창 제목 폭·규칙 재생 도구 수정 (검증 당시 브랜치 `fix/xj-v023-display`)

- 실기 v023g(5090, 1280×720, final6 계열 DLL): `labels.tsv` 600행 한자 **0행**(v023f의 혼용 4행도 사라짐), 남은 결함은 추적창 제목이 임무 두루마리 아이콘에 가리는 것이다. `task_UI` 목록 칸은 그대로 정상이고, 추적 제목 칸은 rect 300·폰트 21인데 `preferredWidth` 232.5(`제4장 북한의 남은 등불`)까지는 보이고 252부터 글자가 아이콘 아래로 들어간다. 추적 본문 7줄 잘림(1025213 첫 단계)은 게임 추적창이 6줄 높이에서 잘리고 중국어 원문도 7줄이라 고치지 않는다(상세 창에 전문이 나온다).
- 수정 `bbf9247`(이 턴 커밋, 로컬만): `TaskHooks.TrackerTitle`의 `TitleWidth` 300 → **235**(칸 300 중 오른쪽 65를 아이콘이 덮음), 폭 계산에 숫자 폭 12를 넣어(글리프 21·공백 10.5) 실기 `preferredWidth`를 재현한다. 장 제목은 «장 번호 + 제목»이 235를 넘으면 제목만, 의뢰·종문 제목도 전체가 235를 넘으면 이름만 표시한다. 목록 칸(`ListTitle`)과 상세 제목은 바꾸지 않았다.
- 59개 추적 제목 중 바뀐 것 9개(나머지 50개 그대로, 이름만 표시가 된 10개 중 `1008162`는 이미 이름만): `981513` 294.0 `제이장 종문을 골라 도를 묻다`→`종문을 골라 도를 묻다` 220.5 · `1025213` 283.5 `제일장 명부에서 사라진 이름`→`명부에서 사라진 이름` 210.0 · `997058` 283.5 `제오장 뇌택에서 등불을 잇다`→`뇌택에서 등불을 잇다` 210.0 · `1029823` 283.5 `제사장 현황에서 흔적을 찾다`→`현황에서 흔적을 찾다` 210.0 · `1005737` 283.5 `선계 의뢰·청련의 도를 잇다`→`청련의 도를 잇다` 168.0 · `1011451` 262.5 `제일장 영계에 첫발을 딛다`→`영계에 첫발을 딛다` 189.0 · `1025775` 262.5 `제칠장 천관에서 도를 묻다`→`천관에서 도를 묻다` 189.0 · `1003828` 252.0(실측, 계산 253.5) `제5장 북한의 끊어진 약속`→`북한의 끊어진 약속` 189.0 · `995325` 241.5 `제이장 안개 바다의 손님`→`안개 바다의 손님` 168.0. 중복 0, 최대 232.5. 남은 49개는 235 이하라 그대로이고, `981447`(`제4장 북한의 남은 등불`, 232.5)도 그대로 보인다.
- 규칙 재생 도구 수정(`tools/replay_xunity.py`): 규칙을 `raw_koreapatch/Translation/en/Text/`에서 읽고(`plugins/Translations`에는 사전만 있다), `sr:` 패턴을 XUnity처럼 `^…$`로 감싸며(인라인 플래그는 앞에 보존), `--data`가 `--root` 기본값에 반영되게 고쳤다. 확인: `仙界委托·万象归炉`→`仙界委托·만象归炉`(`sr extra.txt:48`), `请输入有效的年月日整数。`→`请输入有效的년 월 일整数。`(`sr XUnityManualSubst.txt:2`), `选择越多难度越高,道友谨慎选择`→`选择越多难度越高, 도우谨慎选择`(`sr extra.txt:181`)이고, `v023f-dump/mixed.tsv`의 `IsTranslated=True` 10행은 `OriginalText`→`TranslatedText`가 **10/10 일치**했다.
- 고친 도구로 다시 돌린 수치: `--scan` `SCAN {'rows': 2756, 'untouched': 2756} failures 0`(실패 행 없음), `--guard` `GUARD {'rows': 3050} hits 0`(«ko 한자 + XUnity 결과 무한자» 0행, 보고할 행 없음). v023g·v023f 두 덤프를 함께 넣은 표(2,756행)와 guard 3,050쌍(라벨 1,200·published 504필드·스캔 표·여러 줄 카탈로그 144×2)의 근거는 `.local/rc-evidence/v023h/`.
- HookProbe 실측 라벨 경로: 사이트별 표시 함수(`list`→`ListTitle`, `tracker.title`→`TrackerTitle`, `경계`→`Message`, `논도`→`Hint`, 그 밖→`Task`)로 ko를 구하고 `Write(raw, shown, ko)` 판정을 거쳐 최종 화면 글자를 판정한다. 스캔은 `XJ_DUMP_DIR`에 `A;B`처럼 두 덤프 폴더를 함께 넣을 수 있지만, 음성 시험(`XJ_SCAN_NEGATIVE=1`)은 폴더 하나만 받는다(코드는 고치지 않았다). `v023g` 600행 **한자 0행**·XUnity 혼용 0행, `v023f-dump` 600행 한자 4행(이전 빌드가 되쓴 4행, 정보성)·혼용 입력 16행, 두 덤프 합계 1,200행. 추적 제목은 59개 전부 235 이내, `missing=0`. 이전 빌드가 이미 줄여 둔 추적 제목은 그 덤프 `published.tsv`의 0번 필드(게임 원문)로 되살려 판정한다(라벨의 `OriginalText`가 우리 출력인 경우).
- 실행(코드 커밋 `bbf9247` 깨끗한 상태에서 빌드 2회, 어셈블리 표기 `0.2.3+bbf92473d2c9b150906071b4a9e533adffb77e65` = 빌드한 커밋, 두 빌드 DLL 동일): Release 경고·오류 0, DLL SHA-256 `82ef9d4c6d705aabcbbcdbcc50f686e91f621a35a9d6996bb05649fc743022f0`. `python3 -m unittest tests.test_pipeline` 31/31 OK, 수정 전 DLL(final4) 음성 대조 `NEGATIVE RESULT: 1 of 9 isolated phrases still carry Han.`·`16 recorded screen labels still carry Han.`(`XJ_SCAN_NEGATIVE=1`).
- 배포 형태 `~/.cache/tmp/xj-v023-RCD7E0158/package-final7/`(7파일 9,813,918 B) + `package-final7.sha256`. final6와 달라진 파일은 DLL 하나뿐이고(카탈로그 `1374a68c…`·템플릿 `357cecfc…`·호환성 `30d4baef…`·지도 3장 동일), `package-final`~`package-final6`은 덮어쓰지 않았다. 버전 표기는 0.2.3 그대로이며 푸시·태그·배포·창작마당·5090 설치 변경은 없다(항목 `3858664520` 불변).
- 하지 않은 것: 논도 안내문 옛 혼용 해시(`DiscussionHintPreempted`) 복원(실기 두 번 모두 정상, XUnity가 없으면 혼용문 자체가 생기지 않는다), 추적 본문 7줄 잘림 수정(게임 추적창 높이 한계), 목록 칸·상세 제목 변경.
- NOT_RUN: 이 빌드 기준의 미확인 항목은 아래 v023h 절에 다시 적었다(final7의 5090 실게임 확인은 v023h에서 끝났다), 문서·창작마당 반영, 다해상도·전체 진행, 게임 내 XUnity 주입 순서 재확인, 프리팹 쉼표 전각 변형.
- 코드·문서 충돌: 없음. README·CHANGELOG의 v0.2.3 설명은 추적창 제목을 이용자 문장(«임무 아이콘에 가리지 않도록 짧게 줄였습니다. 전체 제목은 임무 상세 창에서 볼 수 있습니다.»)으로 적고 폭 수치 글머리표는 `3f3aa3f`에서 뺐다(현재 두 파일에 그 문장만 있다). 앞 절의 재생·기준 서술은 위와 같이 정정했다.

## RCD7E0158 · 2026-12-23 KST · v0.2.3 후보 기록 조건 보강 (검증 당시 브랜치 `fix/xj-v023-display`)

- 위험: `UiTreeLocalizer.Label`이 화면 글자 대신 XUnity `OriginalText`(게임 원문)를 번역하게 바뀐 뒤로, 여러 줄 문구는 `DynamicTextTranslator.Format` 끝의 `DisplayPatterns.Lines`가 번역 있는 줄만 바꾸고 나머지 줄을 한자로 남긴다. 본편 한패가 이미 전부 한국어로 보여 주던 라벨을 우리가 부분 번역한 혼용문으로 덮을 수 있는데, 이전 코드는 화면 글자(한국어)를 읽었으므로 없던 위험이다.
- 수정 `9911fbd`(이 턴 커밋, 로컬만): `UiTreeLocalizer.Write(raw, shown, ko)`가 기존 세 조건(`ko != raw`, `ko != shown`, 비어 있지 않음)에 «`DynamicTextTranslator.HasHan(ko)`이고 `HasHan(shown)`이 아니면 기록하지 않는다»를 더했고, `Label`은 이 판정 결과로만 `text`를 쓴다. `shown`에 한자가 있는 경우(플레이어·문파 이름)는 그대로 기록한다. 방어 코드·예외 처리·설정은 추가하지 않았다.
- 집계: 등록 임무·라벨 훅 원문과 `published.tsv` 252필드, `labels.tsv` 600행의 원문, 그리고 `localization/workbatches`의 여러 줄 원문 144건(표시 함수 `task`·`panel` 두 경로)을 합친 1,946쌍을 `XJ_SCAN_OUT.guard.tsv`로 남기고, `tools/replay_xunity.py --guard`가 원문을 XUnity 규칙으로 재생해 화면 결과를 구해 «ko 한자 + 화면 무한자» 행을 셌다. 그때 1,946쌍에서 0건이었지만 재생 도구가 규칙을 `plugins/Translations`에서 읽고 있어 값이 무효였고, 규칙 경로를 고친 뒤 v023g·v023f 두 덤프로 3,050쌍을 다시 세어 역시 **0건**(`GUARD {'rows': 3050} hits 0`)이었다.
- 시험: HookProbe `Write PASS: Korean shown kept over mixed output, Han shown still written, full translation written.`(3건: 한글 shown+혼용 ko → 기록 안 함, 한자 shown+혼용 ko → 기록함, 한자 원문+완역 ko → 기록함). 조건을 뺀 빌드(`build-noguard`)로 같은 시험을 돌리면 `InvalidDataException: Write overwrote Korean with a mixed caption`로 실패한다(음성 확인).
- 실행(코드 커밋 `9911fbd` 깨끗한 상태에서 빌드 2회, 어셈블리 표기 `0.2.3+9911fbdfee4b30b12acde0f2cf132b37bdd2eb95` = 빌드한 커밋, 두 빌드 DLL 동일): Release 경고·오류 0, DLL SHA-256 `6cdc59fc46e79bc4af91d7224f801f0424a546cc70c432e1e63b95be8701587a`. HookProbe 전 항목 PASS(`Write PASS`, `Scan PASS: … 1946 guard pairs (144 multi-line catalog originals), missing=0`), 규칙 재생 `SCAN {'rows': 1652, 'untouched': 1652} failures 0`·`GUARD {'rows': 1946} hits 0`(이 두 값은 아래에서 고친 규칙 경로 이전 도구로 낸 것이라 무효이고, 고친 도구로 같은 표를 다시 돌린 값은 새 절에 적었다), `python3 -m unittest tests.test_pipeline` 31/31 OK(`XJ_DATA` 지정), 수정 전 DLL(final4) 음성 대조 `NEGATIVE RESULT: 1 of 9 isolated phrases still carry Han.`·`16 recorded screen labels still carry Han.` 로그·TSV는 `.local/rc-evidence/v023g/`.
- 배포 형태 `~/.cache/tmp/xj-v023-RCD7E0158/package-final6/`(7파일 9,813,918 B) + `package-final6.sha256`. final5와 달라진 파일은 DLL 하나뿐이고(카탈로그 `1374a68c…`·템플릿 `357cecfc…`·호환성 `30d4baef…`·지도 3장 동일), `package-final`~`package-final5`는 덮어쓰지 않았다. 버전 표기는 0.2.3 그대로이고 푸시·태그·배포·창작마당·5090 설치 변경은 없다(항목 `3858664520` 불변).
- 정정: 앞 절의 "v023e 세션 잔재 4행" 근거를 `labels.tsv`와 final4의 부분 번역 되쓰기로 정정했고, 같은 라벨의 게임 원문(`published.tsv` `995325`·`992685`·`988210` 각 2번 필드, `1023945`의 2번 필드)은 한자 0임을 확인했다. 실제 화면 확인은 여전히 **NOT_RUN**이다.
- NOT_RUN: 이 DLL의 5090 실게임 확인(게임 프로세스 `SteamAppId=SteamGameId=1189490` 필요), 문서·창작마당 반영, 다해상도·전체 진행, 게임 내 XUnity 주입 순서 재확인, 프리팹 쉼표 전각 변형, `Write`를 실제 `UnityEngine.UI.Text` 컴포넌트로 구동하는 시험(Unity 오브젝트 생성 불가로 판정 함수를 직접 시험했다).
- 코드·문서 충돌: 없음. v0.2.3 설명(README.md:14, CHANGELOG.md:5)은 이번 변경과 일치하며(사용자에게 보이는 변화 없음), 앞 절 정정 외에 새 충돌은 없다.

## RCD7E0158 · 2026-12-23 KST · v0.2.3 후보 표시 훅 재수정 (검증 당시 브랜치 `fix/xj-v023-display`)

- 실기 실패(`v023e`, package-final4 DLL `32858f5704b549dfea77e9b1ca64af340452f31634f3935dd64b8407e96ea21b`, 5090 1280×720): 임무 목록·상세·추적·경계 상태·논도 안내 600행 중 16행(고유 15종)이 혼용이었다(`.local/rc-evidence/live-5090/v023f-dump/`) — 목록 `仙界委托·만象归炉`·`仙界委托·만法立道`·`宗门事务·만象仙宗`·`宗门事务·만松门`, 추적 `境界：真仙 초기`·`境界：金仙初期；交付만灵石 8`·`境界：大罗 초기`, 상세·추적 `\n查证进度 0/2\n· 问清失名者与经手人`, 상세 설명 5행, 경계 `请输入有效的년 월 일整数。`. 원인 두 가지: (1) XUnity 5.1.0이 게임 원문을 `TextTranslationInfo.OriginalText`에 두고 자기 번역을 라벨에 먼저 써 버려(postfix 순서, `TranslatedText`=현재 글자, `IsTranslated`=True) 우리 훅이 읽은 "현재 글자"가 이미 혼용 문자열이었고 카탈로그 키와 맞지 않아 번역 없이 끝났다. (2) 우리 표시 함수가 `\n查证进度 N/M` 블록과 단계 줄 `境界：…`를 완역하지 못해 우리 출력 자체가 반혼용이었고(`IsTranslated`=False, `OriginalText`=현재 글자) 이후 XUnity는 그 혼용 문자열에 규칙이 없어 그대로 남겼다. `地点：太初仙域 → 万道祖庭 → 祖庭道殿`은 카탈로그 행이 있어 번역되지만 라벨이 선점되면 같은 경로로 되돌아간다.
- 수정 `ed592cc`(이 턴 커밋, 로컬만): ① `UiTreeLocalizer.Source(object, shown)`가 `XUnity.Common.Utilities.ExtensionDataHelper.GetExtensionData<TextTranslationInfo>(object)`를 리플렉션으로 1회 해석·캐시(없으면 경고 1줄, 버전 고정 없음)해 `IsTranslated && TranslatedText == shown`일 때만 `OriginalText`를 돌려준다. `Label`은 `shown`을 먼저 읽고 `raw = Source(label, shown)`, `ko = translate(raw)`를 쓴 뒤 `ko != raw && ko != shown && 비어 있지 않음`일 때만 쓴다(카탈로그에 행이 없으면 XUnity가 보여 준 한글을 한자 원문으로 덮지 않는다, 세포 재사용 시 옛 원문도 쓰지 않는다). `RegistrationHooks` `Condition`과 `DiscussionHooks` 안내문이 이 경로를 쓴다. ② `TaskHooks.TrackerTitle`: 추적창 제목 칸(폭 300·글리프 21·공백 10.5, 실측 라벨 폰트 21·rect 300·preferredWidth 451.5/525/562.5)에 맞춰 장 제목은 `장 번호 + 제목`, 넘치면 제목만. 목록과 같은 분할 헬퍼 `Shape`를 공유하고 상세 창·배치 속성은 그대로다. ③ `DynamicTextTranslator` 임무 문맥에 `\n查证进度 N/M\n· 라벨`·`✓ 라벨：결과` 규칙(`ImmortalInvestigations.Progress`, `XianTi.HeTi.decompiled.cs:14262–14266`; 라벨 `story.choice`, 결과 `story.info`, 마커 `\n查证进度 `는 `08_dll_ui_misc.json` `dll.literal`). 상세(`TaskHooks.Step`)·추적 두 경로가 같은 등록 단계 문자열을 쓰므로 한 규칙이 덮는다. 행이 없거나 남은 한자가 있으면 원문 블록을 그대로 둔다(새 번역 합성 없음). ④ `PanelLabels.DiscussionHintPreempted`와 그 사전 행, `DiscussionHooks`의 선점형 비교를 지웠다(원문 해시 `60e14d4…`만 비교). `PanelHooks.cs:286`의 화면 폭 측정은 그대로다.
- 전수 검사(`tests/HookProbe`, 공개 경로, 입력은 경로 인자): 등록 임무 40개(스토리 8 + 선계 의뢰 11 + NPC 의뢰 7 + 종문 사무 14)·스토리 단계 23개를 `ImmortalTaskLocations.Objective`(`:28014`)·`Scene`(`:27986`)·`ImmortalInvestigations.Progress`(`:14262`)·`ImmortalRealmSects.DutyDescription`(`:24895`) 조립 규칙으로 재구성해 목록·상세·추적·경계 문맥에 넣었고(원문 표시 함수 결과 1,652행), 행마다 한자 0·멱등을 확인했다. `published.tsv` 252필드·`labels.tsv` 600행도 같은 경로로 재생(경계 79행 포함). XUnity 상태 3상태(정보 없음/번역 일치/불일치)를 실제 `ExtensionDataHelper.GetOrCreateExtensionData`·`Reset`·`SetTranslatedText`로 재현해 `Source`를 검증했다. 추적 제목 59개는 그 시점 기준 300 이하(최대 294)였으나, v023g 실기에서 임무 두루마리 아이콘이 오른쪽을 덮어 실제 보이는 폭이 232.5에서 끊긴다는 것을 확인해 아래 절에서 235로 낮췄다(현재 최대 232.5). 결과 `.local/rc-evidence/v023f/`(scan-rows 1,652행·info 6행·mangled 16행). 규칙 재생(다)은 `tools/replay_xunity.py --scan`으로 1,652행 전부 재생 무변화·한자 0. `Source`를 거치지 않고 XUnity가 남긴 혼용 문자열을 표시 함수에 직접 넣은 16행(정보성)에서는 14행에 한자가 남고 2행만 완역된다. 실제 경로(라벨 600행)에서 한자가 남은 4행(경계 `境界：真仙 초기` 3행, `만灵石：0 / 8` 1행)의 근거는 `.local/rc-evidence/live-5090/v023f-dump/labels.tsv`다. 원인은 이전 DLL(final4)이 일부만 번역해 되쓴 글을 XUnity가 새 원문(`IsTranslated=False`, `OriginalText`=그 혼용문)으로 저장한 것이고, 같은 라벨의 게임 원문(`published.tsv` `995325`·`992685`·`988210` 각 2번 필드, `1023945`의 2번 필드)을 표시 함수에 넣으면 한자가 0이다(예: `境界：真仙初期` → `경지：진선 초기`, `交付万灵石 8` → `만영석 전달 8`). 실제 화면 확인은 **NOT_RUN**이다. 나머지 596행은 한자 0·멱등이다.
- 수정 전 DLL 대조: `package-final4`(`32858f57…`)로 같은 검사기를 돌리면 격리 문구 9개 중 1개(진행 블록)와 기록된 화면 라벨 16행에서 한자가 남아 실패한다(`XJ_SCAN_NEGATIVE=1`, detection 16 ≥ 10). 즉 새 검사기는 v023e 결함을 실제로 잡는다.
- 5090 실행 조건: 게임 프로세스에 `SteamAppId=SteamGameId=1189490`을 반드시 지정해야 한다. 지정하지 않으면 MainMenu에서 종료 코드 0으로 빠져(`v023c`·`v023d`) 화면 확인이 불가능했다. 이번 턴에는 5090 접근·설치·실행을 하지 않았다.
- 실행(코드 커밋 `ed592cc` 깨끗한 상태에서 빌드, 어셈블리 표기 `0.2.3+ed592cc523c83e02b7f11aa4b2309adb2540469a`): Release 경고·오류 0(두 번 빌드 DLL SHA-256 동일 `ecb927d8f6bd5a60ace06a82e92cc77e5b6e049534ff5956195dd5f000a69a34`), `python3 -m unittest tests.test_pipeline` 31/31 OK(`XJ_DATA` 지정), HookProbe 전 항목 PASS(`Source PASS: 3 XUnity states`, `Scan PASS: 40 registered tasks (23 story steps), 59 tracker titles <= 300, 79 boundary rows, 252 dumped fields, 600 live labels (4 with Han, 4 pre-fix mixes, 16 XUnity-mixed inputs), missing=0`). 로그 `.local/rc-evidence/v023f/probe-final5.log`·`unittest.txt`, 패키지 지문 `.local/rc-evidence/v023f/package-final5.sha256`.
- 배포 형태 `~/.cache/tmp/xj-v023-RCD7E0158/package-final5/`(7파일, 9,813,918 B) + `package-final5.sha256`. package-final4와 달라진 파일은 `plugins/XianJie.Korean.dll` 하나뿐이다(카탈로그 `1374a68c…`·템플릿 `357cecfc…`·호환성 `30d4baef…`·지도 3장 동일). `package-final`~`package-final4`는 덮어쓰지 않았다. 버전 표기는 0.2.3 그대로(`Plugin.cs:9`, `XianJie.Korean.csproj:6`, README·CHANGELOG). 푸시·태그·배포·창작마당·5090 설치 변경 없음, 창작마당 항목 `3858664520` 불변.
- `tools/replay_xunity.py`: 규칙 재생 도구를 `.local/rc-evidence/rule-order/replay_xunity510.py`에서 공개 경로로 옮긴 단일 사본이지만, 처음 판본은 규칙을 `plugins/Translations`(사전 전용 폴더)에서 읽고 `sr:` 패턴에 `^`/`$`를 붙이지 않아 XUnity와 다른 결과를 냈고 `--data`도 무시했다. v023g 절에서 규칙을 `Translation/en/Text`에서 읽고 `sr:`를 XUnity처럼 감싸며 `--data`가 `--root` 기본값에 반영되도록 고쳤다(`--scan`·`--guard` 모드). 원문·규칙·결과는 계속 `.local/rc-evidence/`에만 둔다.
- NOT_RUN: 이 DLL의 5090 실게임 확인(문서·창작마당 반영은 하지 않았다), `v023f-dump` 이후 후속 단계 진행(NPC 의뢰 7개는 1단계만 기록), 다해상도·전체 진행, XUnity 실제 주입 순서를 게임에서 재확인(로컬 5.1.0 소스·API 재현으로만 확인), 프리팹 쉼표 전각 변형. 특정 `Source` 반환값을 가짜로 만드는 단위 시험은 하지 않았다(실제 XUnity 타입으로만 검증).
- RESOLVED: 이 턴 시작 시 `HANDOFF.md`의 v023e 절은 "다음 확인 대상"으로 남아 있었고, v023f 덤프가 그 실패를 16행으로 확정했다. 문서(README.md:14, CHANGELOG.md:5)의 v0.2.3 설명은 이번에 실제 수정 범위와 일치시켰다(논도 주제·안내문·목록·진행 상황·추적창·경계 안내문, 두 줄 제목, 추적 제목 축소). 코드와 문서 사이의 추가 충돌은 없다.

## RCD7E0158 · 2026-12-22 KST · v0.2.3 후보 표시 훅 수정 (검증 당시 브랜치 `fix/xj-v023-display`)

- 5090 실기(1280×720, `3edae91` DLL `1bde47d8…`): 임무 목록·논제 13개·안내문이 모두 한글, 후보 라벨 1,660행 한자 0(`.local/rc-evidence/live-5090/v023/verification.md`). 다만 미열람 '신' 배지가 목록 첫 줄 `메인 스토리 · 제일장`의 '장'을 가려 시각 합격 보류였고, `e32e53d`에서 목록 칸을 두 줄로 바꿨으며 `92f0e65`에서 그 규칙을 소유 제목 전체로 넓히고 장 제목 번역 분열까지 고쳤다. **실기 확인은 `3edae91` 하나뿐이다: `e32e53d`·`92f0e65`(및 이번 `a038304`)의 DLL은 5090 게임에서 실행해 보지 않았다 — 세 커밋의 표시 변경은 로컬 디컴파일·IL·카탈로그·HookProbe 검사로만 확인했다.** 미확인 화면: 천겁 건너뛰기·혼돈도조 선택창·경계 상태·오도·폐관 감오.
- (4) 목록 칸 배지 겹침(`92f0e65`): `TaskHooks.List`가 `ListTitle`(`src/XianJie.Korean/TaskHooks.cs:118–151`)로 선계 소유 라벨을 절 머리 뒤에서 끊는다. 장 번호가 있으면 첫 줄은 구역+장 번호(`영계 제5장`, `지선 제이장`)이고 구역이 없는 1–4장은 장 번호만(`제일장`)이며, 장 번호가 없는 `선계 의뢰·종문 사무`는 머리와 제목을 두 줄로 나눈다. 구역은 영계·선계·지선만 쓰고 `메인 스토리`·`선로장명`은 버린다. `Caption` 정규식이 ` · `와 `·` 두 구분자를 모두 받고, 모르는 머리 조각이 있거나 첫 줄이 8자를 넘으면 원래 번역을 그대로 둔다. `Translate`·`Details`·`Tracker` 경로, 본편 임무, 세이브 값, 임무 데이터 표, 라벨 위치·크기·글꼴, 배지 오브젝트는 그대로이고 새 훅은 없다. 두 번 적용은 무변화이고 원문 한자 라벨과 이미 한글인 라벨이 같은 결과를 낸다.
- 등록 제목 59개 표(`.local/rc-evidence/v023-fix/titles-final.tsv`, 실제 카탈로그·`TaskHooks` 경유, SHA-256 `175946ac…`): 장 27개(영계 본편 4·영계 속편 5·선계 속편 10·선로장명 8)와 의뢰 18개(선계 의뢰 11 + `XianTi.ImmortalNpcs.json` NPC 의뢰 7)·종문 사무 14개가 모두 두 줄이고 첫 줄은 3–7자다(이전 판의 52개 표 `titles-new.tsv`는 장 27·의뢰·종문 25 기준이며 NPC 의뢰를 빠뜨렸다). 구역은 `영계 제5장`·`선계 제10장`·`지선 제일장`처럼 남고 `메인 스토리`·`선로장명`은 목록에서 빠진다(상세·추적·이야기 창은 전체 제목 유지). 둘째 줄은 3–12자다. 의뢰·소문 탭은 `NTaskAllType`을 쓰는데 `ImmortalNativeTasks.Register`가 모드 행을 `TaskJsonData` Type 1로만 넣고(IL 검사) 그 표를 쓰지 않으므로, 표에 요청 공간 행을 더할 것이 없다(실기 `tabs-request`/`tabs-rumor` 캡처도 행 0).
- 워크트리 `.local/wt-v023`, 브랜치 `fix/xj-v023-display`, 기준 `d8f1528`. 로컬 커밋만 했고 푸시·배포·창작마당·5090 설치 변경은 없다. 플러그인 표기는 0.2.3으로 올렸다(`Plugin.cs:9`, `XianJie.Korean.csproj:6`, README·CHANGELOG), 창작마당 항목 `3858664520`은 그대로다.
- (1) `TaskHooks`가 `TaskRenWuCell.setTaskInfo`/`setWeiTuoInfo`(8 B, 호출자 transpile 선점) 대신 `TaskUIManager.initTaskList(Int32)` postfix(`List`)에서 `TaskList` 셀을 순회해 `CurTask`·`isChuanWen`·`TaskName`만 처리한다. 유형 2 또는 천문 셀은 `NTaskAllType`, 그 외는 `TaskJsonData`(`TaskUIManager.cs:34–56,101,111`, `TaskRenWuCell.cs:13–22`). 기존 `Owned`/`Translate` 경로 재사용, 본편 임무는 불변. v0.2.2(`d8f1528` TaskHooks.cs:21–24)에는 위 8 B 두 훅이 있었으나 합성 Mono 재현에서 호출자가 먼저 transpile되어 0회였고, 실게임에서는 해당 화면에 한자가 남은 것으로 확인됐다 — 훅이 없던 것이 아니라 실행되지 않았다.
- (2) 신규 `DiscussionHooks`: `SelectLunTi.Init` postfix에서 `LunTiCell.lunTiId` 201–203만 `UpperDao.name1` 검토역으로 표시한다(본편 1–10 불변, `LunTiCell.InitLunTiCell` 훅 없음, 논의 제목 `CoreSites(0x06000522)` 보존).
- (3) 같은 postfix에서 `PanelLabels` 해시로 원문 `选择越多难度越高,道友谨慎选择`과 `extra.txt:181` 선점형만 정확 일치시켜 `UIText.txt:61` 기존 문장으로 바꾼다. 신규 번역은 없다.
- (5) 장 제목 번역 분열(`92f0e65` → `a038304`): `KopatchLabels`의 장 제목 14행(15, 19, 40, 42, 44, 45, 48, 136, 138, 201, 224, 244, 274, 275)의 값을 검수된 제목으로 바꿨다 — 名册无名→명부에서 사라진 이름, 被遗忘的旧约→잊힌 맹약, 守阙旧事→수궐의 옛일, 初入灵界→영계에 첫발을 딛다, 玄荒寻踪→현황에서 흔적을 찾다, 择门问道→종문을 골라 도를 묻다. 구분자는 ` · `, 장 번호는 원문 표기(第一章→제일장, 第1章→제1장)를 따랐고 해시 키와 행은 그대로다. 224행(`支线·仙路长明·第二章·择门问道`)은 원문이 배치 2장 제목(雾海来客)과 다른 조합이지만 자기 원문과 맞는 번역으로 맞췄다. `tools/audit-han/apply_kopatch.py`가 재생성 때 같은 값을 쓰도록 `CHAPTER_CAPTIONS`를 추가했고, `apply_rerun4.py`·`apply_rerun_next.py`는 기존 행을 파싱해 보존한다. **`92f0e65`는 40행(`支线·第六章·守阙旧事`)을 원문이 `第六章`인데도 `지선 · 제6장 · 수궐의 옛일`로 두었고, `a038304`에서 `지선 · 제육장 · 수궐의 옛일`로 고쳤다(공용 40행·Contexts 274·275행, 같은 값으로 `apply_kopatch.py:63`).** 244행(`支线·仙路长明·第六章·守阙旧事`)은 처음부터 `제육장`이 맞았다.
- (6) 최종 독립 리뷰(REQUEST_CHANGES P2 1건·P3 4건) 반영(`a038304`, “표시 코드에 차단 문제 없음” 판정은 유지, 코드 변경은 검사·문구·null 가드뿐):
  - P2 게시 제목 검사 누락: NPC 의뢰 7개(`仙路踏勘`·`本草拾遗`·`校定星图`·`山河器谱`·`北寒驿路`·`雪境补给`·`北境灯火`)를 `raw_mod/config/XianTi.ImmortalNpcs.json`에서 읽어 `仙界委托·` 접두사로 검사에 넣었고(`tests/HookProbe/Program.cs:1941–1946`), 재고 검사는 59개(`:1951`)다. 근거: `Sync`가 `current.Quests.Concat(ImmortalNpcConfig.Current.Quests)`로 NPC 의뢰를 합치고(`decompiled/XianTi.HeTi/XianTi.HeTi.decompiled.cs:17737`) 하나의 의뢰 루프가 `仙界委托·` 접두사로 등록한다(`:17873`).
  - `Register` 호출 전수 확인(`XianTi.HeTi.decompiled.cs`): `ImmortalNativeTasks` 안의 호출은 `:17808`(`支线·仙路长明·` + 장 제목), `:17840`(`主线·` + 장 제목), `:17873`(`仙界委托·` + 의뢰명, 세계·NPC 의뢰 공통), `:17884`(`宗门事务·` + 종문명) 네 곳, 정의는 `:17946`. 같은 이름의 다른 `Register`는 다른 클래스다(`:7153`·`:7716` 예지 계열, `:18261` RegisterName, `:39232` RegisterPaper, `:40093`). `raw_mod`·`raw_koreapatch`·`raw_bepinex`에 `ImmortalNativeTasks.Register` 외부 호출은 없다.
  - P3 장 번호: 기대 구역(`灵界`·`仙界`·`支线`)과 기대 장 번호(`第一章`·`第5章`)를 번역이 아니라 원문에서 계산해 비교하고(`Program.cs:1864–1878`), `KopatchLabels` 장 제목 14행(공용 12 + `story.choice`·`story.info`)도 생성기 `CHAPTER_CAPTIONS` 원문에서 같은 규칙으로 번호·값을 검사한다(`Program.cs:1964–1999`).
  - P3 빈 제목: `TaskHooks.ListTitle`이 null·빈 문자열을 그대로 돌려준다(`src/XianJie.Korean/TaskHooks.cs:121`).
  - P3 `NTaskAllType`: 문자열 리터럴과 `FieldReference` 두 형태를 모두 막고(`Program.cs:296–304`), PASS 문구의 메서드 이름을 실제 이름 `Register(Int32,String,String,List`1)` 로 고쳤다.
- 진단 적중 카운터는 `Config.Bind("Diagnostics","HookHits",false)` 옵트인이다. 꺼져 있으면 postfix가 즉시 반환하고 추가 패치도 만들지 않으며, 켤 때만 타입·서명 키를 등록 시 1회 만들어 `MethodBase`로 조회한다. 카운터는 패치가 성공한 뒤에만 등록하므로 설치에 실패한 카운터가 0회 목록에 남지 않고, 등록 전에 훅이 불려도 예외가 나지 않는다. 카운터 설치가 실패해도 번역 훅은 그대로 살아 있고 경고 1줄만 남는다. 로그는 예열 후 1회, 이후 새로 적중된 훅이 있을 때만 쓰고 0회 훅은 60개 상한 없이 여러 줄로 전부 적는다. `Plugin.LateUpdate`의 `Han residue` 감사는 감지 전용 그대로다.
- `tests/HookProbe`: 설치 IL에서 훅 대상 타입을 해석(리터럴→Core/World/GetType/로컬 헬퍼, 추적 로컬·필드, `Compatibility.Game/Core/World` ldfld, `Assembly.GetType`, `Core(name+"Table")` 배열)하고 본문 20 B 미만(루프·예외처리 없음)이면 실패시킨다. 20 B는 잠정값이다(게임 Mono에서 선점이 확인된 가장 작은 본문, 실제 임무 창 재현은 아직). 해석된 대상 304개, 표시 경계 토큰 156개. `Watch(name, …)` 등록 9건은 호출부 IL에서 타입+서명 쌍으로 해석해 고정 목록과 대조하며, 타입이 바뀌거나 한 쌍이 빠지면 실패한다. 미해석 리터럴은 0건이어야 하고, 존재하지 않는 대상 메서드도 실패한다. 본편 주제 1–10 이름은 손으로 적지 않고 게임 표(`d_WuDao.py.wudaoType.json`)에서 읽어 비교한다.
- 소형 예외 10건(사유 명시): `ImmortalWorldController.ShowInformation` 18 B, `SpiritMainline.Text` 19 B, `NpcController.NpcSayWord` 13 B, `PlayerController.PlayerSayWord` 13 B, 그리고 `Tip` 6건 — `ImmortalEncounters.Tip` 18 B, `ImmortalLocalDiscoveries.Tip` 18 B, `ImmortalProduction.Tip` 18 B, `ImmortalRealmSects.Tip` 18 B, `ImmortalWorldController.Tip` 13 B, `ImmortalResidences.Tip` 13 B. `Tip`은 호출자(`Compatibility.Game/Core/World` 경유)가 이들보다 먼저 패치되지 않음을 순서 검사로 확인했고, 검사는 앞으로 호출자가 패치되면 실패한다. `PatchDisplay` 호출자는 `WorldUiHooks.Install` 하나뿐임도 검사한다. `MainUIMag.OpenTuJian` 11 B·`CreatedArtPanel.Awake` 7 B·`UIBase.GetTransform` 12 B는 어떤 설치기도 패치하지 않아 예외에 넣지 않았다(향후 훅 추가 시 가드가 실패).
- 회귀: 상계 주제 3건, 두 안내문형, 본편 주제 1–10(게임 표의 실제 이름 金·木·水·火·土·神·体·剑·气·阵道)·200·204 불변, 본편 임무 불변, 임무 소유 판정은 실제 `TaskHooks.Owned`로 검사(상계 임무 소유·`NTaskAllType` 요청 공간 제외·행 없음 미소유), 소형 훅 가드. 설치 연결도 IL로 검사한다: `TaskHooks.Install`→`initTaskList` postfix `List`, `DiscussionHooks.Install`→`SelectLunTi.Init` postfix `Init`, `Plugin.Awake` 호출 순서(임무·논의 < 월드)와 `HookHits` 옵트인 경로. 연결을 임시로 뺀 빌드가 `Plugin.Awake does not call the display installers`로 실패함을 1회 확인했다(커밋 안 함). 수정 전 DLL(`d8f1528`)에는 `DiscussionHooks`·`initTaskList` 훅·두 해시 문자열이 없고 HookProbe가 `TaskUIManager|Void initTaskList(Int32)`에서 멈춘다.
- 실행(로그 `.local/rc-evidence/v023-fix/`, 코드 커밋 `a038304`의 깨끗한 상태에서 빌드): Release 빌드 경고·오류 0(DLL SHA-256 `32858f5704b549dfea77e9b1ca64af340452f31634f3935dd64b8407e96ea21b`, 어셈블리 표기는 `0.2.3+a03830477643a1637fa3296ce3134bea7e6444a7` = 빌드한 커밋), `python3 -m unittest tests.test_pipeline` 31/31 OK(`tests-final5.log`), HookProbe 전 항목 PASS 32줄(`probe-final4a.log` 환경 변수 없이, `probe-final4b.log` `XJ_MANAGED` 실 Managed 사본, `bce2a5f9…` 두 로그 출력 동일, 종료 0). 두 실행 모두 `Targets resolved … 304`, `Watch pairs pinned: 9; unresolved literals: 0`, `Inline guard PASS: 93 …`, `Task registration PASS: Register(Int32,String,String,List`1) …`, `v0.2.3 display PASS: … 59 two-line list captions (27 chapters and 32 quest/sect groups), story-window titles match …`. 테스트는 `XJ_DATA`를 실제 스냅샷으로 지정하고 워크트리에 비공개 `.local/ledger.json`·`dll-audit.json`·`localization/workbatches`·`templates/*.local.json`을 복사해 실행했다(커밋 안 함).
- 최종 검사기로 조정 전 DLL을 다시 돌린 결과: `92f0e65` DLL(`7a3698cc…`)과 `e32e53d` DLL(`a69fc984…`)은 새 `ListTitle(null·"")` 검사에서 먼저 실패한다(`probe-prev92f0e65.log` `ArgumentNullException`(Parameter 'input'), `probe-preve32e53d.log` `NullReferenceException at TaskHooks.ListTitle`, 각 exit 134). 즉 `a038304`의 null/빈 값 가드가 없던 DLL은 최종 검사기를 통과할 수 없다.
- 장 번호 검사 자체도 틀린 값을 잡는다(커밋 안 함): 검수 값과 DLL을 함께 `支线·第六章·守阙旧事` → `지선 · 제6장 · 수궐의 옛일`로 되돌린 사본은 `Chapter caption drift`(`probe-negative3.log`)에서, 검사기 값까지 `제6장`으로 맞춘 사본은 `Chapter number: 支线·第六章·守阙旧事 -> 지선 · 제6장 · 수궐의 옛일`(`probe-negative3b.log`)에서 exit 134로 실패한다. 원문 표기(`第六章`)에서 기대 장 번호(`제육장`)를 계산하는 검사가 실제로 작동한다는 뜻이다.
- 배포 형태 패키지: `~/.cache/tmp/xj-v023-RCD7E0158/package-final4/`(7파일) + `package-final4.sha256`(사본 `.local/rc-evidence/v023-fix/`). **코드 커밋 `a038304`의 깨끗한 상태에서 빌드한 DLL 기준**이며, `package-final3/`(DLL `7a3698cc…`)와 비교해 달라진 파일은 `plugins/XianJie.Korean.dll` 하나뿐이다(카탈로그 `1374a68c…`·템플릿 `357cecfc…`·호환성 `30d4baef…`·지도 3장 동일). `package-final/`·`package-final2/`·`package-final3/`는 덮어쓰지 않았다.
- 재기록 분석(정적): 베이스 한패는 XUnity AutoTranslator가 `set_text`/`SetText` 대입 시점에만 번역하고, 이 플러그인의 `LateUpdate`는 감사 로그만 쓴다. 베이스 `KoreanUIFixes:574–638`(`LatePrefix`/`Sweep`/`Process`)은 5초마다 라벨을 훑지만 `HasHan(text)`가 참일 때만 자기 사전값으로 다시 쓰므로, 이미 한글인 우리 라벨을 한자로 되돌리지는 못한다(반쪽 라벨을 자기 값으로 덮을 수는 있음). `SelectLunTi` 디컴파일에는 안내 라벨 대입이 없어 postfix 이후 덮어쓸 코드 경로가 보이지 않는다.
- 재리뷰 판정: 게임에 들어가는 표시 코드에는 차단 문제가 없다. 남은 지적(주제 이름·Managed 경로·Watch 예외 고정·카운터 등록 순서·문서 문구)은 이 커밋에서 처리했고, 이 커밋의 DLL을 5090 실게임에서 확인해 그대로 배포 후보로 쓴다.
- NOT_RUN: `a038304` DLL(그리고 `e32e53d`·`92f0e65`)의 5090 실게임 확인(목록 칸 두 줄·배지·장 제목 `제육장` 표현)과 천겁 건너뛰기·혼돈도조 선택창·경계 상태·오도·폐관 감오, 프리팹 쉼표 전각 변형, 신규 구독·전체 진행, 의뢰·소문 탭의 실제 목록(캡처는 행 0). 실기 확인 커밋은 `3edae91` 하나다.

## RCD7E0158 · 2026-12-22 KST · v0.2.2 배포 완료

- 교차 리뷰 APPROVE 후 fix/xj-v022(9fc03e2 + 안내문) → main FF, 태그 [v0.2.2](https://github.com/silesfly/michangsheng-xianjie-korean-patch/releases/tag/v0.2.2) `2b193eeab78b87047179f0a7b4ca3adcede99357`. 원격 대조, GitHub 소스만 공개(추가 자산 0).
- tools/audit-han/build.sh f028d31: Release 경고·오류 0, package.py 엄격 검증, 실기 패키지와 7파일 전부 동일(9,806,750 B). DLL SHA-256 `cca8f051c694cb06f6541d62cfcab61a8b181f089b3dfc65c712f41f29cbe760`, 경로 오름차순 Workshop.sha256 지문 `980ac955799c06b23e42207b0d9afe5098991345484b64ba337ca971105491db`. fix/xj-v022 워크트리 .local/release_staging 보관. 일반 체크아웃 빌드는 Git 리비전(+9fc03e2…) 포함으로 제외.
- 5090에서 7파일 SHA·소유자·AppID·기존 Mod.bin 확인, 기존 항목 3858664520 단일 갱신 k_EResultOK. 공개 API visibility=0, 1797880084(04:08:04 KST), 9,809,372 B(메타 2,622 B 포함), 한국어 변경 노트 확인. 예약 작업 해제, v0.2.2 메타 단일 ACL 보관.
- NOT_RUN: 배포 중 게임 재실행(기존 f028d31 검증 사용), 신규 구독·구독본 SHA(5090 구독 폴더 없음), 전체 진행·다해상도. 다음: NpcDestinationSearch Placeholder 중문 힌트 1건과 PersonalRows null 가드 보완(비차단).
- RESOLVED: 9fc03e2 Plugin.cs:9 / csproj:6은 0.2.2, README.md:3,6,12,27 및 CHANGELOG.md:3 최신판 표시는 0.2.1 → 2b193ee에서 0.2.2로 일치.

## RCD7E0158 · 2026-12-22 KST · v0.2.2 2차 REJECT 수정 · 재리뷰 대기
- `fix/xj-v022`: 8999ef4 → 65f8d18(감오·개인 ID) → 60d7247(등록 설명) → **f028d318d231035134365e2a546a7ecafef8c9e2**(실기 진척도). DLL SHA-256 `cca8f051c694cb06f6541d62cfcab61a8b181f089b3dfc65c712f41f29cbe760`. 푸시·배포 없음.
- **RESOLVED** 8999ef4 HANDOFF:4–6, tools/audit-han/README:5,8–9의 혼합·등록 재생 주장을 철회한다. X:5776 / EngTranslatorMod:1011,1024–1026 / etc.txt:41–42,143,145–147 / KoreanUIFixes:654,676의 사념·설명 접두사와 `점 상승`을 DisplayPatterns.Insight와 WorldUiHooks.InsightDetail에서 처리. HookProbe는 IL 피연산자, 사전 중복값, 실제 SiXuEffect.Rewrite 재생.
- **RESOLVED** X:19851,20269–73의 Personal은 Definitions 밖이다. RegistrationHooks.ObserveRealm → RegisteredText.PersonalRows → Skill에서 현재 ID·동일 설명만 번역, 이름 보존. X:20542·20575 포함 1,621행을 Skill로 검증했다. X:20605 단독 ‘任意’ 제외, X:11107/13/17/60은 GetDesc1 완문, X:7565/21976은 실제 Items 설명·단계, X:19568은 등록 비급, X:19670은 CodexQuality로 정정. ToolTipsMag.cs:513의 `第5층`도 등록 공법에만 보정.
- `audit.sh f028d31` 종료 0. 731파일, 화면 회귀 차이 0바이트. 428곳 = 내부 21 + 표시 407 covered/bound, 미확인 0. 생성 25,361, 회귀 포함 48,871 = 완료 48,769 + 사용자 22 + 합성 격리 80. real2 누출 0/2,050, 합성 234/234, 전체 완료 76,665. 큐 0. Release·Han·HookProbe 경고/오류 0, 패키지 19,228·동적 4,136, 감사 29/29·pipeline 31/31, validate PASS CONTENT 6816 12412, 신규 중복 0. 증거 `.local/rc-evidence/v022-f028d31/`.
- 5090 양 실행 직전 /health loaded=false·nvidia-smi 학습/llama 없음, 승인된 유휴 검사 생략. 청람성 사본 1280×720, 최종본 Verified display hooks installed, BepInEx 오류/예외 0. `.local/rc-evidence/live-5090/v022/f028d31/`: time/space/cycle.png = LunDao 장면 201–203 [3,3]의 DaoDiscussionSettlement.AddInsights → 폐관 각 +960. note-*.png = 구형 패널이 없어 임시 QA로 실제 LingGuangMag.ClickLingGuangCell을 현행 폐관 라벨에 연결(구형 화면 아님). custom.png = CreatedArtRecipe.Build → SetPersonal → PassiveSkill 8500005 → ToolTipsMag.Show에서 청람비결, 5층·10800·20%. destinations.png = QA로 연 NPC 추적 목록. 게임·예약 작업 종료, 세이브 사본·QA 분리, 원 DLL `bf2aad0d0e4e95f3c50568409aa0a9c1fc27adf21632a184f7d39ab9024b96b4` 복구 확인.
- **PENDING/범위 밖** 목록 행과 달리 NpcDestinationSearch/Placeholder 한자 잔여(PanelHooks.cs:94,323 입력 필드 제외). TempObject/NewUIAutoToolTips/Label2는 화면 밖 y=9999.2. NOT_RUN: 자연 대국·구형 패널 자연 진입·실제 창작/저장·다해상도·독립 재리뷰. 선행 60d7247 QA에서 LunDaoSuccess.Init 후반 AddNpcWuDaoExp 예외가 있어 최종 검증은 감오 생성 메서드만 호출, NPC 결산 통과 아님.

## RCD7E0158 · 이전 8999ef4 기록 (현 후보 근거 아님)

- `fix/xj-v022`: a754b31 → `4e43a5e00b4a6dcb5e8d958eb1a7b02a67090540`(DLL·HookProbe·행 재생) → `977c9cc971f76896f8f74d6d019db8d57925d8ac`(신문·카드·임무 재생 증거 보강). 푸시·배포 없음.
- **RESOLVED** 이 절의 `1–10·201–203 제목 13`과 표시 408 수치는 카탈로그·정적 검사였다. v0.2.2 소스에는 논도 주제 선택(`SelectLunTi.Init`) 표시 훅이 없었고, 임무 훅(`d8f1528` TaskHooks.cs:21–24, 8 B 셀 setter)은 있었으나 합성 Mono 재현에서 호출자 transpile 선점으로 0회였고, 실게임에서는 임무 목록 장 제목에 한자가 남은 것으로 확인됐다. 실기 캡처 `.labels` 142건은 v0.2.1·v0.2.2 캡처 합계이며 두 화면이 없어 화면 번역 근거가 아니다. `fix/xj-v023-display`에서 두 화면과 논도 안내 절반형을 처리했으며 5090 실기 확인은 NOT_RUN이다.
- **RESOLVED** a754b31 HANDOFF:6 및 tools/audit-han/README:8–9의 표시 408개 통과·12종 근거는 폐기. X:5213–5219,24393–24399,26000에 따라 1–10·201–203 제목 13, 설명 312, 품계/효율 91개 검사. 혼합 출력은 수작업 표본이어서 근거 철회. H:32486 → 32069,33915–33918,34319,34385는 SetStatus가 아닌 CreateButton Row다. NPC 이름·칭호는 보존한다. H:6172 전투 안내 3종도 기존 카탈로그 사용.
- **이전 정적 대조, 사념 접두사·등록 경로 미검증**: X:19670은 도감 품계 읽기 두 곳, X:5776은 결산 수치가 아닌 설명 창과 `LingGuangMag` 경로다. H:39982,40024,40072는 PressLabel, H:40005는 Draw, 신문 구획과 본문은 별도 재생. H:32210,32280의 전송 성공문과 H:39123의 저장용 머리말은 표시되지 않아 호출 흐름 지문으로 보호한다. X:20911,20915는 서로 다른 수치가 같은 압축값인 손실만 재생하고 조·경 단위도 기존 용어로 처리한다. 상세: tools/audit-han/v022-exclusions.md.
- **이전 렌더러 통계(등록 경유 아님)** `audit.sh 4e43a5e` 종료 0 (체크아웃 검사기 977c9cc의 조립·채점 코드, DLL·HookProbe·Han 소스 동일, 재생성한 입력과 메타데이터 byte 일치). Unity 731파일·화면 차이 0바이트. 428곳 = 내부 21 + 표시 covered/bound 407, 미확인 0. 생성 25,351, 회귀 포함 48,861 = 완료 48,759 + 사용자 22 + 합성 격리 80. real2 누출 0/2,050, 합성 234/234, 전체 완료 76,655. 감사 큐·번역 큐 0. Release·Han·HookProbe 빌드 경고/오류 0, 패키지 조회 19,228·동적 4,136, 단위 29/29·pipeline 31/31, validate PASS CONTENT 6816 12412, 중복 신규 0.
- 증거 `.local/rc-evidence/v022-977c9cc/`, DLL SHA-256 `d364c0283f9324240dd6fcfe33205b2b2136482a42eba4427256227994c10e2a`. NOT_RUN: 이 DLL의 5090 실게임·화면 확인(로컬 디컴파일·IL·렌더러만 검사), 독립 재리뷰, 푸시·배포. 이전 실기는 별도 DLL의 기록이다.

## RCD7E0158 · 2026-12-22 KST · 이전 v0.2.2 감사 (아래 수치·실기는 25c3443 한정)

- `fix/xj-v022`: c87799e → e178a73(표시 4·내부 API 2, 이름 21행) → b4bd862(논도 복귀 방문자) → faec901(칙명 합성식) → `25c344335df1258eb6a071df7ea4e4b18ad0f157`(중복 지문 제거·근거 정리). 이 인계는 별도 커밋. 푸시·배포 없음.
- `tools/audit-han/v022-exclusions.md`: X:6714,6738은 호출자가 없는 TryCraft 공개 API로 선언·전달·참조 수 및 지문을 고정했다. X:20915는 BodyText 반환, H:7150은 CyEmail.GetContent 반환, H:24808,38575는 전투 준비 FpUIMag.Init의 HeTi 후행 npcName 훅. 원본 저장·전투 데이터 변경 없음.
- 이전 검토 생성기 gen4.py:253–261의 상수 李青云은 이름표의 青云 및 사본 고정 이름으로 확인되지 않았다. `qinglan/MCSSave/Avatar1/Slot0` NPC에서 조녹기·양의장광·진애심을 확인했다. 플레이한 Avatar2/Slot2의 저장 NPC가 아니라 **실행 중 이름표**로 세 조합을 재확인했다(`y-pool.names`). 21개 원문·경로 지문을 고정하고 실제 이름표 및 base.json으로 슬롯만 바꿔 H:20444 2, H:20621 16, H:20697 3 모두 complete. 원회귀 아카이브 보존. 이전 수동 검토 큐와 대조 결과는 `.local/rc-evidence/v022-25c3443/review-{original,verified}.jsonl`.
- **이전 기준, 현재 후보 근거 아님**: `audit.sh 25c3443` 종료 0. `XJ_CAPTURE`는 원본 체크아웃의 `.local/rc-evidence/live-5090/v021` 지정(첫 시도는 이 경로 누락). 731 파일, 화면 비교 0바이트. 426곳 = 내부 18 + 표시 408(covered/bound 408, 미확인 0). 생성 24,715, 회귀 포함 48,225 = 완료 48,123 + 사용자 22 + 합성 격리 80, 혼합·불변 0. real2 2,050 누출 0, 합성 패턴 234/234, 전체 complete 76,019. Release·Han·HookProbe 빌드 경고/오류 0, 패키지 조회 19,228·동적 4,136 PASS, 감사 단위 26/26, pipeline 31/31, validate PASS CONTENT 6816 12412, Duplication Guard 신규 0. 별도 msg 재생 257건 한자 0. 증거 `.local/rc-evidence/v022-25c3443/`.
- 실기 5090: 양 실행 전 :8080 loaded=false·GPU 학습/llama 없음, 승인된 유휴 검사 생략. 청람성 사본, 1280×720, 임시 QA로 논도 [3,3]·8000 결산, 3품·960점·오도 점수 +1, 폐관 설명, 객잔·보사 대화·거래 툴팁 확인. 0.82 머리표(279×27 / 300×30), 1.12 속성(328.5×57 / 345.6×66)에서 잘림 없음. 1.12는 QA가 SingleLife와 Current를 호출 중에만 임시 변경하여 손실 1 분기를 호출하고 finally에서 복구했다. 12장 라벨 942행 중 한자 0. `.local/rc-evidence/live-5090/v022/b4bd862/y-*.png` 및 restore.txt·live-state.txt. b4bd862 실기 DLL = 최종 감사 DLL SHA-256 `52428358a2a1e9984acd183089dd3394ada0fd9e961363c06272ce0cd5a3abfc`. 게임 종료·작업 해제·사본과 QA 분리·기존 DLL bf2aad0d… 및 설정 da453e18… 일치.
- 코드/문서 RESOLVED: c87799e HANDOFF:3–5와 v022-exclusions.md의 6곳·이름 미결은 위 근거로 해소. 같은 HANDOFF:4의 조립 차단 21개 외에도 score.py의 별도 패턴 차단 1건 확인. H:32731 실제 성공문과 달리 종전 inventory.py:81은 선택 분기 앞에도 숫자 12를 붙였다. faec901부터 행 지문과 실제 경지를 사용하고 두 분기 msg 검사 유지. c87799e HANDOFF:12의 이전 실기에는 없던 H:21489 칭호가 e178a73 논도 복귀 때 본편 NPCLeftSVItem(Clone) 4개에서 관측돼 b4bd862로 해결(복귀 6개 유력 산수). NOT_RUN: 자연 대국·전 경지/해상도·경매 우편/두 전투 준비 장면 실제 발화(디컴파일 및 렌더러 검증), 외부 TryCraft 호출, 독립 리뷰·게시.

## RCD7E0158 · 2026-12-22 KST · v0.2.2 표시 재감사 — 차단 유지

- `fix/xj-v022`, 기준 `9228135` → `1cf1097` → `bc8b3c4` → `0db5dc3` → `30a34ebeea85840847bafa2cf4f035c2d3597a39`. 92는 훅 등록 검토 건수, 73은 별도 생성 입력·리터럴 미충족 건수다. 원인: 기존 `Corpus.add` 및 real2의 지점 필드 공란, 복합 식 미생성, 비교 피연산자·인덱스 테이블을 표시 문자열로 센 경우. 원문 지문·경로와 생성 근거를 연결했다. 훅이 등록돼도 Status/Empty/Row가 실제로 건너뛰던 경우도 수정했다. 실제 호출 증거 및 제외 목록: `tools/audit-han/v022-exclusions.md`.
- `audit.sh 30a34eb` **exit 1**. 총 426, 내부 12→16, 표시 414→410, 입력 covered 341→410/uncovered 73→0. UI bound 143→404, 미확인 271→6(X:6714,6738,20915 / H:7150,24808,38575). 생성 24,745 전부 완료, 회귀 포함 48,255 = 완료 48,132·혼합 21·불변 0·사용자 슬롯 22·격리 80. 이전 혼합 6·불변 149 중 차단 155→21. real2 2,050 누출 0, 화면 비교 파일 0바이트. 연속 전체 감사 중 `0db5dc3` 전쟁 보도 1행이 불변이었으나 동일 DLL 개별 재현 및 `30a34eb` 전체 감사에서 완료(원인 미확정). 승급 메뉴를 이름으로 오인한 회귀는 `30a34eb`에서 수정하고 HookProbe 검증.
- 원문·이름 임의 번역 없음. 자동 큐 `.local/kopatch-queue/xianjie-v022-queue.jsonl` 0행, 별도 `xianjie-v022-review.jsonl` 21행은 모두 미확인 NPC 이름 李青云만 잔존. 저장된 결과와 21행 원문·경로·출력 일치 확인. UI 6곳과 이 이름 출처를 확인하기 전 자동 적용·릴리스 금지. 로컬 증거 `.local/rc-evidence/v022-30a34eb/`.
- Release, Han, HookProbe 빌드 경고/오류 0, HookProbe PASS(패키지 19,228 조회, 동적 4,136), 감사 단위 26/26·pipeline 31/31, validate PASS CONTENT 6816 12412. 패키지 DLL SHA-256 `cdbf035628640b46c7067d62c1929c0fd237c00f327f232cebe9c2c0efe1d467`. NOT_RUN: 5090 GPU 검사·실게임·신규 캡처·푸시·배포. 설치 DLL 변경 없음.
- 코드/문서 RESOLVED: `9228135` HANDOFF의 92곳 매핑 중 H:32411은 `ui-sites.json`에 목록 버튼으로 매핑됐으나 실제 H:32130–32157,33920–33928은 성공 시 메시지를 버린다. `30a34eb`에서 H:32154와 함께 호출부 지문 기반 내부 판정으로 정정. H:32089 목록은 유지. `9228135`의 H:5977 표시 판정도 H:5973 미사용 private 메서드 확인 후 `0db5dc3`에서 정정했다.

## RCD7E0158 · 2026-12-21 KST · v0.2.2 후보 — 릴리스 차단

- `fix/xj-v022` (기준 7f38dba, 구현 96c05b5 → c7f8511). 저장·결산 로직 변경 없이 최종 표시 훅 추가. 구버전처럼 사서/폐관 표시가 LingGuangMag만 거친다고 추정하지 않는다. SiXuTypeCell, UISiXuItem, UIBiGuanGanWuPanel, LunDaoSuccess.Init 및 DOTween 종료, LunDaoHuiHe에서 처리. 기존 패치가 날짜와 슬롯만 먼저 한글화한 혼합 문장도 처리한다. 공법 미리보기·폐관 시간·법칙 상태·목록은 사용자명과 실패 판정용 원문을 보존한다.
- **실기** 5090 :8080 loaded=false, 승인된 유휴 검사 생략. 청람성 사본, 1280×720, 진단 LogHan=true. QA에서 원본 논도 장면을 열고 검도 입력 [3,3], 오도 수치 8000을 넣어 LunDaoSuccess 결산을 호출했다(자연 대국 아님). 3품·960점·오도 점수+1과 폐관 설명 확인. 전후 고유 로그 3→1. 제거된 9128dd22는 남은 회합, b13b0951은 감오 설명과 SHA 대조. 공통 05739939는 로드 전부터 관측, 미확인. 진단 표본 도합 440→438 라벨, 한자 포함 3→0행. 게임 종료, 작업 해제, 테스트 사본·QA 분리, 기존 0.2.1 DLL bf2aad0d… 및 설정 da453e18… 복구.
- **글꼴** 객잔 신문 판매 56.5×30에 preferred 99×40.5, 대화 건너뛰기 200×25.4에 294×27, 이름 높이 25.4에 27. 해당 라벨 3개만 기존 축소 뒤 best fit을 켰고 공용 대화창은 종료 시 복구한다. 0.94 간판과 대화 본문 0.8은 이 표본에서 넘치지 않았다. 0.82/1.12 화면, 다른 해상도, 별도 SiXuManager(해당 씬 인스턴스 없음), 만렙 콜백의 실게임 발화, 자연 대국, 전 구간 NOT_RUN. Pretendard 또는 75% 축소가 직접 원인이라는 증거 없음.
- **검증** net472 Release·HookProbe·Han 빌드 경고/오류 0, HookProbe 12종×7행 84, 실제 제목 12·설명 288, 메시지 17(오류 접두사 16+NPC 데이터 부재 1) 표본 한자 0. 감사 Python 20, 파이프라인 31, validate PASS CONTENT 6816 12412. 파이프라인 31은 마지막 남은 회합 수정 전, 최종 패키지 빌드가 validate 재실행. Duplication Guard 전후 scan 그룹 46→46 신규 0(대상 check는 범위 불일치). 실기 DLL SHA-256 `01acb80b98df33d7a33273468b7dbb2fdd9c738f6e46c34bc7b6139db4654575`, 감사 아카이브 별도 빌드 `e9867c8168d5eed41ececcd1055c579ff8b5ee4ceb2a9d0a9c58c919ab7a38d0`.
- **audit.sh c7f8511 종료 1**: 426곳 중 내부 7→12(숫자 switch 5건), 표시 419→414. 입력 covered 323→341, uncovered 96→73. 기존 96 중 4개 내부, 나머지 92개는 신규 또는 기존 표시 등록에 매핑(입력 19 충족/73 미충족). 전체 UI 등록 143 확인, 미검토 271 차단. 이는 정적 경계 확인이며 실제 경로별 실행 증명이 아니다. 생성 24,343 전부 완료, 총 47,853 중 완료 47,688·혼합 6·불변 149·사용자 9·격리 1. real2 2,050 누출 0. 미검토 경계·미결박 입력·기존 회귀 문제 해소 전 배포 금지. 푸시·게시 없음.
- **증거** 원본 체크아웃 `.local/rc-evidence/live-5090/v022/c7f8511/`: d-*(전)·g-*(후) PNG/labels, diag*-audit.txt, metrics.tsv, display-96.jsonl, source-review.jsonl(미결박 73), regression-review.jsonl(검토 155), error-input/result.jsonl, final.log. 후자 2개 검토 목록은 바로 번역할 확정 큐가 아니다. 자동 KOPATCH 신규 번역 큐 0. 합성 입력·사용자 슬롯을 그대로 번역하지 말 것.
- **코드/문서 RESOLVED**: 7f38dba의 감사 README(커버리지 단락)와 sitegen.py:1082–1083의 NPC 주제 대입은 실제 XianTi.decompiled.cs:5771–5778 name1과 충돌했다. c7f8511 sitegen.py:725–728,1097 및 assemble.py:776–800에서 정정하고 UI 등록을 별도 차단 조건으로 추가했다. v0.2.1의 비차단 승인은 이번 후보에 적용하지 않는다.

## RCD7E0158 · 2026-12-21 KST · v0.2.1 실게임 검증

- 코드 c19ed7e, 7파일 9,788,830 B. DLL SHA-256 `bf2aad0d0e4e95f3c50568409aa0a9c1fc27adf21632a184f7d39ab9024b96b4`, Workshop.sha256 지문 `6050076875dc4ea33d77da3cce00e6dfe8b12b29bcaf2add34a2eb06e8fae085`.
- 5090 로컬 모드 폴더 백업 후 설치, 임시 QA와 청람성 세이브 사본으로 실행. BepInEx 0.2.1 및 Verified display hooks installed, Harmony 오류 0. 시작 씬의 조기 로드 요청은 QA가 거부했고 MainMenu에서 재시도 성공. 1280×720 메뉴·월드·청람성·객잔·일지 캡처에서 깨짐 없음. 표본 라벨 한자 0, 로그 Han residue 1, 타이틀 원본 이미지 한자 유지. 증거 .local/rc-evidence/live-5090/v021/c19ed7e-U8cjWIlt/rc19-*.png 및 live.log.
- 잔여 uncovered 96·혼합 6·불변 149 승인된 비차단. NOT_RUN: 신규 구독 및 전 구간·다해상도. 구독본 폴더 부재로 구독본 SHA 대조 NOT_RUN.
- **배포 완료**: main FF·태그 v0.2.1 `9e9215a439161c2cd1bf6131d14f55fb67ab97fe`, [GitHub 소스 릴리스](https://github.com/silesfly/michangsheng-xianjie-korean-patch/releases/tag/v0.2.1). 기존 두 버전은 태그만 있고 GitHub Releases는 없어 이번 요청에 따라 소스 릴리스를 만들었다.
- 기존 계정·v0.2.0 Mod.bin 지문을 대조하고 게임 내장 Steamworks의 StartItemUpdate/SetItemContent/SubmitItemUpdate로 기존 3858664520만 1회 갱신. k_EResultOK, 공개 API visibility=0, 1797837174(2026-12-21 16:12:54 KST), 9,791,452 B(7파일+2,622 B), 변경 내역 한국어 확인. Mod.bin은 v0.2.0과 동일, Windows v0.2.1 보관본 단일 ACL. 게임·예약 작업 종료, 임시 QA와 세이브 분리, 5090 로컬 설치 7파일 SHA 재검증 완료. 구독 시 로컬본 중복 주의. live-verified.sha256 지문 `4110327698217f0fcee24e2d3fa6e7a8ca298e7b40da167512df7be011fbc470`.
- 유휴 검사 미적용 승인. quser 콘솔 1 Active none과 별도로 대화형 Test-GameIdle.ps1 진단 IdleMs=14378891. none은 quser의 표시이며 스크립트 반환값이 아니다. 이전 실행의 구체적인 원인 미확정, 가드 수정 없음.

## RCD7E0158 · 2026-12-21 KST · synthetic 입력 apply 격리·라벨 누출 감사 실패·감사 사유 정정 (5e7e417)

로컬 `fix/xj-v021-RCD7E0158`, 코드 `5e7e4172677f8afd114537ee67f3595170a8a699`. 이 기록은 HANDOFF 커밋으로 추가했다. 5090 실행·푸시·업로드·새 번역 없음.

- **apply 격리:** `apply_rerun_next.py`가 `assemble.SYNTHETIC_REGRESSION`에서 `SYNTHETIC_QUARANTINE`(`960cc3934cc03c85`→`功法·鸿始·废丹（已领悟）`)을 명시 생성해, 저장된 `rerun-next-result.tsv` PASS 세그먼트 2행이 있어도 라벨을 조립/적용하지 않고 `KopatchLabels.Korean`에 넣지 않는다. 격리 시 `quarantined: true`·`quarantine_reason: synthetic-input`을 큐 행에 기록하고 `rerun-next-quarantined.jsonl`로 분리하며 `rerun-next-applied.jsonl`에서 제외한다. 라벨에 해당 synthetic 해시가 이미 있으면 쓰기 전에 실패한다. 메인 체크아웃 `.local/kopatch-queue/rerun-next.jsonl:1`에 두 필드를 추가하고 `rerun-next-result.tsv:2-3` `qa_status`를 `PASS`→`QUARANTINED`로 표시했으며 `rerun-next-applied.jsonl`은 12→11행, `rerun-next-quarantined.jsonl` 1행으로 맞췄다.
- **assemble 검사:** `assemble.py`에 `synthetic_label_leaks()`를 추가해 `SYNTHETIC_REGRESSION` 각 원문 SHA-256이 `KopatchLabels.Korean`에 있으면 `SYNTHETIC_LABEL_LEAK`를 출력하고 `check()`가 종료 1로 실패한다. 단위 회귀에 synthetic 라벨 누출 검출과 저장 PASS 결과 재적용(2회) 시 라벨 미복원·큐 격리 표시·quarantined 분리 검증을 추가했다(18/18).
- **재적용 확인:** 메인 `.local/kopatch-queue` 사본과 작업트리 라벨/workbatches/glossary 사본으로 `apply_rerun_next.py`를 실행한 결과 `KopatchLabels.cs` SHA-256 `fd9bdb272f187cbebd1fa404e2d7c4b79f4606dc0c7345dc96a4a59c7a909b56` 동일, synthetic 해시 `7a8c34f6…` 0건, `quarantined=1`·`ignored_quarantined_rows=2`·`total_applied=11` 확인.
- **검증:** `audit.sh 5e7e417` 종료 1. 실패 사유는 uncovered 96 + 혼합 6·불변 149(합 155건, `assemble.py:1086-1087,1130`)이다. `assemble.py gen/check` 수치: 입력 47,562 = complete 47,397 · mixed 6 · unchanged 149 · synthetic-input 9 · synthetic 1, generated 24,052 · regression 23,510, covered 323/uncovered 96, real2 입력 2,050(누수 0·사용자 슬롯 9·raw Han 9), indirect complete 305/excluded 220, 총계 complete 75,293 · excluded 2,049, 잔여 큐 untranslated 0·repolish 0. 감사 패키지 DLL SHA-256 `a800e4efa7d9c9782142cf239dae0a68167e70ce75cd2907922605254047a83a`, catalog `1374a68cd77bb14028a79b5aef363663b940e66430e0804e40d5af61fc738018`, templates `357cecfc2aabf47d2c8a2917a7466b0166b676939c3f97af3da9ecbfb02db21e`. Release net472 빌드 경고 0·오류 0, 작업트리 DLL SHA-256 `0c6f23017bed5556b91fb70639d78e0adb1dc5f8c1f39ed93f89c90d019cea87`; HookProbe 전체 PASS(80 직접 시그니처·52 호출점·13 등록·UI 56/99, 19,228 조회·4,136 동적 전개, 12,412 템플릿·33 효과, 맵 3 PNG); `validate.py PASS CONTENT 6816 12412`; Python 단위 31/31, 감사 단위 18/18; Duplication Guard `NO_NEW_DUPLICATION`. 수정 전후 C#·localization 변경 없음.
- **NOT_RUN:** 5090 실게임, 실제 Harmony 적용, Unity LoadImage, 독립 검토, 푸시·업로드, 신규 KOPATCH 번역.
- **코드-문서 충돌:** RESOLVED — `HANDOFF.md:12`·`tools/audit-han/README.md:70`이 `audit.sh` 종료 1을 uncovered 96만으로 적었으나 `assemble.py:1086-1087,1130`은 uncovered 외 실패(mixed 6+unchanged 149=155)도 종료 1 사유로 삼는다. 두 문서에 155건을 병기했다. PENDING 없음.

## RCD7E0158 · 2026-12-21 KST · 리뷰 P1 수정·RealmArtInfo 결박·synthetic 회귀 분리 (7f2d5d4)

로컬 `fix/xj-v021-RCD7E0158`, 코드 `7f2d5d48784ead3eea09f51dc992176f2f179a4e`. 이 기록은 HANDOFF 커밋으로 추가했다. 5090 실행·푸시·업로드·새 번역 없음.

| 감사 | 입력 | 완료 | 혼합 | 미번역(불변) | 사용자명 합성 | synthetic 회귀 | covered/uncovered |
|---|---:|---:|---:|---:|---:|---:|---:|
| 수정 전 (821b5dc, 6853c0c 감사) | 47561 | 47397 | 6 | 149 | 9 | 0 | 323 / 96 |
| 리뷰 수정 후 (7f2d5d4) | 47562 | **47397** | 6 | **149** | 9 | **1** | 323 / 96 |

- **P1·sitegen:** `KopatchLabels.cs:132`의 960cc `功法·鸿始·废丹（已领悟）`(`7a8c34f6…`) 항목을 철회했다(해시 260→259). 이 입력은 `sitegen.py`가 제작 아이템 풀(`ImmortalCrafting` recipes 등)을 `RealmArtInfo.Name`에 결박해 만든 가상 입력이었으므로, `assemble.py` `SYNTHETIC_REGRESSION` 회귀 1행으로 분리하고 7번째 필드 `synthetic`으로 `classify_row`를 고정해 출력과 무관하게 완료·미번역·실패 집계에서 뺐다(가짜 해소 금지). `sitegen.py`에 `realm_technique`/`realm_ability`/`realm_art_name`/`realm_art_desc` 풀을 추가하고 `item.IsTechnique` 분기는 `功法·`→실제 공법 이름·`神通·`→실제 신통 이름으로 각각 결박하며, `item.Name`(领悟《》)·`captured.Name`/`captured.Description`도 실제 `RealmTechniques.json` 이름/설명만 쓰도록 고쳤다. 14142 48행·14148 28행·19362 13행의 가상 입력이 실설정 입력으로 교체됐고 생성 입력 실패 0·잔여 큐 untranslated 0/repolish 0을 유지했다.
- **용어·문장부호·apply 가드:** `localization/glossary.json` `提升为`=`승진`은 물품 등급 상승 문맥(`XianTi.decompiled.cs:10000`, `DisplayPatterns.cs:235`)에 맞지 않아 `상승`으로 조정하고 직위 `升任`=`승진`은 유지했다. workbatch `XianTi.us_99df...` ` 提升为`도 ` 승진`→` 상승`으로 동기화했다. glyph 재삽입에서 생긴 `.；` 4행(07 3행·08 1행)을 `. `로 정리하고 `rerun-next-applied.jsonl`·메인 체크아웃 workbatches도 동기화했다. `apply_rerun_next.py`는 중복 raw_id·workbatch key·entry/segment id·result row_id·repolish key·label hash 덮어쓰기를 거부하고, glossary 용어 충돌을 workbatches·labels·glossary 저장 전에 검사하며, `.；`/`。；`를 정리한다. 감사 단위 회귀에 RealmArtInfo 결박·synthetic 격리·apply 가드·문장부호 테스트를 추가했다.
- **검증:** Release net472 빌드(작업트리) 경고 0·오류 0, 작업트리 DLL SHA-256 `4ddb2a57af524b2b1bddada400d0c995ab129afcff3dd2018759bfffaa639f1b`; `audit.sh 7f2d5d4` 감사 패키지 DLL SHA-256 `a800e4efa7d9c9782142cf239dae0a68167e70ce75cd2907922605254047a83a`, catalog `1374a68cd77bb14028a79b5aef363663b940e66430e0804e40d5af61fc738018`, templates `357cecfc2aabf47d2c8a2917a7466b0166b676939c3f97af3da9ecbfb02db21e`. HookProbe 전체 PASS(80 직접 시그니처·52 호출점·13 등록, 19,228 조회·4,136 동적 전개, 12,412 템플릿·33 효과, 맵 3 PNG). `validate.py PASS CONTENT 6816 12412`, 감사 단위 16/16, Python 31/31. `audit.sh 7f2d5d4` 종료 1은 uncovered 96과 혼합 6·불변 149(합 155건) 실패 때문이며(`assemble.py:1086-1087,1130`) 수치는 위 표/생성 완료 24,052·회귀 23,510(가상 회귀 1 포함)·real2 누수 0·사용자 슬롯 9·raw Han 9·총계 complete 75,293·excluded 2,049, 잔여 큐 untranslated 0·repolish 0.
- **NOT_RUN:** 5090 실게임, 실제 Harmony 적용, Unity LoadImage, 독립 검토, 푸시·업로드.
- **코드-문서 충돌:** RESOLVED — `tools/audit-han/README.md:44-49,51,53-60`의 이전 감사 수치·가상 입력 제외 서술과 이하 6853c0c 절의 960cc 라벨 추가·감사 수치(가상 입력 1건을 완료로 셈)가 수정된 `sitegen.py`/`assemble.py`/`KopatchLabels.cs`·`glossary.json`과 달라 README·HANDOFF를 이 절로 정정했다. PENDING 없음.

## RCD7E0158 · 2026-12-21 KST · KOPATCH rerun-next 12건 반영·용어/필터 정리·잔여 큐 0 (6853c0c)

로컬 `fix/xj-v021-RCD7E0158`, 코드 `6853c0cd70128800e1cb4b5e36f1a86aa3c71d0d`. 이 기록은 HANDOFF 커밋으로 추가했다. 5090 KOPATCH v3.2.4(Windows exe SHA-256 `f2ab5e9072b4b39e3e39e99a18988f2b8769c1074c9fb341e67dafdde8b7535a`, Linux `32cfe163447b642b1313a0b6e8a18d282e72e930f70a31f2d790245d4dd9b7bb`)만 사용했고 GPT/Claude/DeepSeek 번역은 쓰지 않았다. 푸시·업로드 없음.

| 감사 | 입력 | 완료 | 혼합 | 미번역(불변) | 사용자명 합성 | covered/uncovered |
|---|---:|---:|---:|---:|---:|---:|
| rerun-next 전 (41b6e75) | 47561 | 47396 | 6 | 150 | 9 | 323 / 96 |
| rerun-next 후 (6853c0c) | 47561 | **47397** | 6 | **149** | 9 | 323 / 96 |

> 정정(7f2d5d4): 위 완료 47,397건에는 sitegen 가상 입력 `功法·鸿始·废丹（已领悟）`에 추가한 라벨로 만든 가짜 해소 1건이 포함되어 있었다. 해당 라벨은 철회하고 synthetic 회귀로 분리했으므로 정본 수치와 설명은 상단 7f2d5d4 절을 따른다.

- **KOPATCH 실행:** finetuning 세션 종료(10:33 KST) 후 5090 :8080 `/health loaded=false`, controller `state=stopped`, lease 없음 확인. `translate --draft-split=on --polish --limit 40` 2회: 1차 12원문 17세그먼트 → `translated 17/17`, `review selected=17`; 2차 용어 미준수 3행(89f66#0·5c0514·ade715) → 3/3 PASS. exit 5·실패 행 없음. 1차 draft는 M4 `:11438` muse-glimmer-unc 3행 + 5090 `:8080` 14행, 2차는 M4 1행 + 5090 2행, 검수는 모두 5090 `:8080` gemma4-31b-kopatch. draft 회수 확인 `stopped=true free_mib=26966/26788`, 종료 후 reviewer를 controller로 정지하고 `/health loaded=false` 확인.
- **반영 (`apply_rerun_next.py`):** `rerun-next-result.tsv` 12원문/17세그먼트 PASS를 매핑 `pieces`로 재조립(글리프 `（）`·`；` 누락 0, 원문 앞뒤 공백 보존)하고 `check_pair` 통과. 960cc `功法·鸿始·废丹（已领悟）` → `공법·홍시·폐단（깨달음 완료）`를 `KopatchLabels.Korean`에 추가(해시 259→260). repolish 11행 교체: delivery `领取、交付宗务`→`수령, 종무 보고`, faction 4행 `诸宗共守`→`제종 공수`(2차 glossary 강제), mainline `主线酬谢`→`주선 보상`(뒤 공백 포함), promotion `승진`/`올랐습니다`/`승진`(2차 glossary), local-contract `HeTi.us_116cf...`→`20천영석`·`5천영석` 보존. `localization/glossary.json` terms에 `交付宗务`=보고, `主线酬谢`=주선 보상, `诸宗共守`=제종 공수, `升任`=승진, `提升为`=승진 추가. `assemble.py` repolish 필터를 mainline/faction 목표 누락만 검출하도록 수정하고 메인 체크아웃 비공개 workbatches도 동기화.
- **검증:** Release net472 빌드(작업트리·감사 아카이브) 경고 0·오류 0. 감사 패키지 DLL SHA-256 `839bf6fc02dd4d0c5f5f720fb58d4c222be4e48d3b5f389407c5b9d070f62658`(작업트리 직접 빌드 `0173d070a6e328f912c2d8b2175c8183be200e41e3a39f68315d76c1415c833a`, 경로 차이), catalog `9bafaa06408024b66e59e8dd7e6fe2c03ea59ee8de0188153cbb38c2b1b16c6b`, templates `357cecfc2aabf47d2c8a2917a7466b0166b676939c3f97af3da9ecbfb02db21e`. HookProbe PASS(19,228 조회·4,136 전개, 12,412 템플릿·33 효과, 맵 3 PNG). `audit.sh 6853c0c` 종료 1은 기존 uncovered 96 때문이고 수치는 위 표/생성 실패 1→0, real2 누수 0·사용자 슬롯 9, 잔여 큐 untranslated 1→0·repolish 10→0. `validate.py PASS CONTENT 6816 12412`(worktree·메인 workbatches), 감사 단위 13/13, Python 31/31.
- **NOT_RUN:** 5090 실게임, 실제 Harmony 적용, Unity LoadImage, 독립 검토, 푸시·업로드.
- **코드-문서 충돌:** RESOLVED — README:51,59의 현재 큐 262/71건과 65행 이전 라운드 서술이 실제 큐 0/0 및 수정된 필터와 달라 README·HANDOFF를 이 절로 정정. PENDING 없음.

## RCD7E0158 · 2026-12-21 KST · KOPATCH rerun4 반영·전투 조사 처리·잔여 큐 분류 (2c345be9)

로컬 `fix/xj-v021-RCD7E0158`, 코드 `2c345be986c0992e66a81a954aef694912baed31`. 이 기록은 HANDOFF 커밋으로 추가했다. 5090·푸시·업로드·번역문 직접 작성 없음.

| 감사 | 입력 | 완료 | 혼합 | 미번역(불변) | 사용자명 합성 | covered/uncovered |
|---|---:|---:|---:|---:|---:|---:|
| rerun4 전 (b91ef3a) | 47561 | 47392 | 6 | 154 | 9 | 323 / 96 |
| rerun4 후 (2c345be) | 47561 | **47396** | 6 | **150** | 9 | 323 / 96 |

- **rerun4 반영 (`apply_rerun4.py`):** `rerun4-result.tsv` 4원문/14세그먼트를 csv 인용·멀티라인 파서로 읽어 PASS 검증. 191 `c852...`은 `；` 분리 세그먼트 11개를 원문 순서로 재조립해 글리프(`【】`·`；`) 누락 0, 230 `31b6...`·231 `17c6...`는 원문 개행·太乙/混沌道祖 领域 설명을 그대로 복원해 `KopatchLabels.Korean`에 3해시 추가(256→259). 재조립 결과는 `rerun4-applied.jsonl`에 기록.
- **entry 1 war-attack:** `KoreanParticles` 헬퍼 추가(한글 받침 `(AC00)%28`, 숫자 0/1/3/6/7/8 받침)로 `이/가`·`을/를` 선택. `DisplayPatterns` 전투 패턴에 KOPATCH 공통 앞절 `{0}이 {1}을 공격, `을 적용하고 outcome별 기존 검수 번역은 유지(`공격, ` 뒤 기존 결과 문구). `Fallback`의 奉表/收复 공격 경로도 동일 헬퍼 사용. war-attack synthetic repolish 항목은 큐에서 제거. HookProbe에 헬퍼 4케이스+실제명 4케이스(`금홍검파가 죽산종을`, `능소검종이 청련선종을`, `화진교가 능소검종을`, `청련선종이 금홍검파를`) 회귀 추가.
- **잔여 큐 분류 (`rerun-next.jsonl` 12 = 전부 KOPATCH 재처리, `remaining-actions.json`):**
  - `untranslated` 1: `960cc...` `功法·鸿始·废丹（已领悟）` — stage1 격리 U+FF08/09; `kopatch_input.py` 글리프에 `（）`·`；` 추가로 `功法·鸿始·废丹`+`已领悟` 2세그먼트 입력 준비 완료(코드 처리 완료, 번역 재실행 필요).
  - `repolish` 10: delivery 1(`领取、交付宗务`→납품, glossary target `보고`), faction ending 4(`诸宗共守`→`제종 공수` 미해결), mainline reward 2(`主线酬谢`→`메인 보상`, target `주선 보상`), promotion 3(`升任`/`提升` 용어 결정 필요). 모두 KOPATCH 재처리/용어 지침 필요.
  - `rerun-local-contract` 1: `HeTi.us_116cf...` PASS가 `20千灵石`→`2만 영석` 수/단위 드리프트로 로컬 `check_pair` 거부; KOPATCH 재시도(수/단위 보존).
  - 코드 처리 완료: war-attack 1(entry 1), glyph split기 보강; 잔여 12건은 번역 재실행 대상. `rerun-4.jsonl`은 처리 완료 기록 보존.
- **검증:** Release net472 빌드 경고 0·오류 0, 감사 패키지 DLL SHA-256 `7c28f37d3916dc7d86c9871790540a6d33c1291f1783d8deffa63937770d7370`. HookProbe 전체 PASS(신규 조사·전투 테스트 포함; 19,228 조회·4,136 전개, 12,412 템플릿·33 효과, 맵 3). `validate.py PASS CONTENT 6816 12412`, 감사 단위 13/13, Python 31/31. 생성 실패 5→1행(960cc 1사이트), real2 누수 0·사용자 슬롯 9. 잔여 큐 untranslated 4→1, repolish 11→10.
- **NOT_RUN:** 5090 실게임, 실제 Harmony 적용, Unity LoadImage, 푸시·업로드, 잔여 12건 KOPATCH 재실행.
- **코드-문서 충돌:** RESOLVED — 직전 b91ef3a 절의 rerun-4 4건 미처리·큐 4/11·생성 실패 5행 설명이 rerun4 반영·전투 조사 헬퍼·잔여 분류와 충돌 → README·HANDOFF를 이 절로 정정. PENDING 없음.

## RCD7E0158 · 2026-12-21 KST · KOPATCH 2단계 결과 반영·재감사 (b23df4da)

로컬 `fix/xj-v021-RCD7E0158`, 코드 `b23df4daff77cf871749439c13936156d431ce47`. 이 기록은 HANDOFF 커밋으로 추가했다. 5090·푸시·업로드·번역문 직접 작성 없음.

| 감사 | 입력 | 완료 | 혼합 | 미번역(불변) | 사용자명 합성 | covered/uncovered |
|---|---:|---:|---:|---:|---:|---:|
| 적용 전 (7f8d571) | 47561 | 47089 | 41 | 422 | 9 | 323 / 96 |
| 적용 후 (b23df4d) | 47561 | **47392** | **6** | **154** | 9 | 323 / 96 |

- **적용(`tools/audit-han/apply_kopatch.py`, `KopatchLabels.cs`, `TranslationCatalog`/`ReviewedDisplay` 보조 조회):** `stage2-assembled` 252원문 = PASS 248 + 격리 4. PASS 248원문(372 PASS 세그먼트) 전건을 매핑 `pieces`+세그먼트로 재조립해 `stage2-assembled.jsonl`과 바이트 일치 확인, 글리프(`｜`·`【】`) 재삽입 누락 0. 슬롯 `{n}`→`@` 역변환 왕복 2(war-attack 격리 행) 확인. stage1 PASS 81행 중 stage2 rereview와 겹친 1행은 stage2 번역으로 대체해 untranslated PASS 258행(고유 해시 256 + 동일 원문 문맥별 override 2)을 추적 C# 해시 사전으로 반영, repolish PASS 70행 중 69행은 workbatch `ko` 교체(둘 다 로컬 worktree와 메인 체크아웃의 비공개 workbatches에 반영). 1행 `HeTi.us_116cf...`은 `20千灵石`→`2만 영석` 수/단위 불일치로 로컬 `check_pair`가 거부해 기존 검수 번역 유지, `rerun-local-contract.jsonl` 기록.
- **격리:** `.local/kopatch-queue/rerun-4.jsonl` 4행 = `c852...`(U+FF1B), `31b6...`·`17c6...`(필수 용어 `시간` 누락), `9719...`(thinking_exhausted + `{1}을` 슬롯 문법). stage1 격리 1행 `960cc...`(`功法·鸿始·废丹（已领悟）`, U+FF08/09)은 stage2 미포함 PASS 아님 → 적용하지 않고 잔여 untranslated 큐에 유지.
- **감사 결과:** 생성 입력 실패 295→**5행**(잔여는 모두 격리/미처리: 질리 2사이트 + 31b6 + 17c + 960cc). 회귀 실패 168→155(합성 reviewer-2903/verified 잔여). real2 2,050 누수 0·사용자 슬롯 9 그대로. covered 323/uncovered 96 변동 없음.
- **잔여 큐:** `xianjie-v021-untranslated.jsonl` 262→**4**; `xianjie-v021-repolish.jsonl` 71→**11**(용어 결정 반영 필터: faction 4·promotion 3·mainline reward 2·delivery 1·war 문법 1); `rerun-4.jsonl` 4; `rerun-local-contract.jsonl` 1. KOPATCH 입력·매핑 파일은 잔여분으로 재생성됨.
- **검증:** Release net472 경고 0·오류 0, 감사 패키지 DLL SHA-256 `615c0f4587f00d1abc48a7a52960c5fa34f9328cbf3084a913260e67a213403f`. HookProbe 전체 PASS(19,228 조회·4,136 전개, 등록 12,412 템플릿·33 효과, 맵 3 PNG; Unity LoadImage NOT_RUN). 감사 단위 13/13, Python 31/31, `validate.py` `PASS CONTENT 6816 12412`(worktree·메인 workbatches 모두). 1·2단계 PASS 번역이 실제 화면 입력을 해소했음을 감사 결과로 확인(생성 실패 잔여 5행은 전부 격리/미처리 사유).
- **NOT_RUN:** 5090 실게임, 실제 Harmony 적용, Unity LoadImage, 푸시·업로드, KOPATCH 잔여 재실행.
- **코드-문서 충돌:** RESOLVED — 직전 7f8d571 절의 큐 262/repolish 71·감사 47089/41/422, repolish 필터의 glossary 미반영, 격리 사유 미기록이 실제 적용 결과와 충돌 → README·HANDOFF·`assemble.py` 필터를 이 절로 정정. PENDING 없음.

## RCD7E0158 · 2026-12-21 KST · KOPATCH 입력 준비·용어 통일, 설정 필드 커버리지 확장 (7f8d571)

로컬 `fix/xj-v021-RCD7E0158`, 코드 `7f8d57195a47e64f9a501deccf6b198387c33922`. 이 기록은 HANDOFF 커밋으로 추가했다. 5090 실행·게임·푸시·업로드·번역문 직접 작성 없음.

- **A1 통일 용어 (glossary.json `terms` 추가, 빈도 근거):** `交付`=물품 26 workbatch 행 중 `납품` 15(58%) > `보고` 4·`전달` 4·`납부` 1·`건네` 2(base `材料交付`도 `납품`) → `"납품"`; 宗务·임무는 workbatch 8 + base 7행 합계에서 `보고` 7(47%) > `납품` 5·`제출` 1·`전달` 1·`완수` 1 → `"보고"`(`交付(宗务·임무)`). `掌门`=workbatch 13/13 표기 행 `장문`(0 `장문인`), base 단독 `장문` 256행/281회 vs `장문인` 11행/12회 → `"장문"`. `进阶`=workbatch 12/13 `진급`(0 `승급`), base 9행에도 `승급` 0 → `"진급"`. `晋升`=workbatch 13/13 `승급`, base 10/17 `승급`(0 `진급`), 합계 23행 → `"승급"`.
- **A2/A3 KOPATCH 입력 변환 (`kopatch_input.py`):** 원본 큐 보존, `*.kopatch-input.jsonl` + `xianjie-v021-kopatch-mapping.jsonl` 생성. `@` 슬롯은 순서대로 `{0}`,`{1}`로 변환하고 `raw_source`·원본 SHA-256·슬롯 `raw_offset`/`placeholder` 매핑 기록(repolish `@进攻@，...` → `{0}进攻{1}，...`, 슬롯 2개). GLYPH_UNSUPPORTED(`【】［］「」『』《》〈〉〔〕〖〗｜`)는 번역 세그먼트에서 제거하고 글리프 앞뒤 문맥을 세그먼트 행으로 분리하며, 매핑에 `pieces`(텍스트/글리프 순서)·`glyphs`(raw_offset)·세그먼트별 `template_source`/슬롯을 기록해 원문 글리프를 그대로 재삽입하게 한다(`】交付核对` → `交付核对` + prefix glyph 매핑). 현재 untranslated 262건 → 386행(72건 글리프 분리), repolish 71건 → 71행(글리프 1건·슬롯 2개), 매핑 333건.
- **B 커버리지:** 144 uncovered 중 48개를 실제 설정 필드 값으로 채워 **covered 323 / uncovered 96**(입력 0 79 + 리터럴 분기 누락 17), partial 0, 내부 7. `sitegen.py` 파서의 `}` 경계·중첩 괄호·else 분기 처리와 실제 설정 풀(기술/아이템 설명·제련로 레코드·발견 옵션/조사 기록·전투 기록/수배열·장·생산 라벨·사망 표시·지역/제련로/아이템 가격·작은 수치 등)을 사용했다. 리터럴 주입·범용 풀·가짜 값은 쓰지 않았고, 설정 필드가 아닌 런타임 계산·사용자 작명·조건 비교 리터럴 등 96개는 uncovered 유지. 새로 드러난 미번역 조각은 untranslated.jsonl에 추가했다.
- **v0.2.1 감사 집계:** 입력 47,561 = 생성 24,052(큐레이션 17,480 + 사이트 확장 6,572) + 회귀 23,509. 결과 **complete 47,089 · mixed 41 · unchanged 422 · synthetic-input 9**(X:1641 `天衍诀` 사용자명 슬롯 9행). real2 2,050 입력 중 비-사용자명 유출 0, 사용자명 슬롯 9, raw Han 9. **기준선 578cfec 완료 출력 변경 0/47,561**(회귀 보존).
- **대기열(메인 체크아웃 `.local/kopatch-queue/`):** `xianjie-v021-untranslated.jsonl` **262건**(설정 결박 새 입력의 미번역 조각 포함, 회귀 전용 합성/가짜 입력 제외), `xianjie-v021-repolish.jsonl` **71건**, KOPATCH 입력·매핑 파일 동시 생성.
- **검증:** Release net472 빌드 경고 0·오류 0, 감사 패키지 DLL SHA-256 `74efbf92d4bfd5b898baf1d351504386edffc36c5329c6abd6eadc1c58375fd7`(C# 변경 없음). 감사 단위 13/13, Python 31/31, `validate.py` `PASS CONTENT 6816 12412`. 전체 assemble gen·runner·check 실행 및 578cfec 기준선 비교 완료.
- **NOT_RUN:** 5090 실게임, 실제 Harmony 적용, Unity LoadImage, 푸시·업로드, 이번 라운드 HookProbe 재실행(C# 무변경), KOPATCH 번역 반영 후 재감사.
- **코드-문서 충돌:** RESOLVED — 직전 3dfa31e 절의 covered 275/uncovered 144·입력 46,751·큐 120, glossary 미기재, KOPATCH 변환 규칙 부재가 실제 도구/파일과 충돌 → glossary·`kopatch_input.py`·README·HANDOFF를 이 절로 정정. PENDING 없음.

## RCD7E0158 · 2026-12-21 KST · 교차 리뷰 지적 반영, 설정 전용 결박·검수 조각 조합 감사 (3dfa31e)

로컬 `fix/xj-v021-RCD7E0158`, 코드 `3dfa31ed2b70cde3fa9605e4f69609122c0ce2c6`. 이 기록은 HANDOFF 커밋으로 추가했다. 5090 실행·게임·푸시·업로드·번역문 직접 작성 없음.

| 동일 전수 감사 | 모집단 | 완료 | 혼합 | 미번역(불변) | 사용자명-슬롯 합성 | 종료 |
|---|---:|---:|---:|---:|---:|---:|
| `3dfa31e` v0.2.1 | 46751 | 46440 | 31 | 271 | 9 | 1 |

- **이전 879a42a 절의 커버리지 419/419·생성 26,669·큐 494 주장은 철회한다.** 리터럴 문자열 주입(입력 없는 22곳), 범용 수치 풀 대입(100곳/141홀), `Trail()` 구분자 `' → '` 오류, 494건 큐 중 349건 불가능 문장, 합성 예외로 문장 전체 면제, 수기 한국어 패턴 45개가 기존 검수 번역 306행을 덮은 문제가 실제 도구 동작과 충돌했다. 이 절이 정본이다.
- **커버리지(설정 결박 생성 증거만):** 한자 조립식 426 = 표시 419 + 검토 내부 7. covered 275, uncovered 144(입력 0 116 + 리터럴 분기 누락 28), partial 0. 홀은 대응 실제 설정 필드 값에만 결박하고 리터럴 주입·범용 풀·가짜 대표 입력은 없다. `cover()`를 실제 호출하며 수치 슬롯은 설정/레벨표 수치와 万/亿/兆/京 단위(1.2亿/1.5亿 등)를 포함한다. `Trail()`은 실제 `'  ›  '`이고 경매장 편지는 설정의 10개 경매 레코드를 짝지어 생성한다(수수료 `fee*1000灵石` 포함). 결박 불가 사이트는 uncovered로 남겨 감사가 종료 코드 1로 실패한다.
- **입력:** 생성 23,242 = 큐레이션 17,480(war 6604·gazette 4081·tasks 1360·own 1900·advancement 836·grid 94·other 2605) + 사이트 귀속 확장 5,762. 회귀 23,509 = 17,549 + 2,903 + `reviewer-verified` 1,007 + 리뷰어 `real2.py` 원본 실행 2,050. 전체 46,751행.
- **실제 유출(real2):** 2,050 입력에서 비-사용자명 슬롯 유출 **0**, 사용자명 슬롯 9행(X:1641 `天衍诀` 사용자 작명), raw Han 출력 9. 리뷰어가 지적한 228개 out-of-queue 누수는 기존 검수 조각 조합·패턴/훅으로 처리했고 새 한국어는 쓰지 않았다. synthetic-input 면제는 meta 6번째 필드의 명시적 사용자명 슬롯 하나만 남기고 문장 전체·어휘 기반 면제는 제거했다.
- **실패 잔여 302행:** 생성 134(사이트 귀속 129 = 보고서 38·기술명 36·아이템 15·기타 등, advancement 5) + 회귀 168(reviewer-2903 합성 101 + reviewer-verified 67). 불변 271·혼합 31. 0으로 보고하지 않는다.
- **기존 검수 번역 보존:** `DisplayPatterns.cs`의 879a42a 수기 한국어 45개 패턴 제거, 578cfec 기준 대비 기능/조회 조합만 유지. `ReviewedDisplay.cs`는 카탈로그·작업배치·기본 사전의 기존 검수 조각만 조합하며 새 한국어 문구가 없다. 578cfec DLL과 현 DLL을 46,751 입력에 각각 실행한 결과 **기준선에서 한자 없는 완료였던 출력이 바뀐 행 0**이다. `DisplayPatterns.cs:505` 다중행 분기 회귀 유발 변경도 되돌렸다.
- **대기열(메인 체크아웃 `.local/kopatch-queue/`):** `xianjie-v021-untranslated.jsonl` **120건**(설정 생성 실패 원문 조각만; 회귀 전용 합성/가짜 입력 제외), `xianjie-v021-repolish.jsonl` **71건**. 불가능 문장·과도한 비현실 수치는 제거했고(경매/급여/발견 보상은 설정 필드 값 사용), 감사 도구는 번역문을 쓰지 않는다.
- **검증:** Release net472 빌드 경고 0·오류 0, 감사 패키지 DLL SHA-256 `a631f861185062b37954233e6052b043abb9cc38ec01b0a984c54510e46b70b0`. HookProbe 전체 PASS(80 서명·52 호출점·13 등록, 19,228 조회·4,136 전개, 맵 3 PNG; Unity LoadImage NOT_RUN). 감사 단위 12/12, Python 31/31, `validate.py` `PASS CONTENT 6816 12412`.
- **NOT_RUN:** 5090 실게임, 실제 Harmony 적용, Unity LoadImage, 푸시·업로드, v0.2.0 이번 라운드 재감사, KOPATCH 번역 반영 후 재감사.
- **코드-문서 충돌:** RESOLVED — 이전 879a42a/9b571cf HANDOFF·README의 `covered 419·queue 494·생성 26,669` 주장이 실제 `assemble.py`/`sitegen.py`(리터럴 주입·범용 풀·수기 패턴)와 충돌 → 도구·README·HANDOFF를 이 절로 정정. PENDING 없음.

## RCD7E0158 · 2026-12-20 23:25 KST · 445a780 소비처 계약 감사 검증 (v0.2.1)

로컬 fix/xj-v021-RCD7E0158, 코드 445a78053349ebaabb5a899398a7f2d6ab4d715d (c8acb8c 다음 커밋). 작업 트리 clean, 중단 직전 미커밋 변경 없음. 이 기록은 HANDOFF 커밋으로 추가했다. 푸시·업로드·5090 실행 없음.

| 동일 정적 감사 | 모집단 | 완료 | 비표시 제외 | 미번역 | 혼합 | 이상 | 종료 |
|---|---:|---:|---:|---:|---:|---:|---:|
| 0b8554b v0.2.0 | 29945 | 23880 | 2047 | 3230 | 788 | 0 | 1 |
| 445a780 v0.2.1 | 29945 | 27896 | 2049 | 0 | 0 | 0 | 0 |

- 445a780 `tools/audit-han/score.py`: 합성식 면제 168건은 표시 162건·내부 키 6건 모두 `counts['total']`에 포함한다. 표시 162건은 `contracts.jsonl` 169개 사이트를 패키지 DLL로 실행한 결과(`contract_status`)로 판정하며 미번역·혼합·이상·소비처 누락은 ValueError/종료 1이다. 총계 밖으로 빼서 0을 만드는 구조가 아니다. 총계 밖 234개 보조 패턴도 unchanged/mixed면 종료 1이다.
- 445a780·0b8554b `bash tools/audit-han/audit.sh` 새 패키지 재실행. IL·consumers·inputs·inventory·indirect·pattern-lines·contracts·unity·mapping·images·patterns 13종 `cmp` 동일. 445a780은 residual 0·indirect-pending 0·screen-diff 0. 계약 162 완료+6 제외, 간접 305 완료+220 제외, 완문 3,821 완료, 보조 패턴 234 완료.
- 리뷰어 실설정 15,694건과 소비처 1,577건을 445a780 패키지 DLL·러너로 재실행: 한자 잔존 0·실패 0. 이전 4f2161b의 819건은 `previous-out`으로 재현된다.
- 빌드/검증: Release net472 경고 0·오류 0, 패키지 DLL SHA-256 `80d90c8098c0edd862e5f5ba90c1c53313a8bac246cbc2334496366be0428fa6`. HookProbe net8.0 경고 0·오류 0, 서명 80·호출점 52·등록 13·CoreSites 30/46/63·WorldSites 49/109/156·UI 56/99·패널 14/36·표시 리터럴 1,648/로드 1,770·조회 19,228·동적 전개 4,136, missing=0, 맵 3종 PASS. 감사 단위 6/6, Python 31/31, `validate.py` strict `PASS CONTENT 6816 12412`.
- `.local/kopatch-queue/xianjie-v021-untranslated.jsonl`: 0행. 445a780 감사 잔여와 리뷰어 실설정 재실행 모두 미번역·혼합 0이라 번역 대기 없음.
- NOT_RUN: 5090 실게임·실제 Harmony 패치·Unity LoadImage·후속 독립 검토·푸시·업로드. 표시식 162건의 임의 저장 데이터·모든 런타임 분기는 미검증.

## RCD7E0158 · 2026-12-20 21:14 KST · 교차 검토 REJECT 수정 / 합성식 분리 (구 4f2161b 기준, 445a780으로 대체)

로컬 fix/xj-v021-RCD7E0158, 코드·검사기 4f2161bcae2d5bb54083080780d0a18f6a86c390. 푸시·업로드·5090 실행 없음.

| 동일 정적 감사 | 모집단 | 완료 | 비표시 제외 | 미번역 | 혼합 | 이상 | 종료 |
|---|---:|---:|---:|---:|---:|---:|---:|
| 0b8554b v0.2.0 | 28138 | 23791 | 2041 | 1709 | 597 | 0 | 1 |
| 4f2161b v0.2.1 | 28138 | 26095 | 2043 | 0 | 0 | 0 | 0 |

- 새 패키지로 tools/audit-han/audit.sh 두 번 실행. IL·소비처·입력·출처·Unity 8종 cmp 동일. 25,833 - 합성 402 + 간접 525 + 완문 2,182. 완문만 보면 0.2.0 완료 115/미번역 1,565/혼합 502 → 0.2.1 완료 2,182. 정적 표본 및 호출 위치 단위이며 실제 화면·고유 문장 수가 아니다.
- 기존 제외 2,211 재분류: 데이터 663·Lua 631(백업 등), Core 137·HeTi 342(예외 226·로그 143·설정/키 등 110), 본편 직접 50·간접 220(로그·경로·내부 인수 등) 유지. DLC 양쪽 전체 2,708 IL 위치 및 소비 경로 고정, 제외 경로에 표시 호출 검출 시 실패. 분기·저장 뒤까지 자동 추적하는 완전한 데이터 흐름 검사는 아니다. 버전 간 제외 차이: 구버전 백업·메타데이터 3건 혼합, 반대로 본편 내부 ID 1건 제외.
- RESOLVED: f78e54d tools/audit-han/review.json:1155,1942,1530,1615,1846와 당시 인계 표가 Core:7845/8990,9528→10012,13905,9919 및 HeTi:835 실표시 조합을 입증하지 못했다. 합성 168개 중 162개 표시 관련, 6개 설정·조건·내부 키로 분류. 합성 402건 전부 번역/제외 총계에서 제거하고 별도 보조 회귀 유지. 다섯 경로는 약효 중첩·승급 결과·기술 제목·페이지·금단 설명으로 실제 설정 조립 검사. NativeTechniquePreviewPatch.Postfix 0x0600027f 표시 경계 추가.
- RESOLVED: f78e54d inventory.py:82 패널 근사와 WorldUiHooks.cs:342–351,386 / DynamicTextTranslator.cs:172–173 실제 분기 불일치. HeTi:591,610,12518,13799,13802,13947,14021,14031,14717,14755 등 완문을 팝업·선택지·페이지 분리 전 안내·레이블 경로로 나누고 입력과 경로 해시 고정. 독립 행 번역 보존, 미확인 단일 행 일부 치환 방지. 저장명·설명 예외 및 시간 초과 시 원문 유지.
- 패키지 7파일, DLL SHA-256 7c96bf819bb833f295e30f8836c34682db844d49ee4a92b4e544bd1eb93fec20. Release·HookProbe 경고/오류 0. 패키지 HookProbe 78 서명·52 호출·13 등록·19,228 조회, Core 46/HeTi 109 호출자. 단위 5+31, strict 6816/12412, Duplication Guard NO_NEW_DUPLICATION, 저장 화면 106건 대조 통과. 주 체크아웃 .local/rc-evidence/live-5090/v021/audit-4f2161b/audit.sha256 13파일 검증, SHA-256 6b6a630982ff84b033e554e18cf53a556dbec4d7cdbc1790b62f9113c26a9a5c.
- NOT_RUN: 신규 DLL 실게임·실제 Harmony 적용·Unity LoadImage·후속 독립 검토·구 .local/audit-han 재실행(원본 불변). 표시식 162개 전체의 모든 런타임 분기와 임의 저장 데이터 검증은 아님. 이전 39화면은 5480683에만 해당. 실게임은 리드 승인 필요.

## RCD7E0158 · 2026-12-20 20:10 KST · f78e54d 이력 (교차 검토 REJECT, 아래 표 폐기)

로컬 fix/xj-v021-RCD7E0158 코드·검사기 f78e54d53492e9ccf152d9bfb2280254543e9dcd. 5090 실행·푸시·업로드 없음.

| 동일 정적 감사 | 모집단 | 완료 | 비표시·추출물 제외 | 미번역 | 혼합 | 미확정 | 종료 |
|---|---:|---:|---:|---:|---:|---:|---:|
| 0b8554b v0.2.0 | 26381 | 23782 | 2209 | 271 | 119 | 0 | 1 |
| f78e54d v0.2.1 | 26381 | 24170 | 2211 | 0 | 0 | 0 | 0 |

- 양쪽 tools/audit-han/audit.sh 새 패키지 실행. IL·소비처·입력·출처 7종 cmp 일치. 25,833행 + 간접 525곳 + 조립 후 23행. 신규 5행 모두 이전 미번역→완료. 표는 정적 입력/호출 위치 단위이며 실화면 수가 아니다.
- RESOLVED: c784a2b RegistrationHooks.cs:308–312 접두 조건이 Bag/BaseItem.cs:106,249–251 및 Bag/SlotBase.cs:170–190과 불일치. 10000번 원문/번역 설명 뒤 물품·기술·비술 ID 접미문 처리. 미확인 설명은 완문 유지. DisplayPatterns.cs:292–312는 TuPo/BigTuPoResultIMag.cs:129–140 및 JieDanData 143·144 확인 후 영근 없는 설명 허용.
- RESOLVED: c784a2b DisplayPatterns.cs:268,275,323 및 WorldUiHooks.FightLine이 localization/exclusions.json:77 직접 작명 보호, XianTi:1859,1901–1906,20465와 KoreanUIFixes:368–386에 어긋남. AddText 중복 훅 제거. ShowScroll의 이름 읽기 2곳만 등록 ID와 원명 대조. 창제 ID 및 파생 레벨 제외. 사용자명 青岚城은 한자 보존이 정답이므로 표와 별개로 검사. 본편 KoreanUIFixes.dll SHA 2137697b3429844c711b8e33552d049e9bc257b6e3fb131d02ed71b07a8df802 확인 후 순수 AddTextPrefix로 피해·회복(-375→375) 완문 대조. 본편 포매터 미설치 시 애드온이 전투 문장을 대신 번역하지 않는다.
- RESOLVED: c784a2b review.json 잘못된 근거 6곳을 UIBase.cs:47,59, UINPCData.cs:673,731, GUIPackage/Skill.cs:973,1010으로 정정 및 원문 대조. 제외 수 변화 없음.
- 패키지 DLL SHA-256 1fde0d068a2cff0a1451d509350433e1d25c7455054a5d6fd370b7217df6298f. Release·HookProbe 빌드 경고/오류 0, 패키지 HookProbe 78 서명·52 호출·13 등록, 56개 메서드·94개 표시 읽기, 19,228 조회. 감사 단위 4 + Python 31, strict 6816/12412 통과. Duplication Guard NO_NEW_DUPLICATION. 주 체크아웃 .local/rc-evidence/live-5090/v021/audit-f78e54d/audit.sha256 11개 검증, SHA-256 bc78f393c1e9aa4048912a2ad28f9c25a0ce16f63626dc93e5022e2ff368161e.
- 신규 DLL 실게임·실제 Harmony 적용·Unity LoadImage·후속 독립 검토 NOT_RUN. 이전 39개 캡처는 5480683만 해당. 다음 실행 전 리드 승인 필요.

## RCD7E0158 · 2026-12-20 19:42 KST · c784a2b 이력 (후속 리뷰 REJECT, 아래 표 폐기)

코드·테스트·감사기 cd95ed1d41a3cb4dd3eda95928e5df8aad5e0250. 로컬 fix/xj-v021-RCD7E0158. 5090 실행·푸시·업로드 없음. 실게임은 리드 승인 대기.

| 동일 정적 감사 | 모집단 | 완료 | 비표시·추출물 제외 | 미번역 | 혼합 | 미확정 | 종료 |
|---|---:|---:|---:|---:|---:|---:|---:|
| 0b8554b v0.2.0 | 26376 | 23782 | 2209 | 266 | 119 | 0 | 1 |
| cd95ed1 v0.2.1 | 26376 | 24165 | 2211 | 0 | 0 | 0 | 0 |

- 양쪽 tools/audit-han/audit.sh 새 패키지 실행. IL·소비처·입력·출처 파일 7종 cmp 동일. 25,833행 + 간접 525곳 + 조립 후 18행(조우 13·영전 4·배달 1). 판정 단위는 고유 문장이나 실화면이 아님. 이전 26,358행만으로는 완문 누락을 감지하지 못했다.
- RESOLVED: ae0a5a9 tools/audit-han/review.json:1068–1077의 중복 로그 근거와 jsonData.cs:1367–1368, UIPopTip.cs:120 충돌. @101은 로그, @127은 표시이므로 제외 취소. 9842를 붙인 팝업 완문 번역 확인. 간접 221곳 전수 재검토 결과 220곳 유지(로그·버퍼 194, 경로 15, GlobalValue 11). 직접 근거 60곳과 선분류 로그 7곳도 대조. 소비처가 UI이거나 사유와 불일치하면 제외 불허. 두 진단 분기·버퍼는 고정 빌드의 수동 근거를 병용한다.
- RESOLVED: 이전 포맷 조회만으로 확인하지 못하던 UILingTianPanel.cs:91,107 최종 수치와 HeTi:12086–12093 선택 결과+보상에 완문 훅·검사 추가. HeTi:40462 배달 수량을 호수로 표기한 DisplayPatterns.cs:239는 권수로 정정. 진단 1,024건 이후 중지.
- 패키지 DLL SHA-256 14d27b3585576ca2542f5914495a8e3b0abc3e06341315ab2d3fda1a6bb41d18. Release/HookProbe 경고·오류 0, 패키지 HookProbe 서명 79/호출 50/등록 13, 신규 표시 연결 11개 점검, 19,228 조회. Python 31 + 감사 4 통과, strict 6816/12412. 주 체크아웃 .local/rc-evidence/live-5090/v021/audit-cd95ed1/audit.sha256 11개 검증, SHA-256 a3b544eb4a8695d10211dce53a41be5a60751128d4730e7ac368e2908e1ec4b3.
- 이 수치는 정적 판정이며 저장된 편지·장비의 임의 조합, 동적 호출 전체, 신규 DLL 실게임·Unity LoadImage·후속 독립 리뷰는 NOT_RUN. 이전 39개 캡처는 5480683만 해당. 원본 .local/audit-han 및 공유 사전은 그대로 유지했다.

## RCD7E0158 · 2026-12-20 18:14 KST · fb10ff0 이력 (독립 리뷰 REJECT, 아래 표 폐기)

로컬 fix/xj-v021-RCD7E0158, 코드·도구 fb10ff058c029c83c3e05d29c6ef8dadd8de493b. 원본 .local/audit-han 및 원본 데이터·공유 사전 무수정. 5090은 이번 지시로 실행하지 않음. 다음 게임 실행 전 리드에게 보고하고 승인을 기다릴 것. 이전 39개 캡처는 5480683 근거이며 이번 DLL의 런타임 보장이 아니다.

| 동일 정적 감사 | 모집단 | 완료 | 비표시·추출물 제외 | 미번역 | 혼합 | 미확정 | 종료 |
|---|---:|---:|---:|---:|---:|---:|---:|
| 0b8554b v0.2.0 | 26358 | 23782 | 2210 | 247 | 119 | 0 | 1 |
| fb10ff0 v0.2.1 | 26358 | 24146 | 2212 | 0 | 0 | 0 | 0 |

- 양쪽 `bash tools/audit-han/audit.sh <commit>` 실행. IL·기본 25833행·간접 525곳·각 입력과 출처 파일 cmp 일치. 행/호출 위치 기준이며 고유 문장 수가 아니다. v0.2.0 보관 배포본 80c26073f15cb82dba89034a6dbba4edaf66d1f5bdf23249bc983a19e89f0040과 태그 재빌드 d4b31345cb7ddfd232870953be84b23f22f594e7234080068b7d4473750c9e43은 바이너리는 다르지만 기본·간접 번역 출력 전체 cmp 일치. 현재 패키지 DLL c39cb03d48bd751b4f37f81a14da55fae86c6f49a332e27d88f7bb97da9ae6d1.
- 변경 전 e79b377 inventory/score도 같은 IL·Unity·출력으로 별도 재생(Program.cs 동일). 기본 완료/제외/불변/혼합: 0b8554b 23521/1821/327/164, fb10ff0 23842/1823/168. 간접 별도 미해결 264/221, 둘 다 종료 1. 표는 e79b377의 누락된 간접 합산 및 근거 대조를 보완한 판정이다.
- review.json: 분기·배열·별도 인수 75, 키·포맷 혼입 51, 완성 전 조각 37, 판정·설정 키 5의 가상 결합 168건. 입력·전 출처·원문 줄 SHA 및 동일 DLL 실제 구성 리터럴 499건(번역 493/기존 제외 6) 대조. 실제 UI 문자열에는 이 제외를 적용하지 않는다. 간접 259곳 중 38곳(35종) PanelLabels 해시 번역, 221곳은 로그·로그 전용 버퍼 195, 경로 15, GlobalValue 추적 인수 11. 게임 지문·메서드·IL 위치·문구 해시 고정. 이전 제외는 기존 점수기처럼 불변일 때 판정하므로 버전별 차이 있음.
- 원본 점수기와 ImmortalAddress.Speech 보존 계약 충돌은 tools에서만 해결. 토큰 개수·종류와 허용 3문맥 검사 후 명칭을 렌더링한다. 원본 점수기 자체를 고친 것이 아님. HookProbe(71 서명, 45 호출, 19228 조회), 감사 단위 3건, Python 31건, strict 6816/12412 통과. 731파일·106화면 기록 대조. 주 체크아웃 .local/rc-evidence/live-5090/v021/audit-fb10ff0/audit.sha256 11개 검증, SHA-256 22835cf11b5366461108991bf748c9f2e17628e3f1a564c4161bd4ada39d3cdb.
- 정적 완료는 순수 번역 호출에 한정. 간접 참조의 최종 UI 연결·동적 분기 전체·동부 실진입·신규 DLL 실게임·독립 검토 NOT_RUN. 푸시·업로드 없음.

### 아래는 이전 감사 당시 이력

## RCD7E0158 · 2026-12-20 17:31 KST · 감사 미통과, 배포 금지
로컬 fix/xj-v021-RCD7E0158. 02c0c40 표시 패턴·도감·패널 및 tools/audit-han, b8113c8 배포 리소스 금지 준수, 5480683 HookProbe 서명 구분, e79b377 간접 IL 추적. 원문과 공유 사전, 원본 .local/audit-han 도구는 변경하지 않음. 02c0c40은 내장 리소스로 패키징 실패하므로 사용 금지. 검증 패키지 **5480683** DLL SHA-256 f8f02959544d15149e6b41af2249383bea18cd622ba66bf1d51d47b90f4a8ba3 (작업트리 직접 빌드와 경로 차이). 7파일 패키지, 별도 QA DLL·세이브 미포함. 빌드 경고/오류 0. 해당 패키지 HookProbe 71 서명/45 호출/13 등록, 19,228 조회/89 세로 이름, 4,136 전개 통과.

- 원본 bash .local/audit-han/audit.sh 5480683: 종료 1. 원본 scorer 재실행도 1. 25,833 중 23,589 완료, 2,001 불변, 243 혼합(모두 보존해야 하는 {玩家称呼}), 이상 0. cffa021 대비 불변 216 감소. 원본은 메타데이터/백업/내부 키도 불변 실패로 셈. 토큰이나 식별자를 바꾸지 말 것.
- XJ_QA=Managed와 base.json을 담은 디렉터리, XJ_ASSETS=Unity 스냅샷, XJ_CAPTURE=원본 체크아웃 .local/rc-evidence/live-5090/v021, UNITY_PYTHON=UnityPy 환경을 지정해 bash tools/audit-han/audit.sh 5480683: 단독 재실행 종료 1. 완료 23,842, 비표시 근거 1,823(데이터 663/Lua 631/Core 137/HeTi 342/게임 직접 50), 혼합·이상 0, 패턴 168 미확정. Text 790/TMP 29/live 21 입력 잔여 0은 전역 화면 적용 증명이 아님. 731파일, TMP 51 중 과거 미해결 15는 빈 값 7/ZWSP 5/Option A 3. screen-diff 0. pattern-review.tsv는 가짜 조합 원인 분류이지 실표시 면제 아님. 실제 분기·키·포맷·메시지 조립을 별도 확인할 것.
- e79b377 간접 정적 참조 추가: 동일 Unity 스냅샷 재사용, 기존 입력 cmp 동일, 192메서드 525곳(424종) 중 단독 조회 미해결 259곳(243종), set_text 직후보 29곳 잔류 0. gate 종료 1 유지. reflection/동적 dispatch·문맥·실화면은 미확정. 최종 도구 통합 재실행, 전체 Python/strict 재실행, 독립 검토 NOT_RUN.
- 5090 session 1 유휴 300초 이상에서 창 모드. g3 후보5: 선로장명 목표/장소/검증 0/2와 두 행/선적전 수락창 표시 한자 0, 비표시 도감 3자씩. h1/i1/j1 검증 패키지: 970100 선계·975102/976110 영계. h-codex 직접 연 만상도감, h-intro/loc/p2/p3/hall, i-city/inn/journal/task/talk/book/paper/sec1–6/storeopen, j-intro/choices/north/final 포함 캡처 39개 모두 활성 라벨 값 한자 0. 그림 로고 제외. j-cave/dwelling은 북성에 머물러 동부 검증 실패. 물품… 원제보 미재현, 종문 상세/전투/자연 진행 NOT_RUN. 4회 모두 종료 및 원복. 게임·작업 0, 실경로 세이브·모드·QA설정 없음, 160/168/61/p7 75 일치. 원격 임시 1,636파일 보존.
- 주 체크아웃 .local/rc-evidence/live-5090/v021/verification-5480683.md 및 evidence-next.sha256 (159개 검증, 매니페스트 be51a99ab9448014e350e34f330219e89b0c74ccdc323df43495f432528c8f13). 이전 screen-counts.tsv는 확장됨. 미푸시·미업로드.

### 아래 16:21 기록의 후보 5 미실행 및 69개 서명은 당시 상태

## RCD7E0158 · v0.2.1 작업본(9570593 기준) — 실게임 부분 검증, 배포 금지

2026-12-20 16:21 KST · fix/xj-v021-RCD7E0158 로컬 a0b81b2. 기존 5d25bab의 연결 장애는 해소. 후보 5 DLL SHA-256 11de463851d50c7ad1a1769fecb837d0f97679cff7ab0de3683bc5781edc7067. Managed 168개 Release·HookProbe 경고/오류 0, 69개 시그니처·45개 호출 검사·19,228 조회·89개 지명·4,136 동적 전개 통과, 검사 말뭉치 missing=0. Python 31 OK·strict 6816/12412(후보 3 시점, 이후 C#만 변경). 새 패키지·독립 검토·전체 원시 리터럴 분류 NOT_RUN.

- 원본 XianTi.ImmortalWorld.json domains/nodes 기준: 975102 청람성과 976110 현황천성은 **모두 영계**(kind=spirit). 아래 ‘선계 976110’은 과거 오기. 실제 선계는 태초선역 970100도 별도 사본으로 실행했다.
- 본 저장소 주 체크아웃의 .local/rc-evidence/live-5090/v021/{verification.md,screen-counts.tsv,v021.sha256}. 증거 목록 186개 검증, 목록 SHA-256 42d874b46d4b5b5d92363242067ccaeb8bb37ce77ea20307910041da290ef1fa. 5090 세션 1 숨김 QA 보조 DLL로 사본 로드 및 UI 호출. 실제 진행·전투 승리 검증 아님. 후보 2 c-spirit/task/city/inn/talk/book/paper/sec1~6/store/shop, d-intro/choices/immortal/north/final, 후보 4 f-world/terrace 스크린샷에서 한자 0. 화면에 안 보이는 TuJianPanel 탭 만象图鉴 3자는 활성 라벨에 남음. 기존 v020의 공유 UI 제외 판단은 현 범위에 적용하지 않는다. 실제 탭을 열어 판정 필요. HeTi 32979 보라색 고단계 요수 던전, 32833/32985 녹색 판정: 연기 초기 확인. ‘물품…’ 미재현.
- 후보 4 f-intro/p2/p3 선로장명 조사 진행도 포함 본문 및 f-hall 선적전 수락 질문에 한자 잔류. 후보 5에서 조합식·완문 수정 및 회귀 통과. 16:21:09 세션 1 입력 IdleMs=0으로 설치 전에 중단. **후보 5 실게임 NOT_RUN**. 다음에 5분 유휴 확인 후 태초선역 campaign 두 페이지·선적전·동부와 앞서 본 장면 재검증. 임시 QA·저장·증거 배포 금지.
- 16:21:26 cleanup-v021.txt: 게임·예약작업 0, 라이브 저장/테스트 모드/QA 설정 없음. Managed 168, Workshop DLL 61, 임시 입력 160, 원본 p7 75 지문 일치. Windows %TEMP%\\XJ-RCD7E0158-v021-guard 1,022파일과 Linux $TMPDIR/xj-v021.4tkUmhQg 작업트리·빌드 보관. 삭제·푸시·업로드 없음.

### 아래는 초기 중단 당시 기록(현재 상태는 위 참조)

### 5090 재개 시 참고 (ad136d4 + 7797ebb)
- 2026-12-20 15:07 KST 세션 1에서 Paseo(Chrome_WidgetWin_1) 전경, 입력 없음 807,187ms. 이전 desktopOrSteam 판정은 폐기. tools/Test-GameIdle.ps1 (SHA-256 6c098e2ce51563577ebc515e38070b56fee0fdc2b4c5babb49f8468ec6074482)을 대화형 세션에서 실행해 Ready가 참일 때만 진행한다. Win32 GetTickCount와 GetLastInputInfo를 사용한다. 제목은 -IncludeTitle로 로컬에서만 기록한다.
- Windows %TEMP% 아래 XJ-RCD7E0158-v021-guard 전송 도중 5090이 Tailscale offline, SSH 시간 초과. Windows 게임·설치본·세이브 경로 변경 없음. 3개 숨김 가드 작업은 해제. 연결 복구 후 임시 폴더 부분 전송분 확인 필수. .local/rc-evidence/live-5090/v021/idle-guard.txt 참조. NOT_RUN: 모든 실게임 화면, 라벨 출처, 런타임 한자 수, 원격 임시 파일 최종 대조. 로컬 전용 QA 보조 DLL은 배포 금지.


- HeTi 18729에서 지명 한 글자마다 개행 → DynamicTextTranslator.Format에서 먼저 결합해 ImmortalWorld.name 완전 일치 후 세로 표시. 미완성 조합은 원문 유지. HeTi 11950–11972 의뢰 완문과 39618–39653 Press.Talk·Option 표시 경로 보완. 제보의 攻城魔兽와 양 기기 ImmortalLocalMaps.json:13729의 攻城魇兽는 별개로 검증. 번역표 추가 없음. 본편 3827506524와 공유 사전은 변경하지 않음.
- Managed 168개 대조, Release·HookProbe 경고/오류 0, DLL SHA-256 11f8b0bb37879a03f90d0e38b96086c29af867bf7a8a9a26829834ecd23849c6. 기존 19,228건(호칭 변수 243건 전개), 89개 세로 지명, 제보 선택지와 조우 6종 표본 통과. 원시 한자 ldstr 중복 제거 합계 5,593종은 표시 전수 번역 수가 아니다. 진단은 [Diagnostics] LogHan=false 기본, 활성 라벨을 15프레임 간격으로 샘플링해 타입과 SHA-256만 로깅한다.
- .local/rc-evidence/live-5090/v021/{HookProbe.txt,missing.txt,preflight.txt}. p7 사본 두 개의 영계 975102·선계 976110 진입값 준비. 5090 세션 1 전경 가드 불통과로 중단, 입력·설치·실행 없음. NOT_RUN: 실제 진입·모든 화면·로그·라벨 출처·전체 에셋/조합식 분류·Python 회귀·패키징·독립 검토. 전용 전경 확보 후 재개.

## RCD7E0158 · v0.2.0 Steam 창작마당 갱신 완료

- GitHub `v0.2.0` = `0b8554bcec34f25fd7e234754994b1e84ba0e645`. 2026-12-20 08:14:14 KST 공식 업로더에서 기존 계정과 원본 메타데이터(아래 v0.1.0 지문)를 대조해 **기존 ID 3858664520**에 1회 제출했다. 새 항목 생성 없음. 08:14:18 콘텐츠 갱신, 08:14:19 Steam 로그 OK.
- GetPublishedFileDetails POST 200: `result=1`, `visibility=0`, AppID 1189490, plugin, `file_size=9620422`(7파일 9,617,800 + 메타데이터 2,622), `time_updated=1797722058`. 익명 웹 최초 429 후 08:15:37 HTTP 200. 필수 2824349934·2826780370·3800759391·3827506524만 표시, Next 2824845357 없음. Steam의 Duplicated Request 4건은 기존 의존 관계 재추가에 대한 응답이다.
- 08:16:22 5090 게임·작업 예약·업로드 스테이징·임시 경로·라이브 저장·로컬 패치 없음. 실행 메타 3개 별도 보관. 차기 업데이트에는 양 기기 비공개 보관소의 `v0.2.0/Mod.bin`(SHA-256 `5e3532e957f569a7388ea45cbb2efe02786f96f76226d72a90270b6c8b99e384`, Windows 단일 ACL·Linux 0600)과 동일 계정만 사용한다. 이전 원본도 보존했다.
- 근거 `.local/rc-evidence/live-5090/workshop-publish-v020/` 13개 검증, evidence.sha256 지문 `806f4c8b2efac2d00ad888e693ec6b562ad0884ec93ab36411445099f31fc9ed`.
- **PENDING:** 기존 Steam 설명의 [주요 내용] 18,957개는 v0.1.0 수치다. 이번 제출은 설명을 유지했다. v0.2.0 strict 및 HookProbe 기준 19,228건으로 다음 설명 수정 시 정정한다.

### v0.2.0 빌드 및 실게임 검증

기준 c83ae31 이후 변경분. 일반 6,816건 + 템플릿 12,412건 = 19,228건. 09 후보 447건 중 비표시 176건, 수록 271건(복원 130·동적 141). v0.1.0의 6,545건 중 6,544건 동일, 08의 母만 암→암컷. 템플릿 바이트 동일.

**2026-12-20 · v020 실게임 부분 검증.** 실제 Managed 168개 대조 후 독립 Release 빌드 2회에서 7파일이 일치했다. DLL SHA-256 `80c26073f15cb82dba89034a6dbba4edaf66d1f5bdf23249bc983a19e89f0040`. 5090 실게임 스모크 PASS(p7 저장 사본): 메인·슬롯·공법창, HUD 5종(태허수연·태허 법칙·비법기원·수위 은닉·개파전도), 대도본원, 신통 5단계 본문(`NativeSkillGrowth`), 비승 신화 임무·추적기(리터럴 `\n` 없음)를 확인했다. BepInEx·Unity 로그 오류·예외·애드온 경고는 0건이다. `powers.png`의 `만象图鉴` 탭과 `炼气期:`~`化神期:` 접두사는 본편 및 기존 한패(`3827506524`) 범위로, 선계 패치에서 수정하지 않는다. **NOT_RUN:** 영계·선계 씬 진입, 해당 NPC·표지판 및 지도 3종 실로드(`Unity LoadImage`), 신규 구독과 전체 진행.

- 근거 `.local/rc-evidence/live-5090/v020/`: A.txt·B.txt(경과 시간 외 동일), Workshop.sha256 지문 `c15ee4b796bc688c421c99f6e526223a88be8aed1e909d7bf5b3649ef8456d0f`. 1280×720 스크린샷 15장과 정제 로그 2개·cleanup.txt의 live.sha256 지문 `5970edd7c9ade51308e1a024488a1b36e66f0c2e3a215ac7e9b9d770c225542e`. BepInEx·Unity 모두 0.2.0 로드 및 표시 훅 설치, 오류·예외·애드온 경고 0건.
- Windows `orig/RCD7E0158-live-play/v020/`에 사본 75파일 보관. p7 대비 Avatar2/Slot2/AvatarRandomJsonData.json만 변경. 게임·예약 작업·라이브 저장·로컬 애드온·임시 폴더 없음. Managed 168개·Workshop 14개 지문 전후 일치.
- RESOLVED: `powers.png` 잔여 원문은 본편 범위로 판정했다. 아래 Forwarder 기록은 선행 로컬 검증이다.

- strict `PASS CONTENT 6816 12412`, 단위 31/31. 독립 Release net472 2회 경고·오류 0, DLL·7파일·HookProbe 출력 일치. 19,228 조회, 동적 전개 4,136건. 추가 독립 검토는 리드에게 인계.
- `.local/rc-evidence/RCD7E0158/REPORT.md` SHA-256 `496bc6c9ddfe0c012b626e3da215d8621d9c214e343b1a8b0b0200802039604b`. 이전 로컬본은 같은 폴더의 pre-fix/, 공개판은 .local/release_staging/Workshop-v0.1.0/.
- **RESOLVED**: 수정 전 HANDOFF:5–8·REPORT:5–16의 272건/6,817건·7파일 지문과 README(c83ae31):61–135,151·CHANGELOG:3 이하 공개판 전용 수치를 아래 검증 결과와 구분했다. README:136의 비교값 제외 계약과 충돌하던 09:3982는 제거했다. 아래 v0.1.0 기록은 당시 기준이다.

- P2-A HeTi:20098,20444,27941 → TemplateFormatter.cs:49–58. 이름 접미부를 제외하고 경로별 번역. Probe:692–703 실제 3곳과 단일 노드에서 青岚宗 두 위치 보존.
- P2-B HeTi:39057–39058,39130 → SaveDisplayHooks.cs:86–96. 09:3547,3562,3577 두 줄 단락 우선 조회. Probe:706–717 후속 기사 포함 한자 0.
- P2-C **RESOLVED**: README.md:147–151 후보 비교 계약과 수정 전 tools/extract.py:296–310의 고정 배포 승인 검사 충돌. :288–312에서 후보에는 승인 메타데이터를 부여하지 않음. tests/test_pipeline.py:38–65 이동·신규 동적/진단 및 strict 거부 확인. 동일 스냅샷 CLI 비교 19,824 unchanged.
- **RESOLVED**: README:17,133·CHANGELOG:8·기존 HANDOFF/REPORT의 30건·9,617,288 B를 재검증한 31건·9,617,800 B로 갱신. 직전 자료는 증거 폴더 pre-polish/에 보관.

- P2-1 HeTi:17840,29877 → TaskHooks.Render → DynamicTextTranslator.cs:42,83. 공백·영역 선택, 한자/숫자 장 번호, 전체 장 키 우선 및 개별 제목 조회. Probe:745.
- P2-2 HeTi:20287,20444,13210 → ShowInformation → StoryHooks.cs:41 → TemplateFormatter.cs:38. 종문명 첫 줄과 주둔지 화살표 뒤를 사전 조회에서 제외. Probe:703.
- P2-3 HeTi:6424–6464,19732 → ImmortalNpcInfoLayout.Show → WorldUiHooks.cs:225. 5/8행 복사본만 번역. 08:2124 암컷, 09:1731 수컷. Probe:689.
- P2-4 HeTi:21771 → ImmortalNode.Kind → String.op_Equality. exclusions.json:11302 비표시 #433, 09 제거, rules.json:2 원장 지문 갱신. Probe:49,382–426은 09의 첫 소비 지점(UI 호출 35, 중간 소비 236)을 구별한다. 중간 소비는 실제 화면 도달 증명이 아니다.
- P2-5 HeTi:38104,39040,39144,40510,40038 → UpperGazette.Publish → Journal.Feature/Print → Books → Press.Draw. SaveDisplayHooks.cs:72–116에서 원문 섹션 검색·개행 정규화 후 32자 분할 전 표시 복사본에만 완문 키 복원. 19건 × 권두·날짜형 확인. Probe:732.
- P3 validate.py:31–75: RGB8 비인터레이스, 청크 CRC, IDAT 제한 해제·종료, 행 길이와 필터 검사. test_pipeline.py:415 정상 헤더+손상 데이터 거부.

### .local/release_staging/Workshop · 7파일 9,617,800 B

| 경로 | 바이트 | SHA-256 |
|---|---:|---|
| `plugins/XianJie.Korean/assets/local-maps/frost-trading-hall-v1.png` | 1662274 | `a6cc19b1dc6106e325eb5ef1d43a555fd5c6a7536b2a001c714061bc19a01b37` |
| `plugins/XianJie.Korean/assets/local-maps/immortal-moon-market-v1.png` | 1819497 | `3a0294dd6892b6789201d74bc090ec217eb26ddbec61a11717bace368f808bd8` |
| `plugins/XianJie.Korean/assets/local-maps/spirit-artisan-bazaar-v1.png` | 1768443 | `ad403f934bfac3a3ee9dc727504c61bc51b5662276d4eea6bde5a2b8b2bc4336` |
| `plugins/XianJie.Korean/catalog.ko.json` | 1468478 | `fa0b74a5ace304fd310f02aa45f5689c0877436170b4f6835703ed63f99644ef` |
| `plugins/XianJie.Korean/compatibility.json` | 1273 | `30d4baef27f0209913c8c9503751acafcb867fc1e999eabb51a4ea25ff05a1d8` |
| `plugins/XianJie.Korean/templates.ko.json` | 2787755 | `357cecfc2aabf47d2c8a2917a7466b0166b676939c3f97af3da9ecbfb02db21e` |
| `plugins/XianJie.Korean.dll` | 110080 | `80c26073f15cb82dba89034a6dbba4edaf66d1f5bdf23249bc983a19e89f0040` |

## RA19FDC2A · 2026-12-19 · v0.1.0 공개 · [Steam Workshop 3858664520](https://steamcommunity.com/sharedfiles/filedetails/?id=3858664520)

**게시 완료.** Steam 1189490 공식 업로더에서 14:18:32 KST 한 번 제출했고 14:18:37에 Steam 클라이언트가 성공을 기록했다. **수정 시 새 항목을 생성하지 않는다.** 같은 게시 계정과 보관한 `Mod.bin`으로 이 ID만 업데이트한다.

- 소스 `40b2ee0755b167915294525456d4d7675e977c77`(태그 `v0.1.0`), 최종 독립 APPROVE(P0/P1/P2 모두 0), Owner가 번역·표지 배포 권리와 공개를 확인했다. 업로더의 20자 제한에 맞춰 Owner가 **멱장생: 선계 (仙界) 한국어 패치**를 선택했다. p7의 4파일과 별도 표지만 사용했다.
- `GetPublishedFileDetails` POST 200, `result=1`, `consumer_app_id=1189490`, `visibility=0`, `plugin`, 4,292,022바이트(아래 4파일 4,289,400 + 게임이 만든 메타데이터 2,622). 제목·설명 589자와 표지 398,071바이트가 일치했다. 업로더 설명란에서 한글이 네모로 보였지만 입력값과 공개 본문은 정상이다.
- 로그인하지 않은 공개 페이지 HTTP 200. API에 `children`이 없어 공개 페이지의 필수 항목을 직접 대조했다. BepInEx `2824349934`·영문 `2826780370`·본편 한패 `3827506524`·선계 `3800759391` 4개만 표시되고 Next `2824845357`은 없다. **NOT_RUN:** 신규 구독·자동 선행 설치·구독본과 로컬판 중복 로드 검증. 기존 4구독을 변경하지 않았다.
- `Mod.bin`은 Git 외부 양 기기에 비공개 보관하고 소유자 전용 접근 제한(Windows 소유자 읽기·쓰기 전용 ACL, Linux 0600)을 적용했으며, 동일 계정 및 발급 ID `3858664520` 업데이트 전용으로만 사용한다. SHA-256 `814b2506deee70fa5dc6e76dd0ba402a805c54de20d7bde6303b8aea4daaf40e`. 14:24:27 게임·예약 작업·중립 업로드 경로·임시 작업 폴더·라이브 저장·로컬 애드온 없음. 게임 실행으로 생긴 메타데이터 3개는 양쪽 별도 보관했다.
- 증거 `.local/rc-evidence/live-5090/workshop-publish/`: `ws-12.png`(의존성 재개방), `ws-13.png`(공개·입력), `ws-14*.png`(진행), `ws-15.png`(결과), `steam-upload.txt`, API·웹 JSON 3개, 백업·회수 기록. `evidence.sha256` 14개 검증, 목록 SHA-256 `b49d5c66b9530facd6cccd2ecebfc79a35424045ab204c155e2978f3f63543f5`.
- **RESOLVED:** 아래 p7 당시의 미게시 상태와 달리 지금은 공개다. 본편 1.0.042 `UploadModProgress.cs:23–32,53–69`의 화면 판정만으로 성공을 단정하지 않고 Steam 로그·메타데이터·API·익명 웹에서 별도 확인했다. `40b2ee0`의 미공개 표기였던 `README.md:3–8,12–25,48,65,111,146–151`·`CHANGELOG.md:3–5,19`도 `v0.1.0` Steam 창작마당 `3858664520` 공식 공개 상태·필수 의존성 4종(`Next` 불필요)·`Mod.bin` 업데이트 유의·`NOT_RUN` 범위에 맞춰 갱신 완료했다(미커밋). **PENDING:** 기존 동적 UI·기술 지급·화로·신규 구독 관련 범위는 아래 p7과 같다.

---

## RA19FDC2A · 2026-12-19 · 0.1.0 RC · 5090 실게임 p7 (게시 전 검증)

**재검토에서 지적된 P2 한 건을 수정했다.** ‘제목으로 돌아가기’의 최초 배율을 기준으로 맞춰, 최소값에 도달한 뒤 다시 열어도 더 줄어들지 않는다. `main`의 `51c32d7418c802ae83c41a397b516a8896d9101b` + 미커밋 변경. `PanelHooks.cs`는 미추적이어서 승인된 커밋에 포함해야 한다. Git 스테이징·커밋·푸시와 Workshop 업로드는 하지 않았다. **최종 독립 APPROVE·권리 확인·게시 승인 대기.**

### 현재 패키지와 근거

`.local/release_staging/Workshop/`에 **4파일 4,289,400바이트**. p6 대비 DLL만 바뀌었다. 커버·증거·보관 저장은 패키지에 없다.

| 파일 | 바이트 | SHA-256 |
|---|---:|---|
| `plugins/XianJie.Korean.dll` | 75,264 | `23e5599ed6f94007477e99b1c9339ec4485fa7f95d0170c9c3ff2e801c112c61` |
| `plugins/XianJie.Korean/catalog.ko.json` | 1,425,108 | `3a53fdf21d31d59bb9efee48556bd811293977185269abf498b5c7d1ee049f0f` |
| `plugins/XianJie.Korean/compatibility.json` | 1,273 | `30d4baef27f0209913c8c9503751acafcb867fc1e999eabb51a4ea25ff05a1d8` |
| `plugins/XianJie.Korean/templates.ko.json` | 2,787,755 | `357cecfc2aabf47d2c8a2917a7466b0166b676939c3f97af3da9ecbfb02db21e` |

- 기준 경로는 Git 제외 `.local/rc-evidence/live-5090/live-play/`. `status.md`, `p7/`, `p7/reproduced/`를 본다. `Workshop.sha256` SHA-256 `59957be6d1f424c9352473873f4a90ff8378ddc574c5becb5ede7d13c610f041`. 실제 Managed 168개 지문 대조, 전달 프로젝트 0. 독립 Release 빌드 2회 경고·오류 0, 패키지 4파일 cmp 및 두 HookProbe 출력 일치. `PASS CONTENT 6545 12412`, Python 21/21, 직접 서명 46종·호출점 25곳·등록 11개·UI 38개/72곳·패널 14개/36곳·조회 18,957·동적 전개 4,136 통과.
- 증거 폴더에서 `sha256sum -c evidence.sha256` 375개(SHA-256 `eb2c11205be0c58f08b3531e2b326aa7d204504a9088e9ad7b25ca25c4349602`), 저장소 루트에서 `review-input.sha256` 15개(SHA-256 `51571db09b4aaa6191fbe4dc7a8ddb7bc31fe46500020cfa5ea5ceec12f39113`)를 대조한다. 이전 패키지는 `p6-package/`, 이전 최상위 문서와 지문은 `p6-record/`에 보존했다. `p6-record/verify-p6.sha256`은 이전 328개 지문을 보존 위치에서 검사한다.

### 회귀 검사·5090 스모크·회수

- `tests/HookProbe/Program.cs:146–173`·`p7/HookProbe.txt:2`: 너비 200·문자폭 700·크기 24, 초기 X=1·Y=0.75에서 매번 직전 결과를 입력해 4회 모두 X=0.5·Y=0.375·실효 크기 12 확인. 공간이 넓어지면 최초 배율로 돌아오며 별도 라벨의 초기값과 섞이지 않는다.
- 13:08:23~13:11:18 KST, Steam 1189490/1.0.042/build 14198577, 기존 4구독·Next 없음. `p7/receipt-p7.txt`·`p7/assertions.txt`: 0은 전경 가드 거절, 1 로딩, 2~4 메인·p4 복제본 Avatar2/Slot2·HUD, 5~6 저장·설정, 7 창 닫기, 8~9 재개방 후 저장·설정. 5·6·8·9 제목 영역이 픽셀까지 동일(글자 x=292~387, y=453~463, 좌우 약 12px). 10 수명 11.67억·신식 15.92만·수련 속도 4.35만/월. 11~14 태허수연 휠로 마지막 줄까지 확인했다. 두 열 모두 4행 y=197~570이 패널 y=90~629 안에 있다.
- `p7/BepInEx-p7.sanitized.log:20,34,48–50` 플러그인 9개·카드 12개·사전과 훅·로더 성공. `p7/raw-counts.txt` 원격 BepInEx 84줄/Unity 2,004줄에서 예외·오류·애드온 경고/실패 패턴 0. Unity의 기존 경고는 ActiveMenuDialog 108개 등 총 117개다.
- `p7/save-check.txt`: 수동 저장 없이 p4 대비 Slot2의 AvatarRandomJsonData.json만 갱신, XianTi.json은 모두 동일. 사용 전 **MCSSave 전체 백업** 필요. 양 기기 `orig/RA19FDC2A-live-play/p7/`의 75개와 manifest.json(SHA-256 `1ad9b42e638888c7163b48a19f04a9324e0a2402bc131b40d110a4782cf205f7`)을 대조했다. `p7/cleanup.txt` 13:13:03 게임·예약 작업·라이브 저장·로컬 애드온·원격 작업 폴더 없음. Managed 168개 및 Workshop 주요 12개와 본편 한패 번역 두 파일의 지문 일치.
- **NOT_RUN:** 1280×720 외 해상도·폰트, 제목 복귀 클릭, 도전·구매, 전체 진행과 제거 대조 재실행. p7은 단기 스모크만 수행했으며 이전 p3~p6의 확인 범위는 아래 기록으로 구분한다.

### 코드·문서 대조

- **RESOLVED:** p6 인계:23,31과 변경 이력:14의 재개방 확인은 일반 너비에서만 성립했다. p6 `PanelHooks.cs:176–179,199–222`는 하한에서 0.5→0.25로 재축소될 수 있었다. p7 `PanelHooks.cs:175–189,210–234`는 라벨별 최초 배율을 약한 키로 보관하고 투영 너비에서 기존 축소분을 제외해 절대 목표를 적용한다. 극단값은 오프라인, 실제 설정 재개방은 게임에서 별도로 검증했다. 기존 문구·번역 파일·콜백·저장 동작은 변경하지 않았다.
- **PENDING(기존):** 계약 454–462·502–513행 대 `PresentationHooks.Install` 등 지정 훅 밖의 동적 문구, 1399–1401행 안내서 77행/autoGrant 대 Core 19924 이후 기술 지급, 안내서 753·765행 대 HeTi 22353–22380·22511 이후 화로, EN Mod.bin의 IsNeedNext=true 대 현 설치의 Next 없는 기동(신규 구독 미검증). 이번 P2 범위 밖이다.

---

## RA19FDC2A · 2026-12-19 · 0.1.0 RC · 5090 실게임 p6 (이전)

**저장·설정의 ‘제목으로 돌아가기’가 버튼 안에 한 줄로 들어온다.** 선계 애드온의 해당 라벨만 줄였다. 기존 한패 3827506524의 번역 문구·파일과 본편 버튼 동작은 그대로다. 대도본원은 원래 두 줄 자동 맞춤이 적용돼 별도 수정하지 않았다. `main`의 `51c32d7418c802ae83c41a397b516a8896d9101b` + 미커밋 변경이며 `PanelHooks.cs`는 미추적이다. 스테이징·커밋·푸시·Workshop 제출 없음. 독립 재검토·권리 확인·최종 게시 승인 전에는 제출하지 않는다.

### 패키지와 재현

`.local/release_staging/Workshop/`에 **4파일 4,288,888바이트**. p5와 다른 파일은 DLL뿐이다. 표지와 모든 증거는 패키지 밖에 둔다.

| 파일 | 바이트 | SHA-256 |
|---|---:|---|
| `plugins/XianJie.Korean.dll` | 74,752 | `4daca65a4a4c775fd948790156f3c7132ce3845098a288ebe713e96abd2e1b5a` |
| `plugins/XianJie.Korean/catalog.ko.json` | 1,425,108 | `3a53fdf21d31d59bb9efee48556bd811293977185269abf498b5c7d1ee049f0f` |
| `plugins/XianJie.Korean/compatibility.json` | 1,273 | `30d4baef27f0209913c8c9503751acafcb867fc1e999eabb51a4ea25ff05a1d8` |
| `plugins/XianJie.Korean/templates.ko.json` | 2,787,755 | `357cecfc2aabf47d2c8a2917a7466b0166b676939c3f97af3da9ecbfb02db21e` |

- 근거: Git 제외 `.local/rc-evidence/live-5090/live-play/`의 `status.md`, `p6/` 및 `p6/reproduced/`. `Workshop.sha256` SHA-256 `bd7fd77858b67bb869856d9d7c4bb78155cb94c0c4d536d1749c6421cf009b12`. 실제 Managed 168개 지문 일치·전달 프로젝트 0, Release 독립 2회 경고·오류 0, 4파일 cmp·두 HookProbe 출력 일치. `PASS CONTENT 6545 12412`·Python 21/21. 직접 서명 46종, 호출점 25곳, 등록 11개, UI 38개/72곳, 패널 14개/36곳, 리터럴 1,377개/1,499곳, 템플릿 12,412·오도 효과 33·전체 조회 18,957·동적 전개 4,136 통과.
- 이 근거 폴더에서 `sha256sum -c evidence.sha256` 328개(SHA-256 `b77c16e6bb1483bfb1ec62503884c7daabedffecf05bd5e1875abebe6d715d0d`), 저장소 루트에서 `review-input.sha256` 15개(SHA-256 `b0872905ebdbf8b7a0f5c4d161bedfb944f8769f5f803397655ac42680a2f19e`) 대조. 기존 p5는 `p5-package/`·`p5-record/`에 보존했고, `p5-record/verify-p5.sha256`은 보존 위치에 맞춰 이전 280개 지문을 대조한다. p4의 223개 지문과 초기 37개도 별도 보존했다.

### 실측과 회수

- 5090·Steam 1189490/1.0.042/build 14198577·기존 네 구독, Next 없음. 12:35:11~12:43:40 KST. `p6/receipt-p6.txt`: 0은 전경 가드가 거절했고 1~15는 1280×720 유효 화면. p4에서 복제한 Avatar2/Slot2를 열었다. 5 저장·6 호버·7 설정·8 탭 재개방·15 창 재개방 모두 제목 라벨 x=292~387, y=453~463, 좌우 여백 각 약 12px. 호버를 제외한 네 캡처의 라벨 영역은 픽셀까지 같다.
- `p6/assertions.txt`: 3 HUD 889010100000/889010100000, 4 수명 11.67억·신식 15.92만·수련 속도 4.35만/월과 대도본원 두 줄, 9 능력치 복귀. 11~14 태허수연 휠 상단→중간→끝→정지. 두 열 모두 카드 4행 y=197~570이 패널 y=90~629 안에 있고 6행까지 보인다.
- `p6/BepInEx-p6.sanitized.log:20,34,48–50`에서 플러그인 9개·카드 12개·사전과 훅·로더 성공. `p6/raw-counts.txt`의 원격 BepInEx 84줄/Unity 2,325줄에서 예외·오류·애드온 경고/실패 패턴 0. Unity 경고 438개 중 429개는 기존 ActiveMenuDialog, 9개는 HarmonyX·XUnity·한패 관련이다.
- **전체 백업 필수.** `p6/save-check.txt`: 수동 저장 없이 p4 대비 `Avatar2/Slot2/AvatarRandomJsonData.json`만 변경, 모든 XianTi.json 동일. 두 기기 `orig/RA19FDC2A-live-play/p6/`에서 75개 및 manifest.json(SHA-256 `841d3b2dfb3ce3d714452007b4cc86de8102a790bd69cec0f3201807f1419199`) 대조. `p6/cleanup.txt` 12:47:32 게임·예약 작업·라이브 저장·로컬 애드온·원격 임시 폴더 없음. Managed 168개·Workshop 주요 12개 및 기존 두 번역 파일 지문 일치. 게임이 생성한 로그·덤프는 원복 대상이 아니다.
- **NOT_RUN:** 다른 해상도·폰트, 제목 복귀 클릭, 도전·구매, p6 캐릭터 생성·전투·오도·새 저장·제거 대조 재실행. 드래그·상점 왕복은 p5, 저장·오도와 제거 대조는 p4 단계, 캐릭터·전투 승리는 p3 결과다. 계약 A7의 나머지 시나리오와 p3-39의 업적 알림·겹침은 미결이다.

### 코드·문서 대조

- **RESOLVED(1280×720):** p5 인계:5,32·p5-23의 잘림을 후속 지시로 수정했다. 본편 `TabSystemPanel.cs:75–102` 및 한패 `plugins/Translations/UIText.txt:424`·`Translation/en/Text/KoreanFixes_Code.txt:61`의 동일 번역이 근거다. 어느 번역기가 최종 적용됐는지는 단정하지 않는다. `PanelHooks.cs:67–70,158–226`은 Show 뒤 한 프레임을 기다려 해당 버튼의 한국어 라벨만 측정한다. 자동 맞춤 설정 12~기존 크기, 버튼 폭의 70%가 목표다. `tests/HookProbe/Program.cs:130–157,185`과 실측에 맞춰 p5 README:44–46,122 및 변경 이력의 범위를 갱신했다.
- **변경 불필요:** `XianTi.decompiled.cs:23225–23237,23352–23371`의 줄바꿈·폭 170·높이 52·12~18 자동 맞춤과 p5-22/p6-4의 병·수치 영역이 일치한다. 글씨가 작지만 받침 폭 밖으로 넘치지 않는다.
- **PENDING:** 계약 454–462·502–513행 대 `PresentationHooks.Install` 등 지정 UI 밖 동적 문구, 1399–1401행 안내서 77행/autoGrant 대 Core 19924 이후 기술 지급, 안내서 753·765행 대 HeTi 22353–22380·22511 이후 화로, EN Mod.bin의 IsNeedNext=true 대 현 설치의 Next 없는 기동(신규 구독 미확인). 이 차이는 이번 수정 범위 밖이다.

---

## RA19FDC2A · 2026-12-19 · 0.1.0 RC · 5090 실게임 p5 (이전)

**태허수연 넘침과 능력치의 억·만 표시를 수정하고 1280×720에서 확인했다.** ‘제목으로 돌아가기’는 본편과 기존 한패 소관이라 건드리지 않았다. `main`의 `51c32d7418c802ae83c41a397b516a8896d9101b` + 미커밋 변경. Git 스테이징·커밋·푸시·Workshop 제출 없음. 독립 재검토·권리 확인·게시 승인을 기다린다. 신규 Workshop ID 없음.

### 패키지와 근거

`.local/release_staging/Workshop/`은 아래 4파일, 합계 **4,285,304바이트**다. 표지는 별도이고 p4와 같다. 증거 기준 경로는 Git 제외 `.local/rc-evidence/live-5090/live-play/`다.

| 파일 | 바이트 | SHA-256 |
|---|---:|---|
| `plugins/XianJie.Korean.dll` | 71,168 | `d84331f4c47863499de4a66e2ee49c5fb82ff488784dbbbfe571eed3303814cc` |
| `plugins/XianJie.Korean/catalog.ko.json` | 1,425,108 | `3a53fdf21d31d59bb9efee48556bd811293977185269abf498b5c7d1ee049f0f` |
| `plugins/XianJie.Korean/compatibility.json` | 1,273 | `30d4baef27f0209913c8c9503751acafcb867fc1e999eabb51a4ea25ff05a1d8` |
| `plugins/XianJie.Korean/templates.ko.json` | 2,787,755 | `357cecfc2aabf47d2c8a2917a7466b0166b676939c3f97af3da9ecbfb02db21e` |

- `Workshop.sha256` 및 `p5/Workshop.sha256` SHA-256 `354778990ddc18b35225d68ca01bd0af7c162fe08f3ddbb0345cb53e38e0e38c`. `p5/reproduction.txt`: 실제 Managed 168개 지문 일치, 전달 프로젝트 0, 독립 Release 2회 경고·오류 0, 패키지 4개 모두 cmp 일치. `p5/validate.txt` PASS CONTENT 6545 12412, Python 21/21. 두 `HookProbe.txt`의 시그니처 44·호출점 21·등록 11, UI 38개/72곳, 패널 14개/36곳, 리터럴 1,377개/1,499곳, 템플릿 12,412·오도 효과 33·전체 조회 18,957·동적 전개 4,136 일치.
- `status.md`와 `p5/`를 우선 확인한다. `evidence.sha256` 280개, SHA-256 `7032df2218df2029830130083c86387ee2d8d3b0d7a5a3efcc6b37a112d2a676`. `review-input.sha256` 15개는 저장소 루트에서 검사한다. `p4-package/`는 이전 패키지, `p4-record/`는 이전 최상위 문서·지문 보존본이다. `p4-record/verify-p4.sha256`은 p4 증거 223개를 보존 경로로 대조한다. `PanelHooks.cs`는 미추적이므로 추후 승인된 커밋에서 빠뜨리지 않는다.

### 5090 실측과 회수

- Steam 1189490/1.0.042/build 14198577, 기존 구독 4개, Next 없음. 12:10:11~12:17:11 KST. `p5/BepInEx-p5.sanitized.log:20,34,48–50`: 플러그인 9개·카드 12개, 기존 사전과 훅·로더 성공. `p5/raw-counts.txt`: 원격 로그 두 개의 오류·예외·애드온 경고/실패 패턴 0. Unity 경고 164줄 중 155줄은 원본 ActiveMenuDialog, 9줄은 HarmonyX·XUnity·한패 폰트 등이다.
- p5-0~2 전경 가드 거절·3~7 흰 화면 제외, 8~11에서 p4 복제본 Avatar2/Slot2 진입. 12~15 태허수연 안내 두 줄과 위·중간·아래 스크롤, 16~18 단약 상점 1→2쪽과 던전 복귀, 19 상단, 20 드래그 중 y=184~583 경계, 24~26 재개방과 끝행. 14/15 및 25/26에서 마지막 양쪽 도전 버튼의 호버 색 변화 확인. 22에서 수명 11.67억·신식 15.92만·수련 속도 4.35만/월 확인.
- **저장 전체 백업 필요.** p4의 MCSSave 74개만 복제했다. p5는 수동 저장 없이 `Avatar2/Slot2/AvatarRandomJsonData.json`만 달라지고 각 XianTi.json은 그대로다. 두 기기의 `orig/RA19FDC2A-live-play/p5/`에서 75개 파일 및 manifest.json(SHA-256 `512e269452770b8e4e95450eb88b57dde044476fadfaa45613564cc37b050bd7`)을 대조했다. `p5/cleanup.txt` 12:19:00: 게임·예약 작업·로컬 모드·라이브 저장·임시 폴더 없음. 기존 안내 2개 및 Managed 168개·Workshop 12개 지문 일치. 게임 자체 로그·덤프 등은 원복 대상 아님.
- **NOT_RUN:** p5의 실제 도전·구매, 다른 해상도, 새 캐릭터·전투 승리·오도·새 저장과 제거 대조 재실행. p3 승리·p4 저장/오도·q3/q2 목록·u1/u2 제거 대조는 아래 이전 결과로 한정한다. 계약 A7의 기존 미검증 항목·업적 알림 중국어와 겹침도 남았다.

### 코드·문서 대조

- **RESOLVED:** p4 README:44–46,122·CHANGELOG:7,11 및 이전 인계의 빌드 지표·최종 후보 범위와 달라진 p5 실측을 구분해 갱신했다. `tests/HookProbe/Program.cs:104–129,189–192,363–373`이 대상·높이·단위와 비대상 보존을 검사한다.
- **RESOLVED(시험 화면):** p4-6·u1-7에서 하단을 넘은 원인은 `XianTi.HeTi.decompiled.cs:5637–5643,5659–5667,5703–5715,6093–6116`의 일반 Transform에 적용되지 않는 크기와 마스크·스크롤 부재다. `PanelHooks.cs:51–54,82–150`은 해당 BeastCards만 감싼다. p4-12의 수명은 본편 `TabShuXingPanel.cs:231`의 정수 표시 뒤 `XianTi.decompiled.cs:24005–24043,16133,16213,20927–20942,20895–20900`의 ValueText → Compact가 단위를 붙인다. `RegistrationHooks.cs:32,172–179,276`이 이 표시 경로의 단위만 치환한다. 원본 수치·데이터·버튼 콜백·공유 사전은 변경하지 않았다.
- **PENDING:** p4-18·20과 p5-23의 ‘제목으로 돌아가기’ 잘림. 본편 `TabSystemPanel.cs:86`·`SysSelectMag.cs:33`의 返回标题, 기존 한패 3827506524 `plugins/Translations/UIText.txt:424`·`Translation/en/Text/KoreanFixes_Code.txt:61` 두 곳의 같은 번역을 확인했다. 어느 번역기가 최종 적용했는지는 단정하지 않는다. 기존 한패는 미수정. 아래 기술 지급·화로·신규 구독 Next 및 미검증 동적 UI 차이도 그대로 미결이다.

---

## RA19FDC2A · 2026-12-19 · 0.1.0 RC · 5090 실게임 p4 (이전)

**시험한 화면·저장 재로드·제거 복원 통과. 전체 시나리오와 재검토·권리 확인·게시 승인은 남아 있다.** `main`의 `51c32d7418c802ae83c41a397b516a8896d9101b` + 미커밋 수정본. Git 스테이징·커밋·푸시·위키 푸시·Workshop 제출 없음. 신규 Workshop ID 없음. 당시 기준인 `.local/rc-evidence/live-5090/live-play/`의 `status.md`와 `Workshop.sha256`은 현재 `p4-record/`에 보존했다. 상위 폴더의 같은 이름 파일은 b1 당시 기록이다.

### p4 당시 후보와 검증

`.local/release_staging/Workshop/` 4파일, **4,282,232바이트**. 아래 외의 파일을 업로드 작업 폴더에 섞지 않는다.

| 파일 | 바이트 | SHA-256 |
|---|---:|---|
| `plugins/XianJie.Korean.dll` | 68,096 | `f1ea03a2e8fcefbfa58121ef850ba365b3deb8ab60c3182a4e1bcd4aca7daae8` |
| `plugins/XianJie.Korean/catalog.ko.json` | 1,425,108 | `3a53fdf21d31d59bb9efee48556bd811293977185269abf498b5c7d1ee049f0f` |
| `plugins/XianJie.Korean/compatibility.json` | 1,273 | `30d4baef27f0209913c8c9503751acafcb867fc1e999eabb51a4ea25ff05a1d8` |
| `plugins/XianJie.Korean/templates.ko.json` | 2,787,755 | `357cecfc2aabf47d2c8a2917a7466b0166b676939c3f97af3da9ecbfb02db21e` |

- `Workshop.sha256` SHA-256 `d474061c94877364dd71d27d4b815237072a882e70271eeb2fbad15086f46dc6`. 별도 `.local/release_staging/cover.jpg`: 원본 hero.webp를 1280×720으로 변환, 398,071바이트, SHA-256 `9fbb16144ebd0c286a4570248b716f4d6e4fa7e0fea1847d387c5ea9f5acd532`. 표지 사용 허가를 의미하지 않는다.
- 실제 Managed 168개 해시 일치, 전달 프로젝트 0. Release 두 회와 HookProbe 빌드 경고·오류 0, 4파일 독립 재빌드·패키징 일치. `PASS CONTENT 6545 12412`, Python 21/21, `HookProbe.txt`: 직접 시그니처 42·호출점 15·등록 11, UI 38개/읽기 71곳·패널 14개/표시 조각 36곳, 1,377개 리터럴/1,499개 고정 위치, 18,957건 조회·4,136건 전개·33개 오도 효과. `evidence.sha256` 223개 대조, 매니페스트 SHA-256 `f139b0c244e4fa4b8542e779553ca394918dc079f82a08165ed20ad3a3d6ebc7`. `review-input.sha256`은 저장소 루트에서 확인한다.
- Steam 1189490, 1.0.042/build 14198577, 기존 구독 4개·Next 없음. p4의 `BepInEx-p4.sanitized.log:17,45–47`에서 플러그인 9개·공법/오도/신식 검사와 훅 설치 성공·로더 완료. `raw-counts.txt`: 매 실행 원격 로그의 예외·Error/Fatal·애드온 경고 및 비활성화 패턴 0건. p4 Unity 경고 332줄 중 323줄은 원본 HeTi 38002–38006의 ActiveMenuDialog 조회(제거 후 u1 32줄·u2 13줄), 나머지 9줄은 HarmonyX·XUnity·폰트 등이다.

### 시험 범위와 인계 사항

- p2에서 잔여 중국어를 발견해 표시 경로만 두 차례 수정했다. p3-8, 11~14, 35~39에서 혼돈도조 특성 선택·금단/화신·전투 승리 확인. 전투 중 거부된 Avatar1 Slot1은 XianTi.json만 존재해 유효한 저장이 아니다. p3-39 화면의 중국어 업적 알림과 획득 알림 겹침은 남았다. 계정 업적 지속 여부는 미확인이다.
- p4-5~17에서 이전 Avatar2 Slot1 로드, 태허수연 안내·점수 상점 단약, 대도본원·0/497.66억, 시간·공간·윤회 첫 노드의 효과·습득·경지 조건 확인. 21~29에서 새 Slot2 저장 → 메인 → 재로드, 대라·삼생법칙의 시간/공간과 수위 은닉 창 확인. q3-9~11 및 q2-4~5는 복제본의 realmStage만 다르게 해 슬롯 0~5에서 1~27단계와 빈 칸 **표시만** 확인했다. u1-1~7은 애드온 없이 8개 로드, 한국어 본편 유지·선계 원문 복원·동일 Slot2 재로드 대조다.
- **세이브는 반드시 사전 백업.** 두 기기의 전용 저장 보관소 `orig/RA19FDC2A-live-play/{p2,p3,p4,u1,u2}/`에 원본과 매니페스트를 분리하고 SHA-256 대조했다(`save-check.txt`). 기존 슬롯의 XianTi.json은 불변. p3 세이브를 p4와 애드온 없는 u2에서 각각 처음 읽자 두 경우 모두 NPC 소지품 1,842→1,325개(같은 ID 517개 감소), 외형 1,859개 중 1,125개 변경. 본편 `YSNewSaveSystem.cs:732–744,1087–1133`의 재생성 경로가 있으며 임의 값까지 동일하지는 않다. 애드온을 빼도 본편의 저장 변경은 되돌아가지 않는다.
- `cleanup.txt` 11:39:06 KST: Windows 게임·임시 모드·작업·임시 폴더·생성한 라이브 저장 없음. Managed 168개·Workshop 주요 파일 12개 재검증. 기존 구독과 0바이트 안내 2개 유지. 원본·증거·설치본은 Git 및 배포 대상이 아니다.
- **NOT_RUN:** 계약 A7 606–620행 #1 본편 한패 단독, #4 주선, #6 등선대, #7 지선 양 결말. #5 전투 취소·도주·패배·재진입, #9 군선록·경매·기원·오도 재개, #10 설정 재로드 및 최종 p4 캐릭터 생성·전투 승리 재검증도 남았다. 재검토·권리·최종 승인 후에만 `../workshop-path.md` 절차를 사용한다. 게임의 `上传`은 실제 제출이므로 시험 클릭 금지.

### 코드·문서 대조

- **RESOLVED:** `51c32d7`의 README:5,30,82,105 이후·CHANGELOG:10과 이전 인계의 미실행/옛 지표는 p4 실측·`tests/HookProbe/Program.cs:163–210,329–334`와 달라 README:5–55,59–124,140–146·CHANGELOG:7–13 및 이 기록으로 정정했다. Warning 제외 설정과 성공 진단의 차이는 `BepInEx.cfg:77–99` 대 `Compatibility.cs:91–100`의 Info 로그로 해소했다.
- **RESOLVED(확인한 화면):** 계약 A5-5·7(454–462,502–513행)과 p2·p3 미번역/가림. 기존 한패 `KoreanUIFixes.decompiled.cs:240–317`의 조건 재작성까지 고려해 `RegisteredText.cs:26–38,128–147,177–199`, `RegistrationHooks.cs:116–179,234–267`, `PanelHooks.cs:11–108`, `PresentationHooks.cs:33–67`, `TranslationCatalog.cs:71`의 읽기·표시만 보완했다. 원본 등록 데이터·분기·공유 사전은 그대로다.
- **PENDING:** 같은 계약의 나머지 동적 문구·미검증 화면. 계약 1399–1401행의 안내서 77행/설정 autoGrant 대 Core 19924 이후 기술 지급, 안내서 753·765행 대 HeTi 22353–22380·22511 이후 화로 접근은 미확인이다. EN Mod.bin의 IsNeedNext=true와 달리 이 설치는 Next 없이 구동됐지만 신규 구독에서의 영향은 미확인이다.

---

## RA19FDC2A · 2026-12-19 · 0.1.0 RC · Windows 5090 초기 검증 (이전 b1/b2)

**전체 Managed 빌드·실게임 설치 통과, 플레이 검증 미완료, 게시 보류.** 작업 루트 `~/workspace/michangsheng-xianjie-korean-patch`, `main`의 `51c32d7418c802ae83c41a397b516a8896d9101b` 기준. 추적 변경은 `src/XianJie.Korean/Compatibility.cs`와 이 인계서다. 스테이징·커밋·푸시·Workshop 업로드 없음. 증거는 Git 제외 `.local/rc-evidence/live-5090/`의 `status.md`와 `b1/`, `b2/`를 우선한다.

- 최종 `.local/release_staging/Workshop/`은 **4파일 4,268,920바이트**. `plugins/XianJie.Korean.dll`은 54,784바이트, SHA-256 `69d5948204ec3c2a019eede37f167b07df839dc90e0728a24d2fae2cb187733c`. JSON 3개는 아래 이전 표와 바이트 일치. 최종 `Workshop.sha256`의 SHA-256은 `3f12f7197ebb6eb8e7326dae2aa5d0ad93ccf3e41c36d25bcbe966d74e1a1b97`이다. 이전 DLL을 배포하지 않는다.
- Windows 원본 Managed 168개 지문 일치. 실제 Unity 두 DLL 참조, 전달 프로젝트 0, Release 두 회·HookProbe 빌드 경고/오류 0. 두 개의 독립 패키지와 보관본 일치. `PASS CONTENT 6545 12412`, 단위 21/21, HookProbe 조회 18,957·전개 4,136·오도 효과 33 통과(게임 Newtonsoft.Json으로도 재검사).
- Steam 1189490 / 1.0.042 / build 14198577, 기존 네 구독과 애드온만 로드. `b1/LogOutput.log:20–50`에서 EN의 한패 경로, 공법·오도(실시간)·신식(설치본 스캔), 훅 설치, 로더 완료를 확인했다. `Plugin.cs:29–37`, `PresentationHooks.cs:53–65`, `SaveDisplayHooks.cs:16–30`의 실제 슬롯 후처리 순서 검사 통과. `b1/Unity-b1.sanitized.log`에서 오류·예외·애드온 경고 0건, 다른 모듈의 훅·이미지·폰트 경고 9건. `b1/b1-1.png`는 한국어 메인, `g1/g1-2.png`는 성공 로그 추가 전 빌드의 빈 슬롯이다. 선계 전용 번역 화면을 확인했다는 뜻은 아니다.
- 게임 포커스 이탈로 추가 조작 중단. 캐릭터 저장 0개. 실행으로 생긴 메타데이터 3개와 매니페스트는 두 기기 전용 아카이브에 보관·대조 후 라이브 경로에서 옮겼다. `b1/cleanup.txt`: 게임·임시 모드·예약 작업·Windows 임시 파일 잔류 없음, 안내 파일 2개·설정·한패 사전·원본 핵심 지문 재확인.
- **NOT_RUN / 다음:** 전용 입력과 복사 세이브를 확보해 계약 A7 606–620행의 #1–2 대조군 및 #4–11(캐릭터·상계 오도·선계·저장/로드·제거 후 재실행 등)을 시험한다. #3은 설치·초기화까지다. 독립 재검토·권리 확인·승인이 남았다. 게임 내 `创意工坊 → 上传模组` 절차만 조사했다(`workshop-path.md`).
- **RESOLVED:** 이전 인계의 전체 Managed 미실행은 위 증거로 대체. `BepInEx.cfg:77–99`가 디스크 Warning을 제외하므로 `Compatibility.cs:91–100`에서 기존 검사 성공과 신식 출처만 Info에 추가했다. 계약 1401행의 EN `IsNeedNext=true`에도 Next 없이 이 설치에서 초기화했다. **PENDING:** 신규 구독 동작, 기존 동적 문구·기술 지급·화로 메뉴 이슈, 기준 커밋 `README.md:5,30,82,105`·`CHANGELOG.md:10`의 미실행·확인 절차를 이번 실측 범위에 맞춰 갱신하는 일.

---

## RA19FDC2A · 2026-12-19 · 0.1.0 릴리스 후보 (이전 검토 수정본)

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
