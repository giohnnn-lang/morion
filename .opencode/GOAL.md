# GOAL

- 제목: MORION 직업 전환 시스템 (검사/마법사)
- 목표 문장: 검사와 마법사로 전환할 수 있고, 직업별 스탯·스킬 세트·데미지 보정이 실제 전투와 HUD에 반영되며 저장/로드 후에도 직업이 유지되는 상태를 만든다.
- 상태: `COMPLETED`
- 시작: 2026-12-10

## 완료 기준 (검증 가능)
- [x] `JobData` 에셋이 `Assets/Morion/Resources/MorionJobs/`에 2종 생성되고 런타임 Resources 로드 개수 = 2
- [x] Tab 입력으로 직업 전환되며, 전환 시 현재 HP/MP 비율이 새 직업 상한에 맞게 유지됨
- [x] 직업별 허용 스킬이 다르고, 허용되지 않은 스킬은 MP/쿨다운을 소모하지 않고 거부됨
- [x] 직업 보정(근접/마법/힐/방벽 배율, MP 비용, 쿨다운, 기본공격)이 스킬·기본공격 계산에 적용됨
- [x] HUD에 현재 직업이 표시됨
- [x] SaveData에 `JobId`가 저장되고 로드 후 복원됨 (기존 저장 호환)
- [x] Unity Windows 빌드 성공 + `-morionSelfTest`에서 `JOBS ... PASS` 포함 `OVERALL PASS`

## 체크리스트
- [x] JobData/JobDefinitions 데이터 모델
- [x] GameState/SaveSystem 직업·저장 연동
- [x] SkillCaster/PlayerController/HUD 반영
- [x] JobSetup 에디터 통합 및 씬 저장
- [x] Unity 재빌드 + 헤드리스 자기테스트
- [x] 문서 갱신 및 로컬 커밋

## 증거
- JobSetup (숨김): `[JOBS] scene saved with Jobs=2` (unity_job_setup.log)
- 빌드 (숨김): `[BUILD] result=Succeeded size=356565435 errors=0` → `MORION/Builds/MORION.exe`
- 자기테스트 (헤드리스): `JOBS assets=2 defsOk=True switchMage=True fracOk=True mageSave=True back=True mageMP=110 PASS`, `OVERALL PASS`, exit 0 (morion_selftest_jobs.log)

## 차단 요소
- 없음 (URP 전환과 리메시/LOD 최적화는 이 목표 완료 후 후속 단계)

## 완료 이력
- (이전 목표 없음 — `/goal` 커맨드 최초 생성 후 첫 목표)

---

# GOAL 2

- 제목: URP 전환 + 대용량 메쉬 리메시 최적화
- 목표 문장: Built-in RP에서 URP로 전환해 핑크 머티리얼 없이 정상 렌더링하고, 주인공/보스 등 대형 메쉬를 디시메이션한 게임용 메쉬로 대체해 빌드 크기와 렌더 부하를 줄인다 (원본 에셋은 보관).
- 상태: `COMPLETED`
- 시작: 2026-12-10

## 완료 기준 (검증 가능)
- [x] `com.unity.render-pipelines.universal` 패키지 resolve 성공, GraphicsSettings에 URP 파이프라인 자산 할당
- [x] 씬 머티리얼이 URP Lit로 변환되고 미리보기 렌더에서 핑크 머티리얼이 없음
- [x] 주인공(196만 tris)·보스(98만 tris) 등 대형 메쉬가 디시메이션 게임용 메쉬(약 8만 이하)로 씬에서 교체됨 (원본 FBX 보존)
- [x] Unity Windows 빌드 성공 + `-morionSelfTest` `OVERALL PASS` 유지
- [x] 빌드 크기/메쉬 트라이 수가 문서에 기록됨

## 증거 (GOAL 2)
- URP: `[URP] materials converted=23`, Preview_urp.png에서 핑크 없이 정상 렌더 (첫 렌더 셰이더 워밍업 필요 — 스크린샷 전 3회 웜업 렌더로 해결)
- 디시메이션: 주인공 1,967,006 tris → 78,032 tris, 보스 979,968 → 73,368 tris (원본 FBX 보존, 게임용은 `Art/Decimated/`). Preview_decimated.png 검수 — 실루엣 유지, 머리카락 이음부에 텍스처 번짐 자국 소량 (게임 거리 확인 필요)
- 빌드: 356MB → 236MB, `result=Succeeded errors=0`. 자기테스트 `OVERALL PASS` (morion_selftest_urp.log)

