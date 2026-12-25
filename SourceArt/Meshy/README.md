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
| Air clip, tried and dropped (library action 503 "Fall 2": a face-down skydiving pose, its preview is filmed from above) | animate | `01a2a846-0c72-7340-b9a5-703c1a97e18c` | 3 |

Concept prompt: an original toy-like cartoon robot, squat dented copper-orange tin barrel body with
teal trim and rivets, dome head with a single large amber glass lens, a small three-blade propeller
on a stalk, mitten clamp hands, big rounded teal boots, plain grey background, A-pose.

Model: 12,148 triangles, one 2k base colour texture. Imported files live in `Assets/Game/Art/Hero/`.

## Scenery, pickups and enemy (2026-12-24)

15 models in one style, each from a concept image (text-to-image, `gpt-image-2-5-flare`, 9 credits) turned
into a model (image-to-3d, smart topology on `meshy-t2`, texture `meshy-n1`, 15 credits): 360 credits.
Prompts are in `props/prompts.tsv`, concept images in `props/<name>/concept/`. The downloaded model
folders (`props/<name>/model/`) are not committed; the FBX and a reduced texture are in
`Assets/Game/Art/Props`. Fetch the originals again with `meshy image-to-3d get <model task> -o <dir> --all-assets`.

| Name | Concept image task | Model task |
|---|---|---|
| `island_base` | `01a2a83d-133b-735a-a422-43a786f087c9` | `01a2a83e-cd5f-71e7-af5a-fdbd23484305` |
| `tree_round` | `01a2a83d-19ed-7290-ae4e-ea92096c4348` | `01a2a83e-d7e8-739d-be5a-c13f6533fd55` |
| `tree_pine` | `01a2a83d-2082-770a-a660-a962965e0ec9` | `01a2a83e-e33a-7209-9fb4-6228ab760420` |
| `rocks` | `01a2a83d-276b-73f0-8dd1-0b82aa9e464d` | `01a2a83e-ebce-7078-a8e0-b842e46c94d8` |
| `bush` | `01a2a83d-2d9b-75f4-a2cc-c49cf6c894c1` | `01a2a83e-f52a-745e-83d6-800f82994ccf` |
| `gear` | `01a2a83d-3389-7756-8f3a-b24e651529a5` | `01a2a83e-fee9-723e-9b4d-813019e33acc` |
| `power_cell` | `01a2a83d-39cb-71f2-b964-ea0467560883` | `01a2a83f-0809-70a5-b921-356c109d1f50` |
| `checkpoint_lamp` | `01a2a83d-4072-7660-9f5f-c19336c7f211` | `01a2a83f-11ea-706d-a99a-a8e0bc4e0427` |
| `beacon_tower` | `01a2a83d-46fd-77ab-8a76-ff5d26bace25` | `01a2a83f-1a80-7259-9ef7-8a8c6225d381` |
| `rust_bug` | `01a2a83d-4d4e-7763-a292-889501010407` | `01a2a83f-238e-73fa-b414-9efc95997bcf` |
| `crate` | `01a2a83d-f8aa-70c4-9610-c454cb3b6d92` | `01a2a83f-2d0a-75d4-89de-0037c0989d38` |
| `hover_platform` | `01a2a83d-fe92-75da-848a-3136be010d41` | `01a2a83f-37d9-75a2-8482-7afd4b7b98f1` |
| `scrap_pile` | `01a2a83e-047a-7029-be80-3aa737305196` | `01a2a83f-40fe-7059-bdc9-43542f82239a` |
| `windmill` | `01a2a83e-0aa1-743d-8178-98ac84d41aa4` | `01a2a83f-4a00-726e-a9c6-88b2112c827a` |
| `stone_slab` (added later, 24 credits) | `01a2a847-50af-74a9-ba4d-369d3932370a` | `01a2a847-fbcb-71bf-b856-1bbf30dcc07a` |
| `bounce_pad` | `01a2a875-f541-7140-a806-7af7cbb1da52` | `01a2a878-6d22-721a-a220-daffcdb3f354` |
| `sweeper_hub` | `01a2a875-fb64-76bf-9dfa-b88a27a83632` | `01a2a878-78a7-7167-87a6-ba60b1489d69` |
| `sweeper_arm` | `01a2a876-0194-772e-a357-ad473867f7bb` | `01a2a878-82b5-75b7-83e3-cb5dc7b54141` |
| `bell` | `01a2a904-d814-73de-864b-9a402173db5a` | `01a2a905-bf2c-7081-bf46-adb8cdc63112` |
| `phase_slab` | `01a2a904-e06c-742e-b169-f9a6888a591d` | `01a2a905-c7f8-7503-8b9c-cfb54fc37bff` |
| `windmill_tower` | `01a2a914-0c7b-752f-8dd5-a1b28c49fe80` | `01a2a915-2698-730d-8df0-ade663730b67` |
| `windmill_rotor` | `01a2a914-1522-7663-9444-c493564efbd4` | `01a2a915-315f-737a-9066-a1eacedb4589` |
| `bug_body` | `01a2a91b-99b5-704f-8f75-1a85e35afcc4` | `01a2a91d-31a1-7402-a252-0da9bd05e626` |
| `bug_body_spiked` | `01a2a91b-a18d-76b3-99cb-6c381cf36b79` | `01a2a91d-3da2-70c9-9a24-d43e5a712c49` |
| `bug_leg` | `01a2a91b-a8ea-77b8-8a13-289c615d1333` | `01a2a91d-4986-71a6-9510-3eb59f84ce7c` |
| `catwalk` | `01a2a930-357f-73dd-8657-69458754c572` | `01a2a932-a658-71db-af62-bf01d9b63b4b` |
| `steam_vent` | `01a2a930-3c42-704d-8202-0fa90c6c58ab` | `01a2a932-afb2-7015-a1e2-1ac4e540b6fd` |
| `flame_nozzle` | `01a2a930-4289-7527-bf8f-64ce9e95b036` | `01a2a932-b820-7540-bd88-d9e0d94a0b95` |
| `furnace` | `01a2a930-4822-703c-9d37-44eb54a43a91` | `01a2a932-c044-70a0-9dce-125d89605a85` |
| `chimney` | `01a2a930-4db5-719a-89a8-2548f850be4c` | `01a2a932-c9df-77bf-b02d-098022e38587` |
| `ingot_stack` | `01a2a930-530c-739a-88f0-e5e94d69e903` | `01a2a932-d27c-72b1-90f8-09ddbefea30a` |
| `pipe_cluster` | `01a2a930-58e8-7635-af82-576dd88a93b9` | `01a2a932-dd06-74a9-8400-86289597e4a0` |
| `valve` | `01a2a98c-1c32-71c4-9d94-72e17312cdc1` | `01a2a991-8031-7610-9bff-f43871d7f012` |
| `ingot_cart` | `01a2a98c-228a-71d6-aec9-b5e0e8d2f16e` | `01a2a991-8a0e-7261-aee0-b4a15dfa8268` |
| `heart` | `01a2ab9a-d487-72ff-bec8-c49ff1b6791c` | `01a2ab9d-bef2-7634-ac2e-0e1251cd5a95` |
| `cloud` | `01a2ab9a-dd88-755a-95f5-619b088bbb98` | `01a2ab9d-cc5f-7484-9ce1-c4629297f3bc` |
| `pipe_straight` | `01a2ab9a-e66c-7560-a433-2a841d60bb1b` | `01a2ab9d-db37-717a-b1c3-0602cf112ac1` |
| `pipe_elbow` | `01a2ab9a-efec-726c-a6d2-5a359d70a554` | `01a2ab9d-e7e0-7546-925b-b1c45ee95e9d` |
| `pipe_tee` | `01a2ab9a-f987-71f0-9308-dd2223c5827f` | `01a2ab9d-f54b-764b-91a5-213e8fe153e3` |
| `pipe_cross` | `01a2ab9b-0340-7280-bf0c-0f192082a662` | `01a2ab9e-0233-76a3-8aa2-e8aebcfc0dd0` |
| `rail_track` | `01a2ab9b-0d51-7176-966e-223169cd8980` | `01a2ab9e-0ec6-756b-b17e-245877c75fed` |
| `mirror` | `01a2ab9b-16c0-7087-941c-43f64e4aa955` | `01a2ab9e-1d33-765f-8208-d200f5465e0b` |
| `beam_lamp` | `01a2ab9b-1db6-713c-849b-89385eb3ff2b` | `01a2ab9e-2bd2-706a-9012-cd1e36c6ec76` |
| `beam_crystal` | `01a2ab9b-261f-7177-ae90-2f978788e695` | `01a2ab9e-38f0-713d-b643-f795c47fcc18` |
| `prism` | `01a2ab9d-4675-720f-a44e-7239f93ab8bb` | `01a2aba0-f025-724f-a9f2-a106ecebf512` |
| `alarm_lamp` | `01a2ab9b-38e7-7358-9048-45a22d6750f2` | `01a2ab9e-4559-760f-aa00-9e8d00880dc4` |
| `tesla_coil` | `01a2ab9b-4206-7396-9218-d218e213486f` | `01a2ab9e-5013-75b3-9b19-facff401fd86` |
| `storm_lantern` | `01a2ab9b-4b50-75db-9eca-69f7965c09bd` | `01a2ab9e-5edb-75b1-ab7b-1b19b45c7e7f` |
| `crystal_cluster` | `01a2ab9b-54b7-77d5-9e80-02fcae191def` | `01a2ab9e-6b05-75c5-800d-e02e7f00e8b4` |
| `weather_vane` | `01a2ab9b-5e6d-71fd-ae40-a2db91c4c3d4` | `01a2ab9e-77dd-75e0-95c6-eb31ae5f4c69` |
| `storm_tree` | `01a2ab9d-5283-701d-888b-0a8c9ffc0d25` | `01a2aba0-fce5-7419-9888-dc2f03cf0e69` |

