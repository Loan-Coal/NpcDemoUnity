# Review — aldric-merchant-20261216-225057

Recipe `char_from_2d`; source `inbox\humanoid\aldric_merchant.png` (redistributable: no).

## 00_cutout — Remove props with SAM ViT-H (optional)
status **approved**, decided by **auto** (`approve`).

metrics:
- `removed_regions`: 0
- `skipped`: True

## 01_prep — Prep reference (trim + square)
status **approved**, decided by **auto** (`approve`).

metrics:
- `source_size`: `[1024, 1024]`
- `trimmed_size`: `[1024, 1024]`
- `has_alpha`: False
- `aspect_h_over_w`: 1.0

## 01b_stdgen — StdGEN: layered A-pose character from the squared drawing (body layer to body.obj)
status **approved**, decided by **auto** (`approve`).

metrics:
- `service`: stdgen
- `exit_code`: 0
- `seconds`: 959.9
- `cached`: True
- `cache_key`: 9c0d6ee5fd3c2fabc4fcfa2bdcb2fdf22f889e927e91f3bcf82463b66c010504

## 01c_fit_body — Fit MPFB macros to the StdGEN body and conform its surface
status **approved**, decided by **auto** (`approve`).

metrics:
- `height_m`: 1.75
- `residuals`: `{"hip_w": -0.011919, "hip_d": -0.002119, "waist_w": 0.010897, "waist_d": 0.011674, "chest_d": -0.006355, "head_w": -0.000642}`
- `max_torso_residual_m`: 0.012
- `mean_torso_dist_m`: 0.009
- `max_conform_slope`: 0.4
- `solved_params`: `{"height_m": 1.75, "macros": {"gender": 1.0, "age": 0.65, "race": {"asian": 0.0, "caucasian": 1.0, "african": 0.0}, "weight": 0.125, "proportions": 0.875, "muscle": 0.5}, "conform_strength": 1.0}`
- `mean_surface_dist_m`: 0.001
- `max_surface_dist_m`: 0.013
- `conform_strength`: 1.0
- `bust_profile_rms_m`: 0.006
- `region_dist_m`: `{"chest": 0.00086, "waist": 0.000697, "hips": 0.001761, "arms": 0.001124, "thighs": 0.000867, "calves": 0.001527}`
- `max_region_dist_m`: 0.002
- `pose_deg`: `{"upperarm_l": [3.4, 1.5, 3.0], "upperarm_r": [3.4, -1.5, -3.0], "lowerarm_l": [20.0, -2.0, 24.0], "lowerarm_r": [20.0, 2.0, -24.0], "thigh_l": [5.9, 9.2, -0.2], "thigh_r": [5.9, -9.2, 0.2], "calf_l": [-5.1, -1.4, -0.5], "calf_r": [-5.1, 1.4, 0.5]}`
- `bake_hit_share`: 0.99
- `color_baked`: True
- `humanoid_problems`: `[]`
- `humanoid_ok`: True

![01c_fit_body drawing](review/01c_fit_body__drawing.png)

![01c_fit_body front](review/01c_fit_body__front.png)

![01c_fit_body side](review/01c_fit_body__side.png)

## 01d_outfit_pick — Pick clothes and hair (character settings)
status **approved**, decided by **auto** (`approve`).

metrics:
- `clothes`: 4

## 01e_outfit — StdGEN: the outfit picture to a body layer and a clothing layer (skipped without an outfit)
status **approved**, decided by **auto** (`approve`).

metrics:
- `service`: stdgen
- `exit_code`: 0
- `seconds`: 1076.8
- `cached`: True
- `cache_key`: bb5610b42f71acba75b58a747dcbd160404ebd3c8eac6b43cb8ba6d5a3154896

## 01f_garments — Clean the clothing layer into torso, legs and feet pieces (skipped without an outfit)
status **approved**, decided by **auto** (`approve`).

metrics:
- `open_holes`: 0
- `islands_dropped`: 0
- `holes_closed`: 19
- `torso_hem_z`: -0.059
- `boot_top_z`: -0.46
- `tris`: 13998

![01f_garments front](review/01f_garments__front.png)

![01f_garments side](review/01f_garments__side.png)

![01f_garments top](review/01f_garments__top.png)

## 02_body — MPFB body from params against the reference backdrop
status **approved**, decided by **auto** (`approve`).

metrics:
- `verts`: 19158
- `skipped_count`: 0
- `skipped_assets`: `[]`
- `height_m`: 1.729
- `macros`: `{"gender": 1.0, "age": 0.65, "muscle": 0.5, "weight": 0.125, "proportions": 0.875, "height": 0.5, "cupsize": 0.5, "firmness": 0.5, "race": {"asian": 0.0, "caucasian": 1.0, "african": 0.0}}`
- `normal_map`: True

