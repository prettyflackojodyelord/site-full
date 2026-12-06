namespace Znanie.Data;

/// <summary>Учётная запись сотрудника, у которой есть доступ в админку.</summary>
public class StaffUser
{
    public int Id { get; set; }

    public string UserName { get; set; } = "";

    public string DisplayName { get; set; } = "";

    /// <summary>PBKDF2-хеш пароля, см. Services/StaffPasswordHasher.</summary>
    public string PasswordHash { get; set; } = "";

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
