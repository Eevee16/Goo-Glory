# Goo & Glory - Prototype 02.1

**Camera, movement, dodge, combat foundation, slime launcher, enemies, and a boss with a defiance bar.**
Plays with **keyboard + mouse**, **Xbox** controllers, and **PlayStation** controllers.
Placeholder art only (capsules, cubes, flat colors). Built for **Unity 6.3 LTS - C# - Input System - URP**.

| | |
|---|---|
| Project | Goo & Glory (desktop, isometric 2.5D action RPG, two players on one screen) |
| Team | Cerezo, John Ivan - Hiquiana, Bryan Eric - Leocadio, Ram David Raphael - Oronce, Rryor - Sison, Kent Rashaun |
| Version | 0.2.1 (prototype) |
| Updated | December 23, 2026 |
| Checking | Before December 25 |
| Reference for feel | Hades (fixed iso camera, short i-frame dash, telegraphed attacks, hit-stop and shake on impact) |

> **Status:** written and reviewed, but **not yet compiled in the Unity editor**. The checks that could be run outside
> Unity passed (balanced syntax in all 37 C# files, valid JSON, cross-references, and the expected values of the
> pure-logic tests). Do the first-run check below before building anything on top of it. If something doesn't compile,
> copy the exact Console message to whoever owns this prototype.

## TL;DR

1. Copy `Assets/_Project` into a Unity 6.3 **Universal 3D** project (Input System package installed).
2. Menu **GooGlory > Build Iso Sandbox Scene**, then press **Play** and click inside the Game view.
3. Join with **Space / Enter** (keyboard + mouse) or **A / Start** (Xbox) / **Cross / Options** (PlayStation). Move
   **WASD / Left Stick**, dodge **Space / B / Circle**, melee **Left Click / X / Square**, launch slimes **Right Click, Middle Click /
   RT, RB / R2, R1**, and aim with the **mouse** or **Right Stick**. **F2** opens the live tuning panel.

## What's in the prototype

| Area | Status | Where |
|---|---|---|
| Fixed isometric camera, follow and zoom-to-fit | Done | `IsometricCameraRig` |
| Movement: WASD / Left Stick | Done | `PlayerController` |
| Dodge with i-frames: Space / B (chaining optional) | Done | `PlayerController`, `PlayerTuning` |
| Placeholder models and environment, Xbox default layout | Done | Built by **Build Iso Sandbox Scene** |
| Two players, choose keyboard + mouse or controller by joining | Done | `LocalPlayerSpawner` |
| **Keyboard + mouse, Xbox, and PlayStation support** (mouse aim, adaptive button names, light bar) | Done | `Input/`, `ControllerGlyphs`, `PlayerController` |
| Co-op camera tether, arena bounds, shake, hit-stop | Done | `IsometricCameraRig`, `HitStop` |
| Melee attack, damage system, downed and revive | Done | `PlayerController`, `Combat/` |
| **Slime launcher** (mixing order, charges, melee recharge) | Done | `Slimes/` |
| **Basic enemies** (chaser, spitter) and **wave spawning** | Done | `Enemies/` |
| **Boss with defiance bar, stagger, and weak point** | Done | `BossController`, `DefianceMeter` |
| Win and lose conditions, encounter retry | Done | `EncounterManager` |
| Live tuning panel, timelines, edit-mode tests | Done | `TuningPanel`, `Tests/` |
| Exact dodge timing | Deferred on purpose | Tune with the F2 panel |

## First-run verification checklist

Use this to confirm everything works in Unity (about 25 minutes).

**Setup**
- [ ] The project compiles with no errors, and a **GooGlory** menu appears
- [ ] **Build Iso Sandbox Scene** finishes and creates `IsoSandbox.unity` plus four slimes, two enemy prefabs, and a tuning asset
- [ ] Pressing Play shows no red errors in the Console
- [ ] Window > General > Test Runner > EditMode > **Run All** passes

