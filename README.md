# HexPuzzle

Open `Assets/Scenes/SampleScene.unity` in Unity 6000.3.7f1 and press **Play**.
Click or tap a cell to highlight its neighbors. Press outside the board to clear the selection.

Set **Radius** on **Main Camera → Hex Board View** before entering Play mode.
The radius counts rings around the center. A radius of 0 gives one cell, 2 gives 19, and 3 gives 37.

## Board coordinates

`HexBoard.cs` generates cells independently of Unity. Each cell has two axial coordinates
(`Q`, `R`) and a derived third coordinate (`S = -Q - R`). Cells on a straight line
share one of these three coordinates. Cells that share an edge are neighbors.

`HexBoardView.cs` draws the board, fits the camera to the screen and handles selection.
Number entry, regions and puzzle rules are still open for design.
