using Archipelago.MultiClient.Net.DataPackage;
using Archipelago.MultiClient.Net.Helpers;
using System;

#if NET8_0
using System.Threading.Tasks;
#endif

namespace Archipelago.MultiClient.Net
{
	/// <summary>
	/// Factory to initiate a new ArchipelagoSession, the base object to communicate with an Archipelago Server
	/// </summary>
	public static class ArchipelagoSessionFactory
    {
#if NET8_0
        /// <summary>
        ///     Pre-loads the browser WebSocket transport's JS module (a no-op outside the browser).
        ///     Optional, but calling this once during application startup - before any CreateSession/
        ///     ConnectAsync call - avoids a known JSHost.ImportAsync hang that can occur when the
        ///     import is instead triggered lazily from deep inside a later async call chain (e.g. a
        ///     button click handler) rather than from the app's top-level startup path.
        /// </summary>
        public static Task WarmUpBrowserTransportAsync() =>
            OperatingSystem.IsBrowser() ? BrowserWebSocketInterop.EnsureLoadedAsync() : Task.CompletedTask;
#endif

        /// <summary>
        ///     Creates an <see cref="ArchipelagoSession"/> object which facilitates all communication to the Archipelago server.
        /// </summary>
        /// <param name="uri">
        ///     The full URI to the Archipelago server, including scheme, hostname, and port.
        /// </param>
        public static ArchipelagoSession CreateSession(Uri uri)
        {
            var socket = CreateSocket(uri);
            var dataPackageCache = new DataPackageCache(socket);
            var connectionInfo = new ConnectionInfoHelper(socket);
            var players = new PlayerHelper(socket, connectionInfo);
            var itemInfoResolver = new ItemInfoResolver(dataPackageCache, connectionInfo);
            var locations = new LocationCheckHelper(socket, itemInfoResolver, connectionInfo, players);
            var items = new ReceivedItemsHelper(socket, locations, itemInfoResolver, connectionInfo, players);
            var roomState = new RoomStateHelper(socket, locations);
            var dataStorage = new DataStorageHelper(socket, connectionInfo);
            var messageLog = new MessageLogHelper(socket, itemInfoResolver, players, connectionInfo);
            var createHints = new HintsHelper(socket, players, locations, roomState, dataStorage);

            return new ArchipelagoSession(socket, items, locations, players, roomState, connectionInfo, dataStorage, messageLog, createHints);
        }

        static IArchipelagoSocketHelper CreateSocket(Uri uri)
        {
#if NET8_0
            // ClientWebSocket.ConnectAsync hangs indefinitely under single-threaded Blazor
            // WebAssembly (see Helpers/BrowserWebSocketInterop.cs), so the browser needs its own
            // transport backed by the browser's native WebSocket via JS interop instead.
            if (OperatingSystem.IsBrowser())
                return new Helpers.BrowserArchipelagoSocketHelper(uri);
#endif
            return new ArchipelagoSocketHelper(uri);
        }

		/// <summary>
		///     Creates an <see cref="ArchipelagoSession"/> object which facilitates all communication to the Archipelago server.            
		/// </summary>
		/// <param name="hostname">
		///     The hostname of the Archipelago server, can include protocol and port.
		///			Ex: `archipelago.gg`, `localhost`, `localhost:38281` or `ws://archipelago.gg:46376`
		/// </param>
		/// <param name="port">
		///     (Optional) The port number which the Archipelago server is hosted on. Defaults to: 38281,
		///			will be ignored if the port is added to the hostname
		/// </param>
		public static ArchipelagoSession CreateSession(string hostname, int port = 38281) => CreateSession(ParseUri(hostname, port));

        internal static Uri ParseUri(string hostname, int port)
        {
	        var uri = hostname;

			if (!uri.StartsWith("ws://") && !uri.StartsWith("wss://"))
		        uri = "unspecified://" + uri;
			if (!uri.Substring(uri.IndexOf("://", StringComparison.Ordinal) + 3).Contains(":"))
		        uri += $":{port}";
	        if (uri.EndsWith(":"))
		        uri += port;
			
	        return new Uri(uri);
        }
    }
}
