using System;
using System.Collections.Generic;
using LearnAndLeadBackend.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace LearnAndLeadBackend.Data;

public partial class ElearningDbContext : DbContext
{

    public ElearningDbContext(DbContextOptions<ElearningDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Category> Categories { get; set; }

    public virtual DbSet<Course> Courses { get; set; }

    public virtual DbSet<Enrollement> Enrollements { get; set; }

    public virtual DbSet<Lecture> Lectures { get; set; }

    public virtual DbSet<LectureProgress> LectureProgresses { get; set; }

    public virtual DbSet<Module> Modules { get; set; }

    public virtual DbSet<User> Users { get; set; }
    public virtual DbSet<RefreshToken> RefreshTokens { get; set; }
    public virtual DbSet<UserToken> UserTokens { get; set; }
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Category>(entity =>
        {
            entity.ToTable("Categories");

            entity.HasIndex(e => e.Title, "UQ_Category_Title").IsUnique();

            entity.Property(e => e.CategoryId).HasColumnName("CategoryID");
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.Title).HasMaxLength(150);
        });

        modelBuilder.Entity<Course>(entity =>
        {
            entity.ToTable("Courses");

            entity.HasIndex(e => e.CategoryId, "IX_Course_CategoryID");

            entity.HasIndex(e => e.InstructorId, "IX_Course_InstructorID");

            entity.Property(e => e.CourseId).HasColumnName("CourseID");
            entity.Property(e => e.CategoryId).HasColumnName("CategoryID");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.InstructorId).HasColumnName("InstructorID");
            entity.Property(e => e.Price).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.Status);
            entity.Property(e => e.ThumbnailUrl).HasMaxLength(500);
            entity.Property(e => e.Title).HasMaxLength(200);
            entity.Property(e => e.UpdatedAt).HasPrecision(0);

            entity.HasOne(d => d.Category).WithMany(p => p.Courses)
                .HasForeignKey(d => d.CategoryId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("FK_Course_Category");

            entity.HasOne(d => d.Instructor).WithMany(p => p.Courses)
                .HasForeignKey(d => d.InstructorId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Course_Instructor");
        });

        modelBuilder.Entity<Enrollement>(entity =>
        {
            entity.ToTable("Enrollement");

            entity.HasIndex(e => e.CourseId, "IX_Enrollement_CourseID");

            entity.HasIndex(e => e.StudentId, "IX_Enrollement_StudentID");

            entity.HasIndex(e => new { e.StudentId, e.CourseId }, "UQ_Enrollement_Student_Course").IsUnique();

            entity.Property(e => e.EnrollementId).HasColumnName("EnrollementID");
            entity.Property(e => e.CompletedAt).HasPrecision(0);
            entity.Property(e => e.CourseId).HasColumnName("CourseID");
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.EnrolledAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Progress).HasColumnType("decimal(5, 2)");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValue("active");
            entity.Property(e => e.StudentId).HasColumnName("StudentID");

            entity.HasOne(d => d.Course).WithMany(p => p.Enrollements)
                .HasForeignKey(d => d.CourseId)
                .HasConstraintName("FK_Enrollement_Course");

            entity.HasOne(d => d.Student).WithMany(p => p.Enrollements)
                .HasForeignKey(d => d.StudentId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Enrollement_Student");
        });

        modelBuilder.Entity<Lecture>(entity =>
        {
            entity.ToTable("Lecture");

            entity.HasIndex(e => new { e.ModuleId, e.Order }, "UQ_Lecture_Module_Order").IsUnique();

            entity.Property(e => e.LectureId).HasColumnName("LectureID");
            entity.Property(e => e.CreatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.ModuleId).HasColumnName("ModuleID");
            entity.Property(e => e.Order).HasDefaultValue(1);
            entity.Property(e => e.Title).HasMaxLength(200);
            entity.Property(e => e.UpdatedAt).HasPrecision(0);
            entity.Property(e => e.VideoUrl).HasMaxLength(500);

            entity.HasOne(d => d.Module).WithMany(p => p.Lectures)
                .HasForeignKey(d => d.ModuleId)
                .HasConstraintName("FK_Lecture_Module");
        });

