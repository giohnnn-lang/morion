# MORION CHANGELOG

## 2026-12-10
- 프로젝트 착수 (PHASE 0). 빈 작업 폴더 확인, 기존 프로젝트 없음.
- 환경 점검 완료: Unity 6000.6.12f1, Blender 4.5.10 LTS, Claude Code 2.1.337, Git/gh, Node 24, Python 3.12, Tripo MCP 연결.
- 사전 조사: CFHA Studio, Nymkin, Square Enix AI 사례, Unity CLI/MCP, GitHub 오픈소스 후보.
- 설계 문서 세트 및 관리 문서 최초 작성.
- Git 초기화 (로컬 커밋은 사용자 지시 시).
- Unity 프로토타입 구축: 씬/전투/성장/장비/저장/HUD, Windows 빌드 + 헤드리스 자기테스트 PASS.
- Tripo 주인공 HD 원본·리깅·모션4종·FBX 통합 완료 (전/후면 렌더 검수, Animator 배선).
- 제작 프로그램 전량 숨김 백그라운드 실행으로 전환 (사용자 지시 반영).
- 스킬 8종 전수 사용 가능화 (숫자키 1–8, 잠금/MP/쿨다운/핫바), SO 에셋 클래스 분리 수정 포함. 재빌드 자기테스트 PASS.
- 던전 수직 슬라이스: 보스 슬라임킹 HD + 아레나/동굴입구, 마을집 HD 3채, 방패 HD 장비 연동. 재빌드 자기테스트 PASS (BOSS 포함).
- 몬스터 HD 2종(여우/버섯), 롱소드 HD 손 부착, NPC 퀘스트(슬라임 소탕), 애니메이션 샘플 캡처. 재빌드 자기테스트 PASS.
- `/goal` 커스텀 커맨드 도입, 첫 목표로 직업 전환 시스템(검사/마법사, Tab 전환, JobData SO, SaveData JobId) 구현. 재빌드 자기테스트 PASS (JOBS 포함).
- URP 전환(17.3.0, Lit 변환) + 주인공·보스 디시메이션 리메시(196만→7.8만, 98만→7.3만 tris). 빌드 356MB→236MB, 자기테스트 PASS.
- 디시메이션을 Blender UV 보존 방식으로 교체, 여우·버섯·집까지 확대 (5종 합계 509만→26.5만 tris). 텍스처 금 해결. 빌드 236MB→180MB, 자기테스트 PASS.
- 검 손잡이를 손 본에 정렬(B-008), 포즈 캡처를 BakeMesh 방식으로 바꿔 착시 제거.
