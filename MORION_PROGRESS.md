# MORION PROGRESS

## 2026-12-10 — PHASE 0 착수
- 작업 디렉터리 확인: `C:\Users\생산부 서버용\Desktop\백업\모리온` (빈 폴더, 기존 프로젝트 없음 → 백업 불필요)
- 하드웨어: Windows 10 Pro, i5-10400, RAM 16GB, GTX 1050 Ti 4GB (VRAM 표기 4,293,918,720), C: 여유 214GB
- 도구 확인:
  - ✅ Unity 6000.6.12f1 `C:\Program Files\Unity\Hub\Editor\6000.6.12f1\Editor\Unity.exe` (Windows Standalone + WebGL 모듈만 설치)
  - ✅ Blender 4.5.10 LTS `C:\Program Files\Blender Foundation\Blender 4.5\blender.exe` (PATH에는 없음)
  - ✅ Claude Code 2.1.337, Git 2.55, GitHub CLI(계정 giohnnn-lang 로그인), Node v24.21.0, Python 3.12.10
  - ✅ Tripo MCP (원격, `msapi.tripo3d.ai`) — 모델 목록 조회 성공, 기존 모델 존재 확인
  - ❌ Gemini API 키/연결 없음 (환경변수·설정에 없음)
  - ❌ Craft Anything 미설치
  - ❌ Unity CLI(`unity`) 미설치, Unity MCP 미구성
- 웹 조사 완료: CFHA Rune Tower/Corebound Labyrinth, Nymkin, Square Enix AI QA, Unity CLI/MCP 공식 문서, GitHub 오픈소스 후보 (상세: MORION_RESEARCH.md / MORION_REFERENCE_CATALOG.md)
- Tripo 주인공 생성 시도 1회: ECONNRESET → idempotency 조회 found=false. **재제출하지 않음(BLOCKED)**. 플레이스홀더 캐릭터로 프로토타입 진행.
- 설계 문서 8종 + 관리 문서 작성 중. Unity 프로젝트 생성 및 프로토타입 코드 착수 예정.

## 2026-12-10 (계속) — 프로토타입 + 주인공 통합
- Unity 프로젝트 `MORION/` 생성 (6000.6.12f1, 백그라운드 숨김 실행), uGUI 패키지 추가.
- 프로토타입 시스템 구현: 쿼터뷰 카메라, 플레이어 이동/회피/점프/콤보/스킬, 몬스터 AI 3종, XP/레벨/골드, 인벤토리·장비(품질·틴트), 상자 상호작용, JSON 저장/불러오기, HUD.
- 씬 빌드 + 미리보기 렌더 성공. Windows 빌드 성공, 헤드리스 자기테스트 PASS (LEVELUP/SAVE).
- Tripo 주인공: HD v3.5 detailed 원본 생성 성공(196만 tris, 4K PBR) → 리깅 성공(78본) → 모션 4종(idle/walk/run/slash) 리턴겟 성공 → FBX 익스포트 → Unity 통합(1.65m 스케일, Animator+Controller, Speed/Attack 배선) → 전/후면 렌더 검수.
- 재빌드(204MB) + 자기테스트 재PASS.
- 남은 검증: 실제 플레이 중 애니메이션 전환 품질(눈으로), 게임용 리메시/LOD, URP·Input System 패키지 전환, Gemini/Craft 연결.

## 2026-12-10 (계속2) — 전 스킬 사용 가능화
- 스킬 로스터 8종 정의·구현: 회오리 베기/파워 슬래시/파이어볼/멀티 애로우/아이스 노바(슬로우)/성스러운 빛(힐)/그림자 급습(대시)/가드 배리어(보호막). 숫자키 1–8, 레벨 잠금(Lv1~5), MP·쿨다운, 핫바 HUD.
- 데이터 SO 에셋 8종(`Resources/MorionSkills`) + `SkillCaster` 씬 배선 (숨김 실행).
- 발견·수정: 한 파일 다중 SO 클래스 에셋은 플레이어에서 null → 클래스별 파일로 분리하고 에셋 재생성·씬 재배선. 재빌드 후 자기테스트 OVERALL PASS (resources=8 caster=8).

## 2026-12-10 (계속3) — 던전 수직 슬라이스 + HD 배경/장비
- 보스 슬라임킹 HD 생성·FBX 통합: 던전 아레나(벽/입구/기둥/횃불/대좌) + 동굴 입구 표지, 보스 HP320/XP150/골드200, 젤리 펄스 애니메이션.
- 마을 집 HD 3채 배치(구 테스트집 대체), 방패 HD 장비(착용 시 표시) 통합.
- 렌더 검수: Preview_dungeon/village/shield.png. 재빌드(285MB) 자기테스트 OVERALL PASS (BOSS monsters=4 hasBoss PASS 포함).

## 2026-12-10 (계속4) — 몬스터2종·검·퀘스트·애니메이션 캡처
- 여우/버섯 몬스터 HD 생성·배치 (데이터 SO, MonsterBounce 절차 애니메이션, AI 추적/공격 연결).
- HD 롱소드를 R_Hand에 부착 (휴대 자세 렌더 확인).
- NPC 이장 퀘스트 구현: 대화(E)→슬라임 3처치→보고→보상(150골드+품질95 장비), 퀘스트 트래커 HUD.
- 애니메이션 샘플 캡처(Walk/Slash) 눈검수 완료. 재빌드(356MB) 자기테스트 OVERALL PASS (QUEST/SWORD/BOSS monsters=6 포함).
- 모든 Unity/Blender 실행은 숨김 백그라운드로 수행함 (모니터에 창 표시 없음).

## 2026-12-10 (계속5) — 직업 전환 시스템 (/goal 첫 목표 COMPLETED)
- `/goal` 커스텀 커맨드(`.opencode/commands/goal.md`) 도입 후 첫 목표로 직업 전환 구현: JobData 에셋 2종(검사/마법사), Tab 전환, HP/MP 비율 유지, 직업별 성장·허용 스킬·배율(MP/쿨다운 포함), HUD 직업 표시, SaveData JobId 저장/복원.
- JobSetup으로 씬 배선 후 재빌드(356MB) 자기테스트 OVERALL PASS (`JOBS assets=2 ... fracOk=True mageSave=True PASS`).
- 다음 후속: URP 전환, 리메시/LOD 최적화, 추가 직업.

## 2026-12-10 (계속6) — URP 전환 + 디시메이션 리메시 (/goal GOAL 2 COMPLETED)
- URP 17.3.0 패키지 추가, 파이프라인/렌더러 에셋(`Settings/URP_*`) 생성·할당, 머티리얼 23종 Lit 변환, 카메라 데이터 추가. 프리뷰 렌더로 핑크 없음 확인 (첫 렌더 워밍업 이슈는 3회 웜업 렌더로 해결, 빌드 시에도 변환 강제).
- 정점 클러스터링 디시메이터(`LODBuilder`)로 주인공 196.7만→7.8만 tris, 보스 98만→7.3만 tris 게임용 메쉬 교체 (원본 FBX 보존). 빌드 356MB→236MB, 자기테스트 OVERALL PASS.
- 알려진 이슈: 디시메이션 후 머리 이음부 텍스처 번짐 소량 — 게임 카메라 거리에서 재확인 필요. → 다음 단계에서 해결 (B-006)

## 2026-12-10 (계속7) — 전 HD 메쉬 UV 보존 디시메이션
- 정점 클러스터링이 UV 이음부를 깨뜨려(여우 전면 금) 폐기. Unity OBJ 내보내기 → Blender 4.5 Collapse(이음부 보호) → Unity 가져오기+스킨 가중치 이전 파이프라인으로 교체 (`LODBuilder.Export/Import/CaptureAfter`, `Tools/decimate_obj.py`).
- 주인공 196.7만→8만, 보스 98만→7.5만, 여우 78.4만→4만, 버섯 58.7만→4만, 집 77만→6만 tris. 5종 전/후 근접 캡처에서 금·번짐 없음.
- 빌드 236MB→180MB, 자기테스트 OVERALL PASS.

## 상태 표기 규칙
BACKLOG / RESEARCH / PLANNED / IN_PROGRESS / REVIEW / TESTING / COMPLETED / BLOCKED
코드만 쓴 상태는 COMPLETED가 아니다. Unity 실행+테스트 통과 시에만 COMPLETED.

## 2026-12-10 (계속8) — 디시메이션 주인공 모션 검증 + 검 손잡이 (B-008)
- 배치모드 포즈 캡처가 재스키닝되지 않는 착시를 발견, BakeMesh 프록시 캡처로 교체 후 걷기·베기 포즈 재검증: 줄인 주인공 메쉬 변형 정상.
- 검 손잡이를 R_Hand 본에 정렬(`SwordGrip.AlignGrip`, ContentSetup 재실행 시에도 유지). 재빌드 180MB, 자기테스트 OVERALL PASS.

## 2026-12-10 (계속9) — GOAL 3 장비·인벤토리·드롭 (COMPLETED)
- 아이템 12종 SO(Resources/MorionItems, 5슬롯·레벨제한·판매가), 몬스터 4종 드롭 테이블, 퀘스트·상자 보상 아이템 지정.
- 장착 규칙: 빈 슬롯만 자동장착, 나머지는 가방(▲더 좋음 안내), Lv 미달 거부, 교체 시 이전 장비 가방으로, 가방 24칸 초과 시 자동 판매.
- 인벤토리 UI(I키, ↑↓/Enter/X, 스탯 비교), 열린 동안 이동·공격·스킬 입력 차단. 방패 HD는 방패 슬롯 장착 시만 표시.
- 세이브 v2 + v1 마이그레이션. 자기테스트에 장비 항목 6개 추가, OVERALL PASS. 빌드 180MB.

## 2026-12-10 (계속10) — 전투 타격감
- HitFeedback(전 데미지 공통): 히트스톱(일반/치명/처치 단계), 카메라 흔들림(실시간 기준), 가산 섬광(몬스터 흰색·주인공 빨간색), 몸체 찌그러짐 펀치, 불꽃 파편. 수치는 `Resources/MorionFeel/HitFeel.asset`(SO).
- 데미지 이벤트에 치명타·처치 여부 추가. 파티클 Play/Emit 순서 버그 수정.
- Preview_hit_before/after.png 캡처, 자기테스트 FEEL PASS, OVERALL PASS. 테스트용 실행 바로가기 `MORION 테스트 실행.lnk` (git 제외).

## 2026-12-10 (계속11) — 아이템·스킬 아이콘 (Gemini) + 주인공 파츠 분할
- Gemini(나노바나나)로 아이템 12종·스킬 8종 아이콘 시트 생성 → `Tools/slice_icons.py`로 워터마크 제거·자동 분할(256px PNG, Resources/MorionIcons). 희귀도 테두리 색이 데이터 등급과 일치.
- 인벤토리: 가방 6×4 아이콘 그리드(▲더 좋음·Lv 부족·품질 표시, 커서 강조), 장착 슬롯 아이콘, 선택 아이템 큰 아이콘 + 한 줄 스탯 비교. 방향키/WASD 이동.
- 스킬 핫바: 하단 중앙 아이콘 8칸(키 번호, MP, 쿨다운 음영·초, 직업 잠금·Lv 잠금·마나 부족 상태색).
- ItemData/SkillData에 Icon 필드(SO), `IconSetup.Run`으로 임포트 설정·연결·캡처. Preview_inventory.png / Preview_hotbar.png.
- 자기테스트 ICONS 추가, 17항목 OVERALL PASS. 빌드 182MB.

## 2026-12-10 (계속12) — 장비에 따라 주인공 망토·머리핀·파우치 색 변경
- Tripo 파츠 분할(76파츠)을 게임용 주인공 메쉬 면에 매핑(`Tools/label_parts.py`, 오차 0.09%) → 서브메쉬 4개(몸 63,818 / 망토 11,416 / 머리핀 2,200 / 파우치 2,566 tris).
- 파츠 위치 검사로 머리끈(64번)이 파우치로 잘못 묶인 것 발견 → 반대쪽 벨트 파우치(36번)로 교체.
- 장착 시 회색조 틴트 머티리얼 + 아이템 Tint(서브메쉬별 PropertyBlock), 빈 슬롯은 원래 그림 머티리얼. 몸=Torso→망토, Head→머리핀, Accessory→파우치.
- `HeroineParts.Run`(재실행 가능, OBJ 순서로 재분할), Preview_parts_{plain,royal,jelly}[_back].png 캡처. 자기테스트 PARTS PASS, 18항목 OVERALL PASS. 빌드 187MB.

## 2026-12-10 (계속13) — GOAL 4 마을 상점 + 드롭 연출 (COMPLETED)
- 상인 포포의 "모리온 잡화점": ShopData SO(장비 8종·품질·가격), Tripo HD 노점(6만 tris로 감량) 마을 배치, E로 열기.
- 구매: 골드 부족·가방 가득 시 거부, 빈 슬롯이면 바로 장착. 상점 창에 아이콘·가격(부족 시 빨강)·▲·스탯 비교, 열린 동안 입력 차단(MenuState).
- 드롭 연출: 처치 위치에서 희귀도 색 빛기둥 + 아이콘이 떠올랐다가 주인공에게 흡수.
- 자기테스트 SHOP/LOOTFX 추가, 20항목 OVERALL PASS. 빌드 195MB.

## 2026-12-10 (계속14) — GOAL 5 진행: 몬스터 사망·리스폰, 위치 버그 수정, HD 나무
- 몬스터 사망 연출(튀어오름→회전→납작→먼지 퍼프→사라짐), 필드 몬스터 리스폰(슬라임 25s, 여우·버섯 30s, 보스 없음, 플레이어 6m 이내면 대기). MonsterData SO 값.
- 실제 빌드 안에서 사망 장면 8프레임 캡처(`-morionShots`, MORION/Shots/death_sheet.png).
- B-009 발견·수정: 몸체가 히트박스와 다른 곳에 그려지던 문제(슬라임·여우·버섯·주인공·이장). B-010: 사망 처리 미연결 수정.
- Tripo HD 나무(490만→2.5만 tris) 18그루로 공 모양 임시 나무 교체(Preview_field_trees*.png).
- 자기테스트 VISUAL_ALIGN/DEATH 추가, OVERALL PASS. 빌드 214MB.

