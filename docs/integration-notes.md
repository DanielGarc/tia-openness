# Integration Notes

## Confirmed Openness Constraints
- Runtime/tooling: use `.NET Framework` app (project now targets `net48`).
- Version alignment matters:
  - Project references Siemens Openness directly (`Siemens.Engineering.dll`).
  - Build resolves V20 first, then V19 fallback via project paths.
- Access pattern:
  1. Connect to TIA process (`TiaPortal.GetProcesses()` or start one).
  2. Open global library from file path.
  3. Traverse `TypeFolder` (stack-based depth-first).
  4. For each `LibraryType`, inspect `Versions`.

## Planned Extraction Contract
`ITiaLibraryReader.ReadUdtsAsync` will return only UDT records with:
- Name
- Version
- FolderPath
- Field list

## Ignition Output Contract
The application builds Ignition JSON import tags in this order:
- `folder_path` (snake_case)
- `version` folder (snake_case)
- `udt` tag (snake_case)
- UDT members as atomic tags (snake_case)
- UDT parameters:
  - `opc_server`
  - `namespace`
  - `tag_group`

Member contract:
- `valueSource = "opc"`
- `opcServer = "{opc_server}"`
- `opcItemPath = "{namespace}" + snake_case(member_name)`
- `tagGroup = "{tag_group}"`

## Current Reader Implementation
- `SiemensOpennessLibraryReader` uses strongly typed Openness API calls (`TiaPortal`, `GlobalLibrary`, `LibraryType*`).
- Opens the global library in read-only mode.
- Traverses `TypeFolder -> Folders/Types`.
- Filters only `*.PlcTypeLibraryType` entries.
- Iterates `type.Versions` and exports each version to temporary XML for field parsing.
