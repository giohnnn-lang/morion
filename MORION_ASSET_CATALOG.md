# MORION ASSET CATALOG

## 방침 (2026-12-10 사용자 지시)
처음 제작할 때부터 배경·몬스터·장비·캐릭터 **전부 초고퀄리티 원본**으로 확정한다. 저품질 임시본으로 때우지 않는다.
- Tripo HD detailed 등급으로 생성 (플랜 허용 최고: 텍스처 detailed 4K, extreme 8K는 권한 없음)
- 게임 적용본은 원본을 보존하고 리메시/LOD로 별도 제작 (원본 훼손 금지)

## 에셋 목록
| ID | 에셋 | 도구/등급 | 상태 | 비고 |
|---|---|---|---|---|
| A-001 | 여성 주인공 원본 | Tripo HD v3.5 detailed, 2M faces, 4K PBR | ✅ GENERATED | model 01a25dfa-4ed1-76bc-8dc2-16a940d782f5, task 01a25df7-... 성공. extreme(8K)는 플랜 권한 거부로 detailed(4K) 채택 |
| A-002 | 주인공 리깅(biped) | Tripo rig | ✅ GENERATED | rigged model 01a25dff-19d8-73b2-bd70-114c3e45ba28 (78본: 손가락·눈·얼굴 포함) |
| A-003 | 기본 모션 세트 | Tripo 프리셋+텍스트모션 리타겟 → HeroineClips 추출 (Art/Heroine/Clips/*.anim) | ✅ INTEGRATED (8/14) | idle/walk/run/slash + jump/hurt(프리셋), dodge/death(텍스트모션: 앞구르기/쓰러짐). HeroineClips로 독립 .anim 추출해 컨트롤러 배선(Jump/Dodge/Hurt 트리거, IsDead). flip/fall 프리셋은 동작이 맞지 않아 폐기 |
| A-003b | 주인공 Unity 통합본 | FBX 59.9MB + 4K 텍스처 | ✅ INTEGRATED | 씬 HeroineHD, 1.65m, Animator 배선, 전/후면 렌더 검수. 게임용 리메시는 다음 단계 (원본 보존) |
| A-004 | 몬스터 1종(슬라임계열) | Tripo HD | PLANNED | 주인공 검수 통과 후 |
| A-005 | 기본 무기(목검)·방패 | Tripo HD 분리형 | PLANNED | 장비 교체 구조 전제 |
| A-006 | 마을/필드 배경 핵심 오브젝트 | Tripo HD + Blender | PLANNED | 수직 슬라이스 구역부터 |
| A-007 | 보스 슬라임킹 | Tripo HD detailed 98만 tris, 4K PBR | ✅ INTEGRATED | 던전 아레나 배치, 젤리 펄스+Boss AI, Preview_dungeon.png 검수 |
| A-008 | 마을 집 HD | Tripo HD detailed, 4K PBR | ✅ INTEGRATED | 3채 배치(5.5m), 구 테스트집 비활성화, Preview_village.png 검수 |
| A-009 | 방패 HD (장비) | Tripo HD detailed, 4K PBR | ✅ INTEGRATED | 등에 휴대, 착용 시 EquipShieldHD 활성화, Preview_shield.png 검수 |
| A-010 | 몬스터: 풀숲 여우 | Tripo HD detailed | ✅ INTEGRATED | 필드 배치, 바운스 애니메이션, HP70/XP30 |
| A-011 | 몬스터: 버섯 도령 | Tripo HD detailed | ✅ INTEGRATED | 필드 배치, 바운스 애니메이션, HP55/XP24 |
| A-012 | 무기:HD 롱소드 | Tripo HD detailed | ✅ INTEGRATED | R_Hand 본체 부착(휴대 자세), Preview_sword.png 검수 |
| A-013 | 직업 데이터 2종 (검사/마법사) | 자체 SO (Resources/MorionJobs) | ✅ INTEGRATED | Tab 전환, 직업별 스탯·성장·허용 스킬·배율, SaveData JobId 연동 |
| A-014 | 디시메이션 게임용 메쉬 (주인공·보스·여우·버섯·집) | 자체 LODBuilder + Blender 4.5 Collapse (Art/Decimated) | ✅ INTEGRATED | 주인공 8만, 보스 7.5만, 여우 4만, 버섯 4만, 집 6만 tris (UV 이음부 보존). 원본 FBX 보존, 씬은 게임용 메쉬 사용 |
| A-015 | 아이템 아이콘 12종 / 스킬 아이콘 8종 | Gemini(나노바나나) 시트 → slice_icons.py (Resources/MorionIcons, 원본 ArtSource/Gemini) | ✅ INTEGRATED | 인벤토리 그리드·핫바. 희귀도 테두리 = 데이터 등급 |
| A-016 | 주인공 파츠 서브메쉬 + 틴트 머티리얼 | Tripo segment → label_parts.py → HeroineParts (Art/Heroine/Heroine_Tintable.mat, Heroine_tintable.png) | ✅ INTEGRATED | 망토(Torso)·머리핀(Head)·파우치(Accessory) 장비 색 연동 |
| A-017 | 마을 상점 노점 | Tripo HD v3.5 detailed text-to-model → decimate_fbx.py 60k (Art/Village/MorionShopStall_HD_v1.fbx, 원본 ArtSource/TripoShop) | ✅ INTEGRATED | 상인 포포 상점, 카운터 -z(카메라 쪽) |
| A-018 | 상점 데이터 / 드롭 연출 재질 | 자체 SO(Resources/MorionShops), URP Unlit 재질+빛기둥 그라데이션(Resources/MorionLoot) | ✅ INTEGRATED | 장비 8종 가격·품질 |
| A-019 | 필드 나무 | Tripo HD v3.5 detailed → decimate_fbx.py 25k (Art/Village/MorionTree_HD_v1.fbx, 원본 ArtSource/TripoTree) | ✅ INTEGRATED | 18그루, 크기·방향 시드 변형 |
| A-020 | 필드 바위 | Tripo HD v3.5 detailed → decimate_fbx.py 15k (Art/Village/MorionRock_HD_v1.fbx, 원본 ArtSource/TripoRock) | ✅ INTEGRATED | 10개(기존 6 + 추가 4), 크기·방향 시드 변형, Preview_field_rocks*.png |
| A-021 | 보물상자 | Tripo HD v3.5 textured → decimate_fbx.py 20k → split_lid_fbx.py 0.55 (Art/Chest/MorionChest_HD_v1.fbx, 원본 ArtSource/TripoChest) | ✅ INTEGRATED | Base/Lid 분리, 뒷쪽 림 경첩 피벗으로 기존 Interactable 열림 연출 유지. Preview_chest*.png |
| A-022 | NPC 이장 | Tripo HD v3.5 text-to-model → decimate_fbx.py 41k (Art/Villager/MorionVillager_HD_v1.fbx, 원본 ArtSource/TripoVillager2) | ✅ INTEGRATED | 흰머리·콧수염 이장 1.55m, 플레이스홀더 Body/Head 비활성화. Preview_villager_close.png (넓은 밀짚모자 v1은 폐기) |
| A-023 | 풀·꽃 산개 | Tripo HD v3.5 → decimate_fbx.py 1.5k → scatter_merge.py 55개 병합 (Art/Field/MorionGrassScatter_v1.fbx, 원본 ArtSource/TripoGrass) | ✅ INTEGRATED | 단일 메쉬 82k tris/드로우콜 1, 경로·건물·던전 회피 배치, Preview_field_grass*.png |
| A-024 | 덤불 산개 | Tripo HD v3.5 → decimate_fbx.py 2.5k → scatter_merge.py 14개 병합 (Art/Field/MorionBushScatter_v1.fbx, 원본 ArtSource/TripoBush) | ✅ INTEGRATED | 단일 메쉬 35k tris, Preview_field_bushes*.png |
| A-025 | 길 울타리 | Tripo HD v3.5 → decimate_fbx.py 3k (Art/Field/MorionFence_HD_v1.fbx, 원본 ArtSource/TripoFence) | ✅ INTEGRATED | 중앙 길 양쪽 24세그먼트(광장 간격), 세그먼트별 BoxCollider, Preview_fence_close.png |
| A-026 | 상인 포포 | Tripo HD v3.5 text-to-model → decimate_fbx.py 40k (Art/Shop/MorionPopo_HD_v1.fbx, 원본 ArtSource/TripoPopo) | ✅ INTEGRATED | 빨간 두건·앞치마 상인 여성 1.58m, 노점 카운터 뒤(+0.85)에 배치해 간섭 없이 얼굴·어깨 노출. Preview_popo_front/back.png |
| A-027 | 던전 석벽 | Tripo HD v3.5 → decimate_fbx.py 5k → wall_merge.py 둘레 병합 (Art/Dungeon/MorionDungeonWalls_HD_v1.fbx, 원본 ArtSource/TripoDungeonWall) | ✅ INTEGRATED | 15세그먼트 단일 메쉬 74,985 tris, 프리미티브 벽은 충돌체만 유지. Preview_dungeon_hd*.png |
| A-028 | 던전 기둥 | Tripo HD v3.5 → decimate_fbx.py 6k (Art/Dungeon/MorionPillar_HD_v1.fbx, 원본 ArtSource/TripoDungeonPillar) | ✅ INTEGRATED | 아레나 모서리 4개 배치(4.4m), 프리미티브 기둥/캡 렌더러 끔 |
| A-029 | 던전 횃불 | Tripo HD v3.5 → decimate_fbx.py 3k (Art/Dungeon/MorionTorch_HD_v1.fbx, 원본 ArtSource/TripoDungeonTorch) | ✅ INTEGRATED | 3곳 배치(2.6m), 기존 점광원 유지, 프리미티브 폴/불꽃 렌더러 끔 |
| A-030 | 동굴 입구 | Tripo HD v3.5 → decimate_fbx.py 12k (Art/Dungeon/MorionCave_HD_v1.fbx, 원본 ArtSource/TripoCave) | ✅ INTEGRATED | 기존 아치 위치(12,10)에 배치(3.9m), 공 모양 바위 렌더러 끔·충돌체 유지. Preview_cave_hd.png |
| A-031 | 서쪽 표지판 | Tripo HD v3.5 → decimate_fbx.py 4k (Art/Field/MorionSignpost_HD_v1.fbx, 원본 ArtSource/TripoSignpost) | ✅ INTEGRATED | 서쪽 길 입구(-3.4,-4.4)에 배치(1.9m), BoxCollider 포함. Preview_westzone.png |
| A-032 | 초록 슬라임 | Tripo HD v3.1 (원본 ArtSource/TripoSlime) → bake_lowpoly.py 15k + tint_slime.py (Art/Monsters/MorionSlime_HD_v1.fbx) | ✅ INTEGRATED | 필드·서쪽 슬라임 5마리 교체 |
| A-033 | 바닥 텍스처(풀·흙·판석·노이즈) | 자체 제작 Tools/make_ground.py (Art/Ground) | ✅ INTEGRATED | 외부 소스 없음 |

## 금지
- 출처/라이선스 불명 모델·텍스처 사용, 타 게임 에셋 추출, 저해상도 임시본의 정식 채용.
