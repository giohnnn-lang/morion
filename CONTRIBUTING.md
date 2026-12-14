# Contributing to MORION

Thank you for your interest in contributing to MORION!

## Getting Started
1. Install **Unity 6000.6.12f1** (with Windows Standalone / WebGL modules).
2. Fork this repository and create a feature branch from main.
3. Open the MORION/ directory in Unity Hub and load Assets/Scenes/MorionPrototype.unity.

## Making Changes
- Follow the design and QA guidelines in MORION_QA_STANDARD.md and MORION_TECH_STACK.md.
- Keep ScriptableObject classes in separate files (one class per .cs file) to avoid Unity asset serialization issues.
- Run the headless self-test suite before opening a Pull Request to verify core systems (save/load, skills, minimap, potions, combat).
- Do not add third-party assets or code without a clear OSI-approved license recorded in MORION_LICENSES.md.

## Pull Requests
- Keep PRs focused on a single feature or bug fix.
- Include a short description of what changed and how you tested it.
- Reference any related issue number (e.g., Fixes #2).