using System;
using System.Collections.Generic;

namespace LearnAndLeadBackend.Data.Models;

public partial class Module
{
    public int ModuleId { get; set; }

    public string Title { get; set; } = null!;

    public string? Description { get; set; }

    public int Order { get; set; }

    public int CourseId { get; set; }

    public virtual Course Course { get; set; } = null!;

    public virtual ICollection<Lecture> Lectures { get; set; } = new List<Lecture>();
}
