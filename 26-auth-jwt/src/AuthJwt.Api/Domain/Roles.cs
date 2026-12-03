namespace AuthJwt.Api.Domain;

// Nombres de los roles en un solo lugar. Son const para poder usarlos en [Authorize(Roles = Roles.Admin)].
// OJO: el texto tiene que ser idéntico al claim "role" del token (distingue mayúsculas: "admin" no es "Admin").
public static class Roles
{
    public const string Admin = "Admin";
    public const string Usuario = "Usuario";
}
