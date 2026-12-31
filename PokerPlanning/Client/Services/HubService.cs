namespace PokerPlanning.Client.Services
{
    public class HubService : IHubService
    {
        public delegate void UserUpdated(object sender, User user);
        public delegate void UsersUpdated(object sender, Dictionary<string, User> users);
        public delegate void RoomsUpdated(object sender, Dictionary<string, int> rooms);
        public delegate void ShowVotesUpdated(object sender);
        public delegate void ClearVotesUpdated(object sender);
        public delegate void UserIDUpdated(object sender, string id);
        public delegate void UserLogOut(object sender);

        public event Action? OnChange;
        public event UserUpdated? OnUserUpdated;
        public event UsersUpdated? OnUsersUpdated;
        public event RoomsUpdated? OnRoomsUpdated;
        public event ShowVotesUpdated? OnShowVotes;
        public event ClearVotesUpdated? OnClearVotes;
        public event UserIDUpdated? OnUserIDUpdated;
        public event UserLogOut? OnUserLogOut;

        private void UpdateUser() => OnUserUpdated?.Invoke(this, CurrentUser);
        private void UpdateUsers() => OnUsersUpdated?.Invoke(this, Users);
        private void UpdateRooms() => OnRoomsUpdated?.Invoke(this, Rooms);
        private void UpdateShowVotes() => OnShowVotes?.Invoke(this);
        private void UpdateClearVotes() => OnClearVotes?.Invoke(this);
        private void UpdateUserID() => OnUserIDUpdated?.Invoke(this, userId);
        private void UpdateUserLogout() => OnUserLogOut.Invoke(this);

        public User CurrentUser { get; set; } = new();
        public Dictionary<string, int> Rooms { get; private set; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, string> RoomCodes { get; private set; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, string[]> RoomVoteOptionsByName { get; private set; } = new(StringComparer.OrdinalIgnoreCase);

        const string LOCAL_STORAGE_NAME = "PokerPlanning.UserInfo";
        const string LOCAL_STORAGE_USER_ID = "PokerPlanning.UserId";
        private HubConnection? hubConnection;
        private NavigationManager NavigationManager;
        private ILocalStorageService localStorage;
        private string userName { get; set; } = string.Empty;
        private string userId = string.Empty;
        private Role role = Role.Observer;
        private Dictionary<string, User> Users = new Dictionary<string, User>();

        public HubService(NavigationManager navigationManager, ILocalStorageService localStorageService)
        {
            this.NavigationManager = navigationManager;
            this.localStorage = localStorageService;
        }

        public async Task Connect(string setName, Role setRole)
        {
            userName = setName;
            role = setRole;
            await Connect();
        }

        public async Task Connect()
        {
            userId = await localStorage.GetItemAsync<string>(LOCAL_STORAGE_USER_ID) ?? string.Empty;
            if (!Guid.TryParse(userId, out var parsedUserId))
            {
                userId = Guid.NewGuid().ToString("N");
                await localStorage.SetItemAsync(LOCAL_STORAGE_USER_ID, userId);
            }
            else
            {
                userId = parsedUserId.ToString("N");
            }

            hubConnection = new HubConnectionBuilder()
            .WithUrl(NavigationManager.ToAbsoluteUri(
                $"/pokerhub?username={Uri.EscapeDataString(userName)}&role={Uri.EscapeDataString(role.ToString())}&userId={userId}"))
            .WithAutomaticReconnect()
            .Build();

            CurrentUser = new User
            {
                ID = userId,
                Name = userName,
                Role = role
            };

            await localStorage.SetItemAsync(LOCAL_STORAGE_NAME, CurrentUser);

            hubConnection.On<string>("RecieveUserId", (connectionId) =>
            {
                userId = connectionId;
                CurrentUser.ID = connectionId;
                UpdateUserID();
                NotifyStateChanged();
            });

            hubConnection.On<Dictionary<string, User>>("RecieveUsers", (users) =>
            {
                Users = users;
                if (Users.TryGetValue(userId, out var currentUser))
                {
                    CurrentUser.Name = currentUser.Name;
                    CurrentUser.Role = currentUser.Role;
                    CurrentUser.Room = currentUser.Room;
                    CurrentUser.HasVoted = currentUser.HasVoted;
                    if (currentUser.Vote is not null || !currentUser.HasVoted)
                    {
                        CurrentUser.Vote = currentUser.Vote;
                    }
                }

                UpdateUsers();
                NotifyStateChanged();
            });

            hubConnection.On<string?>("ReceiveOwnVote", (vote) =>
            {
                CurrentUser.Vote = vote;
                CurrentUser.HasVoted = !string.IsNullOrWhiteSpace(vote);
                NotifyStateChanged();
            });


            hubConnection.On("ShowVotes", () =>
            {
                UpdateShowVotes();
                NotifyStateChanged();
            });

            hubConnection.On("ClearVotes", () =>
            {
                CurrentUser.Vote = null;
                CurrentUser.HasVoted = false;
                UpdateClearVotes();
                NotifyStateChanged();
            });

            hubConnection.On<Dictionary<string, int>>("RecieveRooms", (rooms) =>
            {
                Rooms = rooms;
                UpdateRooms();
                NotifyStateChanged();
            });

            hubConnection.On<string, string>("RecieveRoomCode", (room, code) =>
            {
                RoomCodes[room] = code;
                NotifyStateChanged();
            });

            hubConnection.On<string, string[]>("RecieveRoomVoteOptions", (room, options) =>
            {
                RoomVoteOptionsByName[room] = options;
                NotifyStateChanged();
            });

            try
            {
                await hubConnection.StartAsync();
            }
            catch (Exception ex)
            {
                Console.Write(ex.Message);
            }
        }

        public async Task SendVote(string vote)
        {
            if (hubConnection != null)
            {
                await hubConnection.SendAsync("SendVote", vote);
                CurrentUser.Vote = vote;
                CurrentUser.HasVoted = true;
                NotifyStateChanged();
            }
        }

        public async Task ClearVotes()
        {
            if (hubConnection != null)
            {
                await hubConnection.SendAsync("ClearVotes");
                NotifyStateChanged();
            }
        }

        public async Task ShowVotes()
        {
            if (hubConnection != null)
            {
                await hubConnection.SendAsync("ShowVotes");
                NotifyStateChanged();
            }
        }

        public async Task JoinRoom(string room)
        {
            if (hubConnection != null)
            {
                await hubConnection.SendAsync("JoinRoom", room);
                NotifyStateChanged();
            }
        }

        public async Task CreateRoom(CreateRoomRequest request)
        {
            if (hubConnection != null)
            {
                await hubConnection.InvokeAsync("CreateRoom", request);
                NotifyStateChanged();
            }
        }

        public async Task<bool> JoinRoomByCode(string code)
        {
            if (hubConnection == null)
            {
                return false;
            }

            var joined = await hubConnection.InvokeAsync<bool>("JoinRoomByCode", code);
            NotifyStateChanged();
            return joined;
        }

        public async Task UpdateUser(User user)
        {
            if (hubConnection != null)
            {
                await hubConnection.SendAsync("UpdateUser", user);
                CurrentUser.Name = user.Name;
                CurrentUser.Role = user.Role;
                await localStorage.SetItemAsync(LOCAL_STORAGE_NAME, CurrentUser);
                NotifyStateChanged();
            }
        }

        public async Task Logout()
        {
            if (hubConnection != null)
            {
                await localStorage.RemoveItemAsync(LOCAL_STORAGE_NAME);
                UpdateUserLogout();
                await hubConnection.SendAsync("Logout");
            }
        }

        public async Task Dispose()
        {
            if (hubConnection != null)
            {
                await hubConnection.DisposeAsync();
                NotifyStateChanged();
            }
        }

        public bool IsConnected => hubConnection?.State == HubConnectionState.Connected;

        private void NotifyStateChanged() => OnChange?.Invoke();
    }
}
