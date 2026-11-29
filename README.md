<div align="center">

# Cosmos Merge

**A 2D Physics Drop-and-Merge Arcade Puzzle & EdTech Adventure for Android**

[![Unity](https://img.shields.io/badge/Unity-6000.6.11f1-000000?logo=unity&logoColor=white)](https://unity.com/)
[![Platform](https://img.shields.io/badge/Platform-Android%20(API%2026--36)-3DDC84?logo=android&logoColor=white)](https://developer.android.com/)
[![Pipeline](https://img.shields.io/badge/Render%20Pipeline-URP%202D%20%2B%20Bloom-7C3AED)](#visuals--audio)
[![Architecture](https://img.shields.io/badge/ABI-ARM64%20%7C%20ARMv7%20(IL2CPP)-0EA5E9)](#build--optimization)

</div>

---

## About

**Cosmos Merge** (`com.cosmosgames.cosmosmerge`) is a Suika-inspired 2D physics merge puzzle built with **Unity 6** and **Universal Render Pipeline (URP)**. Players drop glowing orbs into a neon glass jar—merging identical tiers into larger celestial bodies, tropical fruits, or deep-sea creatures while learning bite-sized science fun facts along the way.

---

## Visual Preview

| Home & Star Chest | Cryo Thaw & Rescue | Stone Blockers & Fever | 30-Level Map |
| :---: | :---: | :---: | :---: |
| ![Home](docs/screenshots/home.png) | ![Cryo](docs/screenshots/gameplay_cryo.png) | ![Stone & Fever](docs/screenshots/gameplay_stone_fever.png) | ![Map](docs/screenshots/adventure_map.png) |

---

## Key Features

### 3 Living Theme Worlds (33 Tiers + Fun Facts)
- **World 1 — Solar System (`planets`):** `Asteroid` → `Moon` → `Mercury` → `Mars` → `Venus` → `Earth` → `Neptune` → `Uranus` → `Saturn` → `Jupiter` → `Sun`
- **World 2 — Cute Fruits (`fruits`):** `Blueberry` → `Cherry` → `Strawberry` → `Tangerine` → `Lemon` → `Kiwi` → `Peach` → `Apple` → `Pineapple` → `Melon` → `Watermelon`
- **World 3 — Deep Ocean (`ocean`):** `Shrimp` → `Clownfish` → `Crab` → `Sea Turtle` → `Octopus` → `Penguin` → `Dolphin` → `Manta Ray` → `Hammerhead` → `Orca Whale` → `Blue Whale`

Every newly merged tier unlocks an **EdTech Discovery Toast** and saves its science fact into the **Cosmic Atlas**.

### Game Modes & Role-Separated Progression
- **Adventure Campaign (30 Levels):**
  - **Relaxed Onboarding** (`L1–3`, `L11`, `L21`): No timer and unlimited drops for smooth learning.
  - **Classic Puzzle (~65–70%)**: Timer-free tactical **Drop Limits** with 3-star efficiency grading.
  - **Timer Rush (~25%)**: Unlimited drops with high-energy **Countdown Timers** (`115s–195s`).
  - **Boss Finales (`L10`, `L20`, `L30`)**: Generous move budgets to forge the top tier (`Sun`, `Watermelon`, `Blue Whale`).
- **Endless Mode:** Open sandbox high-score chasing with per-theme best scores and Hall of Fame benchmarks.

### Interactive Mechanics & Obstacles
- **Predictive Aim & Merge Lock-On:** `CircleCast` landing reticle + golden lock-on halo when aiming directly over a matching orb.
- **Swap Held ↔ Next Orb:** Tap the active queue ring to swap your current orb with the next queued orb.
- **Combo & 2x Cosmic Fever:** Rapid consecutive merges (`<= 1.55s`) fill the 3-segment Fever gauge and ignite **2x Cosmic Fever** rainbow borders.
- **Cryo Frozen Orbs & Stone Blockers:** Thaw frozen orbs via nearby merge shockwaves (`< 2.25u`), and crack/shatter 2-HP **Stone Blockers** (`< 2.35u` or Meteor Strike).
- **4 Cosmic Power-Ups:** **Black Hole Clear**, **Meteor Strike**, **Gravity Shake**, and **Cosmic Upgrade** (usable with Coins, Rewarded Ads, or VIP).
- **In-Game Rescue & Progression:** Emergency `+5 Drops` / `+20s` rescue trigger, one-time Run Revive, **Daily Bonus** (`+100` Coins), **Star Milestone Chest** (`+150` Coins every 10 stars), and 8 Achievements.

### Visuals & Audio
- **URP Post-Processing:** Configured `Bloom`, `Vignette`, and `ColorAdjustments` in `CosmosVolumeProfile.asset`.
- **128px SDF Vector UI Icons & Interactive Toys:** Crisp procedural SDF HUD/modal icons, tap-to-poke planet jelly bounces with pentatonic chimes, and theme-reactive ambient particles (shooting stars, fireflies, ocean bubbles).

---

## Project Structure

```text
CosmosMerge/
├── Assets/
│   ├── _Project/
│   │   ├── Data/                  # ThemeConfig ScriptableObjects (Planets, Fruits, Ocean)
│   │   ├── Editor/                # Asset processing & Android ASTC/build optimization tools
│   │   ├── Resources/Cosmic/      # Theme backdrops, planet/fruit/ocean sprites, power-up icons
│   │   ├── Settings/              # URP Pipeline & CosmosVolumeProfile assets
│   │   ├── Scripts/
│   │   │   ├── Audio/             # AudioManager (BGM, SFX, pentatonic pokes, Android haptics)
│   │   │   ├── Core/              # GameManager, LevelConfig, SaveService, SpriteFactory, Palette
│   │   │   ├── Gameplay/          # DropController, MergeItem, PowerUpController, DangerLineDetector,
│   │   │   │                      # InteractiveToyController, SpaceAtmosphereController, VfxController
│   │   │   ├── Monetization/      # MonetizationCoordinator, AdService (LevelPlay), SubscriptionService (IAP v5)
│   │   │   └── UI/                # GameShellUI, AtlasAndMapModals, UiKit
│   │   └── Tests/EditMode/        # NUnit tests (CosmosMergeTests.cs)
│   ├── Scenes/SampleScene.unity   # Main single-scene entry point
│   └── link.xml                   # Managed stripping preservation rules
├── docs/screenshots/              # README visual previews
├── Packages/manifest.json         # Trimmed Unity 6 package & module dependencies
└── ProjectSettings/               # Android IL2CPP, R8 minify & stripping configuration
```

---

## Tech Stack & Build Configuration

| Setting | Value |
| :--- | :--- |
| **Unity Version** | `6000.6.11f1` (Unity 6) |
| **Package Identifier** | `com.cosmosgames.cosmosmerge` |
| **Android SDK** | Min `API 26` (Android 8.0+) / Target `API 36` |
| **Scripting Backend** | `IL2CPP` (`ARM64` + `ARMv7`), `OptimizeSize`, `Master` |
| **Stripping & Minify** | `ManagedStrippingLevel.Medium` (`link.xml`), `AndroidMinifyRelease: 1`, `ASTC 6x6` |
| **Monetization Hooks** | Unity LevelPlay `9.6.0` (Ad Mediation), Unity IAP `5.6.0` (`vip_monthly_pass`), Optional CloudSave |

---

## Development & Testing

### Running EditMode Unit Tests
With the Unity Editor open (with `com.unity.pipeline` active):
```powershell
unity cmd --project-path "d:\Dev\android_app\CosmosMerge" test run --mode editor
```
Or standalone:
```powershell
unity test "d:\Dev\android_app\CosmosMerge" --mode EditMode
```

### Android Build Notes
- **Testing:** Exports a debug-signed `.apk` via `Assets/Settings/Build Profiles/Android.asset`.
- **Store Release (Planned):** Configure production LevelPlay Ad Unit IDs (`AdService.cs`), Google Play Billing product (`vip_monthly_pass`), attach a release upload keystore, and export an `.aab` bundle for per-ABI size splitting on Google Play.
