namespace PokerPlanning.Client.Services.Interfaces
{
    public interface IHubService
    {
        User CurrentUser { get; set; }
        Dictionary<string, List<string>> Rooms { get; }
        Dictionary<string, string> RoomCodes { get; }
        bool IsConnected { get; }
        Dictionary<string, string[]> RoomVoteOptionsByName { get; }

        event Action? OnChange;
        event HubService.ClearVotesUpdated? OnClearVotes;
        event HubService.RoomsUpdated? OnRoomsUpdated;
        event HubService.ShowVotesUpdated? OnShowVotes;
        event HubService.UserIDUpdated? OnUserIDUpdated;
        event HubService.UserLogOut? OnUserLogOut;
        event HubService.UsersUpdated? OnUsersUpdated;
        event HubService.UserUpdated? OnUserUpdated;

        Task ClearVotes();
        Task Connect();
        Task Connect(string setName, Enums.Role setRole);
        Task CreateRoom(CreateRoomRequest request);
        Task Dispose();
        Task JoinRoom(string room);
        Task<bool> JoinRoomByCode(string code);
        Task Logout();
        Task SendVote(string vote);
        Task ShowVotes();
        Task UpdateUser(User user);
    }
}