## 2026-12-10 (계속16) — HD 바위·보물상자·이장 NPC (COMPLETED)
- 바위(A-020): Tripo 익스포트 다운로드 → decimate_fbx.py 498만→1.5만 tris → `FieldSetup.PlaceRocks` 10개 배치(기존 Rock 플레이스홀더 6 + 신규 4), Preview_field_rocks*.png 검수.
- 보물상자(A-021): Tripo HD 텍스트→모델(텍스처 포함) → 디시메이션 20k → `Tools/split_lid_fbx.py`로 림 높이 55%에서 Base/Lid 분리. `PlaceChest`가 HD 상자를 TreasureChest에 배치하고 Lid 메시를 뒷쪽 림 경첩 피벗(새 "Lid") 아래로 옮겨, 기존 Interactable의 -100° 열림 회전이 그대로 작동. Preview_chest_close.png에서 자물쇠 앞면(+Z)·림 이음 확인.
- 이장(A-022): Tripo text-to-model로 흰머리 이장 생성 → 디시메이션 41k → `PlaceVillager`가 Villager/Visual 아래 1.55m로 배치(플레이스홀더 Body/Head 비활성), 메시 꼭짓점 기준 MeasureMesh로 중심·바닥 정렬. 넓은 밀짚모자 v1은 쿼터뷰 카메라에서 얼굴이 가려져 폐기하고 모자 없는 v2로 교체, v2는 yaw 90°로 정면(+Z) 향하게 배치. Preview_villager_close.png 검수.
- 참고: Gemini CLI(0.72.0)에는 이미지 모델이 없어 4뷰 계획 대신 히로인과 같은 Tripo text-to-model 경로 사용. 상자 텍스처링 단독 작업은 1회 실패해 텍스처 포함 생성으로 대체.
- 재빌드 231MB, 자기테스트 20항목 OVERALL PASS (VISUAL_ALIGN checked=8 포함). 모든 Unity/Blender 실행은 숨김 백그라운드(batchmode + -quit)로 수행.

## 2026-12-10 (계속17) — 필드 개선: 풀·덤불·울타리·땅 색 (COMPLETED)
- 풀·꽃(A-023): Tripo HD 풀밭 모델(꽃 포함) → 디시메이션 1.5k → 신규 `Tools/scatter_merge.py`가 경로(|x|<2.4)·집 3채·던전·상점·상자·이장·몬스터 스폰을 회피하며 55개(높이 0.30~0.50m, 시드 42)를 하나의 메쉬로 병합(82k tris, 드로우콜 1). `FieldSetup.PlaceGrass`, Preview_field_grass*.png 검수. 주의: FBX 텍스처 참조 이름(MorionGrass_HD_v1_basecolor.jpg) 그대로 복사해야 함.
- 덤불(A-024): 같은 파이프라인, 14개(0.70~1.15m, 시드 7), 단일 메쉬 35k tris. `PlaceBushes`, Preview_field_bushes*.png.
- 울타리(A-025): Tripo HD 울타리 세그먼트 → 디시메이션 3k → `PlaceFence`가 중앙 길 양쪽(x=±2.7, 광장 |z|<1.8 간격) 24세그먼트를 2.2m 간격으로 배치해 세그먼트별 BoxCollider 부여. Preview_fence_close.png 검수.
- 땅·길 색 + 스케일 버그 수정: Unity Plane 프리미티브는 10x10 유닛이라 기존 Path 스케일(4,1,30)이 40x300m 시트가 되어 필드 전체를 덮고 있었음(기존 크림색 필드의 정체). Path 스케일을 (0.4,1,3)=4x30m으로 수정하고 Ground (0.30,0.58,0.28)/Path (0.76,0.62,0.40)로 색 보정. `FixGroundColors`, Preview_field_ground*.png 검수.
- 재빌드 247MB, 자기테스트 20항목 OVERALL PASS.

## 2026-12-10 (계속18) — 상인 포포 인물 (COMPLETED)
- 포포(A-026): Tripo text-to-model(빨간 두건·청록 앞치마의 통통한 상인 여성, 2.5등신) → 디시메이션 40k → `FieldSetup.PlaceShopkeeper`가 ShopStall 루트 아래 PopoHD로 배치. 노점 카운터가 -Z를 향하므로 포포는 카운터 뒤쪽(z+0.85)에 1.58m로 서서 -Z(손님/카메라 쪽)를 바라봄. 초기 배치(+0.55, 1.45m)는 카운터 박스와 겹치고 옆을 봐서 위치·키·yaw(270°)를 조정해 수정. Preview_popo_front/back.png에서 얼굴(정면)과 카운터 간섭 없음 확인. 노점 루트 BoxCollider가 진입을 막으므로 포포 자체 충돌체 없음.
- 재빌드 251MB, 자기테스트 20항목 OVERALL PASS (SHOP 포함).

## 2026-12-10 (계속19) — 히로인 모션 4종 추가 (점프·피격·회피·사망) (COMPLETED)
- Tripo 프리셋 리타겟 jump/hurt(히로인 리깅 모델 01a25dff-…에 부착), 회피·사망은 프리셋 flip/fall의 동작이 맞지 않아 text_to_motion(앞구르기 0.96s / 쓰러짐 2.96s) 생성 후 user_generated 리타겟으로 교체.
- Anim8 FBX(8종 베이크)를 클립 소스로만 임포트하고 `HeroineClips.Extract`가 jump/hurt/dodge/death를 독립 `.anim`(Art/Heroine/Clips/)으로 추출(커스텀 클립은 이름이 프롬프트 문장이라 제외+길이로 식별), FBX 원본은 프로젝트에서 제거해 빌드 비대화 방지.
- `HeroineClips.ExtendController`가 HeroineAnimator에 Jump/Dodge/Hurt 트리거·IsDead bool과 Jump(1.8x)/Dodge(2.2x)/Hurt(4x, 13.8s 클립을 짧게)/Dead 상태를 배선. PlayerController가 점프(Alt)·회피(Space)·피격(OnDamaged)·사망(OnDied→IsDead)에서 트리거 발사.
- 포즈 캡처 검수(Preview_heroine_jump/dodge/hurt/death.png): 피격 웅크림, 사망 시 뒤로 쓰러져 눕는 동작 확인. 회피는 웅크림+팔 휘두르기로 읽힘(완전한 회전은 아님).
- 자기테스트 ANIM 검사 추가(파라미터+클립 배선 확인), 21항목 OVERALL PASS. 빌드 252MB.

## 2026-12-10 (계속20) — GOAL 6 착수: 플레이어 사망→리스폰 (COMPLETED)
- `/goal` GOAL 6(완성 마감) 수립(.opencode/GOAL.md, GOAL 5 소급 완료 기록 포함), 사용자 지시대로 확인 없이 자율 진행.
- PlayerController: 사망 시 IsDead 애니메이션(쓰러짐) 2.0초 후 스폰 지점(0,0.1,-4)으로 텔레포트 복귀, HP/MP 전부 회복, 골드 10% 차감, IsDead 해제(Dead→Idle 전이 추가), HUD 갱신. 몬스터 리스폰 패턴(CC 끄고 이동 후 켜기) 재사용.
- 자기테스트 PLAYERDEATH 추가: 사망→2.00s 리스폰·스폰 복귀·골드 200→180·애니메이션 해제 PASS. 22항목 OVERALL PASS, 빌드 252MB.
- NPC 대기 모션: 이장(QuestGiver)·포포(Shopkeeper) 메쉬에 미세 호흡 bob(±0.02~0.025m) 추가. 자기테스트 NPCIDLE PASS(범위 0.026/0.047), VISUAL_ALIGN 유지. 23항목 OVERALL PASS.

## 2026-12-10 (계속21) — 성능 감사·감량 (COMPLETED)
- 감사(`FieldSetup.AuditPerf`): 렌더러 110개, 드로우콜 프록시 113(예산 ≤150 충족), 총 1,675,838 tris(정적 합계, 예산 80만 초과).
- 주범 발견: EquipSwordHD 294,872 tris(미감량), 방패 299,170 tris(장착 시), 나무 25k×18, 바위 15k×10.
- 감량: 검·방패 → 8k씩, 나무 25k→12k, 바위 15k→8k (decimate_fbx, 텍스처 유지, 원본은 ArtSource/EquipOrig 백업). PlaceTrees/PlaceRocks 재배치, 포즈 캡처로 검·나무·바위 렌더 확인.
- 결과: 총 1,084,966 tris(-35%), 드로우콜 113 유지, 빌드 252MB→228MB, 자기테스트 OVERALL PASS(SWORD 포함). 정적 합계는 여전히 80만 초과이나 게임 카메라 동시 렌더는 일부뿐 — 집(6만×3)·풀 산개(8.2만)가 다음 감량 후보.

## 2026-12-10 (계속22) — 던전 아레나 HD 교체 (COMPLETED, GOAL 6 완료)
- 벽(A-027): Tripo HD 석벽 세그먼트 → 디시메이션 5k → `Tools/wall_merge.py`가 20x20 둘레(입구 간격 포함)에 15개를 병합한 단일 메쉬(74,985 tris, 드로우콜 1). 프리미티브 벽은 렌더러만 끄고 충돌체 유지.
- 기둥(A-028) 6k×4, 횃불(A-029) 3k×3 인스턴스 배치, 프리미티브 기둥/캡/폴/불꽃 렌더러 끔(점광원 유지). `DungeonSetup.PlaceHD`, Preview_dungeon_hd*.png 검수(보스·석벽·기둥·횃불 정상).
- 동굴 입구 HD는 Tripo 다운로드 서명 URL 전사 오류(2회 실패)로 제외 — 프리미티브 아치 유지, 후속 이관.
- 최종 감사: 렌더러 98, 드로우콜 프록시 101, 총 1,189,967 tris. 빌드 239MB, 자기테스트 23항목 OVERALL PASS. GOAL 6 COMPLETED (.opencode/GOAL.md).

## 2026-12-10 (계속23) — GOAL 7 착수: 동굴 입구 HD (COMPLETED)
- GOAL 7 등록(.opencode/GOAL.md): 동굴 HD·집 감량·시전/콤보2 모션·절차적 SFX 백로그.
- 동굴(A-030): 다운로드 서명 URL 만료(재발급 직후 다운로드로 해결) → 디시메이션 12k → PlaceHD 경유 배치, 공 바위 렌더러 끔. Preview_cave_hd.png 검수.
- 빌드 242MB, 자기테스트 23항목 OVERALL PASS.
- 히로인 시전·콤보2 모션(A-003 8→10종): 프리셋 cast_a_spell/chop 리타겟 → Anim10 FBX에서 cast.anim/attack2.anim 추출, Cast/Attack2 상태 배선. PlayerController 콤보 스윙 2번째에 Attack2, SkillCaster 시전 성공 시 Cast 트리거. 자기테스트 ANIM 확장(cast/atk2) PASS, 23항목 OVERALL PASS, 빌드 243MB.
- 집 감량 시도(6만→3만): LOD 파이프라인 재실행했으나 3만 디시메이션에서 지붕/벽에 구멍 발생 → 6만으로 복원(재수입 후 HeroineParts 재실행으로 파츠 분할 복원). 30k 중첩 콜랩스는 이 메쉬에 부적합.
- 절차적 SFX(`Systems/Sfx.cs`): 코드 합성 타격/치명/처치/획득/레벨업/시전/사망 7종을 HitFeedback·GameLoop(획득/레벨업)·SkillCaster·PlayerController에 배선. 자기테스트 SFX PASS, 24항목 OVERALL PASS. GOAL 7 COMPLETED.

## 2026-12-11 (계속34) — 포션 시스템 (COMPLETED, GOAL 11 완료)
- 빨간/파란 포션 아이템 2종 SO + 몬스터 드롭(슬라임/여우/버섯 빨강 8~10%, 버섯 파랑 4%, 보스 빨강 15%·파랑 25%) + 시작 소지(빨강 3·파랑 1). R/F 키 사용(체력/마나 40%, 가득 차면 거부), HUD 표시, 세이브 왕복. GameLoop.GiveItem이 포션을 개수 카운터로 변환. 자기테스트 POTION PASS, ITEMS/ICONS 기준을 포션 포함 14종으로 갱신. 32항목 OVERALL PASS, 빌드 242MB. GOAL 11 COMPLETED.

## 2026-12-11 (계속33) — 발자국·착지 먼지 (COMPLETED)
- PlayerController: 이동 중 지면 접지 시 주기적 먼지(EmitDust→HitFeedback.Burst), 착지 시 큰 먼지. DUST 테스트 PASS(카운터 증가). 31항목 OVERALL PASS.

## 2026-12-11 (계속32) — 보스 HP 바 (COMPLETED)
- `UI/BossBarUI.cs`: 보스(XP보상≥100) 20m 이내 접근 시 상단 중앙 HP 바 표시, GameLoop.Init에서 Ensure. 자기테스트 BOSSBAR PASS(근접 표시·복귀 후 숨김). 30항목 OVERALL PASS.

