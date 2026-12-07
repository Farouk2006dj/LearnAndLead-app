using LearnAndLeadBackend.BLL.DTOs.User;
using Microsoft.EntityFrameworkCore;
using static LearnAndLeadBackend.BLL.Services.UserService;
using System.Reflection.Metadata.Ecma335;
using Microsoft.AspNetCore.Http.HttpResults;
using LearnAndLeadBackend.Data.Models;
using LearnAndLeadBackend.Data;
using LearnAndLeadBackend.BLL.DTOs.Course;
using LearnAndLeadBackend.BLL.Helpers;

namespace LearnAndLeadBackend.BLL.Services
{
    public interface ICourseService
    {
        public Task<Result<CourseResponseDto>> CreateCourseDraft(AddCourseDto CourseDto);
        public Task<Result<CourseResponseDto>> CreateCourseAndSubmit(AddCourseDto CourseDto);
        public Task<Result> SubmitCourse(int courseId);
        public Task<Result> ApproveCourse(int courseId);
        public Task<Result> ArchiveCourse(int courseId);
        public Task<Result> UnarchiveCourse(int courseId);
        public Task<Result<CourseResponseDto>> GetCourseByID(int courseId);
        public Task<Result<List<CourseResponseDto>>> GetAllCourses();
        public Task<Result<CourseResponseDto>> UpdateCourse(int courseId, UpdateCourseDto courseDto);
    }
    public class CourseService:ICourseService
    {
        private ElearningDbContext _dbContext;
        enum CourseStatus { Draft = 1, Pending = 2, Published = 3, Archived = 4 };
        public CourseService(ElearningDbContext db)
        {
            _dbContext = db;
        }

        //private methods
        private async Task<Result<CourseResponseDto>> _createCourse(AddCourseDto CourseDto)
        {
            var course = new Course
            {
                Title = CourseDto.Title,
                Description = CourseDto.Description,
                InstructorId = CourseDto.InstructorId,
                Price = CourseDto.Price,
                ThumbnailUrl = CourseDto.ThumbnailUrl,
                CategoryId = CourseDto.CategoryId,
                Status = CourseDto.Status,
                CreatedAt = DateTime.UtcNow
            };
            _dbContext.Courses.Add(course);

            if (_dbContext.Courses.Any(c => c.Title == course.Title))
            {
                return Result<CourseResponseDto>.Fail(new Error(ErrorType.Conflict, "the given title already exists, each course should have a unique title"));
            }

            await _dbContext.SaveChangesAsync();
            return Result<CourseResponseDto>.Ok(new CourseResponseDto()
            {
                CourseId = course.CourseId,
                Title = course.Title,
                Description = course.Description,
                InstructorId = course.InstructorId,
                Price = course.Price,
                ThumbnailUrl = course.ThumbnailUrl,
                CategoryId = course.CategoryId,
                Status = ((CourseStatus)course.Status).ToString(),
                CreatedAt = course.CreatedAt,
                UpdatedAt = course.UpdatedAt
            });


        }
        private async Task<Result> _changeCourseStatus(Course course, CourseStatus courseStatus)
        {

            if (course == null)
                return Result.Fail(new Error(ErrorType.NotFound, "course with the given id was not found"));

            course.Status = (byte)courseStatus;

            await _dbContext.SaveChangesAsync();
            return Result.Ok();


        }



