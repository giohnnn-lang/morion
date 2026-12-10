# MORION RESEARCH — 사전 조사 결과

조사일: 2026-12-10. 구분: **[공개 확정]** 공식/언론 출처 확인 / **[추정]** 커뮤니티·리뷰 기반 추정 / **[미확인]** 근거 부족.
비공개 기술은 아는 것처럼 주장하지 않는다.

## 1. CFHA Studio — Rune Tower / Corebound Labyrinth (Clean Room 원칙: 구조·시스템만 참고, 에셋 복제 금지)

출처: App Store "Rune Tower: Idle RPG" (© 2026 CFHA Studio, 개발 TASUKU SHIRAO), Google Play (Atelier Mirage판 Rune Tower — **동명 별개 작품으로 구분 필요**).

### CFHA판 Rune Tower [공개 확정 — 스토어 설명]
- 슬롯 3종(무기/방어구/반지), 희귀도 4종, 접두사(affix) 25종, 품질 0–100 점수. 같은 이름 아이템도 수치가 다름.
- Epic/Legendary 빌드 효과 8종: 치명타·이상상태·후속공격·반격·보호막·회복·처형 등 — "얼마나 세게"가 아니라 "어떻게 싸울지"가 바뀜.
- Legendary **Rule Breaker**: 방어력을 공격으로 전환 / 회복을 피해로 반사 등 규칙 1개를 깨는 효과.
- 리포징: 리롤 결과를 먼저 확인하고 원래 수치 유지 선택 가능(keep-or-replace).
- 직업 13종, 직업 Lv100 달성 시 특성(trait)이 타 직업으로 이월. 룬 18종, 룬 6슬롯이 전투 방식을 결정.
- 타워 300층(Normal/Hard/Nightmare) + Abyss(깊이 3000) + Underworld(별도 장비/유물). 오프라인 방치 보상 최대 8시간.
- ⚠️ 주의: 유사 이름의 Atelier Mirage판(영웅 60+, 직업 50+, 종족 6종, 룬워드 소켓팅)은 별개 작품. 두 작품의 수치를 혼합해 인용하지 말 것.

### Corebound Labyrinth [미확인 — 공개 상세 부족]
- 스토어상 CFHA 계열 "Roguelite Loot Dungeon Crawler"로만 확인됨. Overcurve의 모바일 "Corebound"(로봇 파츠 융합)와는 별개 작품 — 혼동 주의.
- 모리온 적용 전 공식 페이지/플레이 영상으로 시스템 확인 필요. 현재는 구조 참고만 보류.

### 모리온 적용 (재구성, 복제 아님)
- 품질(Quality) + 접두사 + 빌드 효과 축을 장비 데이터 모델에 반영하되, 부위·스킬·직업은 모리온식으로 재설계 (MORION_GAME_DESIGN.md §장비).
- "직업 숙련 이월"은 모리온의 `직업 숙련도 → 전체 패시브 보너스`로 완화 적용. Rule Breaker급 극단 효과는 전설 장비 1~2종에만.
- 리포징 keep-or-replace UX는 강화 실패 스트레스를 줄이는 장치로 채택 검토.

## 2. Nymkin Game [공개 확정 — X 게시글]
- 1인 개발자, 애니메이션 경력 15년. 플레이어 마법사가 Nymkin 파티와 함께 싸우고 육성(Play & train them).
- 2026-12: 비행 탈것(flying mount) 추가 게시, "still running on opus" — Claude Opus로 개발 중임을 공개 언급.
- 2026-11: 기사 보스 1 + 기사 동료 1, 검 2종 추가. 보스 모집/길들이기 가능 여부, 데모 최종보스 가능성 언급. VFX·보스전은 아직 러프하다고 본인이 명시.
### 적용
- 규모 전략: 거대 오픈월드보다 "동료+탈것+보스" 같은 핵심 판타지를 먼저 완성. 애니메이션 전문가의 모션 품질이 차별점 → 모리온도 리깅 후 블렌드 품질 검수 단계 의무화.
- AI 활용은 도구로 공개하고 인간 기여(모션·기획)를 남기는 방식 — 모리온도 동일하게 투명하게 기록.

