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
            }); ;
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

        //Refresh
        //logout
        //logout of all devices
    }
}
