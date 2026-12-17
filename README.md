# HexPuzzle

Open `Assets/Scenes/SampleScene.unity` in Unity 6000.3.7f1 and press **Play**.
Click or tap a cell to highlight its neighbors. Press outside the board to clear the selection.

Set **Radius** on **Main Camera → Hex Board View** before entering Play mode.
The radius counts rings around the center. A radius of 0 gives one cell, 2 gives 19, and 3 gives 37.

## Board coordinates

`HexBoard.cs` generates cells independently of Unity. Each cell has two axial coordinates
(`Q`, `R`) and a derived third coordinate (`S = -Q - R`). Cells on a straight line
share one of these three coordinates. Cells that share an edge are neighbors.

`HexTileMesh.cs` creates a beveled 3D hexagon shared by all tiles.
`HexBoardView.cs` places tiles on the XZ plane and uses a camera ray to select the visible tile.
The orthographic camera looks down at 42 degrees with a 15-degree horizontal rotation.
Adjust **Main Camera → Transform → Rotation** before Play to try a different angle.
The board fits the screen automatically.

Number entry, regions and puzzle rules are still open for design.
