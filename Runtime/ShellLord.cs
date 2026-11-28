using System;
using System.Threading.Tasks;
using ITKamianets.Engine.Account;

namespace ITKamianets.Engine.Shell
{
	/// <summary>Keeps the player's name the lord's name from Lords, so the top bar and the lobby show the same lord in every game.</summary>
	public static class ShellLord
	{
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
		/// After a sign-out (or a switch to another account): the lord's class and the name copied from Lords belonged to that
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

		/// <summary>The class of the player's lord in Lords (<c>warrior</c>, <c>mage</c>...), once it has been read; null before that, for a guest or offline.</summary>
		public static string ClassId { get; private set; }

		/// <summary>Reads the lord's name and, when there is one, makes it the player's name. Safe to call often; does nothing offline or for a guest.</summary>
		public static async Task SyncAsync()
		{
			Listen();
			if (_busy || !GameAccount.IsSignedIn) return;
			_busy = true;
			try
			{
				var classId = await LordProfile.GetClassAsync();
				if (!string.IsNullOrEmpty(classId)) ClassId = classId;
				var name = ShellProfile.CleanName(await LordProfile.GetNameAsync());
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

		/// <summary>Restores the saved sign-in, then reads the lord's name.</summary>
		public static async Task RestoreAndSyncAsync()
		{
			Listen();
			await GameAccount.RestoreAsync();
			await SyncAsync();
		}
	}
}
