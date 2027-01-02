# HexPuzzle

Open `Assets/Scenes/MainMenu.unity` in Unity 6000.3.7f1 and press **Play**.
Choose **Play** to pick a level or **How to play** to review the rules.
All five levels are available from the start. Use **Main menu** and then **Play**
to switch levels. Each level saves its unfinished board and remaining hearts locally.
Restarting or running out of hearts clears that attempt. Each heart left at victory
earns one star. The level menu keeps your best result, even after a replay.
Choose **Next level** after a win to continue in menu order.

| Level | Plots | Districts | Fixed buildings |
| --- | ---: | ---: | ---: |
| New Beginnings | 19 | 5 | 4 |
| Amber Fields | 19 | 5 | 3 |
| Crown Heights | 37 | 10 | 8 |
| Golden Harvest | 19 | 5 | 4 |
| Chapel Green | 19 | 5 | 4 |

Open `Assets/Scenes/SampleScene.unity` directly to test the level assigned in the Inspector.

Drag a building from the bottom tray onto a plot to place it. Taps only inspect
plots and building requirements, in either order.
During a drag, the district and neighboring plots light up. A mint-tinted model
previews the placement or replacement. Fixed clues stay visible. Rules are checked on drop.
The tray shows only building types used in the level. The game checks placements
when you release the building. Invalid moves leave the board unchanged.
The castle, ramparts and harbor are scenery. Only the colored plots count toward the puzzle.

Each district must contain exactly one of each listed building. A type cannot repeat
in the same district, even if the two plots are far apart.

Tap a plot to highlight its district. Green icons show legal placements on that plot.
Blue icons with a check mark are already built in the district, including fixed clues.
Recessed gray icons are unavailable on this plot. Tap any icon to inspect its neighbor rule.
Blue marks the selected district. Plots that share an edge with the selection
lighten, including across district borders. While dragging, blue marks those neighbors
and a warm glow marks the district. Drag a building to an empty plot
in its district to move it, onto another movable building there to swap them,
or back to the bottom tray to remove it. Both buildings must satisfy the local rules
after a swap. A refused swap leaves both buildings in place and costs no life.
Drop a new building onto an existing one to replace it. Round bases mark fixed clues.
Buildings grow from the ground when built or moved to an empty plot. When swapped,
the two buildings jump past each other and land on opposite plots.
Meeting a building's neighbor requirements triggers a short golden pulse and starts
its idle animation. Removing the required neighbors fades the animation out.
Restoring a saved town resumes activity without replaying the pulse.
Each game starts with three lives. Losing a heart shakes the HUD and flashes it red
along with the buildings blocking the move.
One blocked action costs one heart, even when several buildings flash.
Choosing a type the district does not need or dragging to any plot in another
district shows a reminder without costing a heart.
Selecting, cancelling a drag, dropping on the original plot, or returning a building
to the tray costs nothing. The third mistake ends the game. **Try again** and
**Restart** restore the starting layout and all three lives.

Matching buildings cannot share an edge, even across a border.
Each building also needs neighbors that share an edge. Neighbors in other districts count.

| Building | Required neighbors |
| --- | --- |
| House | At least one Grove |
| Grove | At least two different building types |
| Market | At least one House |
| Windmill | At least one House and one Grove |
| Farm | At least one Windmill |
| Church | At least three Houses |

Tap a building in the tray to see its required neighbor icons. A yellow **?** marks a
building that still needs neighbors, including fixed clues. Tap its plot or drag a building
over a plot to see which neighbor icons turn green. A Grove accepts **Any 2** of the
types shown. A Church lights one icon per adjacent House.
The marker disappears as soon as the requirement is met.

Pending requirements cost no lives. A move that leaves too few adjacent spaces to
meet a requirement costs one life and leaves the board unchanged. The game checks
local space, so a legal move can still lead to a dead end. You can revise it later.

Open the menu next to the level name to adjust **Tilt** between 30 and 80 degrees, restart or return home.
Set the starting angle in **Main Camera > Hex Board View > Tilt**. The default is 42 degrees.
On completion, the controls hide for a 4.8-second celebration before the results appear.
**View town** reveals the finished town. Reopen the menu to replay or return home.

## Add a level

1. Duplicate `Assets/Levels/New Beginnings.asset` or choose **Assets > Create > Hex Puzzle > City Level**.
2. Set the title. Add districts with names, distinct colors and requirements in **Needs**.
   Use H for House, P for Grove, S for Market, O for Windmill, F for Farm and C for Church.
   Use one distinct letter per plot, up to six plots per district.
