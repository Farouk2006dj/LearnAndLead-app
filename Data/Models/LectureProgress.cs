using System;
using System.Collections.Generic;

namespace LearnAndLeadBackend.Data.Models;

public partial class LectureProgress
{
    public int LectureProgressId { get; set; }

    public int EnrollementId { get; set; }

    public int LectureId { get; set; }

    public decimal Progress { get; set; }

    public DateTime? CompletedAt { get; set; }

    public virtual Enrollement Enrollement { get; set; } = null!;

    public virtual Lecture Lecture { get; set; } = null!;
}
