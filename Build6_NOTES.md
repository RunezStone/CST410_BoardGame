# Build 6 — Card faces, icon sprites and the player aid

Tag: `build-6` on `main`.
See it: open `Assets/Ysabelle/Build6/CardGallery.unity` → Play (all eight cards; click one for full size, Escape or click to put it back). The help panel is in this scene and in `Assets/Ysabelle/GamePlay.unity`: the **Help (H)** button at the bottom left or the **H** key opens and closes it, and **Tab** flips it to side 2.
Code and data: `Assets/Ysabelle/Build6/` (scripts in `Scripts/`, sprites in `Icons/`, assets in `Resources/Build6/`, prefabs in `Prefabs/` and `Resources/Build6/CardView.prefab`, editor menu in `Editor/Build6Tools.cs`).
Evidence: `Convergence > Build 6 > Run Parity Check` → `Build6_ParityCheck.txt`; `Convergence > Build 6 > Render Evidence PNGs` → `Docs/Build6/`.

## What maps to which table artifact

| Requirement | Table artifact | Where in the build |
|---|---|---|
| Card UI prefab on the same grid and proportions | Master template from the Card Anatomy Workshop (GDD v6.0 §6.3, Figures 12–13): 63 × 88 mm, 3 mm margin, six zones | `Resources/Build6/CardView.prefab` + `Scripts/CardView.cs`. 630 × 880 px = 10 px per mm. Name (3, 3) 40 × 12, Cost (45, 3) 15 × 12, Art (3, 15) 57 × 34, Type line (3, 49) 57 × 6, Effect (3, 55) 57 × 25, Footer (3, 80) 57 × 5, the same numbers as the zone table |
| Data driven, no text in the prefab | The eight finished card faces (Figure 14) | `Scripts/CardData.cs` (the Card ScriptableObject) and eight assets in `Resources/Build6/Cards/`, named by face number. `CardView.Bind(CardData)` fills every zone: name, cost circles, border colour, art panel, type word, type-line icons, effect, footer. The prefab's text fields are empty, and the parity check fails if they aren't |
| All eight cards in one scene | Figure 14, numbered 1–8 | `CardGallery.unity` + `Scripts/CardGallery.cs`: one prefab instantiated eight times, in workshop order, with the red face numbers |
| Sprite set from the icon sheet | Icon sheet (§6.2, Figures 7–9): 18 icons | `Icons/Icon_<Name>.png`, one per icon, named as the sheet names them (`Icon_HitPoints` … `Icon_RestorePoints`). Each was cut from the sheet's 24 mm column and imported at 256 × 256. `Resources/Build6/IconSet.asset` maps `IconId` → sprite. The cost circles and every type-line mark are sprites, not words |
| Help panel with the player aid verbatim | Player aid (§6.4, Figures 16–17), both sides | `Prefabs/HelpPanel.prefab` + `Scripts/HelpPanel.cs`, text in `Resources/Build6/PlayerAid.asset`, typed letter for letter from the printed aid. Side 1 is laid out like the paper aid (win line, turn steps top-left, costs right, setup, first player, icon legend along the bottom). It opens on side 1 and fits 1920 × 1080 without scrolling |
| Parity check | Physical card beside the screen | `Build6_ParityCheck.txt` (126 checks, all pass), `Docs/Build6/Card_*.png` rendered at 630 × 880 (the template's own scale) and `Docs/Build6/Hand_Fighter.png` (the in-game hand) |
| The same card in play | The eight faces and the rest of every deck (Appendix A) | Every card prefab in `Assets/Ysabelle/Player` links to its Card asset (`ActionCard.face`), and `CardDisplay.Show` draws the hand with the same CardView prefab, Use Card in the footer zone. 28 more Card assets in `Resources/Build6/Cards/Decks/` (the rest of the five decks and Bite), effect text from Appendix A |

## Parity check (all pass)

`Build6_ParityCheck.txt` checks:
- the card's aspect ratio (630:880 = 63:88);
- each of the six zones against the paper zone table, to 0.05 mm;
- that the prefab carries no typed text and is the only card prefab in the project;
- that all 18 sprites exist at 256 × 256 and are in the IconSet;
- that each of the 36 cards (the eight faces and the rest of every deck) binds with the right name, circle count, type word, icons in printed order, effect, footer and border colour, with no text overflowing its zone;
- that every icon appears on as many action cards as the icon sheet's appearance table counts (Range 15, Adjacent 10, Allies only 8 …, and 38 action-point circles);
- that every card prefab links to its Card asset, so the hand draws it with CardView;
- that the help panel has every line inside its box with no scroll view, and that the turn order is on the side that opens first;
- that `GamePlay.unity` has the help panel.

The Build 5 smoke run still passes all five scenarios with the panel in `GamePlay`.

Fixed during the check, before recording:
- **Names read smaller than on the paper card.** At the zone table's 7 pt minimum, names on screen looked a size smaller than on the printed faces, which are closer to 10 pt (7 pt for "Great Sword Attack"). Names now use 10 pt / 7 pt and the type word uses 6 pt.
- **Colours were off.** Unity's rounded `UISprite` tinted the border and the white face about 4 % grey, so the Monk cyan and the white face didn't match the print. The border and face are now plain colour.
- **The Help button covered the panel's corner.** The panel was moved up 34 px.

## Other things Build 6 fixed from earlier weeks

- **The hand's cost pips were solid black squares** (GDD §6.8 interface audit, row 1). The pip images on all 18 card slots in `GamePlay` had no sprite. They now use `Icon_ActionPoint`, the same circle as the card prefab.

- **Every character starts holding its whole deck.** `GameManager` has a new **Whole Deck In Hand** switch (on). It deals every card that is not removed by the scenario straight to the hand and skips the hand limit. Turning it off brings back the table rule. The Villain's inventory in `GamePlay` was also missing Force Blast, Absorb and Shadow Veil, which are built. `Convergence > Build 6 > Complete the Villain's Deck in GamePlay` added them, so the Villain now holds 6 of its 7 cards. Steal is the 7th, and it still isn't built.

## Where the table and the code disagreed

- **The GDD's card table and the card faces don't match.** The faces in Figure 14 say "Attack every character on the 8 squares around you, allies too. 2d12 damage." (Roundhouse Kick), "Range 6. 2d12 damage. …" (Lightning Strike), "4d4 damage." (Force Blast) and "Frozen, no Move for 2 of its turns" (Judgement). The §6.3 table shortens these to "… 2d12.", "4d4." and leaves out "no Move". Because the physical card is the specification, the assets follow the faces. The table in §6.3 should be updated to match.
- **The template's minimum text sizes are smaller than the faces we printed.** See the fix above. The zone table gives minimums, and the faces use larger sizes, so the digital card copies the faces. Nothing overflowed at either size. The longest effect, Lightning Strike, takes 3 lines of a zone that holds about 7.
- **One icon had two names.** The icon sheet says "Allies only", but the GDD's Unity paragraph (§6.11) calls the sprite `Icon_AllyOnly`. The brief says to name sprites as the icon sheet does, so the sprite is `Icon_AlliesOnly`.
- **There was no Card ScriptableObject from Build 3.** The Build 3 cards are MonoBehaviours (`ActionCard`, with `cardName`, `cardDescription` and `points`) that also hold the rules code. Build 6 adds `CardData` as the card's face data. `ActionCard` now carries a `face` link to its `CardData`, and the in-game hand draws that face with `CardView`. Docking the hand along the bottom of the screen (§6.8 audit row 3) is still to do.
- **The player aid and the scenarios disagree on the opening hand.** The aid says "Heroes: draw 4, keep 2". The Build 5 scenarios give pads B–D extra cards (keep 3, 3 and 4) to make up for their position. The aid also has no round limit, but Siege Clock and the others do (§6.8 audit row 5). The aid was copied as printed. The team needs to decide which one changes.
- **Only eight faces were rebuilt at the table, but the hand shows every card.** The other 28 Card assets take their text from Appendix A. Their type words and icons were assigned the way the eight faces were, and chosen so that every icon lands on exactly the cards the icon sheet's appearance table counts. The parity check proves the counts match. The team should still look these 28 over at the table and correct any icon they would draw differently.
- **Several names in the code differ from the printed card.** The prefabs say "Mediation", "Hoppy Step", "RoundHouse Kick", "Beacon Of Hope" and "Summon". The cards say Meditation, Misty Step, Roundhouse Kick, Beacon of Hope and Summon (Must Have). The hand now shows the printed names from the Card assets, and prefabs are matched to assets by script, not by name. The old `cardName` strings are still used in the log.
- **The hand no longer follows the table's card rule.** The player aid says "Heroes: draw 4, keep 2. Villain: Summon (Must Have) + draw 3", with +1 card a round and a hand limit of 5. The digital game now starts everyone with the whole deck instead (see above), so every card can be shown and played. The table rule is one switch away (`GameManager` > Whole Deck In Hand).
- **The cost box sits outside the fan-safe strip.** The GDD leaves open whether cost stays at the top right (§6.3, "[TEAM: decide…]"). The faces put it at the top right, so the prefab does too. If the team swaps Name and Cost, only the two zone rectangles in `CardView.cs` change.

## Credit note

- **Unity 6.6 (6000.6.0f1)** and its built-in packages: uGUI and TextMesh Pro. The cards and the help panel use the **Liberation Sans** SDF font that ships with TextMesh Pro (SIL Open Font License), and the art panel's rounded corners use Unity's built-in `UISprite`.
- **QuickOutline** (`Assets/QuickOutline`), Chris Nolet, Unity Asset Store (free), MIT license (carried over).
- **Hand Painted Grass Texture** (`Assets/Art/Textures/Hand Painted Grass  Texture`), Unity Asset Store (carried over).
- **Claude Code (Anthropic)** helped draft the Build 6 scripts in `Assets/Ysabelle/Build6/`, the icon-cutting script that made the sprites from the icon sheet, and this note. The team reviewed, tested and owns the result.
- The card faces, icon sheet and player aid are the team's own (GDD v6.0 Part 6). Every sprite was cut from the team's icon sheet, and no outside icon set was used.

## Contribution note

- **Ysabelle Trinidad** — Build 6 on branch `build-6-ux`: `CardData`, the `CardView` prefab and layout grid, the `IconSet` and the 18 `Icon_*` sprites, the 28 deck Card assets and the in-game hand drawn with `CardView` (`CardDisplay`, `CardUIManager`, `ActionCard.face`, branch `build-6-hand`), the `PlayerAid` asset and `HelpPanel`, the `CardGallery` scene, the help panel and pip fix in `GamePlay`, `Build6Tools` and the parity check, and the merge to `main` with the `build-6` tag.
- **Jacob Napoles** — Player choice menu
- **Jorge Salzar** — Lab questions
- **Gabriel Veltri** — Card design and physical board action card piece design
