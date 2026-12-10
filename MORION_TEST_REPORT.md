# MORION TEST REPORT

## 2026-12-10 PHASE 0 환경 검증
| 항목 | 방법 | 결과 |
|---|---|---|
| Unity Editor 존재 | 파일 확인 | ✅ 6000.6.12f1 |
| Blender | --version (숨김 실행) | ✅ 4.5.10 LTS |
| Claude Code | --version | ✅ 2.1.337 |
| GitHub CLI 로그인 | gh auth status | ✅ giohnnn-lang |
| Tripo MCP 목록 조회 | tripo_list_model_assets | ✅ 성공 |
| Tripo 주인공 Smart Mesh 생성 | text_to_model 1회 | ❌ ECONNRESET, 조회 found=false (BLOCKED) |
| Tripo HD extreme 8K | text_to_model | ❌ entitlement_rejected (플랜 권한 없음) |
| Tripo HD detailed 4K | text_to_model task 01a25df7-... | ✅ success (model 01a25dfa-4ed1-76bc-8dc2-16a940d782f5) |
| Unity 씬 빌드 (숨김) | SceneBuilder.Build batchmode | ✅ scene MorionPrototype.unity + Preview_prototype.png 렌더 확인 |
| Windows 빌드 (숨김) | WindowsBuilder.Build | ✅ result=Succeeded, errors=0, 약 97MB |
| 헤드리스 자기테스트 | MORION.exe -batchmode -nographics -morionSelfTest | ✅ OVERALL PASS (LEVELUP atk10->12, SAVE roundtrip), exit 0 |
| Tripo 리깅 | rig task 01a25dfc-... | ✅ success (78본) |
| Tripo 모션 리턴겟 4종 | idle/walk/run/slash | ✅ 전부 success |
| FBX 익스포트(애니메 베이크) | export 01a25e05-... | ✅ 59.9MB + 텍스처 ZIP 확보 |
| 주인공 Unity 통합·렌더 | HeroineIntegrator (숨김) | ✅ 전/후면 Preview_heroine.png 검수 (SD 비율·헤어·망토·드레스 정상) |
| 통합본 재빌드+자기테스트 | MORION.exe -morionSelfTest | ✅ result=Succeeded (204MB), OVERALL PASS, exit 0 |
| 애니메이션 플레이 전환 눈검수 | - | ⏳ 미실시 (헤드리스라 정지 렌더까지만 확인) |
| 스킬 8종 통합 | SkillSetup (숨김) | ✅ SO 에셋 8종 + SkillCaster + 핫바 HUD 씬 배선 |
| 스킬 빌드 자기테스트 | MORION.exe -morionSelfTest | ✅ OVERALL PASS: SKILL_ASSETS resources=8 caster=8, SKILL_DEFS all8 (해금/데미지/필드 전수), exit 0 |
| SO 스크립트 참조 수정 | 파일당 클래스 1개로 분리+에셋 재생성 | ✅ m_Script guid 정상화 후 재빌드 PASS (이전 multi-class 에셋은 플레이어에서 null이던 문제 해결) |
| 보스/던전 통합 | DungeonSetup (숨김) | ✅ Preview_dungeon.png: 아레나+슬라임킹+왕관 배치 확인 (기둥캡 스케일 버그 수정) |
| 마을집/방패 통합 | VillageEquipmentSetup (숨김) | ✅ Preview_village/shield.png: HD집 3채 직립, 방패 등에 휴대 검수 (FBX 회전 보존 수정) |
| 최종 빌드 자기테스트 | MORION.exe -morionSelfTest | ✅ OVERALL PASS (BOSS monsters=4 hasBoss PASS 포함), 285MB, exit 0 |
| 몬스터2종/검/퀘스트 통합 | ContentSetup (숨김) | ✅ Preview_monsters/sword/anim_walk/anim_slash.png 검수 (여우 배치, 검 휴대, Walk/Slash 포즈 변화) |
| 통합본 빌드 자기테스트 | MORION.exe -morionSelfTest | ✅ OVERALL PASS: BOSS monsters=6, QUEST assets=1 giver=yes, SWORD attached=yes, 356MB, exit 0 |
| 직업 전환 빌드 자기테스트 | MORION.exe -morionSelfTest | ✅ OVERALL PASS: JOBS assets=2 defsOk=True switchMage=True fracOk=True mageSave=True back=True mageMP=110, exit 0 (morion_selftest_jobs.log) |
| URP 전환 | URPSetup.Convert (숨김) | ✅ Preview_urp.png: 핑크 머티리얼 없음, 주인공·집·나무 정상 렌더 (첫 프레임 셰이더 워밍업 이슈 → 3회 웜업 렌더로 해결) |
| 디시메이션 리메시 | LODBuilder (숨김) | ✅ 주인공 1,967,006→78,032 tris, 보스 979,968→73,368 tris. Preview_decimated.png: 실루엣 유지, 머리 이음부 텍스처 번짐 소량 |
| UV 보존 디시메이션 (5종) | LODBuilder + Blender 4.5 (숨김) | ✅ 주인공 →80,000, 보스 →75,000, 여우 →40,000, 버섯 →40,000, 집 →59,998 tris. `Preview_lod_*_before/after.png` 비교: 금·번짐 없음. 재빌드 errors 0, 180MB, 자기테스트 OVERALL PASS |
| 디시메이션 주인공 모션 변형 | LODBuilder.CapturePoses (숨김) | ✅ (재검증) 첫 캡처는 재스키닝 안 된 착시였음 → BakeMesh 프록시로 walk 0.3/0.9, slash 0.5/1.1 재캡처(`Preview_pose_*.png`, `_side`): 정면 얼굴·옷·다리 변형 정상, 찢어짐 없음, 검 손잡이를 손이 쥠. 재빌드 errors 0, 자기테스트 OVERALL PASS |
| URP 빌드 자기테스트 | MORION.exe -morionSelfTest | ✅ OVERALL PASS 전 항목 (JOBS 포함), 236MB (356MB에서 감소), exit 0 |
| Walk 샘플 검 위치 | - | ⚠️ 에디터 샘플에서 검 위치 어긋남 소지 — 실제 플레이 Animator에서 재확인 필요 (정직 기록) |
| Gemini 독립 검토 | - | ⛔ 미실시 (연결 없음) |
| Craft Anything | - | ⛔ 미실시 (미설치) |