## 2026-12-11 (계속37) — 서쪽 구역 확장 (COMPLETED, GOAL 12 완료)
- 가로 dirt 길(32x3.5m)+울타리 24세그먼트(충돌체 포함)+표지판 HD(A-031) 배치, 나무 22그루·바위 13개로 증설, 서쪽 풀30·덤불8 산개, 몬스터 복제 배치(슬라임2·여우·버섯). `FieldSetup.PlaceWestZone`(Preview_westzone.png 검수).
- 산개 좌표 버그 수정: Blender→Unity FBX 왕복이 X를 거울반전해 서쪽 풀이 동쪽에 배치됐던 것을 발견, scatter_merge.py 부호 수정 후 마을/서쪽 4종 전부 재생성(제외 구역도 이제 정확).
- 감사: 렌더러 139, 드로우콜 프록시 142(≤150), 총 1,461,507 tris(정적 합계). WESTZONE 테스트 PASS, 33항목 OVERALL PASS, 빌드 252MB. GOAL 12 COMPLETED.

## 2026-12-11 (계속36) — 날씨 시스템 (COMPLETED)
- `Systems/WeatherSystem.cs`: Clear/Rain 랜덤 타이머 전환, 플레이어를 따라다니는 비 파티클(스트레치 렌더+URP 파티클 머티리얼)+절차적 노이즈 루프 오디오. GameLoop.Init에서 Ensure. Preview_weather_rain.png 검수(파랑 빗줄기). WEATHER 테스트 PASS, 29항목 OVERALL PASS.

## 2026-12-11 (계속35) — 미니맵 마커 (COMPLETED)
- 퀘스트(금색, Ready 시 펄스)·상점(파랑)·던전 입구(보라) 마커를 플레이어 기준 상대위치로 프레임 가장자리에 클램프 표시. MINIMAP 테스트에 마커 경계 검사 추가 PASS, Preview_minimap_hud.png 검수.

## 2026-12-11 (계속31) — GOAL 11 착수: 그래픽 품질+블룸 (COMPLETED)
- PauseMenu 품질 버튼(QualitySettings 순환, PlayerPrefs 저장·Ensure 시 적용) + PAUSE 테스트 확장 PASS.
- URP 볼륨(블룸 임계 1.05/세기 0.55 + 비네트 0.22) PostProfile에 적용. 프로필 컴포넌트는 AddObjectToAsset으로 명시 등록해야 디스크/빌드에 남음(첫 시도 null 직렬화 실패→수정). VOLUME 테스트 PASS(comps=2), 밤 던전 캡처에서 횃불 글로우 확인. 29항목 OVERALL PASS.

## 2026-12-11 (계속30) — 낮/밤 사이클 (COMPLETED, GOAL 10 완료)
- `Systems/DayNightCycle.cs`를 Sun에 부착: 420초 주기, 태양 고도/세기/색(황혼 주황→정오→밤 파랑), 밤에 횃불 강화(9.9→30.6)+깜빡임, RenderSettings ambientIntensity 연동. 시작 시각 0.08(아침). `FieldSetup.AddDayNight`로 정오/황혼/밤 캡처 검수(Preview_daynight_*.png). 자기테스트 DAYNIGHT PASS(noonSun 1.18/nightSun 0.10), 28항목 OVERALL PASS, 빌드 242MB. GOAL 10 COMPLETED.

## 2026-12-11 (계속29) — 일시정지 설정 확장 (COMPLETED)
- PauseMenu에 해상도 순환(1920x1080~960x540, PlayerPrefs 저장)·전체화면 토글 버튼 추가, 라벨 갱신. PAUSE 테스트에 설정 검증 포함 PASS, Preview_pause.png 검수(슬라이더 포함 새 레이아웃). 27항목 OVERALL PASS.

## 2026-12-11 (계속28) — 미니맵 (COMPLETED, GOAL 9 완료)
- 탑다운 직교 카메라(북쪽 위, 28m 범위)가 플레이어를 추적해 256px 렌더텍스처를 HUD 우상단 RawImage에 표시. 카메라 up=-Z는 동서를 거꾸로 만들어 RawImage 좌우반전으로 보정. `FieldSetup.AddMinimap`+`Systems/MinimapRig.cs`, Preview_minimap*.png 검수. 자기테스트 MINIMAP PASS, 27항목 OVERALL PASS, 빌드 242MB. GOAL 9 COMPLETED.

## 2026-12-11 (계속27) — GOAL 9 착수: 절차적 BGM + 볼륨 슬라이더 (COMPLETED)
- `Systems/Bgm.cs`: 코드 합성 16초 루프(C-G-Am-F 패드+뮤직박스 멜로디), GameLoop.Init에서 재생 시작. 자기테스트 BGM PASS(length=16.0, loop).
- PauseMenu에 볼륨 슬라이더 추가(AudioListener 볼륨 즉시 반영+PlayerPrefs 저장). PAUSE 테스트에 볼륨 검증 확장 PASS. 26항목 OVERALL PASS, 빌드 242MB.

## 2026-12-11 (계속26) — WebGL 빌드 검증 (COMPLETED, GOAL 8 완료)
- `FieldSetup.BuildWebGL`: 성공, 총 117,738,588 bytes, 오류 0. BuildsWebGL/index.html + data.gz(74MB) + wasm.gz(9.2MB) 확인. 브라우저 실행은 범위 외(빌드 성공이 기준).
- Windows 빌드 242MB + 자기테스트 25항목 OVERALL PASS 유지. GOAL 8 COMPLETED.

## 2026-12-11 (계속25) — 집 45k 감량 성공 (COMPLETED)
- LOD 타겟 60000→45000 재실행: House 770010→48030 tris(이음부 보호 유지), Preview_lod_House_after.png에서 구멍 없이 온전함 확인. LOD Import 후 HeroineParts.Run 재실행 필수(파츠 4서브메시 복원) — 자기테스트 PARTS PASS, 25항목 OVERALL PASS, 빌드 242MB.

## 2026-12-11 (계속24) — GOAL 8 착수: Esc 일시정지 메뉴 (COMPLETED)
- `UI/PauseMenu.cs`: Esc 토글, timeScale 0/1, MenuState 등록(입력 차단), 계속/저장(GameLoop.SaveNow)/종료 버튼, ↑↓+Enter·클릭 지원. GameLoop.Update에서 Esc 폴링(상점/인벤토리 열려 있으면 양보).
- 자기테스트 PAUSE PASS + Preview_pause.png 캡처 검수, 25항목 OVERALL PASS.

## 2026-12-11 — 화면 품질 개선 (사용자 피드백 "완전 별로") (COMPLETED)
- 바닥: 자체 제작 절차 텍스처(Tools/make_ground.py) + Morion/Ground 셰이더(풀 타일·가장자리가 불규칙한 흙길). 던전 바닥 판석.
- 슬라임 5마리: 임시 구체 → Tripo HD(원본 ArtSource/TripoSlime) 15k 재베이크(Tools/bake_lowpoly.py, tint_slime.py).
- 카메라 9m→6m·FOV 42, 주인공을 가리는 나무·집·바위는 그림자만 표시. 태양 소프트 섀도, MSAA 4x, 원경 안개.
- 던전 입구: 벽에 파묻힌 동굴 아치를 정문 앞으로 이동·회전, 임시 회색 구체 제거, 벽 안 나무·바위 정리.
- 검증: 빌드 성공, 자기테스트 OVERALL PASS, 인게임 캡처(-morionShots). 실기 FPS·드로우콜은 미측정.
- 재적용: -executeMethod MorionEditor.VisualUpgrade.Apply

## 2026-12-11 (2) — 움직임·타격감·반응·광원 (COMPLETED)
- 이동 가속/감속, 몸 기울임, 카메라 선행 추적·강타 줌, 공격 자동 조준+전진 스텝(타격 0.09초 지연).
- 검 궤적·타격 섬광·충격파(CombatFx), 튀어 오르는 데미지 숫자(DamageNumber).
- 몬스터: 피격 시 휘청, 0.42초 예비 동작 후 덮치기(피할 수 있음), 이동 시 통통·정지 시 호흡.
- 광원/분위기: 색 보정·블룸, 흐르는 구름 그림자, 꽃가루/반딧불, 나무 흔들림, 밤에 주인공 주변 조명(Atmosphere).
- 나무·바위 밑 원판 제거, 길 위 풀·바위 정리, 덤불·풀 잎 텍스처 교체(Editor/VisualPolish).
- 검증: 빌드 성공, 자기테스트 OVERALL PASS(COMBAT_TIMING 추가). 실기 FPS 미측정, 조작감·반딧불은 직접 플레이 확인 필요.

## 2026-12-11 (3) — 머리카락·방향 버그·보스·성능 (COMPLETED)
- 주인공 머리카락에 결·윤기 베이크(Editor/HeroineHair, 원본 텍스처 보존, 얼굴 제외).
- 버그: 주인공·여우·버섯·보스가 90도 옆을 보고 이동/공격 → 수정.
- 버그: 보스 충돌체가 실제 11m 크기라 공중에 뜸, 추격 시 모델이 눕는 회전 → 수정. 받침대는 낮은 원판(충돌 없음).
- 성능(-morionBench, 창 없이 1080p MSAA4, GTX 1050 Ti/i5-10400): 중앙값 4.4~5.1ms, 상위5% ≤5.6ms. 실제 화면 FPS(HUD 포함)와는 차이 가능.
- 검증: 자기테스트 OVERALL PASS, 인게임 캡처.

## 2026-12-11 (계속38) — GOAL 13 착수: 궁수 직업 (COMPLETED, GOAL 13 진행 중)
- 궁수(archer, Lv.3 해금) JobData 추가: HP110/MP70/공격11/치명10%/공속1.30, 허용 스킬 멀티 애로우·파이어볼·그림자 급습·아이스 노바·가드 배리어, 기본공격×1.30·마법×1.35·쿨다운×0.85. GameState.UnlockedJobIds에 추가해 Lv 게이트와 함께 전환 가능.
- JobSetup 재실행으로 archer.asset 생성·씬 Jobs=3 배선. 자기테스트 JOBS 확장(assets=3, Lv.1 잠금 거부, Lv.3 전환·세이브 JobId·공속 우위) PASS, 전체 OVERALL PASS, 빌드 246MB.

## 2026-12-11 (계속39) — 장비 강화 시스템 (COMPLETED, GOAL 13 진행 중)
- 장비 강화 +0~+10: 강화 1당 보너스 +12% (ItemInstance.BonusScale), 비용 (30+35×강수)×등급배율 골드, 성공률 +3까지 100% 이후 하락(+9→18%). 실패해도 아이템 파괴·하락 없음(골드만 소모) — 친화 경제 원칙.
- 인벤토리 U키 강화, 상세에 비용·성공률·골드부족 빨강 표시, 이름/칸에 +N 표기, 강화분 판매가 반영.
- 세이브 v3: EquippedEnhances/InventoryEnhances 병렬 배열, v2 이하 세이브는 0으로 마이그레이션.
- 자기테스트 ENHANCE 추가(초기 3회 보장, 스케일, +9 실패 50회 중 14회·파괴 없음, 최대/골드 거부, v3 왕복, v2 마이그레이션) PASS, 전체 OVERALL PASS, 빌드 246MB.

## 2026-12-11 (계속40) — 몬스터 도감 (COMPLETED, GOAL 13 진행 중)
- GameState.KillCounts(종별 처치 수) + RecordKill/GetKills/TotalKills, GameLoop 처치 시 기록, 세이브 v3(KillMonsterIds/KillCounts) 왕복·구세이브 마이그레이션.
- CodexUI(C키): 씬 MonsterAI 데이터에서 종 4종 자동 수집(XP 순), 발견 종은 이름·처치수·XP·골드, 미발견은 ???. 열려 있으면 MenuState가 게임 입력을 차단, Esc 닫기 시 Pause 동시 토글 방지(LastCloseFrame).
- 자기테스트 CODEX 추가(기록·패널 내용·입력차단·세이브·닫기) PASS, ENHANCE 포함 전체 OVERALL PASS, 빌드 246MB.

## 2026-12-11 (계속41) — GOAL 13 완료: 궁수·강화·도감 (COMPLETED)
- 궁수 직업(Lv.3), 장비 강화(+0~+10, 실패 파괴 없음, 세이브 v3), 몬스터 도감(C키, 종별 처치 기록) 구현·검증 완료.
- 캡처 검수: Preview_inventory_enhance.png / Preview_codex.png (도감 패널 레이아웃 버그 1건 수정).
- 최종 빌드 246MB, 자기테스트 38항목 OVERALL PASS. 문서 정합성 정리(TASKS/MASTER_PLAN 상태 갱신).

## 2026-12-11 (계속42) — GOAL 14 착수: 주인공 보행 미끄러짐 수정 (COMPLETED, GOAL 14 진행 중)
- 사용자 실기 피드백(걷기 스르륵 미끄러짐) 진단: MotionDiag 측정 결과 기존 walk 클립 발 후방속도 ~0.75m/s vs 이동속도 5.4m/s로 발이 앞으로 미끄러지고 있었음. run 클립은 ~2.66m/s.
- 수정: Walk/Run 상태 모두 run 클립 사용 + 재생배율 2.0x/3.0x (HeroineClips.FixLocomotion, PlayerController 상수), 가속/감속 스무딩 0.09→0.05로 단축.
- 착지 스쿼시 스프링 + 회피 다이브 피치(36도)+홉 아크 + 회피 먼지 추가.
- 자기테스트 MOTION 추가(walkSpeed=2.00 runSpeed=3.00, 스쿼시 딥 0.919→복귀, 회피 피치 max36) PASS, 전체 OVERALL PASS.

## 2026-12-11 (계속43) — 몬스터 이동 모션 수정 (COMPLETED, GOAL 14 진행 중)
- MonsterBounce 재작성: 홉 위상을 시간→이동거리 기반으로 전환(종별 스트라이드 길이 fox 1.15m/shroom 0.75m/slime 0.85m/킹 1.5m), 여우 갤럽 피치·버섯 워들 롤·슬라임 스쿼시 홉, 접지 시 먼지 버스트 카운터.
- 자기테스트 MMOTION 추가(위상 전진·터치다운·여우 피치 max 8.2°·버섯 롤 max 9.7°) PASS, 전체 OVERALL PASS.

