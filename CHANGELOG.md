# Changelog

All notable changes to this package are documented in this file. Since 0.4.0 the entries are written by
[Changesets](https://github.com/changesets/changesets) when the release pull request is merged; do not edit
the new sections by hand. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.0.0/) and
the package adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## 0.4.0

Fixes from the November 2026 code review:

- Sign-out forgets the lord's class, the name copied from Lords and the sign-in answer. The lord's name is cleaned and read-only in Profile.
- The Profile account button shows errors, is disabled while busy and stops after a scene change. Guest and Back cancel a waiting Google sign-in; the Google button is hidden where Google is not available.
- The name is saved when the player leaves the field. The host's start goes through `ShellFlow.LoadGame(scene)`. Statics reset on play start; the menu keeps its NetSession.
- Boot does not reinstall a release that was tried before. Android version codes are major*1000000 + minor*1000 + patch; orientation and architectures can be chosen; `SetBuildOrder` uses the paths the scenes were built at.
- The OAuth file is copied only when the game ignores it in git, and never over a different copy unless asked. Building the shell scenes asks to save an unsaved scene first.
- **Breaking:** `ShellLord` is now `ShellIdentity`, with a `Source` the game sets (Temnorid games get it from `temnorid-shell`). `ShellConfig` defaults are neutral (title "Game", a blue accent); the Lords wording moved to `ShellConfig.AccountHint`.
- Every shell text goes through `ShellText` (by English text: `Overrides` or `Translate`), so games can show the shell in their language.
- Panel, bar and text colours come from `ShellConfig`. `ShellSceneKit.OauthSourcePath` (default `~/.itkp/google-oauth-desktop.json`) replaces the fixed `~/.temnorid` path.
- Engine dependencies are declared in `package.json`, so a registry resolves the whole tree.

## 0.3.0

- A welcome screen at first start: "Sign in with Google" or "Continue as a guest", the same in every game, before the landing screen. No Back button; after the choice the player lands on the landing screen. Not asked again once answered or while signed in.
- The separate "Play offline" button is gone: with no connection the guest choice falls back to playing offline this run and asks again next start.
- The sign-in buttons ignore clicks while a sign-in is already running.
- `ShellConfig.Profile` (default true): a game can hide the landing screen's Profile button. The in-game Profile place stays.
- `ShellConfig.SkipLanding` (default false): the first start goes from sign-in straight into the game, for games with their own start scene. Coming back to the menu later still shows the landing screen.

## 0.2.2

- A player signed in with Google skips the "Who is playing?" screen: the name comes from the account.

## 0.1.0

- Boot (splash, update), Menu (landing, onboarding, lobby, profile) and in-game chrome (top bar, place tabs), after the Lords app's structure.
- `TouchButton`, `SafeAreaFitter`, `ShellSceneKit` (scenes, build order, Android and iOS settings, builds).
