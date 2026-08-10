#if NET8_0
using System;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Archipelago.MultiClient.Net.Helpers
{
	/// <summary>
	/// A System.Net.WebSockets.WebSocket implementation backed by the browser's native WebSocket
	/// object via BrowserWebSocketInterop, instead of System.Net.WebSockets.ClientWebSocket (which
	/// hangs indefinitely under single-threaded Blazor WebAssembly - see BrowserWebSocketInterop).
	///
	/// Only handles text frames (Archipelago's protocol is JSON-over-text), and polls for state/
	/// messages every 20ms rather than using a callback-driven design, to avoid the higher-risk
	/// JS-to-.NET callback marshalling surface of [JSImport]/[JSExport] in favor of its simplest,
	/// most well-supported primitive-typed request/response form.
	/// </summary>
	class JsWebSocket : WebSocket
	{
		int _handle = -1;
		WebSocketState _state = WebSocketState.None;

		string _receiveRemainder;
		int _receiveRemainderOffset;

		readonly StringBuilder _sendBuffer = new StringBuilder();

		public override WebSocketCloseStatus? CloseStatus =>
			_state == WebSocketState.Closed ? (WebSocketCloseStatus)BrowserWebSocketInterop.GetCloseCode(_handle) : null;

		public override string CloseStatusDescription =>
			_state == WebSocketState.Closed ? BrowserWebSocketInterop.GetCloseReason(_handle) : null;

		public override string SubProtocol => null;

		public override WebSocketState State => _state;

		public async Task ConnectAsync(Uri uri, CancellationToken cancellationToken)
		{
			await BrowserWebSocketInterop.EnsureLoadedAsync();

			_state = WebSocketState.Connecting;
			_handle = BrowserWebSocketInterop.Connect(uri.ToString());

			// The browser WebSocket constructor connects asynchronously with no promise to await -
			// poll readyState until it leaves CONNECTING (0).
			while (BrowserWebSocketInterop.GetState(_handle) == 0)
			{
				cancellationToken.ThrowIfCancellationRequested();
				await Task.Delay(20, cancellationToken);
			}

			if (BrowserWebSocketInterop.GetState(_handle) != 1) // not OPEN
			{
				_state = WebSocketState.Closed;
				throw new WebSocketException("WebSocket connect failed.");
			}

			_state = WebSocketState.Open;
		}

		public override async Task<WebSocketReceiveResult> ReceiveAsync(ArraySegment<byte> buffer, CancellationToken cancellationToken)
		{
			if (_receiveRemainder == null)
			{
				string message;
				while ((message = BrowserWebSocketInterop.DequeueMessage(_handle)) == null)
				{
					var jsState = BrowserWebSocketInterop.GetState(_handle);
					if (jsState == 2 || jsState == 3) // CLOSING or CLOSED
					{
						_state = WebSocketState.CloseReceived;
						return new WebSocketReceiveResult(0, WebSocketMessageType.Close, true,
							(WebSocketCloseStatus)BrowserWebSocketInterop.GetCloseCode(_handle),
							BrowserWebSocketInterop.GetCloseReason(_handle));
					}

					cancellationToken.ThrowIfCancellationRequested();
					await Task.Delay(20, cancellationToken);
				}

				_receiveRemainder = message;
				_receiveRemainderOffset = 0;
			}

			var messageBytes = Encoding.UTF8.GetBytes(_receiveRemainder);
			var count = Math.Min(buffer.Count, messageBytes.Length - _receiveRemainderOffset);
			Array.Copy(messageBytes, _receiveRemainderOffset, buffer.Array, buffer.Offset, count);
			_receiveRemainderOffset += count;

			var endOfMessage = _receiveRemainderOffset >= messageBytes.Length;
			if (endOfMessage)
			{
				_receiveRemainder = null;
				_receiveRemainderOffset = 0;
			}

			return new WebSocketReceiveResult(count, WebSocketMessageType.Text, endOfMessage);
		}

		public override Task SendAsync(ArraySegment<byte> buffer, WebSocketMessageType messageType, bool endOfMessage, CancellationToken cancellationToken)
		{
			_sendBuffer.Append(Encoding.UTF8.GetString(buffer.Array, buffer.Offset, buffer.Count));

			if (endOfMessage)
			{
				var text = _sendBuffer.ToString();
				_sendBuffer.Clear();
				BrowserWebSocketInterop.Send(_handle, text);
			}

			return Task.CompletedTask;
		}

		public override Task CloseAsync(WebSocketCloseStatus closeStatus, string statusDescription, CancellationToken cancellationToken)
		{
			_state = WebSocketState.Closed;
			if (_handle >= 0)
				BrowserWebSocketInterop.Close(_handle);
			return Task.CompletedTask;
		}

		public override Task CloseOutputAsync(WebSocketCloseStatus closeStatus, string statusDescription, CancellationToken cancellationToken) =>
			CloseAsync(closeStatus, statusDescription, cancellationToken);

		public override void Abort()
		{
			_state = WebSocketState.Aborted;
			if (_handle >= 0)
				BrowserWebSocketInterop.Close(_handle);
		}

		public override void Dispose()
		{
			if (_handle >= 0)
				BrowserWebSocketInterop.Close(_handle);
		}
	}
}
#endif
