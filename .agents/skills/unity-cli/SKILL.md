---
name: unity-cli
description: Find Unity CLI commands and diagnose editor connections.
---

Identify root and editor version from repository and `ProjectSettings/ProjectVersion.txt`. For physgame follow [project connection steps](../../../Docs/Protocols.md#unity). Check `unity --version`. Source review needs no editor.

For running editors use [Unity Pipeline](../unity-pipeline/SKILL.md). Match path and version via `unity pipeline editors --json`. If Safe Mode, dialogs, or others’ unsaved scenes block work, leave the editor untouched and report the obstacle. Never commit connection tokens or `Library` files.

- Built-ins — `unity commands --grep <keyword>`
- Live editor — `unity command --query <keyword>`, then `unity command <group>`. Check descriptions and effects.
- Reload — verify state before retrying. For reload tests use `--async-tests true` and poll `unity command test status`.
- Finish — `unity command console status`. Report verified behavior and gaps in the language for the audience.

Consult relevant [CLI reference](https://github.com/Unity-Technologies/skills/tree/e1193de643289528359b5a59369f51e9ec9e2db5/skills/unity-cli/references) sections as needed.
