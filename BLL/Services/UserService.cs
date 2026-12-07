using LearnAndLeadBackend.BLL.DTOs.User;
using LearnAndLeadBackend.BLL.Helpers;
using LearnAndLeadBackend.Data;
using LearnAndLeadBackend.Data.Models;
using LearnAndLeadBackend.BLL.DTOs.Course;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using LearnAndLeadBackend.BLL.Extensions;
namespace LearnAndLeadBackend.BLL.Services
{
    public interface IUserService
    {
        public Task<Result<UserResponseDto>> AddUser(AddUserDto userDto);
        public Task<Result<UserResponseDto>> GetUserByID(int id);
        public Task<Result<PagedResult<UserResponseDto>>> GetAllUsers(UserFilterDto filter);
        public Task<Result<UserResponseDto>> UpdateUser(int userId, UpdateUserDto userDto);
        public Task<Result> DeactivateUser(int userId);
        public Task<Result> ActivateUser(int userId);
        public Task<Result<string?>> UploadProfilePicture(int userId, string PictureUrl);
        public Task<Result<string?>> RemoveProfilePicture(int userId);
    }
    public enum UserRole { Admin = 1, Instructor = 2, Student = 3 };
    public class UserService : IUserService
    {
        private ElearningDbContext _dbContext;
        public UserService(ElearningDbContext db)
        {
            _dbContext = db;
        }

        public static readonly Expression<Func<User, UserResponseDto>> ToDto = u => new UserResponseDto
        {
            UserId = u.UserId,
            FirstName = u.FirstName,
            LastName = u.LastName,
            Email = u.Email,
            Phone = u.Phone,
            Role = ((UserRole)u.Role).ToString(),
            RegisteredAt = u.RegisteredAt,
            IsActive = u.IsActive,
            ProfilePictureUrl = u.ProfilePicturePath == null ? null : "/Uploads/" + u.ProfilePicturePath
        };
        public static readonly Func<User, UserResponseDto> ToDtoFunc = ToDto.Compile();
        public async Task<Result<UserResponseDto>> AddUser(AddUserDto userDto)
        {
            if (!Enum.IsDefined(typeof(UserRole), (int)userDto.Role))
                return Result<UserResponseDto>.Fail(new Error(ErrorType.Validation, "Invalid role"));

            var email = userDto.Email.Trim().ToLowerInvariant();
            userDto.FirstName = userDto.FirstName.ToTitleCase();
            userDto.LastName = userDto.LastName.ToTitleCase();

            //this will handle the common case when there is no race condition
            if (await _dbContext.Users.AnyAsync(u => u.Email == email))
            {
                return Result<UserResponseDto>.Fail(new Error(ErrorType.Conflict,
                    "the given email is already registered, try another one"));
            }

            string passwordHash = BCrypt.Net.BCrypt.HashPassword(userDto.Password);

            var user = new User
            {
                FirstName = userDto.FirstName,
                LastName = userDto.LastName,
                Email = email,
                Phone = userDto.Phone,
                PasswordHash = passwordHash,
                Role = userDto.Role,
                IsActive = true,
                RegisteredAt = DateTime.UtcNow
            };

            try
            {
                //The EF Core docs say this directly:
                //use Add unless you’re using a value generator that requires async access.
                //Using Add is also what you’d naturally write for Update and Remove,
                //which only have sync versions.
                _dbContext.Users.Add(user);
                await _dbContext.SaveChangesAsync();
                return Result<UserResponseDto>.Ok(ToDtoFunc(user));
            }
            //2601: unique index violation
            //2627: unique constraint violation
            //this will handle the rare case of registering with the same email at the same time
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
            {
                // unique index violation: another request registered this email first
                return Result<UserResponseDto>.Fail(new Error(ErrorType.Conflict,
                    "the given email is already registered, try another one"));
            }

        }

        public async Task<Result<UserResponseDto>> GetUserByID(int id)
        {
            var userDto = await _dbContext.Users.Where(u => u.UserId == id).Select(ToDto).FirstOrDefaultAsync();

            return userDto is null ?
             Result<UserResponseDto>.Fail(new Error(ErrorType.NotFound, $"User with Id[{id}] was not found!"))
           : Result<UserResponseDto>.Ok(userDto);
        }