---

# GOAL 3

- 제목: 데이터 기반 장비·인벤토리·드롭 시스템
- 목표 문장: 아이템 1종(견습생 목검)·무조건 자동장착 구조를, SO 아이템 카탈로그 + 슬롯별 장비 + 몬스터별 드롭 테이블 + 인벤토리 UI(I키, 비교·장착·판매) + 세이브 v2(구버전 마이그레이션)로 교체해 "보상 → 장비 변경" 순환을 완성한다.
- 상태: `COMPLETED`
- 시작: 2026-12-10

## 완료 기준 (검증 가능)
- [x] 아이템 12종 SO 에셋(Resources/MorionItems), 슬롯 5종(무기·방패·머리·몸·장신구), 레벨 제한·판매가 포함
- [x] 몬스터 4종(슬라임·여우·버섯·보스) MonsterData에 드롭 테이블, 기존 "40% 목검 자동장착" 제거
- [x] 장착 규칙: 빈 슬롯만 자동장착, 그 외는 인벤토리 + "더 좋음" 안내, 레벨 미달 장착 거부, 교체 시 이전 장비는 인벤토리로
- [x] 인벤토리 UI: I키 열기, 위/아래 선택, Enter 장착, X 판매, 선택 아이템과 현재 장비 스탯 비교 표시, 열려 있는 동안 이동·공격 입력 차단
- [x] 세이브 v2(슬롯별 장비·인벤토리) 왕복 + v1 세이브 마이그레이션
- [x] 방패 HD 표시가 방패 슬롯 장착 여부를 따름 (외형 변경)
- [x] 자기테스트에 ITEMS/EQUIP/LOOT/SAVE2/MIGRATE 항목 추가, 빌드 + `OVERALL PASS`, 인벤토리 UI 캡처

## 증거 (GOAL 3)
- ItemSetup (숨김): `[ITEMS] items=12 lootTables=4 questReward=iron_longsword chest=leaf_circlet ui=True`
- 인벤토리 UI 캡처: `MORION/Preview_inventory.png` (장착 5슬롯, 가방, ▲더 좋음, Lv 미달 빨간 표시, 스탯 비교)
- 빌드 `result=Succeeded errors=0` (180MB). 자기테스트 exit 0, `OVERALL PASS`: ITEMS / EQUIP / LOOT(시드 5000회 20%→0.199) / SAVE2 / MIGRATE(v1) / KILL_LOOT(실제 씬에서 보스 처치→망토 100% 드롭, 시작 장비·방패 HD 표시)
- 자기테스트는 별도 세이브 파일(`morion_selftest_save.json`) 사용 — 플레이어 세이브를 덮어쓰지 않음
- 남은 확인: 실제 게임 창에서 I키 조작은 눈으로 아직 미확인

---

# GOAL 4

- 제목: 마을 상점 + 드롭 연출 ("골드 → 장비" 순환 완성)
- 목표 문장: 몬스터·퀘스트로 모은 골드를 쓸 곳이 없던 문제를, 마을 상점(ShopData SO, HD 노점 + 상인, 아이콘 구매 창)과 처치 시 드롭 아이템이 빛기둥과 함께 떠올라 주인공에게 날아드는 연출로 해결한다.
- 상태: `COMPLETED`
- 시작: 2026-12-10

## 완료 기준 (검증 가능)
- [x] ShopData SO(상품 8종·가격·품질), 상인 노점 HD 모델(Tripo) 마을 배치, E로 상점 열기
- [x] 구매 규칙: 골드 부족 거부, 빈 슬롯이면 바로 장착, 가방이 가득 차면 거부(자동판매 없음)
- [x] 상점 창: 아이콘·가격(부족 시 빨강)·▲더 좋음·스탯 비교, 열린 동안 이동·공격·스킬 입력 차단
- [x] 드롭 연출: 희귀도 색 빛기둥 + 아이콘 팝업 → 주인공에게 흡수, 끝나면 정리
- [x] 자기테스트 SHOP/LOOTFX 추가, 빌드 + OVERALL PASS, 캡처(노점·상점 창·빛기둥)

