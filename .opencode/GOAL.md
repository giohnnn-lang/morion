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
