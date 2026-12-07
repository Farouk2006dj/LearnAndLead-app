using System;
using System.Collections.Generic;

namespace LearnAndLeadBackend.Data.Models;

public partial class Lecture
{
    public int LectureId { get; set; }

    public string Title { get; set; } = null!;

    public string? Description { get; set; }

    public string? VideoUrl { get; set; }

    public string? TextContent { get; set; }

    public int? Duration { get; set; }

    public int Order { get; set; }

    public bool IsPreview { get; set; }

    public int ModuleId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public virtual ICollection<LectureProgress> LectureProgresses { get; set; } = new List<LectureProgress>();

    public virtual Module Module { get; set; } = null!;
}