        //public methods
        public async Task<Result<CourseResponseDto>> CreateCourseDraft(AddCourseDto CourseDto)
        {
            if (CourseDto.Status != (int)CourseStatus.Draft)
            {
                CourseDto.Status = (int)CourseStatus.Draft;
            }
            var result = await _createCourse(CourseDto);
            return result;
        }
        public async Task<Result<CourseResponseDto>> CreateCourseAndSubmit(AddCourseDto CourseDto)
        {
            if (CourseDto.Status != (int)CourseStatus.Pending)
            {
                CourseDto.Status = (int)CourseStatus.Pending;
            }
            var result = await _createCourse(CourseDto);
            return result;
        }
        public async Task<Result> SubmitCourse(int courseId)
        {
            var course = await _dbContext.Courses.FindAsync(courseId);

            if (course == null)
                return Result.Fail(new Error(ErrorType.NotFound, "course with the given id was not found"));

            if ((CourseStatus)course.Status == CourseStatus.Draft)
            {
                return await _changeCourseStatus(course, CourseStatus.Pending);
            }

            switch ((CourseStatus)course.Status)
            {
                case CourseStatus.Published:
                    return Result.Fail(new Error(ErrorType.Conflict, "course is already published and approved"));
                case CourseStatus.Archived:
                    return Result<bool>.Fail(new Error(ErrorType.Conflict, "course is archived, can't send a publish request"));

                default:
                    return Result<bool>.Fail(new Error(ErrorType.Conflict, "Conflict occurred while updating"));
            }
        }
        public async Task<Result> ApproveCourse(int courseId)
        {
            var course = await _dbContext.Courses.FindAsync(courseId);
            if (course == null)
                return Result<bool>.Fail(new Error(ErrorType.NotFound, "course with the given id was not found"));

            if ((CourseStatus)course.Status == CourseStatus.Pending)
            {
                return await _changeCourseStatus(course, CourseStatus.Published);
            }

            switch ((CourseStatus)course.Status)
            {
                case CourseStatus.Draft:
                    return Result<bool>.Fail(new Error(ErrorType.Conflict, "course is still draft"));
                case CourseStatus.Published:
                    return Result.Fail(new Error(ErrorType.Conflict, "course is already published"));
                case CourseStatus.Archived:
                    return Result<bool>.Fail(new Error(ErrorType.Conflict, "course is archived"));

                default:
                    return Result<bool>.Fail(new Error(ErrorType.Conflict, "Conflict occurred while updating"));
            }
        }
        public async Task<Result> ArchiveCourse(int courseId)
        {
            var course = await _dbContext.Courses.FindAsync(courseId);

            if (course == null)
                return Result<bool>.Fail(new Error(ErrorType.NotFound, "course with the given id was not found"));


            return await _changeCourseStatus(course, CourseStatus.Archived);

        }
        public async Task<Result> UnarchiveCourse(int courseId)
        {
            var course = await _dbContext.Courses.FindAsync(courseId);

            if (course == null)
                return Result<bool>.Fail(new Error(ErrorType.NotFound, "course with the given id was not found"));

            if ((CourseStatus)course.Status == CourseStatus.Archived)
                return await _changeCourseStatus(course, CourseStatus.Published);
            else
            {
                return Result<bool>.Fail(new Error(ErrorType.Conflict, "Course has to be archived to unarchive"));
            }

        }

        public async Task<Result<CourseResponseDto>> GetCourseByID(int courseId)
        {
            var result = await _dbContext.Courses.Select(c => new CourseResponseDto
            {
                CourseId = c.CourseId,
                Title = c.Title,
                Description = c.Description,
                InstructorId = c.InstructorId,
                Price = c.Price,
                ThumbnailUrl = c.ThumbnailUrl,
                CategoryId = c.CategoryId,
                Status = ((CourseStatus)c.Status).ToString(),
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt
            }).FirstOrDefaultAsync(c => c.CourseId == courseId);

            if (result != null)
                return Result<CourseResponseDto>.Ok(result);
            else
                return Result<CourseResponseDto>.Fail(new Error(ErrorType.NotFound, "Course with the given Id was not found"));
        }
        public async Task<Result<List<CourseResponseDto>>> GetAllCourses()
        {
            var result = await _dbContext.Courses.Select(c => new CourseResponseDto
            {
                CourseId = c.CourseId,
                Title = c.Title,
                Description = c.Description,
                InstructorId = c.InstructorId,
                Price = c.Price,
                ThumbnailUrl = c.ThumbnailUrl,
                CategoryId = c.CategoryId,
                Status = ((CourseStatus)c.Status).ToString(),
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt
            }).ToListAsync();

            if (result != null && result.Count > 0)
                return Result<List<CourseResponseDto>>.Ok(result);

            return Result<List<CourseResponseDto>>.Fail(new Error(ErrorType.NotFound, "No courses found"));
        }

        public async Task<Result<CourseResponseDto>> UpdateCourse(int courseId, UpdateCourseDto courseDto)
        {
            var course = await _dbContext.Courses.FindAsync(courseId);

            if (course == null)
                return Result<CourseResponseDto>.Fail(new Error(ErrorType.NotFound, "course with the given id was not found"));


            course.Title = courseDto.Title;
            course.Description = courseDto.Description;
            course.Price = courseDto.Price;
            course.ThumbnailUrl = courseDto.ThumbnailUrl;
            courseDto.CategoryId = courseDto.CategoryId;
            course.UpdatedAt = DateTime.UtcNow;

            var rowsAffected = await _dbContext.SaveChangesAsync();
            if (rowsAffected > 0)
                return Result<CourseResponseDto>.Ok(new CourseResponseDto()
                {
                    CourseId = course.CourseId,
                    Title = course.Title,
                    Description = course.Description,
                    InstructorId = course.InstructorId,
                    Price = course.Price,
                    ThumbnailUrl = course.ThumbnailUrl,
                    CategoryId = course.CategoryId,
                    Status = ((CourseStatus)course.Status).ToString(),
                    CreatedAt = course.CreatedAt,
                    UpdatedAt = course.UpdatedAt
                });
            else
                return Result<CourseResponseDto>.Fail(new Error(ErrorType.NotFound, "operation failed"));
        }


        //apply pagination , filtering, sorting
        //reject course, 
        //Rating and reviews
        //Featured or popular courses(by enrollment count)
        //Course thumbnail upload
        //Duplicate a course
        //Unpublished: the instructor hides it again. New students can’t enroll, but existing students keep their access and progress.
        //GetMyCourses
    }
}
