# AI.md: 3d-unity-shell (for coding agents)

`com.itkamianets.3d-unity-shell` is the structure every Temnorid game follows, taken from the architecture of the
Lords app: not its models or look, but how the screens follow each other. Boot (splash, profile, update check),
Menu (landing, sign-in welcome, onboarding, lobby, profile) and the in-game chrome (top bar and place tabs). A game
adds its own places and keeps the rest. Namespace `ITKamianets.Engine.Shell`, assemblies
`ITKamianets.Engine.Shell` (Runtime) and `ITKamianets.Engine.Shell.Editor` (Editor: the scene kit). Unity 6000.6.
Version in `package.json`. It depends on `3d-unity-core`, `-input`, `-ui`, `-net`, `-update` and `-account`, plus
`com.unity.ugui` and `com.unity.inputsystem`.

## Public API by file

| File | Public API |
| --- | --- |
| `Runtime/ShellConfig.cs` | `ShellConfig` (a game sets `ShellConfig.Current` before any scene loads): `Title`, `Tagline`, `GameId`, `Repo`, `InstallerSuffix`, `StoreUrl`, `MaxPlayers`, `Accounts`, `Multiplayer`, `Profile`, `SkipLanding`, `MenuScene`, `GameScene`, colours (`Accent`, `Background`, `Bar`, `Panel`, `PanelLight`, `Text`, `Muted`), `AccountHint`, `Places`, `PlayerColours`; `ShellPlace(id, label, glyph)`. |
| `Runtime/ShellBoot.cs`, `ShellMenu.cs` | The `Boot` and `Menu` scene behaviours: splash, profile and update check; landing (Play, Play with others, Profile, Quit), welcome sign-in, onboarding, lobby. |
| `Runtime/ShellChrome.cs` | `ShellChrome.Create(parent, sortingOrder)`, `Current`, events `PlaceSelected`, `NavigatePrevious`, `NavigateNext`, `TopFraction`, `BottomFraction`: the HUD area a game keeps inside. |
| `Runtime/ShellFlow.cs` | static `ShellFlow`: `LoadMenu`, `PlaySolo`, `LoadGame()`, `LoadGame(scene)`, `QuitToMenu`, `Begin`, `Booted`, `GameLoaded`, `Online`, event `BeforeQuit`. |
| `Runtime/ShellProfile.cs`, `ShellProfilePanel.cs` | `ShellProfile` (name, colour, onboarded, autoUpdate; `Current`, `Load`, `Save`, `DisplayName`, `Tint`) and its panel. |
| `Runtime/ShellIdentity.cs` | `ShellIdentity.Source` (the game's account lookup returning a `ShellIdentityInfo`), `Listen`, `SyncAsync`, `RestoreAndSyncAsync`, `ClassId`. |
| `Runtime/ShellText.cs` | `ShellText.T(english)`, `Overrides`, `Translate`, `Changed`, `NotifyChanged()`: every shell text goes through it. |
| `Runtime/ShellUpdates.cs`, `ShellUi.cs`, `TouchButton.cs` | Update check (`CheckIfPossible`, `CanSelfUpdate`, `Updater`), UI helpers and `SafeAreaFitter`, and `TouchButton` for phones. |
| `Editor/ShellSceneKit.cs` | `ShellSceneKit`: `BuildBoot`, `BuildMenu`, `SetBuildOrder(...)`, `ApplyPlatformSettings(...)`, `VersionCode`, `BuildAndroid`, `ExportIos`, `EnsureOauthFile`, `OauthSourcePath`. |
| `Tests/` | None yet. |

## Usage rules

- A game sets `ShellConfig.Current` in a `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]`
  method, builds the shell scenes with `ShellSceneKit` (`BuildBoot`, `BuildMenu`, `SetBuildOrder`,
  `ApplyPlatformSettings`), and creates `ShellChrome.Create(...)` in its HUD. Scene order: `Boot`, `Menu`, then the
  game's own scenes. A game scene still opens directly in the editor: the shell is only a screen in front of it.
- Keep the HUD inside `TopFraction` and `BottomFraction`. The game's "Main menu" buttons call
  `ShellFlow.QuitToMenu()`; the host's start loads the game through `ShellFlow.LoadGame(scene)`.
- Shell text goes through `ShellText` (English text is the key): games translate through `Overrides` or `Translate`,
  never by editing the shell. Colours come from `ShellConfig`.
- Multiplayer goes through `NetSession` of `3d-unity-net`. A game gives the account name through
  `ShellIdentity.Source`.
- Never put a game's rules or look here: a game adds places and panels; the shell owns the rest. Reference
  implementation: `hippodrome.temnorid.com`.

## Traps

- The shell statics reset when Play mode starts, and the menu keeps its `NetSession`. Set `ShellConfig.Current`
  before any scene loads (`BeforeSceneLoad`), not in `Awake` of a scene object.
- Android version codes are `major*1000000 + minor*1000 + patch` (`ShellSceneKit.VersionCode`).
- The OAuth file is copied by the scene kit only when the game ignores it in git, and never over a different copy
  unless asked. Do not commit it into a game.
- `ShellIdentity` (was `ShellLord`) is neutral; Lords wording is in `ShellConfig.AccountHint`. Sign-out forgets the
  account's class and name.
- Every visible file or folder in this package needs its `.meta` with a unique guid, committed. Create C# files in
  Unity, or copy the guid format by hand and check with `node .release/check-package.mjs`. Never rename a file
  without its `.meta`: references use the guid.

## Verification honesty

CI does not run Unity (no license): C# is not compiled. CI checks the changeset, `package.json`, the `.meta` pairs
and the release step. This package has no tests yet: open a game that uses the shell in Unity 6000.6, run Boot to
the game scene (and the lobby for multiplayer changes) before opening a pull request, and say what you ran.

## Releasing

Not by hand. Add `.changeset/<topic>.md`; the owner merges; the "chore(release): publish" pull request bumps
`package.json` and writes `CHANGELOG.md`; merging it creates the tag `v<version>` and a GitHub release.
See `AGENTS.md` and `CONTRIBUTING.md`.
