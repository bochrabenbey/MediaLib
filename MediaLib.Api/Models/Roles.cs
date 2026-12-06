namespace MediaLib.Api.Models;

public static class Roles
{
    public const string Membre = "Membre";
    public const string Bibliothecaire = "Bibliothecaire";
    public const string Admin = "Admin";

    public static readonly string[] Tous = [Membre, Bibliothecaire, Admin];
}
