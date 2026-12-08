## Version 10.4 — Career Records & Garage Save Safety

- Career profile now tracks total completed races, podium finishes, second-place finishes, last finishing position and last race time.
- Existing PlayerPrefs career data is preserved through a non-destructive save-version migration.
- Career levels, credits, wins and recorded times are clamped/validated when read so invalid local values cannot create negative balances, out-of-range upgrade levels or invalid time displays.
- Race completion validates the recorded time and bounds challenge bonus rewards before writing the profile.
- Garage selection is constrained to the currently unlocked vehicle range; stale or invalid saved selections are repaired on startup.
- Android bundle version advanced to 10.4 (version code 104).
- Unity compilation, scene play testing, APK build and physical-device profiling remain required; this source-only pass does not claim those tests were run.

## Version 10.3 — Weather Lifecycle, Spawned Vehicles & Recovery Safety

- Weather now polls for newly spawned cars on a two-second unscaled-time interval, so vehicles introduced mid-race receive the active wet/dry wheel-friction profile without a per-frame scene search.
- Each newly detected wheel stores its own original forward/sideways friction curves; rain scales those curves and dry weather restores the saved values without cumulative drift.
- The weather controller now restores the scene's original ambient light, fog configuration, directional-light color/intensity/shadows, road property block and cached wheel friction when it is destroyed.
- Weather explicitly enables exponential fog while active, and the original fog mode/enabled state is restored on teardown.
- Vehicle recovery now resets a car that falls below the playable world instead of leaving it permanently lost beneath the track.
- Anti-roll calculations guard against zero/near-zero suspension distance to avoid invalid floating-point forces on misconfigured wheel colliders.
- Android bundle version advanced to 10.3 (version code 103).
- Unity compilation, scene play testing, APK build and physical-device profiling remain required; this source-only pass does not claim those tests were run.

## Version 10.2 — Weather Isolation & Mobile Input Reliability

- Weather road appearance now uses a per-renderer `MaterialPropertyBlock`; it no longer edits the shared asphalt material asset.
- The exact original renderer property block is restored when dry weather returns and when the weather controller is destroyed.
- Weather changes refresh the vehicle list so cars created after scene startup also receive the correct wet/dry wheel friction settings.
- Opening or closing the pause menu clears held touch controls, preventing throttle, steering, brake or nitro input from remaining latched across a pause.
- Android bundle version advanced to 10.2 (version code 102).
- Unity Editor compilation, scene play testing, APK build and physical-device profiling remain required; this source-only pass does not claim those tests were run.

## Version 10.1.1 — Runtime Resource & Weather Reliability Pass

- Runtime-created impact, tire-trail and brake-light materials are now released when their components are destroyed.
- Cosmetic effects safely handle missing shaders instead of attempting to create invalid materials.
- Rain handling now scales each wheel's original friction settings and restores those exact settings when dry weather returns.
- See `REVIEW_REPORT_AR.txt` for the source review scope and the Unity/device tests that remain outstanding.

## Version 10.1 — Race Flow & Stability Fixes
- Fixed the race countdown so player and AI vehicles remain braked until the countdown completes.
- Vehicles are held after the finish to prevent continued driving during the finish sequence.
- Corrected the live race-position denominator so missing opponent references are not counted as active racers.
- Android bundle version advanced to 10.1 (version code 101).

## 10.1 verification status
- All 31 C# files passed a lightweight delimiter/syntax-structure scan; WAV and PNG assets passed basic file-header checks.
- Unity Editor compilation, scene generation, Android build, gameplay balance, and physical-device testing are still required. Unity is not installed in the review environment, so a successful Unity compile or APK build cannot be claimed.

## Version 10.0 — Mountain Pass & Tunnel Atmosphere
- Added a sequence of low-poly tunnel ceiling light housings, LED panels and reflective wall markers along the existing tunnel section.
- Added mountain rock-cut formations, retaining-wall segments and reflective delineators around a selected track section, kept outside the race surface.
- Added two scenic viaduct support piers beside the existing track to improve the sense of elevation and route scale.
- Kept the existing race mesh, collider, checkpoints and vehicle physics unchanged. These additions are generated visual scenery, not new drivable roads or a complete tunnel/bridge simulation.
- Android bundle version advanced to 10.0 (version code 100).

## 10.0 quality status
The new pass is procedural low-poly scenery. Exact placement, tunnel lighting intensity, occlusion, clipping and mobile frame-time must be reviewed in Unity on target devices. The project has not been compiled in Unity or built into an APK in this environment.

