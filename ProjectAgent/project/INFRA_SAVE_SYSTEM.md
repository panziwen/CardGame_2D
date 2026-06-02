# Save System

## Overview

The save system (`SaveSystemSever.cs`) provides split-format persistence with atomic writes, integrity checking, and legacy migration. Uses **Easy Save 3 (ES3)** as the serialization backend.

---

## Architecture

```
SaveSystemSever (Singleton)
  │
  ├── Split Format (current)
  │     ├── Battle.es3  → BattleShard (game state + player/NPC data)
  │     ├── World.es3   → WorldProgressSaveData
  │     ├── Meta.es3    → MetaProgressSaveData
  │     ├── Setting.es3 → GameSettingSaveData
  │     └── Header.es3  → SaveHeader (version, hash, flags)
  │
  ├── Backup Files (.bak.es3)
  │     └── Atomic writes: write .tmp → rename over old
  │
  ├── Legacy Snapshot (migration path)
  │     └── Single Snapshot.es3 file (monolithic)
  │
  └── Legacy Split (older format)
        └── 6 separate .es3 files (per data category)
```

---

## Data Structures

### `SaveSnapshot` (v16)

Top-level snapshot for migration/backward compat:

| Field | Version History |
| --- | --- |
| `Version` | Current = 16 |
| `SavedAt` | ISO-8601 timestamp |
| `CurGameSaveData` | Game state → migrated to BattleShard |
| `PlayerSaveData` | → migrated to BattleShard |
| `NpcSaveData` | → migrated to BattleShard |
| `GameSetting` | → persisted as Setting.es3 |
| `WorldProgress` | → persisted as World.es3 |
| `MetaProgress` | → persisted as Meta.es3 |

### `BattleShard` (Current Battle Data)

```csharp
class BattleShard {
    string SavedAt;
    CurGameSaveData CurGameSaveData;
    CharacterSaveData PlayerSaveData;
    CharacterSaveData NpcSaveData;
}
```

### `SaveHeader`

```csharp
class SaveHeader {
    int FormatVersion;      // = 1
    string SavedAt;
    string SnapshotId;      // GUID
    string IntegrityHash;   // SHA256 of serialized BattleShard
    bool HasBattle, HasWorld, HasMeta, HasSetting;
    bool IsContinueValid;   // Can player continue this save?
}
```

---

## Save Flow

```
Save(force)
  │
  ├─ BuildSnapshotFromRuntime(ds)
  │     ├─ Sync runtime state → save data
  │     ├─ Clone for continue (strip hand cards for security)
  │     └─ Build full SaveSnapshot
  │
  ├─ WriteSplitSnapshot(snapshot)
  │     ├─ Create BattleShard from snapshot subsets
  │     ├─ Build IntegrityHash (SHA256 of serialized snapshot)
  │     ├─ Write 5 atomic files + 5 backups
  │     └─ Atomic write: .tmp → rename over target
  │
  └─ MarkDirty = false
```

**Atomicity**: Each file is written to `{path}.tmp`, then `File.Move` replaces the old file. If any write fails mid-way, the old data remains intact.

---

## Load Flow

```
Load()
  │
  ├─ TryLoadBestAvailable()
  │     ├─ 1. Try split format (primary → backup)
  │     ├─ 2. Try monolithic snapshot (legacy)
  │     ├─ 3. Try legacy 6-file format (migration)
  │     └─ 4. All fail → create default snapshot
  │
  ├─ Integrity check (if header present)
  │     └─ Recompute SHA256 → compare with stored hash
  │
  ├─ ApplySnapshot(snapshot)
  │     └─ DataStream.I.ApplyLoadedSaveData(snapshot)
  │
  └─ Migration: Legacy → split format auto-saved after load
```

---

## Continue Save Logic

The `ContinueEntryEnabled` flag in `WorldProgressSaveData` controls whether the Start scene shows a Continue button.

- **Enabled**: When battle starts with valid Player + NPC participants
- **Disabled** (invalidated):
  - After round settlement
  - On bankruptcy protection trigger
  - On explicit `InvalidateContinueSave(reason)`
  - On `AbandonActiveChallenge(reason)`

Continue saves strip intra-round state (hand cards, current pot) to prevent save-scumming — only chips, dice pool, and progression data persist.

---

## Migration History

| Version | Change |
| --- | --- |
| v1 | Initial monolithic format |
| v2-v10 | Various schema expansions |
| v11 | Split format introduction |
| v12 | Dice pool persistence |
| v13 | Linkage state persistence |
| v14 | Integrity hash |
| v15 | Backup file rotation |
| v16 | Destiny memory + obsession state |

---

## Key Constants

| Constant | Value | Purpose |
| --- | --- | --- |
| `SplitFormatVer` | 1 | Current header format |
| `CurSnapshotVer` | 16 | Current data version |
| `AutoSaveTime` | 60s (configurable) | Auto-save interval |
| `SlotBasePath` | `SaveData/Slot_0` | Save slot directory |

---

## Settings Persistence

`GameSettingSaveData` is loaded/saved independently (no battle state dependency):

| Field | Default |
| --- | --- |
| AutoSave | true |
| Language | English |
| MusicVolume | 1.0 |
| SfxVolume | 1.0 |
| Resolution | 1920×1080 |
| FullScreen | true |
| LoadoutPreferredDiceType | (unset) |
| LoadoutPreferredMagicSkillId | (unset) |
