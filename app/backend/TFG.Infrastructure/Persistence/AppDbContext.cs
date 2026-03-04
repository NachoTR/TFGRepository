using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Domain.Entities;
using TFG.Infrastructure.Persistence.Converters;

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
                      .HasColumnName("id")
                      .IsRequired();

                entity.HasOne(u => u.UserInfo)
                  .WithOne()
                  .HasForeignKey<UserInfo>(ui => ui.UserId)
                  .OnDelete(DeleteBehavior.Cascade);

            });

            // ────────────────────────────────────────────
            // user_info (1:1 with user)
            // ────────────────────────────────────────────
            modelBuilder.Entity<UserInfo>(entity =>
            {
                
                entity.HasKey(e => e.UserId).HasName("user_id");

                entity.Property(e => e.UserId)
                      .HasColumnName("user_id")
                      .IsRequired();

                // preferred_language
                entity.Property(e => e.PreferredLanguage)
                      .HasConversion(new PreferredLanguageConverter())
                      .HasColumnName("preferred_language")
                      .HasMaxLength(2)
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

                entity.HasMany(u => u.MusicalGenres)
                      .WithMany()
                      .UsingEntity<Dictionary<string, object>>(
                          "user_info_musical_genre",
                          j => j
                              .HasOne<MusicalGenre>()
                              .WithMany()
                              .HasForeignKey("musical_genre_id"),
                          j => j
                              .HasOne<UserInfo>()
                              .WithMany()
                              .HasForeignKey("user_id")
                      );

                entity.Navigation(u => u.MusicalGenres)
                      .HasField("_musicalGenres")
                      .UsePropertyAccessMode(PropertyAccessMode.Field);

            });

            // ────────────────────────────────────────────
            // musical_genre
            // ────────────────────────────────────────────
            modelBuilder.Entity<MusicalGenre>(entity =>
            {
                entity.ToTable("musical_genre");
                entity.HasKey(e => e.Id);

                entity.Property(e => e.Id)
                      .HasColumnName("id")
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
                   new MusicalGenre(1,"Rock"),
                   new MusicalGenre(2,"Pop"),
                   new MusicalGenre(3,"Jazz")
                );

            });

        }
    }
}
