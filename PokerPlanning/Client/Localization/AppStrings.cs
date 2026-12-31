using static PokerPlanning.Shared.Enums;

namespace PokerPlanning.Client;

public sealed class AppStrings
{
    public static string RoleKey(Role role) =>
        role == Role.Dev ? "Developer" : role.ToString();
}
