using HospitalSystem.Models;

namespace HospitalSystem.Security;

/// <summary>The authenticated identity passed into services for authorization decisions.</summary>
public sealed record CurrentUser(int UserId, UserRole Role);
