# Changelog

## [0.3.2] — 2026-12-12

### Fixed
- Destroy temporary `Texture2D` copies created while encoding cached Ariane portraits (`Source/ArianeCache.cs`).
- Re-enabled Elster's left arm tear with a proximity reattachment mechanic and drag-back effect. At 60+ HP, Elster must stay close to her severed arm while it drags back and snaps into the shoulder (with direct fallback repair if the limb is no longer in the level).
- Forced `AnimatorCullingMode.AlwaysAnimate` while Elster's cut skin display hides the stock body mesh, and added aim-walk diagnostics for testing armless leg animation.
- Refreshed boss nest references on save load and stopped caching boss-minion status in `EnemyEffects`, so Mynah/Falke `ARAR` minions stay on native paths across reloads.
- Fixed the underlying animator-hold leaks in `EnemyEffects` (only hold the animator for crawl deaths when a pose is actually captured, and clear `crawlDeathPose` during `EndRagdoll` before releasing the animator).
- Broadened Elster suit blood filtering to accept any readable single-submesh skinned outfit renderer with a bounded texture (up to 1024px) instead of hard-coded mesh names and `elster_` texture prefixes.
- Stopped bundling `UserData/Redline.cfg` in the release ZIP so updates never overwrite player settings (MelonLoader creates it with defaults on first launch).
- Logged failed Harmony hooks as startup errors with a summary count so game-update breakage is immediately visible.
- Hardened floor/wall blood multiply-shader lookup (`Source/BloodMaterial.cs`) to search real SIGNALIS shaders (`Legacy Shaders/Particles/Multiply`, `Mobile/Particles/Multiply`, `Easy Decal/Unlit/ED Multiply`) via both `Shader.Find` and loaded shader resources instead of falling back to nonexistent `Sprites/Multiply` and unlit `Sprites/Default`.
- Cached the `Camera.main` fallback per frame in `BloodFog` and `GunshotAcoustics` instead of re-querying per stain/drop, kept decoded Ariane flash textures alive across room loads while freeing raw PNG bytes and blocking terminal flashes outside active play, keyed `ElsterBlood` texture backups by reference, guarded unsettled ragdoll disposal in `EffectsPhysics`, upgraded `UInt32` mesh indices on detached limb fragments, excluded `REDLINE` display transforms from `Rig` snapshots, allowed FMOD output/reverb init to retry on transient failures, reset `CutSounds` state on dispose, and guarded optional audio directories in `scripts/package.py`.
- Unlocked ragdoll force-throws on heavy-weapon kills (including revivable corpses, shotgun pellets, and finishing shots on wounded enemies) by factoring in weapon damage instead of only single-hit remaining HP, raised vertical lift/push/spin to match SIGNALIS's gravity scale, enabled lighter ragdoll falls on light-weapon final deaths, and reset queued native fall triggers when ragdolls take over.
- Replaced Elster's flat oval chest blood stamps (`Source/ClothingBlood.cs`, `Source/ElsterBlood.cs`) with a multi-octave procedural noise splatter field and small broken droplets/streaks so suit blood reads as fine spray instead of a solid pool.
- Fixed four edge-case bugs found during full feature review: bounded the `PumpShort` duplicate-rack mute window to 0.60s (`Source/WeaponAudio.cs`), allowed Elster's missing-limb arm restore at 60+ HP without needing a fresh heal (`Source/ElsterInjuries.cs`), cleared `killerAmmo` when a corpse revives so stomping a revived enemy cannot drop stale ammo (`Source/EnemyEffects.cs`), and cleared `permadeath` before `ResetEnemy()` during F10 revival tests (`Source/EnemyEffects.Reassembly.cs`).
- Spawned reinforcements immediately on `EnemyManager.Enter` and during room fade-in transitions without the 0.45s post-entry delay (`Source/CombatEncounters.cs`, `Source/RedlineMod.Combat.cs`), eliminating visible snap-spawning and keeping the enemy-presence looping SFX in sync from room entry.
- Extended gunshot acoustic wall probing to 48 units and added an open-space large-room reverb fallback when fewer than 3 walls (or no room) are detected (`Source/GunshotAcoustics.cs`), so shots in open/wall-less areas keep a natural decay tail instead of sounding flat and cutting off abruptly.
- Allowed reinforcement evaluation during door `traversing` transitions while waiting for room `EnemyManager` activation (`Source/CombatEncounters.cs`), so `EnemyManager.Enter` spawns extras during the fade-in instead of skipping rooms or snapping in late.
- Switched dropped mag cache visuals (`Source/MagCaches.cs`) onto the world `Default` layer using diffuse world shaders (`Legacy Shaders/Diffuse` / `Mobile/Diffuse` with reflection probes and specular disabled) and shadow reception/casting so ammo boxes blend into dark and lit rooms instead of glowing unlit.
- Rebalanced mag cache drops (`Source/EnemyEffects.cs`): 45% drop chance per eligible final death, ~half round counts (Pistol 1–2, SMG 3–4, Shotgun/Revolver/Rifle/Flak/Flare 1), and 50/50 killer-caliber vs weighted random ammo type.

