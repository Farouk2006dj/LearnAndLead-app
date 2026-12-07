namespace LearnAndLeadBackend.BLL.DTOs.Course
{
    public class UpdateCourseDto
    {
        public string Title { get; set; } = null!;

        public string? Description { get; set; }

        // public int InstructorId { get; set; }

        public decimal Price { get; set; }

        public string? ThumbnailUrl { get; set; }

        public int? CategoryId { get; set; }

    }
}
