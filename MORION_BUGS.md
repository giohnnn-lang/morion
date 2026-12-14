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
| B-009 | 캐릭터 몸체가 실제 위치(히트박스)와 다른 곳에 그려짐 — 슬라임은 원점 쪽, 여우·버섯은 약 10m, 주인공은 걷기 시작하면 4m, 이장 NPC는 원점 | SceneBuilder/ContentSetup이 Visual을 SetParent(월드 위치 유지)로 붙여 오프셋이 생겼고, HD 모델은 그 오프셋을 상쇄하도록 배치됨. 걷기/바운스가 Visual을 0으로 돌리는 순간 어긋남 | RESOLVED: FieldSetup으로 Visual 0 정렬 + HD 자식 보정, 빌더 코드 SetParent(..., false). 자기테스트 VISUAL_ALIGN(8개체) 추가 |
| B-010 | 몬스터 사망 처리 함수가 이벤트에 연결되지 않아 죽은 몬스터가 제자리에 남음 | MonsterAI.HandleDeath 미구독 | RESOLVED: Awake에서 구독, 사망 연출+리스폰 구현, 자기테스트 DEATH |
| B-011 | 플레이테스트 `ShotUI`가 `HUDCanvas`만 렌더해 별도 Overlay 캔버스(어빌리티 모달·원소 바)가 캡처에 안 나옴 | 캡처 함수가 단일 캔버스만 카메라 모드로 전환 | RESOLVED 2026-12-14: 활성 루트 Overlay 캔버스도 촬영 중 카메라 모드로 전환 후 복원 |
| B-012 | 어빌리티 카드·원소 메달·자원 배지 배경이 투명 | `UiSkin.Rounded(r, 0, false, …)`는 채움·테두리 모두 없는 스프라이트 | RESOLVED 2026-12-14: `fill=true`로 교체, 캡처로 확인 |
