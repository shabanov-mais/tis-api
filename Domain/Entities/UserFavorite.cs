namespace TaskApi.Domain.Entities;

public class UserFavorite
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OwnerUserId { get; set; }
    public AppUser OwnerUser { get; set; } = null!;
    public Guid FavoriteUserId { get; set; }
    public AppUser FavoriteUser { get; set; } = null!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
