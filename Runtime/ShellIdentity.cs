using System;
using System.Threading.Tasks;
using ITKamianets.Engine.Account;

namespace ITKamianets.Engine.Shell
{
	/// <summary>Who the signed-in player is somewhere else (a name, and a class or role id), as a game's account service tells it.</summary>
	public struct ShellIdentityInfo
	{
		public string Name;
		public string ClassId;
	}

	/// <summary>
	/// Keeps the player's name the one their account has elsewhere (for Temnorid games: the lord's name from Lords), so the top bar
	/// and the lobby show the same name in every game. The game sets <see cref="Source"/>; without one the player names themselves.
	/// While the name comes from the account, Profile shows it but does not let it be edited.
	/// </summary>
	public static class ShellIdentity
	{
		/// <summary>Reads the signed-in player's identity. Return default (empty) when there is none. Set by the game's setup.</summary>
		public static Func<Task<ShellIdentityInfo>> Source { get; set; }

		static bool _busy;
		static bool _listening;
		static string _signedInUid = "";

		[UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
		static void ResetStatics()
		{
			if (_listening) GameAccount.Changed -= OnAccountChanged;
			_listening = false;
			_busy = false;
			_signedInUid = "";
			ClassId = null;
			Source = null;
		}

		/// <summary>Starts following sign-in and sign-out. Called by the shell; safe to call again.</summary>
		public static void Listen()
		{
			if (_listening) return;
			_listening = true;
			_signedInUid = GameAccount.Uid ?? "";
			GameAccount.Changed += OnAccountChanged;
		}

		static void OnAccountChanged()
		{
			var uid = GameAccount.IsSignedIn ? GameAccount.Uid ?? "" : "";
			if (uid == _signedInUid) return;
			var wasSignedIn = _signedInUid.Length > 0;
			_signedInUid = uid;
			if (wasSignedIn) ForgetAccount();
		}

		/// <summary>
		/// After a sign-out (or a switch to another account): the class and the name copied from the account belonged to that
		/// account, and the next start asks again how to sign in.
		/// </summary>
		static void ForgetAccount()
		{
			ClassId = null;
			var profile = ShellProfile.Current;
			if (!string.IsNullOrEmpty(profile.syncedName) && profile.name == profile.syncedName) profile.name = "";
			profile.syncedName = "";
			profile.accountAsked = false;
			profile.Save();
		}

		/// <summary>The class or role id the account gave (for a lord: <c>warrior</c>, <c>mage</c>...), once it has been read; null before that, for a guest or offline.</summary>
		public static string ClassId { get; private set; }

		/// <summary>Reads the account's name and, when there is one, makes it the player's name. Safe to call often; does nothing offline, for a guest or without a <see cref="Source"/>.</summary>
		public static async Task SyncAsync()
		{
			Listen();
			if (_busy || !GameAccount.IsSignedIn || Source == null) return;
			_busy = true;
			try
			{
				var info = await Source();
				if (!string.IsNullOrEmpty(info.ClassId)) ClassId = info.ClassId;
				var name = ShellProfile.CleanName(info.Name);
				if (string.IsNullOrEmpty(name) || !GameAccount.IsSignedIn) return;
				var profile = ShellProfile.Current;
				if (profile.name == name && profile.syncedName == name) return;
				profile.name = name;
				profile.syncedName = name;
				profile.Save();
			}
			catch (Exception)
			{
				// Offline or an unexpected answer: the name stays as it was.
			}
			finally
			{
				_busy = false;
			}
		}

		/// <summary>Restores the saved sign-in, then reads the account's name.</summary>
		public static async Task RestoreAndSyncAsync()
		{
			Listen();
			await GameAccount.RestoreAsync();
			await SyncAsync();
		}
	}
}
