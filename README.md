# 3D Game Project: A00327279 | Border Isolation
3D Vertical Slice of a game, I created a new repo for the Unity Project because my old project files kept crashing and broke my old repo.

## What you do

- Inspect nine survivors across three shifts. Examine symptoms and decide who to admit or reject.
- Use the guard office terminal to manage food, medicine, camp stability and vaccine research. Buy a medical scanner to check for elevated temperatures.
- Recover optional supplies from the street, evade the infected and return to the protected camp to heal.
- Follow radio updates and action-based morning, evening and night transitions. Complete Day 3 with **100% vaccine research** and **camp stability above zero** to win. The campaign has four possible endings.

## Controls

| Input | Action |
| --- | --- |
| WASD or arrow keys | Move |
| Mouse | Look |
| Left Shift | Sprint |
| E | Interact or examine |
| 1 / 2 | Admit / reject |
| 3 | Equip or holster the purchased scanner |
| Left mouse button | Scan while equipped |
| H | Heal with available medicine while inside the protected camp |
| Escape | Pause, resume or close the active terminal panel |

## Performance

The PC renderer uses URP Forward+ and the SRP Batcher. The game reuses materials and audio sources, uses simple colliders and a baked street NavMesh, and spaces out zombie route calculations. Long stereo audio streams while short cues decompress on load.
