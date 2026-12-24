# Meshy sources

Everything here was generated with the Meshy CLI (0.8.7) on 2026-12-23/24. Files can be fetched
again from the task ids while Meshy keeps the tasks; GLB copies are not committed.

## Hero ("Pip", the Tinker Trek robot)

| Stage | Resource | Task id | Credits |
|---|---|---|---|
| Concept image | text-to-image (`gpt-image-2-5-flare`, a-pose, 1:1) | `01a2a625-6979-7333-8699-1d66dfef15d1` | 9 |
| Model | image-to-3d (smart topology, 12,000 target, texture `meshy-n1`, a-pose) | `01a2a627-9609-77a0-80df-f8a24811d5e6` | 15 |
| Rig | rigging (height 1.0 m), bundles walk and run clips | `01a2a638-66c7-7134-ad1e-89967222ff8f` | 5 |
| Idle clip, first try (a crouched stance, not used) | animate (library action 0) | `01a2a7e0-1c62-7340-a7d3-9d02bdc47018` | 3 |
| Idle clip (in use) | animate (library action 243, "Idle 3") | `01a2a7e5-7f41-75bc-bafe-3ad82818a3cd` | 3 |

Concept prompt: an original toy-like cartoon robot, squat dented copper-orange tin barrel body with
teal trim and rivets, dome head with a single large amber glass lens, a small three-blade propeller
on a stalk, mitten clamp hands, big rounded teal boots, plain grey background, A-pose.

Model: 12,148 triangles, one 2k base colour texture. Imported files live in `Assets/Game/Art/Hero/`.