## 3. 대형 개발사 AI 사례 [공개 확정]
- **Square Enix**: 사내 RAG 챗봇 "Hisui-chan"(Azure OpenAI GPT-4) — 사내 엔진 문서 질의응답. (Microsoft 고객사례, CEDEC+KYUSHU 2024)
  - 2025-11: 도쿄대 마츠오-이와사와 연구실과 공동연구, **2027년 말까지 QA·디버깅 70% 자동화** 목표 발표. (공식 IR 진행보고 → VGC/GameDeveloper/Eurogamer 보도)
  - CEDEC+KYUSHU 2026: 화면을 보며 컨트롤러를 조작하는 AI QA 에이전트 — 스크립트 없이 기능 점검, 막히면 계획 자체를 수정하는 방식 발표. (Saiga NAK 보도)
  - FOAMSTARS 앨범 아트에 Midjourney 사용 (전체의 ~0.01%, 소규모 실험으로 명시). GDC 2024 가공의 언어 생성 연구.
- 참고: 크래프톤 렐루게임즈 '미메시스'(2026) — AI NPC가 음성·행동 모방. "AI가 재미를 만드는 것"의 사례. 모리온은 개발 자동화에 AI를 쓰고, 게임 내 NPC 행동 AI는 룰 기반 + 제한적 생성으로 분리 설계.

### 적용 (모리온)
- RAG: `CLAUDE.md` + 설계 문서군을 단일 지식베이스로 (Hisui-chan식 내부 문서 질의응답의 소규모판).
- AI QA: 스크립트 기반 EditMode/PlayMode 테스트 + 화면 캡처 판정부터. "화면을 보고 플레이하는 에이전트"는 Phase 7 이후 검토.

## 4. Unity 공식 AI 연동 (MCP/CLI) [공개 확정]
- 구 인-에디터 AI Assistant 패키지의 내장 MCP 서버는 **deprecated**. 공식 후계는 **Unity CLI**(`unity` 명령) + `com.unity.pipeline` 패키지. (Unity 공식 문서 "Unity CLI as the replacement for the in-Editor MCP server")
- CLI는 무료, Unity AI 구독과 별개. `unity mcp`로 MCP 서버 모드도 제공(셸 없는 클라이언트용). `unity command`/`unity eval`로 실행 중 Editor 제어, 헤드리스 빌드·테스트 실행 가능.
- 요구: Unity 6.0 LTS 이상에서 Pipeline 패키지 구동. 본 프로젝트 Editor 6000.6.12f1 충족.
- ⚠️ CLI는 experimental — 버전 변동 가능. 당장 미설치이므로 Editor batchmode(`Unity.exe -batchmode -createProject/-executeMethod/-build`)로 동일 목적 달성 중. 설치는 무료이나 환경 변경이므로 단계적으로.

## 5. AI 3D / 자동화 도구 조사 (선별)
- **Tripo** (연결됨): text/image/multiview→model, 리깅(biped 등), 프리셋 모션 리턴겟, 세그멘테이션, 텍스처/PBR, 익스포트. Smart Mesh는 저폴리곤+리깅 친화, HD는 고품질 정적/쇼케이스용. → 주인공은 Smart Mesh로 시작, 쇼케이스 모델은 HD 별도 검토.
- Blender 4.5.10 LTS: Tripo 결과물 검수·UV·웨이트 보정·장비 분리용.
- Gemini: 독립 검토용 연결 방법 조사 중(API 키 필요). Craft Anything: Clean Room 화면 비교용 — 미설치.

## 6. GitHub 오픈소스 후보 (라이선스 상세는 MORION_LICENSES.md)
- RPG-Core (delmarle/RPG-Core, MIT*): 스탯/클래스/파티/월드/인벤토리 모듈형. Unity 2019 기준 — 직접 도입보다 구조 참고.
- CommonCore (XCVG/commoncore, MIT/CC-BY-3.0 이중): Unity 6.3 대상, RPG 풀스택. 유지보수 모드.
- Quest System (FelixBole, MIT): 가벼운 퀘스트 코어, ScriptableObject 방식. **참고/부분 도입 후보**.
- Inventory Pro / Quest System Pro (devdogio, MIT 오픈소스화): 구 상용 자산의 공개판. submodule(`general`) 필요 — 도입 전 검증 필요.
- 원칙: 전체 프레임워크 통째 도입이 아니라 필요한 모듈만 선별 + 출처·라이선스 기록. 불명확한 라이선스는 사용하지 않음.
