using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TFG.Domain.Entities;
using TFG.Domain.Entities.Surveys;
using TFG.Infrastructure.Persistence.Converters;
using TFG.Infrastructure.Persistence.Entities.Enums;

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

        //DbSets (survey related entities)
        
        internal DbSet<Audio> Audios => Set<Audio>();
        internal DbSet<Room> Rooms => Set<Room>();
        internal DbSet<Survey> Surveys => Set<Survey>();
        internal DbSet<UserSurvey> UserSurveys => Set<UserSurvey>();
        internal DbSet<UserSurveyRanking> UserSurveyRankings => Set<UserSurveyRanking>();
        internal DbSet<UserSurveySnapshot> UserSurveySnapshots => Set<UserSurveySnapshot>();
        internal DbSet<UserSurveyProgress> UserSurveyProgresses => Set<UserSurveyProgress>();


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
                   new MusicalGenre(3,"Jazz"),
                   new MusicalGenre(4, "Flamenco")
                );

            });

            // Survey related entities

            // ────────────────────────────────────────────
            // audio
            // ────────────────────────────────────────────
            modelBuilder.Entity<Audio>(entity =>
            {
                entity.HasKey(e => e.Id);
                      
                entity.Property(e => e.Id)
                      .HasColumnName("id")
                      .ValueGeneratedOnAdd();

                entity.Property(e => e.SurveyId)
                      .HasColumnName("survey_id")
                      .IsRequired();

                entity.Property(e => e.RoomId)
                      .HasColumnName("room_id");

                entity.Property(e => e.FilePath)
                      .HasColumnName("file_path")
                      .HasMaxLength(500)
                      .IsRequired();

                entity.Property(e => e.IsOriginal)
                      .HasColumnName("is_original")
                      .IsRequired();

                entity.HasOne(e => e.Survey)
                      .WithMany()
                      .HasForeignKey(e => e.SurveyId)
                      .HasConstraintName("fk_survey_audio")
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Room)
                      .WithMany()
                      .HasForeignKey(e => e.RoomId)
                      .HasConstraintName("fk_room_audio")
                      .OnDelete(DeleteBehavior.Restrict);

                entity.ToTable("audio", t =>
                {
                    t.HasCheckConstraint(
                        "ck_audio_room_processed",
                        "(is_original = 1 AND room_id IS NULL) OR (is_original = 0 AND room_id IS NOT NULL)"
                    );
                });

                // SEED DATA (Id, SurveyId, FilePath, IsOriginal, RoomId)
                entity.HasData(

                    // Original audio
                    new Audio(1, 1, "flamenco-1/original.mp3", true, null),

                    // Processed audio
                    new Audio(2, 1, "flamenco-1/processed/lonja.mp3", false, 2),
                    new Audio(3, 1, "flamenco-1/processed/parainfo.mp3", false, 1),
                    new Audio(4, 1, "flamenco-1/processed/teatro.mp3", false, 4),
                    new Audio(5, 1, "flamenco-1/processed/torrent.mp3", false, 3)
                );
            });

            // ────────────────────────────────────────────
            // room
            // ────────────────────────────────────────────
            modelBuilder.Entity<Room>(entity =>
            {
                entity.ToTable("room");
                entity.HasKey(e => e.Id);

                entity.Property(e => e.Id)
                      .HasColumnName("id")
                      .ValueGeneratedOnAdd();

                entity.Property(e => e.Name)
                      .HasColumnName("name")
                      .HasMaxLength(100)
                      .IsRequired();

                entity.Property(e => e.TRmid)
                      .HasColumnName("trmid")
                      .HasColumnType("decimal(6,2)");

                entity.Property(e => e.Gmid)
                      .HasColumnName("gmid")
                      .HasColumnType("decimal(6,2)");

                entity.Property(e => e.LF)
                      .HasColumnName("lf")
                      .HasColumnType("decimal(6,2)");

                // SEED DATA (Id, Name, TRmid, Gmid, LF)
                entity.HasData(
                    new Room(1, "Parainfo", 1.19m, 8.5m, 0.24m),
                    new Room(2, "Lonja", 3.08m, 13.5m, 0.18m),
                    new Room(3, "Torrent", 1.87m, 6m, 0.18m),
                    new Room(4, "Teatro", 0.35m, -2m, 0.01m)
                );
            });

            // ────────────────────────────────────────────
            // survey
            // ────────────────────────────────────────────
            modelBuilder.Entity<Survey>(entity =>
            {
                entity.ToTable("survey");
                entity.HasKey(e => e.Id);
                      
                entity.Property(e => e.Id)
                      .HasColumnName("id")
                      .ValueGeneratedOnAdd();

                entity.Property(e => e.Title)
                      .HasColumnName("title")
                      .HasMaxLength(150)
                      .IsRequired();

                entity.Property(e => e.MusicalGenreId)
                      .HasColumnName("musical_genre_id")
                      .IsRequired();

                entity.HasMany(e => e.Audios)
                      .WithOne(a => a.Survey)
                      .HasForeignKey(a => a.SurveyId)
                      .HasConstraintName("fk_audio_survey")
                      .OnDelete(DeleteBehavior.Cascade);

                // SEED DATA (Id, Title, MusicalGenreId)
                entity.HasData(new Survey(1, "Flamenco 1", 4));
            });

            // ────────────────────────────────────────────
            // user_survey
            // ────────────────────────────────────────────
            modelBuilder.Entity<UserSurvey>(entity =>
            {
                entity.ToTable("user_survey");

                entity.HasKey(e => new { e.UserId, e.SurveyId });
                      
                entity.Property(e => e.UserId)
                      .HasColumnName("user_id")
                      .HasColumnType("char(36)")
                      .IsRequired();

                entity.Property(e => e.SurveyId)
                      .HasColumnName("survey_id")
                      .IsRequired();

                entity.Property(e => e.StartedAt)
                      .HasColumnName("started_at");
                     
                entity.Property(e => e.CompletedAt)
                      .HasColumnName("completed_at");

                entity.HasOne(e => e.User)
                      .WithMany(u => u.UserSurveys)
                      .HasForeignKey(e => e.UserId)
                      .HasConstraintName("fk_user_user_survey");

                entity.HasOne(e => e.Survey)
                      .WithMany()
                      .HasForeignKey(e => e.SurveyId)
                      .HasConstraintName("fk_survey_user_survey");

                entity.HasOne(e => e.Snapshot)
                      .WithOne(s => s.UserSurvey)
                      .HasForeignKey<UserSurveySnapshot>(s => new { s.UserId, s.SurveyId })
                      .HasConstraintName("fk_snapshot_user_survey")
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Progress)
                      .WithOne() 
                      .HasForeignKey<UserSurveyProgress>(p => new { p.UserId, p.SurveyId })
                      .HasConstraintName("fk_progress_user_survey")
                      .OnDelete(DeleteBehavior.Cascade);


            });

            // ────────────────────────────────────────────
            // user_survey_ranking
            // ────────────────────────────────────────────
            modelBuilder.Entity<UserSurveyRanking>(entity =>
            {
                entity.ToTable("user_survey_ranking");

                entity.HasKey(e => new { e.UserId, e.SurveyId, e.AudioId })
                      .HasName("pk_user_survey_ranking");

                entity.Property(e => e.UserId)
                      .HasColumnName("user_id");

                entity.Property(e => e.SurveyId)
                      .HasColumnName("survey_id");

                entity.Property(e => e.AudioId)
                      .HasColumnName("audio_id");

                entity.Property(e => e.Position)
                      .HasColumnName("position")
                      .IsRequired();

                entity.HasOne(e => e.UserSurvey)
                      .WithMany(us => us.Rankings)
                      .HasForeignKey(e => new { e.UserId, e.SurveyId })
                      .HasConstraintName("fk_user_survey_user_survey_ranking")
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Audio)
                      .WithMany()
                      .HasForeignKey(e => e.AudioId)
                      .HasConstraintName("fk_audio_user_survey_ranking")
                      .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<UserSurveySnapshot>(entity =>
            {
                entity.ToTable("user_survey_snapshot");

                entity.HasKey(e => new { e.UserId, e.SurveyId })
                      .HasName("pk_user_survey_snapshot");

                entity.Property(e => e.UserId)
                      .HasColumnName("user_id");

                entity.Property(e => e.SurveyId)
                      .HasColumnName("survey_id");

                entity.Property(e => e.AnnualConcertAttendance)
                      .HasColumnName("annual_concert_attendance")
                      .HasConversion(new AnnualConcertAttendanceConverter())
                      .IsRequired();

                entity.Property(e => e.ListeningMethod)
                      .HasColumnName("listening_method")
                      .HasConversion(new ListeningMethodConverter())
                      .IsRequired();

                entity.HasOne(e => e.UserSurvey)
                      .WithOne(us => us.Snapshot)
                      .HasForeignKey<UserSurveySnapshot>(e => new { e.UserId, e.SurveyId })
                      .HasConstraintName("fk_user_survey_user_survey_snapshot")
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasMany(e => e.MusicalGenres)
                .WithMany()
                .UsingEntity<Dictionary<string, object>>(
                    "user_survey_snapshot_musical_genre",

                    // FK → musical_genre
                    j => j
                        .HasOne<MusicalGenre>()
                        .WithMany()
                        .HasForeignKey("musical_genre_id")
                        .HasConstraintName("fk_musical_genre_user_survey_snapshot_musical_genre")
                        .OnDelete(DeleteBehavior.Cascade),

                    // FK → user_survey_snapshot
                    j => j
                        .HasOne<UserSurveySnapshot>()
                        .WithMany()
                        .HasForeignKey("user_id", "survey_id")
                        .HasConstraintName("fk_user_survey_snapshot_user_survey_snapshot_musical_genre")
                        .OnDelete(DeleteBehavior.Cascade),

                    j =>
                    {
                        j.ToTable("user_survey_snapshot_musical_genre");

                        j.HasKey("user_id", "survey_id", "musical_genre_id");
                    }
                );
                    
            });

            // ────────────────────────────────────────────
            // user_survey_progress (transient state during survey completion)
            // ────────────────────────────────────────────
            modelBuilder.Entity<UserSurveyProgress>(entity =>
            {
                entity.ToTable("user_survey_progress");

                entity.HasKey(e => new { e.UserId, e.SurveyId })
                      .HasName("pk_user_survey_progress");

                entity.Property(e => e.UserId)
                      .HasColumnName("user_id")
                      .HasColumnType("char(36)")
                      .HasCharSet("utf8mb4")
                      .HasCollation("utf8mb4_unicode_ci");

                entity.HasOne<UserSurvey>()
                      .WithOne()
                      .HasForeignKey<UserSurveyProgress>(p => new { p.UserId, p.SurveyId })
                      .HasConstraintName("fk_progress_user_survey")
                      .OnDelete(DeleteBehavior.Cascade);

                entity.Property(e => e.SurveyId)
                      .HasColumnName("survey_id");

                entity.Property(e => e.IsFinished)
                      .HasColumnName("is_finished")
                      .IsRequired();

                entity.Property(e => e.StartedAt)
                      .HasColumnName("started_at")
                      .IsRequired();

                // Persist _nextIndex as a backing field
                entity.Property<int>("_nextIndex")
                      .HasColumnName("next_index")
                      .IsRequired();

                // Persist _sortedPrefix as CSV
                entity.Property<List<int>>("_sortedPrefix")
                      .HasColumnName("sorted_prefix")
                      .HasConversion(
                          v => string.Join(",", v),
                          v => v.Split(',', StringSplitOptions.RemoveEmptyEntries)
                                .Select(int.Parse)
                                .ToList()
                      )
                      .Metadata.SetValueComparer(
                          new ValueComparer<List<int>>(
                              (c1, c2) => c1.SequenceEqual(c2),
                              c => c.Aggregate(0, (a, v) => HashCode.Combine(a, v)),
                              c => c.ToList()
                      ));

                // Store the current audio order as CSV string
                entity.Property<List<int>>("_currentOrder")
                      .HasColumnName("current_order")
                      .HasConversion(
                          v => string.Join(",", v),
                          v => v.Split(',', StringSplitOptions.RemoveEmptyEntries)
                                .Select(int.Parse)
                                .ToList()
                      )
                      .Metadata.SetValueComparer(
                          new ValueComparer<List<int>>(
                              (c1, c2) => c1.SequenceEqual(c2),
                              c => c.Aggregate(0, (a, v) => HashCode.Combine(a, v)),
                              c => c.ToList()
                      ));
            });
        }
    }
}