![02_body drawing](review/02_body__drawing.png)

![02_body front](review/02_body__front.png)

![02_body side](review/02_body__side.png)

## 03_face — Face sliders (pass-through until L8.4)
status **approved**, decided by **auto** (`approve`).

metrics:
- `source`: body.blend
- `passed`: True

![03_face front](review/03_face__front.png)

![03_face side](review/03_face__side.png)

![03_face top](review/03_face__top.png)

## recolor_outfit — Recolour the clothes 02_body added (character colours)
status **approved**, decided by **auto** (`approve`).

metrics:
- `garments`: `{"Human.grinsegold_beard_sigmund_wip": 5, "Human.mindfront_lusekofta": 1, "Human.punkduck_medieval_boots": 3, "Human.short02": 5, "Human.toigo_wool_pants": 2}`
- `garment_count`: 5

![recolor_outfit front](review/recolor_outfit__front.png)

![recolor_outfit side](review/recolor_outfit__side.png)

![recolor_outfit top](review/recolor_outfit__top.png)

## 04b_garment_fit — Fit our own clothes to the game body; the library clothes stay when a limit fails
status **approved**, decided by **auto** (`approve`).

metrics:
- `passed`: True
- `outfit_source`: library
- `uncovered_fraction`: 0.012
- `stretched_fraction`: 0.013
- `poses_checked`: 15
- `per_pose`: `{"rest": {"uncovered": 0.0, "stretched": 0.0, "stretched_edges": {"torso": 0, "legs": 0, "feet": 0}}, "nod forward": {"uncovered": 0.00539, "stretched": 5e-05, "stretched_edges": {"torso": 1, "legs": 0, "feet": 0}}, "look up": {"uncovered": 0.0015, "stretched": 9e-05, "stretched_edges": {"torso": 2, "legs": 0, "feet": 0}}, "tilt left": {"uncovered": 0.003, "stretched": 5e-05, "stretched_edges": {"torso": 1, "legs": 0, "feet": 0}}, "turn left": {"uncovered": 0.003, "stretched": 9e-05, "stretched_edges": {"torso": 2, "legs": 0, "feet": 0}}, "arms out": {"uncovered": 0.0, "stretched": 0.00132, "stretched_edges": {"torso": 28, "legs": 0, "feet": 0}}, "arms overhead": {"uncovered": 0.0003, "stretched": 0.0127, "stretched_edges": {"torso": 269, "legs": 0, "feet": 0}}, "reach forward": {"uncovered": 0.0, "stretched": 0.00288, "stretched_edges": {"torso": 61, "legs": 0, "feet": 0}}, "elbows bent": {"uncovered": 0.01168, "stretched": 9e-05, "stretched_edges": {"torso": 2, "legs": 0, "feet": 0}}, "wrists": {"uncovered": 0.00569, "stretched": 0.00024, "stretched_edges": {"torso": 5, "legs": 0, "feet": 0}}, "bend forward": {"uncovered": 0.0, "stretched": 0.0, "stretched_edges": {"torso": 0, "legs": 0, "feet": 0}}, "twist torso": {"uncovered": 0.0, "stretched": 0.0, "stretched_edges": {"torso": 0, "legs": 0, "feet": 0}}, "leg forward": {"uncovered": 0.003, "stretched": 0.0059, "stretched_edges": {"torso": 6, "legs": 119, "feet": 0}}, "knee bend": {"uncovered": 0.0027, "stretched": 0.00208, "stretched_edges": {"torso": 6, "legs": 38, "feet": 0}}, "leg out": {"uncovered": 0.0, "stretched": 0.01034, "stretched_edges": {"torso": 7, "legs": 212, "feet": 0}}}`
- `pose_fit`: `{"upperarm_l": {"x_deg": 4.38, "y_deg": 3.12, "mean_dist_mm": 4.65}, "lowerarm_l": {"x_deg": 34.38, "y_deg": -16.88, "mean_dist_mm": 8.14}, "thigh_l": {"x_deg": 5.62, "y_deg": 8.12, "mean_dist_mm": 9.07}, "calf_l": {"x_deg": -5.0, "y_deg": 0.0, "mean_dist_mm": 10.53}, "upperarm_r": {"x_deg": 4.38, "y_deg": -3.12, "mean_dist_mm": 4.78}, "lowerarm_r": {"x_deg": 34.38, "y_deg": 16.88, "mean_dist_mm": 8.0}, "thigh_r": {"x_deg": 5.62, "y_deg": -8.12, "mean_dist_mm": 8.69}, "calf_r": {"x_deg": -5.0, "y_deg": 0.0, "mean_dist_mm": 10.82}}`
- `pose_fit_mean_dist_mm`: 14.58
- `source_scale`: 0.98
- `mask_vertices`: `{"torso": 2890, "legs": 301, "feet": 147}`
- `failed_limits`: `["uncovered", "stretched"]`