        // search filters on Email/Name
        public async Task<Result<PagedResult<UserResponseDto>>> GetAllUsers(UserFilterDto filter)
        {

            // 1) filtering
            var query = _dbContext.Users.AsQueryable();
            if (filter != null)
            {
                if (!string.IsNullOrWhiteSpace(filter.Search))
                {
                    var search = filter.Search.Trim();
                    query = query.Where(u => (u.FirstName + " " + u.LastName).Contains(search)
                    || u.Email.Contains(search));
                }
                if (filter.Role.HasValue)
                    query = query.Where(u => u.Role == filter.Role.Value);

                if (filter.CreatedAtFrom.HasValue)
                    query = query.Where(u => u.RegisteredAt >= filter.CreatedAtFrom.Value.Date);
                //.Date sets the time to midnight,
                //so with CreatedAtTo = 2026-10-31 you only get users registered at exactly 00:00:00.
                //Everyone who registered later that day is excluded.
                if (filter.CreatedAtTo.HasValue)
                    query = query.Where(u => u.RegisteredAt < filter.CreatedAtTo.Value.Date.AddDays(1));
            }
            //used method extensions for IQueryable

            // 2) Sorting
            var desc = filter?.Descending ?? false;
            IOrderedQueryable<User> ordered = (filter?.SortBy ?? UserSortBy.UserId) switch
            {
                UserSortBy.Name => desc
                    ? query.OrderByDescending(u => u.LastName).ThenByDescending(u => u.FirstName)
                    : query.OrderBy(u => u.LastName).ThenBy(u => u.FirstName),
                UserSortBy.Email => desc
                    ? query.OrderByDescending(u => u.Email)
                    : query.OrderBy(u => u.Email),
                UserSortBy.Role => desc
                    ? query.OrderByDescending(u => u.Role)
                    : query.OrderBy(u => u.Role),
                UserSortBy.RegisteredAt => desc
                    ? query.OrderByDescending(u => u.RegisteredAt)
                    : query.OrderBy(u => u.RegisteredAt),
                _ => desc
                    ? query.OrderByDescending(u => u.UserId)
                    : query.OrderBy(u => u.UserId),
            };

            // Tie-breaker for stable paging
            ordered = filter?.SortBy is null or UserSortBy.UserId
                ? ordered
                : ordered.ThenBy(u => u.UserId);


            //3) Paging
            var pagedResult =
                await query.Select(ToDto).ToPagedResultAsync(filter.Page, filter.PageSize);

            return Result<PagedResult<UserResponseDto>>.Ok(pagedResult);
        }

        public async Task<Result<UserResponseDto>> UpdateUser(int userId, UpdateUserDto userDto)
        {
            var user = await _dbContext.Users.FindAsync(userId);

            if (user == null)
                return Result<UserResponseDto>.Fail(new Error(ErrorType.NotFound, "user with the given id was not found"));

            var email = userDto.Email.Trim().ToLowerInvariant();
            userDto.FirstName = userDto.FirstName.ToTitleCase();
            userDto.LastName = userDto.LastName.ToTitleCase();

            ////this will handle the common case when there is no race condition
            //if (await _dbContext.Users.AnyAsync(u => u.Email == email && u.UserId!=userId))
            //{
            //    return Result<UserResponseDto>.Fail(new Error(ErrorType.Conflict,
            //        "the given email belongs to another user, try another one"));
            //}

            user.FirstName = userDto.FirstName;
            user.LastName = userDto.LastName;
            user.Email = email;
            user.Phone = userDto.Phone;
            try
            {
                await _dbContext.SaveChangesAsync();
                return Result<UserResponseDto>.Ok(ToDtoFunc(user));
            }
            //2601: unique index violation
            //2627: unique constraint violation
            //this will handle the rare case of registering with the same email at the same time
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
            {
                // unique index violation: another request registered this email first
                return Result<UserResponseDto>.Fail(new Error(ErrorType.Conflict,
                    "the given email is already registered, try another one"));
            }
        }

        public async Task<Result> DeactivateUser(int userId)
        {
            var user = await _dbContext.Users.FindAsync(userId);

            if (user == null)
                return Result.Fail(new Error(ErrorType.NotFound, "user with the given id was not found"));

            user.IsActive = false;
            await _dbContext.SaveChangesAsync();
            return Result.Ok();
        }
        public async Task<Result> ActivateUser(int userId)
        {
            var user = await _dbContext.Users.FindAsync(userId);

            if (user == null)
                return Result.Fail(new Error(ErrorType.NotFound, "user with the given id was not found"));

            user.IsActive = true;
            await _dbContext.SaveChangesAsync();
            return Result.Ok();

        }

        public async Task<Result<string?>> UploadProfilePicture(int userId, string PictureUrl)
        {

            var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.UserId == userId);
            if (user is null)
                return Result<string?>.Fail(new Error(ErrorType.NotFound, "User not found."));

            var oldPath = user.ProfilePicturePath;
            user.ProfilePicturePath = PictureUrl;
            await _dbContext.SaveChangesAsync();

            return Result<string?>.Ok(oldPath);
        }
        public async Task<Result<string?>> RemoveProfilePicture(int userId)
        {
            var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.UserId == userId);
            if (user is null)
                return Result<string?>.Fail(new Error(ErrorType.NotFound, "User not found."));

            var oldPath = user.ProfilePicturePath;
            if (oldPath is null)
                return Result<string?>.Ok(null);      // nothing to remove

            user.ProfilePicturePath = null;
            await _dbContext.SaveChangesAsync();      // throws on DB failure, middleware handles it

            return Result<string?>.Ok(oldPath);
        }
    }
}