## 증거 (GOAL 4)
- 노점: Tripo HD v3.5 detailed(4,993,628 tris) → Blender `Tools/decimate_fbx.py` 60,000 tris, 원본은 ArtSource/TripoShop(git 제외). (6.5, -3.5) 배치, 높이 3.2m, 카운터가 쿼터뷰 카메라 쪽.
- 캡처: Preview_shop_stall.png / _close / _front, Preview_shop_ui.png(8종·가격·▲·스탯 비교), Preview_loot_beam.png(망토 보라·달빛검 파랑 빛기둥)
- 1차 배치에서 나무와 겹침 → 위치 이동. 캡처에서 빛기둥이 흐림 → 밝기 1.7배·폭 확대.
- 빌드 `result=Succeeded errors=0` 195MB, 자기테스트 exit 0: SHOP(골드 부족 거부·구매 즉시 장착·가방 가득 거부·상품 8·입력 차단) / LOOTFX(생성→흡수→정리) PASS, 20항목 OVERALL PASS
- 남은 확인: 실제 게임 창에서 E로 상점 열기·구매 조작은 눈으로 아직 미확인

---

# GOAL 5

- 제목: 필드 완성 + 몬스터 사망/리스폰 연출
- 목표 문장: 몬스터 사망·리스폰 연출과 실제 위치 불일치 버그(B-009/B-010)를 해결하고, 필드 소품(나무·바위·상자·울타리·풀·덤불)을 HD 모델로 교체해 탐험 구역을 완성한다.
- 상태: `COMPLETED`
- 시작: 2026-12-10

## 증거 (GOAL 5, 소급 기록)
- MORION_PROGRESS.md 계속14~19 참조. 사망/리스폰(8프레임 캡처), HD 나무 18그루, 바위 10개(A-020), 보물상자(A-021, 뚜껑 분리), 이장(A-022), 풀·덤불 산개(A-023/A-024), 울타리(A-025), 땅/길 색+스케일 수정, 포포(A-026), 히로인 모션 8종(A-003 확장) 완료.
- 각 단계 Windows 빌드 성공 + `-morionSelfTest` OVERALL PASS, 커밋 d52fd0a / c0c6a50 / 7286c21 / 95ec125 / 5bdcd0e.

---

# GOAL 6

- 제목: 완성 마감 — 사망 흐름·NPC 대기·던전 HD·성능 점검 (자율 계속 제작)
- 목표 문장: 사용자 지시대로 묻지 않고 자동으로 계속 제작해, 플레이어 사망→리스폰 흐름, NPC 대기 모션, 던전 아레나 HD 교체, 성능 예산 점검까지 검증 가능한 상태로 마감한다.
- 상태: `COMPLETED`
- 시작: 2026-12-10
- 완료 기준:
  - [x] 플레이어 사망 시 쓰러짐 → 스폰 지점 리스폰(HP 전부 회복, 골드 10% 차감), IsDead 해제. 자기테스트 PLAYERDEATH PASS
  - [x] 이장·포포 대기 모션(미세 호흡 bob) 적용, VISUAL_ALIGN/SHOP PASS 유지
  - [x] 성능 감사 수치 기록(렌더러 수·총 트라이 추정) 및 예산(드로우콜 ≤150, 동시 트라이 ≤80만) 초과 시 감량 조치
  - [x] 던전 아레나 벽·기둥·횃불을 HD 모델로 교체(프리미티브 벽 제거), 캡처 검수
  - [x] 각 단계 Unity 빌드 성공 + 자기테스트 OVERALL PASS + 로컬 커밋
- 차단 요소:
  - 없음. (결제·계정·삭제 등 승인 필요 작업 없음. Tripo 사용량은 plan 한도 내 소량씩 사용)
  - 동굴 입구 HD는 다운로드 서명(URL) 전사 오류로 이번 패스에서 제외 — 프리미티브 아치 유지, 후속 작업으로 이관.

