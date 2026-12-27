# Quest Structure

A quest consists of the following mandatory properties:

- **AssociatedNPC**: Must be one of "Armorer", "Banker", "Barber", "Bartender", "Doctor", "Harbourmaster", "GeneralGoods", "Mechanic", "Hunter" or "MasterHunter"
- **Tier**: Integer between 1-4
- **Title**: Any string text
- **Description**: Any string text
- **TimeLimitHours**: Number greater than 0.0 (or use the fixed-window keys below instead)
- **RewardPool**: Array of Reward objects (at least one)
- **Conditions**: Array of Condition objects (at least one, maximum 5)

## Quest Tiers

- **Tier 1**: Easy quests with small rewards
- **Tier 2**: Medium difficulty with moderate rewards
- **Tier 3**: Difficult quests with significant rewards

## Quest Timer

Two mutually exclusive modes control when a quest is offered and how long the player has:

### Time limit (default)

The TimeLimitHours property determines how long (in hours) the player has to complete the quest before it fails.

### Fixed start/end window

- **UseDateTimeInsteadOfTimeLimit**: Boolean. When true, the quest uses an absolute window instead of TimeLimitHours. Omitted from JSON when false.
- **StartDateTimeUtc**: Window start, format `YYYY-MM-DDThh:mm:ss` in **UTC** (the game parser validates this ISO format).
- **EndDateTimeUtc**: Window end, same format. The quest is only offered between start and end.

The editor exposes both modes on the Basic Info tab ("Timer Mode" dropdown). Start/end are entered
in your local time zone and converted to UTC automatically; the resulting UTC value is shown next
to each picker.

## Quest Repetition

Custom quests are **repeatable**: the game parser has no one-time/repeatable/max-completions flag
(the complete quest-level key set is AssociatedNPC, Tier, UseDateTimeInsteadOfTimeLimit,
StartDateTimeUtc, EndDateTimeUtc, TimeLimitHours, RewardPool, Conditions), and the server keeps
no per-player record of completed custom quests — only aggregate counters used for tier unlocks.
A completed custom quest can therefore be offered and completed again.

Consequences for quest authors:

- Rewards can be farmed by repeating the quest. Design rewards accordingly.
- A fixed start/end window limits *availability* in time, but the window is shared by all players
  and the quest becomes available again if the window is extended — it is not a per-player one-time gate.

## Advanced Quest Flags

Two quest-level keys control pooling and progression. Both are verified present in the SCUM 1.3.6
server/client binaries; behavior reported by community testing. The editor exposes them in
collapsible "Advanced" sections on the Basic Info tab and in the Quest Wizard, worded negatively —
each key is written ONLY when
its checkbox is checked (JSON value `false`); unchecked means the key is omitted and the game
default applies.

- **ParticipatesInQuestPools**: Editor checkbox "Don't show in quest books". When false, the quest
  stays out of the trader's random quest pool rotation. Default (key absent): the quest participates.
- **CountsTowardsNPCProgression**: Editor checkbox "Don't count towards trader progression". When
  false, completions do not increment the trader's completion counters (the cycle/lifetime stats
  that gate tier unlocks). Default (key absent): completions count.