# REAL DRIVE — Android Mobile Racing 10.4

**Android-first, landscape-only Unity racing prototype.** Built with Unity 2022.3.40f1 LTS. This is an independent project and is not an official OpenAI product.


## Supported platform and current project state

- **Target platform:** Android phones only; the project is configured for ARM64.
- **Display:** landscape orientation (left/right); portrait is disabled.
- **Input:** on-screen touch controls; gameplay does not depend on a physical keyboard.
- **Engine:** Unity 2022.3.40f1 LTS.
- **Scene generation:** `Assets/Scenes/Bootstrap.unity` is generated by the Editor bootstrap when the project is opened or before an Android build. The archive therefore contains source and procedural asset generators, not a prebuilt scene or APK.
- **Build status:** a successful Unity compile, APK build, and real-device test have not yet been verified.

To open the project, extract this archive and open the folder containing `Assets`, `Packages`, and `ProjectSettings` in Unity Hub. For GitHub Actions, upload the *contents* of this folder to the repository root (not the ZIP file alone), then configure the Unity license secrets described below.

## 9.0 race intelligence and position stability
- Reworked AI checkpoint tracking to be sequential and monotonic. Rivals can no longer appear to move backward in the standings just because a different checkpoint is temporarily closer in world space.
- Race position and final rewards now use the same tracked opponent progress, so the displayed order is more consistent with the actual checkpoint route.
- Added guarded progress updates for missing checkpoint references and resized opponent arrays, reducing scene-setup edge cases.
- Android bundle version advanced to 9.0 (version code 90).

## 9.1 vehicle visual package
- Expanded the generated GT body detailing with carbon front splitter, side skirts, grille slats, hood extractors, roof blade, window pillars, door accents and rear diffuser vanes.
- Added paired titanium-look exhaust tips, front LED signatures and rear LED segments.
- Added wheel-face detailing to all four WheelCollider-driven wheel roots: ventilated rotor discs, six-spoke forged-alloy styling, center-lock hubs, lug details and red brake calipers.
- All added geometry is generated in the editor, uses shared materials and has its primitive colliders removed to avoid adding unnecessary physics cost.
- Android bundle version advanced to 9.1 (version code 91).

## 9.2 multi-class vehicle garage
- Added three persistent player vehicle classes: Track GT (free), Street Sport (1,400 credits) and Hyper GT (3,200 credits).
- Each class has its own top-speed, motor-torque, steering, grip-assist and downforce tuning preset.
- Vehicle selection changes generated body proportions, cabin profile, hood, bumper and rear-wing dimensions, plus class-specific accent colors.
- Added garage controls to the pause overlay: previous/next unlocked vehicle, sequential purchase and immediate selection; unlocks and selection persist locally with PlayerPrefs.
- Career wallet is charged through the existing credit-spending API and refreshed after a purchase.
- Android bundle version advanced to 9.2 (version code 92).

## 9.3 cockpit and vehicle detail upgrade
- Replaced the opaque cabin material on generated cars with a tinted transparent Standard-shader material so cockpit components can be seen through the canopy.
- Added procedural cockpit geometry to each generated car: dashboard, digital instrument display, passenger screen, center tunnel, two racing seats with shoulder pads and headrests, door armrests, steering wheel and column, gear selector and roll-bar tubes.
- Added shared interior, trim, carbon, alloy and emissive display materials; all cockpit pieces have primitive colliders removed to keep the physics setup unchanged.
- Android bundle version advanced to 9.3 (version code 93).

## 9.3 quality status
The cockpit is procedural blockout geometry designed to be visible through the generated canopy. It is not a professionally modeled interior, does not include animated steering or driver characters, and the transparent Standard shader needs visual verification in the target render pipeline. Unity compilation, in-editor scene review, APK build and physical-device testing were not run.

## 9.2 quality status
The garage provides three tuned variants built from the existing procedural GT base mesh; these are not three separately authored professional vehicle models. Selection and purchase logic are connected to the generated pause overlay, but the layout, visual differences, physics balance and save flow still require Unity play testing on target phones. No Unity compilation, APK build or physical-device test was run for this archive.

## 9.1 quality status
These are additional procedural visual details on the existing blockout GT shape. They improve silhouette and wheel presentation but do not replace a professionally modeled, UV-unwrapped vehicle with true transparent glass, interior geometry, authored PBR maps, LODs or manufacturer-accurate design. Unity compilation, visual scene review and Android device profiling remain required.