## 증거 (GOAL 6)
- 사망→리스폰: `PLAYERDEATH died=True respawned=True in 2.00s atSpawn=True gold 200->180 animCleared=True PASS` (morion_selftest_respawn.log), 커밋 ebad870
- NPC 대기: `NPCIDLE vilRange=0.026 popoRange=0.047 PASS`, VISUAL_ALIGN PASS 유지, 커밋 47b74be
- 성능 감사(`FieldSetup.AuditPerf`, unity_perf_audit*.log): 렌더러 110→98, 드로우콜 프록시 113→101(≤150), 총 트라이 1,675,838→1,084,966(감량)→던전 HD 적용 후 1,189,967. 감량: 검 294,872→8k, 방패 299,170→8k, 나무 25k→12k×18, 바위 15k→8k×10. 빌드 252MB→228MB, 커밋 bef2926
- 던전 HD: 벽 병합 메쉬(15세그먼트, 74,985 tris, 단일 드로우콜), 기둥 6k×4, 횃불 3k×3. 프리미티브는 렌더러만 끄고 충돌체 유지. Preview_dungeon_hd*.png 검수. 빌드 239MB, BOSS/KILL_LOOT PASS, 커밋 본 커밋
- 자기테스트 최종: 23항목 OVERALL PASS (morion_selftest_dungeonhd.log)

---

# GOAL 7

- 제목: 남은 백로그 마감 (동굴 HD·집 감량·시전/콤보 모션·효과음)
- 목표 문장: GOAL 6에서 이관된 동굴 입구 HD, 집 메쉬 추가 감량, 히로인 시전/콤보2 모션, 절차적 효과음을 검증 가능한 상태로 완료한다.
- 상태: `COMPLETED`
- 시작: 2026-12-10
- 완료 기준:
  - [x] 동굴 입구 HD 모델 배치(프리미티브 아치 렌더러 끔), 캡처 검수 (A-030)
  - [x] 집 메쉬 감량 시도: 6만→3만(30k) 디시메이션에서 지붕/벽 구멍 발생 확인 → 6만으로 복원 확정 (Preview_lod_House_after.png로 정상 확인, HeroineParts 재실행으로 파츠 복원)
  - [x] 히로인 시전(cast)·콤보2 모션 배선 및 ANIM 테스트 확장 PASS (A-003 10종)
  - [x] 절차적 SFX(타격/픽업/레벨업 등) 재생 경로 + 테스트 PASS
  - [x] 각 단계 빌드 + 자기테스트 OVERALL PASS + 커밋
- 차단 요소:
  - 없음. (동굴 다운로드 서명 URL은 재발급 직후 다운로드로 해결)

## 증거 (GOAL 7)
- 동굴: 커밋 5a8d64e, Preview_cave_hd.png
- 시전/콤보2: 커밋 f31fc96, `ANIM ... cast=y/y atk2=y/y PASS`
- SFX: `SFX clips=7 peaksOk=True PASS`, 24항목 OVERALL PASS (morion_selftest_sfx2.log), 빌드 243MB
- 집 30k 시도/복원: unity_lod_import2/3.log (House 29998→59998), Preview_lod_House_after.png

---

# GOAL 8

- 제목: 마감 다듬기 — 일시정지 메뉴·집 45k·WebGL 검증
- 목표 문장: Esc 일시정지 메뉴(계속/저장/종료)를 완성하고, 집 메쉬 45k 중간 감량을 캡처로 검증하며, WebGL 빌드가 성공하는지 확인한다.
- 상태: `COMPLETED`
- 시작: 2026-12-11
- 완료 기준:
  - [x] Esc로 일시정지 열기/닫기 (timeScale 0/1, MenuState 등록, 입력 차단), 자기테스트 PAUSE PASS
  - [x] 집 45k 감량: 48,030 tris 달성, 이음부 보호로 캡처에서 구멍 없음 확인 (30k는 구멍 발생으로 폐기 확정)
  - [x] WebGL 빌드 성공 (BuildsWebGL/)
  - [x] Windows 빌드 + 자기테스트 OVERALL PASS + 커밋
- 차단 요소:
  - 없음.

## 증거 (GOAL 8)
- 일시정지: `PAUSE open=True close=True PASS` (morion_selftest_pause.log) + Preview_pause.png, 커밋 1981f72
- 집 48k: unity_lod_import45.log (House 770010→48030), Preview_lod_House_after.png 온전 확인, 커밋 f6d9b8a
- WebGL: `[BUILD-WEBGL] result=Succeeded size=117738588 errors=0` (unity_build_webgl2.log), BuildsWebGL/index.html + data.gz 74MB + wasm.gz 9.2MB 확인
- Windows 최종: 빌드 242MB, 자기테스트 25항목 OVERALL PASS

