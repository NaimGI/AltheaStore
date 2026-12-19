using System.ComponentModel.DataAnnotations;

namespace AltheaStore.Models;

public class AdminUser
{
    public int Id { get; set; }

    [Required, MaxLength(60)]
    public string Username { get; set; } = "";

    [Required, MaxLength(200)]
    public string PasswordHash { get; set; } = "";
}
