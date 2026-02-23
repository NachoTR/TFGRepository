using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Infrastructure.Persistence.Converters;
using TFG.Infrastructure.Persistence.Entities;

namespace TFG.Infrastructure.Persistence
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        // DbSets
        internal DbSet<User> Users => Set<User>();
        internal DbSet<UserInfo> UserInfos => Set<UserInfo>();
        internal DbSet<MusicalGenre> MusicalGenres => Set<MusicalGenre>();
        internal DbSet<UserInfoMusicalGenre> UserInfoMusicalGenres => Set<UserInfoMusicalGenre>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ────────────────────────────────────────────
            // user
            // ────────────────────────────────────────────
            modelBuilder.Entity<User>(entity =>
            {
                entity.ToTable("user");
                entity.HasKey(e => e.Id);

                
                entity.Property(e => e.Id)
                      .HasColumnType("char(36)")
                      .IsRequired();


            });

            // ────────────────────────────────────────────
            // user_info (1:1 with user)
            // ────────────────────────────────────────────
            modelBuilder.Entity<UserInfo>(entity =>
            {
                
                entity.HasKey(e => e.UserId);

                entity.HasOne(e => e.User)
                      .WithOne(u => u.UserInfo)
                      .HasForeignKey<UserInfo>(e => e.UserId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.Property(e => e.UserId)
                      .HasColumnType("char(36)")
                      .IsRequired();

                // preferred_language
                entity.Property(e => e.PreferredLanguage)
                      .HasConversion(new PreferredLanguageConverter())
                      .HasColumnName("preferred_language")
                      .HasMaxLength(2)
                      .HasDefaultValue("es")
                      .IsRequired();

                // annual_concert_attendance
                entity.Property(e => e.AnnualConcertAttendance)
                      .HasConversion(new AnnualConcertAttendanceConverter())
                      .HasColumnName("annual_concert_attendance")
                      .HasMaxLength(20)
                      .IsRequired();

                // listening_method 
                entity.Property(e => e.ListeningMethod)
                      .HasConversion(new ListeningMethodConverter())
                      .HasColumnName("listening_method")
                      .HasMaxLength(20)
                      .IsRequired(false);

                // CHECK constraints
                entity.ToTable("user_info", t =>
                {
                    t.HasCheckConstraint(
                        "chk_user_info_preferred_language",
                        "`preferred_language` IN ('en','es')");

                    t.HasCheckConstraint(
                        "chk_user_info_annual_concert_attendance",
                        "`annual_concert_attendance` IN ('zero','one_to_two','three_to_five','more_than_five')");

                    t.HasCheckConstraint(
                        "chk_user_info_listening_method",
                        "`listening_method` IS NULL OR `listening_method` IN ('headphones','external_speakers','other')");
                });

            });

            // ────────────────────────────────────────────
            // musical_genre
            // ────────────────────────────────────────────
            modelBuilder.Entity<MusicalGenre>(entity =>
            {
                entity.ToTable("musical_genre");
                entity.HasKey(e => e.Id);

                entity.Property(e => e.Id)
                     .ValueGeneratedOnAdd();

                entity.Property(e => e.MusicalGenreName)
                      .HasColumnName("musical_genre_name")
                      .HasMaxLength(50)
                      .IsRequired();

                entity.HasIndex(e => e.MusicalGenreName)
                      .IsUnique()
                      .HasDatabaseName("uq_musical_genre_name");

                /// SEED DATA
                entity.HasData(
                    new MusicalGenre { Id = 1, MusicalGenreName = "Rock" },
                    new MusicalGenre { Id = 2, MusicalGenreName = "Pop" },
                    new MusicalGenre { Id = 3, MusicalGenreName = "Jazz" }

                );

            });

            // ────────────────────────────────────────────
            // user_info_musical_genre (Junction table between user_info and musical_genre)
            // ────────────────────────────────────────────
            modelBuilder.Entity<UserInfoMusicalGenre>(entity =>
            {
                entity.ToTable("user_info_musical_genre");
                entity.HasKey(e => new { e.UserId, e.MusicalGenreId });

                entity.HasOne(e => e.UserInfo)
                      .WithMany(u => u.UserInfoMusicalGenres)
                      .HasForeignKey(e => e.UserId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.MusicalGenre)
                      .WithMany(g => g.UserInfoMusicalGenres)
                      .HasForeignKey(e => e.MusicalGenreId)
                      .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
