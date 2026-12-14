# MORION (모리온)

An open-source 3D fantasy adventure RPG built with **Unity 6 (6000.6.12f1) / URP** and C#, featuring an automated headless self-test suite and a modular ScriptableObject-driven architecture.

> **Explore → Fight → Loot → Grow → Equip → Challenge**

## Key Features
- **Combat & 8-Skill System**: Combo attacks, dodge, jump, and 8 ScriptableObject-backed skills (Whirlwind Slash, Power Slash, Fireball, Multi Arrow, Ice Nova, Holy Light, Shadow Dash, Guard Barrier) with MP, cooldowns, and level unlocks.
- **World & Atmosphere**: Day/night cycle with dynamic night torch flicker, procedural rain weather system, west zone expansion with monsters and landmarks, and edge-clamped minimap markers with player heading.
- **RPG Core**: Inventory & equipment (quality/tint), red/blue potion drops and usage (R/F), boss HP bar UI, XP/leveling/gold, chest interaction, and JSON save/load roundtrip (F5/F9).
- **Graphics & Settings**: URP bloom/vignette volume, graphics quality cycling, resolution switcher, and fullscreen toggle.
- **Automated Headless Self-Tests**: Built-in verification tests covering level-up, save/load roundtrip, skills, minimap, dust FX, boss bar, and potions.

## Quick Start
1. Install **Unity 6000.6.12f1** via Unity Hub.
2. Clone the repository:
   ```bash
   git clone https://github.com/giohnnn-lang/morion.git
   ```
3. Open the MORION/ folder in Unity Hub.
4. Open Assets/Scenes/MorionPrototype.unity and press **Play**.

### Controls
- WASD Move | Shift Sprint | Space Dodge | Alt Jump
- Left Click Attack | 1–8 Skills | R / F Potions
- E Interact | F5 Quick Save | F9 Quick Load

## Documentation
- [MORION_MASTER_PLAN.md](MORION_MASTER_PLAN.md) — Project architecture and milestones
- [MORION_GAME_DESIGN.md](MORION_GAME_DESIGN.md) — Core gameplay and combat design
- [MORION_TECH_STACK.md](MORION_TECH_STACK.md) — Engine, packages, and build setup
- [MORION_PROGRESS.md](MORION_PROGRESS.md) — Development log and completed goals
- [CONTRIBUTING.md](CONTRIBUTING.md) — How to contribute
- [SECURITY.md](SECURITY.md) — Security policy

## License
Distributed under the [MIT License](LICENSE). See [MORION_LICENSES.md](MORION_LICENSES.md) for asset and third-party license tracking.