Unity 프로토타입 플레이 테스트 결과는 이 문서에 라운드별로 추가한다. 성공으로 보고하려면 실행 로그/캡처 증거를 첨부한다.
| 장비·인벤토리·드롭 (GOAL 3) | 빌드 자기테스트 (헤드리스) | ✅ ITEMS/EQUIP/LOOT/SAVE2/MIGRATE/KILL_LOOT 전부 PASS, OVERALL PASS exit 0. Preview_inventory.png UI 캡처 |
| 전투 타격감 | FeelSetup 캡처 + 빌드 자기테스트 | ✅ Preview_hit_after.png 섬광·불꽃 확인. FEEL hitStop/shake/flash/sparks/punch/recovered 전부 True, OVERALL PASS |
| 아이템·스킬 아이콘 | IconSetup 캡처 + 빌드 자기테스트 | ✅ Preview_inventory.png(6×4 그리드·장착 슬롯·상세 아이콘), Preview_hotbar.png(쿨다운 3.2s·직업/Lv 잠금·MP 부족 표시) 육안 확인. ICONS items 12/12 skills 8/8 invCells 24 hotbar 8, OVERALL PASS exit 0 |
| 주인공 파츠 장비 색 변경 | HeroineParts 캡처 + 빌드 자기테스트 | ✅ 맨몸/슬라임왕 망토+잎 머리띠+여우 부적/젤리 조끼+버섯 반지 정면·후면 비교(ArtSource/HeroineParts/parts_check.png): 망토·머리핀·파우치만 바뀌고 다른 부위 번짐 없음. 1차에서 머리끈 오분류 발견→수정. PARTS PASS, OVERALL PASS exit 0 |
| 마을 상점·드롭 연출 (GOAL 4) | ShopSetup 캡처 + 빌드 자기테스트 | ✅ 노점 정면·쿼터뷰, 상점 창, 빛기둥 캡처 육안 확인(1차 나무 겹침·빛기둥 흐림 수정). SHOP/LOOTFX PASS, OVERALL PASS exit 0. 실제 창 조작은 미확인 |
