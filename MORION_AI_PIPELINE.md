# MORION AI PIPELINE — 다중 AI 협업·검증 체계

## 역할 분담
| 에이전트 | 도구 | 상태 | 역할 |
|---|---|---|---|
| Main Developer | Claude Code / OpenCode | ✅ 가동 중 | 코드·아키텍처·통합·문서·테스트 |
| Independent Reviewer | Gemini Pro | ❌ BLOCKED (API 키 없음) | 기획/코드/UI 교차 검토. 연결 전까지 "미실시" 명시 |
| Reference & QA | Craft Anything | ❌ BLOCKED (미설치) | Clean Room 화면·흐름 비교 |
| 3D Production | Tripo MCP | ⚠️ 부분 (목록 조회 OK, 생성 네트워크 리셋) | 캐릭터/몬스터/장비/리깅/모션/텍스처 |
| 검수 | Blender 4.5.10 | ✅ 설치됨 (PATH에 없음, 전체경로 사용) | UV/웨이트/최적화 |

## 전문 에이전트 (작업 분리, 동일 파일 동시수정 금지, 메인 통합)
Research / GameDesign / UnityArchitecture / Character / Environment / Combat / UIUX / AssetPipeline / QA / Performance / SecurityLicense.
각 에이전트 산출물: 문서 또는 지정 폴더의 코드만. 충돌 시 메인 에이전트가 DECISIONS.md에 결정 기록.

## 단일 지식베이스 (분기 방지)
`CLAUDE.md`(최상위 지침) + 본 문서군 17종. 모든 AI는 이 문서들을 기준문서로 참조. Square Enix Hisui-chan(RAG 사내 챗봇) 방식의 소규모판 — 문서가 곧 지식베이스.

## 검증 3중 절차 (모든 주요 시스템)
A. 메인 에이전트 자체 검증(코드·테스트) → B. Gemini 독립 검토(연결 후) → C. Unity 실제 실행·캡처.
의견 충돌 시: 코드/데이터 확인 → Unity 재현 → 근거 비교 → 결정 기록 → 수정 → 재검증.

## Gemini 연결 방법 (조사 결과, 실행 전 사용자 승인)
1. Google AI Studio에서 API 키 발급 (무료 할당량 존재, 유료 전환은 사용자 승인 후).
2. 환경변수 `GEMINI_API_KEY` 등록 또는 MCP 클라이언트 설정에 remote 서버 추가.
3. 연결 후 교차 검토 프롬프트 템플릿: MORION_TEST_REPORT.md에 리뷰 라운드 기록.
⚠️ API 과금 설정 변경은 사용자 승인 없이 하지 않음.

## Craft Anything
Clean Room 모드 우선. 설치/권한 확인 후 `MORION_REFERENCE_CATALOG.md`의 비교 항목(캐릭터 크기·UI 위치·색·간격·흐름)으로 스크린샷 비교. 원본 에셋 추출 금지.

## Tripo 파이프라인 (주인공)
text→model(Smart Mesh) → 품질 검수 → 리깅(biped) → 프리셋 모션 리턴겟 → 익스포트(GLB/FBX) → Blender 보정 → Unity 임포트.
- 2026-12-10: 생성 1회 시도 ECONNRESET, idempotency 조회 found=false. 규칙: 새 키 재제출 금지, 동일 키 1회 재시도는 사용자 확인 후.
- 크레딧: 잔액은 도구로 확인 불가. 1건씩만 제출, 병렬 대량 제출 금지.