## 8.1 visual and audio upgrade

The editor scene generator now runs an additional production-art pass automatically when it creates the demo scene:
- Procedural 512px asphalt aggregate texture with mipmaps, anisotropic filtering and compressed import settings.
- Continuous road shoulder mesh, raised red/white kerbs, reflective edge markings and trackside distance boards.
- Additional layered vegetation, weathered rocks and distant cloud banks to improve world scale and depth.
- Procedural skybox, tri-light ambient setup, softer warm key lighting, fog tuning and mobile-conscious shadow/anti-aliasing settings.
- Additional vehicle aero details: front splitter, side skirts, grille, mirrors, hood vents and rear diffuser fin.
- Original synthesized placeholder audio clips for layered engine, turbo, wind, tire skid, gear shift, braking, collision and rain ambience. These are generated tones/noise for functional prototyping, not professional field recordings or licensed vehicle recordings.

## 8.2 circuit expansion
- New deterministic World Expansion editor pass, invoked automatically after the production-art pass.
- Continuous roadside Armco safety rails with reflector blocks, four pairs of circuit floodlight towers, overhead timing gantries and LED arrays.
- Two spectator grandstands, a sculpted tunnel portal and a ring of distant low-poly mountain silhouettes to strengthen scale and location identity.
- Added **Tools → REAL DRIVE → Apply World Expansion** for regeneration on the currently open demo scene.
- Android bundle version advanced to 8.2 (version code 82).


## 8.3 career and recovery systems
- Persistent career profile stores credits, wins and the best completed race time using Unity PlayerPrefs.
- Race completion awards credits based on finishing position; first place also increments the win count.
- Three upgrade tracks are available from the mobile HUD: engine power/top speed, grip/traction and nitro output/efficiency. Each track has five levels, escalating prices and immediate application to the player car.
- Added a manual RECOVER control plus automatic recovery when the car remains upside down. The recovery system uses recent upright, grounded poses to return the vehicle safely without leaving it in the air.
- Added career stats and race reward feedback to the HUD. Android bundle version advanced to 8.3 (version code 83).

## 8.4 race flow and mobile pause menu
- Added a dedicated pause overlay with Resume and Restart Race actions.
- Added a PAUSE touch control to the mobile HUD; the overlay remains interactive while gameplay time is frozen.
- Restart reloads the active race scene and restores `Time.timeScale` before loading.
- Returning from Android background pauses the race rather than allowing it to continue unseen.
- Android bundle version advanced to 8.4 (version code 84).

## 8.5 persistent paint garage
- Added an in-pause paint shop for the player car with eight body paint finishes.
- Paint selection is saved locally and applied to the generated body panels using MaterialPropertyBlock, avoiding per-car material instantiation.
- The first finish is available by default; additional finishes unlock sequentially with credits earned from race results.
- Added a safe credit-spending method and refreshes the career wallet label after a paint purchase.
- Android bundle version advanced to 8.5 (version code 85).

## Gameplay retained from 8.0
- Three ordered checkpoint gates; finish is valid only after all checkpoints.
- Live race position, checkpoint progress and wrong-way warning.
- AI rivals with look-ahead waypoint steering and corner speed control.
- Mobile touch driving, nitro, camera toggle, weather cycle, rain/wet handling, cinematic camera intro/finish, skid smoke/trails, vehicle lighting and impact effects.

## How the generated assets are created
1. Open the project in Unity 2022.3.40f1 LTS with Android Build Support installed.
2. Allow Unity to compile scripts. The editor bootstrap generates `Assets/Scenes/Bootstrap.unity` if it is missing.
3. The scene builder creates `Assets/Generated/Textures`, `Assets/Generated/Audio`, materials and the upgraded scene automatically.
4. To regenerate the visual/audio pass on an open scene, use **Tools → REAL DRIVE → Apply Production Art Upgrade**.
5. Use **Tools → REAL DRIVE → Prepare Android Build** before making a local Android build.

## Android build
Unity 2022.3.40f1 LTS, Android Build Support, Android SDK/NDK and OpenJDK are required. Landscape orientation and ARM64 are configured by the editor build bootstrap. GitHub Actions uses GameCI and requires valid `UNITY_LICENSE` (and, if using credential activation, `UNITY_EMAIL` and `UNITY_PASSWORD`) repository secrets. No APK is included in this source archive.

