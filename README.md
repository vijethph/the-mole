<div align="center">
	<h2>False Alarm</h2>
	<p>A top-down stealth puzzle game built with Unity.</p>
</div>

## About The Project

**False Alarm** is a single-player stealth/puzzle game where you control two
roles:

- **Thief**: moves through rooms, avoids detection, opens safes, and escapes.
- **Mole**: operates room systems from an admin view to support the thief.

The core tension comes from trust management, guard behavior, and deterministic
equipment malfunctions.

## Built With

- **Unity** `2022.3.62f3` (LTS)
- **URP** `14.0.12`
- **Cinemachine** `2.10.6`
- **TextMeshPro** `3.0.7`

## Repository Overview

Main folders in this repository:

- `Assets/` - game scenes, scripts, prefabs, art, audio, UI, ScriptableObjects
- `Packages/` - Unity package manifest and lock file
- `ProjectSettings/` - Unity project configuration

## Getting Started

### Prerequisites

- Unity Hub
- Unity Editor `2022.3.62f3`
- Git

### Installation

1. Clone this repository.
2. Open the project with Unity Hub using Unity `2022.3.62f3`.
3. Wait for package import and script compilation to finish.
4. Open a scene from `Assets/Scenes/` and press Play.

## Gameplay Summary

- Switch between characters to coordinate stealth actions.
- Avoid guard and camera detection while progressing through floors.
- Manage trust carefully when issuing mole actions.
- Open the safe and reach the exit to complete each floor.

## Controls

- `WASD` / Arrow keys: Move thief
- `Left Shift`: Sprint
- `E`: Interact
- `Space`: Knockout (when valid)
- `Tab`: Switch active character

## Development Notes

- License: Apache License 2.0 (`LICENSE`)

## Contributing

Contributions are welcome.

1. Fork the project.
2. Create a feature branch.
3. Commit your changes.
4. Open a pull request.

## Contact

- Repository: `https://github.com/vijethph/false-alarm`
