using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models.Entities;

namespace VetClinicSystem.Services;

public interface IMcpTokenService
{
    Task<string> GenerateAndStoreTokenAsync(string userId);
    Task<bool> RevokeTokenAsync(string userId);
    Task<(ApplicationUser User, IList<string> Roles)?> ValidateTokenAsync(string plainToken);
}

public class McpTokenService : IMcpTokenService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public McpTokenService(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<string> GenerateAndStoreTokenAsync(string userId)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId)
            ?? throw new InvalidOperationException("Kullanıcı bulunamadı.");

        var randomBytes = RandomNumberGenerator.GetBytes(32);
        var plainToken = "vet_" + Convert.ToHexString(randomBytes).ToLowerInvariant();
        user.McpApiKeyHash = ComputeSha256(plainToken);
        user.McpApiKeyCreatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return plainToken;
    }

    public async Task<bool> RevokeTokenAsync(string userId)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null) return false;

        user.McpApiKeyHash = null;
        user.McpApiKeyCreatedAt = null;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<(ApplicationUser User, IList<string> Roles)?> ValidateTokenAsync(string plainToken)
    {
        if (string.IsNullOrWhiteSpace(plainToken))
            return null;

        var hash = ComputeSha256(plainToken.Trim());
        var user = await _context.Users.FirstOrDefaultAsync(u => u.McpApiKeyHash == hash);
        if (user is null)
            return null;

        var roles = await _userManager.GetRolesAsync(user);
        return (user, roles);
    }

    public static string ComputeSha256(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
