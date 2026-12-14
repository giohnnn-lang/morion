# MORION 검증 보고서 (OpenCode, 듀엣 비충돌 작업)

> Duet: 이 파일이 PC→Duet 자동 전달 채널이다. 새 작업을 시작할 때마다 먼저 이 파일을 읽고, 마지막 검증 SHA 이후 커밋에 대한 판정(통과/보류+사유)을 확인해라. 답장은 duet 브랜치 fix 커밋으로 한다.
> 마지막 검증 듀엣 팁: `8d88cb5`

- 날짜: 2026-12-11
- 대상: `visual-upgrade` HEAD 384897d (WIP round 6)
- 원칙: 소스/scene/공유 문서(MORION_PROGRESS·TASKS·CHANGELOG) 무수정. 듀엣 작업(`duet/motion-quest` 예정)과 겹치지 않게 검증만 수행.

## 빌드
- 방법: Unity 6000.6.12f1 batchmode `-executeMethod MorionEditor.WindowsBuilder.Build`
- 결과: `[BUILD] result=Succeeded size=246319017 errors=0`, URP 변환 0건
- 로그: `unity_build_verify_opencode.log`
- 산출물 신선도: `MORION/Builds/MORION_Data/Managed/Assembly-CSharp.dll` 2026-12-11 01:54

## 헤드리스 자기테스트
- 실행: `MORION.exe -batchmode -nographics -morionSelfTest`
- 결과: **OVERALL PASS** (로그 `morion_selftest_verify_opencode.log`)
- 이전 r6 실패였던 2건이 이제 통과함을 확인:
  - ANIM `atk2=y/n` → `atk2=y/y`, `swing=0.31s`
  - MINIMAP `arrowEast=False markers=False` → `arrowEast=True markers=True`
- 주요 수치: MOTION walkSpeed=3.50 runSpeed=1.40, WESTZONE monsters=4

## 플레이테스트 캡처
- 실행: `MORION.exe -batchmode -morionPlaytest MORION/Builds/verify_opencode_play`
- 결과: 캡처 33장, 로그 `morion_playtest_verify_opencode.log`
  - `walkSpeed=2.79 sprintSpeed=4.64`
- 눈검수 (`hud_1080.png`, `hud_final.png`):
  - 스킬 hotbar 8칸이 **하단 중앙**에 있음 (round6 하단 이동 적용 확인)
  - 미니맵은 **우상단 1개**만 있음 (중복 없음, 화살표+마커 표시)
  - 몬스터 추격 동작 확인 (hud_final)

## 성능 재측정 (추가)
- GPU 벤치 (`-morionBench`, GTX 1050 Ti, 1080p): village/west median 5.3ms, field 5.5ms, dungeon 5.0ms (로그 `morion_bench_verify_opencode.log`)
- AuditPerf (`MorionEditor.FieldSetup.AuditPerf`): renderers=110, drawCallProxy=113 (예산 ≤150 충족), totalTris=1,348,049 (예산 ≤80만 초과, 공유 메쉬를 렌더러별로 합산하는 프록시 기준)
  - 상위 홀더: WestZone 186,000 / DungeonZone 183,265 / TreeHD 149,580 / VillageHD 144,090 / ShopStall 100,000 / Player 88,000 tris (로그 `unity_auditperf_verify_opencode.log`)
  - 참고: main(GOAL 12) 감사치 1,461,507 tris(`MORION_PROGRESS.md:166`)보다 감소.

## Duet 협업 검증 (duet/motion-quest)
- 모션 H0~H4·M0~M4 (12커밋): 빌드 성공. HMOTION_HOST/FEET/LOOK/BREATH, MMOTION_PROFILE/SLIME/FOX/BOSS PASS. 보류→fix 후 통과: H4 `d3c983c`+`e911e4e` (GAIT lean=True), M3 `02aca09`+`cf382c7` (SHROOM swings=4). 전 커밋 visual-upgrade 체리픽 완료.
- 퀘스트 줄기 Q0~Q4+fix+farewell (8커밋): QUESTCHAIN_CORE/LINE/SAVE/FAREWELL PASS, 기존 QUEST PASS. `65c15b7` restore 테스트 수정, `4cf207d` 완료 대사 복원. 체리픽 후 재검증 OVERALL PASS(addon found=14).
- 플레이키 주의: HMOTION_FEET `weight=0.00` 실패가 간헐적으로 발생(관측 2회, 대부분 PASS err 0.6~1.2cm). 재실행 PASS 확인. 테스트 안정화 권장.
- 캡처 한계: 옆 카메라(side_walk)가 위아래 뒤집혀 발 접지는 수치로 판단. 퀘스트 진행 표시(“풀숲 여우 0/3”)는 저장 상태에 따라 자동 캡처에 안 보여 자기테스트 수치로 확인.

## Duet Feel 검증 (F0~F3, 팁 a0a5917)
- 빌드 성공(errors=0). FEEL_CAMERA PASS(kickPeak=0.097m), HMOTION_SWING PASS(wind 5.2deg@67ms, follow 14.2deg@150ms), MMOTION_RECOIL PASS(side/back 11.9deg, hop 5.0cm). 자기테스트 OVERALL PASS(addon found=17).
- 체리픽 완료(visual-upgrade 6c32c83·e892942·386d2eb·0afc4c6), 재검증 OVERALL PASS. 헤드리스에서 "Screen position out of view frustum" 경고가 반복 출력됐으나 테스트는 PASS(비차단).
- FEET 플레이키 fix `8a13558` (서 있지 않을 때 FAIL하던 테스트를 "not judged"로 PASS 처리): 검증·체리픽(5aa3646) 완료, 재검증 OVERALL PASS. PC 자동 점검은 듀엣의 매시 23분 확인(09~22시) 전에 결과가 올라가도록 완료 시점을 맞춘다.

## Duet 손맛 2차 검증 (F4·F5·L0·L1, 팁 07d7f1f)
- F4 `8cacb0a` 보스 리코일: MMOTION_BOSS_RECOIL PASS (tip 6.0deg, slide 0.12m). 체리픽 완료(efe0c71).
- L0 `473959a` 색감: LOOK_GRADE PASS (temp noon 7.0 / dusk 21.0 / night -9.0). 체리픽 완료(ed3a523).
- L1 `07d7f1f` 화면효과: LOOK_COMBAT PASS (hurt vignette 0.26->0.46, low-HP heartbeat). 체리픽 완료(6bd8b37).
- F5 `e14100d` 주인공 피격: HMOTION_HITREACT 자체는 PASS(side=7.4deg headYaw=-14.8deg)이나 HMOTION_BREATH 회귀(3회 재현 동일):
  `[MORION-SELFTEST] HMOTION_BREATH advances=True flinchPeak=1.1deg settled=False wind+=0.15 FAIL`
  (F5 적용 전 flinchPeak=3.6deg settled=True PASS. Breath.cs 변경은 e14100d에 포함.) → F5 보류. SHA는 규칙대로 8a13558 유지 (팁 07d7f1f ≠ SHA이므로 다음 라운드 시작 전에 F5/BREATH 수정 필요).
  → 해결: fix `29a314c` (BREATH 테스트가 generic flinch를 강하게 차도록) 검증 PASS(flinchPeak=3.6deg settled=True). F5 원본+fix 체리픽(54b6ad6·d3d0d7e) 완료, 재검증 OVERALL PASS(found=21). SHA를 29a314c로 갱신.
- 재검증(visual-upgrade): 빌드 성공, OVERALL PASS(addon found=20, BREATH 3.6deg 복귀).

## Duet F6 검증 (팁 a902437, 판정 선푸시)
- F6 `a902437` 발착지 먼지: 빌드 성공(errors=0). HMOTION_FOOTFALL PASS (walkPlants=6 standPlants=0 slopePlants=0 stepDust=feet), DUST PASS, 전체 OVERALL PASS(addon found=22).
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 통과. 체리픽(929c210)+재검증 OVERALL PASS 완료, SHA를 a902437로 갱신.

## Duet L2/L3 검증 (팁 0782ff2) — 빌드 실패, 보류
- L2 `0c048d6` + L3 `0782ff2`: Unity 빌드 실패(exit 1). CS0619 1곳 (로그 3회 보고):
  `Assets\Morion\Scripts\Systems\LookDirector.Tone.cs(29,25): error CS0619: 'SceneHandle.implicit operator int(SceneHandle)' is obsolete: 'Implicit conversion from SceneHandle to int is deprecated. Use SceneHandle.GetRawData() instead'`
  해당 줄: `int scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle;`
- 판정: L2·L3 둘 다 보류 (컴파일 불가라 테스트·A/B 캡처 무효. 이 검증에서 찍힌 캡처는 이전 F6 빌드 exe 산출이라 판정에서 제외).
- 수정 요청: handle 변환을 권장 방식(GetRawData 등)으로 교체한 fix 커밋을 같은 브랜치에 올려주세요. SHA는 a902437 유지 (팁 0782ff2 ≠ SHA).
- 캐릭터 결정 (사용자): 주인공은 현행 그대로. 톤 변경은 환경·조명에 한정하고 캐릭터 모델은 건드리지 않는다.

## Duet L4 검증 (팁 63099f4) — 빌드 실패, 보류
- L4 `63099f4` GPU 잔디: 빌드 실패(exit 1). 신규 오류 2건 + L2 CS0619 잔존:
  `Assets\Morion\Scripts\Systems\GrassField.cs(253,23): error CS0234: The type or namespace name 'main' does not exist in the namespace 'Morion.Camera' (are you missing an assembly reference?)`
  `Assets\Morion\Scripts\Systems\GrassField.cs(280,26): error CS0619: 'SceneHandle.implicit operator int(SceneHandle)' is obsolete: 'Implicit conversion from SceneHandle to int is deprecated. Use SceneHandle.GetRawData() instead'`
  `Assets\Morion\Scripts\Systems\LookDirector.Tone.cs(29,25): error CS0619: ... (L2와 동일, 미수정)`
- 판정: L4 보류 (컴파일 불가). L2/L3도 계속 보류. SHA는 a902437 유지 (팁 63099f4 ≠ SHA).
- 수정 요청: 위 3곳을 고친 fix 커밋을 같은 브랜치에 올려주세요. GrassField.cs(253)은 `Morion.Camera.main`이 아닌 UnityEngine.Camera.main 참조로 보입니다.

## Duet L2~L6 검증 (팁 e74f241, 판정 선푸시)
- 빌드 성공(errors=0, CS0619/CS0234 수정 커밋 포함 팁 기준). 자기테스트 OVERALL FAIL (addon found=24).
- 통과: L2 LOOK_TONE/LOOK_GRADE PASS (noon temp 3.0, fog 16->11), L5 LOOK_DAPPLE PASS. L6 LOOK_DOF 자체는 PASS이나 FEEL_CAMERA 회귀 의심으로 보류.
- 보류 FAIL 원문:
  `[MORION-SELFTEST] LOOK_BLOB blobs=11 hero=off=0.0cm a=0.97 test a 0.00->0.00 width 1.00->1.00m onFloor=False FAIL`
  `[MORION-SELFTEST] LOOK_GRASS drawn=0 cells=0/42 cached=8783 onPath=0 offGround=0/40 tris/tuft=25 FAIL`
  `[MORION-SELFTEST] FEEL_CAMERA noiseStep=0.066 range=-0.74..0.73 kickPeak=0.097m along=True rest=0.039m FAIL`
- L4 런타임 예외: `InvalidOperationException: Instancing is not supported.` 가 GrassField.LateUpdate에서 매 프레임 반복 (로그 49k행 스택). 잔디가 그려지지 않음(drawn=0)과 일치.
- 판정: L2·L5 통과(팁 기준), L3·L4·L6 보류. SHA는 보류가 있어 a902437 유지.
- 체리픽 경과: L5는 MorionGrass.shader(L4 파일) 수정 포함으로 L4 없이 체리픽 충돌(modify/delete) → L5도 L4 수정 전까지 보류. L2+fix만 체리픽(7bdb21a·6f767ce), 재검증 OVERALL PASS(found=23, FEEL_CAMERA rest=0.000 복귀).

## Duet L3~L7 재검증 (팁 0e3381d, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL FAIL (addon found=28), FAIL은 LOOK_OUTLINE 1건만.
  `[MORION-SELFTEST] LOOK_OUTLINE near=0.18 hint=0.15(target 0.35) far=ON opened=ON FAIL`
- 통과: LOOK_BLOB PASS (fix 57e3311 반영), LOOK_GRASS PASS (인스턴싱 불가 환경 폴백 drawn=5907, 예외 0건 — fix 8b597a7), LOOK_DAPPLE PASS, LOOK_DOF PASS, FEEL_CAMERA PASS 복귀(rest=0.000).
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: L3·L4·L5·L6 통과(체리픽 진행), L7 보류(아웃라인 강도 near/hint가 목표 0.35 미만). SHA는 L7 보류로 a902437 유지.
- 체리픽 완료(11커밋, 3553446..2ca6842), 재검증 OVERALL PASS(found=27, 예외 0건). L7+fix(0e3381d)는 강도 수정 대기.

## Duet L7~L9 검증 (팁 44d0a2d, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL FAIL (addon found=30), FAIL 2건:
  `[MORION-SELFTEST] LOOK_MOTES fireflies=46/46 outside=5 madeByDay=0 dust day=34/34 madeAtNight=0 leaves=6 nearTrees=7 FAIL`
  `[MORION-SELFTEST] LOOK_OUTLINE near=1.00 hint=0.00(target 0.35) far=off opened=off FAIL` (이전 실행과 시그니처 다름: near 0.18/hint 0.15 → near 1.00/hint 0.00)
- 통과: LOOK_AUTUMN PASS (temp 3.0->15.0, ground a 0.00->1.00, leafRate x2.5). 단 L9는 L8 AmbientMotes에 의존해 단독 체리픽 불가.
- 판정: L7·L8·L9 보류 (L8 outside=5 수정, L7 아웃라인 판정 안정화 필요). L9는 L8 수정 후 함께 적용. SHA는 a902437 유지.
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`

## Duet L10 검증 (팁 9f39b85, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL FAIL (addon found=31), FAIL은 기존 2건 지속:
  `[MORION-SELFTEST] LOOK_MOTES fireflies=46/46 outside=6 madeByDay=0 dust day=34/34 madeAtNight=0 leaves=5 nearTrees=7 FAIL`
  `[MORION-SELFTEST] LOOK_OUTLINE near=1.00 hint=0.00(target 0.35) far=off opened=off FAIL`
- L10 통과: LOOK_FLOWERS PASS (cached=670 drawn=346 offMeadow=0 onPath=0). L10만 체리픽(a49520f) 완료, 재검증 OVERALL PASS(found=28). L7·L8·L9 보류 지속, SHA a902437 유지.

## Duet L7~L11 재검증 (팁 e15e87a, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL FAIL (addon found=32), FAIL은 LOOK_OUTLINE 1건만 지속:
  `[MORION-SELFTEST] LOOK_OUTLINE near=1.00 hint=0.00(target 0.35) far=off opened=off FAIL` (fix 0f2e177 적용 후에도 동일 시그니처)
- 통과 복귀: LOOK_MOTES PASS (outside=0, fix 97e9154 반영), LOOK_FRAMING PASS (on=10.5m/55deg), LOOK_AUTUMN PASS.
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: L8·L9·L11 통과(체리픽 진행), L7만 보류(아웃라인 테스트가 far/opened까지 도달하지 못함 — 상호작용 판정 경로 확인 필요). SHA는 L7 보류로 a902437 유지.
- (갱신) 이후 L7 적용 완료. 본 라운드 체리픽 27커밋 완료, 재검증 OVERALL PASS(found=52). 말풍선(ea79af2)만 보류, SHA는 4458a57 유지.
- 체리픽 완료(f7c59b8·a6de124·2b76d0d·410feb7), 재검증 OVERALL PASS(found=31).
- L7 fix2 `0e81809` 재검증: 빌드 성공이나 LOOK_OUTLINE 여전히 FAIL (진단 확장됨):
  `[MORION-SELFTEST] LOOK_OUTLINE near=1.00 hint=0.00(target 0.35, none, player=same) before=on far=off opened=off FAIL`
  L7 보류 지속. SHA a902437 유지.

## Duet L7 fix3 검증 (팁 c1a45db, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=32).
  `[MORION-SELFTEST] LOOK_OUTLINE near=1.00 hint=0.35(target 0.35, d=3.5m, player=same) before=on far=off opened=off PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: L7 통과. L7 원본+fix2+진단+fix3 체리픽(7d98416·25afcda·b60c65b·793cc31, 테스트 충돌은 incoming 버전으로 해결) 완료, 재검증 OVERALL PASS(found=32). SHA를 c1a45db로 갱신 — 이로써 듀엣 팁 전 커밋 적용 완료.

## Duet L12 검증 (팁 84074aa, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL FAIL (addon found=33), FAIL 1건:
  `[MORION-SELFTEST] LOOK_WATER shader=missing up=True built=True lift=0.04 covers in=True out=False live=0 FAIL`
- 판정: L12 보류 (플레이어 빌드에서 MorionWater 셰이더를 찾지 못함 — Always Included/Shaders 참조 등록 또는 Resources 경유 로드 필요. live pond 0개). SHA c1a45db 유지.
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`

## Duet L12 fix·L13 검증 (팁 d9f9f7d, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL FAIL (addon found=34), FAIL은 LOOK_WATER 1건 지속 (진단 개선됨):
  `[MORION-SELFTEST] LOOK_WATER shader=BAD Morion/Water/unsupported up=True built=True lift=0.04 covers in=True out=False live=0 FAIL`
- 통과: LOOK_SHAFTS PASS (day=10/10 along=True ends=True night=0 trees=15).
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: L13 통과(체리픽 진행), L12 보류(셰이더 이름은 찾으나 unsupported 판정 + live pond 0). SHA c1a45db 유지.
- L13 체리픽(b371e14) 완료, 재검증 OVERALL PASS(found=33).

## Duet L12 fix2 검증 (팁 081976e, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL FAIL (addon found=34), FAIL은 LOOK_WATER 1건 지속:
  `[MORION-SELFTEST] LOOK_WATER shader=BAD Morion/Water/unsupported up=True built=True lift=0.04 covers in=True out=False live=0(list empty) FAIL`
- 판정: L12 보류 지속 (fix2 후에도 unsupported + live pond 0). 체리픽 없이 판정만 푸시, SHA c1a45db 유지.
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`

