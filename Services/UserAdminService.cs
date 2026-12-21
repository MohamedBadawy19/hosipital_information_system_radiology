using HospitalSystem.Data;
using HospitalSystem.Models;
using HospitalSystem.Models.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HospitalSystem.Services;

public class UserAdminService(AppDbContext context, IAuditService audit) : IUserAdminService
{
    private readonly PasswordHasher<User> _hasher = new();

    public async Task<UserListViewModel> GetUsersAsync(string? search, UserRole? role, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = context.Users.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(u => u.FullName.ToLower().Contains(term) || u.Email.Contains(term));
        }

        if (role.HasValue)
            query = query.Where(u => u.RoleId == role.Value);

        var total = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(total / (double)pageSize);
        if (totalPages > 0 && page > totalPages)
            page = totalPages;

        var users = await query
            .OrderBy(u => u.FullName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new UserRowViewModel
            {
                UserId = u.UserId,
                FullName = u.FullName,
                Email = u.Email,
                Role = u.RoleId,
                IsActive = u.IsActive,
                CreatedAt = u.CreatedAt
            })
            .ToListAsync();

        return new UserListViewModel
        {
            Users = users,
            Search = search,
            Role = role,
            CurrentPage = page,
            TotalPages = totalPages,
            PageSize = pageSize
        };
    }

    public async Task<AccountResult> SetActiveAsync(int userId, bool isActive, int actingUserId)
    {
        var user = await context.Users.FirstOrDefaultAsync(u => u.UserId == userId);
        if (user == null)
            return AccountResult.Fail("User not found.");

        if (user.IsActive == isActive)
            return AccountResult.Ok();

        if (!isActive)
        {
            if (userId == actingUserId)
                return AccountResult.Fail("You cannot deactivate your own account.");

            if (user.RoleId == UserRole.Admin)
            {
                var otherActiveAdmins = await context.Users.CountAsync(u =>
                    u.RoleId == UserRole.Admin && u.IsActive && u.UserId != userId);
                if (otherActiveAdmins == 0)
                    return AccountResult.Fail("You cannot deactivate the last active administrator.");
            }
        }

        user.IsActive = isActive;
        await context.SaveChangesAsync();
        await audit.RecordAsync(actingUserId, isActive ? "activated" : "deactivated", "user", userId);
        return AccountResult.Ok();
    }

    public async Task<AccountResult> CreateInternalUserAsync(CreateUserViewModel model, int actingUserId)
    {
        if (model.Role == UserRole.Patient)
            return AccountResult.Fail("Patient accounts are created through public registration.");

        if (!Enum.IsDefined(model.Role))
            return AccountResult.Fail("The selected role is not valid.");

        var email = model.Email.Trim().ToLowerInvariant();
        if (await context.Users.AnyAsync(u => u.Email == email))
            return AccountResult.Fail("An account with this email address already exists.");

        var user = new User
        {
            RoleId = model.Role,
            FullName = model.FullName.Trim(),
            Email = email,
            IsActive = true
        };
        user.PasswordHash = _hasher.HashPassword(user, model.Password);

        context.Users.Add(user);

        await using var transaction = await context.Database.BeginTransactionAsync();
        try
        {
            await context.SaveChangesAsync();
            if (user.RoleId == UserRole.Doctor)
            {
                context.Doctors.Add(new Doctor { UserId = user.UserId, Specialty = "Radiology" });
                await context.SaveChangesAsync();
            }
            await transaction.CommitAsync();
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();
            context.Entry(user).State = EntityState.Detached;
            return AccountResult.Fail("An account with this email address already exists.");
        }

        await audit.RecordAsync(actingUserId, "created", "user", user.UserId, user.RoleId.ToString());
        return AccountResult.Ok();
    }
}