**Camera, movement, and co-op**
- [ ] The camera angle never rotates, and it follows the hunter(s)
- [ ] WASD and the Left Stick move the hunter camera-relative (W goes up-screen), and diagonals aren't faster
- [ ] Keyboard and a controller can both join, and each only controls its own hunter
- [ ] Keyboard + mouse: a reticle follows the cursor, left click swings toward it, right click launches toward it
- [ ] An Xbox controller and a PlayStation controller both work, and the on-screen button names match each one (B / RT vs Circle / R2)
- [ ] A PlayStation controller's light bar turns the hunter's color (orange for P1, teal for P2)
- [ ] With both hunters far apart, the camera zooms out and the tether stops them leaving the screen

**Dodge and combat**
- [ ] Space / B dodges, and dodging through a red strike zone raises `dodged` instead of `hit`
- [ ] J / X swings and damages the Training Dummy, with a short hit-stop, and each landed swing adds charge
- [ ] At 0 health a hunter goes down, and a partner holding E / A revives them

**Slime launcher**
- [ ] K / RT fires slot 1 then slot 2, and L / RB fires slot 2 then slot 1 (the HUD shows the two different reaction names)
- [ ] Each shot costs a charge, the pips under the hunter drain, melee hits refill them, and an empty launcher does nothing
- [ ] Pressing 1 / 2 (or D-pad left / right) swaps the slime in a slot
- [ ] Shots snap toward a nearby enemy; with a controller the right stick overrides that
- [ ] A control reaction visibly slows, stuns, or pulls enemies in its ring

**Enemies and the boss**
- [ ] About 3 seconds after Play, wave 1 spawns (3 chasers). Chasers show a cone warning before they swipe, and spitters show a thin aiming line before they fire
- [ ] After wave 3 is cleared, "Area cleared! The boss awakens." appears and the boss starts moving
- [ ] The boss's blue defiance bar drops when control reactions hit it, and breaking it staggers the boss with a yellow weak-point sphere on top
- [ ] While staggered, slime reactions do much more damage (watch the red health bar)
- [ ] Defeating the boss shows "HUNT COMPLETE", and everything resets a few seconds later
- [ ] If every hunter goes down, "ALL HUNTERS DOWN" shows and the encounter resets

## Controls and supported devices

The game supports **keyboard + mouse**, **Xbox** controllers, and **PlayStation** controllers (DualShock 4 and
DualSense). Switch Pro controllers and most other gamepads work too. Every gamepad uses the same generic layout, so they
all control identically; only the button names on screen differ.

| Action | Keyboard + mouse | Xbox | PlayStation |
|---|---|---|---|
| Move | WASD | Left Stick | Left Stick |
| Dodge | Space | B | Circle |
| Melee attack | J or Left Click | X | Square |
| Launch: slot 1 then slot 2 ("A > B") | K or Right Click | RT | R2 |
| Launch: slot 2 then slot 1 ("B > A") | L or Middle Click | RB | R1 |
| Aim | Mouse cursor | Right Stick | Right Stick |
| Swap the slime in slot 1 / 2 (testing) | 1 / 2 | D-pad left / right | D-pad left / right |
| Revive a downed partner (hold) | E | A | Cross |
| Join | Space or Enter | A or Start | Cross or Options |
| Leave | Backspace | View | Create / Share |
| Debug HUD / Tuning panel | F1 / F2 | - | - |

**Choosing your device:** each hunter joins by pressing a button on the device they want to use. Any mix works
(keyboard + mouse with a controller, or two controllers, including one Xbox and one PlayStation). Slots fill in join
order, and each player only receives input from their own device. A player is removed automatically if their controller
is unplugged.

**Aiming:** melee and launches go toward the aim point. With the **mouse**, that is the cursor (a small crosshair in your
color shows it, and lobbed shots land on it). With a **controller**, the Right Stick aims. With no aim input, shots go the
way you're moving or facing and snap to a nearby enemy (aim assist).

**Device details**
- **Button names adapt:** the on-screen prompts (debug HUD, revive prompt, join prompt) show the names for each hunter's own
  device, such as "Circle" on a PlayStation pad and "B" on an Xbox pad.
- **PlayStation light bar:** a DualShock 4 or DualSense takes its hunter's color, so two players can tell pads apart.
- **Rumble:** works on Xbox and PlayStation controllers.
- **Mouse is optional:** a keyboard-only player still plays fully (they aim by moving, with aim assist).
- **Steam Input or DS4Windows:** a PlayStation pad remapped to look like an Xbox pad also works.

