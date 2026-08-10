using Archipelago.MultiClient.Net.Enums;
using Archipelago.MultiClient.Net.Packets;

#if !NET35
using System.Threading.Tasks;
#endif

namespace Archipelago.MultiClient.Net
{
	/// <summary>
	/// Actions that can be performed in the context of an session
	/// </summary>
	public interface IArchipelagoSessionActions
	{
		/// <summary>
		/// Send a message on behalf of the current player
		/// Can also be used to send commands like !hint item
		/// </summary>
		/// <param name="message">The message that will be broadcasted to the server and all clients</param>
		void Say(string message);

		/// <summary>
		/// Updates the status of the current player
		/// </summary>
		/// <param name="state">the state to send to the server</param>
		void SetClientState(ArchipelagoClientState state);

		/// <summary>
		/// Informs the server that the current player has reached their goal
		/// This cannot be reverted
		/// </summary>
		void SetGoalAchieved();

#if !NET35
		/// <summary>
		/// Send a message on behalf of the current player
		/// Can also be used to send commands like !hint item
		/// </summary>
		/// <param name="message">The message that will be broadcasted to the server and all clients</param>
		/// <remarks>
		///     Unlike <see cref="Say"/>, this never blocks the calling thread waiting for the send to
		///     complete, so it is safe to call from single-threaded environments such as Blazor WebAssembly.
		/// </remarks>
		Task SayAsync(string message);

		/// <summary>
		/// Updates the status of the current player
		/// </summary>
		/// <param name="state">the state to send to the server</param>
		/// <remarks>
		///     Unlike <see cref="SetClientState"/>, this never blocks the calling thread waiting for the
		///     send to complete, so it is safe to call from single-threaded environments such as Blazor WebAssembly.
		/// </remarks>
		Task SetClientStateAsync(ArchipelagoClientState state);

		/// <summary>
		/// Informs the server that the current player has reached their goal
		/// This cannot be reverted
		/// </summary>
		Task SetGoalAchievedAsync();
#endif
	}

	public partial class ArchipelagoSession : IArchipelagoSessionActions
	{
		/// <inheritdoc/>
		public void Say(string message) => Socket.SendPacket(new SayPacket { Text = message });

		/// <inheritdoc/>
		public void SetClientState(ArchipelagoClientState state) => Socket.SendPacket(new StatusUpdatePacket { Status = state });

		/// <inheritdoc/>
		public void SetGoalAchieved() => SetClientState(ArchipelagoClientState.ClientGoal);

#if !NET35
		/// <inheritdoc/>
		public Task SayAsync(string message) => Socket.SendPacketAsync(new SayPacket { Text = message });

		/// <inheritdoc/>
		public Task SetClientStateAsync(ArchipelagoClientState state) => Socket.SendPacketAsync(new StatusUpdatePacket { Status = state });

		/// <inheritdoc/>
		public Task SetGoalAchievedAsync() => SetClientStateAsync(ArchipelagoClientState.ClientGoal);
#endif
	}
}
