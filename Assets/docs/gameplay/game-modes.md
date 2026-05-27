# Game Modes

## Overview

The game supports multiple play modes that alter the match structure, duration, and randomness intensity. This document defines each mode's rules.

---

## Mode List

| Mode | Match Structure | Best For |
| --- | --- | --- |
| **Standard** | Multi-round Texas Hold'em with dice (see `game-flow.md`) | Core experience |
| **Best-of-3** | First to win 2 out of 3 rounds wins the match | Competitive play |
| **Extreme** | Single round decides the winner, fixed starting chips | Quick sessions |
| **Chaos** | Multi-dice stacking, compounded events, high variance | Fun / entertainment |
| **Ranked** (online) | Standard rules + ELO/ranking system | Long-term engagement |

---

## 1. Standard Mode

The default game mode. Follows the complete round lifecycle as documented in `game-flow.md`:

- Standard betting phases (PreFlop → Flop → Turn → River → Showdown)
- 4 dice phases interleaved with betting rounds
- Magic cards, joker cards, and rule modifiers active
- Multi-round match continues until a player is eliminated or chapter completes

---

## 2. Best-of-3 Mode

| Setting | Rule |
| --- | --- |
| Rounds per match | First to 2 wins |
| Starting chips | Fixed per match (e.g., 1500) |
| Dice phases | Standard (4 per round) |
| Rule modifiers | Standard generation |
| Tie-break | If both win 1 round each, final round decides |

Designed to test **consistency and adaptability** — players must adjust strategy across multiple rounds.

---

## 3. Extreme Mode

| Setting | Rule |
| --- | --- |
| Rounds per match | 1 round only |
| Starting chips | Fixed (e.g., 2000) |
| Dice phases | Full 4 phases |
| Rule modifiers | Higher probability of strong rules |
| Blinds | Increased starting blinds |

A high-stakes, fast-paced mode where every decision matters immediately.

---

## 4. Chaos Mode

| Setting | Rule |
| --- | --- |
| Rounds per match | 1 round |
| Starting chips | Higher than normal (e.g., 3000) |
| Dice phases | **2 dice per phase** — events stack |
| Rule modifiers | Guaranteed 1 chaos rule + random others |
| Additional events | Random events trigger outside dice phases |

**Event stacking**: When two dice are rolled in the same phase, both events apply. If contradictory, higher-priority event wins.

Designed for **unpredictable, high-variance entertainment**.

---

## 5. Ranked Mode (Online / Future)

| Setting | Rule |
| --- | --- |
| Match format | Best-of-3 |
| Ranking | ELO or tier-based rating |
| Matchmaking | Skill-based opponent matching |
| Seasons | Monthly/quarterly season reset |
| Rewards | Exclusive cosmetics, titles, currency |

---

## Quick Comparison

| Aspect | Standard | Best-of-3 | Extreme | Chaos | Ranked |
| --- | --- | --- | --- | --- | --- |
| Rounds | Variable | First to 2 | 1 | 1 | Best-of-3 |
| Starting chips | 1000 | 1500 | 2000 | 3000 | 1500 |
| Dice per phase | 1 | 1 | 1 | **2** | 1 |
| Rule modifiers | Normal | Normal | Stronger | Guarantee chaos | Normal |
| Match length | Medium | Long | Short | Short | Long |

---

## Reference

| Document | Link |
| --- | --- |
| Standard round lifecycle | `docs/core/game-flow.md` |
| Rule modifier generation | `docs/gameplay/rule-modifier.md` |
| Original Design | `docs/design/Dice Poker Saga 完整游戏设计文档.md` (§9) |