## Slimes and reactions

Every hunter equips **two slimes** in a wrist launcher. Every slime carries two halves: a **travel** half and an
**impact** half. Mixing uses the **travel of the first slime** and the **impact of the second**, so the same pair makes
two different attacks depending on the order.

| Slime | Travel (when first) | Impact (when second) | Boss defiance drain |
|---|---|---|---|
| **Ember** (orange) | Bolt: fast straight shot | Burst: area damage | none (damage only) |
| **Mire** (green) | Lob: slow arc over obstacles, lands at the aim point | Mire: slows enemies in the puddle | 15 |
| **Volt** (yellow) | Pierce: passes through everything, impacts each target | Shock: stuns | 35 |
| **Tide** (blue) | Scatter: fan of 3 pellets | Vortex: pulls enemies to the center | 25 |

All 12 reactions (rows = first slime, columns = second):

| First \ Second | Ember (Burst) | Mire (Slow) | Volt (Stun) | Tide (Pull) |
|---|---|---|---|---|
| **Ember** (Bolt) | - | Bolt that slows | Bolt that stuns | Bolt that pulls |
| **Mire** (Lob) | Lob that explodes | - | Lob that stuns | Lob that pulls |
| **Volt** (Pierce) | Pierce, explodes on each | Pierce, slows each | - | Pierce, pulls each |
| **Tide** (Scatter) | Scatter that explodes | Scatter that slows | Scatter that stuns | - |

**Default loadouts:** P1 = Ember + Volt (damage and a big stun). P2 = Mire + Tide (slow and pull). Swap slimes in a slot
with 1 / 2 or the D-pad to try any combination.

**Charges:** each launch costs 1 charge (max 3, start with 2). Each melee swing that connects restores 0.5.
**Control reactions** (slow, stun, pull) are the ones that drain a boss's defiance bar.
Shots pass through a hunter who is dodging with i-frames, and your own shots never hurt your partner.

## Enemies

| Enemy | Behavior | Counterplay |
|---|---|---|
| **Chaser** | Runs at the nearest hunter, shows a cone warning, then lunges with a swipe | The direction locks when the warning starts: sidestep or dodge |
| **Spitter** | Keeps its distance, shows a thin aiming line, then fires a projectile | Sidestep, or dodge through the shot with i-frames |
| **Training Dummy** | Stationary slam with a growing red-yellow disc (also has `alwaysAttack` for dodge practice) | Dodge through the strike |

Slows, stuns, and pulls work on all of them (a stun cancels an attack in progress). **Waves** spawn from four points
around the arena: wave 1 = 3 chasers, wave 2 = 2 chasers + 2 spitters, wave 3 = 4 chasers + 2 spitters.
Edit the waves on the `WaveSpawner` object.

## The boss and defiance

The boss stays dormant and untargetable until the waves are cleared (`gate` on the boss). Then it cycles through three
telegraphed attacks: a **slam** (disc), a **cone sweep**, and a **projectile ring**, never repeating the same one twice.

- **Defiance bar (blue):** control reactions drain it by their slime's drain value. It slowly refills if left alone.
- **Break:** at zero the boss **staggers for 5 seconds**: it stops attacking and a yellow **weak point** appears on top.
- **Weak point:** slime reactions do **2.5x damage** while it's exposed. Melee does normal damage.
- **Recovery:** when the stagger ends the bar refills and the boss can't be staggered again for 4 seconds.
- **Boss resistances:** it can't be stunned or pulled (those drain defiance instead), and slows are half as strong.

**Teamwork:** one hunter breaks defiance with control reactions while the other saves a reaction for the exposed weak point.

## Win and lose

- **Win:** defeat the boss. "HUNT COMPLETE" shows, then the encounter resets after 6 seconds.
- **Lose:** every hunter downed. A downed hunter can be revived by a standing partner; if all are down the attempt ends
  and the pair retries the encounter after 2.5 seconds. (A solo hunter who goes down also triggers a retry.)

## Player state machine