3. Enter **Map** rows from top to bottom, left to right. Use 1 for the first district,
   2 for the second, through 9 and then A to Z. Keep each district connected.
   A five-row board has row lengths 3, 4, 5, 4, 3. Seven rows give 4, 5, 6, 7, 6, 5, 4.
4. Match **Clues** to the same shape. Use a dot for each empty plot and a building letter
   for each fixed plot. Include fixed buildings in the district requirements.
5. Press **Check solutions** in the Inspector. Adjust the clues or requirements until exactly
   one solution remains. The search stops at a second solution or after 100,000 search steps.
6. In MainMenu, add the asset to **Main Camera > Main Menu > Levels**.
   The list order determines the level numbers. For direct testing in SampleScene,
   set **Main Camera > Hex Board View > Level**.

For example, the first row of New Beginnings has map `112` and clues `P.O`.
The grove and empty plot belong to Sunny Homes, and the windmill belongs to Riverside.

Enable **Riverside** on a 19-plot level to add the stream and footbridge.
**Roads** adds optional dirt paths independently. New Beginnings uses only the river. The grass,
wooden fences, flowers and shoreline adapt to the board independently of this option.
All adjacent plots still share an edge for gameplay, including across the stream.

## Edit the prefabs

Open a prefab in `Assets/Prefabs` to edit it in Prefab Mode.

- **House**, **Grove**, **Market**, **Windmill**, **Farm** and **Church** are shared by the board and tray.
  Edit the model child to change its scale or orientation. Keep its collider aligned
  with the model so dragging works. The windmill's **Fan** reference and rotation
  speed are on the Windmill component.
- **HexPlot** holds the tile mesh, collider, input, fixed base and two placement
  anchors. Move **Building anchor** for player buildings or **Clue anchor** for clues.
- **Castle** and **Harbor** contain the scenery. SampleScene holds one of each under
  **Hex Board > Castle grounds**. The game moves them to fit the board and adjusts the gate.
- **MenuIsland** is the separate village shown on the main menu. MainMenu holds one.
- **TraySlot**, **BuildingRule**, **PendingMarker** and **LevelButton** are the repeated
  parts of the interface. Changes apply everywhere they appear.

To replace a board prefab, assign it in `Assets/Resources/IslandKit.asset`.
Keep decorative prefabs free of colliders so they cannot intercept plot touches.

## Edit the interface

The controls and menus are in the scenes, under **City HUD** in SampleScene and
**Main menu** in MainMenu. Edit their text, colors and inner layout in the Inspector.
Menus that start hidden are inactive in the Hierarchy. Scripts set the position of the
main panels for each screen shape, so change those in `CityHud.Layout`, `CityMenu.Layout`
and `MainMenu.Layout`. Building icons appear only in Play mode because the game renders them
from the building prefabs. Keep the six tray slots and rules in the order of `CityPuzzle.Buildings`.

Only parts that depend on the level are created in code: plots, buildings, terrain,
walls, level buttons and the yellow **?** markers.

## Art

The FBX models and shared texture in `Assets/Resources/KayKit` come from
[KayKit Medieval Hexagon Pack 1.0 Free](https://kaylousberg.com/) by Kay Lousberg,
released under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/).
Use Git LFS when cloning the repository to retrieve the models and texture.

The ground uses **Toon** in `Assets/Resources`. The models use **Village** in
`Assets/Prefabs/Materials`. Both expose shadow tint and sunlight threshold.
Edit **Outline** in `Assets/Resources` to change the ink and stroke width.
Width is measured in pixels for a 540-pixel short screen edge.
The low-poly scenery uses 42% of that width to keep fine details visible.
Keep each KayKit mesh to one submesh. `OutlineImporter` writes smooth outline
directions into UV3 at import time, preserving flat normals for lighting.
Keep **Read/Write** enabled on `wall_straight.fbx` so the game can combine the
outer walls into one mesh when it builds the island.

## Code

- `HexBoard` generates axial coordinates and checks shared edges.
- `CastleIsland` follows exposed hex edges to place the walls and harbor.
- `CityLevel` stores the level. `CityPuzzle` tracks moves and validates the rules.
- `HexBoardView` handles layout and selection. `PlotView` reuses building instances.
  `CityModels` manages terrain materials and generated meshes. `CityHud` updates the controls in the scene.
- `Editor/CityLevelEditor` checks solutions using the same rules as the game.

Run the Edit Mode tests under **Window > General > Test Runner**.
