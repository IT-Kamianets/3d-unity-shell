using System;
using ITKamianets.Engine.Account;
using ITKamianets.Engine.UI;
using ITKamianets.Engine.Update;
using UnityEngine;
using UnityEngine.UI;

namespace ITKamianets.Engine.Shell
{
	/// <summary>
	/// The profile screen: name, colour, keep-up-to-date switch, the version and a way to look for an update. Used by the
	/// landing screen and by the in-game bar, so a player edits who they are in the same way everywhere.
	/// </summary>
	public sealed class ShellProfilePanel
	{
		public GameObject Root { get; }

		readonly UiBuilder _ui;
		readonly Text _updateLine;
		readonly Text _autoLabel;
		Text _accountLabel;
		Button _accountButton;
		Button _updateButton;
		Action<int> _showColour;
		InputField _name;

		public ShellProfilePanel(UiBuilder ui, Transform parent, string title, Action onBack, string backLabel = "Back", Action onLeave = null, string leaveLabel = "Main menu")
		{
			_ui = ui;
			backLabel = ShellText.T(backLabel);
			leaveLabel = ShellText.T(leaveLabel);
			var config = ShellConfig.Current;
			Root = UiBuilder.Box("Profile", parent, new Vector2(0.28f, 0.1f), new Vector2(0.72f, 0.9f), ShellUi.Panel);

			ui.Label("Title", Root.transform, title, 64, TextAnchor.MiddleCenter, new Vector2(0.05f, 0.88f), new Vector2(0.95f, 0.98f), config.Accent);
			ui.Label("NameLabel", Root.transform, ShellText.T("Name"), 32, TextAnchor.LowerLeft, new Vector2(0.08f, 0.78f), new Vector2(0.92f, 0.84f), ShellUi.Muted);
			// Saved once the player leaves the field, not on every keystroke.
			_name = ShellUi.Input(ui, "Name", Root.transform, new Vector2(0.08f, 0.68f), new Vector2(0.92f, 0.78f), ShellProfile.Current.name, ShellText.T("Your name"), 16, null, value =>
			{
				var profile = ShellProfile.Current;
				if (profile.NameIsSynced) return;
				var clean = ShellProfile.CleanName(value);
				if (clean == profile.name) return;
				profile.name = clean;
				profile.Save();
			});

			ui.Label("ColourLabel", Root.transform, ShellText.T("Colour"), 32, TextAnchor.LowerLeft, new Vector2(0.08f, 0.60f), new Vector2(0.92f, 0.66f), ShellUi.Muted);
			_showColour = ShellUi.Swatches(Root.transform, new Vector2(0.08f, 0.50f), new Vector2(0.92f, 0.60f), config.PlayerColours, ShellProfile.Current.colour, index =>
			{
				ShellProfile.Current.colour = index;
				ShellProfile.Current.Save();
				_showColour(index);
			});

			Button auto = null;
			auto = ui.Button("", Root.transform, new Vector2(0.08f, 0.37f), new Vector2(0.48f, 0.47f), () =>
			{
				ShellProfile.Current.autoUpdate = !ShellProfile.Current.autoUpdate;
				ShellProfile.Current.Save();
				Refresh();
			});
			_autoLabel = auto.GetComponentInChildren<Text>();
			_autoLabel.fontSize = 24;

			if (ShellConfig.Current.Accounts)
			{
				_accountButton = ui.Button("", Root.transform, new Vector2(0.52f, 0.37f), new Vector2(0.92f, 0.47f), OnAccountButton);
				_accountLabel = _accountButton.GetComponentInChildren<Text>();
				_accountLabel.fontSize = 24;
			}

			_updateButton = ui.Button(ShellText.T("Check for updates"), Root.transform, new Vector2(0.08f, 0.25f), new Vector2(0.92f, 0.35f), OnUpdateButton);
			_updateButton.GetComponentInChildren<Text>().fontSize = 30;
			_updateLine = ui.Label("UpdateLine", Root.transform, "", 28, TextAnchor.MiddleCenter, new Vector2(0.05f, 0.17f), new Vector2(0.95f, 0.24f), ShellUi.Muted);

			if (onLeave != null)
			{
				ui.Button(leaveLabel, Root.transform, new Vector2(0.08f, 0.06f), new Vector2(0.48f, 0.16f), onLeave).GetComponentInChildren<Text>().fontSize = 30;
				ShellUi.Primary(ui, backLabel, Root.transform, new Vector2(0.52f, 0.06f), new Vector2(0.92f, 0.16f), onBack).GetComponentInChildren<Text>().fontSize = 30;
			}
			else
			{
				ShellUi.Primary(ui, backLabel, Root.transform, new Vector2(0.25f, 0.06f), new Vector2(0.75f, 0.16f), onBack).GetComponentInChildren<Text>().fontSize = 30;
			}

			Refresh();
		}