## 8.5 quality status
The career profile, recovery logic, pause/restart overlay and paint shop are implemented in code and connected to the generated demo scene. Upgrade progression is local-device PlayerPrefs data, not cloud-synced or protected against save editing. The pause/paint-shop layout and HUD need visual review on different phone aspect ratios. World structures remain static low-poly placeholders and should be reviewed for placement, clipping, draw calls and mobile GPU cost. The generated track still uses the existing prototype centerline.

## Quality status — read before release
This is a stronger procedural vertical slice, **not an AAA-ready commercial racing game**. Vehicle bodies are still procedural blockout meshes, not licensed manufacturer-accurate models; roadside art is generated geometry, not authored photogrammetry; the sound set is synthesized placeholder audio; and the project has not been compiled in Unity or tested on physical Android devices in this environment. The pause overlay and mobile HUD layout still need visual review on multiple phone aspect ratios. There are no professional car packs, high-resolution authored PBR material library, hand-built multi-region tracks, motion-captured animations, localization package or finished production UI included.

Before public release, commission or license: detailed vehicle models/interiors and brand permissions, optimized track/world assets, high-quality engine recordings, music and SFX, UI/UX artwork, and QA on low/mid/high Android devices. Test thermal behavior, battery use, frame pacing, memory, touch latency, collisions, camera clipping and all weather modes. Do not market this build as AAA or claim device compatibility until those tests pass.

## Next production milestones
1. Replace procedural cars with optimized licensed high-detail models, wheel rigs, LODs and PBR textures.
2. Build distinct complete locations: international city circuit, coastal highway, mountain pass, desert route, airport and night downtown.
3. Add authentic recorded vehicle audio, Doppler pass-bys, layered environment ambience and licensed music.
4. Expand the garage with additional vehicle models, vehicle selection, race events, opponent racecraft, accessibility and localization.
5. Profile and optimize on real Android hardware, then complete closed testing and store compliance.


## Version 8.6 — Race Challenges & Bonus Rewards
- Added two optional race objectives shown in the HUD: finish in the top two (+150 credits) and finish within 150 seconds (+150 credits).
- Objectives stack, so a player who completes both receives up to 300 bonus credits in addition to the normal finishing reward.
- Challenge completion is shown after crossing the finish line; all earned credits are saved through the existing career wallet.
- The race challenge logic is offline and does not require a server or internet connection.


## Version 8.7 — Collectible Nitro Cells
- Added four floating, rotating nitro cells along the generated circuit, positioned at separate track sections and alternating sides of the road.
- Driving through a cell restores up to 35 percentage points of nitro (capped at 100%) and awards 50 career credits.
- Pickups are collected only by the player-controlled car, disappear after collection, and show a short HUD reward message.
- Credit rewards use the existing local PlayerPrefs career wallet and refresh the displayed balance immediately.
- Added a public nitro restore method to the car controller so future pickups and race rewards can reuse the same mechanic.
- Android bundle version advanced to 8.7 (version code 87).

## 8.7 quality status
The collectible system is wired into the generated demo scene and uses trigger colliders on the existing player Rigidbody. The pickup positions and trigger feel still require in-Unity play testing, especially on sharp bends and different vehicle collision setups. No Unity compilation, APK build or physical Android test was run for this archive.


## Version 8.8 — Cinematic Visual & Audio Pass

- Added layered low-poly pine trees and illuminated trackside panels to create stronger depth and track identity.
- Reworked the race intro into three moving camera angles before the chase camera takes over.
- Added a mobile-friendly cinematic camera polish component: nitro FOV pulse, corner roll, road vibration and acceleration-impact shake.
- Expanded the engine sound rig with separate synthesized exhaust and intake layers that respond to engine load, speed and nitro.
- Android bundle version advanced to 8.8 (version code 88).

## 8.8 quality status

The new scenery and sound layers are procedural placeholders intended to improve the playable prototype. They are not scanned photorealistic assets or recordings of a real engine. For a commercial/global release, replace them with optimized licensed vehicle/environment assets, recorded engine and tire audio, authored materials, professional animation, and platform-tested post-processing. No Unity build or physical-device test is claimed by this source update.


## Version 8.9 — Adaptive Android performance
- Reworked mobile quality governor with measured frame-time windows, cooldowns, and gradual recovery when performance improves.
- Quality profiles scale shadow distance/resolution, anti-aliasing, anisotropic filtering, pixel lights, soft particles, and realtime reflection probes.
- Rain particle density now follows the active quality tier to reduce GPU/overdraw load on lower-end phones.
- Android bundle version updated to 8.9 (code 89).

