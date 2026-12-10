# MORION TASKS

| ID | 작업 | PHASE | 상태 | 완료 기준 |
|---|---|---|---|---|
| T-001 | 개발 환경·기존 프로젝트 점검 | 0 | COMPLETED | 도구 버전·경로 기록 (MORION_PROGRESS.md) |
| T-002 | Tripo MCP 연결 확인 | 0 | COMPLETED | 모델 목록 조회 성공 |
| T-003 | CFHA/Nymkin/SE/Unity CLI 조사 | 0 | COMPLETED | MORION_RESEARCH.md 출처 기록 |
| T-004 | GitHub 오픈소스·라이선스 후보 평가 | 0 | COMPLETED | MORION_LICENSES.md (도입 확정 아님, 후보만) |
| T-005 | 설계 문서 8종 + 관리 문서 | 1 | IN_PROGRESS | 파일 존재 + 상호 참조 일치 |
| T-006 | Unity 프로젝트 생성, URP, 입력/씬 골격 | 2-3 | PLANNED | batchmode 생성 성공, 씬 로드 |
| T-007 | 주인공 Tripo 모델 생성→리깅→애니메이션 | 2 | BLOCKED | GLB Unity 임포트 + 리깅 확인. 차단: 네트워크 리셋(found=false) |
| T-008 | 플레이어 컨트롤러(쿼터뷰 이동/점프/회피) | 2 | PLANNED | 플레이 빌드에서 이동·카메라 검증 |
| T-009 | 전투(콤보/스킬/타격/넉백/데미지숫자) | 3 | PLANNED | 몬스터 처치·보상·XP 연결 |
| T-010 | 몬스터 AI + 보스 패턴 1종 | 3 | PLANNED | 추적·공격·피격·사망 |
| T-011 | 레벨/스탯/인벤토리/장비(외형변경)/드롭 | 3 | PLANNED | 착용 시 외형+스탯 변화 확인 |
| T-012 | 저장/불러오기(JSON) | 3 | PLANNED | 재실행 시 데이터 복원 |
| T-013 | 마을/필드/던전 수직 슬라이스 1구역 | 4 | PLANNED | 탐험→던전→보스 순환 완결 |
| T-014 | Gemini 독립 검토 연결 | 0/7 | BLOCKED | API 연결 후 교차 검토 1라운드 |
| T-015 | Craft Anything Clean Room 분석 연결 | 0/7 | BLOCKED | 설치/권한 후 화면 비교 절차 확정 |
| T-016 | Unity CLI 설치 검토 | 0 | PLANNED | `unity doctor` 통과 (선택, Editor batchmode로 대체 가능) |
| T-017 | Windows 빌드 + 실행 검증 | 8 | PLANNED | 빌드 성공 + 실행 스크린샷/로그 |

## 에이전트 분담 (동일 파일 동시수정 금지, 메인 에이전트 통합)
Research / GameDesign / UnityArchitecture / Character / Environment / Combat / UIUX / AssetPipeline / QA / Performance / SecurityLicense — 상세는 MORION_AI_PIPELINE.md.