## [0.3.1] — 2026-11-26

### Fixed
- Elster clothing blood now actually paints. The stain projection had a flipped vertical axis, so no ink ever landed on the mesh.
- Blood spray, pools and cut surfaces now take scene fog into account instead of glowing through greyed-out rooms at full saturation.
- Enemies no longer slide across the room with frozen legs. A watchdog releases a stuck animator hold when nothing legitimate still claims it.
- STCR crawl deaths settle straight into the procedural crawl pose instead of freezing mid-fall. Crawl height is measured from each enemy instead of guessed from arm span, so tall units stop crumpling.
- Heavy hits now throw weight properly. Waist-split halves fly along the shot instead of dropping at the feet, severed limbs fling on any heavy final kill, and full ragdolls get more lift. Launch caps were raised to let the new speeds through.
- Shotgun pump rack is louder.
- Elster stains her own suit when she takes a hit (6+ damage, stronger at 15+), and healing washes the stains off.
- Stopped trusting the sticky main-menu flag. The game can leave it set during real gameplay, which silently disabled injuries, stains, reinforcements and debris push. Those systems now ignore it.
- Elster arm tear disabled for now (leg limp stays). Acquisition and save loading are both masked; re-enable the two marked spots to bring it back.
- Eligible final kills and stomps can drop ammo for the gun that put the enemy down. Caches use the game’s item catalog and keep their set quantity. Pistol 3, SMG 8, shotgun/revolver/rifle 2, flak/flare 1. Turn them off under **F9 → Combat**.
- Removed Elster shoving debris around. Severed parts stay where they fall; the setting, the panel toggle and the push physics are gone.
- Floor and wall blood blend with the lit scene every frame. New splatters, growing pools and dried stains pick up moving character shadows without rebuilding their meshes for lighting changes.
- Mag caches sample the ground beneath the corpse so they sit on the floor.
- Elster stains are lighter and wrap around. Smaller softer drops, lower opacity, a higher paint threshold, hit-scaled self-bleed, and the far side soaks through instead of staying clean.
- Heavy-shot overkill and stomp finishers no longer touch MNHR, KNCR or ADLR. Mynah and Falke’s ARAR minions keep native combat and revival, and overkill skips enemies with a queued respawn.
- Suit blood projects only triangles near the spray. Elster’s clean textures warm one at a time and stay cached through healing. Frame timing logs show suit blood separately from world blood.

### Changed
- F10 revival is opt-in on new installs and applies to standard Replika corpses. Existing F10 settings carry over.
- Reinforcements default to off (`ReinforcementRate = 0`) while spawns stay unreliable. Spawning no longer requires manager position tables, and the verbose log reports eligible enemies in each checked room, including rooms with none.
- Removed the ammo pickup bonus. The pickup and difficulty hooks are gone, along with the setting, the panel slider and the shipped default — pickups behave exactly as vanilla.

## [0.3.0]

- Corpse revival blends from the resting pose with limb reassembly, including burned and permanently killed enemies on F10.
- Knockdown recovery blends into the crawl when a leg is missing.
- Ariane flash on low-HP hits with automatic portrait caching and an F1 preview.
- Revised weapon handling timing, room reflections and gore foley.
