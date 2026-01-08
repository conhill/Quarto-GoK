# Quarto GoK

A Unity implementation of Quarto / board game logic, migrated from a custom TCP client-server to Unity Netcode for GameObjects + Unity Transport / Relay.

This README covers project structure, quick setup, networking notes, common commands, and troubleshooting.

---

## Project snapshot
- Project root: `g:\Program Files (x86)\Unity\game\Quarto GoK`
- Main scripts: `Assets/Script/CheckersBoard.cs`, `Assets/Script/BoardState.cs`, `Assets/Script/Piece.cs`, `Assets/Script/RelayManager.cs`
- Scenes: `Assets/gok.unity` (game scene), menu scene (contains `RelayManager`)
- Prefabs: board/piece prefabs live under `Assets/` (ex. `BlackPiece.prefab`, piece prefabs referenced in `CheckersBoard` inspector)

---

## Requirements
- Unity Editor matching project (use the same version used to develop the project)
- Packages (via Package Manager):
  - Unity Netcode for GameObjects
  - Unity Transport (or Unity Relay if using the Relay service)
  - TextMeshPro (already used in project)
- Windows recommended (project paths include spaces)

---

## Quick start (Editor)
1. Open Unity Hub → Open project at:
   `g:\Program Files (x86)\Unity\game\Quarto GoK`
2. Wait for package import / compilation.
   - If you get assembly/compile errors after adding Netcode, close Unity, delete the `Library` folder and re-open Unity to force a clean reimport:
     - PowerShell (run from repo root):
       ```
       Remove-Item -Recurse -Force "g:\Program Files (x86)\Unity\game\Quarto GoK\Library"
       ```
3. Open the menu scene (menu contains Relay/host/join UI and `RelayManager`).
4. Open the game scene (`gok.unity`) to inspect the board object:
   - The GameObject with `CheckersBoard` must have `NetworkObject` component.
   - If the board is spawned at runtime, add the prefab to `NetworkManager > Network Prefabs`.

---

## Running & testing multiplayer
- Host in editor (local):
  - In menu UI, press Host (calls RelayManager or `NetworkManager.Singleton.StartHost()`).
- Client:
  - In another editor instance or build, use Join with the provided join code (or `NetworkManager.Singleton.StartClient()` for local testing).
- For local two-instance testing, build a Windows player and run it while also running the editor instance.

---

## Important networking conventions in this project
- Authoritative server pattern:
  - Clients request actions via [ServerRpc] functions.
  - Server updates authoritative state and writes `NetworkVariable`s.
  - Clients react to `NetworkVariable.OnValueChanged` events or `ClientRpc`s to update visuals.
- Key files / APIs:
  - `CheckersBoard.cs` — main board & game logic. Converted to `NetworkBehaviour`. Contains:
    - `NetworkVariable<BoardState> networkBoard` — serialized board state (flattened pieces array).
    - `NetworkVariable<bool> isNetworkWhiteTurn` — authoritative turn indicator. Always read/write `.Value`.
    - `TryMoveServerRpc(int x1,int y1,int x2,int y2)` — server RPC to attempt placing a piece.
    - `GivePieceToOpponentServerRpc(int x,int y)` — server RPC for selecting/giving a piece.
    - `OnBoardChanged(BoardState oldState, BoardState newState)` — updates visuals when `networkBoard` changes.
  - `BoardState.cs` — implements `INetworkSerializable` with `int[] pieces` (16 entries for 4x4 board).
  - `Piece.cs` — add `GetPieceId()` (or public `pieceId`) so server can serialize piece types into `BoardState`.
  - `RelayManager.cs` — Relay / connection flow (host / join implementation).
- Always `.Value` for NetworkVariable access:
  - Read: `if (isNetworkWhiteTurn.Value) { ... }`
  - Write (server only): `isNetworkWhiteTurn.Value = !isNetworkWhiteTurn.Value;`

---

## Turn & state model (Quarto)
- The turn flow uses local booleans for UI/state per player:
  - `whiteSelectingPiece`, `blackSelectingPiece`, `whitePlacingPiece`, `blackPlacingPiece`
  - These are local client-side flags that control input and UI.
- `isNetworkWhiteTurn` (NetworkVariable) indicates whose placement turn is active and is authoritative.
- Migration rule: do not flip `isNetworkWhiteTurn.Value` on clients. Server updates it when the state machine requires the placement turn to change.


---

## Contributing
- Keep changes scoped to scripts and prefabs when updating network logic.
- When changing serialized data structures (BoardState), bump version carefully and test migrations.
- If adding new NetworkVariables or RPCs, document intended ownership/authority in the function comments.

---

## License
Add your preferred license file (LICENSE) at repo root. If unsure, use a permissive license such as MIT.

---

If you want, I can:
- Create the README file in your repo (I can produce the exact file patch).
- Add a small example patch for `Piece.GetPieceId()` and `BoardState.cs` if those files are missing.
- Produce a short test plan for playing two