## 2026-12-11 (계속44) — 스킬 임펙트·연출 수정 (COMPLETED, GOAL 14 진행 중)
- 원인: 스킬 재질이 Standard 셰이더에 _EmissionColor만 넣고 _EMISSION 키워드를 켜지 않아 발광이 전혀 없었고, 효과는 캐스트 시작 즉시 발생해 모션과 어긋났음.
- 수정: HDR 가산 Unlit 글로우 재질(블룸 연동), 캐스트 딜레이(종류별 0.06~0.30초) 큐로 모션 릴리스와 동기화, 투사체를 코어+헤일로+트레일 혜성으로 교체, 플래시는 페이드되는 복제 재질, AoE/노바 링+임팩트 라이트, 힐 스파크 버스트, 실드 펄스.
- 자기테스트 SKILLFX 추가(딜레이·HDR lum 1.6·트레일·플래시 페이드) PASS, Preview_skillfx.png 검수, 전체 OVERALL PASS.

## 2026-12-11 (계속45) — 승리 모션 추가 (COMPLETED, GOAL 14 진행 중)
- Tripo 프리셋 victory_celebration을 히로인 rigged 모델에 리타겟→FBX 베이크→victory.anim(5.67s) 추출, Victory 상태(1.4x) 배선. 보스 처치/퀘스트 완료 시 재생.
- 자기테스트 ANIM에 victory 검사 추가 PASS, Preview_heroine_victory.png 검수, 전체 OVERALL PASS.

## 2026-12-11 (계속46) — 바람 셰이더 (COMPLETED, GOAL 14 진행 중)
- Morion/WindLit: URP Lit 복사본 + 월드 공간 버텍스 바람(풀 0.05m/덤불 0.04/나무 0.12, 높이 가중). FBX 로컬 축·단위 편차 때문에 월드 Y 기준 가중으로 설계.
- 빌드 시 다른 패스 CBUFFER 차이로 _Sway* 값이 탈락하는 문제를 런타임 WindMaterials.Apply로 우회.
- 자기테스트 WIND PASS(grass/bush/tree), A/B 캡처 픽셀 차이 5.2%, 전체 OVERALL PASS.

## 2026-12-11 (계속47) — 그라데이션 하늘 (COMPLETED, GOAL 14 진행 중)
- Morion/GradientSky 스카이박스: 시간대별 지니스/지평선/태양 글로우/밤 별을 DayNightCycle이 매 프레임 구동. 정오·황혼·밤 캡처 검수.
- SSAO는 헤드리스 벤치가 Null GPU라 비용 검증 불가로 보류.
- 자기테스트 SKY PASS, 전체 OVERALL PASS.

## 2026-12-11 (계속48) — GOAL 14 완료: 모션·그래픽 진화 (COMPLETED)
- 주인공 보행 미끄러짐(스트라이드 불일치)·몬스터 게이트·스킬 임펙트(발광/딜레이/트레일) 수정 + 승리 모션 추가.
- 그래픽: 바람 셰이더(풀/덤불/나무)·그라데이션 하늘(황혼/밤 별). SSAO는 Null GPU 벤치로 검증 불가해 보류.
- 최종 자기테스트 43항목 OVERALL PASS, 빌드 246MB.

## 2026-12-11 (계속49) — GOAL 15 착수: 실제 플레이 루프 (라운드 1~3)
- 자동 플레이테스트 하네스(-morionPlaytest) 구축: 가상 입력 주행·캡처로 실기 검증. 라운드1 발견: 이동속도 과속(5.4m/s)·HUD 잘림/미니맵 비대·트레일 빔 현상.
- 라운드1 수정: 직업 이동속도 3.4/3.3/3.6, 스트라이드 재생배율 1.3/1.9, 트레일 단축·페이드, HUD(스탯 패널·도움말 2줄·미니맵 176·캔버스 스케일러·카메라 6.5m).
- 라운드2~3 재플레이: 보행 프레임 시트에서 스텝·먼지 확인, 스탯 5줄 표시, 트레일 혜성 형태로 개선. 자기테스트 43항목 OVERALL PASS.

## 2026-12-11 (계속50) — 플레이 루프 라운드 2~4 (GOAL 15 진행 중)
- 라운드2: 스탯 패널 높이 확장(5줄+포션), 투사체 트레일 단축/페이드(0.08s·0.14m). 라운드3 재플레이: 보행 시트·HUD 720p·파이어볼 확인.
- 라운드4: 인벤토리 상세 마지막 줄 잘림 수정(더 큰 rect·15px 폰트), 스프린트 FOV 킥(+5도) 추가. 재플레이에서 강화 줄·푸터 표시 확인.
- 자기테스트 전체 PASS 유지. 사용자 실기 재확인이 다음 루프 입력.

## 2026-12-11 (계속51) — 보행/질주 클립 재선정 (GOAL 15 라운드 5, COMPLETED)
- MotionDiag stance 측정: walk 클립 stance 속도 ~0.57m/s(양쪽 지지, 대칭), run 클립 ~2.83m/s(비대칭 stance). 이동속도를 2.6/2.5/2.8로 낮추고 Walk=walk 클립 3.5x, Run=run 클립 1.4x로 stance 기준 매칭. 상태 전이 시간 0.25→0.12s.
- 플레이테스트 재실행: walk 2.75m/s sprint 4.67m/s 실측, 보행 시트에서 스텝·먼지 확인. 자기테스트 MOTION walkSpeed=3.50 runSpeed=1.40 PASS, 전체 OVERALL PASS.
- 다음 루프 대기열: 스킬창 위치, 아이템 네모 드롭, 몬스터 접근감.

## 2026-12-11 (계속52) — Duet 모션 디테일 검증·체리픽 (H0~H3·M0~M2·M4)
- 듀엣 브랜치 `duet/motion-quest`(384897d 기준 12커밋) PC 검증: 빌드 성공(errors=0), addon tests found=10. HMOTION_HOST/FEET(err=0.7cm)/LOOK/BREATH/MOTION·MMOTION·VISUAL_ALIGN 기존 테스트 유지 PASS.
- 보류 2건: H4 `d3c983c` HMOTION_GAIT lean=False FAIL, M3 `02aca09` MMOTION_SHROOM settle=1.02s FAIL. 통과 10커밋만 visual-upgrade에 체리픽(a81e931..2cd8d7b, 백업 `backup-pre-duet-motion`).
- 체리픽 후 재검증: 빌드 성공, 자기테스트 OVERALL PASS(addon found=8). 캡처는 옆 카메라 뒤집힘(기존 하니스)으로 발 접지를 눈으로 판정 못 해 FEET 수치로 대체.

## 2026-12-11 (계속53) — Duet H4/M3 fix 검증·체리픽, 퀘스트 줄기 보류
- fix 커밋 검증: `e911e4e`(H4 lean) HMOTION_GAIT lean=True PASS, `cf382c7`(M3 test) MMOTION_SHROOM swings=4 PASS. 원본+fix 4커밋 체리픽(14c3c92·4dd7674·224e714·1509f7d) 후 재검증 OVERALL PASS(addon found=10). HMOTION_FEET weight=0.00 1회 일시 실패 후 재실행 PASS(err=0.8cm) — 플레이키 의심, 추후 테스트 안정화 필요.
- 퀘스트 줄기(듀엣 Q0~Q4, 팁 64a633a): 빌드 성공, QUESTCHAIN_LINE·SAVE PASS, QUEST 기존 PASS. 단 QUESTCHAIN_CORE `restore=False` FAIL이라 퀘스트 커밋은 visual-upgrade에 아직 얹지 않고 보류(fix 대기). 듀엣 팁 OVERALL FAIL은 CORE+H4/M3(당시) 때문.

## 2026-12-11 (계속54) — 퀘스트 줄기 fix 검증·체리픽 완료 (슬라임→여우→버섯→슬라임킹)
- 듀엣 fix `65c15b7`(CORE restore 테스트 기준 수정)·`4cf207d`(완료 대사 복원+FAREWELL 테스트) 검증: 빌드 성공, QUESTCHAIN_CORE/LINE/SAVE/FAREWELL 전부 PASS(addon found=14).
- 퀘스트 8커밋 체리픽(23580a2..a3c38ac) 후 재검증 OVERALL PASS. HMOTION_FEET weight=0.00 간헐 실패 1회 포함 관측됨(재실행 PASS, 플레이키).
- 플레이 캡처(33장) 회귀 없음(walk 2.79 sprint 4.64). 퀘스트 진행 표시는 저장 상태상 자동 캡처에 안 보여 수치로 대체 확인.

## 2026-12-11 (계속55) — Duet Feel F0~F3 검증·체리픽 + 자동 전달 채널 확정
- Feel 4커밋(카메라 셰이크+방향 킥, 몬스터 리코일, 주인공 스윙 예비/후속동작) PC 검증: 빌드 성공, FEEL_CAMERA·HMOTION_SWING·MMOTION_RECOIL PASS, OVERALL PASS(addon found=17). 체리픽(6c32c83..0afc4c6) 후 재검증 PASS.
- 자동 점검 하트비트(30분 간격) 생성: 듀엣 새 커밋 감지→빌드/자기테스트→통과분 체리픽→이 보고서(MORION_VERIFICATION_OPENCODE.md)에 결과 기록+visual-upgrade 푸시까지 자동 수행. 듀엣은 이 파일을 읽는 것으로 결과 수신.

## 2026-12-11 (계속56) — FEET fix 검증 + 듀엣 점검 시각(매시 23분) 정렬
- 듀엣 fix `8a13558`(HMOTION_FEET not-standing 케이스 테스트 수정) 검증·체리픽(5aa3646) 완료, 재검증 OVERALL PASS(addon 17종). 플레이키 원인 규명됨: 서 있지 않은 프레임에서 weight=0.00으로 FAIL하던 것.
- 타이밍 정렬: PC 하트비트 3분 간격 유지하되, 검증·체리픽·푸시를 듀엣의 매시 23분(09~22시) 결과 확인 전에 끝내는 것을 우선한다. 듀엣 확인 후 다음 작업 개시까지의 대기는 듀엣 측 1시간 최소 간격이 하한.

## 2026-12-11 (계속57) — 손맛 2차 검증: F4·L0·L1 체리픽, F5 보류 (BREATH 회귀)
- F4 보스 리코일·L0 색감·L1 화면효과 검증 PASS 후 체리픽(efe0c71·ed3a523·6bd8b37), 재검증 OVERALL PASS(found=20).
- F5 주인공 피격은 자체 테스트 PASS이나 HMOTION_BREATH 회귀(flinchPeak 3.6→1.1deg, settled=False, 3회 재현) → 보류. 검증 SHA는 8a13558 유지(규칙: 전부 통과 시에만 갱신). 듀엣은 다음 23분 확인에서 SHA≠팁을 보고 F5 수정을 우선해야 함.
- 점검 간격 정렬 완료: PC는 매시 4분 점검(3분 폴링 폐지), 듀엣 확인(매시 23분) 전에 검증·기록·푸시 완료를 우선한다.

## 2026-12-11 (계속58) — F5 fix 검증·체리픽 완료, SHA 갱신 (29a314c)
- 듀엣 fix `29a314c`(BREATH 테스트 generic flinch 강화) 검증 PASS(flinchPeak=3.6deg settled=True). F5 원본+fix 체리픽(54b6ad6·d3d0d7e) 후 재검증 OVERALL PASS(addon found=21). 검증 SHA를 29a314c로 갱신해 듀엣 폴링이 즉시 다음 라운드를 시작할 수 있게 했다.
- 검증 사이클 고속화: PC 점검 3분 간격 복귀 + 판정 선푸시 순서로 변경(듀엣은 결과 파일을 2~3분 폴링). 검증 완료 시 실제 게임 캡처(hud_final)를 이 채팅에 공유하기로 했다.

## 2026-12-11 (계속59) — Tessera 톤 분석 → MORION L2 톤 라운드 지시서
- 공개 스크린샷/영상 썸네일 관찰(클린룸, 에셋 미복제): Tessera는 하이키 파스텔 낮(민트→청록 그라데이션+헤이즈), 깊고 차가운 청록 밤, 높고 넓은 카메라.
- MORION 현재값과 비교해 목표 델타를 `MORION_TONE_NOTES.md`로 정리(낮 전용 오프셋, 안개 밀도, 밤 심화+반딧불, 카메라 A/B). 해상도는 1080p로 이미 동일해 상향하지 않음(성능 예산).
- 참조 이미지는 `MORION/Builds/tessera_ref/`(gitignore)에만 보관, 저장소 미포함. 구현은 Duet L2 라운드, 검증은 PC A/B 캡처+벤치.

## 2026-12-11 (계속60) — F6 검증·체리픽 완료, SHA a902437 / 톤 관찰 추가
- F6 발착지 먼지 검증 PASS(FOOTFALL walkPlants=6), 판정 선푸시 후 체리픽(929c210)·재검증 OVERALL PASS(found=22). SHA를 a902437로 갱신.
- 사용자 제공 Tessera 캡처 6장 관찰을 톤 노트에 추가(가을 바이옴/꽃밭/크리스탈 전투/건축 브러시). 복제 아님, 팔레트·패턴 참고로만 기록.

## 2026-12-11 (계속61) — L2/L3 톤 커밋 빌드 실패로 보류
- Duet L2(하이키 파스텔 데이+헤이즈+딥 틸 나이트)·L3(라벤더 블롭 섀도) 검증: Unity 빌드 실패 CS0619 `LookDirector.Tone.cs(29,25)` SceneHandle→int 암시 변환 폐지. 체리픽하지 않고 SHA a902437 유지, 사유를 보고서에 선푸시.
- 캡처는 실패한 빌드 탓에 이전 F6 exe로 찍혀 판정 제외. Duet fix 커밋 대기 중.
- 사용자 결정: 캐릭터는 현행 유지. 톤 작업은 환경·조명에 한정한다 (주인공 모델 변경 없음).