```
          +--------- Idle <-> Move ---------+          (free movement)
          |             |                   |
     dodge pressed   melee / launch    Interact held near a downed partner
          v          pressed                v
        Dodge  <--(cancel)--  Attack / Cast   Reviving
          |                     |               |
          +---------------------+---------------+--> back to Idle/Move

   health reaches 0 (any state)  -->  Downed  --revived / retry-->  Idle
```

- **Priority when several inputs are buffered:** dodge, then melee, then launch (A before B), then revive.
- **Input buffer:** a press slightly too early is remembered (`inputBuffer`) and fires as soon as it can.
- **Dodge cancel:** a buffered dodge cancels a melee swing or a cast after a short delay, and always cancels a revive.
- **Casting** slows movement briefly (`castMoveMultiplier`) but doesn't root you.
- **Downed hunters** can't act and take no damage. After a revive they get half health and a short invulnerability window.

## Damage system

| Piece | Role |
|---|---|
| `DamageInfo` | Everything in a hit: amount, source team and object, knockback, hit-stop/shake multipliers, `isReaction`. Build it with `DamageInfo.Create(...)`. |
| `IDamageable` | Implemented by anything that takes damage (`PlayerHealth`, `EnemyBase`). |
| `Hurtbox` | Put on any collider that can be hit; routes the hit to the `IDamageable` on it or its parent. |
| `Hitbox` | Instant hit queries: `Sphere`, `Box`, `Disc`, `Arc`. Each target is hit once per call. |
| `Team` | `Player`, `Enemy`, `Neutral`. Same-team hits are ignored (no friendly fire); `Neutral` hazards hit everyone. |

```csharp
var info = DamageInfo.Create(15f, Team.Enemy, gameObject, transform.position, knockback: 8f);
Hitbox.Disc(transform.position, 3.5f, 3f, info);
```

## Tuning the feel

All hunter feel numbers live in one shared asset: `Assets/_Project/Tuning/PlayerTuning.asset`. Slime stats live in
`Assets/_Project/Slimes/*.asset`. Enemy and boss numbers are on their components in the inspector.

**Live tuning panel (F2):** sliders for every hunter value, applied instantly to both hunters. In the editor, edits are
saved into the asset (press Ctrl+S to write it to disk). **Revert** restores the values from when you pressed Play.
The panel also shows two timelines: the **dodge** (startup, **i-frames in cyan**, recovery, cooldown) and the **attack**
(wind-up, active, recovery, with a cyan strip where a dodge can cancel), each with a playhead per hunter.

| Group | Field | Default | What it does |
|---|---|---|---|
| Dodge | `dodgeDuration` | 0.35 s | Total length of the dash |
| | `dodgeSpeed`, `start/endSpeedMultiplier` | 14, 1.2 -> 0.5 | Dash speed and how it fades |
| | `iFrameStart`, `iFrameDuration` | 0.04 s, 0.22 s | Delay before, and length of, invulnerability |
| | `dodgeCooldown`, `inputBuffer` | 0.35 s, 0.12 s | Lockout after a dodge/chain; early-press memory |
| Chaining | `dodgeChainCount`, `chainGap`, `chainWindow` | 1 (off), 0.08 s, 0.4 s | Hades-style double dash (try 2) |
| Melee | `attackWindup/Active/Recovery` | 0.08 / 0.10 / 0.18 s | Swing timing (the hit lands at the end of wind-up) |
| | `attackRange`, `attackArcDegrees`, `attackDamage` | 2.2, 150, 10 | Size and strength of the swing |
| | `attackCanDodgeCancel`, `attackDodgeCancelFrom` | on, 0.08 s | Hades-style dodge cancel |
| Launcher | `maxCharges`, `startCharges`, `chargePerMeleeHit` | 3, 2, 0.5 | The charge economy |
| | `launchCooldown`, `castDuration`, `castMoveMultiplier` | 0.3 s, 0.18 s, 0.45 | Pace of firing |
| | `aimAssistAngle`, `aimAssistRange` | 35, 18 | How strongly shots snap to enemies |
| Revive | `reviveTime`, `reviveRange` | 1.5 s, 2.2 | Hold time and reach |
| Feedback | `trailTime`, `dust*`, `*Rumble*`, `hit*`, `attackHitStop` | - | Trail, dust, rumble, hit-stop, shake |

