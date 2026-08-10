#if NET8_0
using Archipelago.MultiClient.Net.Extensions;
using System;
using System.Collections.Generic;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;

namespace Archipelago.MultiClient.Net.Helpers
{
	/// <summary>
	/// Browser-target counterpart to ArchipelagoSocketHelper (Helpers/ArchipelagoSocketHelper_system.net.websockets.cs),
	/// backed by JsWebSocket instead of ClientWebSocket. Selected at runtime by
	/// ArchipelagoSessionFactory via OperatingSystem.IsBrowser() - see that file for why.
	/// </summary>
	class BrowserArchipelagoSocketHelper : BaseArchipelagoSocketHelper<JsWebSocket>, IArchipelagoSocketHelper
	{
		public Uri Uri { get; }

		internal BrowserArchipelagoSocketHelper(Uri hostUri) : base(new JsWebSocket())
		{
			Uri = hostUri;
		}

		public async Task ConnectAsync()
		{
			await ConnectToProvidedUri(Uri);

			StartPolling();
		}

		async Task ConnectToProvidedUri(Uri uri)
		{
			if (uri.Scheme != "unspecified")
			{
				try
				{
					await Socket.ConnectAsync(uri, CancellationToken.None);
				}
				catch (Exception e)
				{
					OnError(e);
					throw;
				}
			}
			else
			{
				var errors = new List<Exception>(0);
				try
				{
					await Socket.ConnectAsync(uri.AsWss(), CancellationToken.None);

					if (Socket.State == WebSocketState.Open)
						return;
				}
				catch (Exception e)
				{
					errors.Add(e);
					Socket = new JsWebSocket();
				}

				try
				{
					await Socket.ConnectAsync(uri.AsWs(), CancellationToken.None);
				}
				catch (Exception e)
				{
					errors.Add(e);

					OnError(new AggregateException(errors));

					throw;
				}
			}
		}
	}
}
#endif
