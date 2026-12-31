using LearnAndLeadBackend.Data.Models;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.EntityFrameworkCore;
using static LearnAndLeadBackend.BLL.Services.UserService;
using Humanizer;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using LearnAndLeadBackend.Data;
using LearnAndLeadBackend.BLL.DTOs.User;
using LearnAndLeadBackend.BLL.Helpers;
using System.Security.Cryptography;
using LearnAndLeadBackend.BLL.DTOs.Auth;
using System.Net.Mail;
using NuGet.Common;

namespace LearnAndLeadBackend.BLL.Services
{
	public interface IAuthService
	{
		public Task<Result<TokenResponse>> Login(DTOs.Auth.LoginRequest loginDto);
		public Task<Result<UserResponseDto>> RegisterStudent(RegisterStudentDto studentDto);
		public Task<Result<TokenResponse>> Refresh(DTOs.Auth.RefreshRequest refreshRequest);
		public Task<Result> Logout(LogoutRequest request);
		public Task<Result> LogoutAll(int userId);
        public Task<Result> LogoutOtherDevices(int userId, Guid familyId);
        public Task<Result<UserResponseDto>> GetCurrentUser(int userId);
        public Task<Result> ChangePassword(int userId, Guid familyId, ChangePasswordRequest request);
		public Task ResendVerification(ResendVerificationRequest request);
		public Task<Result> ConfirmEmail(ConfirmEmailRequest request);
    }


	public class AuthService : IAuthService
	{
		private readonly ElearningDbContext _dbContext;
		private readonly IConfiguration _config;
		private readonly IUserService _userService;
		private readonly IEmailService _emailService;
		public AuthService(ElearningDbContext db, IUserService userService, IConfiguration config,IEmailService emailService)
		{
			_dbContext = db;
			_config = config;
			_userService = userService;
			_emailService = emailService;
		}
		private string _generateJwtToken(int userId, string email, string role, Guid familyId)
		{
			var claims = new[]
			{
			new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
			new Claim(JwtRegisteredClaimNames.Email, email),
			new Claim(ClaimTypes.Role, role),
			new Claim("familyId", familyId.ToString())

		};
			var key = _config["Jwt:Key"];
			if (string.IsNullOrWhiteSpace(key))
				throw new InvalidOperationException("Jwt:Key is not configured.");

			//later when i learn how to handle secrets, i will handle this
			var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
			var creds = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

			var token = new JwtSecurityToken(
				issuer: "LearnAndLeadBackend",
				audience: "LearnAndLeadUsers",
				claims: claims,
				expires: DateTime.UtcNow.AddMinutes(30),
				signingCredentials: creds);

			return new JwtSecurityTokenHandler().WriteToken(token);
		}
		private string GenerateRefreshToken()
		=> Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

		private string HashToken(string token)
			=> Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
		private async Task RevokeOtherSessionsAsync(int userId, Guid familyId)
		{
			var tokens = await _dbContext.RefreshTokens
				.Where(t => t.UserId == userId
						 && t.RevokedAt == null
						 && t.FamilyId != familyId)
				.ToListAsync();

			foreach (var token in tokens)
				token.RevokedAt = DateTime.UtcNow;
		}
		private async Task SendVerificationEmail(int userId,string email)
		{
			//disable old tokens
            var old = await _dbContext.UserTokens.Where(t => t.UserId == userId && t.UsedAt == null).ToListAsync();
            old.ForEach(t => t.UsedAt = DateTime.UtcNow);

			//generate token and save its hash in db
            var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            _dbContext.UserTokens.Add(new UserToken
            {
                UserId = userId,
                TokenHash = HashToken(token),
                ExpiresAt = DateTime.UtcNow.AddHours(24)
            });
            await _dbContext.SaveChangesAsync();

            var body = $"<p>Your email confirmation token:</p><p><b>{token}</b></p>";
            await _emailService.SendAsync(email, "Confirm your email", body);

        }

		//the work factor is for slow hashing
		private static readonly string DummyHash = BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString("N"), workFactor: 11);
		public async Task<Result<TokenResponse>> Login(DTOs.Auth.LoginRequest loginDto)
		{
			var email = loginDto.Email.Trim().ToLowerInvariant();
			var user = await _dbContext.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == email);


			var hash = user?.PasswordHash ?? DummyHash;
			var isValid = BCrypt.Net.BCrypt.Verify(loginDto.Password, hash);

			if (user is null || !isValid)
				return Result<TokenResponse>.Fail(new Error(ErrorType.Unauthorized, "Wrong Credentials!"));
			if (user.EmailConfirmedAt is null)
                return Result<TokenResponse>.Fail(new Error(ErrorType.Forbidden, "Email not confirmed"));
            if (!user.IsActive)
				return Result<TokenResponse>.Fail(new Error(ErrorType.Forbidden, "this account is not active, contact admin"));

			var rawRefreshToken = GenerateRefreshToken();
			var tokenHash = HashToken(rawRefreshToken);

			//familyId is to identify the session
			var refreshToken = new RefreshToken
			{
				UserId = user.UserId,
				TokenHash = tokenHash,
				FamilyId = Guid.NewGuid(),
				CreatedAt = DateTime.UtcNow,
				ExpiresAt = DateTime.UtcNow.AddDays(7)
			};
			_dbContext.RefreshTokens.Add(refreshToken);
			await _dbContext.SaveChangesAsync();


			var accessToken = _generateJwtToken(user.UserId, user.Email, ((UserRole)user.Role).ToString(), refreshToken.FamilyId);