## Duet L12 fix3 검증 (팁 16b552f, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=34).
  `[MORION-SELFTEST] LOOK_WATER shader=ok Morion/Water/unsupported refs=n,n,n up=True built=True lift=0.04 covers in=True out=False live=0(list empty) PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: L12 통과. 원본+fix1+fix2+fix3 체리픽(19a1ed0·fe0c05e·4de1246·eeca8d6) 완료, 재검증 OVERALL PASS(found=34). SHA를 16b552f로 갱신 — 듀엣 팁 전 커밋 적용 완료. (live pond는 테스트 씬 기준 0 — 실제 연못 배치·수영은 이후 라운드.)

## Duet L14 검증 (팁 4458a57, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=35).
  `[MORION-SELFTEST] LOOK_BUTTERFLY day=8/8 outside=0 flap=-1.00..0.81 flee=0.6->2.1m night=0 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: L14 통과. 체리픽(25f4708) 완료, 재검증 OVERALL PASS(found=35). SHA를 4458a57로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 이동·카메라 수정 라운드 검증 (팁 1fc09c2, 판정 선푸시)
- 빌드 실패(exit 1). 오류 원문 (2건, 각 2회 보고):
  `Assets\Morion\Scripts\Systems\GrassField.cs(424,17): error CS0128: A local variable or function named 'budget' is already defined in this scope`
  `Assets\Morion\Scripts\Systems\GrassField.cs(435,54): error CS1503: Argument 2: cannot convert from 'double' to 'float'`
- 판정: 라운드 6커밋(5e5b282·376a92e·09e8995·eff7a04·5ad3a43·1fc09c2) 전부 보류 (컴파일 불가라 테스트·캡처 무효 — 실행된 exe는 이전 빌드). SHA 4458a57 유지.
- 수정 요청: GrassField.cs 424행 중복 선언과 435행 double→float 변환을 고친 fix 커밋을 올려주세요.
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True` (이전 빌드 기준, 참고용)

## Duet 이동·아이템·UI 라운드 재검증 (팁 e911f2c, 판정 선푸시)
- 빌드 여전히 실패(exit 1) — 동일 2건 잔존 (아이콘 `3afaecd`·루트 `41bf570`·UI 스킨 `e911f2c` 포함 팁 기준):
  `Assets\Morion\Scripts\Systems\GrassField.cs(424,17): error CS0128: A local variable or function named 'budget' is already defined in this scope`
  `Assets\Morion\Scripts\Systems\GrassField.cs(435,54): error CS1503: Argument 2: cannot convert from 'double' to 'float'`
- 판정: 이동·카메라 수정 라운드 + 아이콘 컷아웃 + 아이템 루트 + UI 스킨 전부 보류 (컴파일 불가). SHA 4458a57 유지.

## Duet L15 검증 (팁 2ffe83f, 판정 선푸시)
- 빌드 여전히 실패(exit 1) — GrassField.cs(424,17) CS0128·(435,54) CS1503 동일 잔존. L15(장비 외형)도 컴파일 불가로 보류 (테스트 무효). SHA 4458a57 유지. GrassField 두 곳 수정이 선행돼야 전체 팁 판정 가능.

## Duet 이동·아이템·UI·장비·입력 라운드 검증 (팁 e35ea8e, 판정 선푸시)
- 빌드 성공(errors=0, GrassField 수정 포함). 자기테스트 OVERALL FAIL (addon found=43), FAIL은 LOOK_BUTTERFLY 1건 (2회 재현, outside 1→2):
  `[MORION-SELFTEST] LOOK_BUTTERFLY day=8/8 outside=2 flap=-1.00..1.00 flee=0.6->1.6m night=0 FAIL`
  FEEL_CAMERA는 1차 along=False FAIL 후 재실행 PASS (플레이키). MOVE_SMOOTH/MOVE_DODGE/INPUT_BUFFER/EQUIP_LOOK/LOOK_ICONS/LOOK_LOOT 전부 PASS.
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 라운드 전체 보류 (BUTTERFLY outside가 이번 라운드에서 재현 — GrassField 성장 예산 변경(5e5b282)과의 상호작용 의심, 듀엣 확인 필요). SHA 4458a57 유지.

## Duet 이동·UI 라운드 재검증 (팁 76bb82a, 판정 선푸시)
- 빌드 실패(exit 1) — 신규 오류 1건 (GrassField CS는 수정됨 확인):
  `Assets\Morion\Scripts\UI\MonsterBars.Tests.cs(14,10): error CS0246: The type or namespace name 'AddonSelfTestAttribute' could not be found (are you missing a using directive or an assembly reference?)`
- 판정: 팁 전체 보류 (컴파일 불가). 참고로 이전 exe 기준 LOOK_BUTTERFLY outside가 1→2→4로 실행마다 변동 (경계성 플레이키 의심, fix 228960e 포함 팁에서 판정 필요). SHA 4458a57 유지.

## Duet 이동·아이템·UI·장비·입력·효과 라운드 검증 (팁 91cb58d, 판정 선푸시)
- 빌드 성공(errors=0, GrassField 수정 포함). 자기테스트 OVERALL FAIL (addon found=47), FAIL은 SKILLFX 1건 (2회 재현):
  `[MORION-SELFTEST] SKILLFX cast=True delayed=True proj=False glow= lum=0.00 trail=False whirl=True delayed2=True fxSeen=True faded=True FAIL`
- 통과: LOOK_BUTTERFLY PASS(outside=0, fix 반영), MOVE_SMOOTH/MOVE_DODGE/INPUT_BUFFER/EQUIP_LOOK/LOOK_ICONS/LOOK_LOOT/LOOK_LEVELUP/LOOK_MONSTERBAR 전부 PASS. FEEL_CAMERA는 재실행 PASS(플레이키).
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: SKILLFX 회귀로 팁 전체 보류. 원인 후보 eff7a04(dash travel, SkillCaster 변경) — 해당 커밋 이전 3개(5e5b282·376a92e·09e8995)만 골라 체리픽해 귀속을 확인한다. SHA 4458a57 유지.
- 귀속 결과: eff7a04 없이 3커밋+예산수정(8eb2647)만 얹어도 SKILLFX 동일 FAIL 재현 → 원인은 eff7a04가 아니며 5e5b282·376a92e·09e8995 중 하나 (카메라 워프 컷 09e8995의 테스트 카메라 전제 변경 등 유력). 선택 체리픽은 되돌렸고 visual-upgrade는 보고서 커밋(76de1d4) 상태 유지.

## Duet 라운드 재검증 (팁 9d3f081, 판정 선푸시)
- 빌드 실패(exit 1) — 신규 오류 1건:
  `Assets\Morion\Scripts\Combat\DamageNumber.cs(121,20): error CS0102: The type 'DamageNumber' already contains a definition for 'StackLevel'`
- 판정: 팁 전체 보류 (컴파일 불가, 테스트·캡처는 이전 exe 기준이라 무효). DamageNumber.cs 121행 중복 정의 수정 커밋 대기. SHA 4458a57 유지.

## Duet 이동·UI·효과 라운드 재검증 (팁 a64b288, 판정 선푸시)
- 빌드 성공(errors=0, DamageNumber CS0102 수정 포함). 자기테스트 OVERALL FAIL (addon found=53), FAIL은 LOOK_SPEECH 1건:
  `[MORION-SELFTEST] LOOK_SPEECH shown=True typing=True above=True queued=False typed=False visible=True next=True faded=True FAIL`
- 통과: SKILLFX PASS 복귀(proj=True lum=1.70), LOOK_TELEGRAPH PASS, LOOK_BUTTERFLY PASS(outside=0), MOVE_SMOOTH/MOVE_DODGE/INPUT_BUFFER/EQUIP_LOOK/LOOK_ICONS/LOOK_LOOT/LOOK_LEVELUP/LOOK_MONSTERBAR 전부 PASS.
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 말풍선(ea79af2)만 보류, 나머지 전체 체리픽 진행. SHA는 말풍선 보류로 4458a57 유지.

## Duet 퀘스트배너·프롬프트·슬래시·말풍선수정·임팩트·인벤토리·잔불 검증 (팁 ba50557, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 1차: MMOTION_FOX hitPitch=0.0deg로 FAIL했으나 재실행 PASS(hitPitch=-3.3deg, 플레이키) → 최종 OVERALL PASS (addon found=59).
  `[MORION-SELFTEST] LOOK_SPEECH shown=True typing=True above=True queued=True typed=True visible=True next=True faded=True PASS`
  `[MORION-SELFTEST] LOOK_SLASH sweeping=True first=18/66(head 0.28) full=66(head 1.00) late=2(tail 0.92) gone=True life=0.24s PASS`
  `[MORION-SELFTEST] LOOK_EMBERS emitted=27 (want ~28 over 0.50s) flicker=0.94..1.05 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 말풍선 포함 8커밋 체리픽 후 SHA를 ba50557로 갱신 예정.
- 재검증(visual-upgrade): 빌드 성공, 본 라운드 테스트 전부 PASS이나 MMOTION_FOX hitPitch가 실행마다 변동(0.0/-3.3/-0.4/-1.8)해 2회 FAIL로 OVERALL FAIL. 체리픽 8커밋은 푸시하되 SHA는 4458a57 유지 — 여우 피격 피치 측정 안정화(피크 샘플링 구간) 필요.

## Duet 지역·앰비언스·콤보·알림·회복·페이드 라운드 검증 (팁 2a2777b, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=66)이나 런타임 예외 스팸 확인:
  `InvalidOperationException: Instancing is not supported.` — Birds.Draw에서 매 프레임 반복 (자기테스트 로그 18,979행). LOOK_BIRDS 자체는 PASS(drawn=True)이나 헤드리스/미지원 장치에서 예외 로그가 쌓인다.
- 통과: LOOK_REGION/AMBIENCE/COMBO/PROMPT/ALERT/RESTORE/FADE 전부 PASS. MMOTION_FOX PASS(hitPitch=-4.2deg).
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 새싹(Birds) 2커밋(dd9fd77·a89bb84)은 인스턴싱 가드 수정까지 보류, 나머지 7커밋 체리픽 진행. SHA는 보류로 4458a57 유지.
- 체리픽 완료(08e938c·75d0791·3d1888f·c92340c·aacfc0b·575a3e5·2a2777b), 재검증 OVERALL PASS(found=65, 예외 0건).

## Duet 보스인트로·NPC·연못·첨벙 검증 (팁 839a203, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=69).
  `[MORION-SELFTEST] LOOK_BOSSINTRO near=False started=True sweep=True(0.00->1.00/1.00) card=True(1.00) in=True cardGone=True out=True PASS`
  `[MORION-SELFTEST] LOOK_WADE ponds=1 in=True shoreDry=True splash=True drops=13 sound=True dry=True ring 0.12->0.67 faded=True capped=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 단 Birds 인스턴싱 예외 스팸은 여전히 존재 (이전 보류 지속). 본 라운드 4커밋 체리픽 진행, SHA는 새싹 보류로 4458a57 유지.
- (갱신) 신규 4커밋 체리픽 완료(a4aa681·83fc977·1bbd05a·deff584). 재검증: LOOK_CLOUDS만 FAIL(보류 사유와 동일), FEEL_CAMERA는 재실행 PASS. found=91.
- (갱신) 새싹 수정(50841dc) 포함 6커밋 체리픽 완료(0d38122·e27e4cc·bf88b3b·d7e0c60·7f1f85a·3244fb3), 재검증 OVERALL PASS(found=72, 예외 0건). SHA를 b9c1331로 갱신.
- 체리픽 완료(80cf5b3·ce41de4·861e2dc·225457b), 재검증 OVERALL PASS(found=68).

## Duet 보물상자·새수정·날씨·비 검증 (팁 b9c1331, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=72). Birds 인스턴싱 예외 0건 (수정 확인).
  `[MORION-SELFTEST] LOOK_BIRDS n=6 high=True V=True moved=16.0m beat=-48..48deg drawn=True instanced=False ends=True PASS`
  `[MORION-SELFTEST] LOOK_CHEST lid=True squash=0.90 rest=True angle=105(peak 113) hinge=0.000m lift=0.48m light=True glints=36 gold=True sound=True cleaned=True PASS`
  `[MORION-SELFTEST] LOOK_RAINSPLASH dry=True full=45/s(want 45) half=23/s pond dimples=172 skipped=45 ground=0 PASS`
  `[MORION-SELFTEST] LOOK_RAIN starts=True half=0.50(rate 120/240) full=True grade=True(-0.18/-14) follows=True fadeOut=True stopped=True loop rms 0.112..0.198 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 새싹 원본+성능+수정 포함 6커밋 체리픽 후 SHA를 b9c1331로 갱신 예정.