![04b_garment_fit front](review/04b_garment_fit__front.png)

![04b_garment_fit side](review/04b_garment_fit__side.png)

![04b_garment_fit top](review/04b_garment_fit__top.png)

## 05_fit_weights — Garment fit and weights (pass-through)
status **approved**, decided by **auto** (`approve`).

metrics:
- `source`: dressed.blend
- `passed`: True

![05_fit_weights front](review/05_fit_weights__front.png)

![05_fit_weights side](review/05_fit_weights__side.png)

![05_fit_weights top](review/05_fit_weights__top.png)

## 06_rig_export — game_engine rig, face shape keys, FBX with locked Unity settings
status **approved**, decided by **auto** (`approve`).

metrics:
- `triangles`: 45120
- `tri_budget`: 60000
- `over_budget`: False
- `meshes`: `["Human", "Human.eyebrow001", "Human.eyelashes01", "Human.grinsegold_beard_sigmund_wip", "Human.high-poly", "Human.mindfront_lusekofta", "Human.punkduck_medieval_boots", "Human.short02", "Human.teeth_base", "Human.toigo_wool_pants", "Human.tongue01"]`
- `bones_total`: 53
- `bones_exported`: 53
- `humanoid_map`: `{"Hips": "pelvis", "Spine": "spine_01", "Chest": "spine_02", "UpperChest": "spine_03", "Neck": "neck_01", "Head": "head", "LeftShoulder": "clavicle_l", "LeftUpperArm": "upperarm_l", "LeftLowerArm": "lowerarm_l", "LeftHand": "hand_l", "RightShoulder": "clavicle_r", "RightUpperArm": "upperarm_r", "RightLowerArm": "lowerarm_r", "RightHand": "hand_r", "LeftUpperLeg": "thigh_l", "LeftLowerLeg": "calf_l", "LeftFoot": "foot_l", "LeftToes": "ball_l", "RightUpperLeg": "thigh_r", "RightLowerLeg": "calf_r", "RightFoot": "foot_r", "RightToes": "ball_r"}`
- `humanoid_problems`: `[]`
- `humanoid_ok`: True
- `shape_keys`: 67
- `visemes`: `["viseme_aa", "viseme_CH", "viseme_DD", "viseme_E", "viseme_FF", "viseme_I", "viseme_kk", "viseme_nn", "viseme_O", "viseme_PP", "viseme_RR", "viseme_sil", "viseme_SS", "viseme_TH", "viseme_U"]`
- `arkit_count`: 52
- `height_m`: 1.729
- `fbx_bytes`: 4889068
- `rigged_assets`: `["Human.eyebrow001", "Human.eyelashes01", "Human.grinsegold_beard_sigmund_wip", "Human.high-poly", "Human.mindfront_lusekofta", "Human.punkduck_medieval_boots", "Human.short02", "Human.teeth_base", "Human.toigo_wool_pants", "Human.tongue01"]`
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
- `clips`: `{"Idle_Loop": {"frames": 61, "min_toe_z": -0.004, "min_hand_x_l": 0.291}, "Walk_Loop": {"frames": 65, "min_toe_z": -0.001, "min_hand_x_l": 0.24}, "Idle_Talking_Loop": {"frames": 71, "min_toe_z": -0.004, "min_hand_x_l": 0.057}, "Yes": {"frames": 61, "min_toe_z": -0.007, "min_hand_x_l": 0.14}, "Idle_No_Loop": {"frames": 61, "min_toe_z": -0.004, "min_hand_x_l": 0.291}, "Idle_FoldArms_Loop": {"frames": 61, "min_toe_z": -0.004, "min_hand_x_l": -0.125}, "Interact": {"frames": 49, "min_toe_z": -0.004, "min_hand_x_l": 0.117}, "PickUp_Table": {"frames": 21, "min_toe_z": -0.004, "min_hand_x_l": -0.302}, "Consume": {"frames": 33, "min_toe_z": -0.004, "min_hand_x_l": 0.199}, "Walk_Carry_Loop": {"frames": 97, "min_toe_z": -0.032, "min_hand_x_l": 0.16}, "Sitting_Enter": {"frames": 32, "min_toe_z": -0.004, "min_hand_x_l": 0.195}, "Sitting_Idle_Loop": {"frames": 41, "min_toe_z": 0.006, "min_hand_x_l": 0.204}, "Sitting_Talking_Loop": {"frames": 71, "min_toe_z": 0.006, "min_hand_x_l": 0.151}, "Sitting_Exit": {"frames": 26, "min_toe_z": -0.004, "min_hand_x_l": 0.195}}`
- `min_toe_z`: -0.032
- `idle_min_hand_x_l`: 0.291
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
