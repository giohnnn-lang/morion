# MORION BUGS / BLOCKERS

| ID | 날짜 | 내용 | 상태 | 조치 |
|---|---|---|---|---|
| B-001 | 2026-12-10 | Tripo 주인공 생성 ECONNRESET, idempotency 조회 found=false (미수용 확정 아님, 재제출 규칙상 보류) | RESOLVED | 사용자 지시로 HD detailed 신규 의도 생성 성공. Smart Mesh 시도는 폐기, 재제출 안 함 |
| B-002 | 2026-12-10 | Gemini Pro 연결 없음 (API 키·MCP 없음) | BLOCKED | 연결 방법 문서화. 연결 전까지 독립 검토는 "미실시"로 명시 (가짜 리뷰 금지) |
| B-003 | 2026-12-10 | Craft Anything 미설치 | BLOCKED | 설치 필요. 그 전 화면 비교는 Unity 실행 캡처 자체로 수행 |
| B-004 | 2026-12-10 | Unity CLI 미설치, Unity MCP(구 인-에디터) deprecated 경로 | PLANNED | 공식 Unity CLI + `com.unity.pipeline` 설치 검토. 당장은 Editor batchmode 사용 |
| B-005 | 2026-12-10 | Blender PATH 미등록 | OPEN | 전체경로 사용으로 우회. 필요 시 PATH 추가는 사용자 환경 변경이라 승인 후 |

해결된 버그는 이 표에서 삭제하지 않고 해결일·방법을 남긴다.