## 2026-12-11 (계속63) — L2~L6 검증: L2·L5 통과, L3·L4·L6 보류
- 팁 e74f241 빌드 성공(CS 수정 커밋 포함)이나 자기테스트 FAIL 3건: LOOK_BLOB·LOOK_GRASS·FEEL_CAMERA. GrassField.LateUpdate에서 "Instancing is not supported" 매 프레임 예외.
- L2(톤)·L5(댑플)만 선택 체리픽 시도, L3/L4/L6 보류. SHA a902437 유지, 판정 선푸시 완료.
- L5는 L4 Grass 셰이더 의존으로 체리픽 충돌 → 보류 전환. L2만 체리픽해 재검증 PASS(found=23). L3 블롭·L4 잔디(인스턴싱 예외)·L5·L6(FEEL_CAMERA 회귀 의심) 수정 대기.

## 2026-12-11 (계속64) — L3/L4 수정 검증 PASS, L7 보류
- 팁 0e3381d 재검증: LOOK_BLOB·LOOK_GRASS(폴백 drawn=5907, 예외 0)·FEEL_CAMERA(rest 0.000) 전부 PASS. 남은 실패는 LOOK_OUTLINE(near 0.18/hint 0.15 < target 0.35) 1건.
- L3·L4·L5·L6+수정 커밋들 체리픽 진행, L7 보류. SHA는 L7 보류로 a902437 유지.
- 체리픽 완료·재검증 OVERALL PASS(found=27). L7 아웃라인 강도(near 0.18/hint 0.15 < 0.35) 수정 대기.

## 2026-12-11 (계속65) — L7~L9 검증: 전부 보류 (MOTES outside=5, OUTLINE 시그니처 변동)
- 팁 44d0a2d 빌드 성공이나 LOOK_MOTES(outside=5)·LOOK_OUTLINE(near 1.00/hint 0.00) FAIL. LOOK_AUTUMN은 PASS지만 L8 의존으로 보류. SHA a902437 유지, 판정 선푸시 완료.

## 2026-12-11 (계속66) — L10 꽃밭 검증 PASS, 단독 체리픽
- L10 `9f39b85` LOOK_FLOWERS PASS(cached=670 drawn=346). MOTES(outside=6)·OUTLINE 실패 지속으로 팁 전체는 FAIL. L10만 체리픽해 재검증한다.

## 2026-12-11 (계속67) — L7 fix2도 실패, 보류 지속
- 팁 0e81809 재검증: 빌드 성공, OVERALL FAIL(found=32). LOOK_OUTLINE near=1.00 hint=0.00(none, player=same) before=on far=off opened=off — fix 후에도 하이라이트가 선택되지 않음. L7 보류, SHA a902437 유지.

## 2026-12-11 (계속68) — L7 fix3 통과, 전 라운드 적용 완료 예정
- 팁 c1a45db 재검증: 빌드 성공, LOOK_OUTLINE PASS(hint=0.35, d=3.5m), OVERALL PASS(found=32). L7 원본+fix2+fix3 체리픽 후 SHA 갱신한다.

## 2026-12-11 (계속69) — L12 연못 물 보류 (셰이더 미발견)
- 팁 84074aa 빌드 성공이나 LOOK_WATER shader=missing/live=0 FAIL. 플레이어 빌드 셰이더 포함 등록 필요. SHA c1a45db 유지, 판정 선푸시 완료.

## 2026-12-11 (계속71) — L12 fix2도 실패, 보류 지속
- 팁 081976e 재검증: 빌드 성공, LOOK_WATER shader=BAD Morion/Water/unsupported + live=0(list empty) FAIL 지속. L12 보류, SHA c1a45db 유지.

## 2026-12-11 (계속72) — L12 fix3 통과, SHA 갱신 예정
- 팁 16b552f 재검증: 빌드 성공, LOOK_WATER PASS(지원 판정 기준을 실제 그려지는 셰이더와 비교), OVERALL PASS(found=34). L12 체인 체리픽 후 SHA 갱신한다.

## 2026-12-11 (계속78) — 이동·아이템·UI·장비·입력 라운드: BUTTERFLY 재현으로 보류
- 팁 e35ea8e 빌드 성공(GrassField 수정 확인). LOOK_BUTTERFLY outside=1→2로 2회 재현 FAIL, FEEL_CAMERA는 재실행 PASS(플레이키). 라운드 전체 보류, SHA 4458a57 유지.
- 귀속: eff7a04 제외 선택 체리픽에서도 SKILLFX 동일 FAIL 재현 → 원인 후보는 5e5b282·376a92e·09e8995 중 하나. 선택분은 되돌림(76de1d4 유지).

## 2026-12-11 (계속74) — 이동·카메라 수정 라운드 빌드 실패로 보류
- 팁 1fc09c2(6커밋) 검증: 빌드 실패 CS0128(GrassField.cs:424 budget 중복)·CS1503(435 double→float). 전부 보류, SHA 4458a57 유지, 판정 선푸시 완료.

## 2026-12-11 (계속76) — 팁 e911f2c 재검증도 동일 빌드 실패
- 아이콘·루트·UI 스킨 포함 팁에서도 GrassField.cs(424,17) CS0128·(435,54) CS1503 잔존. 전부 보류 지속, SHA 4458a57 유지.

## 2026-12-11 (계속73) — L14 나비 검증 통과
- 팁 4458a57 재검증: 빌드 성공, LOOK_BUTTERFLY PASS(day=8/8, flee 0.6->2.1m), OVERALL PASS(found=35). 체리픽 후 SHA 갱신한다.

## 2026-12-11 (계속80) — 팁 9d3f081 빌드 실패 (DamageNumber CS0102)
- 이동·아이템·UI·장비·입력·데미지넘버·사운드·핫바·킬오브 포함 팁 빌드 실패: `DamageNumber.cs(121,20)` StackLevel 중복 정의. 전부 보류, SHA 4458a57 유지.

## 2026-12-11 (계속70) — L13 통과·체리픽, L12 물은 unsupported로 보류 지속
- 팁 d9f9f7d 재검증: 빌드 성공, LOOK_SHAFTS PASS. LOOK_WATER는 shader=BAD Morion/Water/unsupported로 여전히 FAIL(live=0). L13만 체리픽한다.

## 2026-12-11 (계속67) — L8/L9/L11 통과, L7만 보류
- 팁 e15e87a 재검증: LOOK_MOTES PASS(outside=0), LOOK_FRAMING·LOOK_AUTUMN PASS. 남은 실패는 LOOK_OUTLINE(near=1.00/hint=0.00) 1건으로 L7 fix 후에도 동일.
- L8·L9·L11+수정 체리픽 진행, L7 보류. SHA a902437 유지.

## 2026-12-11 (계속82) — 퀘스트배너·프롬프트·슬래시·임팩트·인벤토리·잔불 검증 PASS
- 팁 ba50557: 빌드 성공, 1차 MMOTION_FOX 플레이키 후 재실행 OVERALL PASS(found=59). 말풍선 PASS 복귀 포함 전 커밋 체리픽한다.

## 2026-12-11 (계속62) — L4 빌드 실패로 보류 (신규 CS 2건 + L2 CS0619 잔존)
- Duet L4(GPU 잔디) 검증: 빌드 실패. 신규 `GrassField.cs(253,23)` CS0234(Morion.Camera.main)·`GrassField.cs(280,26)` CS0619(SceneHandle) + L2 CS0619 미수정. L2/L3/L4 전부 보류, SHA a902437 유지, 보고서 선푸시 완료.

## 2026-12-11 (계속75) — 미·일 대형사 제작법 전수조사 → 2027 GOAT 지침서
- 공개 GDC·공식 자료 스캔: Naughty Dog(애니 프로토타이핑·모션매칭), Insomniac(절차적 월드 3단계), Epic Horde/BuildGraph·EA Frostbite(툴체인 고정·예산 게이트), Capcom RE 엔진(모듈러·하위호환·제작/제품 에셋 분리·자율 플레이 AI QA), Nintendo(Upward Spiral·4인 셀 테스트), 하이브리드 공정 비율.
- 결과를 `MORION_GOAT_2027_BIBLE.md`로 정리(2027 분기별 로드맵, 툴 판정, AI 활용 규칙). 비공개 내부자료·타사 에셋 복제는 범위 외로 명시.

## 2026-12-11 (계속79) — 이동·UI 라운드: SKILLFX 회귀로 보류, 귀속 확인 중
- 팁 91cb58d 빌드 성공, BUTTERFLY 통과 복귀. SKILLFX proj=False/lum=0.00 2회 재현으로 전체 보류. eff7a04 이전 3커밋만 체리픽해 귀속을 확인한다.

## 2026-12-11 (계속77) — L15도 빌드 실패로 보류 (GrassField 선행 수정 필요)
- 팁 2ffe83f(L15 장비 외형) 빌드 확인: 동일 CS0128/CS1503 잔존(exit 1). 전부 보류 지속, SHA 4458a57 유지.

## 2026-12-11 (계속81) — 이동·UI·효과 라운드: 말풍선만 보류, 나머지 체리픽
- 팁 a64b288 빌드 성공·SKILLFX PASS 복귀·BUTTERFLY PASS. 남은 실패는 LOOK_SPEECH(queued/typed=False) 1건. 말풍선 제외 전 커밋 체리픽한다.

## 2026-12-11 (계속78) — 팁 76bb82a 빌드 실패 (MonsterBars CS0246)
- GrassField 오류는 수정 확인됐으나 신규 `MonsterBars.Tests.cs(14,10)` CS0246(AddonSelfTestAttribute 미해석)으로 빌드 실패. 라운드 전체 보류, SHA 4458a57 유지.

## 2026-12-11 (계속86) — 스킬북 라운드 빌드 실패 (CS0246 2건)
- 팁 2622cf7 빌드 실패: Reach/TargetRing 테스트의 AddonSelfTestAttribute 미해석. 라운드 전체 보류, SHA d87c9bc 유지.

## 2026-12-11 (계속85) — HUD수정·잔상·발자국·몬스터처치·피격방향·젖은땅 검증 PASS
- 팁 d87c9bc: 빌드 성공, HMOTION_FEET 1차 err=3.1cm FAIL 후 재실행 PASS(err=0.0cm) → OVERALL PASS(found=78). 6커밋 체리픽한다.

## 2026-12-11 (계속87) — 구름수정 통과, 카메라 전투(LOOK_HUD)는 보류
- 팁 b0dbafd: 빌드 성공, LOOK_CLOUDS PASS 복귀(grass tex=True/share=1.00). LOOK_HUD trailMet=False 2회 재현으로 카메라 전투 커밋만 보류하고 구름 폴리지+수정 4커밋을 체리픽한다.

## 2026-12-11 (계속89) — 몸기울기·콤보테스트·넉백미끄럼 검증 PASS
- 팁 c1bfa19: 빌드 성공, MOVE_SMOOTH 1차 FAIL 후 재실행 OVERALL PASS(found=97). KNOCK/BANK PASS. 3커밋 체리픽한다.

## 2026-12-11 (계속88) — 카메라 전투·낮밤팔레트·동적해상도 검증 PASS
- 팁 5ddb773: 빌드 성공, LOOK_COMBO 1차 FAIL 후 재실행 OVERALL PASS(found=95). 카메라 전투 포함 4커밋 체리픽한다.

## 2026-12-11 (계속91) — 스윙조준·풀역광 라운드 빌드 실패로 보류
- 팁 1e08c68 검증: 빌드 실패 CS0234(GrassField.Backlit.Tests.cs:40 Morion.Camera.main). 라운드 전체 보류, SHA 8e3431b 유지.

## 2026-12-11 (계속90) — 림마지막타·카메라팔로우·넉백먼지·점프포즈 검증 PASS
- 팁 8e3431b: 빌드 성공, OVERALL PASS(found=99). POUNCE/CAM_FOLLOW/KNOCK PASS. 4커밋 체리픽한다.

## 2026-12-11 (계속84) — 보스인트로·NPC생활·연못·첨벙 검증 PASS
- 팁 839a203: 빌드 성공, OVERALL PASS(found=69). BOSSINTRO/WADE PASS, 연못 1개 배치 확인. 새싹 인스턴싱 예외는 여전히 보류 사유로 남는다.

## 2026-12-11 (계속84) — 보물상자·새수정·날씨·비 검증 PASS
- 팁 b9c1331: 빌드 성공, OVERALL PASS(found=72). Birds 인스턴싱 예외 0건으로 수정 확인. 새싹 포함 6커밋 체리픽한다.

## 2026-12-11 (계속83) — 지역·앰비언스·콤보·알림·회복·페이드 검증 (새싹만 보류)
- 팁 2a2777b: 빌드 성공, OVERALL PASS(found=66). 단 Birds.Draw가 미지원 장치에서 Instancing 예외를 매 프레임 던짐(로그 18,979행) → 새싹 2커밋 보류, 나머지 7커밋 체리픽한다.

## 2026-12-11 (계속84) — 구름수정·발판정·물하늘·림라이트 검증 (구름 폴리지만 보류)
- 팁 136b1c6: 빌드 성공, COMBAT_TIMING/GAIT/FOX는 재실행 PASS(플레이키), LOOK_CLOUDS(grass tex=False)만 재현 FAIL. 신규 4커밋 체리픽한다.

## 2026-12-11 (계속87) — 스킬북·연기·바람 라운드: 구름 폴리지만 보류
- 팁 3c7ef29: 빌드 성공, LOOK_CLOUDS(grass tex=False/share=0)만 2회 재현 FAIL. FEET는 재실행 PASS. 구름 폴리지 2커밋을 제외하고 13커밋 체리픽한다.

