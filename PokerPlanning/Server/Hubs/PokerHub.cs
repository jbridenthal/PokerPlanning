using Microsoft.AspNetCore.SignalR;
using PokerPlanning.Shared;
using System.Security.Cryptography;
using static PokerPlanning.Shared.Enums;

namespace PokerPlanning.Server.Hubs
{
    public class PokerHub : Hub
    {
        private static readonly Dictionary<string, User> Users = new();
        private static readonly Dictionary<string, List<string>> Rooms = new();
        private static readonly Dictionary<string, HashSet<string>> ConnectionsByUser = new();
        private static readonly Dictionary<string, string> UserByConnection = new();
        private static readonly object UserStateLock = new();
        private static readonly Dictionary<string, string> RoomCodesByName = new(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, string> RoomNamesByCode = new(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, string[]> RoomVoteOptionsByName = new(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<string> RoomsWithRevealedVotes = new(StringComparer.OrdinalIgnoreCase);
        private static readonly object RoomCodeLock = new();
        const string ROOM_LOBBY = "Lobby";
        public override async Task OnConnectedAsync()
        {
            var request = Context.GetHttpContext()?.Request;

            string? username = request != null ? request.Query["username"] : string.Empty;
            string? role = request != null ? request.Query["role"] : Role.Observer.ToString();
            string requestedUserId = request?.Query["userId"].ToString() ?? string.Empty;
            string userId = Guid.TryParse(requestedUserId, out var parsedUserId)
                ? parsedUserId.ToString("N")
                : Guid.NewGuid().ToString("N");
            var userRole = Enum.TryParse<Role>(role, true, out var parsedRole) ? parsedRole : Role.Observer;
            string room;

            lock (UserStateLock)
            {
                if (!Users.TryGetValue(userId, out var user))
                {
                    user = new User { ID = userId, Name = username, Role = userRole };
                    Users.Add(userId, user);
                }
                else
                {
                    user.Name = username;
                    user.Role = userRole;
                }

                if (!ConnectionsByUser.TryGetValue(userId, out var connections))
                {
                    connections = new HashSet<string>(StringComparer.Ordinal);
                    ConnectionsByUser.Add(userId, connections);
                }

                connections.Add(Context.ConnectionId);
                UserByConnection.Add(Context.ConnectionId, userId);
                room = user.Room ?? ROOM_LOBBY;
                user.Room = room;
                AddUserToRoom(userId, room);
                if (!string.Equals(room, ROOM_LOBBY, StringComparison.OrdinalIgnoreCase))
                {
                    RoomVoteOptionsByName.TryAdd(room, EstimationDecks.GetDefaultVoteOptions());
                }
            }

            if (!string.Equals(room, ROOM_LOBBY, StringComparison.OrdinalIgnoreCase))
            {
                GetOrCreateRoomCode(room);
            }

            await Groups.AddToGroupAsync(Context.ConnectionId, room);
            await SendUserId();
            await SendOwnVoteToUser(userId);
            await SendRoomUsers(room);
            await SendRoomMetadata(room);
            await SendRevealState(room);
            await SendRooms();
            await base.OnConnectedAsync();
        }

        public Task ThrowException()
        {
            throw new HubException("This error will be sent to the client!");
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var room = RemoveConnection(Context.ConnectionId);
            if (room != null)
            {
                await SendRoomUsers(room);
                await SendRooms();
            }

            await base.OnDisconnectedAsync(exception);
        }

        private async Task SendRoomUsers(string room)
        {
            Dictionary<string, User> users;
            lock (UserStateLock)
            {
                var revealVotes = RoomsWithRevealedVotes.Contains(room);
                users = Users
                    .Where(entry => string.Equals(entry.Value.Room, room, StringComparison.OrdinalIgnoreCase))
                    .ToDictionary(
                        entry => entry.Key,
                        entry => new User
                        {
                            ID = entry.Value.ID,
                            Name = entry.Value.Name,
                            Role = entry.Value.Role,
                            Vote = revealVotes ? entry.Value.Vote : null,
                            HasVoted = !string.IsNullOrWhiteSpace(entry.Value.Vote),
                            Room = entry.Value.Room
                        });
            }

            await Clients.Group(room).SendAsync("RecieveUsers", users);
        }

        private async Task SendRoomMetadata(string room)
        {
            if (string.Equals(room, ROOM_LOBBY, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var roomCode = GetOrCreateRoomCode(room);
            string[]? voteOptions;
            lock (UserStateLock)
            {
                RoomVoteOptionsByName.TryGetValue(room, out voteOptions);
                voteOptions = voteOptions?.ToArray();
            }

            if (voteOptions == null)
            {
                throw new HubException("The room sizing options are unavailable.");
            }

            await Clients.Group(room).SendAsync("RecieveRoomCode", room, roomCode);
            await Clients.Group(room).SendAsync("RecieveRoomVoteOptions", room, voteOptions);
        }

        private async Task SendRevealState(string room)
        {
            bool votesRevealed;
            lock (UserStateLock)
            {
                votesRevealed = RoomsWithRevealedVotes.Contains(room);
            }

            if (votesRevealed)
            {
                await Clients.Group(room).SendAsync("ShowVotes");
            }
        }

        private async Task SendOwnVoteToUser(string userId)
        {
            string? vote;
            string[] connections;
            lock (UserStateLock)
            {
                vote = Users.TryGetValue(userId, out var user) ? user.Vote : null;
                connections = ConnectionsByUser.TryGetValue(userId, out var userConnections)
                    ? userConnections.ToArray()
                    : Array.Empty<string>();
            }

            await Task.WhenAll(connections.Select(connection =>
                Clients.Client(connection).SendAsync("ReceiveOwnVote", vote)));
        }

        private async Task SendRooms()
        {
            Dictionary<string, int> rooms;
            lock (UserStateLock)
            {
                rooms = Rooms.ToDictionary(entry => entry.Key, entry => entry.Value.Count);
            }

            await Clients.All.SendAsync("RecieveRooms", rooms);
        }

        public async Task SendVote(string vote)
        {
            string? userId;
            string room;
            lock (UserStateLock)
            {
                if (!TryGetCurrentUser(out var user) ||
                    !UserByConnection.TryGetValue(Context.ConnectionId, out userId) ||
                    userId is null)
                {
                    return;
                }

                user.Vote = vote;
                room = user.Room ?? ROOM_LOBBY;
            }

            await SendOwnVoteToUser(userId);
            await SendRoomUsers(room);
        }

        public async Task ShowVotes()
        {
            string room;
            lock (UserStateLock)
            {
                if (!TryGetCurrentUser(out var user))
                {
                    throw new HubException("You must be connected to a planning room to reveal votes.");
                }

                room = RequireVoteControlRoom(user);
                RoomsWithRevealedVotes.Add(room);
            }

            await SendRoomUsers(room);
            await Clients.Group(room).SendAsync("ShowVotes");
        }

        public async Task ClearVotes()
        {
            string room;
            lock (UserStateLock)
            {
                if (!TryGetCurrentUser(out var user))
                {
                    throw new HubException("You must be connected to a planning room to reset votes.");
                }

                room = RequireVoteControlRoom(user);
                RoomsWithRevealedVotes.Remove(room);
                foreach (var roomUser in Users.Values.Where(roomUser =>
                             string.Equals(roomUser.Room, room, StringComparison.OrdinalIgnoreCase)))
                {
                    roomUser.Vote = null;
                    roomUser.HasVoted = false;
                }
            }

            await SendRoomUsers(room);
            await Clients.Group(room).SendAsync("ClearVotes");
        }

        public async Task SendUserId()
        {
            string? userId;
            lock (UserStateLock)
            {
                UserByConnection.TryGetValue(Context.ConnectionId, out userId);
            }

            if (userId != null)
            {
                await Clients.Caller.SendAsync("RecieveUserId", userId);
            }
        }

        public async Task JoinRoom(string room)
        {
            if (string.IsNullOrWhiteSpace(room))
            {
                return;
            }

            string? oldRoom;
            string? userId;
            string[] connections;
            lock (UserStateLock)
            {
                if (!TryGetCurrentUser(out var user) ||
                    !UserByConnection.TryGetValue(Context.ConnectionId, out userId) ||
                    userId is null ||
                    !ConnectionsByUser.TryGetValue(userId, out var userConnections))
                {
                    return;
                }

                oldRoom = user.Room;
                if (!string.Equals(oldRoom, room, StringComparison.Ordinal))
                {
                    if (oldRoom != null)
                    {
                        RemoveUserFromRoom(userId, oldRoom);
                    }

                    user.Room = room;
                    user.Vote = null;
                    user.HasVoted = false;
                    AddUserToRoom(userId, room);
                }
                else
                {
                    AddUserToRoom(userId, room);
                }

                if (!string.Equals(room, ROOM_LOBBY, StringComparison.OrdinalIgnoreCase))
                {
                    RoomVoteOptionsByName.TryAdd(room, EstimationDecks.GetDefaultVoteOptions());
                }

                connections = userConnections.ToArray();
            }

            if (!string.Equals(room, ROOM_LOBBY, StringComparison.OrdinalIgnoreCase))
            {
                GetOrCreateRoomCode(room);
            }

            foreach (var connection in connections)
            {
                if (oldRoom != null && !string.Equals(oldRoom, room, StringComparison.Ordinal))
                {
                    await Groups.RemoveFromGroupAsync(connection, oldRoom);
                }

                await Groups.AddToGroupAsync(connection, room);
            }

            if (oldRoom != null && !string.Equals(oldRoom, room, StringComparison.Ordinal))
            {
                await SendRoomUsers(oldRoom);
            }

            await SendRoomUsers(room);
            await SendOwnVoteToUser(userId);
            await SendRoomMetadata(room);
            await SendRevealState(room);
            await SendRooms();
        }

        public async Task<bool> JoinRoomByCode(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                return false;
            }

            string? roomName;
            lock (RoomCodeLock)
            {
                RoomNamesByCode.TryGetValue(code.Trim(), out roomName);
            }

            if (roomName == null)
            {
                return false;
            }

            await JoinRoom(roomName);
            return true;
        }

        public async Task CreateRoom(CreateRoomRequest request)
        {
            if (request is null)
            {
                throw new HubException("A room name and sizing scale are required.");
            }

            var roomName = request.RoomName?.Trim();
            if (string.IsNullOrWhiteSpace(roomName) || roomName.Length > 48)
            {
                throw new HubException("Enter a room name of 1 to 48 characters.");
            }

            if (!EstimationDecks.TryGetVoteOptions(request.Deck, request.CustomSizes, out var voteOptions))
            {
                throw new HubException("Select a valid sizing scale and enter valid custom sizes.");
            }

            lock (UserStateLock)
            {
                if (!TryGetCurrentUser(out _))
                {
                    throw new HubException("Connect before creating a planning room.");
                }

                RoomVoteOptionsByName.TryAdd(roomName, voteOptions);
            }

            await JoinRoom(roomName);
        }

        private static string GetOrCreateRoomCode(string roomName)
        {
            lock (RoomCodeLock)
            {
                if (RoomCodesByName.TryGetValue(roomName, out var existingCode))
                {
                    return existingCode;
                }

                string code;
                do
                {
                    code = Convert.ToHexString(RandomNumberGenerator.GetBytes(8));
                }
                while (RoomNamesByCode.ContainsKey(code));

                RoomCodesByName.Add(roomName, code);
                RoomNamesByCode.Add(code, roomName);
                return code;
            }
        }

        public async Task ChangeName(string name)
        {
            string? room = null;
            lock (UserStateLock)
            {
                if (TryGetCurrentUser(out var user))
                {
                    user.Name = name;
                    room = user.Room;
                }
            }

            if (room != null)
            {
                await SendRoomUsers(room);
            }
        }

        public async Task UpdateUser(User user)
        {
            string? room = null;
            lock (UserStateLock)
            {
                if (TryGetCurrentUser(out var currentUser))
                {
                    currentUser.Name = user.Name;
                    currentUser.Role = user.Role;
                    room = currentUser.Room;
                }
            }

            if (room != null)
            {
                await SendRoomUsers(room);
            }
        }

        public async Task Logout()
        {
            var room = RemoveConnection(Context.ConnectionId);
            if (room != null)
            {
                await SendRoomUsers(room);
                await SendRooms();
            }

            Context.Abort();
        }

        private bool TryGetCurrentUser(out User user)
        {
            if (UserByConnection.TryGetValue(Context.ConnectionId, out var userId) &&
                Users.TryGetValue(userId, out var currentUser))
            {
                user = currentUser;
                return true;
            }

            user = null!;
            return false;
        }

        private static string RequireVoteControlRoom(User user)
        {
            if (string.IsNullOrWhiteSpace(user.Room) ||
                string.Equals(user.Room, ROOM_LOBBY, StringComparison.OrdinalIgnoreCase))
            {
                throw new HubException("Join a planning room before controlling votes.");
            }

            var moderatorPresent = Users.Values.Any(
                roomUser => roomUser.Room == user.Room && roomUser.Role == Role.Moderator);
            if (moderatorPresent && user.Role != Role.Moderator)
            {
                throw new HubException("Only the room moderator can reveal or reset votes while a moderator is present.");
            }

            return user.Room;
        }

        private static void AddUserToRoom(string userId, string room)
        {
            if (!Rooms.TryGetValue(room, out var users))
            {
                users = new List<string>();
                Rooms.Add(room, users);
            }

            if (!users.Contains(userId, StringComparer.Ordinal))
            {
                users.Add(userId);
            }
        }

        private static void RemoveUserFromRoom(string userId, string room)
        {
            if (!Rooms.TryGetValue(room, out var users))
            {
                return;
            }

            users.Remove(userId);
            if (users.Count == 0)
            {
                Rooms.Remove(room);
            }
        }

        private static string? RemoveConnection(string connectionId)
        {
            lock (UserStateLock)
            {
                if (!UserByConnection.Remove(connectionId, out var userId) ||
                    !ConnectionsByUser.TryGetValue(userId, out var connections))
                {
                    return null;
                }

                connections.Remove(connectionId);
                if (connections.Count > 0)
                {
                    return null;
                }

                ConnectionsByUser.Remove(userId);
                if (Users.Remove(userId, out var user) && user.Room != null)
                {
                    RemoveUserFromRoom(userId, user.Room);
                    return user.Room;
                }

                return null;
            }
        }
    }
}
