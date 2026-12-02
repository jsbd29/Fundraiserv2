namespace Fundraiser.Models;

public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public ICollection<Campaign> Campaigns { get; set; } = [];

    // Stored lowercased + trimmed so "Bob@Mail.com" and "bob@mail.com" are the same account.
    public required string Email { get; set; }

    // Display nickname, exactly as the user typed it (e.g. "CoolGuy").
    // This is what we show back in responses and in the JWT.
    public required string Nickname { get; set; }

    // Lowercased copy of Nickname (e.g. "coolguy"), used ONLY for lookups and uniqueness.
    // Keeping both means "CoolGuy" and "coolguy" can't both register,
    // but the user still sees their nickname with the capitals they chose.
    public required string NormalizedNickname { get; set; }

    // Never the plain password: a salted PBKDF2 hash produced by IPasswordHasher<User>.
    public required string PasswordHash { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<Donation> Donations { get; set; } = [];
}
