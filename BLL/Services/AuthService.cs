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
using LearnAndLeadBackend.BLL.DTOs;
using LearnAndLeadBackend.BLL.DTOs.User;
using LearnAndLeadBackend.BLL.Helpers;
using System.Security.Cryptography;
using LearnAndLeadBackend.BLL.DTOs.Auth;

namespace LearnAndLeadBackend.BLL.Services
{
    public interface IAuthService
    {
        public Task<Result<TokenResponse>> Login(DTOs.Auth.LoginRequest loginDto);
        public Task<Result<UserResponseDto>> RegisterStudent(RegisterStudentDto studentDto);
        public Task<Result<TokenResponse>> Refresh(DTOs.Auth.RefreshRequest refreshRequest);
        public Task<Result> Logout(LogoutRequest request);
        public Task<Result> LogoutAll(int userId);

    }


    public class AuthService: IAuthService
    {
        private readonly ElearningDbContext _dbContext;
        private readonly IConfiguration _config;
        private readonly IUserService _userService;
        public AuthService(ElearningDbContext db,IUserService userService, IConfiguration config)
        {
            _dbContext = db;
            _config = config;
            _userService = userService;
        }
        private string _generateJwtToken(int userId, string email, string role)
        {
            var claims = new[]
            {
            new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, email),
            new Claim(ClaimTypes.Role, role)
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
        public string GenerateRefreshToken()
        => Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

        public string HashToken(string token)
            => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));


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

            if (!user.IsActive)
                return Result<TokenResponse>.Fail(new Error(ErrorType.Forbidden, "this account is not active, contact admin"));

            var rawRefreshToken = GenerateRefreshToken();
            var tokenHash = HashToken(rawRefreshToken);


            _dbContext.RefreshTokens.Add(new RefreshToken
            {
                UserId = user.UserId,
                TokenHash = tokenHash,
                FamilyId = Guid.NewGuid(),
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddDays(7)
            }); 
            await _dbContext.SaveChangesAsync();


            var accessToken = _generateJwtToken(user.UserId, user.Email, ((UserRole)user.Role).ToString());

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

            return await _userService.AddUser(userDto);
        }
        public async Task<Result<TokenResponse>> Refresh(DTOs.Auth.RefreshRequest refreshRequest)
        {
            var hash = HashToken(refreshRequest.RefreshToken);

            var stored = await _dbContext.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash);
            if(stored is null)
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

            //save refresh token hash in db
            _dbContext.RefreshTokens.Add(new RefreshToken
            {
                UserId = stored.UserId,
                TokenHash = newHash,
                FamilyId =stored.FamilyId,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddDays(7)
            }); 
            await _dbContext.SaveChangesAsync();


            var accessToken = _generateJwtToken(user.UserId, user.Email, ((UserRole)user.Role).ToString());

            return Result<TokenResponse>.Ok(new TokenResponse { AccessToken = accessToken, RefreshToken = newRaw });


        }
        public async Task<Result> Logout(LogoutRequest request)
        {
            var hash = Convert.ToHexString(
        SHA256.HashData(Encoding.UTF8.GetBytes(request.RefreshToken)));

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
    }
}
