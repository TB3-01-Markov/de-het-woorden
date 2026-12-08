using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DeHetWoorden.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<IdentityUser>(options)
{
    public DbSet<WordEntity> Words => Set<WordEntity>();
    public DbSet<ChallengeRoom> Challenges => Set<ChallengeRoom>();
    public DbSet<ChallengeWord> ChallengeWords => Set<ChallengeWord>();
    public DbSet<Participant> Participants => Set<Participant>();
    public DbSet<Answer> Answers => Set<Answer>();
    public DbSet<UserProgress> UserProgress => Set<UserProgress>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<WordEntity>(e =>
        {
            e.HasIndex(w => w.Text).IsUnique();
            e.Property(w => w.Text).HasMaxLength(60).UseCollation("NOCASE");
            e.Property(w => w.Article).HasConversion<string>().HasMaxLength(3);
        });

        builder.Entity<ChallengeRoom>(e =>
        {
            e.HasIndex(r => r.Code).IsUnique();
            e.HasMany(r => r.Words).WithOne().HasForeignKey(w => w.RoomId);
            e.HasMany(r => r.Participants).WithOne().HasForeignKey(p => p.RoomId);
        });

        builder.Entity<ChallengeWord>().Property(w => w.Article).HasConversion<string>().HasMaxLength(3);

        builder.Entity<Participant>(e =>
        {
            e.HasIndex(p => new { p.RoomId, p.PlayerId }).IsUnique();

            // Nicknames are unique per room, ignoring case. The migration creates this index with
            // COLLATE NOCASE (folds ASCII letters only; the endpoint also compares case-insensitively
            // for all letters before saving). An index collation avoids rebuilding the table.
            e.HasIndex(p => new { p.RoomId, p.Nickname }).IsUnique();
            e.HasIndex(p => p.PublicId).IsUnique();

            // Two requests for the same word must not both be accepted: an update only succeeds
            // if NextIndex is still the value it had when the participant was read.
            e.Property(p => p.NextIndex).IsConcurrencyToken();
        });

        builder.Entity<Answer>(e =>
        {
            e.Property(a => a.Chosen).HasConversion<string>().HasMaxLength(3);

            // An answer belongs to a participant: removing the participant (or its room) removes its answers.
            e.HasOne<Participant>().WithMany().HasForeignKey(a => a.ParticipantId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<UserProgress>().HasKey(p => p.UserId);
    }
}