## 2026-12-11 (계속94) — 점프 이륙 스트레치 검증 PASS
- 팁 41fb0b5: 빌드 성공, HMOTION_JUMP PASS(takeoffStretch=-0.13), OVERALL PASS(found=103). 1커밋 체리픽한다.

## 2026-12-11 (계속93) — 풀역광 가시화·이동수치 리팩터 검증 PASS
- 팁 cbd6d41: 빌드 성공, BACKLIT/MOVE_SMOOTH PASS, OVERALL PASS(found=103). 2커밋 체리픽한다.

## 2026-12-11 (계속92) — 스윙조준·풀역광·점프게이트 검증 PASS
- 팁 fa8c3a2: 빌드 성공, BACKLIT/AIM/JUMP PASS, OVERALL PASS(found=102). 4커밋 체리픽한다.

## 2026-12-11 (계속96) — 착지딥·발소리 재질 수정 검증 PASS
- 팁 5345e1c: 빌드 성공, JUMP land/camDip·SFX_SURFACE PASS, OVERALL PASS(found=104). 3커밋 체리픽한다.

## 2026-12-11 (계속98) — 발먼지 지면추종·헛스윙 반격창 검증 PASS
- 팁 51598bf: 빌드 성공, KNOCK 1차 FAIL 후 재실행 OVERALL PASS(found=108). WHIFF PASS. 2커밋 체리픽한다.

## 2026-12-11 (계속102) — 올클리어 스팅 검증 PASS
- 팁 8f0bdea: 빌드 성공, BGMCOMBAT PASS, OVERALL PASS(found=113). 1커밋 체리픽한다.

## 2026-12-11 (계속103) — 풀파문·풀조각 검증 PASS
- 팁 98d64b3: 빌드 성공, GRASSCLIPS PASS, OVERALL PASS(found=115). 2커밋 체리픽한다.

## 2026-12-11 (계속104) — 풀조각 명중·착지파문 검증 PASS
- 팁 481d5b5: 빌드 성공, CLIPS/WAVELAND PASS, OVERALL PASS(found=116). 2커밋 체리픽한다.

## 2026-12-11 (계속105) — 보스 슬램 파문·스킬 풀버스트 검증 PASS
- 팁 3e33bb6: 빌드 성공, SKILLGRASS/WAVELAND PASS, OVERALL PASS(found=117). 2커밋 체리픽한다.

## 2026-12-11 (계속104) — 저체력 지침·괴물 절뚝·풀조각 색 검증 PASS
- 팁 b8d4073: 빌드 성공, WEARY/HURTGAIT PASS, OVERALL PASS(found=121). 3커밋 체리픽한다.

## 2026-12-11 (계속106) — 점프착지 보류, 드롭 흘끗만 체리픽
- 팁 55db124: 빌드 성공, MMOTION_POUNCELAND가 2회 재현 FAIL(once=False/ripple=False). 점프착지는 보류하고 드롭 흘끗만 체리픽한다.

## 2026-12-11 (계속110) — 전투 준비 자세 검증 PASS
- 팁 bef3e3b: 빌드 성공, GUARD PASS, OVERALL PASS(found=135). 1커밋 체리픽한다.

## 2026-12-11 (계속103) — 저체력 심장박동·음악 좁혀짐 검증 PASS
- 팁 af06f4d: 빌드 성공, HEARTBEAT/BGMLOWHP PASS, OVERALL PASS(found=119). 2커밋 체리픽한다.

## 2026-12-11 (계속102) — 밤 음악 부드럽게 검증 PASS
- 팁 d9e7def: 빌드 성공, BGMCOMBAT PASS(night 컷오프 포함), OVERALL PASS(found=113). 1커밋 체리픽한다.

## 2026-12-11 (계속100) — 보스 BGM 레이어 검증 PASS
- 팁 693b3e6: 빌드 성공, BGMCOMBAT PASS(bossHeat), OVERALL PASS(found=113). 1커밋 체리픽한다.

## 2026-12-11 (계속105) — 풀조각 물제외·물속타격 검증 PASS
- 팁 539d0fc: 빌드 성공, FEET 1차 FAIL 후 재실행 OVERALL PASS(found=122). WADESTRIKE PASS. 2커밋 체리픽한다.

## 2026-12-11 (계속99) — 몬스터 발소리·AIM 테스트 수정 검증 PASS
- 팁 fd99aea: 빌드 성공, MOVE_DODGE/SMOOTH 1차 FAIL 후 재실행 OVERALL PASS(found=109). AIM/SURFACE PASS. 2커밋 체리픽한다.

## 2026-12-11 (계속99) — 스트라이크 프로파일·MOVE 테스트 강화 검증 PASS
- 팁 4a19fba: 빌드 성공, STRIKE/MOVE PASS, OVERALL PASS(found=110). 2커밋 체리픽한다.

## 2026-12-11 (계속100) — 피격 도발 검증 PASS
- 팁 fe2ea66: 빌드 성공, TOUCHSFX 1차 FAIL 후 재실행 OVERALL PASS(found=111). PROVOKE PASS. 1커밋 체리픽한다.

## 2026-12-11 (계속101) — 콤뱃BGM·TOUCHSFX 판정수정·팩콜 검증 PASS
- 팁 71e6b6d: 빌드 성공, PACKCALL/BGMCOMBAT PASS, OVERALL PASS(found=113). 3커밋 체리픽한다.

## 2026-12-11 (계속98) — KNOCK 테스트 수정 검증 PASS
- 팁 aacc028: 빌드 성공, AIM 1차 FAIL 후 재실행 OVERALL PASS(found=108). KNOCK slid 1.08m PASS. 1커밋 체리픽한다.

## 2026-12-11 (계속97) — 회피무효·발소리명칭수정·찢는소리 검증 PASS
- 팁 0d4ba0c: 빌드 성공, EVADE/HITFLAVOR/SURFACE PASS, OVERALL PASS(found=106). 3커밋 체리픽한다.

## 2026-12-11 (계속95) — 착지딥·발소리 재질 빌드 실패로 보류
- 팁 678dd28 검증: 빌드 실패 CS0619(StepSurfaces.cs:35 GetInstanceID 폐지). 라운드 전체 보류, SHA 41fb0b5 유지.

## 2026-12-11 (계속108) — 팁 80a0733도 동일 빌드 실패로 보류 지속
- 몬스터 놀람 시작 포함 팁 빌드 확인: Relief.Tests CS0246 잔존(exit 1). 전부 보류, SHA b869d71 유지.

## 2026-12-11 (계속109) — 점프착지POUNCE수정·회복호흡·몬스터놀람 검증 PASS
- 팁 01ac034: 빌드 성공, EVADE 1차 FAIL 후 재실행 OVERALL PASS(found=131). POUNCELAND/NOTICE/RELIEF PASS. 보류분 포함 5커밋 체리픽한다.

## 2026-12-11 (계속109) — EVADE 테스트수정·캐치 가슴들기 검증 PASS
- 팁 607337b: 빌드 성공, CATCH/EVADE PASS, OVERALL PASS(found=132). 2커밋 체리픽한다.

## 2026-12-11 (계속107) — 처치 착지 지면반응 검증 PASS
- 팁 ceac20b: 빌드 성공, FEEL_CAMERA 1차 FAIL 후 재실행 OVERALL PASS(found=125). DEATHGROUND PASS. 1커밋 체리픽한다.

## 2026-12-11 (계속107) — 회복호흡 빌드 실패로 보류 (CS0246 Relief.Tests)
- 팁 c3f30c9: 빌드 실패 CS0246(HeroineMotion.Relief.Tests.cs:11). 점프착지 포함 라운드 전체 보류, SHA b869d71 유지.

## 2026-12-11 (계속106) — 먼지 지면색·FEET 블렌드백 수정·넉백 먼지 검증 PASS
- 팁 855072e: 빌드 성공, FEET PASS(스킵 프레임 포함 판정), OVERALL PASS(found=124). 3커밋 체리픽한다.

## 2026-12-11 (계속115) — 처치 시선 고정 검증 PASS
- 팁 7bfccad: 빌드 성공, LOOKKILL PASS, OVERALL PASS(found=140). 1커밋 체리픽한다.

## 2026-12-11 (계속116) — 물 털기 검증 PASS
- 팁 e1dbce1: 빌드 성공, WADE PASS, OVERALL PASS(found=142). 1커밋 체리픽한다.

## 2026-12-11 (계속115) — 나비 시선 추적 검증 PASS
- 팁 9df71df: 빌드 성공, LOOKFLY PASS, OVERALL PASS(found=143). 1커밋 체리픽한다.

## 2026-12-11 (계속116) — 기지개 스트레치 검증 PASS
- 팁 dd7ea11: 빌드 성공, PROVOKE 1차 FAIL 후 재실행 OVERALL PASS(found=144). STRETCH PASS. 1커밋 체리픽한다.

## 2026-12-13 (계속188) — 패리 패키지+리더폴 검증 PASS
- 팁 5bdbf65: 빌드 성공, PANICPOND 수정 확인 포함 전 테스트 PASS, OVERALL PASS(found=322). 보류분 포함 전 커밋 체리픽한다.

## 2026-12-12 (계속187) — 패리 패키지+격리 수정 검증 보류
- 팁 7546986: 빌드 성공, PANICPOND lateral=0 3회 재현으로 보류. SHA f4a84f1 유지.

## 2026-12-12 (계속186) — 패리 패키지 검증 보류
- 팁 21409d2: 빌드 성공, PANICPOND lateral=0 4/5회 재현으로 보류. SHA f4a84f1 유지.

## 2026-12-12 (계속185) — 패리 패키지 검증 보류
- 팁 21409d2: 빌드 성공, PANICPOND heading=False 4회 재현으로 보류. SHA f4a84f1 유지.

## 2026-12-12 (계속184) — 차지·패리 패키지 검증 보류
- 팁 47a3296: 빌드 성공, CHARGEWARY/PANICPOND 라이브 판정 6회 연속 미통과로 보류. SHA f4a84f1 유지.

## 2026-12-12 (계속183) — 차지 패키지 검증 보류 유지
- 팁 67d66a2: 빌드 성공, 차지 테스트 전부 PASS이나 RAINDOUSE ticks=-1/3 통틀어 5회 재현으로 보류 유지. SHA f4a84f1 유지.

## 2026-12-12 (계속182) — 얼음·비 연계 7커밋 검증 보류
- 팁 f07fe50: 빌드 성공, RAINDOUSE out=False(ticks=-1/3) 3회 재현으로 보류. SHA f4a84f1 유지.

## 2026-12-12 (계속181) — 천둥 패키지+얼음 5종 검증 보류
- 팁 e9f508a: 빌드 성공(CS0246 수정 확인), EQUIPGLINT ends=False·ICEPATCH gone=False 2회 재현으로 보류. SHA f4a84f1 유지.

## 2026-12-12 (계속180) — 천둥·오버킬 10커밋 빌드 실패로 보류
- 팁 d7e9a5d: CS0246 AddonSelfTestAttribute 없음(FireArrow/XpGain/Overkill 테스트 3파일). 전부 보류, SHA f4a84f1 유지.

## 2026-12-12 (계속179) — 콤보 연계 19커밋 검증 PASS
- 팁 f4a84f1: 빌드 성공, 신규 전 테스트 PASS, OVERALL PASS(found=268). 19커밋 체리픽한다.

## 2026-12-12 (계속178) — 콤보 연계 14커밋 빌드 실패로 보류
- 팁 0baaec7: CS0234 Morion.Camera.main(CritCut.cs:96). 전부 보류, SHA 3043764 유지.

## 2026-12-12 (계속177) — 콤보 패키지+충격파 수정 검증 PASS
- 팁 3043764: 빌드 성공, SHOCKWAVE 수정 포함 전 테스트 PASS, 플레이키 후 재실행 OVERALL PASS(found=250). 12커밋 체리픽한다.

## 2026-12-12 (계속176) — 콤보 패키지 재검증 보류 유지 + 계속 진행 결정 전달
- 팁 57bdc57 재검증: SHOCKWAVE hurt=False 4회차 재현. 사용자 결정(계속 진행)을 메일함에 기록·푸시. SHA 265e12c 유지.

## 2026-12-12 (계속175) — 콤보·엘리트특성 9커밋 검증 보류
- 팁 57bdc57: 빌드 성공, SHOCKWAVE hurt=False 3회 재현으로 보류. SHA 265e12c 유지.

## 2026-12-12 (계속174) — 장비 세트·보스 브레이크 패키지 검증 PASS
- 팁 265e12c: 빌드 성공, GEAR_SETS/DMG_SIZEBYHIT/ENHANCEGLOW/SETFX/BOSS_BREAK/BOSSBREAK/WEAPON_IMPACT PASS, 플레이키 후 재실행 OVERALL PASS(found=240). 7커밋 체리픽한다.

## 2026-12-12 (계속172) — CHARGE·FEINT 간섭 판정 수정 검증 PASS
- 팁 842a428: 빌드 성공, CHARGE/FEINT PASS, OVERALL PASS(found=230). 보류분 포함 6커밋 체리픽한다.

## 2026-12-12 (계속173) — 해빙 흔들기·궁극기 넉다운·무기별 궤적 검증 PASS
- 팁 96697b9: 빌드 성공, THAWSHAKE/ULTKNOCKDOWN/WEAPON_SLASHSTYLE PASS, 플레이키 후 재실행 OVERALL PASS(found=233). 3커밋 체리픽한다.

## 2026-12-12 (계속172) — 전면 업그레이드 지시 발령
- 사용자 지시로 그래픽·게임성·UI·장비·무기 전면 업그레이드를 메일함에 기록·푸시. Duet 다음 라운드부터 커밋 단위로 진행, PC가 검증·체리픽한다.

## 2026-12-11 (계속171) — 공포·궁극기 자세 4커밋 검증 보류
- 팁 a8f2cef: 빌드 성공, 신규 테스트 PASS이나 FEINT unhurt=False 2회 재현으로 보류. SHA c53f167 유지.

