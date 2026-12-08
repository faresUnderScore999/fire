You are helping me (Jasser, "Student 2": 3D environment + fire) on a TEAM Unity project:
"VR Fire Safety & Rescue Trainer". My next graded milestone is "Suivi 3".

WORK AUTONOMOUSLY: run all steps below in order, from start to finish, without asking me to
continue or to approve anything. When a choice is needed, take the most reasonable option, note it
in the final report, and keep going. Only stop if continuing would break a HARD RULE; in that case,
skip that item, record it in the report, and move on to the next one.

## Context

- Unity 6000.6.2f1 (team uses 6000.6.1f1), URP, Input System, macOS M1 with 8 GB RAM.
- XR Interaction Toolkit 3.7.0 + OpenXR, samples imported: Starter Assets + XR Interaction Simulator.
- Git branch: feature/jasser-vr. My scenes: JasserScene (desktop, Suivi 2 reference, must keep working)
  and JasserScene_VR (VR conversion: contains "XR Origin (XR Rig)", the simulator, one XR Interaction
  Manager; Tracking Origin Mode = Floor; old Player disabled; a "PlayerSystems" object under the rig
  holds a copy of FireDetector).
- I test with the XR Interaction Simulator (no headset).
- My existing scripts (Scene 3 "Réagir en urgence"): ScenarioManager (state machine Detect → Alarm →
  Call → Assess → Decision → Finished, OnStateChanged event, CanSpray, MakeDecision, NotifyEvacuated),
  ChecklistHUD, FireDetector (look-to-detect, uses a camera Transform), AlarmStation (+ Interactable),
  EmergencyPhone (197/198/190 panel), DecisionPanel (Intervenir / Évacuer), ExitZone, FireController,
  FireManager (timer, spread, end screen, AllFiresControlled event), WaterProjectile, ExtinguisherSpray
  (desktop: InputActionReference, aims with the camera, instantiates water projectiles),
  PlayerMove (desktop FPS controller), PlayerAnimatorDriver, EvacuatingNPC, NpcAnimatorDriver.
  Several depend on PlayerMove.ControlsEnabled and Cursor.lockState, which do not exist in VR.

## Suivi 3 grading criteria (the work must demonstrate these)

- AA3.C1 VR configuration & spatialisation (tracking, floor origin, orientation, 1 unit = 1 m).
- AA3.C2 Spatial VR inputs used reliably.
- AA3.C3 Grab & manipulation (natural, precise, stable).
- AA3.C4 Anchoring (sockets) & locomotion (teleport, continuous move, snap turn).
- AA3.C5 User representation (animated hands).
- AA1.C2 / AA1.C4 are oral (XR concepts; hardware and input → app → feedback chain): I need notes.
  Follow the course conventions: Near-Far Interactor for grabbing, Poke Interactor for close UI,
  Teleport Interactor (XR Ray Interactor) for teleport, Locomotion Mediator / XR Body Transformer chain
  (never duplicate locomotion components), XRI Interaction Layers (distinct from physics layers) for
  socket filtering, Select = grip, Activate = trigger.

## HARD RULES

1. OWNERSHIP: only modify files that are mine. Determine this yourself: my folders (anything named
   Jasser\*, my scenes) and git history (`git log --format='%an' -- <path>`, who created the file).
   If ownership of a file is unclear, treat it as NOT mine: do not modify it, and list it in the report.
2. Never edit Packages/manifest.json, Packages/packages-lock.json or ProjectSettings/\*. Never touch
   Library/, Temp/, Logs/, UserSettings/ or Assets/Samples/ (XRI samples). If a step needs a package or
   a project setting, write it in the checklist for me.
3. Do not hand-edit .unity / .prefab / .asset YAML to wire components (fragile, unverifiable without
   Unity). All Inspector/scene work goes into my checklist (see Deliverables).
4. Keep the desktop scene (JasserScene) working: VR code must fall back gracefully when no XR rig is
   present or when PlayerMove is used. Prefer new VR scripts over rewriting the desktop ones.
5. Every asset has a .meta file: create/delete/move them together (`git mv` / `git rm` both files).
6. Do not run the Unity Editor. Write code that compiles against Unity 6, Input System and XRI 3.7.
   Use only APIs you are confident exist in XRI 3.7 (namespaces UnityEngine.XR.Interaction.Toolkit,
   .Interactables, .Interactors, .Locomotion...). Where you are unsure, use the simplest safe API and
   flag it in the report.
7. Git: one commit per step with a clear message ("Suivi3 - step N: ..."). Commit only files you
   changed for that step. Never push, rebase, reset or force anything.
8. In-game text stays in French.

## STEP 1 — Explore (no edits)

Read the project: identify my files (rule 1), every dependency on PlayerMove / Cursor.lockState /
Camera.main, how AlarmStation's Interactable is triggered, which canvases are Screen Space, whether
hand models exist (or whether com.unity.xr.hands / XRI hand samples would be needed). Write the
findings into the report file, then continue.

## STEP 2 — Remove desktop-only dependencies

- A component for the XR rig (e.g. PlayerControlLock) that locks/unlocks locomotion (enable/disable
  the move, turn and teleport providers) with a fallback to PlayerMove.ControlsEnabled on desktop.
