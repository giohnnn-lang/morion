# MORION TECH STACK

## 확정/후보 구분 (* = 후보, 도입 전 라이선스·품질 검증)

| 영역 | 선택 | 근거 / 비고 |
|---|---|---|
| 엔진 | Unity 6000.6.12f1 | 설치 확인. Windows+WebGL 모듈만 있음 → 모바일 빌드는 모듈 추가 필요 |
| 렌더 | URP | 1050 Ti 예산. Built-in 대비 모바일/PC 확장성. HDRP 배제 |
| 입력 | Unity Input System | 키보드/마우스/패드 통합. 구 InputManager 배제 |
| 카메라 | Cinemachine* + 커스텀 쿼터뷰 팔로우 | ADR-001. Cinemachine은 패키지 추가 시 활성화 |
| 언어/구조 | C# 모듈화: Core/Data/Combat/World/UI/Save | SO 데이터 주도, 결합도↓ |
| 데이터 | ScriptableObject (아이템/스킬/몬스터/직업/퀘스트) | 밸런스 조정 시 코드 수정 불필요 |
| 세이브 | JSON (Application.persistentDataPath) | 버전 필드 필수. 암호화는 출시 전 검토 |
| 에셋 로딩 | Resources → Addressables* (콘텐츠 증가 시) | 초기엔 단순하게. 과잉 엔지니어링 금지 |
| 내비게이션 | NavMeshSurface* (Unity AI Navigation 패키지) | 몬스터 추적용. 필드 확장 때 |
| UI | UI Toolkit* 또는 uGUI+TMP | 프로토타입은 uGUI/TMP로 빠르게, 확정은 Phase 6에서 |
| 3D 캐릭터 | Tripo (Smart Mesh Nexus v2) + Blender 검수 | 리깅 친화/저폴리곤. HD는 쇼케이스 전용 후보 |
| 모션 | Tripo 프리셋 리턴겟 + Blender 보정 | Walk/Run/Attack 등. 조회 후 선정 |
| 버전관리 | Git / GitHub CLI (giohnnn-lang) | ⚠️ 로컬 커밋·푸시는 최소 요청 시 |
| 자동화 | Editor batchmode, EditMode/PlayMode 테스트 | Unity CLI(`unity`) 설치 후 `unity command`로 확장* |
| 검토 AI | Claude Code(주개발), Gemini Pro*(독립검토), Craft Anything*(화면비교) | * = 미연결, 현재 BLOCKED |

## 성능 예산 (개발 PC = 기준 사양, 1080p 60fps 목표)
- 동시 표시 트라이앉글 ≤ 80만, 드로우콜 ≤ 150, 캐릭터 메시: 주인공 ≤ 1.5만 tris(LOD0), 몬스터 ≤ 8천
- 텍스처: 주인공 2K, 환경 1~2K. 그림자: 단일 캐스케이드 + 그림자 맵 2048. 파티클 풀링.
- GC Alloc: Update 내 할당 금지 규칙, 이벤트 버스/풀 사용.

## 도입 금지/보류
- GPL/AGPL 전염성 프레임워크 무검증 도입, 라이선스 불명 에셋, 출처 없는 모델/텍스처.
- 서버/멀티플레이 선제 구축 (싱글 오프라인 완성 후 확장 포인트만 유지).
