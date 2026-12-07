using LearnAndLeadBackend.BLL.DTOs.User;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using LearnAndLeadBackend.BLL.DTOs.Course;
using LearnAndLeadBackend.BLL.Services;
using LearnAndLeadBackend.BLL.Extensions;

namespace LearnAndLeadBackend.Controllers
{
    [Route("api/Courses")]
    [ApiController]
    public class CoursesController : ControllerBase
    {
        private readonly ICourseService _courseService;
        public CoursesController(ICourseService courseService)
        {
            _courseService = courseService;
        }

        //if instructor does not wanna publish the course, using this endpoint he can save as a draft
        [Authorize(Roles ="Instructor")]
        [HttpPost("Draft",Name = "CreateCourseDraft")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<CourseResponseDto>> CreateCourseDraft(AddCourseDto courseDto)
        {
            var result = await _courseService.CreateCourseDraft(courseDto);
            if (result.Success)
            {
                return CreatedAtRoute("GetCourseByID", new { ID = result?.Data?.CourseId }, result?.Data);
            }
            else
            {
                return BadRequest(result.Error?.Message);
            }
        }




        //here, the instructor creates a course and waits till it gets approved by the admin
        [Authorize(Roles = "Instructor")]
        [HttpPost("Publish",Name = "CreateCourseAndPublish")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<CourseResponseDto>> CreateCourseAndPublish(AddCourseDto courseDto)
        {
            var result = await _courseService.CreateCourseAndSubmit(courseDto);
            if (result.Success)
            {
                return CreatedAtRoute("GetCourseByID", new { ID = result?.Data?.CourseId }, result?.Data);
            }
            else
            {
                return BadRequest(result.Error?.Message);
            }
        }






        //only admin and course owners can do this
        //--->add ownership policy here
        [HttpPatch("{courseId}/archive",Name ="ArchiveCourse")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> ArchiveCourse(int courseId) 
        {
            if (courseId <= 0)
                BadRequest("Invalid Id");

            var result = await _courseService.ArchiveCourse(courseId);

            return result.ToActionResult(this);
        }

        //only admin and course owners can do this
        //--->add ownership policy here
        [HttpPatch("{courseId}/Unarchive", Name = "UnarchiveCourse")]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> UnarchiveCourse(int courseId)
        {
            if (courseId <= 0)
                BadRequest("Invalid Id");

            var result = await _courseService.UnarchiveCourse(courseId);

           return result.ToActionResult(this);
        }





        //only admin can approve courses
        [Authorize(Roles ="Admin")]
        [HttpPatch("{Id}/Approve", Name = "ApproveCourse")]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ApproveCourse(int Id)
        {
            if (Id <= 0)
                BadRequest("Invalid Id");

            var result = await _courseService.ApproveCourse(Id);

            return result.ToActionResult(this);

        }


        //this will publish a course with a draft status, then waits till it gets improved by the admin
        //--->add ownership policy here
        [HttpPatch("{Id}/Publish", Name = "PublishCourse")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> PublishCourse(int Id)
        {
            if (Id <= 0)
                BadRequest("Invalid Id");

            var result = await _courseService.SubmitCourse(Id);

            return result.ToActionResult(this);

        }


        [AllowAnonymous]
        [HttpGet("{Id}", Name = "GetCourseById")]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> GetCourseById(int Id)
        {
            if (Id < 0)
                return BadRequest("Invalid ID");

            var result = await _courseService.GetCourseByID(Id);

            return result.ToActionResult(this);
        }

        [AllowAnonymous]
        [HttpGet("All", Name = "GetAllCourses")]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAll()
        {
            var result = await _courseService.GetAllCourses();

            return result.ToActionResult(this);

        }

        //only instructors can update their courses
        //--->add ownership policy here
        [HttpPut("{Id}",Name ="UpdateCourse")]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> UpdateCourse(int Id, UpdateCourseDto courseDto)
        {
            if (Id <= 0)
                BadRequest("Invalid Id");

            var result=await _courseService.UpdateCourse(Id, courseDto);

            return result.ToActionResult(this);

        }
    }
}