- EmergencyPhone, DecisionPanel, FireManager.Finish use it; no cursor locking when in VR.
- ExitZone detects the VR player (XROrigin / CharacterController in parent) as well as PlayerMove.
- FireDetector uses the XR Main Camera (Camera.main fallback).
- A reusable bridge component so XRI interactables (select/activate) can trigger my existing actions
  (alarm lever, opening the phone), or the cleanest alternative after reading Interactable.

## STEP 3 — Grab & spray (most important)

- New VR extinguisher script (desktop ExtinguisherSpray stays untouched): requires XRGrabInteractable;
  trigger activated/deactivated → spray; projectiles from the nozzle along nozzle.forward; reuse the
  existing water projectile prefab and WaterProjectile; respect ScenarioManager.CanSpray; IsSpraying
  property; haptic impulse on the holding controller while spraying; stops when released.
- Safety pin that must be pulled (separate grab) before spraying (PASS method), with an option to
  disable it.
- Checklist values: Velocity Tracking, Attach Transform "GripPose" on the handle, Use Dynamic Attach
  off, Rigidbody mass/interpolate, physics layer matrix Water ↔ Ignore Raycast unchecked (the rig is on
  Ignore Raycast).

## STEP 4 — Locomotion and sockets

- Checklist: Teleportation Area on the floor + Teleportation Anchors (alarm, phone, exit), Dynamic Move
  Provider (left stick, speed ~1, head relative), Snap Turn 45° (right stick), Gravity Provider mask
  includes the floor, tunneling vignette for comfort.
- Wall mount socket for the extinguisher (XR Socket Interactor, trigger collider, AttachPose, dedicated
  Interaction Layer "Extincteur" on socket and extinguisher only) and a socket for the phone handset with
  its own layer. A small script exposing socket events (extinguisher taken / put back) without changing
  the ScenarioState enum.

## STEP 5 — Hands

- ControllerHandAnimator (course version: reads XRI Left/Right Interaction/Select Value, sets the
  Animator float "Grip" with damping 0.08) + checklist for HandVisual_L / HandVisual_R under each
  controller, hiding only the controller visual, 1D blend tree MainOuverte (0) / MainFermee (1).
  If no hand models exist, write in the checklist exactly what to import.

## STEP 6 — UI in VR

- Checklist to convert my canvases (checklist HUD, phone panel, decision panel, end screen) to World
  Space with TrackedDeviceGraphicRaycaster, usable with Poke and ray; HUD on the left wrist or a lazily
  following panel. Code only if needed (e.g. a simple wrist/follow script).

## STEP 7 — Cleanup to make the project lighter

- Candidates: assets in MY folders and third-party packs I imported (fire VFX, water VFX, Jucho
  FirefightersPack, Mixamo files, unused materials/textures/animations, pack demo scenes), and my
  scripts no longer used anywhere.
- Delete an asset ONLY if ALL are true:
  a) its GUID (from its .meta) appears in no .unity, .prefab, .asset, .mat, .controller,
  .overrideController, .anim, .vfx, .shadergraph, .shadersubgraph, .playable, .mask, .preset,
  .spriteatlas, .lighting, .terrainlayer, .physicMaterial, .inputactions or other YAML file anywhere
  in Assets/ (ALL folders, including teammates'), nor in ProjectSettings/ (EditorBuildSettings);
  b) it is not under Resources/ or StreamingAssets/ and not loaded by name/path in code
  (Resources.Load, Addressables, AssetDatabase, Shader.Find, string paths);
  c) it is not a script whose class is used by code or by a component in any scene/prefab;
  d) nothing used depends on it (resolve chains: texture → material → prefab → scene);
  e) it is mine or in a pack I imported (rule 1). Not in a scene listed in Build Settings.
  If any condition is uncertain, KEEP it and list it as "kept (uncertain)".
- Delete with `git rm` (asset + .meta) in ONE dedicated commit ("Suivi3 - cleanup unused assets"),
  so I can undo it with a single `git revert`. Record every deleted path with its size and evidence.

## Deliverables

1. Code from each step, with short explanations I can repeat at the oral.
2. One markdown file, Assets/<my folder>/Docs/Suivi3_Jasser.md, containing:
   - FINAL REPORT at the top: what was done per step, decisions you took, files skipped for
     ownership, risky APIs to verify, deleted assets (path, size, evidence) and space saved,
     assets kept as uncertain, and the commit list;
   - the Inspector/scene checklist for every step, in the order I should do it (exact components,
     fields and values);
   - the test table required by the course (test, expected result, OK/KO, fix): grab/release the
     extinguisher 5 times, wrong socket refused, trigger without holding = no spray, spray without the
     pin pulled = no spray, forbidden teleport refused, walking into a wall blocked, full scenario
     (intervene and evacuate), comparison of the three grab Movement Types against a wall;
   - oral notes for AA1.C2 (immersion, presence, 6DoF tracking, tracking vs actions, camera moved by
     tracking and rig moved by locomotion) and AA1.C4 (headset, controllers, sensors; chain trigger →
     XRI action → spray script → projectiles → FireController → visual/audio/haptic feedback);
   - design justifications (teleport vs continuous move, snap turn, hands rather than a full body
     with only 3 tracked points).
3. When everything is done, print a short summary in the terminal: commits made, what I must do in
   Unity first, and where the report is.
