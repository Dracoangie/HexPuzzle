# HexPuzzle

Open `Assets/Scenes/SampleScene.unity` in Unity 6000.3.7f1 and press **Play**.
Drag an unchecked building from a district card to a highlighted plot in that district.
Drag a placed building to an empty plot in the same district to move it, or drop it
anywhere on its own district card to return it. Invalid drops leave the board unchanged.
Clicking a plot only selects it. Choose a miniature from its card to build or replace
the selected building. Buildings on round bases are fixed.
**Restart** restores the starting layout.

Each district card shows one miniature per required building. A green check marks each
finished requirement. Matching buildings cannot share an edge, even across a border.
The game checks local rules as you build. You can revise a legal move if it leads to a dead end.

Use **Tilt** to change the view between 30 and 80 degrees while playing.
Set the starting angle in **Main Camera > Hex Board View > Tilt**. The default is 55 degrees.

## Add a level

1. Duplicate `Assets/Levels/New Beginnings.asset` or choose **Assets > Create > Hex Puzzle > City Level**.
2. Set the title. Add districts with names, distinct colors and requirements in **Needs**.
   Use H for House, P for Park, S for Shop and O for Office. Repeat letters for duplicates.
3. Enter **Map** rows from top to bottom, left to right. Use 1 for the first district,
   2 for the second, through 9 and then A to Z. Keep each district connected.
   A five-row board has row lengths 3, 4, 5, 4, 3. Seven rows give 4, 5, 6, 7, 6, 5, 4.
4. Match **Clues** to the same shape. Use a dot for each empty plot and a building letter
   for each fixed plot. Include fixed buildings in the district requirements.
5. Press **Check solutions** in the Inspector. Adjust the clues or requirements until exactly
   one solution remains. The search stops at a second solution or after 100,000 search steps.
6. Assign the asset to **Main Camera > Hex Board View > Level** before pressing **Play**.

For example, the first row of New Beginnings has map `112` and clues `P.O`.
The park and empty plot belong to Sunny Homes, and the office belongs to Riverside.

## Code

- `HexBoard` generates axial coordinates and checks shared edges.
- `CityLevel` stores the level. `CityPuzzle` tracks moves and validates the rules.
- `HexBoardView` builds the scene and handles selection. `CityModels` creates the buildings,
  `HexTileMesh` creates the shared tile, and `CityHud` displays the controls.
- `Editor/CityLevelEditor` checks solutions using the same rules as the game.

Run the Edit Mode tests under **Window > General > Test Runner**.
