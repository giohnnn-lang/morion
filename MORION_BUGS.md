# MORION BUGS / BLOCKERS

| ID | 날짜 | 내용 | 상태 | 조치 |
|---|---|---|---|---|
| B-001 | 2026-12-10 | Tripo 주인공 생성 ECONNRESET, idempotency 조회 found=false (미수용 확정 아님, 재제출 규칙상 보류) | RESOLVED | 사용자 지시로 HD detailed 신규 의도 생성 성공. Smart Mesh 시도는 폐기, 재제출 안 함 |
| B-002 | 2026-12-10 | Gemini Pro 연결 없음 (API 키·MCP 없음) | BLOCKED | 연결 방법 문서화. 연결 전까지 독립 검토는 "미실시"로 명시 (가짜 리뷰 금지) |
| B-003 | 2026-12-10 | Craft Anything 미설치 | BLOCKED | 설치 필요. 그 전 화면 비교는 Unity 실행 캡처 자체로 수행 |
| B-004 | 2026-12-10 | Unity CLI 미설치, Unity MCP(구 인-에디터) deprecated 경로 | PLANNED | 공식 Unity CLI + `com.unity.pipeline` 설치 검토. 당장은 Editor batchmode 사용 |
| B-005 | 2026-12-10 | Blender PATH 미등록 | OPEN | 전체경로 사용으로 우회. 필요 시 PATH 추가는 사용자 환경 변경이라 승인 후 |
| B-006 | 2026-12-10 | 정점 클러스터링 디시메이션이 UV 이음부를 합쳐 텍스처 금·번짐 발생 (여우 전면 깨짐, 보스·주인공 머리 이음부) | RESOLVED | Blender 4.5 Collapse 디시메이터로 교체, UV 이음부 정점 보호 그룹 적용 (털이 많은 여우는 보호 없이도 깨끗). 5종 전/후 캡처로 확인 |
| B-008 | 2026-12-10 | 걷기 모션(0.9s)에서 검이 손에서 떨어져 몸 옆 공중에 떠 보임 | RESOLVED | 원인 2가지: (1) 배치모드 캡처에서 SampleAnimation 후 몸이 재스키닝되지 않아 몸은 이전 포즈·검은 손 본을 따라가 떠 보임(캡처 착시, 손 본↔손 메쉬 오차 1.5cm 측정) (2) 검 FBX 피벗이 손잡이가 아니라 손이 칼자루 끝을 쥠(손잡이↔손 0.176m). BakeMesh 프록시로 캡처 방식 수정, `SwordGrip.AlignGrip`으로 손잡이를 손 본에 정렬(ContentSetup에도 연결) |
| B-007 | 2026-12-10 | 같은 에디터 세션에서 스킨 메쉬 교체 직후 캡처하면 주인공이 안 보임 | RESOLVED | 렌더 문제 아님 (본/바인드포즈 정상). 새 세션 `LODBuilder.CaptureAfter`로 캡처하면 정상 |

해결된 버그는 이 표에서 삭제하지 않고 해결일·방법을 남긴다.
