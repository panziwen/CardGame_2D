# Chip Economy System

## Overview

The chip economy governs all non-betting chip flows — acquisition, cross-chapter inheritance, shop exchange, and risk management. While `BettingSystem` handles per-round wagering, this system manages the **meta-layer economy** that persists across matches and chapters.

---

## 1. Initial Chips

| Scenario | Amount |
| --- | --- |
| New save or new chapter start | 1000 chips |
| Per-character adjustment | Varies (e.g., Gambler +100, Prophet -100) |

---

## 2. Chip Acquisition

| Source | Details |
| --- | --- |
| **Match Victory** | Win a round → gain opponent's contributed chips |
| **Dice / Magic Events** | Good events grant fixed rewards (e.g., +200, +50% bet refund) |
| **Chapter Boss** | 500–2000 chips depending on difficulty |
| **Challenge Achievements** | One-time rewards for "5 consecutive wins", "clear without magic cards", etc. |
| **Legacy Mode** (optional) | On high-difficulty failure, retain 10–20% of chips as starting legacy |

---

## 3. Chip Spending

| Use Case | Cost | Notes |
| --- | --- | --- |
| **Standard betting** | Per poker rules | Small blind / big blind / call / raise / all-in |
| **Extra dice roll** | 50–200 chips | Re-roll a bad event or gain an extra roll |
| **Dice upgrade** | Shop price | D6 → D8 unlock in inter-chapter shop |
| **Magic card activation** | 100–500 chips | Most powerful magic cards require chip payment |
| **Character skill activation** | Varies | Certain active skills cost chips to trigger |
| **Inter-chapter shop** | 200–1000 chips | Temporary buffs, dice reforges, magic card packs |

---

## 4. Cross-Chapter Inheritance

```
Chapter N clear → remaining chips → 10% tariff deducted → Chapter N+1 start
```

- **Tariff rate**: Adjustable by chapter difficulty (early 5–10%, late 15–20%)
- **Legacy Mode** (high difficulty): On failure, retain only 10–20% of chips

---

## 5. Risk Control

| Mechanic | Effect |
| --- | --- |
| **Minimum chip threshold** | Below 100 chips → "Hard Mode": betting cap reduced, re-roll costs increased |
| **Bankruptcy** | Chips hit 0 → must use Legacy Mode retry or restart chapter |
| **Negative chips** | Repeated losses can drive chips negative (e.g., -100) → bankruptcy state |

---

## 6. Chip Exchange Shop

After defeating a Boss, players can spend chips on:

| Item | Description |
| --- | --- |
| **Magic cards** | Different cards priced by tier |
| **Character skill upgrades** | Unlock new abilities or enhance existing ones |
| **Dice upgrades** | Increase dice power or available uses |

**Mystery Shop**: Occasionally appears during events or between chapters. Sells rare magic cards, power-up items, and temporary buffs (e.g., "Lucky Boost").

---

## Reference

| Document | Link |
| --- | --- |
| Betting System (per-round) | `docs/core/core-systems.md` (BettingSystem section) |
| Save System (chip persistence) | `docs/infra/save-system.md` |
| Original Design | `docs/design/Dice Poker Saga 完整游戏设计文档.md` (§7) |
