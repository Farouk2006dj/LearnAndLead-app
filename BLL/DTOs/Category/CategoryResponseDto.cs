namespace LearnAndLeadBackend.BLL.DTOs.Category
{
    public class CategoryResponseDto
    {
        public int CategoryId { get; set; }
        public string Title { get; set; } = null!;

        public string? Description { get; set; }
    }

}
