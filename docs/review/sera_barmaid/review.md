# Review — aika-s-shirt-20261210-154156

Recipe `char_from_2d`; source `..\NpcDemoUnity\ArtSource\raw\flashcycling2\sorted\1_clean\pictures\Aika_S_Shirt\Aika_S_Shirt.png` (redistributable: no).

## 00_cutout — Remove props with SAM ViT-H (optional)
status **approved**, decided by **auto** (`approve`).

metrics:
- `removed_regions`: 0
- `skipped`: True

## 01_prep — Prep reference (trim + square)
status **approved**, decided by **auto** (`approve`).

metrics:
- `source_size`: `[1800, 3100]`
- `trimmed_size`: `[1655, 2997]`
- `has_alpha`: False
- `aspect_h_over_w`: 1.811

## 02_body — MPFB body from params against the reference backdrop
status **approved**, decided by **you** (`approve`).

metrics:
- `verts`: 19158
- `skipped_count`: 0
- `skipped_assets`: `[]`
- `height_m`: 1.695
- `macros`: `{"gender": 0.0, "age": 0.5, "muscle": 0.5, "weight": 0.45, "proportions": 0.5, "height": 0.45, "cupsize": 0.7, "firmness": 0.5}`

![02_body drawing](review/02_body__drawing.png)

![02_body front](review/02_body__front.png)

![02_body side](review/02_body__side.png)

## 03_face — Face sliders (MPFB)
status **approved**, decided by **you** (`pass`).

![03_face front](review/03_face__front.png)

![03_face side](review/03_face__side.png)

![03_face top](review/03_face__top.png)

## 04_clothing — Clothing and hair: MPFB library or body-derived (D-014)
status **approved**, decided by **you** (`done`).

![04_clothing front](review/04_clothing__front.png)

![04_clothing side](review/04_clothing__side.png)

![04_clothing top](review/04_clothing__top.png)

## 05_fit_weights — Garment fit, weights, delete-groups
status **approved**, decided by **you** (`pass`).

![05_fit_weights front](review/05_fit_weights__front.png)

![05_fit_weights side](review/05_fit_weights__side.png)

![05_fit_weights top](review/05_fit_weights__top.png)

## 06_rig_export — game_engine rig, face shape keys, FBX with locked Unity settings
status **approved**, decided by **auto** (`approve`).

metrics:
- `triangles`: 40536
- `tri_budget`: 60000
- `over_budget`: False
- `meshes`: `["Human", "Human.cortu_short_messy_hair", "Human.cortu_t-bar", "Human.eyebrow001", "Human.eyelashes01", "Human.high-poly", "Human.teeth_base", "Human.toigo_basic_tucked_t-shirt", "Human.toigo_wool_pants", "Human.tongue01"]`
- `bones_total`: 53
- `bones_exported`: 53
- `humanoid_map`: `{"Hips": "pelvis", "Spine": "spine_01", "Chest": "spine_02", "UpperChest": "spine_03", "Neck": "neck_01", "Head": "head", "LeftShoulder": "clavicle_l", "LeftUpperArm": "upperarm_l", "LeftLowerArm": "lowerarm_l", "LeftHand": "hand_l", "RightShoulder": "clavicle_r", "RightUpperArm": "upperarm_r", "RightLowerArm": "lowerarm_r", "RightHand": "hand_r", "LeftUpperLeg": "thigh_l", "LeftLowerLeg": "calf_l", "LeftFoot": "foot_l", "LeftToes": "ball_l", "RightUpperLeg": "thigh_r", "RightLowerLeg": "calf_r", "RightFoot": "foot_r", "RightToes": "ball_r"}`
- `humanoid_problems`: `[]`
- `humanoid_ok`: True
- `shape_keys`: 67
- `visemes`: `["viseme_aa", "viseme_CH", "viseme_DD", "viseme_E", "viseme_FF", "viseme_I", "viseme_kk", "viseme_nn", "viseme_O", "viseme_PP", "viseme_RR", "viseme_sil", "viseme_SS", "viseme_TH", "viseme_U"]`
- `arkit_count`: 52
- `height_m`: 1.563
- `fbx_bytes`: 4208028
- `rigged_assets`: `["Human.cortu_short_messy_hair", "Human.cortu_t-bar", "Human.eyebrow001", "Human.eyelashes01", "Human.high-poly", "Human.teeth_base", "Human.toigo_basic_tucked_t-shirt", "Human.toigo_wool_pants", "Human.tongue01"]`
- `skipped_assets`: `[]`
- `shrunk_delete_masks`: `{}`
- `skipped_count`: 0
- `max_influences`: 4
- `rom_poses`: 14

![06_rig_export arms_out](review/06_rig_export__arms_out.png)

![06_rig_export arms_overhead](review/06_rig_export__arms_overhead.png)

![06_rig_export bend_forward](review/06_rig_export__bend_forward.png)

![06_rig_export elbows_bent](review/06_rig_export__elbows_bent.png)

![06_rig_export knee_bend](review/06_rig_export__knee_bend.png)

![06_rig_export leg_forward](review/06_rig_export__leg_forward.png)

![06_rig_export leg_out](review/06_rig_export__leg_out.png)

![06_rig_export look_up](review/06_rig_export__look_up.png)

![06_rig_export nod_forward](review/06_rig_export__nod_forward.png)

![06_rig_export reach_forward](review/06_rig_export__reach_forward.png)

![06_rig_export tilt_left](review/06_rig_export__tilt_left.png)

![06_rig_export turn_left](review/06_rig_export__turn_left.png)

![06_rig_export twist_torso](review/06_rig_export__twist_torso.png)

![06_rig_export wrists](review/06_rig_export__wrists.png)