---

# GOAL 9

- 제목: 배경음악·볼륨·미니맵
- 목표 문장: 절차 합성 BGM 루프를 재생하고 일시정지 메뉴에서 볼륨을 조절할 수 있게 하며, 플레이어를 따라다니는 미니맵을 HUD에 표시한다.
- 상태: `COMPLETED`
- 시작: 2026-12-11
- 완료 기준:
  - [x] BGM 클립 생성(16초 루프, 코드 합성) + 게임 시작 시 재생, 자기테스트 BGM PASS
  - [x] 일시정지 메뉴 볼륨 슬라이더 → AudioListener 볼륨 즉시 반영 + 저장(PlayerPrefs), PAUSE 테스트 확장 PASS
  - [x] 미니맵: 탑다운 카메라가 플레이어를 추적하고 HUD에 렌더텍스처 표시, 자기테스트 MINIMAP PASS, 캡처 검수
  - [x] Windows 빌드 + 자기테스트 OVERALL PASS + 커밋

## 증거 (GOAL 9)
- BGM: `BGM len=16.0 loop=True PASS`, PAUSE 볼륨 검증 PASS (morion_selftest_bgm.log), 커밋 0d5ab4c
- 미니맵: `MINIMAP wired=True follows=True PASS` (morion_selftest_minimap.log), Preview_minimap_hud.png (북쪽 위·동쪽 오른쪽 확인), 빌드 242MB, 27항목 OVERALL PASS

---

# GOAL 10

- 제목: 미니맵 화살표·설정·낮/밤 사이클
- 목표 문장: 미니맵에 플레이어 방향 화살표를 표시하고, 일시정지 메뉴에서 해상도/전체화면을 설정할 수 있게 하며, 낮/밤 사이클과 횃불 반짝임을 적용한다.
- 상태: `COMPLETED`
- 시작: 2026-12-11
- 완료 기준:
  - [x] 미니맵 화살표가 플레이어 진행 방향을 가리킴 (MINIMAP 테스트 확장 PASS)
  - [x] 일시정지 설정: 해상도 순환 + 전체화면 토글 라벨/동작 검증 (PAUSE 테스트 확장 PASS)
  - [x] 낮/밤 사이클: 태양 각도/색/세기 변화 + 밤에 횃불 강화, 캡처 검수 (DAYNIGHT 테스트 PASS)
  - [x] Windows 빌드 + 자기테스트 OVERALL PASS + 커밋
- 차단 요소:
  - 없음.

## 증거 (GOAL 10)
- 화살표: `MINIMAP ... arrowEast=True PASS` (morion_selftest_arrow.log), Preview_minimap_hud.png, 커밋 50dec50
- 설정: Preview_pause.png (해상도 1280x720·전체화면 끔·볼륨 슬라이더), 커밋 62cc37e
- 낮/밤: `DAYNIGHT noonSun=1.18 nightSun=0.10 torchNoon=9.9 torchNight=30.6 PASS`, Preview_daynight_noon/dusk/night.png, 빌드 242MB, 28항목 OVERALL PASS

---

# GOAL 11

- 제목: 그래픽·게임성·인터페이스·임펙트·기능 업데이트
- 목표 문장: 그래픽 품질 설정과 블룸 후처리를 추가하고, 보스 HP 바·발자국 먼지 이펙트·포션 시스템을 구현해 체감을 끌어올린다.
- 상태: `COMPLETED`
- 시작: 2026-12-11
- 완료 기준:
  - [x] 품질 버튼(낮/중/높음 순환)이 QualitySettings 레벨을 바꾸고 라벨 갱신 (PAUSE 테스트 확장 PASS)
  - [x] URP 볼륨(블룸+비네트) 씬에 적용, 캡처 검수 (VOLUME 테스트 PASS)
  - [x] 보스 근처에서 보스 HP 바 표시/숨김 (BOSSBAR 테스트 PASS)
  - [x] 발자국 먼지 이펙트 (DUST 테스트 PASS)
  - [x] 포션 빨강/파랑: R/F 사용, 드롭 획득, 세이브 왕복 (POTION 테스트 PASS)
  - [x] Windows 빌드 + 자기테스트 OVERALL PASS + 커밋
- 차단 요소:
  - 없음.