        modelBuilder.Entity<LectureProgress>(entity =>
        {
            entity.ToTable("LectureProgress");

            entity.HasIndex(e => e.LectureId, "IX_LectureProgress_LectureID");

            entity.HasIndex(e => new { e.EnrollementId, e.LectureId }, "UQ_LP_Enrollement_Lecture").IsUnique();

            entity.Property(e => e.LectureProgressId).HasColumnName("LectureProgressID");
            entity.Property(e => e.CompletedAt).HasPrecision(0);
            entity.Property(e => e.EnrollementId).HasColumnName("EnrollementID");
            entity.Property(e => e.LectureId).HasColumnName("LectureID");
            entity.Property(e => e.Progress).HasColumnType("decimal(5, 2)");

            entity.HasOne(d => d.Enrollement).WithMany(p => p.LectureProgresses)
                .HasForeignKey(d => d.EnrollementId)
                .HasConstraintName("FK_LP_Enrollement");

            entity.HasOne(d => d.Lecture).WithMany(p => p.LectureProgresses)
                .HasForeignKey(d => d.LectureId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_LP_Lecture");
        });

        modelBuilder.Entity<Module>(entity =>
        {
            entity.ToTable("Module");

            entity.HasIndex(e => new { e.CourseId, e.Order }, "UQ_Module_Course_Order").IsUnique();

            entity.Property(e => e.ModuleId).HasColumnName("ModuleID");
            entity.Property(e => e.CourseId).HasColumnName("CourseID");
            entity.Property(e => e.Order).HasDefaultValue(1);
            entity.Property(e => e.Title).HasMaxLength(200);

            entity.HasOne(d => d.Course).WithMany(p => p.Modules)
                .HasForeignKey(d => d.CourseId)
                .HasConstraintName("FK_Module_Course");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");

            entity.HasIndex(e => e.Email, "UQ_User_Email").IsUnique();

            entity.Property(e => e.UserId).HasColumnName("UserID");
            entity.Property(e => e.Email).HasMaxLength(256);
            entity.Property(e => e.FirstName).HasMaxLength(100);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.LastName).HasMaxLength(100);
            entity.Property(e => e.PasswordHash).HasMaxLength(500);
            entity.Property(e => e.Phone).HasMaxLength(30);
            entity.Property(e => e.RefreshToken).HasMaxLength(500);
            entity.Property(e => e.RegisteredAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Role);
            entity.Property(e => e.ProfilePicturePath).HasMaxLength(300);
        });

        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.HasKey(e => e.RefreshTokenId);

            entity.Property(e => e.TokenHash)
                .HasMaxLength(64)
                .IsUnicode(false);

            entity.Property(e => e.CreatedAt).HasColumnType("datetime2");
            entity.Property(e => e.ExpiresAt).HasColumnType("datetime2");
            entity.Property(e => e.RevokedAt).HasColumnType("datetime2");

            entity.HasIndex(e => e.TokenHash, "IX_RefreshTokens_TokenHash").IsUnique();
            entity.HasIndex(e => e.FamilyId, "IX_RefreshTokens_FamilyId");

            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_RefreshTokens_Users");
        });
        modelBuilder.Entity<UserToken>(e =>
        {
            e.ToTable("UserTokens");
            e.HasKey(t => t.Id);

            e.Property(t => t.TokenHash)
                .IsRequired()
                .HasMaxLength(64)
                .IsUnicode(false)
                .IsFixedLength();

            e.HasIndex(t => t.TokenHash).IsUnique();

            e.HasOne(t => t.User)
                .WithMany(u => u.UserTokens)
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
