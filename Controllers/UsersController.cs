using LearnAndLeadBackend.BLL.DTOs.User;
using LearnAndLeadBackend.BLL.Helpers;
using LearnAndLeadBackend.BLL.Services;
using LearnAndLeadBackend.BLL.DTOs.Category;
using LearnAndLeadBackend.Data.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.IO;
using System.Security.Claims;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;
using LearnAndLeadBackend.BLL.Extensions;

namespace LearnAndLeadBackend.Controllers
{
    [Authorize]
    [Route("api/Users")]
    [ApiController]
    public class UsersController : ControllerBase
    {
        private readonly IUserService _userService;

        public UsersController(IUserService userService)
        {
            _userService = userService;
        }

        [AllowAnonymous]
        [HttpPost(Name = "AddNewUser")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<UserResponseDto>> AddNewUser(AddUserDto userDto)
        {
            var result = await _userService.AddUser(userDto);

            if (!result.Success)
            {
                return result.ToActionResult(this);
            }
            return CreatedAtRoute("GetUserById", new { ID = result?.Data?.UserId }, result?.Data);

        }


        [AllowAnonymous]
        [HttpGet(Name = "GetUsers")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<List<UserResponseDto>>> GetUsers([FromQuery] UserFilterDto filter)
        {
            var result = await _userService.GetAllUsers(filter);
            return result.ToActionResult(this);
        }



        //apply both Role and ownership based access
        [HttpGet("{Id:int:min(1)}", Name = "GetUserById")]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status403Forbidden)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<ActionResult<UserResponseDto>> GetUserById(int Id, [FromServices] IAuthorizationService authorizationService)
        {
            // role + ownership-based authorization (before touching the service)
            // if u wanna allow instructors to use this endpoint, u can add this bool
            // -> isInstructor = User.IsInRole("Instructor"); and check it in the if statement
            // without it instructors are treated like students, they obey to the ownership policy
            var authResult = await authorizationService.AuthorizeAsync(User, Id, "OwnerOrAdmin");
            if (!authResult.Succeeded)
                return Forbid();

            var result = await _userService.GetUserByID(Id);
            return result.ToActionResult(this);
        }


        [HttpPut("{Id:int:min(1)}", Name = "UpdateUser")]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<UserResponseDto>> UpdateUser(int Id, UpdateUserDto userDto, [FromServices] IAuthorizationService authorizationService)
        {

            var authResult = await authorizationService.AuthorizeAsync(User, Id, "OwnerOrAdmin");
            if (!authResult.Succeeded)
                return Forbid();

            var result = await _userService.UpdateUser(Id, userDto);

            return result.ToActionResult(this);
        }



        //only admin can activate/deactivate users
        [Authorize(Roles = "Admin")]
        [HttpPatch("{Id:int:min(1)}/Activate", Name = "ActivateUser")]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult> ActivateUser(int Id)
        {
            var result = await _userService.ActivateUser(Id);

            if (!result.Success)
                return result.ToActionResult(this);
            else
                return NoContent();

        }


        //only admin can activate/deactivate users
        [Authorize(Roles = "Admin")]
        [HttpPatch("{Id:int:min(1)}/Deactivate", Name = "DeactivateUser")]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult> DeactivateUser(int Id)
        {
            var result = await _userService.DeactivateUser(Id);
            if (!result.Success)
                return result.ToActionResult(this);
            else
                return NoContent();

        }


        [Authorize]
        [HttpPost("profile-picture")]
        [Consumes("multipart/form-data")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Error), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> UploadProfilePicture(IFormFile file)
        {
            if (file is null || file.Length == 0)
                return BadRequest("No file was uploaded.");

            //each user should be logged in and the picture is his
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);


            //this handles saving the image in the profiles folder
            var root = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads");
            var images = new ImageService(root);

            await using var stream = file.OpenReadStream();
            var saved = await images.SaveAsync(stream, "profiles");
            if (!saved.Success)
                return saved.ToActionResult(this);



            //this handles saving the image path in Db
            Result<string?> updated;
            try
            {
                updated = await _userService.UploadProfilePicture(userId, saved.Data);
            }
            catch
            {
                images.Delete(saved.Data);
                throw;
            }

            if (!updated.Success)
            {
                images.Delete(saved.Data);
                return updated.ToActionResult(this);
            }

            images.Delete(updated.Data);
            return Ok(new { path = saved.Data });
        }

        [Authorize]
        [HttpDelete("profile-picture")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(Error), StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<IActionResult> RemoveProfilePicture()
        {
            //only users should remove their own pictures
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            // Step 1: clear the path in the DB
            var result = await _userService.RemoveProfilePicture(userId);
            if (!result.Success)
                return NotFound(result.Error);

            // Step 2: only now delete the file (null if the user had no picture; Delete handles that)
            var root = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "Uploads");
            new ImageService(root).Delete(result.Data);

            return NoContent();
        }
    }
}