The spring pad and the two sweeper parts (72 credits) were added with the finishing pass; the bell and the white
puzzle tile (48 credits) after the owner's first play of the published game. The tile is white on purpose:
the builder tints it red, blue, yellow, green or violet through the material. The windmill tower and rotor
(48 credits) replace the one-piece `windmill` so that the rotor can turn; the rotor concept used a straight
front view instead of the three-quarter view in STYLE. The bug is built from parts (72 credits): a body
without legs, a spiked body, and one leg used six times and moved by `RustBug`, because Meshy rigs only
humanoids. The one-piece `rust_bug` stays as the fallback. Seven more (168 credits) are the scenery and
pieces of level 2, Furnace Night. The valve wheel and the ingot cart (48 credits) came with its puzzles:
the cart is plain grey on purpose, and its texture in `Assets` is made fully grey (512 px, contrast
stretched) so that the builder can paint one model red, yellow and blue through the material.

Seventeen more (408 credits, 2026-12-25) came when the owner opened the whole Meshy balance for polish. Seven finish
levels 1 to 3: the heart lamp (the HUD's heart is a render of it, and its concept is a straight front view), the cloud,
four pipe pieces and a length of rail track. The pipe pieces are light grey on purpose and their textures in `Assets`
are made fully grey, so that the builder paints one model as a dry copper pipe and as a live glowing one. The builder
places them by measured numbers (`PipePlate`): the straight piece runs along x; the elbow lies in the xy plane with its
ends facing -x and -y and their centre lines crossing at (0.167, 0.239); the cross lies in the xy plane. A tee is built
from two straight pieces, because the tee model's branch is not the length of its run; `pipe_tee` is not placed anywhere.
Ten are the look and the puzzle pieces of level 4 (mirror, lamp, crystal, prism, alarm lamp, tesla coil, storm lantern,
crystal cluster, weather vane, storm tree). Pipes, rail and cloud were made at a lower triangle target (1,500 and 1,200)
because they are placed many times.

Every concept prompt is the subject from `props/prompts.tsv`, then this style line:
"Stylized cartoon video game asset, chunky toy-like shapes, hand-painted look, saturated cheerful colours.
Single object, centred, whole object visible, three-quarter view from slightly above, plain light grey
background, soft even studio light, no cast shadow on the ground, no text."

## Hero jump and celebration clips (2026-12-24)

Two more clips on the hero rig (`meshy animate create --rig-task-id 01a2a638-66c7-7134-ad1e-89967222ff8f --action-id N`,
3 credits each), downloaded with `meshy download --resource animate --task-id <id> --asset result.animation_fbx_url -o <file>`:

| File | Action | Task |
|---|---|---|
| `Assets/Game/Art/Hero/Hero_Jump.fbx` | 466 Regular Jump | `01a2a876-0715-7061-a6f9-2cfbd032f30d` |
| `Assets/Game/Art/Hero/Hero_Win.fbx` | 61 Happy Jump Male | `01a2a876-0c96-768f-b3fe-234bfab9168d` |
| `Assets/Game/Art/Hero/Hero_Hover.fbx` | 568 Swim Idle (treading water, played while hovering) | `01a2a919-74b9-769f-b24e-90bc46f4b179` |
| `Assets/Game/Art/Hero/Hero_Hit.fbx` | 178 Hit Reaction (2026-12-25; played from a hit until the hero lands) | `01a2abc2-1f1a-73f4-94a8-7686608f01ed` |

The jump clip is not played: the animator scrubs it by the hero's vertical speed (rise at 30% of the clip,
apex at 44%, coming down at 52%). The celebration plays on the win card.
