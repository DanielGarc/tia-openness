# TIA to Ignition UDT JSON Generator

Read UDTs from a Siemens TIA Global Library and generate Ignition UDT import JSON.

## Scope
- Source of truth: TIA Global Library
- Include only UDTs (ignore FB/FC/HMI)
- One-way flow only: TIA -> Ignition JSON
- Output path rule:
  - `tia_folder_path` (snake_case)
  - `version` folder (snake_case)
  - `udt` (snake_case)
- UDT members are emitted as Ignition `AtomicTag` entries with simple TIA-to-Ignition type mapping.

## UDT Parameters
Each generated UDT includes parameters:
- `opc_server`
- `namespace`
- `tag_group`

Each member tag is parameterized with:
- `opcServer = {opc_server}`
- `opcItemPath = {namespace}<member_name>`
- `tagGroup = {tag_group}`

## JSON Shape
Top-level output is a JSON array of Ignition tags/folders. UDTs are nested as:
- folder(s) from TIA path
- version folder
- `UdtType` definition
- member tags

Minimal example:
```json
[
  {
    "name": "types",
    "tagType": "Folder",
    "tags": [
      {
        "name": "0_0_1",
        "tagType": "Folder",
        "tags": [
          {
            "name": "motor_data",
            "tagType": "UdtType",
            "parameters": {
              "opc_server": { "dataType": "String", "value": "Ignition OPC UA Server" },
              "namespace": { "dataType": "String", "value": "ns=1;s=" },
              "tag_group": { "dataType": "String", "value": "default" }
            }
          }
        ]
      }
    ]
  }
]
```

## Platform Decision
This project targets `.NET Framework 4.8` (`net48`).

Reason: Siemens Openness API requires `.NET Framework` for client applications (per Siemens Openness manual), and Siemens' current Openness extension package also targets `.NET Framework 4.8`.

## Version Compatibility
- Keep TIA/Openness major versions aligned.
- Direct assembly reference strategy:
  - Prefer `Portal V20/PublicAPI/V20/Siemens.Engineering.dll`
  - Fallback to `Portal V19/PublicAPI/V19/Siemens.Engineering.dll`
- If neither V20 nor V19 is installed, build fails with a clear error.

## Flow
1. Attach or start TIA Portal process (`TiaPortal.GetProcesses()` / `new TiaPortal(...)`).
2. Open global library (`tiaPortal.GlobalLibraries.Open(...)`).
3. Traverse library type folders from `myGlobalLibrary.TypeFolder`.
4. Enumerate library types and versions (`type.Versions`).
5. Filter to PLC UDT types only.
6. Generate Ignition JSON import structure.

## Naming Rules
- Everything is converted to `snake_case`:
  - Folder names
  - Version folder names
  - UDT names
  - Member names

## Build and Run
```powershell
dotnet build TiaOpennessSync.sln
dotnet run --project src/TiaOpennessSync.App -- --use-stub
```

## Run Against Real TIA Openness
```powershell
dotnet run --project src/TiaOpennessSync.App -- ^
  --tia-library-path "C:\path\to\GlobalLibrary.al20" ^
  --ignition-json-output "C:\temp\ignition-udt-import.json"
```

Optional parameters:
- `--tia-with-ui` (defaults to headless)
- `--ignition-json-output "C:\temp\ignition-udt-import.json"`
- `--default-opc-server "Ignition OPC UA Server"`
- `--default-namespace "ns=1;s="`
- `--default-tag-group "default"`
- `--use-stub` (forces mock TIA reader)

Environment variable fallback:
- `TIA_LIBRARY_PATH`
- `IGNITION_JSON_OUTPUT`
- `DEFAULT_OPC_SERVER`
- `DEFAULT_NAMESPACE`
- `DEFAULT_TAG_GROUP`

## Next Steps
1. Validate generated JSON import in Ignition Designer.
2. Expand data type mapping coverage where needed.
3. Add optional include/exclude filters for TIA folders/types.
4. Add optional per-member OPC item path templates.
