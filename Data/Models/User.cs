using System;
using System.Collections.Generic;

namespace LearnAndLeadBackend.Data.Models;

public partial class User
{
    public int UserId { get; set; }

    public string FirstName { get; set; } = null!;

    public string LastName { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string? Phone { get; set; }

    public string PasswordHash { get; set; } = null!;

    public byte Role { get; set; }

    public DateTime RegisteredAt { get; set; }

    public bool IsActive { get; set; }

    public string? RefreshToken { get; set; }
    public string? ProfilePicturePath { get; set; }
    public DateTime? EmailConfirmedAt { get; set; }

    public ICollection<UserToken> UserTokens { get; set; } = new List<UserToken>();

    public virtual ICollection<Course> Courses { get; set; } = new List<Course>();

    public virtual ICollection<Enrollement> Enrollements { get; set; } = new List<Enrollement>();
}
