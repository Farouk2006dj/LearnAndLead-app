

namespace LearnAndLeadBackend.BLL.DTOs.Course
{
    public class CourseResponseDto
    {
        public int CourseId { get; set; }

        public string Title { get; set; } = null!;

        public string? Description { get; set; }

        public int InstructorId { get; set; }

        public decimal Price { get; set; }

        public string? ThumbnailUrl { get; set; }

        public int? CategoryId { get; set; }

        public string Status { get; set; } = null!;

        public DateTime CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }
    }
}
