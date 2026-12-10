# CLAUDE.md — MORION 프로젝트 최상위 개발 지침

## 프로젝트
MORION(모리온): Unity 6(6000.6.12f1) / URP / 3D 판타지 어드벤처 RPG. 밝고 따뜻한 동화풍, SD 여성 주인공 1명, 쿼터뷰 팔로우 카메라.
핵심 순환: 탐험 → 전투 → 보상 → 성장 → 장비 변경 → 새로운 도전.

## 작업 규칙
1. 모든 제작 프로그램(Unity/Blender)은 화면에 띄우지 않는다 — batchmode + 숨김 창 백그라운드 실행, 로그·캡처로만 확인.
2. 처음부터 고퀄리티 원본으로 제작 (배경·몬스터·장비·캐릭터 전부). 저품질 임시본을 정식으로 채용하지 않는다. 단 성능용 리메시/LOD는 원본과 분리해 만든다.
3. 코드만 쓰고 완료라고 하지 않는다. Unity 실행+테스트+캡처 증거가 있어야 COMPLETED.
4. 데이터는 ScriptableObject/JSON. 하드코딩 금지.
5. 타 게임 에셋·코드·디자인 복제 금지. Clean Room 원칙. 라이선스 불명 에셋 사용 금지 (MORION_LICENSES.md).
6. 유료 결제·API 한도 변경·계정 권한·영구 삭제·기존 프로젝트 덮어쓰기는 사용자 승인 후.
7. 진행상황은 MORION_PROGRESS/TASKS/BUGS/CHANGELOG를 매 단계 갱신.
8. 단일 지식베이스 = 이 폴더의 문서군. 다른 AI와 설계가 갈리면 이 문서를 기준으로 통합.

## 기준 사양
i5-10400 / RAM 16GB / GTX 1050 Ti 4GB / 1080p 60fps 예산. 드로우콜 ≤150, 동시 트라이 ≤80만.

## 문서 지도
MASTER_PLAN(전체) / RESEARCH / TECH_STACK / GAME_DESIGN / ART_DIRECTION / AI_PIPELINE / PRODUCTION_PLAN / QA_STANDARD / REFERENCE_CATALOG / DECISIONS(ADR) / ASSET_CATALOG / LICENSES / TASKS / PROGRESS / BUGS / CHANGELOG / TEST_REPORT