## 증거 (GOAL 11)
- 품질+블룸: `PAUSE ... vol=True PASS`(품질 순환 포함), `VOLUME present=y profile=y comps=2 bloom=y PASS`, Preview_daynight_night.png(블룸), 커밋 2286e8e
- 보스 바: `BOSSBAR shownNear=True fill=1.00 hiddenFar=True PASS`, 커밋 1c68f9e
- 먼지: `DUST counter=117 PASS`, 커밋 e03d70f
- 포션: `POTION used=True healed=True refusedFull=True saveRoundtrip=True PASS`, ITEMS 14종·ICONS 12/14 PASS, 빌드 242MB, 32항목 OVERALL PASS

---

# GOAL 12

- 제목: 미니맵 마커·날씨·서쪽 구역 확장
- 목표 문장: 미니맵에 퀘스트/상점/던전 마커를 표시하고, 비 날씨 연출을 적용하며, 서쪽 벌판에 길·울타리·표지판·몬스터를 배치해 탐험 범위를 넓힌다.
- 상태: `COMPLETED`
- 시작: 2026-12-11
- 완료 기준:
  - [x] 미니맵 마커 3종(퀘스트·상점·던전) 위치 갱신·프레임 내 클램프 (MINIMAP 테스트 확장 PASS)
  - [x] 날씨 시스템: Clear/Rain 상태, 비 파티클+노이즈 루프, 강제 전환 테스트 (WEATHER 테스트 PASS)
  - [x] 서쪽 구역: 가로길·울타리·표지판·나무/바위/풀·몬스터 배치, 캡처 검수 (WESTZONE 테스트 PASS)
  - [x] Windows 빌드 + 자기테스트 OVERALL PASS + 커밋
- 차단 요소:
  - 없음.

## 증거 (GOAL 12)
- 마커: `MINIMAP ... markers=True PASS`, Preview_minimap_hud.png, 커밋 0884a04
- 날씨: `WEATHER rain=True clear=True PASS`, Preview_weather_rain.png, 커밋 08ad71a
- 서쪽: `WESTZONE monsters=4 fences=24 signpost=True PASS`, Preview_westzone.png, 감사 드로우콜 142/렌더러 139, 빌드 252MB, 33항목 OVERALL PASS

---

# GOAL 13

- 제목: 성장 심화 — 궁수 직업·장비 강화·몬스터 도감
- 목표 문장: 직업 선택지(Lv.3 궁수), 골드를 쓰는 장비 강화(+0~+10, 파괴 없음), 처치 기록을 보는 도감을 추가해 탐험→전투→보상→성장 순환의 깊이를 키운다.
- 상태: COMPLETED
- 시작: 2026-12-11
- 완료 기준:
  - [x] 궁수 직업: JobData 에셋 3종, Lv.3 게이트, 허용 스킬·배율·세이브 JobId (JOBS 테스트 확장 PASS)
  - [x] 장비 강화: +0~+10, 골드 비용·성공률, 실패해도 파괴 없음, 세이브 v3 왕복 (ENHANCE 테스트 PASS)
  - [x] 몬스터 도감: 종별 처치 수 기록·세이브, C키 창 표시 (CODEX 테스트 PASS)
  - [x] 인벤토리 강화·도감 캡처 검수
  - [x] Windows 빌드 + 자기테스트 OVERALL PASS (각 단계)
  - [x] 로컬 커밋 (단계별)

## 증거 (GOAL 13, 진행 중)
- 궁수: [JOBS] assets=3 defsOk=True lockLv3=True switchMage=True fracOk=True mageSave=True back=True toArcher=True archerSave=True archerFast=True mageMP=110 PASS, 빌드 246MB, 자기테스트 OVERALL PASS (morion_selftest_archer.log)
- 강화: [ENHANCE] ... early=True scale=True fails50=14 failSafe=True maxRefused=Refused poorRefused=Refused saveV3=True migV2=True PASS, 빌드 246MB, OVERALL PASS (morion_selftest_enhance3.log)
- 도감: [CODEX] species=4 counts=True open=True save=True close=True total=4 PASS, 빌드 246MB, OVERALL PASS (morion_selftest_codex2.log)
- 캡처: Preview_inventory_enhance.png, Preview_codex.png 검수 (도감 패널 pivot 버그 수정).
- 최종: 빌드 246MB, 자기테스트 38항목 OVERALL PASS (morion_selftest_goal13final.log).

