# Dice Event Pool

## Overview

The dice event pool defines all possible outcomes when a die is rolled during gameplay. Events are categorized as **Good**, **Bad**, or **Neutral**, and classified into 5 functional categories.

---

## Classification System

| Category | Covers |
| --- | --- |
| **Chip** | Chip gain/loss, bet modifications |
| **Card** | Draw/discard/swap/hand changes, public card changes |
| **Dice** | Extra rolls, lost rolls |
| **Info** | Hand peek, card reveal, information sharing |
| **Status** | Lucky value changes, buffs/debuffs, special modes |

---

## Good Events (20)

| # | Name | Effect | Category |
| --- | --- | --- | --- |
| 1 | 获得额外手牌 | Draw one additional card from the deck | Card |
| 2 | 下注返还 | Refund 50% of this round's bet | Chip |
| 3 | 提升手牌花色 | Upgrade one hand card's suit randomly | Card |
| 4 | 偷窥对手暗牌 | Peek at one opponent's hole card | Info |
| 5 | 改良公共牌 | Adjust one public card to favor you | Card |
| 6 | 弃牌返还 | Fold refunds this round's bet | Chip |
| 7 | 清除负面效果 | Remove one active debuff | Status |
| 8 | 加注上限提升 | Raise cap increased by 50% this round | Chip |
| 9 | 获得隐藏魔法卡 | Gain one hidden magic card (usable this round) | Status |
| 10 | 额外掷骰 | Re-roll the dice once this round | Dice |
| 11 | 抽增益牌 | Draw one temporary boost card (this round only) | Status |
| 12 | 幻影牌 | Create a phantom ideal card until showdown | Card |
| 13 | 幸运值提升 | Temporary luck value +1 | Status |
| 14 | 限制对手加注 | One opponent's betting is limited this round | Chip |
| 15 | 免费换牌机会 | Free card exchange (discard 1, draw 1) | Card |
| 16 | 额外公共牌 | Deal +1 public card during flop/turn/river | Card |
| 17 | 起手公共牌增加 | Next round starts with +1 public card | Card |
| 18 | 胜利奖金翻倍 | This round's winnings are doubled | Chip |
| 19 | 获得高点数牌 | Draw one high-value card immediately | Card |
| 20 | 骰子奖励再掷 | Roll dice once more after current roll | Dice |

---

## Bad Events (20)

| # | Name | Effect | Category |
| --- | --- | --- | --- |
| 1 | 丢失手牌 | Randomly discard one hand card | Card |
| 2 | 下注加倍 | Forced double bet this round | Chip |
| 3 | 禁加注 | Call/check only — cannot raise this round | Chip |
| 4 | 筹码减半 | Immediately lose 50% of current chips | Chip |
| 5 | 扰乱公共牌 | Public cards are reshuffled unfavorably | Card |
| 6 | 强制跟注 | Must match the highest current bet | Chip |
| 7 | 禁用魔法卡 | Magic cards disabled this round | Status |
| 8 | 手牌降点 | One random hand card's rank decreases | Card |
| 9 | 幸运值下降 | Temporary luck value -1 | Status |
| 10 | 提前行动 | Must act first this round (information leak) | Info |
| 11 | 手牌交换 | Hand cards randomly swapped | Card |
| 12 | 弃牌失注 | Folding forfeits all bet this round | Chip |
| 13 | 失去掷骰机会 | Lose one dice roll opportunity this round | Dice |
| 14 | 误导提示 | Receive a false system hint this round | Info |
| 15 | 减少公共牌 | One fewer public card dealt this phase | Card |
| 16 | 摊牌亮牌 | Must reveal one hole card before showdown | Info |
| 17 | 附加负面状态 | Gain one negative buff this round | Status |
| 18 | 起手手牌减少 | Next round starts with one fewer hand card | Card |
| 19 | 丢失魔法卡 | Lose one magic card randomly | Status |
| 20 | 倒霉模式 | All random judgments biased toward bad outcomes | Status |

---

## Neutral Events (20)

| # | Name | Effect | Category |
| --- | --- | --- | --- |
| 1 | 交换手牌 | Exchange one card with opponent randomly | Card |
| 2 | 洗牌公共牌 | Reshuffle all public cards | Card |
| 3 | 抽弃重组 | Draw one and discard one (hand重组) | Card |
| 4 | 掷两次取差 | Roll dice twice, take the worse result | Dice |
| 5 | 交换公共牌 | Swap two public card positions | Card |
| 6 | 只平跟 | Call only this round — cannot raise | Chip |
| 7 | 所有人弃牌 | Each player discards one card | Card |
| 8 | 弃暗抽新 | Discard one hole card, draw a new one | Card |
| 9 | 自由选择换牌 | Optionally exchange one card | Card |
| 10 | 交换公共牌位 | Swap two public card positions | Card |
| 11 | 曝光最大手牌 | Reveal your highest hand card to opponent | Info |
| 12 | 弃牌需付费 | Folding costs a chip penalty | Chip |
| 13 | 丢失随机魔法卡 | All players lose one magic card | Status |
| 14 | 下注上限下降 | Maximum bet reduced this round | Chip |
| 15 | 限制骰子观察 | Can check dice results only once this round | Dice |
| 16 | 隐藏局势 | Event result hidden until round ends | Status |
| 17 | 决斗模式 | Force 1v1 duel with one opponent | Status |
| 18 | 庄家变动 | Dealer changes randomly this round | Status |
| 19 | 共享手牌 | Share hand cards with one opponent for one round | Info |
| 20 | 最低牌胜 | Lowest hand wins this round | Status |

---

## Integration Notes

- Events are referenced by dice faces, magic cards, and character skills
- Event weights should be tuned: Good events slightly higher probability, Bad events lower
- New events can be added as DLC/update content without system changes

---

## Reference

| Document | Link |
| --- | --- |
| Dice System | `docs/core/core-systems.md` (§DiceSystem) |
| Original Design | `docs/design/Dice Poker Saga 完整游戏设计文档.md` (§10) |