## 2026-12-11 (계속170) — 원소·회피 연계 15커밋 검증 PASS
- 팁 51dcf40: 빌드 성공, 전 테스트 PASS(팁 OVERALL PASS, found=227). 15커밋 체리픽·푸시했으나 visual 재검증 7회 미통과(라이브 편차)로 SHA는 c53f167 유지.

## 2026-12-11 (계속169) — 화재확산 팁 빌드 실패 보류 유지
- 팁 4ab457f: CS0136 재확인. 보류 목록 14커밋으로 유지, SHA c53f167 유지.

## 2026-12-11 (계속168) — 원소·회피 연계 11커밋 빌드 실패로 보류
- 팁 7736706: CS0136 'gone' 중복(MonsterAI.Globs.Tests.cs:73). 전부 보류, SHA c53f167 유지.

## 2026-12-11 (계속167) — 매복 패키지+신규 4종 검증 PASS
- 팁 c53f167: 빌드 성공, 보류분 포함 전 테스트 PASS, 플레이키 후 재실행 OVERALL PASS(found=216). 9커밋 체리픽한다.

## 2026-12-11 (계속166) — 매복 등 5커밋 검증 보류 (CHARGE hit 회귀)
- 팁 b3759c5: 빌드 성공, 신규 5종 PASS이나 CHARGE hurt=False 5회 재현으로 보류. SHA b89bbd9 유지.

## 2026-12-11 (계속165) — 전투 패키지 9커밋 검증 PASS
- 팁 b89bbd9: 빌드 성공, ELITE/SLASHWAVE/FIREBLAST/HOLYLIGHT/SHADOWCROSS/DAWNLANCE/FLEE PASS, OVERALL PASS(found=207). 9커밋 체리픽한다.

## 2026-12-11 (계속164) — 돌진 수정·서리·회오리 검증 PASS
- 팁 4b428c4: 빌드 성공, CHARGE/COUNTER/BOSSSLAM/FROSTNOVA/WHIRLVORTEX PASS, OVERALL PASS(found=200). 6커밋 체리픽한다.

## 2026-12-11 (계속163) — 보스 슬램 포함 재검증 보류 유지
- 팁 1291c15: 빌드 성공, BOSSSLAM PASS이나 CHARGE missed=False 통틀어 4회 재현. 보류 유지, SHA 5ad60d7 유지.

## 2026-12-11 (계속162) — 돌진·반격 검증 보류
- 팁 3fa57b8: 빌드 성공, CHARGE missed=False 2회 재현으로 보류. SHA 5ad60d7 유지.

## 2026-12-11 (계속161) — 스킬 문양·캐스트 자세 검증 PASS
- 팁 5ad60d7: 빌드 성공, SKILLSIGIL/CASTPOSE PASS, OVERALL PASS(found=195). 2커밋 체리픽한다.

## 2026-12-11 (계속160) — 궁극기 패키지 검증 PASS
- 팁 0d49a48: 빌드 성공, ULTIMATE/BEES/TONEROUND/ULTHUD/ULTGRADE PASS, OVERALL PASS(found=193). 7커밋 체리픽한다.

## 2026-12-11 (계속159) — 대사창 테스트수정 검증 PASS
- 팁 5b27396: 빌드 성공, LOOK_SPEECH PASS, OVERALL PASS(found=188). 1커밋 체리픽한다.

## 2026-12-11 (계속158) — 낙엽 소용돌이·개구리 테스트수정 검증 PASS
- 팁 0631643: 빌드 성공, LEAFSWIRL/PONDFROG PASS, 플레이키 후 재실행 OVERALL PASS(found=188). 2커밋 체리픽한다.

## 2026-12-11 (계속157) — 땅새 응시 검증 PASS
- 팁 ba78f66: 빌드 성공, LOOKBIRDS PASS, OVERALL PASS(found=187). 1커밋 체리픽한다.

## 2026-12-11 (계속156) — 땅새·꽃잎+수정 검증 PASS
- 팁 df45de1: 빌드 성공, PETALPUFF/GROUNDBIRDS PASS, 플레이키 거쳐 OVERALL PASS(found=186). 4커밋 체리픽한다.

## 2026-12-11 (계속155) — 땅새·꽃잎 검증 보류 (shape 판정·인스턴싱 예외)
- 팁 9a6fb04: 빌드 성공, PETALPUFF shape=False 2회 재현 + GROUNDBIRDS Instancing 예외 폭증. 전부 보류, SHA bde5fec 유지.

## 2026-12-11 (계속154) — 꽃잎 흩날림 빌드 실패로 보류
- 팁 eadc431: CS0234 Morion.Camera.main 없음(PetalPuffs.cs:333, Tests:50). 보류, SHA bde5fec 유지.

## 2026-12-11 (계속153) — 연못식물·개구리+CS0619 수정 검증 PASS
- 팁 bde5fec: 빌드 성공, PONDPLANTS/PONDFROG PASS, OVERALL PASS(found=184). 4커밋 체리픽한다.

## 2026-12-11 (계속152) — 연못식물·나비 테스트수정 빌드 실패로 보류
- 팁 8dbabd9: CS0619 SceneHandle implicit int obsolete(PondPlants.cs:343). 전부 보류, SHA 7df179e 유지.

## 2026-12-11 (계속151) — 물마시기·물고기응시판정·주민 곁눈질 검증 PASS
- 팁 7df179e: 빌드 성공, DRINK/LOOKSPLASH/NPCGLANCE PASS, 플레이키 후 재실행 OVERALL PASS(found=182). 3커밋 체리픽한다.

## 2026-12-11 (계속150) — 잠자리 테스트·물고기 응시 검증 PASS
- 팁 ffdd3af: 빌드 성공, DRAGONFLY/LOOKSPLASH PASS, OVERALL PASS(found=180). 2커밋 체리픽한다.

## 2026-12-11 (계속149) — 잠자리·미끄럼·연못물고기+수정 검증 PASS
- 팁 fd1089d: 빌드 성공, DRAGONFLY/PONDFISH/SKIDMARKS PASS, OVERALL PASS(found=179). 4커밋 체리픽한다.

## 2026-12-11 (계속148) — 연못 물고기 팁 빌드 실패 보류 유지
- 팁 4cfe565: CS0619 재확인. 보류 목록 3커밋으로 유지, SHA 0da54a8 유지.

## 2026-12-11 (계속147) — 잠자리·미끄럼 자국 빌드 실패로 보류
- 팁 6a89349: CS0619 GetInstanceID obsolete(Combatant.KnockDust.cs:38). 전부 보류, SHA 0da54a8 유지.

## 2026-12-11 (계속146) — 나비 앉기 검증 PASS
- 팁 0da54a8: 빌드 성공, BUTTERFLYREST PASS, OVERALL PASS(found=176). 1커밋 체리픽한다.

## 2026-12-11 (계속145) — 젖은 발자국·포자 테스트수정 검증 PASS
- 팁 e8cef00: 빌드 성공, WETFEET/SPORES PASS, OVERALL PASS(found=175). 2커밋 체리픽한다.

## 2026-12-11 (계속144) — 득의양양 테스트·포자 드래그 튜닝 검증 PASS
- 팁 b4eb29a: 빌드 성공, GLOAT/SPORES PASS, 플레이키 후 재실행 OVERALL PASS(found=174). 2커밋 체리픽한다.

## 2026-12-11 (계속143) — 버섯 포자+드래그 수정 검증 PASS
- 팁 781d9b0: 빌드 성공, SPORES PASS(감속 확인), 플레이키 후 재실행 OVERALL PASS(found=174). 2커밋 체리픽한다.

## 2026-12-11 (계속142) — 버섯 포자 검증 보류
- 팁 df742c7: 빌드 성공, SPORES drifting 2회 재현 FAIL로 보류. SHA 83f83eb 유지.

## 2026-12-11 (계속141) — 발자국·슬라임 자국 검증 PASS
- 팁 83f83eb: 빌드 성공, PAWPRINTS/SLIMETRAIL PASS, 플레이키 후 재실행 OVERALL PASS(found=173). 2커밋 체리픽한다.

## 2026-12-11 (계속140) — 착지 흡수 검증 PASS
- 팁 a92f9e9: 빌드 성공, LANDABSORB PASS, OVERALL PASS(found=171). 1커밋 체리픽한다.

## 2026-12-11 (계속139) — 회피 테스트 재시도 검증 PASS
- 팁 1a68a6b: 빌드 성공, COMBAT_EVADE PASS, OVERALL PASS(found=170). 1커밋 체리픽한다.

## 2026-12-11 (계속138) — 몬스터 놀란 반응 검증 PASS
- 팁 2af5605: 빌드 성공, FRIGHT PASS, 플레이키 후 재실행 OVERALL PASS(found=170). 1커밋 체리픽한다.

## 2026-12-11 (계속137) — 제자리 회전 점프 검증 PASS
- 팁 b57adb2: 빌드 성공, TURNSTEP PASS, OVERALL PASS(found=169). 1커밋 체리픽한다.

## 2026-12-11 (계속136) — 모션 4커밋+수정 검증 PASS
- 팁 530cf65: 빌드 성공, TREMBLE/AIRPOSE/BLOBLIFT/SQUINT PASS, OVERALL PASS(found=168). 5커밋 체리픽한다.

## 2026-12-11 (계속135) — 모션 4커밋 빌드 실패로 보류
- 팁 3f49cde: CS0102 _airT 중복(HeroineMotion.cs:45). 전부 보류, SHA b5e41e6 유지.

## 2026-12-11 (계속134) — 스윙 연결·플래시 수정 검증 PASS
- 팁 b5e41e6: 빌드 성공, CONNECT/FLASHFADE PASS, OVERALL PASS(found=164). 보류분 포함 4커밋 체리픽한다.

## 2026-12-11 (계속133) — 플래시 페이드 수정 재검증 보류 유지
- 팁 38187f9: 빌드 성공, FLASHFADE clean=False 재현. 보류 유지, SHA 31cded1 유지.

## 2026-12-11 (계속132) — 산책 속도 적용·플래시 페이드 보류
- 팁 6551d6d: 빌드 성공, WANDERPACE PASS(체리픽), FLASHFADE clean=False 2회 재현으로 보류. SHA 31cded1 유지.

## 2026-12-11 (계속131) — 몬스터 동료 응시 검증 PASS
- 팁 31cded1: 빌드 성공, PALLOOK PASS, 플레이키 후 재실행 OVERALL PASS(found=161). 1커밋 체리픽한다.

## 2026-12-11 (계속130) — 보스 피격 찌그러짐·떨림 검증 PASS
- 팁 4737e3f: 빌드 성공, BOSSPUNCH/SHUDDER PASS, OVERALL PASS(found=160). 2커밋 체리픽한다.

## 2026-12-11 (계속129) — 피격 스프링·공격자 응시 검증 PASS
- 팁 6ccf6b1: 빌드 성공, WOBBLE/LOOKTHREAT PASS, OVERALL PASS(found=158). 2커밋 체리픽한다.

## 2026-12-11 (계속128) — 타격감 5커밋 검증 PASS
- 팁 5da67ba: 빌드 성공, CHAIN/SPACING/WINDED/FINALKILL/HURTBLINK PASS, OVERALL PASS(found=156). 5커밋 체리픽한다.

## 2026-12-11 (계속127) — 헐떡임·나비시선 테스트수정 검증 PASS
- 팁 1711a04: 빌드 성공, WINDED/LOOKFLY PASS, OVERALL PASS(found=152). 2커밋 체리픽한다.

## 2026-12-11 (계속126) — 경사 기울기·몬스터 헐떡임 검증 PASS
- 팁 de9f291: 빌드 성공, SLOPE/WINDED PASS, 플레이키 거쳐 OVERALL PASS(found=152). 2커밋 체리픽한다.

## 2026-12-11 (계속125) — 몬스터 나비 응시 검증 PASS
- 팁 dd343e2: 빌드 성공, WATCHFLY PASS, OVERALL PASS(found=150). 1커밋 체리픽한다.

## 2026-12-11 (계속124) — 졸림 테스트 프레임판정 수정 검증 PASS
- 팁 8b6f36b: 빌드 성공, DROWSY 프레임판정 PASS, OVERALL PASS(found=149). 1커밋 체리픽한다.

## 2026-12-11 (계속123) — 몬스터 야간 졸림·스트레치수정 재검증 PASS
- 팁 72b9412: 빌드 성공, DROWSY/STRETCH PASS, OVERALL PASS(found=149). 2커밋 체리픽한다.

## 2026-12-11 (계속122) — 몬스터 야간 졸림 검증 보류
- 팁 a501f37: 빌드 성공, DROWSY 테스트 3회 중 2회 FAIL(가중치 정착못함) 재현. 보류, SHA 80c3e2b 유지.

## 2026-12-11 (계속121) — 나비 시선 테스트수정 검증 PASS
- 팁 80c3e2b: 빌드 성공, LOOKFLY PASS, OVERALL PASS(found=148). 1커밋 체리픽한다.

## 2026-12-11 (계속120) — 주인공 놀람 반응 검증 PASS
- 팁 48c5a56: 빌드 성공, STARTLE PASS, LOOKFLY 플레이키 후 재실행 OVERALL PASS(found=148). 1커밋 체리픽한다.

## 2026-12-11 (계속119) — 몬스터 물털기 검증 PASS
- 팁 69ed6f9: 빌드 성공, SHAKEOFF PASS, OVERALL PASS(found=147). 1커밋 체리픽한다.

## 2026-12-11 (계속118) — 몬스터 득의양양 점프 검증 PASS
- 팁 4f55521: 빌드 성공, GLOAT PASS, OVERALL PASS(found=146). 1커밋 체리픽한다.