---

# GOAL 14

- 제목: 모션·그래픽 진화 (실기 피드백 반영)
- 목표 문장: 사용자 실기 지적(걷기 미끄러짐, 몬스터 이동 위화감, 임펙트/스킬 연출 이상)을 수정하고, 바람·하늘 등 그래픽을 진화시킨다.
- 상태: COMPLETED
- 시작: 2026-12-11
- 완료 기준:
  - [x] 주인공 보행: 스트라이드 속도 일치(런 클립 2.0x/3.0x), 착지 스쿼시, 회피 다이브 (MOTION 테스트 PASS)
  - [x] 몬스터 이동: 거리 동기 바운스/워들/갤럽 + 접지 먼지 (MONSTER MOTION 테스트 PASS)
  - [x] 스킬 임펙트: HDR 발광 재질, 캐스트 딜레이 동기, 투사체 트레일·궤적, 플래시 페이드 (SKILLFX 테스트 PASS)
  - [x] 그래픽 바람: 풀/덤불/나무 흔들림 (WIND PASS)
  - [x] 그래픽 하늘: 그라데이션 하늘+밤 별 (SKY PASS); SSAO는 Null GPU 벤치로 검증 불가해 보류
  - [x] 캡처 검수 + Windows 빌드/자기테스트 OVERALL PASS + 단계별 로컬 커밋

## 증거 (GOAL 14, 진행 중)
- 진단: MotionDiag — walk 발 후방속도 ~0.75m/s vs 이동 5.4m/s (미끄러짐 원인), run ~2.66m/s.
- 주인공 모션: MOTION walkSpeed=2.00 runSpeed=3.00 loco=True squashDip=True(0.919/1.000) settled=True dodge=True/False pitch=True(max36.0) done=True PASS, OVERALL PASS (morion_selftest_motion2.log)
- 몬스터 모션: MMOTION fox=True phase=True pitchMax=8.2 foxRock=True shroomRollMax=9.7 shroomRock=True PASS (morion_selftest_mmotion3.log)
- 스킬 임펙트: SKILLFX cast=True delayed=True proj=True lum=1.60 trail=True whirl=True delayed2=True fxSeen=True faded=True PASS (morion_selftest_skillfx2.log), Preview_skillfx.png 검수
- 바람: WIND grass=ok bush=ok tree=ok PASS, A/B 픽셀차 5.2% (morion_selftest_wind6.log)
- 하늘: SKY assigned=True zenithDiffers=True starsNight=True PASS (morion_selftest_sky.log), Preview_sky_noon/dusk/night.png 검수
- 최종: 자기테스트 43항목 OVERALL PASS (morion_selftest_goal14final.log). 커밋:uge8ae4dba(주인공 보행), 807f5b3(몬스터), 85bf51a(스킬FX), ea5a8ab(승리), 003dbae(바람), 7e46f63(하늘)

---

# GOAL 15

- 제목: 움직임 완성 루프 (실제 플레이→수정→재플레이 반복)
- 목표 문장: 자동 플레이테스트로 캐릭터·몬스터 움직임을 눈으로 검증하고 이상을 반복 수정해 완성도에 다다르게 한다.
- 상태: IN_PROGRESS
- 시작: 2026-12-11
- 완료 기준:
  - [x] 라운드1: 과속(5.4m/s)·HUD 잘림·트레일 빔 발견→수정 (속도 3.4/3.3/3.6, 배율 1.3/1.9, HUD 재배치, 트레일 단축)
  - [x] 라운드2~3 재플레이 검증 (보행 시트·HUD 720p·파이어볼 캡처)
  - [ ] 사용자 실기 재확인
- 증거: morion_playtest3.log walkSpeed=3.64 sprintSpeed=5.91, Preview_play_walk_sheet.png / Preview_play_hud720.png, 자기테스트 43항목 PASS
- 라운드2~4: 트레일 빔→혜성, 스탯 포션줄·인벤토리 강화줄 표시, 스프린트 FOV 킥. 재플레이 캡처(play4)로 확인.
- 라운드5(보행 집중): stance 속도 측정→walk 클립 3.5x/속도 2.6·2.5·2.8/전이 0.12s. MOTION 3.50/1.40 PASS, 플레이테스트 walk 2.75 sprint 4.67 실측.