`PlayerController` also has `passThroughOtherPlayers` (on by default): hunters walk through each other instead of
blocking a dodge.

## Camera and co-op

Select `CameraRig` > **IsometricCameraRig**:

- **Tether** (`tetherMode`): keeps both hunters within one max-zoom screen. *Soft* (default) is a rubber-band pull-back
  then a hard stop; *Hard* is a hard stop only; *Off* lets the camera zoom out to `maxOrthoSize`. Only the hunter who
  moved is pushed back, so a hunter standing still is never dragged.
- **Arena bounds** (`useArenaBounds`, `arenaMin`, `arenaMax`): the camera never shows past the arena edge. Select the rig
  to see the bounds as a yellow outline in the Scene view.
- **Shake** (`shakeIntensity`): global multiplier (accessibility). Combat code can call
  `IsometricCameraRig.Shake(amplitude, duration)` and `HitStop.Freeze(duration)` from anywhere.

## Folder structure

```
Assets/_Project/
  Editor/                           (assembly: GooGlory.Editor)
    PrototypeSceneBuilder.cs        Menu tool: builds the sandbox scene, prefabs, materials, slimes, tuning asset
  Input/
    GooGloryControls.inputactions   "Player" map. Schemes: KeyboardMouse (mouse optional) and Gamepad (any pad)
                                    Actions: Move, Dodge, Attack, Interact, LaunchA/B, Aim, Pointer, CycleSlot1/2
  Scripts/                          (assembly: GooGlory.Runtime)
    Camera/IsometricCameraRig.cs    Fixed ortho camera: follow, zoom-to-fit, tether, arena bounds, shake
    Combat/                         DamageInfo (Team, IDamageable), Hitbox queries, Hurtbox
    Core/EncounterManager.cs        Win / lose detection and retry; IResettable
    Enemies/                        EnemyBase, ChaserEnemy, SpitterEnemy, TrainingDummy, BossController,
                                    DefianceMeter, Telegraph, WaveSpawner
    Feedback/                       HitStop (time freeze), Fx (placeholder materials and impact rings)
    Player/                         PlayerController (state machine), PlayerHealth, PlayerTuning, PlayerFeedback,
                                    ActionBuffer, DodgeChain, LocalPlayerSpawner, ControllerGlyphs
    Slimes/                         SlimeData, Reaction (the mix), SlimeLauncher, Projectile, ReactionImpact, AimMath
    Debug/                          DebugHUD (F1), WorldHUD (bars, boss bar), TuningPanel (F2), TestStrikeZone
  Tests/EditMode/                   (assembly: GooGlory.Tests.EditMode) logic tests
  (generated by the builder: Prefabs/, Materials/, Scenes/, Tuning/, Slimes/)
```

## Quick start

1. If you have an older copy of `_Project` in your project, delete it first so no old scripts linger.
2. Copy the `Assets/_Project` folder into your project's `Assets/` folder.
3. Wait for Unity to finish compiling (a **GooGlory** menu appears in the top menu bar).
4. Click **GooGlory > Build Iso Sandbox Scene**. It creates the tuning asset, four slimes, the player and enemy prefabs,
   materials, and `Assets/_Project/Scenes/IsoSandbox.unity`. Safe to re-run: prefabs and the scene are overwritten, but
   your `PlayerTuning` and `Slime` assets are kept so tuned values are never lost.
5. Press **Play**, **click inside the Game view** so it has focus, then join.
6. Optional: copy `.gitignore` to your Unity project root (next to `Assets/`).

**Requirements:** Unity 6.3 LTS, a Universal 3D (URP) project, the **Input System** package, and Project Settings >
Player > Active Input Handling set to *Input System Package (New)* or *Both* (Unity will ask to restart).

## Running the tests

Window > General > Test Runner > **EditMode** tab > **Run All**. They cover i-frame timing, tuning validation, dodge
chaining, the input buffer, damage team rules, knockback math, slime mixing order, aim assist, the defiance bar, controller-style
detection, and the input asset itself (every action must be bound on keyboard + mouse and on gamepad, and every gamepad
binding must use the generic layout)
(63 tests). If the Test Runner window is empty, install the **Test Framework** package.

