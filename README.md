# 0xDEV.exe

An idle/clicker mobile game for Unity 2022 LTS (C#).

**Loop:** Click → earn money + fame → trigger LSP boss → earn tickets → pull gacha → equip better agent → click faster.

**Target progression:** $0 to $250M+

---

## Project Structure

```
Assets/
  Scripts/
    Data/               # Pure data classes and static configs (no MonoBehaviour)
      Enums.cs            # Grade, Company, ProjectScale, ProjectState, etc.
      SaveData.cs         # JSON-serialisable save schema + SerializableDictionary
      AgentData.cs        # Per-agent serialisable data + GetEffectiveLPS()
      ProjectTypeConfig.cs # 10 project types, scale multipliers, static registry
      GachaPool.cs        # 25 model names (5 per company), random helpers
      MilestoneConfig.cs  # 8 milestone tracks, GetTarget() per tier
      NarrativeConfig.cs  # 10 narrative entries, threshold lookup

    Managers/           # Singleton MonoBehaviours (DontDestroyOnLoad)
      GameManager.cs      # Root bootstrap; owns Update() agent tick
      EconomyManager.cs   # money / lifetimeEarnings; never < 0
      AgentManager.cs     # Roster, active agent, auto-equip logic
      FameManager.cs      # fameXP, fameLevel, lspAvailable state
      ProjectManager.cs   # IDLE/ACTIVE/COMPLETE state machine
      LSPManager.cs       # 150s boss timer; lines from clicks + agent
      GachaManager.cs     # Pity counter, pull resolution, ticket management
      UpgradeManager.cs   # codeLevel / reasoningLevel purchases
      MilestoneManager.cs # Stat tracking and tier rewards
      NarrativeManager.cs # Lifetime-earnings narrative triggers
      SaveManager.cs      # PlayerPrefs JSON persistence, auto-save 30s
      IAPManager.cs       # IAP stub (requires Unity IAP package)

    UI/                 # MonoBehaviour UI controllers (wire refs in Inspector)
      MainUIController.cs            # HUD, click button, LSP button, tabs
      ProjectUIController.cs         # Project selection and progress bar
      GachaUIController.cs           # Pull button, pity, roster list, ad button
      LSPUIController.cs             # LSP overlay with timer and progress
      UpgradeUIController.cs         # Upgrade shop (blocked during LSP)
      MilestoneUIController.cs       # Milestone progress list with toasts
      OfflineEarningsUIController.cs # Launch modal for offline earnings

    Utilities/          # Static helpers (no MonoBehaviour)
      NumberFormatter.cs # FormatMoney(), FormatNumber(), FormatTime()
      Formulas.cs        # All game formulas (single source of truth)

    Testing/            # Dev/QA only (stripped from release builds)
      CheatManager.cs          # Dev panel: add money, tickets, fame, etc.
      DeterministicSimulation.cs # Headless 20h session simulation (seed 42)
```

---

## Setup Instructions

### 1. Open in Unity

- Unity **2022 LTS** (2022.3.x recommended)
- Open folder `/home/user/0xdev-game/` as a Unity project
- Unity will create `ProjectSettings/`, `Packages/`, `Library/` automatically on first open

### 2. Scene Setup

Create a single scene (`Assets/Scenes/Main.unity`) with:

1. **GameManager** – empty GameObject, add `GameManager.cs` component
   - Sub-managers auto-create themselves if not pre-placed
2. **Canvas** (Screen Space – Overlay) – add `MainUIController.cs`
   - Wire all `[SerializeField]` references in the Inspector
3. Per-panel GameObjects:
   - `ProjectPanel` → `ProjectUIController.cs`
   - `GachaPanel` → `GachaUIController.cs`
   - `UpgradePanel` → `UpgradeUIController.cs`
   - `MilestonePanel` → `MilestoneUIController.cs`
   - `LSPPanel` → `LSPUIController.cs`
   - `OfflineEarningsModal` → `OfflineEarningsUIController.cs`

### 3. Required Packages

| Package | Purpose | Window → Package Manager |
|---------|---------|--------------------------|
| TextMeshPro | All UI text | Install + Import TMP Essentials |
| Unity IAP *(optional)* | `IAPManager.cs` purchases | `com.unity.purchasing` |
| Unity Ads *(optional)* | Rewarded ad in `GachaUIController.cs` | `com.unity.ads` |

Without Unity IAP: the `IAPManager.cs` stubs print warnings but do not break compilation.

### 4. Build Settings

- Platform: **Android** or **iOS**
- Minimum API: Android 8.0+ / iOS 13+
- Scripting Backend: IL2CPP
- Strip Engine Code: enabled for release

---

## Core Architecture

### Update Loop (agent tick)

```csharp
// GameManager.Update() – NO InvokeRepeating, NO coroutines
float linesThisFrame = AgentManager.GetLinesPerSecond() * Time.deltaTime;
```

During LSP, all lines (agent + clicks) go to the LSP line counter instead of the project.

### Singleton Pattern

All managers use the pattern:

```csharp
if (Instance != null && Instance != this) { Destroy(gameObject); return; }
Instance = this;
DontDestroyOnLoad(gameObject);
```

`GameManager.Awake()` calls `GetOrCreate<T>()` for each sub-manager so they can also be pre-placed in the scene or will self-instantiate.

### Save / Load

- **Storage:** `PlayerPrefs` key `"SaveData"` (JSON via `JsonUtility`)
- **Auto-save:** every 30 seconds + `OnApplicationPause` + `OnApplicationQuit`
- **Offline earnings:** calculated on load, capped at 8 hours (28800 s)
- **LSP crash guard:** if `lspWasActive == true` on load → treat as abandoned (no penalty)
- `SerializableDictionary` (parallel `List<string>` + `List<long>`) is used for milestone maps because `JsonUtility` cannot serialise `Dictionary<K,V>`

---

## Key Formulas Reference

```
fame_xp_needed(f)    = 450 * f
lsp_lines_needed(f)  = (2.0 + f * 1.5) * 150
lsp_money(f)         = 800 * f^2.2
lines_per_click(c)   = 1 + c * 3
code_cost(n)         = 200 * 2.2^(n-1)
reasoning_cost(n)    = 400 * 2.8^(n-1)
reasoning_mult(n)    = 1 + 0.25 * n
agent_lps            = company_base * grade_mult * reasoning_mult
offline_lines        = agent_lps * min(time_offline, 28800)
```

All formulas live in `Assets/Scripts/Utilities/Formulas.cs`.

---

## Gacha Pull Resolution

Exact implementation in `GachaManager.ResolvePull()`:

| Roll < | Grade | Notes |
|--------|-------|-------|
| Pity ≥ 100 | Singularity | pityCounter reset to 0 |
| 0.01 | Singularity | pityCounter reset to 0 |
| 0.05 | Frontier | |
| 0.15 | Aligned | |
| 0.40 | Finetuned | |
| else | Prototype | |

Duplicate rules:
- Same model, lower/equal grade → `PromoteGrade()` (grade + 1)
- Same model, already Singularity → +250 fameXP
- Higher grade pulled → set existing card to new grade
- Always auto-equip if new effective LPS > current equipped LPS

---

## IAP Products

| Product ID | Tickets | Price |
|------------|---------|-------|
| `ticket_pack_5` | 5 | $0.99 |
| `ticket_pack_15` | 15 | $2.99 |
| `ticket_pack_50` | 50 | $7.99 |
| `no_ads` | — | $1.99 (removes ad button) |

Implement by installing `com.unity.purchasing` and replacing the stubs in `IAPManager.cs`.

---

## Rewarded Ad

- **Reward:** 1 ticket
- **Cooldown:** 4 hours (real time, tracked via `lastAdTimestampUtc` in save)
- **Location:** Gacha screen only
- **Hidden if:** `noAdsPurchased == true`

Replace the editor stub in `GachaUIController.OnAdClicked()` with your Unity Ads / AdMob SDK call. Call `GachaManager.Instance.OnRewardedAdCompleted()` in the ad completion callback.

---

## LSP Rules

- Available when fameXP bar fills (level does NOT advance yet)
- 150-second flat timer
- Failure: no penalty; lspAvailable stays true (player can retry)
- Success: `lsp_money(f)` + 2 tickets + `fameLevel++`
- During LSP: project start, upgrade shop, and gacha are all blocked
- App kill during LSP → treated as abandoned on relaunch

---

## Deterministic Simulation (QA)

```csharp
// In any MonoBehaviour Start() or from CheatManager:
string log = DeterministicSimulation.RunSimulation(hours: 20f);
```

- Fixed seed 42 for reproducibility
- 1 tick/second, 1 click/sec, no starter agent
- LSP triggered when current LPS ≥ minimum LPS × 1.15
- Outputs hourly snapshots and key events to the Unity console

---

## Development Cheats

`CheatManager` is only compiled in `UNITY_EDITOR || DEVELOPMENT_BUILD`.

Available cheats via the in-game dev panel:
- Add $1K / $1M / $100M
- Add 10 / 100 tickets
- Force fame level up / fill fameXP
- Max code level (×10)
- Max reasoning level (×10)
- Delete save / force save
- Set pity to 99 (next pull guaranteed Singularity)

---

## Number Formatting

| Value | Display |
|-------|---------|
| < 1,000 | `$123` |
| < 1,000,000 | `$12.3K` |
| < 1,000,000,000 | `$12.3M` |
| ≥ 1,000,000,000 | `$1.2B` |

All internal money values use `double`, never `float`.
