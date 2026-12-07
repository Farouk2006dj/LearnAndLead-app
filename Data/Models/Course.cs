using System;
using System.Collections.Generic;

namespace LearnAndLeadBackend.Data.Models;

public partial class Course
{
    public int CourseId { get; set; }

    public string Title { get; set; } = null!;

    public string? Description { get; set; }

    public int InstructorId { get; set; }

    public decimal Price { get; set; }

    public string? ThumbnailUrl { get; set; }

    public int? CategoryId { get; set; }

    public byte Status { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public virtual Category? Category { get; set; }

    public virtual ICollection<Enrollement> Enrollements { get; set; } = new List<Enrollement>();

    public virtual User Instructor { get; set; } = null!;

    public virtual ICollection<Module> Modules { get; set; } = new List<Module>();
}
