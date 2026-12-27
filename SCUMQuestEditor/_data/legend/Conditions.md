# Quest Conditions

Each quest can have between **1 and 5 conditions**. All conditions must be completed to finish the quest.

## Common Properties

- **Type**: "CatchFish", "Elimination", "Fetch", or "Interaction"
- **CanBeAutoCompleted**: If false, player must return to trader
- **TrackingCaption**: Text displayed in quest tracking
- **GamepadOverrideTrackingCaption**: Optional alternate caption for gamepad UI
- **SequenceIndex**: Order of completion (0 = first)
- **RemoveMapLocationsAsSoonAsCompleted**: If true, map markers from LocationsShownOnMap are removed as soon as the player interacts with an object in the area, instead of staying on the map until the whole quest is completed (verified in game). Omitted from JSON when false.
- **LocationsShownOnMap**: Areas shown on map for this condition

## CatchFish Conditions

Require the player to catch fish:

- **FishClass**: Array of fish item names (e.g. "Fish_Carp")
- **FishingRod**: Array of rod item names (e.g. "ImprovisedFishingRod")
- **FishingBait**: Array of bait item names (e.g. "FishingBait_Sardine")

  The game parser requires these three keys to be present as arrays; empty arrays are accepted
  (verified on a live server) and presumably act as "no filter". The editor always writes all
  three keys, empty or not. In-game completion semantics for empty lists are untested.
- **FishType**: Optional, "Freshwater" or "Saltwater"
- **HourOfTheDayStart** / **HourOfTheDayEnd**: Optional in-game hours (0-24) limiting when catching counts
- **MinWeight**: Optional minimum weight of the catch
- **CircularAreaName**: Optional restriction to named circular map areas (not exposed in the editor UI; preserved when loading and saving quest files that contain it)

Fish, rod and bait names must match #SpawnItem names. Only the Harbourmaster trader offers these quests in the default quest set.

## Elimination Conditions

Kill specified targets:

- **TargetCharacters**: Array of character types to kill
- **Amount**: Number of characters to kill
- **AllowedWeapons**: Optional list of weapons that must be used

  Note: the game parser also accepts an **AllowedBaseTags** array (item tag assets such as
  BluntMeleeWeapon/SharpMeleeWeapon that gate which kills count). It is intentionally NOT
  exposed in this editor: the tag assets are internal game data with no user-facing names,
  and the exact string format the JSON parser expects (bare name vs asset path) is unverified.
  Quest authors who want weapon restrictions should list explicit items in AllowedWeapons.

## Fetch Conditions

Collect specified items:

- **DisablePurchaseOfRequiredItems**: Prevent players from buying required items (key REQUIRED by the game parser, even when false)
- **PlayerKeepsItems**: If true, items aren't removed on completion (key REQUIRED by the game parser, even when false)
- **RequiredItems**: Array of items to collect with specific requirements

## Interaction Conditions

Interact with objects in the world:

- **Locations**: Array of location objects to interact with
- **MinNeeded**: Minimum interactions required
- **MaxNeeded**: Maximum interactions required
- **SpawnOnlyNeeded**: Only spawn required number of objects
- **WorldMarkerShowDistance**: Distance at which markers appear (meters)

## Sequence Indexes

- At least one condition must have SequenceIndex = 0
- Conditions are completed in order of their SequenceIndex
- Multiple conditions with the same SequenceIndex are active simultaneously