## 07_preview — Animation preview: Quaternius UAL clips retargeted onto the rig
status **approved**, decided by **auto** (`approve`).

metrics:
- `clips`: `{"Idle_Loop": {"frames": 61, "min_toe_z": 0.004, "min_hand_x_l": 0.241}, "Walk_Loop": {"frames": 65, "min_toe_z": 0.003, "min_hand_x_l": 0.186}, "Idle_Talking_Loop": {"frames": 71, "min_toe_z": 0.004, "min_hand_x_l": 0.05}, "Yes": {"frames": 61, "min_toe_z": 0.002, "min_hand_x_l": 0.109}, "Idle_No_Loop": {"frames": 61, "min_toe_z": 0.004, "min_hand_x_l": 0.241}, "Idle_FoldArms_Loop": {"frames": 61, "min_toe_z": 0.004, "min_hand_x_l": -0.114}, "Interact": {"frames": 49, "min_toe_z": 0.004, "min_hand_x_l": 0.089}, "PickUp_Table": {"frames": 21, "min_toe_z": 0.004, "min_hand_x_l": -0.221}, "Consume": {"frames": 33, "min_toe_z": 0.004, "min_hand_x_l": 0.191}, "Walk_Carry_Loop": {"frames": 97, "min_toe_z": -0.022, "min_hand_x_l": 0.128}, "Sitting_Enter": {"frames": 32, "min_toe_z": 0.004, "min_hand_x_l": 0.143}, "Sitting_Idle_Loop": {"frames": 41, "min_toe_z": 0.015, "min_hand_x_l": 0.154}, "Sitting_Talking_Loop": {"frames": 71, "min_toe_z": 0.015, "min_hand_x_l": 0.115}, "Sitting_Exit": {"frames": 26, "min_toe_z": 0.004, "min_hand_x_l": 0.15}}`
- `min_toe_z`: -0.022
- `idle_min_hand_x_l`: 0.241
- `libraries`: `["UAL1_Standard.glb", "UAL2_Standard.glb"]`
- `frames`: 802
- `scene`: `{"armatures": 2, "mannequin_x": -1.0}`

![07_preview consume_f1](review/07_preview__consume_f1.png)

![07_preview consume_f2](review/07_preview__consume_f2.png)

![07_preview consume_f3](review/07_preview__consume_f3.png)

![07_preview idle_foldarms_loop_f1](review/07_preview__idle_foldarms_loop_f1.png)

![07_preview idle_foldarms_loop_f2](review/07_preview__idle_foldarms_loop_f2.png)

![07_preview idle_foldarms_loop_f3](review/07_preview__idle_foldarms_loop_f3.png)

![07_preview idle_loop_f1](review/07_preview__idle_loop_f1.png)

![07_preview idle_loop_f2](review/07_preview__idle_loop_f2.png)

![07_preview idle_loop_f3](review/07_preview__idle_loop_f3.png)

![07_preview idle_no_loop_f1](review/07_preview__idle_no_loop_f1.png)

![07_preview idle_no_loop_f2](review/07_preview__idle_no_loop_f2.png)

![07_preview idle_no_loop_f3](review/07_preview__idle_no_loop_f3.png)

![07_preview idle_talking_loop_f1](review/07_preview__idle_talking_loop_f1.png)

![07_preview idle_talking_loop_f2](review/07_preview__idle_talking_loop_f2.png)

![07_preview idle_talking_loop_f3](review/07_preview__idle_talking_loop_f3.png)

![07_preview interact_f1](review/07_preview__interact_f1.png)

![07_preview interact_f2](review/07_preview__interact_f2.png)

![07_preview interact_f3](review/07_preview__interact_f3.png)

![07_preview pickup_table_f1](review/07_preview__pickup_table_f1.png)

![07_preview pickup_table_f2](review/07_preview__pickup_table_f2.png)

![07_preview pickup_table_f3](review/07_preview__pickup_table_f3.png)

![07_preview sitting_enter_f1](review/07_preview__sitting_enter_f1.png)

![07_preview sitting_enter_f2](review/07_preview__sitting_enter_f2.png)

![07_preview sitting_enter_f3](review/07_preview__sitting_enter_f3.png)

![07_preview sitting_exit_f1](review/07_preview__sitting_exit_f1.png)

![07_preview sitting_exit_f2](review/07_preview__sitting_exit_f2.png)

![07_preview sitting_exit_f3](review/07_preview__sitting_exit_f3.png)

![07_preview sitting_idle_loop_f1](review/07_preview__sitting_idle_loop_f1.png)

![07_preview sitting_idle_loop_f2](review/07_preview__sitting_idle_loop_f2.png)

![07_preview sitting_idle_loop_f3](review/07_preview__sitting_idle_loop_f3.png)

![07_preview sitting_talking_loop_f1](review/07_preview__sitting_talking_loop_f1.png)

![07_preview sitting_talking_loop_f2](review/07_preview__sitting_talking_loop_f2.png)

![07_preview sitting_talking_loop_f3](review/07_preview__sitting_talking_loop_f3.png)

![07_preview walk_carry_loop_f1](review/07_preview__walk_carry_loop_f1.png)

![07_preview walk_carry_loop_f2](review/07_preview__walk_carry_loop_f2.png)

![07_preview walk_carry_loop_f3](review/07_preview__walk_carry_loop_f3.png)

![07_preview walk_loop_f1](review/07_preview__walk_loop_f1.png)

![07_preview walk_loop_f2](review/07_preview__walk_loop_f2.png)

![07_preview walk_loop_f3](review/07_preview__walk_loop_f3.png)

![07_preview yes_f1](review/07_preview__yes_f1.png)

![07_preview yes_f2](review/07_preview__yes_f2.png)

![07_preview yes_f3](review/07_preview__yes_f3.png)
