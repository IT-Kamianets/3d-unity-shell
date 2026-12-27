# Breaking changes

What games must change when they move to a new version of this package. Newest first. While the package is
`0.x`, a breaking change is a `minor` bump; list it here in the same pull request.

## 0.5.0

Needs Unity 6000.7 or newer. Upgrade the project first, or stay on the previous tag. No API was removed.

## 0.4.0

- `ShellLord` is now `ShellIdentity`, with a `Source` the game sets (Temnorid games get it from
  `temnorid-shell`). The Lords wording of the sign-in line moved to `ShellConfig.AccountHint`.
- `ShellConfig` defaults are neutral (title "Game", a blue accent): set your own title and `Accent`.
- The host's start goes through `ShellFlow.LoadGame(scene)`, and `ShellSceneKit.SetBuildOrder` uses the paths the
  scenes were built at.
- `ShellSceneKit.OauthSourcePath` (default `~/.itkp/google-oauth-desktop.json`) replaces the fixed `~/.temnorid` path.
- Engine dependencies are now declared in `package.json`.

## 0.3.0

None. The welcome screen at first start is new behaviour; `ShellConfig.Profile` and `ShellConfig.SkipLanding` are
optional.

## 0.2.2

None.

## 0.1.0

First release; nothing to migrate.
