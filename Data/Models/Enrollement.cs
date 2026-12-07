using System;
using System.Collections.Generic;

namespace LearnAndLeadBackend.Data.Models;

public partial class Enrollement
{
    public int EnrollementId { get; set; }

    public int StudentId { get; set; }

    public int CourseId { get; set; }

    public string? Description { get; set; }

    public string Status { get; set; } = null!;

    public decimal Progress { get; set; }

    public DateTime EnrolledAt { get; set; }

    public DateTime? CompletedAt { get; set; }

    public virtual Course Course { get; set; } = null!;

    public virtual ICollection<LectureProgress> LectureProgresses { get; set; } = new List<LectureProgress>();

    public virtual User Student { get; set; } = null!;
}