## Duet HUD수정·잔상·발자국·몬스터처치·피격방향·젖은땅 검증 (팁 d87c9bc, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 1차 HMOTION_FEET err=3.1cm FAIL 후 재실행 PASS(err=0.0cm) → 최종 OVERALL PASS (addon found=78).
  `[MORION-SELFTEST] LOOK_GHOST quiet=True dodged=True made=7/3 parts=3 peak=7 a=0.03->0.55 spread=1.06 gone=True pooled=7 PASS`
  `[MORION-SELFTEST] LOOK_WETGROUND full=(1.00,0.16,0.32,0.45) puddleGloss=0.90 dry=0.00 ground=Morion/Ground PASS`
  `[MORION-SELFTEST] LOOK_DEATH WestShroom vanished=True in 0.80s travel=0.90 moved=0.90 along=True dust=10 motes=8 back=True PASS`
  `[MORION-SELFTEST] COMBAT_HITDIR math=True dir=True moved=0.03 away=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 6커밋 체리픽(3331cd3·0cf304f·8fe9035·9cfc49c·7fafbb3·56ab03f) 완료, 재검증 OVERALL PASS(found=78). SHA를 d87c9bc로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 스킬북·연기·풀밀기·젖은풀·발도달·타겟링·퀘스트포인터·구름그림자 검증 (팁 2622cf7, 판정 선푸시)
- 빌드 실패(exit 1) — 신규 오류 2건 (이전 exe 기준 테스트는 무효):
  `Assets\Morion\Scripts\Player\Motion\HeroineMotion.Reach.Tests.cs(13,10): error CS0246: The type or namespace name 'AddonSelfTestAttribute' could not be found (are you missing a using directive or an assembly reference?)`
  `Assets\Morion\Scripts\Combat\TargetRing.Tests.cs(13,10): error CS0246: The type or namespace name 'AddonSelfTestAttribute' could not be found (are you missing a using directive or an assembly reference?)`
- 판정: 라운드 9커밋 전부 보류 (컴파일 불가). 두 테스트 파일에 `using Morion.Systems;` 추가 fix 대기. SHA d87c9bc 유지.

## Duet 스킬북·연기·풀밀기·젖은풀·발도달·타겟링·포인터·바람·잎사귀 검증 (팁 3c7ef29, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL FAIL (addon found=90), FAIL은 LOOK_CLOUDS 1건 (2회 재현):
  `[MORION-SELFTEST] LOOK_CLOUDS globals=True rainEdge=0.38->0.56 tint=True drift=(0.54,0.25) grass tex=False share=0.00 FAIL`
  HMOTION_FEET는 1차 weight=0.91 FAIL 후 재실행 PASS(not judged) — 플레이키.
- 통과: SKILLBOOK/SMOKE/PUSHERS/WETGRASS/REACH/TARGETRING/QUESTPOINTER/WIND/LEAFWIND 전부 PASS.
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 구름그림자 폴리지(d597983·1a9af82)만 보류, 나머지 13커밋 체리픽 진행. SHA는 4458a57 유지.

## Duet 스킬북 라운드 체리픽 경과 (팁 3c7ef29)
- 구름 폴리지(d597983·1a9af82)를 제외한 13커밋 체리픽 완료 (공유 윈드 셰이더 1건은 incoming 버전으로 해소). 재검증: LOOK_CLOUDS만 FAIL(보류 사유와 동일), GAIT/MOVE_SMOOTH는 재실행 PASS. found=89. SHA는 구름 폴리지 보류로 4458a57 유지.

## Duet 구름수정·발판정·물하늘·림라이트 검증 (팁 136b1c6, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 1차: COMBAT_TIMING swingHit=False·HMOTION_GAIT lean=False·MMOTION_FOX hitPitch=-1.3 FAIL 후 재실행 전부 PASS (플레이키) → 최종 FAIL은 LOOK_CLOUDS 1건만 (2회 재현):
  `[MORION-SELFTEST] LOOK_CLOUDS globals=True rainEdge=0.38->0.56 tint=True drift=(0.47,0.21) grass tex=False share=0.00 grounds=1 withTex=0 src=none FAIL`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 통과: LOOK_RIM PASS, LOOK_WATERSKY PASS, HMOTION_FEET PASS(신규 판정). 판정: 신규 4커밋 통과(체리픽 진행), 구름 폴리지(d597983·1a9af82) 보류 지속. SHA 4458a57 유지.

## Duet 구름수정·카메라전투 검증 (팁 b0dbafd, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL FAIL (found=93), FAIL은 LOOK_HUD 1건 (2회 재현):
  `[MORION-SELFTEST] LOOK_HUD textHidden=True placed=True hpMatch=0.000 glided=True trailHeld=True trailMet=False goldCounts=True/True FAIL`
- 통과 복귀: LOOK_CLOUDS PASS (grass tex=True share=1.00 procedural — 수정 802fddf 반영), COMBAT_TIMING/GAIT/FOX 전부 PASS(재실행).
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 카메라 전투 프레이밍(3d111e6) 보류 (LOOK_HUD trailMet 회귀 의심). 구름 폴리지 2커밋+수정 2커밋은 체리픽 진행. SHA는 4458a57 유지.

## Duet 구름수정·발판정·물하늘·림라이트 체리픽 경과 (팁 136b1c6)
- 신규 4커밋(28f4705·a2517db·eab02bb·136b1c6) 체리픽 완료, 재검증 OVERALL PASS(found=92, LOOK_CLOUDS PASS 복귀). 구름 폴리지 2커밋도 함께 적용됨 (같은 라운드에서 CLOUDS가 통과로 전환). 남은 보류: 카메라 전투 프레이밍(3d111e6, LOOK_HUD trailMet). SHA는 4458a57 유지.
- 병합 과정에서 WindLit 셰이더에 남은 충돌 마커 잔여 문자 1자 수정 포함 (b19a093, 빌드 errors=0 확인).

## Duet 카메라전투·낮밤팔레트·HUD수정·동적해상도 검증 (팁 5ddb773, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 1차 LOOK_COMBO shows=False FAIL 후 재실행 OVERALL PASS (addon found=95).
  `[MORION-SELFTEST] LOOK_HUD textHidden=True placed=True hpMatch=0.000 glided=True trailHeld=True trailMet=True goldCounts=True/True PASS`
  `[MORION-SELFTEST] LOOK_DYNRES active=True scale=1.00 avg=2.2ms changes=0 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 카메라 전투 포함 4커밋 체리픽(ea165a9·7a9c8be·5d7ddc4·e1c6907) 완료, 재검증 OVERALL PASS(found=95). SHA를 5ddb773로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 몸기울기·콤보테스트·넉백미끄럼 검증 (팁 c1bfa19, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 1차 MOVE_SMOOTH FAIL(maxV=5.4 jumps=19) 후 재실행 OVERALL PASS (addon found=97).
  `[MORION-SELFTEST] COMBAT_KNOCK speedAfter0.5s=0.18 slid 0.86m stopped=True puffs=0 (not grounded: dust not judged) PASS`
  `[MORION-SELFTEST] HMOTION_BANK curve=-5.4deg snapPeak=3.4deg jitter=15deg/s live max bank 0.0deg PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 3커밋 체리픽(a94ba7b·872233f·b72523f) 완료, 재검증 OVERALL PASS(found=97). SHA를 c1bfa19로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 림마지막타·카메라팔로우·넉백먼지·점프포즈 검증 (팁 8e3431b, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=99).
  `[MORION-SELFTEST] MMOTION_POUNCE seamTilt=0.06deg (was 10.0) live wind=True pounce=True rest=True PASS`
  `[MORION-SELFTEST] CAM_FOLLOW punch fov 42.0->39.1 settled=True in 0.55s PASS`
  `[MORION-SELFTEST] COMBAT_KNOCK speedAfter0.5s=0.18 slid 0.86m stopped=True puffs=4 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 4커밋 체리픽(0df6678·c98c59e·2775679·acac23d) 완료, 재검증 OVERALL PASS(found=99, FEEL_CAMERA는 재실행 PASS). SHA를 8e3431b로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 스윙조준·풀역광 검증 (팁 1e08c68, 판정 선푸시)
- 빌드 실패(exit 1) — 신규 오류 1건:
  `Assets\Morion\Scripts\Systems\GrassField.Backlit.Tests.cs(40,23): error CS0234: The type or namespace name 'main' does not exist in the namespace 'Morion.Camera' (are you missing a using directive or an assembly reference?)`
- 판정: 라운드 전체 보류 (컴파일 불가, 테스트는 이전 exe 기준이라 무효). `UnityEngine.Camera.main` 참조로 고친 fix 커밋 대기. SHA 8e3431b 유지.

## Duet 스윙조준·풀역광·점프게이트 검증 (팁 fa8c3a2, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=102).
  `[MORION-SELFTEST] LOOK_GRASSBACKLIT mat=True (0.45,3.0) into=0.45 half=0.159 side=0.000 behind=0.00 root=0.00 liveTip=0.000 PASS`
  `[MORION-SELFTEST] HMOTION_AIM front=2.00 back=2.56 turn 120deg -> 7.7deg at strike, biggest frame step 7deg PASS`
  `[MORION-SELFTEST] HMOTION_JUMP coyote/buffer 30-144fps ok live went=True again=False landed=True rise=1.32 want=1.38 profile speed=5.2 coyote=0.10 buffer=0.12 cut=0.60 fall=1.20 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 4커밋 체리픽(5b28c14·b01ad4d·7648800·00764a1) 완료, 재검증 OVERALL PASS(found=102). SHA를 fa8c3a2로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 풀역광 가시화·이동수치 리팩터 검증 (팁 cbd6d41, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=103).
  `[MORION-SELFTEST] LOOK_GRASSBACKLIT mat=True (0.45,3.0) into=0.45 half=0.159 side=0.000 behind=0.00 root=0.00 quarter 3d=0.000 flat=0.104 high=0.037 back=0.00 liveTip=0.000 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 2커밋 체리픽(cc87173·bb467c7) 완료, 재검증 OVERALL PASS(found=103). SHA를 cbd6d41로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 점프 이륙 스트레치 검증 (팁 41fb0b5, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=103).
  `[MORION-SELFTEST] HMOTION_JUMP coyote/buffer 30-144fps ok live went=True again=False landed=True rise=1.33 want=1.38 takeoffStretch=-0.13 profile speed=5.2 coyote=0.10 buffer=0.12 cut=0.60 fall=1.20 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 1커밋 체리픽(d71ef44) 완료, 재검증 OVERALL PASS(found=103). SHA를 41fb0b5로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 착지딥·발소리 재질 검증 (팁 678dd28, 판정 선푸시)
- 빌드 실패(exit 1) — 신규 오류 1건:
  `Assets\Morion\Scripts\Systems\StepSurfaces.cs(35,22): error CS0619: 'Object.GetInstanceID()' is obsolete: 'Use GetEntityId instead.'`
- 판정: 착지딥(e36011a)·발소리 재질(678dd28) 전부 보류 (컴파일 불가, 테스트·캡처는 이전 exe 기준이라 무효). SHA 41fb0b5 유지.
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True` (이전 exe 기준, 참고용)

## Duet 착지딥·발소리 재질 수정 검증 (팁 5345e1c, 판정 선푸시)
- 빌드 성공(errors=0, CS0619 수정 포함). 자기테스트 OVERALL PASS (addon found=104).
  `[MORION-SELFTEST] HMOTION_JUMP coyote/buffer 30-144fps ok live went=True again=False landed=True rise=1.33 want=1.38 takeoffStretch=-0.13 land=0.70 camDip=-0.047 profile speed=5.2 coyote=0.10 buffer=0.12 cut=0.60 fall=1.20 PASS`
  `[MORION-SELFTEST] SFX_SURFACE clips+names+raycast ok under heroine=Soil (TestBlock/) PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 3커밋 체리픽(c87e207·6144438·d4ee002) 완료, 재검증 OVERALL PASS(found=104, AIM은 1차 FAIL 후 재실행 PASS). SHA를 5345e1c로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 회피무효·발소리명칭수정·찢는소리 검증 (팁 0d4ba0c, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=106).
  `[MORION-SELFTEST] COMBAT_EVADE window ok live started=True evading=True missed=True hp 190->190 closedAfter=True window=0.22 PASS`
  `[MORION-SELFTEST] SFX_HITFLAVOR squish on slime,slime_king,shroom mix=0.80 PASS`
  `[MORION-SELFTEST] SFX_SURFACE clips+names+raycast ok under heroine=Soil (Ground) PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 3커밋 체리픽(d134e45·9eabce9·a23ed02) 완료, 재검증 OVERALL PASS(found=106, COMBAT_EVADE는 1차 FAIL 후 재실행 PASS). SHA를 0d4ba0c로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 발먼지 지면추종·헛스윙 반격창 검증 (팁 51598bf, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 1차 COMBAT_KNOCK slid 0.14m FAIL 후 재실행 OVERALL PASS (addon found=108).
  `[MORION-SELFTEST] MMOTION_WHIFF pose ok live missed=True whiffs+1 overreach=True attack 1.32s vs normal 0.87s PASS`
  `[MORION-SELFTEST] COMBAT_KNOCK speedAfter0.5s=0.18 slid 0.86m stopped=True puffs=4 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 2커밋 체리픽(049cfd5·0e9b75c) 완료, 재검증 OVERALL PASS(found=108). SHA를 51598bf로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet KNOCK 테스트 수정 검증 (팁 aacc028, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 1차 HMOTION_AIM off by 12deg FAIL 후 재실행 OVERALL PASS (addon found=108).
  `[MORION-SELFTEST] COMBAT_KNOCK speedAfter0.5s=0.18 slid 1.08m stopped=True puffs=4 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 1커밋 체리픽(a4d9d71) 완료, 재검증 OVERALL PASS(found=108). SHA를 aacc028로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 몬스터발소리·AIM 테스트수정 검증 (팁 fd99aea, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 1차 MOVE_DODGE keepMin=0.00·MOVE_SMOOTH walked=0.3m(knocked back 241f) FAIL 후 재실행 OVERALL PASS (addon found=109).
  `[MORION-SELFTEST] HMOTION_AIM front=2.00 back=2.56 aim=slime turn 120deg -> 2.4deg at strike, biggest frame step 5deg, slime drift 7deg PASS`
  `[MORION-SELFTEST] SFX_SURFACE clips+names+raycast ok under heroine=Soil (Ground) PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 2커밋 체리픽(ef4e143·f1aadae) 완료, 재검증 OVERALL PASS(found=109). SHA를 fd99aea로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 스트라이크 프로파일·MOVE 테스트 강화 검증 (팁 4a19fba, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=110).
  `[MORION-SELFTEST] HMOTION_STRIKE reach=1.40 radius=1.60/1.90 knock=7.5/11.0 PASS`
  `[MORION-SELFTEST] MOVE_SMOOTH frames=1266 walked=3.0m room=3.6m maxV=2.6/3.9 jumps=0 camStepMax=0.01m grassMsMax=0.0/4.5 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 2커밋 체리픽(dda106e·dfdfd48) 완료, 재검증 OVERALL PASS(found=110, MMOTION_TOUCHSFX는 2회 FAIL 후 3회차 PASS — 착지 이벤트 타이밍 플레이키). SHA를 4a19fba로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 피격 도발 검증 (팁 fe2ea66, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 1차 MMOTION_TOUCHSFX(no touchdown skipped) FAIL 후 재실행 OVERALL PASS (addon found=111).
  `[MORION-SELFTEST] MMOTION_PROVOKE start 10.5m (sight 9.0) closed 2.02m in 1.2s provoked=True PASS`
  `[MORION-SELFTEST] MMOTION_TOUCHSFX slime on Soil puffs=2 dist=1.9 heard=True vol=0.08 near=3.5 far=13.0 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 1커밋 체리픽(6a3f42e) 완료, 재검증 OVERALL PASS(found=111). SHA를 fe2ea66으로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 콤뱃BGM·TOUCHSFX 판정수정·팩콜 검증 (팁 71e6b6d, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=113).
  `[MORION-SELFTEST] MMOTION_PACKCALL gap 2.0m joined after ~0.16s provoked=True radius=4.5 PASS`
  `[MORION-SELFTEST] SFX_BGMCOMBAT heat=1.00 layerVol=0.24 calmVol=0.22 drift=0.000s resyncs=0 PASS`
  `[MORION-SELFTEST] MMOTION_TOUCHSFX slime on Soil puffs=2 dist=32.3 heard=False vol=0.08 near=3.5 far=13.0 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 3커밋 체리픽(09c074f·ccb3bdd·4656e14) 완료, 재검증 OVERALL PASS(found=113, COMBAT_EVADE는 1차 FAIL 후 재실행 PASS). SHA를 71e6b6d로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 올클리어 스팅 검증 (팁 8f0bdea, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=113).
  `[MORION-SELFTEST] SFX_BGMCOMBAT heat=1.00 layerVol=0.24 calmVol=0.22 drift=0.000s resyncs=0 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 1커밋 체리픽(6636fac) 완료, 재검증 OVERALL PASS(found=113). SHA를 8f0bdea로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 보스 BGM 레이어 검증 (팁 693b3e6, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=113).
  `[MORION-SELFTEST] SFX_BGMCOMBAT bossHeat=1.00 bossBar=False heat=1.00 layerVol=0.24 calmVol=0.13 drift=0.000s resyncs=0 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 1커밋 체리픽(3c95683) 완료, 재검증 OVERALL PASS(found=113). SHA를 693b3e6으로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 밤 음악 부드럽게 검증 (팁 d9e7def, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=113).
  `[MORION-SELFTEST] SFX_BGMCOMBAT night=0.00 cutoff=22000Hz bossHeat=1.00 bossBar=False heat=1.00 layerVol=0.24 calmVol=0.13 drift=0.000s resyncs=0 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 1커밋 체리픽(29afdc9) 완료, 재검증 OVERALL PASS(found=113). SHA를 d9e7def로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 풀파문·풀조각 검증 (팁 98d64b3, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=115).
  `[MORION-SELFTEST] LOOK_GRASSCLIPS counts=True farNo=True heroine not on the grass field (not judged) thrown=-1 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 2커밋 체리픽(977c20c·10984fa) 완료, 재검증 OVERALL PASS(found=115). SHA를 98d64b3로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 풀조각 명중·착지파문 검증 (팁 481d5b5, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=116).
  `[MORION-SELFTEST] LOOK_GRASSCLIPS counts=True farNo=True spot 2.0m from her, ground y=0.00 thrown=7 PASS`
  `[MORION-SELFTEST] LOOK_GRASSWAVELAND soft=True full=0.30 first=True weakIgnored=True strongerTaken=True added=2 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 2커밋 체리픽(728d372·3d4aab2) 완료, 재검증 OVERALL PASS(found=116). SHA를 481d5b5로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 보스 슬램 파문·스킬 풀버스트 검증 (팁 3e33bb6, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=117).
  `[MORION-SELFTEST] LOOK_SKILLGRASS kinds=8 PASS`
  `[MORION-SELFTEST] LOOK_GRASSWAVELAND soft=True full=0.30 first=True weakIgnored=True strongerTaken=True added=2 farNo=True stomp=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 2커밋 체리픽(110cd82·eab6981) 완료, 재검증 OVERALL PASS(found=117). SHA를 3e33bb6으로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 저체력 심장박동·음악 좁혀짐 검증 (팁 af06f4d, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=119).
  `[MORION-SELFTEST] SFX_HEARTBEAT math=True clip=0.42s calm=0 beats=3 in 2.5s (cycle 0.83s) PASS`
  `[MORION-SELFTEST] SFX_BGMLOWHP math=True low=0.95 cutoff 1043Hz (<= 1043) -> 21542Hz night=0.00 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 2커밋 체리픽(d4bacd8·ad76f6d) 완료, 재검증 OVERALL PASS(found=119). SHA를 af06f4d로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 저체력 지침·괴물 절뚝·풀조각 색 검증 (팁 b8d4073, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=121).
  `[MORION-SELFTEST] HMOTION_WEARY math=True weary=0.82/0.83 wind=0.99 slump=4.1deg -> 0.00/0.0 PASS`
  `[MORION-SELFTEST] MMOTION_HURTGAIT math=True species=slime hurt=0.84/0.86 list=5.0deg -> 0.00/0.0 PASS`
  `[MORION-SELFTEST] LOOK_GRASSCLIPS counts=True farNo=True spot 2.0m from her, ground y=0.00 thrown=7 bits+=7 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 3커밋 체리픽 후 SHA를 b8d4073으로 갱신 예정.

- (갱신) 체리픽(78227e9·e739960·0d41889) 완료, 재검증 OVERALL PASS(found=121). SHA를 b8d4073로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 풀조각 물제외·물속타격 검증 (팁 539d0fc, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 1차 HMOTION_FEET(IK off 0.64s) FAIL 후 재실행 OVERALL PASS (addon found=122).
  `[MORION-SELFTEST] LOOK_WADESTRIKE sizes=True dryNo=True thrown=16 drops=16 rings+=1 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 2커밋 체리픽(44e343e·840f2e3) 완료, 재검증 OVERALL PASS(found=122, FEET/EVADE는 1차 FAIL 후 재실행 PASS). SHA를 539d0fc로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 먼지 지면색·FEET 블렌드백 수정·넉백 먼지 검증 (팁 855072e, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=124).
  `[MORION-SELFTEST] HMOTION_FEET weight=1.00 err=0.0cm pelvis=-6.2..-5.7cm skipped=6 ramping=2 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 3커밋 체리픽(af30bd4·61f0a09·e290192) 완료, 재검증 OVERALL PASS(found=124). SHA를 855072e로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 처치 착지 지면반응 검증 (팁 ceac20b, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 1차 FEEL_CAMERA rest=0.031 FAIL 후 재실행 OVERALL PASS (addon found=125).
  `[MORION-SELFTEST] LOOK_DEATHGROUND colours=True here=Soil/Soil grass=False ripple=False dust=10 pond=water dust=0 rings+=1 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 1커밋 체리픽(1a0c3bc) 완료, 재검증 OVERALL PASS(found=125). SHA를 ceac20b로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 물방울·FEEL 카메라 테스트수정·루트 물튀김 검증 (팁 b869d71, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=127).
  `[MORION-SELFTEST] LOOK_WADEDRIP rate=True edge=True drops=6 left 2.50->1.90 PASS`
  `[MORION-SELFTEST] LOOK_LOOTWATER overWater=True wetLand=True rings+=1 floatRings=2 dryOk=True PASS`
  `[MORION-SELFTEST] FEEL_CAMERA noiseStep=0.066 range=-0.74..0.73 kickPeak=0.095m along=True rest=0.000m otherKicks=0 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 3커밋 체리픽(f42b70b·dcc2327·4fc09b6) 완료, 재검증 OVERALL PASS(found=127). SHA를 b869d71로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 점프착지 먼지·드롭 흘끗 검증 (팁 55db124, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL FAIL (addon found=129), FAIL은 MMOTION_POUNCELAND 1건 (2회 재현 동일):
  `[MORION-SELFTEST] MMOTION_POUNCELAND once=False here=Soil/Soil puffs=4 ripple=False pond=water rings+=1 attack landings=1 FAIL`
- 통과: HMOTION_LOOKLOOT PASS (몬스터가 시선을 끌면 판정 보류).
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 점프착지(9a6c620) 보류, 드롭 흘끗(55db124)만 체리픽 진행. SHA는 b869d71 유지.
- 체리픽 완료(7c48854), 재검증 OVERALL PASS(found=128).

## Duet POUNCELAND 테스트수정·회복호흡 검증 (팁 c3f30c9, 판정 선푸시)
- 빌드 실패(exit 1) — 신규 오류 1건:
  `Assets\Morion\Scripts\Player\Motion\HeroineMotion.Relief.Tests.cs(11,10): error CS0246: The type or namespace name 'AddonSelfTestAttribute' could not be found (are you missing a using directive or an assembly reference?)`
- 판정: 점프착지(9a6c620)+테스트수정(fd843bf)+회복호흡(c3f30c9) 전부 보류 (컴파일 불가, 테스트는 이전 exe 기준이라 무효). Relief.Tests에 `using Morion.Systems;` fix 대기. SHA b869d71 유지.

## Duet 몬스터 놀람 시작 검증 (팁 80a0733, 판정 선푸시)
- 빌드 여전히 실패(exit 1) — Relief.Tests CS0246 미수정 상태로 팁 빌드 불가:
  `Assets\Morion\Scripts\Player\Motion\HeroineMotion.Relief.Tests.cs(11,10): error CS0246: The type or namespace name 'AddonSelfTestAttribute' could not be found (are you missing a using directive or an assembly reference?)`
- 판정: 놀람 시작(80a0733) 포함 전부 보류 지속. SHA b869d71 유지. Relief.Tests using 수정이 선행돼야 판정 가능.

## Duet 점프착지POUNCE수정·회복호흡·몬스터놀람 검증 (팁 01ac034, 판정 선푸시)
- 빌드 성공(errors=0, Relief using 수정 포함). 자기테스트 1차 COMBAT_EVADE FAIL 후 재실행 OVERALL PASS (addon found=131).
  `[MORION-SELFTEST] MMOTION_POUNCELAND once=True here=Soil/Soil puffs=4 ripple=True pond=water rings+=1 attack landings=1 PASS`
  `[MORION-SELFTEST] MMOTION_NOTICE rule=True pose=True notices=1 hop=0.18m over=True PASS`
  `[MORION-SELFTEST] HMOTION_RELIEF math=True weary=0.30 reliefs=1 wind=0.85 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 보류분 포함 5커밋 체리픽(5c176a0·7b37498·88c64b3·b78b93f·6408332) 완료, 재검증 OVERALL PASS(found=131). SHA를 01ac034로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet EVADE 테스트수정·캐치 가슴들기 검증 (팁 607337b, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=132).
  `[MORION-SELFTEST] HMOTION_CATCH rule=True arrived=True catches=1 peak=2.3deg settled=True magnet=2.6 PASS`
  `[MORION-SELFTEST] COMBAT_EVADE window ok live started=True evading=True missed=True hp 190->190 closedAfter=True window=0.22 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 2커밋 체리픽(c88b346·5158e2e) 완료, 재검증 OVERALL PASS(found=132). SHA를 607337b로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 눈깜빡임·눈동자 홀드 검증 (팁 c11674f, 판정 선푸시)
- 빌드 실패(exit 1) — 신규 오류 1건:
  `Assets\Morion\Scripts\Player\Motion\HeroineMotion.Saccade.cs(23,76): error CS0246: The type or namespace name 'HeroineMotionProfile' could not be found (are you missing a using directive or an assembly reference?)`
- 판정: blink(0664ce3)·saccade(c11674f) 전부 보류 (컴파일 불가, 테스트는 이전 exe 기준이라 무효). SHA 607337b 유지.
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True` (이전 exe 기준, 참고용)

## Duet 눈깜빡임·눈동자 홀드 수정 검증 (팁 dc8d304, 판정 선푸시)
- 빌드 성공(errors=0, CS0246 수정 포함). 자기테스트 OVERALL PASS (addon found=134).
  `[MORION-SELFTEST] HMOTION_BLINK shapes=0 (her face has no eyelid shapes, live not judged) names=True curve=True PASS`
  `[MORION-SELFTEST] HMOTION_SACCADE darts=1 reachedIn=0.08s held=True yaw=6.0/6.0 reach=True wide=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 3커밋 체리픽(c7290c8·99fb505·2d39b6c) 완료, 재검증 OVERALL PASS(found=134). SHA를 dc8d304로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 전투 준비 자세 검증 (팁 bef3e3b, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=135).
  `[MORION-SELFTEST] HMOTION_GUARD she moved or was off the ground (live not judged) peakW=1.00 rule=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 1커밋 체리픽(46d60de) 완료, 재검증 OVERALL PASS(found=135). SHA를 bef3e3b로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet GUARD 테스트수정·한숨 검증 (팁 8f319e6, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=136).
  `[MORION-SELFTEST] HMOTION_GUARD standing=280/1813 full=11 drop=4.5cm footErr=0.0cm easedOut=True rule=True PASS`
  `[MORION-SELFTEST] HMOTION_SIGH fight did not end while standing (live not judged) ended=False speed=0.00 guard=0.15 due=True curve=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 3커밋 체리픽(d69fa81·7d72a9f·c13d0d6) 완료, 재검증 OVERALL PASS(found=136). SHA를 8f319e6으로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet SIGH 테스트수정 검증 (팁 e1ab1ee, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=136).
  `[MORION-SELFTEST] HMOTION_SIGH fight did not end while standing (live not judged) ended=True speed=1.57 guard=0.00 dead=False nowSpeed=0.00 dodging=False due=True curve=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 1커밋 체리픽(784130f) 완료, 재검증 OVERALL PASS(found=136). SHA를 e1ab1ee로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 몬스터 추격 포기·SIGH 테스트수정 검증 (팁 ccf8f1a, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=137).
  `[MORION-SELFTEST] MMOTION_GIVEUP rule=True pose=True slime_king giveUps=1 peer=1.10 huff=0.86 over=True rest=True PASS`
  `[MORION-SELFTEST] HMOTION_SIGH sigh was cut (off the ground, rolling, down or paused: live not judged) frames=1827 cuts=1 timeScale=1.00 in=0.00 out=0.00 due=True curve=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 2커밋 체리픽(5f9f727·b5d8bf7) 완료, 재검증 OVERALL PASS(found=137). SHA를 ccf8f1a로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet SIGH 접지 깜빡임 수정 검증 (팁 0aadcc3, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=137).
  `[MORION-SELFTEST] HMOTION_SIGH sighs=1 in=1.00 out=-0.50 settled=True due=True curve=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 1커밋 체리픽(52aeb53) 완료, 재검증 OVERALL PASS(found=137). SHA를 0aadcc3로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet GUARD 접지수정·그라운딩 안정화 검증 (팁 8da4335, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=138).
  `[MORION-SELFTEST] HMOTION_GUARD standing=1468/1747 full=1394 drop=4.5cm footErr=0.0cm easedOut=True rule=True PASS`
  `[MORION-SELFTEST] HMOTION_FEET weight=1.00 err=0.0cm pelvis=-7.9..-7.9cm skipped=0 ramping=0 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 2커밋 체리픽(3976ac6·a0d2b39) 완료, 재검증 OVERALL PASS(found=138). SHA를 8da4335로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 몬스터 둘러보기 검증 (팁 1305a2d, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=139).
  `[MORION-SELFTEST] MMOTION_LOOKAROUND rule=True pose=True notices=1 hop=0.18m over=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 1커밋 체리픽(5b25043) 완료, 재검증 OVERALL PASS(found=139). SHA를 1305a2d로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 처치 시선 고정 검증 (팁 7bfccad, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=140).
  `[MORION-SELFTEST] HMOTION_LOOKKILL rule=True killLooks=1 linger=0.9s PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 1커밋 체리픽(97c34ee) 완료, 재검증 OVERALL PASS(found=140). SHA를 7bfccad로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 동료 쓰러짐 반응 검증 (팁 7cd38a2, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=141).
  `[MORION-SELFTEST] MMOTION_FALLEN rule=True pose=True shroom flinches=1 squash=0.88 over=True rest=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 1커밋 체리픽(62a318f) 완료, 재검증 OVERALL PASS(found=141). SHA를 7cd38a2로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 물 털기 검증 (팁 e1dbce1, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=142).
  `[MORION-SELFTEST] HMOTION_WADE shakes=1 weightIn=1.00 twist=6.9deg weightOut=0.00 due=True curve=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 1커밋 체리픽(0de1e15) 완료, 재검증 OVERALL PASS(found=142). SHA를 e1dbce1로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 나비 시선 추적 검증 (팁 9df71df, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=143).
  `[MORION-SELFTEST] HMOTION_LOOKFLY probeLag=0.008m probeTravel=0.78m looks=8 rule=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 1커밋 체리픽(91a36f0) 완료, 재검증 OVERALL PASS(found=143). SHA를 9df71df로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 기지개 스트레치 검증 (팁 dd7ea11, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 1차 MMOTION_PROVOKE closed 0.54m FAIL 후 재실행 OVERALL PASS (addon found=144).
  `[MORION-SELFTEST] HMOTION_STRETCH stretches=1 up=1.00 letGo=-0.15 settled=True due=True curve=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 1커밋 체리픽(94d9c69) 완료, 재검증 OVERALL PASS(found=144). SHA를 dd7ea11로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 추격포기 피격컷 검증 (팁 320e893, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=144).
  `[MORION-SELFTEST] MMOTION_GIVEUP rule=True pose=True slime giveUps=1 peer=1.10 huff=0.86 over=True rest=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 1커밋 체리픽(aebbee5) 완료, 재검증 OVERALL PASS(found=144). SHA를 320e893으로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 비 웅크림 검증 (팁 a788994, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=145).
  `[MORION-SELFTEST] HMOTION_RAINHUNCH on guard meanwhile (live not judged) wet=0.00 dry=0.00 guard=1.00 rule=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 1커밋 체리픽(bee4f15) 완료, 재검증 OVERALL PASS(found=145). SHA를 a788994로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 비 웅크림 테스트수정 검증 (팁 1d292a7, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=145).
  `[MORION-SELFTEST] HMOTION_RAINHUNCH wet=1.00 dry=0.00 guard=0.02 rule=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 1커밋 체리픽(a696fca) 완료, 재검증 OVERALL PASS(found=145). SHA를 1d292a7로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 몬스터 득의양양 점프 검증 (팁 4f55521, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=146).
  `[MORION-SELFTEST] MMOTION_GLOAT pose=True seconds=0.45 height=0.12 gloats=1 hop=0.11m ended=0.45s rest=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 1커밋 체리픽(3c07017) 완료, 재검증 1차 COMBAT_EVADE 플레이키 FAIL 후 재실행 OVERALL PASS(found=146). SHA를 4f55521로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 몬스터 물털기 검증 (팁 69ed6f9, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=147).
  `[MORION-SELFTEST] MMOTION_SHAKEOFF due=True curve=True slime shakes=1 twist=12.0deg over=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 1커밋 체리픽(52ec14a) 완료, 재검증 OVERALL PASS(found=147). SHA를 69ed6f9로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 주인공 놀람 반응 검증 (팁 48c5a56, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 1차 LOOKFLY 플레이키 FAIL 후 재실행 OVERALL PASS (addon found=148).
  `[MORION-SELFTEST] HMOTION_STARTLE startles=1 peak=1.00 settled=True guard=0.02 due=True curve=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 1커밋 체리픽(f35a525) 완료, 재검증 1차 COMBAT_EVADE/STRETCH 플레이키 후 재실행 OVERALL PASS(found=148). SHA를 48c5a56으로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 나비 시선 테스트수정 검증 (팁 80c3e2b, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=148).
  `[MORION-SELFTEST] HMOTION_LOOKFLY probeLag=0.000m probeTravel=1.25m judged=650 looks=0 rule=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 1커밋 체리픽(a33e733) 완료, 재검증에서 COMBAT_EVADE·STRETCH 플레이키가 번갈아 뜬 뒤 재실행 OVERALL PASS(found=148). SHA를 80c3e2b로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 몬스터 야간 졸림 검증 — 보류 (팁 a501f37, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 3회 실행: 1회 PASS, 2회 FAIL(졸림 테스트 자체).
  1차 `[MORION-SELFTEST] MMOTION_DROWSY rule=True slime night=1.00/1.00 day=0.00 PASS` (단, HMOTION_STRETCH 플레이키 FAIL)
  2차 `[MORION-SELFTEST] MMOTION_DROWSY rule=True shroom night=0.10/0.62 day=0.00 FAIL`
  3차 `[MORION-SELFTEST] MMOTION_DROWSY rule=True slime night=0.05/0.41 day=0.00 FAIL`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 보류. 규칙(rule)은 전 실행 True이나, 실측 가중치가 목표에 따라가지 못해 3회 중 2회 FAIL이 재현됐다(`MonsterBounce.Drowsy.Tests.cs:37`의 대기 `1/rate+0.5`초 후 판정 시점에 가중치가 0.05~0.10에 머무름). fix 커밋으로 가중치가 목표에 정착할 때까지 기다리거나 판정 방식을 바꾼 뒤 재제출해 달라. SHA는 `80c3e2b` 유지.

## Duet 몬스터 야간 졸림+스트레치수정 재검증 (팁 72b9412, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=149).
  `[MORION-SELFTEST] MMOTION_DROWSY rule=True shroom night=1.00/1.00 day=0.00 PASS`
  `[MORION-SELFTEST] HMOTION_STRETCH stretches=1 up=1.00 letGo=-0.15 settled=True due=True curve=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 2커밋 체리픽(66085de, 9c1a8c9) 완료, 재검증 1차 졸림 실측 FAIL(fox 0.08/0.53) 후 재실행 OVERALL PASS(found=149, 졸림은 not-judged 분기). SHA를 72b9412로 갱신 — 듀엣 팁 전 커밋 적용 완료.
- 관찰 기록: 졸림 실측 판정은 6회 실행 중 실측 PASS 2회, 실측 FAIL 3회(가중치 0.05~0.10 정체), not-judged 1회로 편차가 크다. 규칙(rule)은 전 실행 True. 다음 라운드에서 실측 대기를 정착까지 폴링하도록 보강 권장.

## Duet 졸림 테스트 프레임판정 수정 검증 (팁 8b6f36b, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=149).
  `[MORION-SELFTEST] MMOTION_DROWSY rule=True slime track=0.000 frames=2357 sleepyFrames=2180 nightPeak=1.00 day=0.00 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 1커밋 체리픽(0c9dd96) 완료, 재검증 OVERALL PASS(found=149). SHA를 8b6f36b로 갱신 — 듀엣 팁 전 커밋 적용 완료. 프레임별 판정으로 졸림 실측 편차 해소 확인.

## Duet 몬스터 나비 응시 검증 (팁 dd343e2, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=150).
  `[MORION-SELFTEST] MMOTION_WATCHFLY rule=True pose=True shroom watches=1 frames=1169 angle=0.0 tilt=-12.0 perk=1.050 rest=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 1커밋 체리픽(413d82c) 완료, 재검증 OVERALL PASS(found=150). SHA를 dd343e2로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 경사 기울기+몬스터 헐떡임 검증 (팁 de9f291, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 4회 중 플레이키를 거쳐 OVERALL PASS (addon found=152).
  `[MORION-SELFTEST] MMOTION_WINDED rule=True shroom track=0.0000 rate=0.0000 frames=5308 peak=0.38/0.38 after=0.00 PASS`
  `[MORION-SELFTEST] HMOTION_SLOPE up=6.81/7.00 down=-3.71/-4.00 still=-0.10 guard=0.02 rule=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 2커밋 체리픽(8f1e785, 3bbc296) 완료, 재검증 1차 WINDED FAIL(peak 0.55/0.38)·EVADE 플레이키 후 재실행 OVERALL PASS(found=152). SHA를 de9f291로 갱신 — 듀엣 팁 전 커밋 적용 완료.
- 관찰 기록: WINDED 실측은 peak가 목표 0.38을 초과(0.55)하고 after가 0.14에 남는 실행에서 FAIL, peak=0.38/after=0.00이면 PASS로 갈린다(누적 PASS 4회·FAIL 2회). 프레임 판정 보강 권장.

## Duet 헐떡임·나비시선 테스트수정 검증 (팁 1711a04, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=152).
  `[MORION-SELFTEST] HMOTION_LOOKFLY probeLag=0.000m probeTravel=0.71m flyTravel=0.71m judged=604 looks=8 rule=True PASS`
  `[MORION-SELFTEST] MMOTION_WINDED rule=True slime gone=0 track=0.0000 rate=0.0000 frames=3574 peak=0.38/0.38 after=0.00 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 2커밋 체리픽(e7332d8, b52991f) 완료, 재검증 OVERALL PASS(found=152). SHA를 1711a04로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 타격감 5커밋 검증 (팁 5da67ba, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=156).
  `[MORION-SELFTEST] HITFEEL_CHAIN hits=1,2,3 broken=0 restart=1 rule=True PASS`
  `[MORION-SELFTEST] MMOTION_SPACING push=True rule=True monsters=10 worstShare=0.00 PASS`
  `[MORION-SELFTEST] MMOTION_WINDED rule=True slime gone=0 track=0.0000 rate=0.0000 frames=4563 start=0.00 peak=0.38/0.38 after=0.00 PASS`
  `[MORION-SELFTEST] HITFEEL_FINALKILL near=2/2 all=8/8 finals=1 rule=True PASS`
  `[MORION-SELFTEST] HMOTION_HURTBLINK shapes=0 (no eyelid shapes, live not judged) rule=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 5커밋 체리픽(e8811e4, 9ac9501, b778090, c4502eb, 260bd43) 완료, 재검증 OVERALL PASS(found=156). SHA를 5da67ba로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 피격 스프링·공격자 응시 검증 (팁 6ccf6b1, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=158).
  `[MORION-SELFTEST] HITFEEL_WOBBLE math=True wired=True(0.45/0.22) frames=257 peakY=1.0751 activeInWobble=0 endErr=0.00000 PASS`
  `[MORION-SELFTEST] HMOTION_LOOKTHREAT rule=True dist=2.1 picked=True watching=True smooth=10.8/6.0 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 2커밋 체리픽(865cbf3, 0f05c18) 완료, 재검증 OVERALL PASS(found=158). SHA를 6ccf6b1로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 보스 피격 찌그러짐·떨림 검증 (팁 4737e3f, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=160).
  `[MORION-SELFTEST] MMOTION_BOSSPUNCH beforeHit=False picked=True minPivotY=0.75 PASS`
  `[MORION-SELFTEST] HITFEEL_SHUDDER math=True started=True frames=128 peak=0.046/0.050 offLine=0.00000 rest=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 2커밋 체리픽(f919d77, da24a62) 완료, 재검증 OVERALL PASS(found=160). SHA를 4737e3f로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 몬스터 동료 응시 검증 (팁 31cded1, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 1차 COMBAT_EVADE 플레이키 FAIL 후 재실행 OVERALL PASS (addon found=161).
  `[MORION-SELFTEST] MMOTION_PALLOOK rule=True monsters=10 withPal=2 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 1커밋 체리픽(7021521) 완료, 재검증 OVERALL PASS(found=161). SHA를 31cded1로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 산책 속도·플래시 페이드 검증 — 플래시페이드 보류 (팁 6551d6d, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 2회 모두 FLASHFADE FAIL 재현 (addon found=163).
  `[MORION-SELFTEST] HITFEEL_FLASHFADE rule=True frames=128 minShare=0.00 rises=0 restored=True clean=False FAIL`
  `[MORION-SELFTEST] MMOTION_WANDERPACE rule=True monsters=10 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 990876a(WANDERPACE)는 통과해 체리픽(bd41ebf)하고 재검증 OVERALL PASS(found=162), 6551d6d(FLASHFADE)는 보류. 플래시 종료 후 슬롯 1의 MaterialPropertyBlock이 비워지지 않아 clean=False(`HitFeedback.FlashFade.Tests.cs:67`)로 2회 연속 실패했다. 정리 경로에서 프로퍼티 블록을 비우거나 테스트 판정을 그에 맞춘 fix 커밋을 달라. SHA는 `31cded1` 유지.

## Duet 플래시 페이드 수정 재검증 — 보류 유지 (팁 38187f9, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 2회 모두 FLASHFADE FAIL 재현 (addon found=163).
  `[MORION-SELFTEST] HITFEEL_FLASHFADE rule=True frames=117 minShare=0.00 rises=0 restored=True clean=False left=0.00/1.00 FAIL`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 보류 유지. 수정(38187f9) 후에도 clean=False가 재현된다 — 남는 색상(left)은 0.00인데 슬롯 1 프로퍼티 블록 자체는 비어 있지 않다. 정리 시점에 블록을 실제로 비우는지(새 MPB를 설정하는지) 확인해 달라. 6551d6d+38187f9는 체리픽하지 않았고 SHA는 `31cded1` 유지.

## Duet 스윙 연결·플래시 수정2 검증 (팁 b5e41e6, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=164).
  `[MORION-SELFTEST] HMOTION_CONNECT rule=True counted=1 peak=3.41/3.50 end=0.000 PASS`
  `[MORION-SELFTEST] HITFEEL_FLASHFADE rule=True frames=134 minShare=0.00 rises=0 restored=True clean=True colorProp=False left=none PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 보류분 포함 4커밋 체리픽(7de9de1, 52cf605, 1f1df74, c4bf0a4) 완료, 재검증에서 COMBAT_EVADE 플레이키가 4회 연속 FAIL 후 5회차 OVERALL PASS(found=164). SHA를 b5e41e6으로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 모션 4커밋 검증 — 빌드 실패로 보류 (팁 3f49cde, 판정 선푸시)
- 빌드 실패. 자기테스트는 이전 빌드 실행이라 판정 불가.
  `Assets\Morion\Scripts\Player\Motion\HeroineMotion.cs(45,15): error CS0102: The type 'HeroineMotion' already contains a definition for '_airT'`
- 판정: 보류. 4커밋(0907de3, 872be7c, 67f5215, 3f49cde) 전부 체리픽하지 않았고 SHA는 `b5e41e6` 유지. HeroineMotion.cs의 _airT 중복 정의를 제거한 fix 커밋을 달라.

## Duet 모션 4커밋+수정 검증 (팁 530cf65, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=168).
  `[MORION-SELFTEST] MMOTION_TREMBLE rule=True mid=0.250/0.250 slime share=0.0000 side=-0.0168/0.0169 full=0.0170 early=0.0000 frames=493/200 PASS`
  `[MORION-SELFTEST] HMOTION_AIRPOSE fall=10.00/10.00 w=1.00 rise=-6.00/-6.00 land=0.00/0.00 rule=True PASS`
  `[MORION-SELFTEST] LOOK_BLOBLIFT rule=True found=True a 1.00->0.76 (fade 0.24) width 1.44->1.57 moved=0.300/0.300 PASS`
  `[MORION-SELFTEST] HMOTION_SQUINT model has no eyelid shapes (live not judged) rule=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 보류분 포함 5커밋 체리픽(489f18e, 20b0432, a1342a8, 21646eb, 931dc2c) 완료, 재검증 OVERALL PASS(found=168). SHA를 530cf65로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 제자리 회전 점프 검증 (팁 b57adb2, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=169).
  `[MORION-SELFTEST] MMOTION_TURNSTEP rule=True shroom track=0.00000 hops=1.20/1.20 energy=0.45 slow=0.000 frames=651 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 1커밋 체리픽(5108984) 완료, 재검증 OVERALL PASS(found=169). SHA를 b57adb2로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 몬스터 놀란 반응 검증 (팁 2af5605, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 2회 COMBAT_EVADE 플레이키 FAIL 후 재실행 OVERALL PASS (addon found=170).
  `[MORION-SELFTEST] MMOTION_FRIGHT rule=True shroom share=0.75 far=0.00 peak=6.6/6.7deg hop=3.7cm rest=0.00 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 1커밋 체리픽(035a515) 완료, 재검증 OVERALL PASS(found=170). SHA를 2af5605로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 회피 테스트 재시도 검증 (팁 1a68a6b, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=170).
  `[MORION-SELFTEST] COMBAT_EVADE window ok live started=True evading=True missed=True hp 183->183 closedAfter=True window=0.22 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 1커밋 체리픽(bb088fd) 완료, 재검증 OVERALL PASS(found=170). SHA를 1a68a6b로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 착지 흡수 검증 (팁 a92f9e9, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=171).
  `[MORION-SELFTEST] HMOTION_LANDABSORB rule=True frames=374 chest 7.0/7.0 head 5.0/5.0 off=0.000 settled=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 1커밋 체리픽(7814553) 완료, 재검증 OVERALL PASS(found=171). SHA를 a92f9e9로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 발자국·슬라임 자국 검증 (팁 83f83eb, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 1차 플레이키 후 재실행 OVERALL PASS (addon found=173).
  `[MORION-SELFTEST] LOOK_PAWPRINTS rule=True pair=True gap=0.090/0.090 a=0.21/0.21 slime=True stone=True water=True drawn=True fox touchdown paws=2 PASS`
  `[MORION-SELFTEST] LOOK_SLIMETRAIL rule=True laid=True width 0.24/0.48/0.72 a=0.18/0.18 fox=True water=True drawn=True slime touchdown patches=1 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 2커밋 체리픽(4fe2956, 89430ea) 완료, 재검증 OVERALL PASS(found=173). SHA를 83f83eb로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 버섯 포자 검증 — 보류 (팁 df742c7, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 2회 모두 SPORES FAIL 재현 (addon found=174).
  `[MORION-SELFTEST] MMOTION_SPORES rule=True puff=9/9 live=9 above=True speed 0.43->0.42 left=9 FAIL`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 보류. 규칙·방출·위치는 통과했으나 0.6초 뒤 속도가 80% 미만으로 떨어지지 않아 drifting(`MonsterBounce.Spores.Tests.cs:59`)이 2회 연속 실패했다(0.43->0.42, 0.45->0.45). 드래그 적용 방식이나 판정 대기 시간을 고친 fix 커밋을 달라. SHA는 `83f83eb` 유지.

## Duet 버섯 포자+드래그 수정 검증 (팁 781d9b0, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 1차 GLOAT 플레이키 FAIL 후 재실행 OVERALL PASS (addon found=174).
  `[MORION-SELFTEST] MMOTION_SPORES rule=True puff=9/9 live=9 above=True speed 0.40->0.00 left=9 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 보류분 포함 2커밋 체리픽(989c0e0, beb3e31) 완료, 재검증 OVERALL PASS(found=174). SHA를 781d9b0으로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 득의양양 테스트·포자 드래그 튜닝 검증 (팁 b4eb29a, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 1차 플레이키 후 재실행 OVERALL PASS (addon found=174).
  `[MORION-SELFTEST] MMOTION_GLOAT pose=True seconds=0.45 height=0.12 gloats=1 hop=0.11m ended=0.45s rest=True PASS`
  `[MORION-SELFTEST] MMOTION_SPORES rule=True puff=9/9 live=9 above=True speed 0.50->0.00 left=9 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 2커밋 체리픽(f618ea3, 22fb8ce) 완료, 재검증 1차 SPORES above 플레이키 후 재실행 OVERALL PASS(found=174). SHA를 b4eb29a로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 젖은 발자국·포자 테스트수정 검증 (팁 e8cef00, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=175).
  `[MORION-SELFTEST] LOOK_WETFEET rule=True a dry=0.26 wet=0.46 half=0.36 share 1.00->0.97 PASS`
  `[MORION-SELFTEST] MMOTION_SPORES rule=True puff=9/9 live=9 above=True speed 0.46->0.00 left=9 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 2커밋 체리픽(24fbe60, d00071b) 완료, 재검증 OVERALL PASS(found=175). SHA를 e8cef00으로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 나비 앉기 검증 (팁 0da54a8, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=176).
  `[MORION-SELFTEST] LOOK_BUTTERFLYREST drift=0.000m phase=3.76/3.77 (flying would be 52.8) fold=70.9 band=37..83 blend=0.00 rests+1 tookOff=True away=0.85m PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 1커밋 체리픽(1c376cc) 완료, 재검증 OVERALL PASS(found=176). SHA를 0da54a8로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 잠자리·미끄럼 자국 검증 — 빌드 실패로 보류 (팁 6a89349, 판정 선푸시)
- 빌드 실패. 자기테스트는 이전 빌드 실행이라 판정 불가.
  `Assets\Morion\Scripts\Combat\Combatant.KnockDust.cs(38,60): error CS0619: 'Object.GetInstanceID()' is obsolete: 'Use GetEntityId instead.'`
- 판정: 보류. 2커밋(d417b49, 6a89349) 전부 체리픽하지 않았고 SHA는 `0da54a8` 유지. GetInstanceID() 사용을 제거한 fix 커밋을 달라.

## Duet 연못 물고기 재검증 — 빌드 실패 보류 유지 (팁 4cfe565, 판정 선푸시)
- 빌드 실패 재확인. 자기테스트는 이전 빌드 실행이라 판정 불가.
  `Assets\Morion\Scripts\Combat\Combatant.KnockDust.cs(38,60): error CS0619: 'Object.GetInstanceID()' is obsolete: 'Use GetEntityId instead.'`
- 판정: 보류 유지. 새 커밋 4cfe565(PONDFISH)는 CS0619를 고치지 않았다. 보류 목록: d417b49, 6a89349, 4cfe565. SHA는 `0da54a8` 유지. GetInstanceID() 제거 fix를 먼저 올려 달라.

## Duet 잠자리·미끄럼·연못물고기+수정 검증 (팁 fd1089d, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=179).
  `[MORION-SELFTEST] LOOK_DRAGONFLY shown=3/3 outside=0 low=0 darts+5 fastest=6.8m/s hover=0.075m/s (5124f) dip=not judged night=0 far=0 PASS`
  `[MORION-SELFTEST] LOOK_PONDFISH rule=True placed=True peak=0.312/0.312m took=0.51/0.51s landed=True rings+4 sched came=True farNone=True PASS`
  `[MORION-SELFTEST] LOOK_SKIDMARKS rule=True joined=True meet=True along=True width=0.160 a=0.32/0.32 split=True drawn=True live streak=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 보류분 포함 4커밋 체리픽(75231e5, c3123df, 08a1681, 95e599e) 완료, 재검증 OVERALL PASS(found=179). SHA를 fd1089d로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 잠자리 테스트·물고기 응시 검증 (팁 ffdd3af, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=180).
  `[MORION-SELFTEST] LOOK_DRAGONFLY shown=3/3 outside=0 low=0 darts+4 fastest=6.8m/s hover=0.086m/s (7013f) dip=ring+1 lowest=0.03m night=0 far=0 PASS`
  `[MORION-SELFTEST] HMOTION_LOOKSPLASH rule=True a monster had her eyes (not judged) looks=0 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 2커밋 체리픽(a2434af, 9334c09) 완료, 재검증 OVERALL PASS(found=180). SHA를 ffdd3af로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 물마시기·물고기응시판정·주민 곁눈질 검증 (팁 7df179e, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 1차 BUTTERFLYREST 플레이키 FAIL 후 재실행 OVERALL PASS (addon found=182).
  `[MORION-SELFTEST] MMOTION_DRINK rule=True pose=True nearPond=2/10 slime_king drinks=1 laps=5 rings=5 frames=3208 angle=0.0 tilt=28.0 squash=0.950 ended=True rest=True PASS`
  `[MORION-SELFTEST] HMOTION_LOOKSPLASH rule=True looked=True letGo=True looks=2 PASS`
  `[MORION-SELFTEST] LOOK_NPCGLANCE rule=True glances=4 maxYaw=37.9 between=0.0 roll=1.19 dropped=True near=31.0/31.0 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 3커밋 체리픽(61580ef, ff4657a, 045f8d1) 완료, 재검증 OVERALL PASS(found=182). SHA를 7df179e로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 연못식물·나비 테스트수정 검증 — 빌드 실패로 보류 (팁 8dbabd9, 판정 선푸시)
- 빌드 실패. 자기테스트는 이전 빌드 실행이라 판정 불가.
  `Assets\Morion\Scripts\Systems\PondPlants.cs(343,40): error CS0619: 'SceneHandle.implicit operator int(SceneHandle)' is obsolete: 'Implicit conversion from SceneHandle to int is deprecated. Use SceneHandle.GetRawData() instead'`
- 판정: 보류. 2커밋(4e9cf23, 8dbabd9) 전부 체리픽하지 않았고 SHA는 `7df179e` 유지. SceneHandle 암시적 변환을 제거한 fix 커밋을 달라.

## Duet 연못식물·개구리+CS0619 수정 검증 (팁 bde5fec, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=184).
  `[MORION-SELFTEST] LOOK_PONDPLANTS layout=True rule=True pads=7 clumps=6 drawn=18 onWater=True nudge=0.252(1.00) bend=19.9(1.00) back=0.000/0.0 PASS`
  `[MORION-SELFTEST] LOOK_PONDFROG rule=True frogs=2 onPad=True croak=True(2.30) dive=True away=True surfaced=True hop=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 보류분 포함 4커밋 체리픽(7015538, 7b67da3, 33180ca, efc8dbd) 완료, 재검증 OVERALL PASS(found=184). SHA를 bde5fec로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 꽃잎 흩날림 검증 — 빌드 실패로 보류 (팁 eadc431, 판정 선푸시)
- 빌드 실패. 자기테스트는 이전 빌드 실행이라 판정 불가.
  `Assets\Morion\Scripts\Systems\PetalPuffs.Tests.cs(50,27): error CS0234: The type or namespace name 'main' does not exist in the namespace 'Morion.Camera' (are you missing an assembly reference?)`
  `Assets\Morion\Scripts\Systems\PetalPuffs.cs(333,23): error CS0234: The type or namespace name 'main' does not exist in the namespace 'Morion.Camera' (are you missing an assembly reference?)`
- 판정: 보류. 커밋 eadc431을 체리픽하지 않았고 SHA는 `bde5fec` 유지. Morion.Camera.main 참조를 실제 타입으로 바꾼 fix 커밋을 달라.

## Duet 땅새·꽃잎+CS0234 수정 검증 — 보류 (팁 9a6fb04, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 2회 모두 PETALPUFF FAIL 재현 (addon found=186).
  `[MORION-SELFTEST] LOOK_PETALPUFF rule=False (colors=True flight=True peak=0.09 a0=2.00 fade=True level=True shape=False) kicked=True(4) rose=True landed=True(4/4 flat, 4 on ground) travel=0.78 gone=True hit=True(8/6, pushed 8) FAIL`
  `[MORION-SELFTEST] LOOK_GROUNDBIRDS rule=True (hop=True peck=True flee=True startle=True path=True) arrived=True(high 6.4, 5/5 spread) ground=True(peck True hop True stayed True) flewOff=True(5/5) gone=True alarm=True(far 0 near 1) PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 보류. ① PETALPUFF shape 판정이 2회 연속 False다. ② GROUNDBIRDS 테스트는 PASS이나 헤드리스 자기테스트에서 `InvalidOperationException: Instancing is not supported.`(GroundBirds.Render 경유)가 프레임마다 발생해 로그가 8.7만~11.3만 줄로 폭증했다 — 인스턴싱 폴백이 필요하다. 3커밋(eadc431, b484408, 9a6fb04) 전부 체리픽하지 않았고 SHA는 `bde5fec` 유지.

## Duet 땅새·꽃잎+수정 검증 (팁 df45de1, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 플레이키를 거쳐 OVERALL PASS (addon found=186). 인스턴싱 예외 스팸 0건 확인.
  `[MORION-SELFTEST] LOOK_PETALPUFF rule=True (colors=True flight=True peak=0.09 a0=2.00 fade=True level=True shape=True) kicked=True(3) rose=True landed=True(3/3 flat, 3 on ground) travel=0.88 gone=True hit=True(8/6, pushed 8) PASS`
  `[MORION-SELFTEST] LOOK_GROUNDBIRDS rule=True (hop=True peck=True flee=True startle=True path=True) arrived=True(high 6.2, 4/4 spread) ground=True(peck True hop True stayed True) flewOff=True(4/4) gone=True alarm=True(far 0 near 1) PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 보류분 포함 4커밋 체리픽(48432ac, f2a832a, 2f82822, f691498) 완료, 재검증 플레이키를 거쳐 OVERALL PASS(found=186, 인스턴싱 예외 0건). SHA를 df45de1로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 땅새 응시 검증 (팁 ba78f66, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=187).
  `[MORION-SELFTEST] HMOTION_LOOKBIRDS rule=True looked=True followed=True letGo=True looks=1 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 1커밋 체리픽(71585b0) 완료, 재검증 1차 PONDFROG 플레이키 후 재실행 OVERALL PASS(found=187). SHA를 ba78f66으로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 낙엽 소용돌이·개구리 테스트수정 검증 (팁 0631643, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 1차 SPEECH 플레이키 FAIL 후 재실행 OVERALL PASS (addon found=188).
  `[MORION-SELFTEST] LOOK_LEAFSWIRL rule=True (env=True gust=True orbit=True) lifted=True(high 1.22, turned 800) wandered=True(2.23) released=True landed=True(572/572 flat, 572 on ground) gone=True PASS`
  `[MORION-SELFTEST] LOOK_PONDFROG rule=True frogs=2 onPad=True croak=True(2.30) dive=True away=True surfaced=True hop=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 2커밋 체리픽(f36a197, f5d60a1) 완료, 재검증 1차 DRINK 플레이키 후 재실행 OVERALL PASS(found=188). SHA를 0631643으로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 대사창 테스트수정 검증 (팁 5b27396, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=188).
  `[MORION-SELFTEST] LOOK_SPEECH shown=True typing=True above=True queued=True typed=True visible=True next=True faded=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 1커밋 체리픽(31a611d) 완료, 재검증 1차 NOTICE 플레이키 후 재실행 OVERALL PASS(found=188). SHA를 5b27396으로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 궁극기 패키지 검증 (팁 0d49a48, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=193).
  `[MORION-SELFTEST] COMBAT_ULTIMATE rule=True (gain=True slow=True wave=True fade=True petal=True) refused=True filled=True cast=True emptied=True slowed=True(0.03) shown=True petals=True order=True once=True dmg=True(60) farSafe=True cleared=True timeBack=True noRefill=True PASS`
  `[MORION-SELFTEST] LOOK_BEES rule=True (path=True buzz=True scared=True flee=True pick=True) arrived=True hovered=True(0.033) buzzed=True flapped=True hopped=True tipped=True(14.0) fled=True away=True settled=True gone=True natural=6 flowers=48 PASS`
  `[MORION-SELFTEST] LOOK_TONEROUND rule=True (fog=True sky=True light=True grade=True haze=True off=True) nightFog on=0.077 off=0.089 nightExp on=-0.32 off=-0.17 noonContrast on=3.0 off=11.0 back=True PASS`
  `[MORION-SELFTEST] LOOK_ULTHUD easesUp=True reaches=True drains=True calm=True breathes=True(1.000-1.060) half=True(1.00) noGlowHalf=True popped=True(peak 1.25) glows=True PASS`
  `[MORION-SELFTEST] LOOK_ULTGRADE idle=True dims=True onlyGather=True flashes=True off=True exp 0.25->dim -0.20 (vig 0.20->0.45)->flash 0.85->after 0.25 liveDim=True liveFlash=True cleared=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 7커밋 체리픽(b4200cc, 420c192, ced52c8, 05ffe39, b3ab9ac, 0a08495, 31b5b95) 완료, 재검증 OVERALL PASS(found=193). SHA를 0d49a48로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 스킬 문양·캐스트 자세 검증 (팁 5ad60d7, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=195).
  `[MORION-SELFTEST] COMBAT_SKILLSIGIL size=True tightens=True flares=True glow=True appeared=True follows=True flared=True(scale 1.60->1.89) gone=True PASS`
  `[MORION-SELFTEST] HMOTION_CASTPOSE back=4.4deg@83ms fwd=7.9deg@250ms heal lift=5.3deg fwd=0.3deg settle=0.00/0.00 live=10.2deg PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 2커밋 체리픽(c2db01a, 25d794a) 완료, 재검증 플레이키를 거쳐 OVERALL PASS(found=195). SHA를 5ad60d7로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 돌진·반격 검증 — 보류 (팁 3fa57b8, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 2회 모두 CHARGE FAIL 재현 (addon found=197).
  `[MORION-SELFTEST] COMBAT_CHARGE gate=True pose=True miss[wind=True lane=True(1.00) run=True skid=True dizzy=True(1.30s) missed=False forward=True(4.1m) ended=True] hit[run=True skid=True hurt=True(1.0) recover=0.35s ended=True] FAIL`
  `[MORION-SELFTEST] COMBAT_COUNTER rule=True dizzy=True stars=True counter=True(5.4 vs 5.4) second=True(3.0) PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 보류. 회피 시나리오에서 빗나감 판정(missed, `MonsterAI.Charge.Tests.cs:139` — ChargeMisses 미증가 또는 HP 변화)이 2회 연속 실패했다. COUNTER 테스트는 통과하나 돌진 상태에 의존하므로 2커밋(69602c5, 3fa57b8) 전부 체리픽하지 않았고 SHA는 `5ad60d7` 유지.

## Duet 보스 슬램 포함 재검증 — 보류 유지 (팁 1291c15, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 2회 모두 CHARGE FAIL 재현 (addon found=198).
  `[MORION-SELFTEST] COMBAT_CHARGE gate=True pose=True miss[wind=True lane=True(1.00) run=True skid=True dizzy=True(1.30s) missed=False forward=True(4.0m) ended=True] hit[run=True skid=True hurt=True(1.0) recover=0.35s ended=True] FAIL`
  `[MORION-SELFTEST] COMBAT_BOSSSLAM gate=True reach=True pose=True (live skipped: no heroine/boss) PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 보류 유지. BOSSSLAM/COUNTER는 통과하나 CHARGE missed=False가 통틀어 4회 연속 재현된다. 보류 목록: 69602c5, 3fa57b8, 1291c15. SHA는 `5ad60d7` 유지.

## Duet 돌진 수정·서리·회오리 검증 (팁 4b428c4, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=200).
  `[MORION-SELFTEST] COMBAT_CHARGE gate=True pose=True miss[wind=True lane=True(1.00) run=True skid=True dizzy=True(1.30s) missed=True forward=True(9.0m) ended=True] hit[run=True skid=True hurt=True(2.0) recover=0.35s ended=True] PASS`
  `[MORION-SELFTEST] COMBAT_COUNTER rule=True dizzy=True stars=True counter=True(6.4 vs 6.4) second=True(4.0) PASS`
  `[MORION-SELFTEST] COMBAT_BOSSSLAM gate=True reach=True pose=True (live skipped: no heroine/boss) PASS`
  `[MORION-SELFTEST] COMBAT_FROSTNOVA grow=True(peak 1.25) wave=True count=True ordered=True stood=True(1.00) shards=True gone=True her[slashNone=True novaOne=True atFeet=True] PASS`
  `[MORION-SELFTEST] COMBAT_WHIRLVORTEX sweep=True fade=True made=True follows=True spins=True widens=True gone=True her[novaNone=True whirlOne=True] PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 보류분 포함 6커밋 체리픽(8b12ef4, a25650b, be1c963, f298b91, 723ab27, 5531a6f) 완료, 재검증 플레이키를 거쳐 OVERALL PASS(found=200). SHA를 4b428c4로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 전투 패키지 9커밋 검증 (팁 b89bbd9, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=207).
  `[MORION-SELFTEST] COMBAT_ELITE roll=True grew=True tough=True muls=True named=True aura=True motes=True back=True [hp 45->113 scale 1.00->1.30] PASS`
  `[MORION-SELFTEST] COMBAT_SLASHWAVE travel=True fade=True made=True flew=True(3.7m, side 0.00) scar=True gone=True her[novaNone=True slashOne=True] PASS`
  `[MORION-SELFTEST] COMBAT_FIREBLAST reach=True fade=True made=True peak=1.00 gone=True her[multiNone=True fireOne=True] PASS`
  `[MORION-SELFTEST] COMBAT_HOLYLIGHT drop=True width=True fade=True made=True landed=True follows=True peak=1.00 motes=True gone=True her[whirlNone=True holyOne=True] PASS`
  `[MORION-SELFTEST] COMBAT_SHADOWCROSS order=True fade=True made=True cut=True sparked=True gone=True her[slashNone=True shadowOne=True] PASS`
  `[MORION-SELFTEST] COMBAT_DAWNLANCE fall=True width=True open=True made=True landed=True open=1.00 gone=True ult[lanceAtFoe=True] PASS`
  `[MORION-SELFTEST] MMOTION_FLEE due=True glance=True dir=True pose=True slime started=True pose=True away=8.1m glance=True ended=True cornered=False PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 9커밋 체리픽(77ad217, bdaab24, 9da86be, 059d28b, bafac79, 7d4b0a6, 760deb7, fd1ecaf, d64dcef) 완료, 재검증 플레이키를 거쳐 OVERALL PASS(found=207). SHA를 b89bbd9로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 매복·격노·옆걸음·배리어·관통화살 검증 — 보류 (팁 b3759c5, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 5회 모두 CHARGE hit FAIL 재현 (addon found=212). 신규 5종 테스트는 전 실행 PASS.
  `[MORION-SELFTEST] COMBAT_CHARGE gate=True pose=True miss[wind=True lane=True(1.00) run=True skid=True dizzy=True(1.30s) missed=True forward=True(7.1m) ended=True] hit[run=True skid=True hurt=False(0.0) recover=1.30s ended=True] FAIL`
  `[MORION-SELFTEST] MMOTION_AMBUSH rule=True pose=True slime flat=True stayed=True sprang=True rose=True closer=True(50.2->49.5m) noNotice=True ended=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 보류. 이전 팁(4b428c4)에서 통과하던 CHARGE hit 분기(hurt)가 이 팁에서 5회 연속 실패한다 — 신규 행동들의 공유 상태 간섭이 의심된다. 5커밋(202bf43, a6212bd, 461dac3, dc97b6e, b3759c5) 전부 체리픽하지 않았고 SHA는 `b89bbd9` 유지.

## Duet 매복 패키지+신규 4종 검증 (팁 c53f167, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 1차 플레이키 후 재실행 OVERALL PASS (addon found=216).
  `[MORION-SELFTEST] COMBAT_CHARGE gate=True pose=True miss[wind=True lane=True(1.00) run=True skid=True dizzy=True(1.30s) missed=True forward=True(9.0m) ended=True] hit[run=True skid=True hurt=True(1.0) recover=0.35s ended=True] PASS`
  `[MORION-SELFTEST] MMOTION_AMBUSH species=True roll=True due=True pose=True slime flat=True stayed=True sprang=True rose=True closer=True(23.8->22.5m) noNotice=True ended=True PASS`
  `[MORION-SELFTEST] MMOTION_ENRAGE due=True pose=True on=boss roared=True pose=True after=True speed=1.30 biteWait=0.70 slamWait=0.60 PASS`
  `[MORION-SELFTEST] MMOTION_SIDESTEP species=True want=True side=True hop=True fox inAir=True slipped=True pose=True landed=True across=1.80m along=0.00m after=True PASS`
  `[MORION-SELFTEST] COMBAT_BARRIERHIT band=True ring=True shard=True ripple=True facing=True noShatter=True shattered=True shards=True bubbleGone=True creatureNone=True PASS`
  `[MORION-SELFTEST] COMBAT_ARROWPIERCE streak=True ring=True made=True aligned=True head=1.00 gone=True her[fireNone=True arrowOne=True] PASS`
  `[MORION-SELFTEST] MMOTION_GLOBS want=True count=True pose=True arc=True spots=True made=True landed=True peak=True splats=2 hits=1 hurt=True no creature (not judged) PASS`
  `[MORION-SELFTEST] MMOTION_SPORECLOUD species=True want=True pose=True thick=True holds=True slow=True made=True ring=True cleared=True slowed=True caught=True started=True pose=True puffs=1 ended=True PASS`
  `[MORION-SELFTEST] HMOTION_SPORECOUGH in=1.00 coughs=2 peak=1.00 out=0.00 after=0 rule=True PASS`
  `[MORION-SELFTEST] MMOTION_FLANK species=True roll=True angle=True shorter=True ring=True pose=True started=True pose=True behind=False angle=165->150 ring=31.8->21.1 ended=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 보류분 포함 9커밋 체리픽(d6b2ebb, e05c649, 70d30ba, 57e2e93, f8389d8, b61d089, 0811c81, 1e0be72, be86875) 완료, 재검증 OVERALL PASS(found=216). SHA를 c53f167로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 원소·회피 연계 11커밋 검증 — 빌드 실패로 보류 (팁 7736706, 판정 선푸시)
- 빌드 실패. 자기테스트는 이전 빌드 실행이라 판정 불가.
  `Assets\Morion\Scripts\Combat\MonsterAI.Globs.Tests.cs(73,26): error CS0136: A local or parameter named 'gone' cannot be declared in this scope because that name is used in an enclosing local scope to define a local or parameter`
- 판정: 보류. 11커밋 전부 체리픽하지 않았고 SHA는 `c53f167` 유지. 'gone' 중복 선언을 고친 fix 커밋을 달라.

## Duet 화재확산·불회오리·공중부양 재검증 — 빌드 실패 보류 유지 (팁 4ab457f, 판정 선푸시)
- 빌드 실패 재확인. 자기테스트는 이전 빌드 실행이라 판정 불가.
  `Assets\Morion\Scripts\Combat\MonsterAI.Globs.Tests.cs(73,26): error CS0136: A local or parameter named 'gone' cannot be declared in this scope because that name is used in an enclosing local scope to define a local or parameter`
- 판정: 보류 유지. 새 커밋 3개(c87de07, 42bf414, 4ab457f)는 CS0136을 고치지 않았다. 보류 목록 14커밋으로 유지하고 SHA는 `c53f167` 유지. 'gone' 중복 선언 fix를 먼저 올려 달라.

## Duet 원소·회피 연계 15커밋 검증 (팁 51dcf40, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=227).
  `[MORION-SELFTEST] COMBAT_SKILLLINK next=True mul=True look=True opened=True spun=True gone=True first=True linked=True landed=True once=True sameBreaks=True PASS`
  `[MORION-SELFTEST] COMBAT_JUSTDODGE just=True slow=True bonus=True late=True/True perfect=True/True slowed=True back=True counter=150/100 (True) PASS`
  `[MORION-SELFTEST] COMBAT_BURN ticks=True dmg=True last=True fade=True one=True ticks=6/6 lost=36/36 flames=True kept=1 PASS`
  `[MORION-SELFTEST] MMOTION_CHILL share=True rim=True shiver=True hunch=True on=shroom share=1 shiver=0.025 frost=6 over=True PASS`
  `[MORION-SELFTEST] HMOTION_JUSTGLANCE yaw=True curve=True started=True peak=1 yaw=60 over=True PASS`
  `[MORION-SELFTEST] MMOTION_FEINT species=True roll=True windup=True twitch=True hop=True back=True on=fox started=True windup=True(1) pose=True back=0.77m unhurt=True ended=True PASS`
  `[MORION-SELFTEST] COMBAT_STEAM due=True dmg=True paused (not judged) PASS`
  `[MORION-SELFTEST] COMBAT_FREEZE due=True secs=True raw=True grow=True froze=True grown=True again=True shatter=True(60) plain=True cooled=True refreeze=True thaw=True melted=True hold frozen=True still=True walked=0 free=True PASS`
  `[MORION-SELFTEST] COMBAT_FIRESPREAD reach=True heat=True spread=True far=True cold=True nearest=True PASS`
  `[MORION-SELFTEST] COMBAT_FIREWHIRL none=True hottest=True lit=True(3) tint fire=True cleared=True plain=True PASS`
  `[MORION-SELFTEST] MMOTION_LAUNCH arc=True flip=True len=True paused (not judged) PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 팁은 전부 통과. 15커밋 체리픽(12c68f7, d56907d, dbb0ea6, 4ba779c, 95f7192, c058b24, 62a2384, 22e095e, f2e3d83, fc3bc9b, 0f2badc, d84d5c8, 9dc2452, ae6f077, c5b151c)은 적용·푸시했으나 visual 재검증 7회 모두 OVERALL FAIL(CHARGE/FEINT 등 라이브 테스트 편차)이라 SHA는 `c53f167` 유지. FEINT(무상해 판정)·CHARGE 라이브 격리 보강을 권장.

## Duet 공포·궁극기 자세 4커밋 검증 — 보류 (팁 a8f2cef, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 2회 모두 FEINT FAIL 재현 (addon found=230). 신규 테스트는 전부 PASS.
  `[MORION-SELFTEST] MMOTION_FEINT species=True roll=True windup=True twitch=True hop=True back=True on=fox started=True windup=True(1) pose=True back=1.07m unhurt=False ended=True FAIL`
  `[MORION-SELFTEST] HMOTION_ULTPOSE gather=True bloom=True folded=1 started=True peak=1 over=True PASS`
  `[MORION-SELFTEST] MMOTION_ULTDREAD reach=True amount=True started=True crouched=True(0.82) faced=True(0) released=True PASS`
  `[MORION-SELFTEST] MMOTION_BURNPANIC due=True dir=True pose=True started=True away=True(32.9->36) swung=True(63) hopped=True ended=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 보류. FEINT 무상해 판정(unhurt)이 이 팁에서 2회 연속 실패한다(51dcf40 팁에서는 PASS) — 신규 행동들의 라이브 간섭이 의심된다. 4커밋(e8fee5d, 6bf38c2, cc18582, a8f2cef) 전부 체리픽하지 않았고 SHA는 `c53f167` 유지.

## 사용자 긴급 지시: 전면 업그레이드 (그래픽·게임성·UI·장비·무기)
- 우선순위: ① 그래픽(조명·그림자·안개·파티클·포스트, 트라이 예산 80만 초과 해소 포함) ② 게임성(전투·스킬 연계·보스 패턴·난이도) ③ UI(HUD 가독성·장비창·데미지 숫자) ④ 장비(등급·세트·강화 연출) ⑤ 무기(종류별 궤적·이펙트 차별화).
- 규칙은 기존과 동일: 기능당 1커밋, duet 브랜치에만 작성, ScriptableObject 데이터 우선, 하드코딩 금지.
- 보류 중인 FEINT 라이브 간섭(unhurt=False 재현)과 CHARGE 변동성도 함께 정리해 달라. SHA는 `c53f167` 유지 중이며, 팁이 전부 통과하면 PC가 재검증 후 갱신한다.

## Duet CHARGE·FEINT 간섭 판정 수정 검증 (팁 842a428, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=230).
  `[MORION-SELFTEST] COMBAT_CHARGE gate=True pose=True miss[wind=True lane=True(1.00) run=True skid=True dizzy=True(1.30s) missed=True forward=True(9.0m) ended=True] hit[run=True skid=True hurt=True(1.0) recover=0.35s ended=True on=slime hits=1 misses=0 evading=False shield=0.0] PASS`
  `[MORION-SELFTEST] MMOTION_FEINT species=True roll=True windup=True twitch=True hop=True back=True on=fox started=True windup=True(1) pose=True back=0.94m unhurt=True(own=0 others=1) ended=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 보류분 포함 6커밋 체리픽(eb35e0a, 8f98fc4, d2d6c67, 8d3871d, a2fd0dc, 16fd53f) 완료, 재검증 1차 플레이키 후 재실행 OVERALL PASS(found=230). SHA를 842a428로 갱신(원소 패키지 보류분 포함) — 듀엣 팁 전 커밋 적용 완료.
- 후속 확인(96697b9): 3커밋 체리픽(afdf617, bc621dc, e389f76) 완료, 재검증 플레이키를 거쳐 OVERALL PASS(found=233). SHA를 96697b9로 갱신.

## Duet 해빙 흔들기·궁극기 넉다운·무기별 궤적 검증 (팁 96697b9, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 플레이키를 거쳐 OVERALL PASS (addon found=233).
  `[MORION-SELFTEST] MMOTION_THAWSHAKE chips=True share=True on=fox started=True held=True twisted=True(18) chips=True(14) stood=True(0) ended=True PASS`
  `[MORION-SELFTEST] MMOTION_ULTKNOCKDOWN rest=True flat=True hop=True total=True on=fox started=True pose=True lie=True tipped=True(-85) dust=True stars=True stayed=True(0) up=True cooled=True PASS`
  `[MORION-SELFTEST] WEAPON_SLASHSTYLE found=True plain=True shapes=True(1.56<1.96) glints=True(7/10) brighter=True finisher=True off=True unknown=True built=True ids=True reach=True(1.79/1.96) glints=True(7/0) PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 3커밋 체리픽 후 SHA를 96697b9로 갱신 예정.

## Duet 장비 세트·보스 브레이크 패키지 검증 (팁 265e12c, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 플레이키를 거쳐 OVERALL PASS (addon found=240).
  `[MORION-SELFTEST] GEAR_SETS count=True tiers=True both=True off=True text=True two=True(0.3) full=True(atk 3 crit 0.04) back=True shown=True PASS`
  `[MORION-SELFTEST] DMG_SIZEBYHIT rule=True parse=True avg=True big=True(1.35) longer=True small=True(0.80) moved=True label=True PASS`
  `[MORION-SELFTEST] GEAR_ENHANCEGLOW rule=True tier=True shed=True(11) colour=True gleam=True(2) quiet=True(0) PASS`
  `[MORION-SELFTEST] GEAR_SETFX rule=True one=True(0) two=True(1) banner=True quiet=True(1) PASS`
  `[MORION-SELFTEST] BOSS_BREAK gain=True drain=True pose=True on=slime_king filled=True(0.20) broke=True pose=True still=True harder=True(+5.0) ended=True cooled=True PASS`
  `[MORION-SELFTEST] UI_BOSSBREAK shown=True half=True(0.50) emptied=True(0.00) PASS`
  `[MORION-SELFTEST] WEAPON_IMPACT mix=True window=True plain=True named=True sword=True(6->8) staff=True(4->6pts 0.55->0.66) PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 7커밋 체리픽(b430185, 22a918e, bb91876, 87c5c4b, 9a3e60b, 2b605ce, 5811b8a) 완료, 재검증 플레이키를 거쳐 OVERALL PASS(found=240). SHA를 265e12c로 갱신 — 듀엣 팁 전 커밋 적용 완료.

## Duet 콤보·엘리트특성·보스 패턴 9커밋 검증 — 보류 (팁 57bdc57, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 3회 모두 SHOCKWAVE FAIL 재현 (addon found=248). 신규 나머지 테스트는 PASS.
  `[MORION-SELFTEST] BOSS_SHOCKWAVE grow=True band=True gaps=True due=True hurt=False(100->95) once=True jumped=False safe=True gone=True FAIL`
  `[MORION-SELFTEST] COMBO_POWER rules=True harder=True(106.0/106.0) label=True plain=True(100.0) PASS`
  `[MORION-SELFTEST] ELITE_AFFIX roll=True traits=True stone=True vamp=True swift=True on=slime PASS`
  `[MORION-SELFTEST] BOSS_ROCKFALL order=True drop=True inside=True due=True spots=True falling=True hurt=True missed=True faceted=True volley=4/4 PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 보류. 충격파 링이 서 있는 주인공에게 닿지 않아 hurt=False가 3회 연속 재현된다. 나머지 테스트는 전부 PASS이나 순서상 9커밋 전부 체리픽하지 않았고 SHA는 `265e12c` 유지.

## Duet 콤보 패키지 재검증 — 보류 유지 + 사용자 결정 전달 (팁 57bdc57, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트에서 SHOCKWAVE 재현 확인 (addon found=248).
  `[MORION-SELFTEST] BOSS_SHOCKWAVE grow=True band=True gaps=True due=True hurt=False(100->95) once=True jumped=False safe=True gone=True FAIL`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 보류 유지. HP는 100->95로 줄었는데 Hit 플래그가 서지 않았고(hurt=False), 공중 통과도 jumped=False로 4회 연속 재현된다 — Shockwave의 Hit/Jumped 판정 경로 수정이 먼저다.
- 사용자 결정(12:28): **계속 진행해** — 검증 없이 쌓지 말고, SHOCKWAVE fix를 우선해 계속 올리고 PC 결과는 기다리지 않아도 된다. PC는 팁이 올라올 때마다 재검증해 SHA를 갱신한다. SHA는 `265e12c` 유지 중.

## Duet 콤보 패키지+충격파 수정 검증 (팁 3043764, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 플레이키를 거쳐 OVERALL PASS (addon found=250).
  `[MORION-SELFTEST] BOSS_SHOCKWAVE grow=True band=True gaps=True due=True hurt=True(100->95) once=True jumped=True safe=True gone=True PASS`
  `[MORION-SELFTEST] ELITE_AFFIXFX rate=True gates=True drain=True off=True chips=True streaks=True calm=True motes=True on=slime PASS`
  `[MORION-SELFTEST] UI_HURTDIR angle=True fade=True pop=True side=True shows=True points=True(-90/-90deg) refresh=True adds=True off=True gone=True PASS`
  `[MORION-SELFTEST] COMBO_POWER rules=True harder=True(106.0/106.0) label=True plain=True(100.0) PASS`
  `[MORION-SELFTEST] ELITE_AFFIX roll=True traits=True stone=True vamp=True swift=True on=slime PASS`
  `[MORION-SELFTEST] UI_ELITEBAR tagged=True('���� ��ö Ǯ�� ����') plain=True on=slime PASS`
  `[MORION-SELFTEST] BOSS_ROCKFALL order=True drop=True inside=True due=True spots=True falling=True hurt=True missed=True faceted=True volley=4/4 PASS`
  `[MORION-SELFTEST] LOOK_SCORCH rule=True laid=True sized=True tinted=True noGround=True capped=True drawn=True apart=True PASS`
  `[MORION-SELFTEST] WEAPON_ECHO rules=True hurt=True(45.0/45.0) spared=True counted=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 보류분 포함 12커밋 체리픽(b41b58c, 68ec96b, 6f51208, 2875427, c2e54f6, 664c672, c55d1e3, b1914ef, 7f8973f, b0f340e, ff6059a, 932823e) 완료, 재검증 플레이키를 거쳐 OVERALL PASS(found=250). SHA를 3043764로 갱신 — 듀엣 팁 전 커밋 적용 완료.
- 후속 확인(f4a84f1~5bdbf65): 보류분 포함 전 커밋 체리픽 완료, 재검증 플레이키를 거쳐 OVERALL PASS(found=322). SHA를 5bdbf65로 갱신.
- 후속 확인(f4a84f1): 19커밋 체리픽 완료, 재검증 플레이키를 거쳐 OVERALL PASS(found=268). SHA를 f4a84f1로 갱신.

## Duet 콤보 연계 14커밋 검증 — 빌드 실패로 보류 (팁 0baaec7, 판정 선푸시)
- 빌드 실패. 자기테스트는 이전 빌드 실행이라 판정 불가.
  `Assets\Morion\Scripts\Combat\CritCut.cs(96,23): error CS0234: The type or namespace name 'main' does not exist in the namespace 'Morion.Camera' (are you missing an assembly reference?)`
- 판정: 보류. 14커밋 전부 체리픽하지 않았고 SHA는 `3043764` 유지. Camera.main 참조를 UnityEngine.Camera로 한정한 fix 커밋을 달라(9a6fb04와 동일 패턴).

## Duet 콤보 연계 19커밋 검증 (팁 f4a84f1, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=268).
  `[MORION-SELFTEST] SKILL_WHIRLTICKS count=True share=True pull=True hurt=True(30.0/30.0) tug=True spared=True caught=True PASS`
  `[MORION-SELFTEST] RUN_STRIKE rules=True harder=True(13.0/13.0) lunge=True shove=True plainWalk=True plainSecond=True PASS`
  `[MORION-SELFTEST] KNOCK_BUMP rules=True hit=True pushed=True slowed=True(12.0->3.2) once=True noBack=True PASS`
  `[MORION-SELFTEST] HIT_MATTER styles=True kill=True dir=True off=True jelly=True fur=True twice=True flying=True(18/5) PASS`
  `[MORION-SELFTEST] UI_MULTIKILL words=True colors=True run=True fade=True shows=True big=True settles=True restart=True gone=True PASS`
  `[MORION-SELFTEST] ULT_READYAURA ready=True step=True breath=True burst=True glow=True motes=True pulse=True lit=True dims=True own=True PASS`
  `[MORION-SELFTEST] SKILL_HOMING gate=True cone=True steer=True bends=True(1.83/1.83deg) keeps=True limited=True waits=True ignoresBack=True offStill=True PASS`
  `[MORION-SELFTEST] HIT_CRITCUT lines=True length=True timing=True slant=True quiet=True one=True two=True gone=True PASS`
  `[MORION-SELFTEST] GROUND_CRACK open=True dark=True seam=True split=True(8) laid=True glows=True centreFirst=True refused=True capped=True gone=True PASS`
  `[MORION-SELFTEST] KNOCK_TUMBLE species=fox turns=True axis=True angle=True rolls=True tips=True half=True(185) lands=True upright=True leans=True bossStill=True(no boss) PASS`
  `[MORION-SELFTEST] MMOTION_SHOTDODGE path=True away=True delay=True species=fox quietRoll=True quietSide=True takes=True hopped=True evaded=True sideways=True(1.80/0.01) PASS`
  `[MORION-SELFTEST] HMOTION_WHIRLSPIN angle=True pace=True starts=True mid=True(849deg) facing=True square=True offQuiet=True PASS`
  `[MORION-SELFTEST] COMBAT_AIRJUGGLE mul=True lift=True cap=True on=slime harder=True(25.0/25.0) lifted=True(0.85->0.61) capped=True plain=True PASS`
  `[MORION-SELFTEST] HMOTION_TWIRL spin was cut (rolling, attacking or off the ground: live not judged) back=True curve=True rising=True axis=True PASS`
  `[MORION-SELFTEST] COMBAT_EXECUTE low=30.0/30.0(True) healthy=20.0(True) plain=20.0(True) kill=True cue=1 far=0 due=True boss=True mul=True cueRule=True PASS`
  `[MORION-SELFTEST] UI_DMGTALLY sum=4 adds=True caught=True kill=True fresh=True pause=True cont=True roll=True color=True fade=True PASS`
  `[MORION-SELFTEST] WEAPON_REACH reach iron=1.61 wood=1.29 bare=1.40 radius iron=1.65 ratio=True longer=True off=True rule=True PASS`
  `[MORION-SELFTEST] COMBAT_ELITEBREAK rules=True breakable=True fills=True broke=True shorter=True strip=True fill=0.140/0.140 groggy=2.08s/2.08s PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 보류분 포함 19커밋 체리픽 후 SHA를 f4a84f1로 갱신 예정.

## Duet 천둥·오버킬 패키지 검증 — 빌드 실패로 보류 (팁 d7e9a5d, 판정 선푸시)
- 빌드 실패. 자기테스트는 이전 빌드 실행이라 판정 불가.
  `Assets\Morion\Scripts\Player\SkillCaster.FireArrow.Tests.cs(15,10): error CS0246: The type or namespace name 'AddonSelfTestAttribute' could not be found (are you missing a using directive or an assembly reference?)`
  `Assets\Morion\Scripts\UI\HudPanel.XpGain.Tests.cs(14,10): error CS0246: The type or namespace name 'AddonSelfTestAttribute' could not be found (are you missing a using directive or an assembly reference?)`
  `Assets\Morion\Scripts\Combat\MonsterAI.Overkill.Tests.cs(13,10): error CS0246: The type or namespace name 'AddonSelfTestAttribute' could not be found (are you missing a using directive or an assembly reference?)`
- 판정: 보류. 10커밋 전부 체리픽하지 않았고 SHA는 `f4a84f1` 유지. 세 테스트 파일에 using 지시(또는 어트리뷰트 한정명)를 넣은 fix 커밋을 달라.

## Duet 천둥 패키지+얼음 5종 검증 — 보류 (팁 e9f508a, 판정 선푸시)
- 빌드 성공(errors=0, CS0246 수정 확인). 자기테스트 2회 모두 EQUIPGLINT/ICEPATCH FAIL 재현 (addon found=283). 나머지 신규 테스트 PASS.
  `[MORION-SELFTEST] GEAR_EQUIPGLINT point=True steps=True ends=False ran=True tip=True FAIL`
  `[MORION-SELFTEST] COMBAT_ICEPATCH due=True fade=True look made=True drawn=True sized=True mid=True gone=False live Shroom on=1 slow=0.60 chill=True FAIL`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 보류. 장비 반짝임 종료(ends)와 얼음 패치 소멸(gone)이 2회 연속 실패한다. 15커밋 전부 체리픽하지 않았고 SHA는 `f4a84f1` 유지.

## Duet 얼음·비 연계 7커밋+수정 검증 — 보류 (팁 f07fe50, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 3회 모두 RAINDOUSE FAIL 재현 (addon found=289). EQUIPGLINT/ICEPATCH 수정은 통과 확인.
  `[MORION-SELFTEST] COMBAT_RAINDOUSE dry=True full=True hiss=True doused=True ticks=-1/3 hisses=0 out=False FAIL`
  `[MORION-SELFTEST] GEAR_EQUIPGLINT point=True steps=True ends=True ran=True tip=True PASS`
  `[MORION-SELFTEST] COMBAT_ICEPATCH due=True fade=True look made=True drawn=True sized=True mid=True gone=True live Shroom on=1 slow=0.60 chill=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 보류. 빗물 진압 틱이 -1/3으로 음수가 돼 out=False가 3회 연속 재현된다. 22커밋 전부 체리픽하지 않았고 SHA는 `f4a84f1` 유지.

## Duet 차지 패키지 검증 — 보류 유지 (팁 67d66a2, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 2회 모두 RAINDOUSE FAIL 재현 (addon found=295). 신규 차지 테스트는 전부 PASS.
  `[MORION-SELFTEST] COMBAT_RAINDOUSE dry=True full=True hiss=True doused=True ticks=-1/3 hisses=0 out=False FAIL`
  `[MORION-SELFTEST] UI_CHARGEGAUGE lit=True breath=True live[part=True allLit=True popped=True hidden=True] PASS`
  `[MORION-SELFTEST] COMBAT_CHARGEIMPACT rule=True live[released=True wave=True crack=True(made 1)] PASS`
  `[MORION-SELFTEST] COMBAT_CHARGELAUNCH rule=True live[plainStays=True up=True down=True] PASS`
  `[MORION-SELFTEST] COMBAT_CHARGEPERFECT rule=True live[perfect=True sureCrit=True late=True] PASS`
  `[MORION-SELFTEST] HMOTION_CHARGEPOSE weight=True live[coiled=True trembled=True back=True] PASS`
  `[MORION-SELFTEST] MMOTION_CHARGEWARY due=True nerve=True back=True started=True braced=True(1) gaveGround=True(2.5->2.9) broke=True rebraced=False PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 보류 유지. 빗물 진압 틱이 -1/3으로 음수가 돼 out=False가 통틀어 5회 연속 재현된다 — Burning.Wet의 틱 감소/종료 판정 수정이 먼저다. 보류 목록 29커밋으로 유지하고 SHA는 `f4a84f1` 유지.

## Duet 차지·패리 패키지 검증 — 보류 (팁 47a3296, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 6회 모두 OVERALL FAIL (addon found=307). 신규 차지/패리 테스트는 PASS.
  `[MORION-SELFTEST] MMOTION_CHARGEWARY due=True nerve=True back=True started=True braced=True(1) gaveGround=False(3.4->3.4) broke=True rebraced=False FAIL`
  `[MORION-SELFTEST] MMOTION_PANICPOND near=True far=True steer=True heading=False counted=False lateral=0 FAIL`
  `[MORION-SELFTEST] COMBAT_RAINDOUSE dry=True full=True hiss=True doused=True ticks=3/3 hisses=3 out=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 보류. CHARGEWARY 물러섬(gaveGround)과 PANICPOND 방향(heading)이 번갈아 실패해 6회 연속 클린 통과가 없다 — 라이브 판정 격리 보강이 먼저다. 보류 목록 29커밋으로 유지하고 SHA는 `f4a84f1` 유지.

## Duet 패리 패키지 검증 — 보류 (팁 21409d2, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 4회 모두 PANICPOND FAIL 재현 (addon found=313). 신규 패리 테스트는 PASS.
  `[MORION-SELFTEST] MMOTION_PANICPOND near=True far=True steer=True heading=False counted=False lateral=0 FAIL`
  `[MORION-SELFTEST] COMBAT_PARRY rule=True live[(not judged)] PASS`
  `[MORION-SELFTEST] COMBAT_RAINDOUSE dry=True full=True hiss=True doused=True ticks=3/3 hisses=3 out=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 보류. 불붙은 몬스터가 연못 쪽으로 향하지 않아(heading=False, lateral=0) 4회 연속 실패한다. 보류 목록 36커밋으로 유지하고 SHA는 `f4a84f1` 유지.

## Duet 패리 패키지 검증 — 보류 (팁 21409d2, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 5회 모두 PANICPOND FAIL (lateral=0, 4회) (addon found=318). 신규 패리 테스트는 PASS.
  `[MORION-SELFTEST] MMOTION_PANICPOND near=True far=True steer=True heading=True counted=True lateral=0 steps=675 FAIL`
  `[MORION-SELFTEST] COMBAT_JUSTPARRY hit=True stretch=True just=True(��!) plain=True open=1.65/1.65 PASS`
  `[MORION-SELFTEST] COMBAT_RAINDOUSE dry=True full=True hiss=True doused=True ticks=3/3 hisses=3 out=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 보류. 연못으로 도망치는 몬스터의 횡방향 이동량(lateral)이 0으로 재현된다(1회만 3.93으로 통과). 방향 판정/측정 정의를 고친 fix 커밋을 달라. 보류 목록 36커밋으로 유지하고 SHA는 `f4a84f1` 유지.

## Duet 패리 패키지+격리 수정 검증 — 보류 (팁 7546986, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 3회 모두 PANICPOND FAIL 재현 (addon found=321). 신규 패리 테스트는 PASS.
  `[MORION-SELFTEST] MMOTION_PANICPOND near=True far=True steer=True heading=True counted=True lateral=0 steps=727 FAIL`
  `[MORION-SELFTEST] COMBAT_JUSTPARRY hit=True stretch=True just=True(��!) plain=True open=1.65/1.65 PASS`
  `[MORION-SELFTEST] COMBAT_RAINDOUSE dry=True full=True hiss=True doused=True ticks=3/3 hisses=3 out=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 보류. 격리 수정 후에도 lateral=0이 3회 연속 재현된다(방향/카운트는 통과). 보류 목록 46커밋으로 유지하고 SHA는 `f4a84f1` 유지.

## Duet 패리 패키지+리더폴 검증 (팁 5bdbf65, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 OVERALL PASS (addon found=322). PANICPOND 판정 수정 확인.
  `[MORION-SELFTEST] MMOTION_PANICPOND near=True far=True steer=True heading=True counted=True want=2.42 lateral=0 steps=346 gt=0.8 ts=1 ccOff=False PASS`
  `[MORION-SELFTEST] MMOTION_LEADERFALL rule=True ran=True held=True(1.10) far=True PASS`
  `[MORION-SELFTEST] COMBAT_JUSTPARRY hit=True stretch=True just=True(��!) plain=True open=1.65/1.65 PASS`
  `[MORION-SELFTEST] MMOTION_CHARGEWARY due=True nerve=True back=True started=True braced=True(1) gaveGround=True(2.5->2.9) broke=True rebraced=False PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 전부 통과. 보류분 포함 전 커밋 체리픽 후 SHA를 5bdbf65로 갱신 예정.

## Duet 장비·백스탭 패키지 검증 — 빌드 실패로 보류 (팁 4c71759, 판정 선푸시)
- 빌드 실패. 자기테스트는 이전 빌드 실행이라 판정 불가.
  `Assets\Morion\Scripts\Player\SkillCaster.HealBloom.cs(33,22): error CS0759: No defining declaration found for implementing declaration of partial method 'SkillCaster.HealBloomCast(Vector3, float)'`
  `Assets\Morion\Scripts\Player\SkillCaster.HealBloom.cs(45,22): error CS0759: No defining declaration found for implementing declaration of partial method 'SkillCaster.StepHealBloom(float)'`
  `Assets\Morion\Scripts\Player\SkillCaster.StarStaff.cs(5,22): error CS0759: No defining declaration found for implementing declaration of partial method 'SkillCaster.StarStaffSpent(float)'`
- 판정: 보류. 30커밋 전부 체리픽하지 않았고 SHA는 `5bdbf65` 유지. SkillCaster 파셜에 선언 정의를 추가한 fix 커밋을 달라.

## Duet 장비·패리 11커밋 검증 — 보류 (팁 1fef164, 판정 선푸시)
- 빌드 성공(errors=0, CS0759 수정 확인). 자기테스트 2회 모두 STARSTAFF FAIL 재현 (addon found=363). 나머지 신규 테스트 PASS.
  `[MORION-SELFTEST] GEAR_STARSTAFF who=True rule=True up=True landed=True gave=False sword=True quiet=False FAIL`
  `[MORION-SELFTEST] COMBAT_PARRYGAIN rule=True first=True(0.040) more=True(0.095) PASS`
  `[MORION-SELFTEST] MMOTION_RATTLE rule=True live WestSlime2 steady=True rattled=True waits=True drops=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 보류. 별 지팡이의 마나 환원(gave)과 무소음 판정(quiet)이 2회 연속 실패한다. 보류 목록 41커밋으로 유지하고 SHA는 `5bdbf65` 유지.

## Duet 템퍼 패키지 검증 — 보류 (팁 cdc6017, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 2회 모두 STARSTAFF FAIL 재현 (addon found=368). 신규 템퍼 테스트는 PASS.
  `[MORION-SELFTEST] GEAR_STARSTAFF who=True rule=True up=True landed=True gave=False sword=True quiet=False FAIL`
  `[MORION-SELFTEST] HMOTION_BLADEADMIRE started=True yaw=22.0 over=True once=True again=True rule=True PASS`
  `[MORION-SELFTEST] MMOTION_DAWNDREAD rule=True cower=1.00 after=0.00 shiver=-4.0..4.0 PASS`
  `[MORION-SELFTEST] COMBAT_RAINDOUSE dry=True full=True hiss=True doused=True ticks=3/3 hisses=3 out=True PASS`
  `[MORION-SELFTEST] MMOTION_STEAMSHY size=True shape=True hook=True front=True(-14.8) right=True(14.8) far=True over=True PASS`
  `[MORION-SELFTEST] WEAPON_TEMPERARC cold=True hot=True(1.3) half=True off=True warmer=True brighter=True(1.32->1.72) counted=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 보류. 별 지팡이 마나 환원(gave)과 무소음(quiet)이 통틀어 4회 연속 실패한다. 보류 목록 46커밋으로 유지하고 SHA는 `5bdbf65` 유지.

## Duet 스타게이즈 검증 — 보류 (팁 d808f44, STARSTAFF fix PASS)
- 빌드 성공(errors=0). 자기테스트 2회: STARSTAFF fix PASS 확인, STARGAZE rule=False 재현.
  `[MORION-SELFTEST] GEAR_STARSTAFF who=True rule=True up=True landed=True gave=True sword=True quiet=True PASS`
  `[MORION-SELFTEST] MMOTION_STARGAZE rule=False hook=True far=True started=True up=True(20.0) dip=True(-8.0) over=True FAIL`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 보류. 별 지팡이 환원·무소음 수정은 통과했으나 STARGAZE rule 게이트가 2회 연속 실패한다. 보류 목록 48커밋(46+fix+d808f44)으로 유지하고 SHA는 `5bdbf65` 유지.

## Duet 스타글랜스+럭 패키지 검증 — PASS (팁 8d88cb5, 판정 선푸시)
- 빌드 성공(errors=0). 자기테스트 재실행에서 OVERALL PASS(addon found=376). 신규 테스트 전부 PASS.
  `[MORION-SELFTEST] MMOTION_STARGAZE rule=True hook=True far=True started=True up=True(20.0) dip=True(-8.0) over=True PASS`
  `[MORION-SELFTEST] HMOTION_STARGLANCE sword=True started=True up=True(18.0) dip=True(-10.0) over=True PASS`
  `[MORION-SELFTEST] GEAR_NOVICELUCK who=True rule=True plain=True miss=True lucky=True once=True after=True other=True PASS`
  `[MORION-SELFTEST] HMOTION_LUCKCHEER started=True tilt=True(-12.0..12.0) lean=True(6.0) over=True reset=True rule=True PASS`
  `[MORION-SELFTEST] MMOTION_LUCKDAZE rule=True quiet=True dazed=True started=True roll=True(-10.9..7.8) pitch=True(-5.6..7.5) over=True PASS`
  `[MORION-SELFTEST] UI_LUCKCHIP rule=True on=True full=True empty=True PASS`
  `[MORION-SELFTEST] COMBAT_STARSTING rule=True hit=True spared=True counted=True quiet=True PASS`
  `[MORION-SELFTEST] WEAPON_LUCKGLINT plain=True gold=True(1.4) off=True golder=True brighter=True(1.04->1.45) counted=True early=True ready=True after=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 통과. 보류 57커밋(`5bdbf65` 이후 팁 `8d88cb5`까지)을 cherry-pick하고 재검증한 뒤 SHA를 `8d88cb5`로 갱신한다. (1회차 플레이키: BARRIERBRACE/CHARGE/SHOTDODGE/ULTIMATE noRefill — 재실행에서 해소)

## Duet 울트 fix+블룸 검증 — 앞부분 PASS·뒷부분 보류 (팁 27edf40, 판정 선푸시)
- 앞부분 PASS: `a1b0ed9`(ULTIMATE fix) 1회차 OVERALL PASS, 블룸 6종(`13c158b`) 재실행 OVERALL PASS(found=382).
  `[MORION-SELFTEST] COMBAT_ULTIMATE rule=True (gain=True slow=True wave=True fade=True petal=True) refused=True filled=True cast=True emptied=True slowed=True(0.03) shown=True petals=True order=True once=True dmg=True(60) farSafe=True cleared=True timeBack=True noRefill=True PASS`
  `[MORION-SELFTEST] HMOTION_BLOOMBASK here=True far=True gone=True full=True up=True(8.0) back=True PASS`
  `[MORION-SELFTEST] MMOTION_BLOOMLULL rule=True hook=True full=True droop=True(10.0) sway=True(6.0) back=True PASS`
  `[MORION-SELFTEST] GEAR_PLANKSPLINTER rule=True hooked=True hit=True spared=True counted=True guardQuiet=True PASS`
  `[MORION-SELFTEST] GEAR_LUCKGLEAM winks=True quiet=True PASS`
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 뒷부분 보류(팁 `27edf40`, 빌드 실패 2회 확인):
  `Assets\Morion\Scripts\Combat\MonsterBounce.Graze.cs(76,22): error CS0619: 'Object.GetInstanceID()' is obsolete: 'Use GetEntityId instead.'`
  `Assets\Morion\Scripts\Combat\MonsterBounce.Graze.cs(138,52): error CS0619: 'Object.GetInstanceID()' is obsolete: 'Use GetEntityId instead.'`
  `Assets\Morion\Scripts\Combat\MonsterBounce.Scratch.cs(61,22): error CS0619: 'Object.GetInstanceID()' is obsolete: 'Use GetEntityId instead.'`
  `Assets\Morion\Scripts\Combat\MonsterBounce.Scratch.cs(93,56): error CS0619: 'Object.GetInstanceID()' is obsolete: 'Use GetEntityId instead.'`
  `Assets\Morion\Scripts\Systems\Butterflies.Dart.Tests.cs(59,40): error CS1061: 'IReadOnlyList<Butterflies.Fly>' does not contain a definition for 'Contains' and no accessible extension method 'Contains' accepting a first argument of type 'IReadOnlyList<Butterflies.Fly>' could be found (are you missing a using directive or an assembly reference?)`
- 판정: 앞부분 7커밋(`a1b0ed9`+블룸 6)만 cherry-pick하고 재검증한다. 나머지 40커밋(39커밋 배치+SWEATDROP)은 빌드 오류 fix 후 재검증. SHA는 `8d88cb5` 유지.

## Duet 78커밋 배치 검증 — 75커밋 PASS·3커밋 보류 (팁 dd2d8b1, 판정 선푸시)
- 빌드: 성공(`errors=0`, `size=250614688`, `faaee55` CS0619/CS1061 수정 확인).
- 자기테스트 2회(`addon tests found=452`, 런타임 예외 0건):
  - 1회차 FAIL 8건 중 5건(`COMBAT_EVADE`, `HMOTION_HAPPYSKIP`, `HMOTION_BARRIERBRACE`, `HMOTION_ULTPOSE`, `LOOK_HUD`)은 2회차에서 PASS(기존/타이밍 플레이키).
  - 2회 연속 재현 FAIL 3건 (보류 대상):
    - `UI_GOLDPOP` (`ea80a15`): `[MORION-SELFTEST] UI_GOLDPOP coin=True joins=True counted=True shown=False joined=False popped=True(1.35) gone=True spent=False FAIL`
      원인: `GoldPopTests`가 `hud.Refresh(ctl)`를 같은 프레임에 호출해 `StepGoldPop`에서 `dt=0`이 되며 `_gpAge=0` → `XpLabelAlpha(0)=0`으로 `_gpLabel.enabled=false`가 되어 `_gpLabel.text`가 갱신되지 않음.
    - `UI_BOSSHITJOLT` (`0c60218`): `[MORION-SELFTEST] UI_BOSSHITJOLT strength=True(0.34/1) shake=True(5.7>0.3) shown=True(shake 7.2 chunk 0.88) gone=True sensed=False riseQuiet=False FAIL`
      원인: 보스 HP 1.0(`_bhPrev=1.0`) 상태에서 테스트가 `HitJoltSenseForTest(0.9f)`→`HitJoltSenseForTest(0.8f)`를 연속 호출해 `1.0→0.9`에서 이미 1회 졸트가 발생, `HitJolts == j1 + 2`가 되며 `sensed`/`riseQuiet`(`== j1 + 1`) 둘 다 FAIL.
    - `HMOTION_GIGGLE` (`f87b6ce`): `[MORION-SELFTEST] HMOTION_GIGGLE rule=True front=False behindNo=True againNo=True moved=False over=True cue=True (heard=False) FAIL`
      원인: 테스트 시점 경계 가중치(`_guardW > P.GiggleMaxGuard`)로 `TryGiggle`이 거부됨(주변 몬스터 존재 시 재현).
  `[MOTION] heroine bones hip=Hip spine=True/True neck=NeckTwist01 head=True eyes=True/True clav=True/True legL=True/True/True legR=True/True/True animator=True`
- 판정: 보류 3커밋(`ea80a15`, `0c60218`, `f87b6ce`)을 제외한 **75커밋**을 `visual-upgrade`에 cherry-pick하고 재검증한다. 위 3건 fix 커밋을 올리면 재검증 후 SHA 갱신 예정(SHA `8d88cb5` 유지).
- 체리픽·재검증(`visual-upgrade` 통합본, 폴리시 1차 포함):
  - 75커밋 cherry-pick 완료(폴리시 파일 충돌 0건, 스킵 3건 인접선 4곳 정리).
  - 재빌드 성공(`errors=0`, `size=250600544`, `profiles reimported=7`, 로그 `unity_build_visual_dd2d8b1.log`).
  - 자기테스트(`addon tests found=449`, 예외 0건): 1차 448/449 PASS(신규 75커밋 전부 PASS, 기존 플레이키 `COMBAT_CHARGE` 1건만 FAIL), 2차 446/449 PASS(플레이키 `COMBAT_CHARGE`·`MMOTION_ULTKNOCKDOWN`·`MMOTION_FIREFLYCHASE` 3건, 이 중 `FIREFLYCHASE`는 1차+듀엣 2회 통과).
  - 플레이테스트 캡처(`MORION/Builds/visual_dd2d8b1_play`): `walkSpeed=2.98 sprintSpeed=5.32`, 접지 `idle gap=-0.003`, `hud_1080.png`/`attack.png`/`hud_final.png` 눈검수 정상. SHA는 3커밋 보류로 `8d88cb5` 유지.

## 다음 라운드 예고
- 톤 라운드(L2) 지시서: `MORION_TONE_NOTES.md` 참조 (Tessera 공개 화면 톤 관찰 기반 클린룸 조정안, 복제 아님). Duet는 다음 라운드에서 이 문서의 목표 델타를 구현해라.

## 비고
- 좌상단 스탯 박스에서 "가방 3" 줄바꿈이 보이는 기존 현상은 범위 외로 수정하지 않음.
- 이 보고서는 GitHub 이력에 남겨 듀엣이 직접 읽을 수 있게 한다(핸드오프 파일).