## Troubleshooting

| Problem | Fix |
|---|---|
| No **GooGlory** menu | Scripts haven't compiled. Check the Console for errors; make sure the Input System package is installed. |
| `The type or namespace 'InputSystem' does not exist` | Install the Input System package (Package Manager). |
| Pressing keys/buttons does nothing | Active Input Handling must be *Input System Package (New)* or *Both*. Also click inside the Game view to give it focus. |
| `Action 'LaunchA'` (or `Attack`, `Interact`, `Aim`, `Pointer`, `CycleSlot1`) `not found` | You're using an old input actions file. Replace it with the one in this package, then re-run the builder. |
| "Input actions not found" when building | `Input/GooGloryControls.inputactions` is missing or hasn't imported yet. Re-copy the folder. |
| Launching does nothing | The launcher is out of charges (watch the pips). Land melee hits to recharge. |
| No slimes equipped / empty launcher line in the HUD | Re-run the builder; the Player prefab's `SlimeLauncher` needs the roster and default loadouts. |
| Enemies never spawn | The `WaveSpawner` needs both prefabs assigned. Re-run the builder to regenerate them. |
| The boss doesn't move or take damage | It is gated until the waves are cleared. Clear all 3 waves, or clear `gate` on the Boss object to test it directly. |
| The boss isn't staggering | Only control reactions (slow, stun, pull) drain defiance. Ember's Burst does not. Check the blue bar. |
| Hits don't register on a hunter or enemy | Each needs a `Hurtbox` on its collider. Re-run the builder to regenerate the prefabs. |
| Everything is pink/magenta | The project isn't using URP, or no URP asset is assigned in Project Settings > Graphics. |
| Shots, trail, dust, or rings are pink or missing | They use the built-in `Sprites/Default` shader. Re-run the builder to regenerate the `FX_Sprite` material. |
| Controller isn't detected | Plug it in before pressing Play, or press a button on it. Check Window > Analysis > Input Debugger. |
| PlayStation controller isn't detected | Connect it by USB or Bluetooth before pressing Play and check the Input Debugger. On Windows, if Steam is open it may grab the pad: either enable Steam Input for the game or close Steam. DS4Windows also works (it presents the pad as an Xbox controller). |
| Button names on screen show the wrong controller | Names come from the device's reported name. A pad that reports as "Controller" is shown with Xbox names; everything still works. |
| Mouse aim points the wrong way or feels off | Aim uses the cursor's position on the ground plane at chest height. Make sure the Game view has focus and the hunter is on screen. |
| Clicking the Game view to focus it swings a weapon | The first click can reach the game. Click an empty part of the Game view, or press Space to join after focusing. |
| Clicking on the F2 tuning panel swings a weapon | It shouldn't (clicks over the open panel are ignored). If it does, the panel isn't registering the pointer; hide it with F2 while playing. |
| No mouse aim and no crosshair | The hunter joined on a controller. Join with Space / Enter to use keyboard + mouse. |
| No rumble | Rumble only plays on controllers, and on some platforms only while the Game view has focus. |
| Hunters can't move apart | That's the tether. Set `tetherMode` to Off on the CameraRig to compare. |
| Camera won't follow to the edge of the map | That's the arena bounds. Untick `useArenaBounds` or resize `arenaMin`/`arenaMax`. |
| Tuned values in the panel were lost | In the editor, press Ctrl+S after tuning to save the asset. They don't persist in built games. |
| Game seems frozen briefly on hits | That's hit-stop. Set `hitStopDuration` and `attackHitStop` to 0 in the tuning panel to compare. |
| Test Runner is empty or tests don't compile | Install the **Test Framework** package; the tests live in `Tests/EditMode`. |

## Not included yet (intentional)

Hunt structure across scenes (lobby, area, separate boss arena), the lobby where slimes are chosen and upgraded, saving
progress, a proper UI (the join prompt, HUDs, and panels are throwaway `OnGUI`), final animation and timings, audio and
VFX, real models, a pause menu, input rebinding, and remembering a player's device between sessions, and play-mode tests. The melee attack is a single placeholder swing
with no combo. Slime stats and enemy numbers are first guesses and need playtesting.
