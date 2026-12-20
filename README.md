# HexPuzzle

Open `Assets/Scenes/MainMenu.unity` in Unity 6000.3.7f1 and press **Play**.
Choose **Play** to enter the town or **How to play** to review the rules.
Open `Assets/Scenes/SampleScene.unity` directly to test the puzzle without the menu.

Drag a building from the bottom tray onto a plot, or tap the two in either order.
The tray offers House, Grove, Market and Windmill. The game checks placements
when you release the building or finish tapping. Invalid moves leave the board unchanged.
The castle, ramparts and harbor are scenery. Only the colored plots count toward the puzzle.

Tap a plot to highlight its district and read the requirements. Drag an existing building to an empty
plot in the same district to move it or back to the bottom tray to remove it.
Drop a new building onto an existing one to replace it. Round bases mark fixed clues.
Each game starts with three lives. An invalid placement or move costs one life.
Selecting, cancelling a drag, dropping on the original plot, or returning a building
to the tray costs nothing. The third mistake ends the game. **Try again** and
**Restart** restore the starting layout and all three lives.

Matching buildings cannot share an edge, even across a border.
The game checks local rules as you build. You can revise a legal move if it leads to a dead end.

Open the top-right menu to adjust **Tilt** between 30 and 80 degrees, restart or return home.
Set the starting angle in **Main Camera > Hex Board View > Tilt**. The default is 55 degrees.
After a win, **View town** reveals the finished town. Reopen the menu to replay or return home.

## Add a level

1. Duplicate `Assets/Levels/New Beginnings.asset` or choose **Assets > Create > Hex Puzzle > City Level**.
2. Set the title. Add districts with names, distinct colors and requirements in **Needs**.
   The original level codes remain compatible. Use H for House, P for Grove, S for Market
   and O for Windmill. Repeat letters for duplicates.
3. Enter **Map** rows from top to bottom, left to right. Use 1 for the first district,
   2 for the second, through 9 and then A to Z. Keep each district connected.
   A five-row board has row lengths 3, 4, 5, 4, 3. Seven rows give 4, 5, 6, 7, 6, 5, 4.
4. Match **Clues** to the same shape. Use a dot for each empty plot and a building letter
   for each fixed plot. Include fixed buildings in the district requirements.
5. Press **Check solutions** in the Inspector. Adjust the clues or requirements until exactly
   one solution remains. The search stops at a second solution or after 100,000 search steps.
6. Assign the asset to **Main Camera > Hex Board View > Level** before pressing **Play**.

For example, the first row of New Beginnings has map `112` and clues `P.O`.
The grove and empty plot belong to Sunny Homes, and the windmill belongs to Riverside.

Enable **Riverside** on a 19-plot level to use the paths, stream and footbridge
designed for New Beginnings. Disable it for different district layouts. The grass,
wooden fences, flowers and shoreline adapt to the board independently of this option.
All adjacent plots still share an edge for gameplay, including across the stream.

## Art

The FBX models and shared texture in `Assets/Resources/KayKit` come from
[KayKit Medieval Hexagon Pack 1.0 Free](https://kaylousberg.com/) by Kay Lousberg,
released under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/).
Use Git LFS when cloning the repository to retrieve the models and texture.

The scenes share two URP materials in `Assets/Resources`. Edit **Toon** to change
the shadow tint and sunlight threshold, and **Outline** to change the ink and
stroke width. Width is measured in pixels for a 540-pixel short screen edge.
The low-poly scenery uses 42% of that width to keep fine details visible.
Keep each KayKit mesh to one submesh. `OutlineImporter` writes smooth outline
directions into UV3 at import time, preserving flat normals for lighting.
Keep **Read/Write** enabled on `wall_straight.fbx` so the game can combine the
outer walls into one mesh when it builds the island.

## Code

- `HexBoard` generates axial coordinates and checks shared edges.
- `CastleIsland` follows exposed hex edges to place the walls and sea gate.
  `Harbor` builds the pier and sailing boat in front of that gate.
- `CityLevel` stores the level. `CityPuzzle` tracks moves and validates the rules.
- `HexBoardView` builds the scene and handles selection. `CityModels` creates the buildings,
  `HexTileMesh` creates the shared tile, and `CityHud` displays the controls.
- `Editor/CityLevelEditor` checks solutions using the same rules as the game.

Run the Edit Mode tests under **Window > General > Test Runner**.