			return Result<TokenResponse>.Ok(new TokenResponse { AccessToken = accessToken, RefreshToken = rawRefreshToken });
		}
		public async Task<Result<UserResponseDto>> RegisterStudent(RegisterStudentDto studentDto)
		{
			AddUserDto userDto = new AddUserDto()
			{
				FirstName = studentDto.FirstName,
				LastName = studentDto.LastName,
				Email = studentDto.Email,
				Phone = studentDto.Phone,
				Password = studentDto.Password,
				Role = (int)UserRole.Student
			};

			var result=await _userService.AddUser(userDto);

			if (result.Success)
				await SendVerificationEmail(result.Data.UserId, result.Data.Email);

			return result;
		}
		public async Task ResendVerification(ResendVerificationRequest request)
		{
			var user=await _dbContext.Users.FirstOrDefaultAsync(u=>u.Email== request.Email);

            if (user is not null && user.EmailConfirmedAt is null)
                await SendVerificationEmail(user.UserId, user.Email);
        }
		public async Task<Result<TokenResponse>> Refresh(DTOs.Auth.RefreshRequest refreshRequest)
		{
			var hash = HashToken(refreshRequest.RefreshToken);

			var stored = await _dbContext.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash);
			if (stored is null)
			{
				return Result<TokenResponse>.Fail(new Error(ErrorType.Unauthorized, "Unauthorized access"));
			}

			// Reuse detected: this token was already revoked
			if (stored.RevokedAt is not null)
			{
				var family = await _dbContext.RefreshTokens
					.Where(t => t.FamilyId == stored.FamilyId && t.RevokedAt == null)
					.ToListAsync();

				foreach (var t in family)
					t.RevokedAt = DateTime.UtcNow;

				await _dbContext.SaveChangesAsync();
				return Result<TokenResponse>.Fail(new Error(ErrorType.Unauthorized, "Unauthorized access"));
			}

			if (stored.ExpiresAt < DateTime.UtcNow)
				return Result<TokenResponse>.Fail(new Error(ErrorType.Unauthorized, "Unauthorized access"));

			//check whether the user does exist or is still active to get a new refresh token 
			var user = await _dbContext.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserId == stored.UserId);

			if (user is null)
			{
				stored.RevokedAt = DateTime.UtcNow;
				await _dbContext.SaveChangesAsync();
				return Result<TokenResponse>.Fail(new Error(ErrorType.Unauthorized, "Unauthorized access"));
			}

			if (!user.IsActive)
			{
				stored.RevokedAt = DateTime.UtcNow;
				await _dbContext.SaveChangesAsync();
				return Result<TokenResponse>.Fail(new Error(ErrorType.Forbidden, "this account is not active, contact admin"));
			}

			// Rotate: revoke the old token, issue a new one in the SAME family
			stored.RevokedAt = DateTime.UtcNow;
			var newRaw = GenerateRefreshToken();
			var newHash = HashToken(newRaw);

			var refreshToken = new RefreshToken
			{
				UserId = stored.UserId,
				TokenHash = newHash,
				FamilyId = stored.FamilyId,
				CreatedAt = DateTime.UtcNow,
				ExpiresAt = DateTime.UtcNow.AddDays(7)
			};
			_dbContext.RefreshTokens.Add(refreshToken);
			await _dbContext.SaveChangesAsync();


			var accessToken = _generateJwtToken(user.UserId, user.Email, ((UserRole)user.Role).ToString(), refreshToken.FamilyId);

			return Result<TokenResponse>.Ok(new TokenResponse { AccessToken = accessToken, RefreshToken = newRaw });


		}
		public async Task<Result> Logout(LogoutRequest request)
		{
			var hash = HashToken(request.RefreshToken);

			await _dbContext.RefreshTokens
				.Where(t => t.TokenHash == hash && t.RevokedAt == null)
				.ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, DateTime.UtcNow));

			return Result.Ok();
		}
		public async Task<Result> LogoutAll(int userId)
		{
			await _dbContext.RefreshTokens
				.Where(t => t.UserId == userId && t.RevokedAt == null)
				.ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, DateTime.UtcNow));

			return Result.Ok();
		}
		public async Task<Result> LogoutOtherDevices(int userId, Guid familyId)
		{
			await RevokeOtherSessionsAsync(userId, familyId);
			await _dbContext.SaveChangesAsync();
			return Result.Ok();
		}
		public async Task<Result<UserResponseDto>> GetCurrentUser(int userId)
					  => await _userService.GetUserByID(userId);
		public async Task<Result> ChangePassword(int userId, Guid familyId, ChangePasswordRequest request)
		{
			var user = await _dbContext.Users.FindAsync(userId);
			if (user is null)
				return Result.Fail(new Error(ErrorType.NotFound, "User not found"));

			if (!BCrypt.Net.BCrypt.Verify(request.currentPassword, user.PasswordHash))
				return Result.Fail(new Error(ErrorType.Validation, "Current password is incorrect"));

			user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.newPassword);

			//loging out all devices after successful password change, except the current session
			await RevokeOtherSessionsAsync(userId, familyId);

			await _dbContext.SaveChangesAsync();

			return Result.Ok();
		}
		public async Task<Result> ConfirmEmail(ConfirmEmailRequest request)
		{
            var hash = HashToken(request.Token.Trim());  
            var now = DateTime.UtcNow;

            var stored = await _dbContext.UserTokens
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.TokenHash == hash
                                       && t.UsedAt == null
                                       && t.ExpiresAt > now);

            if (stored is null)
                return Result.Fail(new Error(ErrorType.Validation,"Invalid or expired token."));

            stored.UsedAt = now;
            stored.User.EmailConfirmedAt = now;
            await _dbContext.SaveChangesAsync();

            return Result.Ok();
        }
	}
}
