# Crossfire Cay combat review

## What changes as the stack falls

These Unity Play Mode captures use the same aim point within each row. The lower crate takes the first impacts. The upper crate drops with its collision volume and still protects the legs after landing. The next clear shot hits the exposed torso. Open a capture for the full HUD.

| Loadout | Intact | After collapse | Next shot |
| --- | --- | --- | --- |
| Scout · Tidewatch | ![Left cover](Cover0.png) | ![Left opening](Gap0.png) | ![46 damage](Hit0.png) |
| Rook · Reef Runner | ![Right cover](Cover1.png) | ![Right opening](Gap1.png) | ![38 damage](Hit1.png) |
| Brick · Sunbreaker | ![Left cover](Cover2.png) | ![Left opening](Gap2.png) | ![79 damage](Hit2.png) |
| Viper · Tidewatch | ![Right cover](Cover3.png) | ![Right opening](Gap3.png) | ![46 damage](Hit3.png) |

## Defense

The yellow sight follows the enemy's estimate. Once the sight turns red the aim point is fixed. The warning ends at the first surviving obstacle along the firing path.

| Character | Hiding | Committed aim | After moving |
| --- | --- | --- | --- |
| Scout | ![Scout left](Hide0.png) | ![Left lock](Lock0.png) | ![Crate struck](After0.png) |
| Rook | ![Rook right](Hide1.png) | ![Right lock](Lock1.png) | ![Miss](After1.png) |
| Brick | ![Brick left](Hide2.png) | ![Left lock](Lock2.png) | ![Crate struck](After2.png) |
| Viper | ![Viper right](Hide3.png) | ![Right lock](Lock3.png) | ![Crate struck](After3.png) |

A separate tuning run caught a different outcome. Viper moved next to the targeted barrel and [took 62 blast damage](BarrelImpact.png) after [the warning landed on the barrel](BarrelAim.png). The controlled blast check measured 71 damage close to the barrel, 34 farther away, 11 at that same distance behind a block and zero outside the radius.

## Repeating the review

Use **Cay → Combat review** with the game scene open. It runs in Play Mode using a sandbox profile, writes captures and a log to `Temp/Combat`, then stops Play Mode. The review holds Rook at each flank to reproduce cover hits, shortens the initial phases and drives movement with the touch handlers. Separate simulation checks use the regular AI to verify both flank choices and compare identical open-lane shots with and without movement. The [review log](test.txt) includes rifle alignment at commitment, incoming and outgoing cover damage, armor and blast checks.

An additional simulation used seeds 1 through 40 per contract. Each pair starts at the center, advances to the first enemy commitment in 1/60 second steps and compares remaining still with moving right at commitment. The 480 shots retained their committed coordinates. This checks a particular dodge timing and starting position. A late dodge or moving into blast range can still cost health.

| Contract | Stationary hits | Cover | Clean misses | Hits after timed dodge |
| --- | ---: | ---: | ---: | ---: |
| Palm Point | 30 | 0 | 10 | 0 |
| The Landing | 36 | 0 | 4 | 0 |
| Breakwater | 26 | 13 | 1 | 0 |
| Smuggler’s Run | 40 | 0 | 0 | 0 |
| Last Anchorage | 40 | 0 | 0 | 0 |
| High Tide | 29 | 11 | 0 | 0 |

## Tuning and limits

The Field Guide's Combat section controls reaction and tracking limits, commitment time, spread, recoil, blast shielding, damage multipliers and rank bonuses. Enemy base damage blends the contract value with 35% weight on the equipped rifle. The contract sets enemy firing intervals and the magazine enforces the rifle's cadence and reload limits. Gear uses the existing permanent rank bonuses. There is no durability field or consumable repair economy.

The existing two-lane arena uses posture-based hit zones and box volumes for cover. The scope projects along the shot path. Chips in the painted surface do not create bullet holes through a surviving block. Fighters step out from tall cover at the turn change. The outer stacks retain their horizontal positions with extra depth clearance for crouching knees. All measurements here are from the Unity Editor.
