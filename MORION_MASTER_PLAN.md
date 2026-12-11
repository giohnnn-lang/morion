# MORION MASTER PLAN — 모리온 통합 개발 계획

- 프로젝트: MORION (모리온) — 밝고 따뜻한 3D 판타지 어드벤처 RPG (싱글플레이 오프라인, PC 우선)
- 핵심 순환: **탐험 → 전투 → 보상 → 성장 → 장비 변경 → 새로운 도전**
- 엔진: Unity 6000.6.12f1 (Unity 6) / URP / Input System / Cinemachine 후보 / Addressables(후기)
- 기준 하드웨어(개발 PC = 최소 사양 기준): i5-10400, RAM 16GB, GTX 1050 Ti 4GB, 디스크 여유 214GB

## PHASE 로드맵 (완료 기준 = Unity 실제 실행 + 테스트 통과일 때만 COMPLETED)

| PHASE | 내용 | 결과물 | 상태 |
|---|---|---|---|
| 0 | 사전 조사·환경 확인 | 조사 문서, 개발 계획 | COMPLETED (Gemini·Craft Anything은 TASKS T-014/T-015로 별도 추적) |
| 1 | 기획·아키텍처 | GAME_DESIGN, TECH_STACK, DECISIONS(ADR) | COMPLETED |
| 2 | 핵심 캐릭터 | Tripo 주인공 + 리깅 + 애니메이션 + 컨트롤 | COMPLETED |
| 3 | 핵심 시스템 | 전투/스킬/몬스터/레벨/인벤토리/장비/저장 | COMPLETED |
| 4 | 월드 콘텐츠 | 마을·필드·던전·NPC·보스·퀘스트 | COMPLETED (GOAL 12 서쪽 확장 포함) |
| 5 | 확장 시스템 | 직업/전직/세트/제작/강화/도감/펫 구조 | IN_PROGRESS (직업 3종·강화·도감 완료, GOAL 13; 세트/제작/펫 후속) |
| 6 | 그래픽·UX 완성 | UI, 이펙트, 조명, 사운드 | COMPLETED (GOAL 9~12 + 비주얼 업그레이드) |
| 7 | 통합 QA | 회귀/성능/크로스체크 | IN_PROGRESS (자기테스트 35항목 회귀 상시 통과; Gemini 교차검토 미연결) |
| 8 | 최종 빌드 | Windows 실행 파일, 자동 빌드 | COMPLETED (Windows + WebGL 검증, GOAL 8) |

## 결정된 기본 방향 (ADR 상세는 MORION_DECISIONS.md)
- 카메라: **3인칭 쿼터뷰 팔로우** (약 40° 피치, 마우스 오버라이브 오빗 제한 허용) — ADR-001
- 렌더: URP, PC 1080p 60fps 예산을 GTX 1050 Ti 기준으로 설계 — ADR-002
- 데이터: ScriptableObject + JSON 세이브, 하드코딩 금지 — ADR-003
- 주인공: 여성 1명, SD 비율. 직업은 데이터 교체로 확장, 성장 데이터는 직업과 분리 보존 — ADR-004
- 장비: 부위별 교체 가능한 분리 구조, 착용 시 실제 3D 외형 변경 — ADR-005

## 막힌 항목 (BLOCKED)
1. Gemini Pro 독립 검토 — API 키/연결 없음. 연결 방법 문서화됨(MORION_AI_PIPELINE.md). (T-014)
2. Craft Anything — 미설치. 설치/권한 필요. (T-015)
3. Unity CLI(`unity` 명령) — 미설치. Editor batchmode로 대체 진행 중. (T-016)
- (해소) Tripo 주인공 생성 — 2026-12-10 재시도 성공, 현재 빌드에 통합 완료.