		public void Refresh()
		{
			if (_name != null && !_name.isFocused) _name.SetTextWithoutNotify(ShellProfile.Current.name);
			// A name that comes from the account is shown, not edited here: it changes where the account keeps it.
			if (_name != null) _name.interactable = !ShellProfile.Current.NameIsSynced;
			_showColour?.Invoke(ShellProfile.Current.colour);
			UiBuilder.SetText(_autoLabel, ShellText.T("Update by itself: ") + (ShellProfile.Current.autoUpdate ? ShellText.T("On") : ShellText.T("Off")));

			if (_accountLabel != null)
			{
				UiBuilder.SetText(_accountLabel, GameAccount.Busy ? ShellText.T("Signing in…") : !GameAccount.IsSignedIn ? ShellText.T("Sign in as guest") : GameAccount.IsGuest ? (GameAccount.GoogleAvailable ? ShellText.T("Sign in with Google") : ShellText.T("Guest account")) : ShellText.T("Sign out"));
				// A guest without Google on this device has nothing to press; nobody presses twice while signing in.
				_accountButton.interactable = !GameAccount.Busy && !(GameAccount.IsSignedIn && GameAccount.IsGuest && !GameAccount.GoogleAvailable);
			}

			var updater = ShellUpdates.Updater;
			var version = ShellText.T("Version ") + ShellConfig.Current.Version;
			switch (updater.State)
			{
				case UpdateState.Checking:
					UiBuilder.SetText(_updateLine, version + "  ·  checking…");
					break;
				case UpdateState.Available:
					UiBuilder.SetText(_updateLine, version + "  ·  " + (updater.Latest != null ? updater.Latest.Version : ShellText.T("newer")) + ShellText.T(" is available"));
					UiBuilder.SetText(_updateButton.GetComponentInChildren<Text>(), ShellText.T("Update now"));
					break;
				case UpdateState.Downloading:
					UiBuilder.SetText(_updateLine, version + "  ·  downloading " + Mathf.RoundToInt(updater.Progress * 100f) + "%");
					break;
				case UpdateState.UpToDate:
					UiBuilder.SetText(_updateLine, version + "  ·  up to date");
					UiBuilder.SetText(_updateButton.GetComponentInChildren<Text>(), ShellText.T("Check for updates"));
					break;
				case UpdateState.Failed:
					UiBuilder.SetText(_updateLine, version + "  ·  could not check (offline?)");
					UiBuilder.SetText(_updateButton.GetComponentInChildren<Text>(), ShellText.T("Check for updates"));
					break;
				default:
					UiBuilder.SetText(_updateLine, version);
					break;
			}
		}

		async void OnAccountButton()
		{
			if (GameAccount.Busy) return;
			var ok = true;
			if (!GameAccount.IsSignedIn) ok = await StartWork(GameAccount.SignInAsGuestAsync());
			else if (GameAccount.IsGuest) { if (GameAccount.GoogleAvailable) ok = await StartWork(GameAccount.SignInWithGoogleAsync()); }
			else GameAccount.SignOut();

			// The scene may have changed while the browser was open: this panel is gone then.
			if (Root == null) return;
			if (ok && ShellProfile.Current != null && GameAccount.IsSignedIn && string.IsNullOrWhiteSpace(ShellProfile.Current.name) && !string.IsNullOrWhiteSpace(GameAccount.DisplayName))
			{
				ShellProfile.Current.name = ShellProfile.CleanName(GameAccount.DisplayName);
				ShellProfile.Current.Save();
			}
			Refresh();
			if (!ok && !string.IsNullOrEmpty(GameAccount.LastError)) UiBuilder.SetText(_updateLine, GameAccount.LastError);
		}

		/// <summary>Shows the button as busy while the sign-in runs.</summary>
		async System.Threading.Tasks.Task<bool> StartWork(System.Threading.Tasks.Task<bool> work)
		{
			Refresh();
			return await work;
		}

		void OnUpdateButton()
		{
			var updater = ShellUpdates.Updater;
			if (updater.State == UpdateState.Available) updater.Install();
			else if (string.IsNullOrEmpty(ShellConfig.Current.Repo)) UiBuilder.SetText(_updateLine, ShellText.T("Updates are not set up for this build."));
			else updater.Check();
			Refresh();
		}
	}
}
