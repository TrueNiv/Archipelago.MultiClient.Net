#if NET8_0
using System.Runtime.InteropServices.JavaScript;
using System.Threading.Tasks;

namespace Archipelago.MultiClient.Net.Helpers
{
	/// <summary>
	/// Raw [JSImport] bindings to a hand-written JS module that wraps the browser's native
	/// WebSocket object. Exists because System.Net.WebSockets.ClientWebSocket.ConnectAsync hangs
	/// indefinitely under single-threaded Blazor WebAssembly (confirmed independently of this
	/// library - a bare ClientWebSocket to the same URL never completes, while a plain JS
	/// `new WebSocket(...)` connects instantly), so the browser target needs its own transport.
	///
	/// Consuming applications must serve the companion JS module (see ModulePath) as a static web
	/// asset at that exact relative path, since JSHost.ImportAsync loads it as a real HTTP request,
	/// the same way a <c>&lt;script src="..."&gt;</c> tag would.
	/// </summary>
	static partial class BrowserWebSocketInterop
	{
		const string ModuleName = "ArchipelagoWebSocket";
		// JSHost.ImportAsync resolves relative paths against /_framework/ (where dotnet.js itself
		// lives), not the page URL - so this must be "../" to land on the app's actual wwwroot/js/.
		internal const string ModulePath = "../js/archipelago-websocket.js";

		static Task _importTask;

		internal static Task EnsureLoadedAsync() => _importTask ??= JSHost.ImportAsync(ModuleName, ModulePath);

		[JSImport("wsConnect", ModuleName)]
		public static partial int Connect(string url);

		/// <summary>JS WebSocket.readyState: 0=CONNECTING, 1=OPEN, 2=CLOSING, 3=CLOSED (also returned for an unknown handle).</summary>
		[JSImport("wsGetState", ModuleName)]
		public static partial int GetState(int handle);

		/// <summary>Returns and removes the oldest queued message, or null if none are queued.</summary>
		[JSImport("wsDequeueMessage", ModuleName)]
		public static partial string DequeueMessage(int handle);

		[JSImport("wsGetCloseCode", ModuleName)]
		public static partial int GetCloseCode(int handle);

		[JSImport("wsGetCloseReason", ModuleName)]
		public static partial string GetCloseReason(int handle);

		[JSImport("wsSend", ModuleName)]
		public static partial void Send(int handle, string text);

		[JSImport("wsClose", ModuleName)]
		public static partial void Close(int handle);
	}
}
#endif