The adaptive governor is a conservative runtime heuristic; actual frame rate and thermal behavior still need validation on target Android devices. No Unity editor build or physical-device test was run for this archive.


## Version 9.4 — Animated Cockpit & Driver Feedback
- Added a low-poly driver silhouette with helmet, visor, racing suit, arms and gloves inside the cockpit.
- Rebuilt the steering assembly around a dedicated pivot and animated steering wheel rotation from the smoothed vehicle steering input.
- Added subtle driver head and torso lean linked to steering for more readable cockpit motion.
- Rear LED brake lamps now brighten with emissive feedback while braking and return to tail-light intensity when coasting.
- Added a runtime cockpit animator to each generated player and AI vehicle.
- Android bundle version advanced to 9.4 (code 94).

## 9.4 quality status
The driver is a stylized procedural placeholder, not a motion-captured human model. Steering wheel and brake-light animation are source-level additions and still require Unity play testing, camera inspection and Android performance profiling. No Unity compilation, APK build or physical-device test was run for this archive.


## Version 9.5 — Runtime Vehicle Damage
- Added lightweight collision damage visuals: capped body scuff marks, glass-crack overlays for cabin-area impacts, and short spark bursts.
- Damage is cosmetic only and does not alter WheelCollider, Rigidbody, steering, or vehicle handling.
- The impact system is attached by the scene builder and the production-art upgrade pass.
- Unity Editor compilation, Android build, and physical-device performance still require verification in Unity 2022.3.40f1.


## Version 9.6 — Progressive Damage & Repair
- Collision damage now progressively reduces engine torque (up to 22%), top speed (up to 12%), grip assist (up to 28%), nitro force (up to 18%), and steering angle (up to 8%).
- Damage modifiers are reapplied after career upgrades so upgrade refreshes do not silently erase collision penalties.
- Added `VehicleDamageSystem.RepairFully()` to clear visual damage marks and restore the vehicle's undamaged performance baseline.
- Damage remains bounded and cosmetic/handling-level only; it does not detach physical parts or modify WheelCollider geometry.
- Android bundle version advanced to 9.6 (code 96).
- Unity compilation, gameplay balancing, APK build, and device profiling have not been run in this environment and must be verified in Unity 2022.3.40f1.


## Version 9.7 — Regional World Environments
- Expanded the roadside world into six distinct visual regions placed at separated sections of the existing race circuit: modern city skyline, railway with passenger train, airport with runway/terminal/control tower/parked aircraft, tropical coast with sea/beach/palms/lighthouse, agricultural fields with crop rows/barn/silos/windmill, and desert dunes/cacti/oasis/rock mesas.
- Added dedicated region materials and landmark silhouettes; generated scenery is static and collider-free to avoid adding unnecessary physics work on Android.
- Existing road centerline, checkpoints, racing line and vehicle physics are preserved. These are six themed environment zones along the current demo route, not six separately selectable maps or fully simulated transport systems.
- Android bundle version advanced to 9.7 (version code 97).

## 9.7 quality status
The new regions are procedural low-poly scene dressing generated by the Unity Editor pass. The train and aircraft are static visual set pieces; no train timetable, aircraft movement, airport traffic AI, or separate regional race maps are included in this pass. Placement, lighting, draw calls, visual overlap and frame time must be reviewed in Unity 2022.3.40f1 and profiled on real Android devices. No Unity compilation or APK build was run in this environment.


## Version 9.8 — Living Regional World Traffic
- The regional railway now includes a complete three-car passenger train assembly that moves slowly back and forth along its dedicated rail corridor.
- The airport passenger aircraft now performs a slow taxi loop along the runway instead of remaining a static landmark.
- Both ambient vehicles are grouped as single moving transforms, use no physics colliders, and are designed as lightweight background motion for mobile.
- Existing race road, checkpoints, vehicle handling and regional placements are preserved. These are ambient visual simulations, not full railway signalling, aircraft flight, airport AI or interactive transport systems.
- Android bundle version advanced to 9.8 (code 98).

## 9.8 quality status
The train and aircraft motion is source-level procedural animation and requires in-Unity scene review for route alignment, timing and visual clipping. No Unity compilation, APK build or physical Android performance test was run in this environment.