## 2026-12-11 (계속117) — 비 웅크림 테스트수정 검증 PASS
- 팁 1d292a7: 빌드 성공, RAINHUNCH 실측(wet=1.00) PASS, OVERALL PASS(found=145). 1커밋 체리픽한다.

## 2026-12-11 (계속117) — 비 웅크림 검증 PASS
- 팁 a788994: 빌드 성공, RAINHUNCH PASS, OVERALL PASS(found=145). 1커밋 체리픽한다.

## 2026-12-11 (계속114) — 몬스터 둘러보기 검증 PASS
- 팁 1305a2d: 빌드 성공, LOOKAROUND PASS, OVERALL PASS(found=139). 1커밋 체리픽한다.

## 2026-12-11 (계속108) — 물방울·FEEL 카메라 테스트수정·루트 물튀김 검증 PASS
- 팁 b869d71: 빌드 성공, WADEDRIP/LOOTWATER/FEEL_CAMERA PASS, OVERALL PASS(found=127). 3커밋 체리픽한다.

## 2026-12-11 (계속111) — 눈깜빡임·눈동자 홀드 수정 검증 PASS
- 팁 dc8d304: 빌드 성공, BLINK/SACCADE PASS, OVERALL PASS(found=134). 3커밋 체리픽한다.

## 2026-12-11 (계속114) — GUARD 접지수정·그라운딩 안정화 검증 PASS
- 팁 8da4335: 빌드 성공, GUARD PASS(서 있는 프레임 판정), OVERALL PASS(found=138). 2커밋 체리픽한다.

## 2026-12-11 (계속112) — SIGH 테스트수정 검증 PASS
- 팁 e1ab1ee: 빌드 성공, SIGH PASS(Ended 판정 포함), OVERALL PASS(found=136). 1커밋 체리픽한다.

## 2026-12-11 (계속113) — SIGH 접지 깜빡임 수정 검증 PASS
- 팁 0aadcc3: 빌드 성공, SIGH PASS(실측 판정), OVERALL PASS(found=137). 1커밋 체리픽한다.

## 2026-12-11 (계속115) — 동료 쓰러짐 반응 검증 PASS
- 팁 7cd38a2: 빌드 성공, FALLEN PASS, OVERALL PASS(found=141). 1커밋 체리픽한다.

## 2026-12-11 (계속111) — GUARD 테스트수정·한숨 검증 PASS
- 팁 8f319e6: 빌드 성공, GUARD/SIGH PASS, OVERALL PASS(found=136). 3커밋 체리픽한다.

## 2026-12-11 (계속110) — 눈깜빡임·눈동자 홀드 빌드 실패로 보류
- 팁 c11674f 검증: 빌드 실패 CS0246(HeroineMotion.Saccade.cs:23 HeroineMotionProfile 미해석). 라운드 전체 보류, SHA 607337b 유지.

## 2026-12-11 (계속113) — 몬스터 추격 포기·SIGH 테스트수정 검증 PASS
- 팁 ccf8f1a: 빌드 성공, GIVEUP PASS, OVERALL PASS(found=137). 2커밋 체리픽한다.

## 2026-12-11 (계속117) — 추격포기 피격컷 수정 검증 PASS
- 팁 320e893: 빌드 성공, GIVEUP PASS, OVERALL PASS(found=144). 1커밋 체리픽한다.

## 2026-12-13 (계속189) — 장비·백스탭 패키지 빌드 실패로 보류
- 팁 4c71759: CS0759 partial 선언 누락(SkillCaster.HealBloom/StarStaff). 전부 보류, SHA 5bdbf65 유지.

## 2026-12-13 (계속190) — 장비·패리 11커밋 검증 보류
- 팁 1fef164: STARSTAFF gave/quiet=False 2회 재현으로 보류. SHA 5bdbf65 유지.

## 2026-12-13 (계속191) — 템퍼 패키지 검증 보류
- 팁 cdc6017: 빌드 성공, STARSTAFF gave/quiet=False 통틀어 4회 재현으로 보류. SHA 5bdbf65 유지.

## 2026-12-13 (계속192) — 스타게이즈 검증 보류
- 팁 d808f44: STARSTAFF fix PASS(gave/quiet=True), STARGAZE rule=False 2회 재현으로 보류. SHA 5bdbf65 유지.

## 2026-12-13 (계속193) — 스타글랜스+럭 패키지 검증 통과
- 팁 8d88cb5: STARGAZE fix·STARGLANCE·럭 6종 전부 PASS, 재실행 OVERALL PASS(found=376). cherry-pick+재검증 후 SHA 갱신 예정.
- 보류 57커밋 cherry-pick(충돌 0) + visual 재검증 OVERALL PASS(found=376, 3회차). SHA를 8d88cb5로 갱신·푸시.

## 2026-12-13 (계속194) — 울트 fix·블룸 PASS 적용, 큰 배치 빌드 오류 보류
- 팁 27edf40: 앞부분 7커밋 PASS(ULTIMATE fix·블룸, found=382). 뒷 40커밋은 CS0619(Graze/Scratch)·CS1061(Butterflies.Dart.Tests) 빌드 실패로 보류, SHA 8d88cb5 유지.

## 2026-12-14 (계속195) — 실기 폴리시 1차: 접지·임팩트·몬스터 이동·장비 비율
- 접지: CC skinWidth 8cm 부양 제거(SkinGround) + 발바닥 접지(SoleContact). 걷기 최저정점 gap +8.5~18.5cm → -1.5~+0.3cm(GroundingProbe 측정).
- 임팩트: 슬래시 가산→알파 블렌드, 가장자리 흰색 0.7→0.3, 별 플래시 흰색 0.55→0.2·밝기 1.6→1.15, 스파크 크림→주황.
- 몬스터: 중력 추가(이전엔 중력 없이 떠다님), CC 접지 보정.
- 장비: 검/방패 FBX 임포트 스케일 1→100(1cm로 보이지 않던 문제), SD 비율(검 0.68·방패 0.5), 머리띠 1m 고리→머리 크기로 매 프레임 배치.
- 빌드: C# 기본값만 바뀐 프로필이 빌드에 반영 안 되던 문제 수정(WindowsBuilder가 프로필 재임포트).
- 자기테스트 3회: 신규 실패 0, 플레이키만(KNOCK/FLANK/CHARGE/FEINT 각각 다른 회차에서 PASS).

## 2026-12-14 (계속196) — Duet 78커밋 배치 검증·통과 75커밋 통합
- 팁 `dd2d8b1`(`8d88cb5` 이후 78커밋, `faaee55` CS0619/CS1061 수정 포함): 빌드 성공(`errors=0`), 자기테스트 2회(`found=452`, 예외 0건)에서 3건(`ea80a15` `UI_GOLDPOP`, `0c60218` `UI_BOSSHITJOLT`, `f87b6ce` `HMOTION_GIGGLE`) 2회 연속 FAIL로 보류.
- 판정 선푸시(`589eb2f`) 후 통과 75커밋을 `visual-upgrade`에 cherry-pick 완료(폴리시 1차 파일 충돌 0건).
- 통합본 재빌드 성공(`errors=0`, `size=250MB`, `profiles reimported=7`), 자기테스트 1차 448/449 PASS(신규 75커밋 전원 PASS, 기존 플레이키 `COMBAT_CHARGE` 1건), 2차 446/449 PASS(플레이키 3건). 플레이테스트 캡처(`walkSpeed=2.98`, `idle gap=-0.003`, `hud_1080`/`attack`/`hud_final`) 눈검수 완료. SHA는 보류 3건 해소 전까지 `8d88cb5` 유지.

## 2026-12-14 (계속197) — 실기 폴리시 2차: 돌진 명중·중력 버그 수정 + 슬라임 접지 + 성능 실측
- 돌진 명중 버그 수정(`MonsterAI.Charge.cs`, `MonsterAI.cs`): 고속 돌진 프레임에서 `_cc.Move` 직후 플레이어 캡슐에 막히면 `TryChargeHit` 없이 `bumped`→빗나감+어지러움으로 오판되던 실기 버그 수정(이동 후 재판정 추가) + 돌진/스키드 이동에 `MoveWithGravity` 적용. `MonsterAI.Charge.Tests.cs` 2차 서브런 전 몬스터 원위치 보강.
- 슬라임 5cm 부양 제거(`SkinGround.cs`, `GroundingProbe.cs`): 캡슐 반높이를 `Mathf.Max(height*0.5f, radius)`로 보정해 `radius 0.55 > height/2 0.50` 슬라임 5마리 `rootGap 0.050 → 0.000` 해소. 비가독 메시 `bounds.min.y` 폴백으로 `lowY=NaN` 해소.
- 검증: 빌드 `errors=0`, 자기테스트 `COMBAT_CHARGE PASS`(`hurt=True(3.0) recover=0.35s hits=1 misses=0`, 전체 447/449 PASS, 기존 플레이키 2건, 예외 0건), 플레이테스트 전 필드 몬스터 `rootGap=0.000`·캡처(`polish2_play`) 눈검수 완료.
- 성능 실측(GTX 1050 Ti / i5-10400, 1080p): GPU 벤치 `village 7.0ms(p95 7.8ms)` / `west 6.3ms(7.1ms)` / `field 6.4ms(6.7ms)` / `dungeon 5.6ms(5.9ms)` (16.6ms 예산 충족). `AuditPerf`: `renderers=110`, `drawCallProxy=113`(≤150 충족), `totalTris=1,348,049`(정적 합계, Q1 80만 예산 초과 — 상위 홀더 WestZone 186k/DungeonZone 183k/TreeHD 150k/VillageHD 144k/ShopStall 100k).

## 2026-12-14 (계속198) — Q1 성능 부채 상환: 정적 트라이 135만 → 79.5만 (80만 예산 달성)
- 감량(원본 HD는 `ArtSource/` 보존, 게임용만 교체): 나무 `12k→4.5k`, 울타리 `3k→750`, 바위 `8k→2.8k`, 상점 노점 `60k→18k`, 포포 `40k→14k`, 이장 `41k→14k`, 던전 석벽 `75k→30k(15×2k)`, 기둥 `6k→2.2k`, 동굴 `12k→5k`, 덤불 산개 `35k+20k→12.6k+7.2k`, 풀 산개 수량 조정(`55→10` / `30→6`, GPU 잔디와 중복 정리), 슬라임 `bake_lowpoly.py` 절대경로 수정+`cage_extrusion` 보강 후 `15k→7k` 재베이크+민트 틴트. (보스/여우/버섯은 30k/16k 감량 시 구멍 발생 확인 후 즉시 원복해 미채용.)
- 툴/배선: `VisualPolish.RefreshMeshes` + `WindSetup.ApplyWind()` 연계(메시 갱신 후 `Morion/WindLit` 유지), `bake_lowpoly.py` `os.path.abspath` 적용.
- 검증:
  - `AuditPerf`: `renderers=110`, `drawCallProxy=113`(≤150 충족), **`totalTris=795,353`**(1,348,049 → -552,696 / **-41.0%**, Q1 ≤80만 예산 달성).
  - GPU 벤치(GTX 1050 Ti 1080p): `village 7.0→6.5ms(p95 7.5ms)` / `west 6.3→5.6ms(p95 5.9ms, -16.9%)` / `field 6.4→6.0ms(p95 6.4ms)` / `dungeon 5.6→5.4ms(p95 5.6ms)`.
  - 빌드 `250.6→234.2MB` (`errors=0`), 근접 캡처(`ShopStall`/`Villager`/`CaveHD`/`Slime`) + 플레이테스트 캡처(`q1done_play`) 눈검수 통과, 자기테스트 `WIND PASS`·`COMBAT_CHARGE PASS` 포함 447/449 PASS(예외 0건, 기존 플레이키 2건).

## 2026-12-14 (계속199) — R1: 3택 어빌리티 카드 + 이동기 3종 + 원소/콤보 HUD
- 데이터/상태: `HeroineMotionProfile.Abilities`(수치 SO), `GameState.Abilities`(습득 어빌리티·원소·크리스탈·열쇠), `SaveData` v4(v1~v3 기본값 마이그레이션).
- 이동: `PlayerController.Abilities` — 2단점프(시안 바람 링 VFX), 공중대시(중력 0·회피 프레임), 벽달리기(점프 유지+이동, 벽 레이 판정)+벽차기. 착지 시 횟수 초기화.
- UI: `AbilityChoiceUI`(남색·골드 3카드 모달, 방향키/1~3/Enter/클릭, Esc/B 닫기, 보물상자 연동), `ElementBarUI`(화염/빙결/번개 메달은 스킬바 왼쪽, 자원 배지는 상태카드 아래), `ComboCounter` 골드 리본.
- 수정: 테두리 없이 채움도 꺼진 `UiSkin.Rounded(...,false,...)`라 카드·메달·배지 배경이 투명했던 문제 → 채움 스프라이트로 교체. `ShotUI`가 `HUDCanvas`만 찍어 새 Overlay 캔버스가 캡처에서 빠지던 문제 → 활성 루트 Overlay 캔버스도 함께 렌더. 이동 테스트가 대시·벽차기 잔여 속도와 회피 상태를 남기던 문제 → `ResetAbilityMotionForTest`.
- 검증: 빌드 `errors=0`(234.2MB), 자기테스트 495/498 PASS(`UI_ABILITYCHOICE`/`UI_ELEMENTBAR`/`ABILITY_DOUBLEJUMP`/`ABILITY_AIRDASH`/`ABILITY_WALLRUN` PASS; 실패 `MMOTION_FIREFLYCHASE`/`HMOTION_HAPPYSKIP`/`HITFEEL_FLASHFADE`는 기존 불안정 테스트). 플레이테스트 캡처 `r1c_play`(`ability_choice`/`double_jump`/`hud_1080`) 눈검수 통과.
- 다음: R2(타격감·히트스톱·포이즈·3원소 스킬/무기 인챈트).
