# Sharp Shooter – Roadmap

What's left before the game is final. Tick items off as you go (`- [x]`).

**Suggested order:** Level exit → Death screen → Saving → Scrap + Workbench → Audio → Pause/Settings → Boss → More worlds → Polish

---

## Core idea: Scrap + Workbench (progression / replayability)

**Loop:** Hub → deploy → random generated level → kill enemies / clear rooms for **Scrap** → reach the **Exit** → back to hub with scrap → spend at the **Workbench** → deploy again stronger.
Dying = you keep only **50%** of the scrap from that run.

### Weapon upgrades (3 stats × 3 levels per weapon)

| Weapon | Upgrade 1 | Upgrade 2 | Upgrade 3 |
|---|---|---|---|
| Pistol | Damage | Magazine size | Reload speed |
| Machine Gun | Damage | Fire rate | Max ammo |
| Sniper | Damage | Reload speed | **Pierce** (shot goes through enemies) |
| Melee | Damage | Range | **Lifesteal** (heal on hit) |

- A weapon is only upgradable (or cheaper) once you've picked it up at least once – encourages trying every weapon.
- The 3rd level of each weapon is a perk that changes how it plays, not just a number.

### Character (suit) upgrades

- Max health (+2 per level)
- Move speed
- Ammo pouch (more max ammo for all weapons)
- Luck (higher enemy `dropChance`)

### Optional later: in-run boons

After each cleared room pick **1 of 3** cards (e.g. "+20% fire rate this run", "heal 3 HP"). Lasts only for the current run.

### How upgrades connect to the code

- **Never modify `WeaponSO` values at runtime** – in the editor that permanently changes the asset.
- Add an `Upgrades` class that stores levels per weapon (saved with `PlayerPrefs` / JSON) and exposes helpers like `GetDamage(WeaponSO w)` = `w.Damage + level * step`.
- Replace direct stat reads with those helpers:
  - `Assets/Scripts/Weapon.cs:52` – `weaponSO.Damage`
  - `Assets/Scripts/Active Weapon.cs:97` – `weaponSO.FireRate`
  - `Assets/Scripts/Active Weapon.cs:135, 149, 162` – `MagazineSize`
  - `Assets/Scripts/Active Weapon.cs:160` – `ReloadTime`
  - `Assets/Scripts/Active Weapon.cs:174, 176` – `MaxAmmo`
- `PlayerHealth` reads the max-health upgrade in `Awake`.

---

## 🔴 Core loop (the game doesn't work without these)

- [ ] **Level exit** – an exit in the farthest room that activates once that room is cleared and returns you to the hub.
- [ ] **Death screen** – currently dying reloads the level (`PlayerHealth.cs:53`). Show results, then return to the hub.
- [x] **Save system** – nothing is saved yet. Needed for scrap, upgrades and unlocked worlds.
- [ ] **Scrap currency** – dropped by enemies / rewarded per cleared room, shown on the HUD.
- [ ] **Workbench screen in the hub** + upgrade system (see above).
- [x] **World unlocking** – the `unlocked` flag in `HubMenu` is never changed by gameplay. Clearing a world unlocks the next one.

## 🟠 Content

- [ ] **3 locked worlds** (Bloom World, Rival Forge, Void Wreck) have no scene. `Main.unity` and `Spaceship.unity` aren't used in the hub – could become two of them. Or cut to 2 worlds.
- [x] **Boss** at the end of each world (or at least the last one).
- [ ] **Health pickup** – enemies only drop ammo / weapons now.
- [ ] **Difficulty scaling** – more / tougher enemies the deeper you go.
- [ ] **More enemy types or variants** (currently Robot, RobotGunner, Spider). Even a "heavy Robot" with more HP helps.

## 🟡 Game feel & polish

- [x] **Audio** (no AudioSources, no sound files). Shots, hits, enemy sounds, music, UI clicks.
- [x] **Pause menu** (Esc): Resume / Settings / Quit to Hub.
- [x] **Settings**: mouse sensitivity, volume, graphics quality (6 URP quality profiles already exist).
- [ ] **Weapon balance** – enemies have 2–3 HP; Pistol (dmg 2, rate 0.2) roughly matches the Machine Gun (dmg 1). Balance before adding upgrades.
- [ ] **Short tutorial / controls screen.**

## 🟢 Finishing

- [ ] Clean up scenes: remove `SampleScene.unity`, keep `Dev/` scenes out of the build.
- [ ] Make a real `.exe` build and play it start to finish on another PC.
- [ ] Credits for asset packs (GDTV, StarterAssets, SimpleFX, 3D Retro Plumbing & Wiring).
