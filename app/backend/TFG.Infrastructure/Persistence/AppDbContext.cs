using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using TFG.Domain.Entities;
using TFG.Domain.Entities.Surveys;
using TFG.Infrastructure.Persistence.Converters;
using TFG.Infrastructure.Persistence.Entities.Enums;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.Hosting;

namespace TFG.Infrastructure.Persistence
{
    public class AppDbContext : DbContext
    {
        private readonly IWebHostEnvironment? _environment;

        public AppDbContext(DbContextOptions<AppDbContext> options, IWebHostEnvironment? environment = null)
            : base(options)
        {
            _environment = environment;
        }

        // DbSets
        public DbSet<User> Users => Set<User>();
        public DbSet<MusicalGenre> MusicalGenres => Set<MusicalGenre>();

        //DbSets (survey related entities)
        
        public DbSet<Audio> Audios => Set<Audio>();
        public DbSet<Room> Rooms => Set<Room>();
        public DbSet<Survey> Surveys => Set<Survey>();
        public DbSet<UserSurvey> UserSurveys => Set<UserSurvey>();
        public DbSet<UserSurveyRanking> UserSurveyRankings => Set<UserSurveyRanking>();
        public DbSet<UserSurveyProgress> UserSurveyProgresses => Set<UserSurveyProgress>();
        public DbSet<PredictionLog> PredictionLogs => Set<PredictionLog>();


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            if (_environment == null || !_environment.IsEnvironment("Testing"))
            {
                ApplyHasData(modelBuilder);
            }

            // ────────────────────────────────────────────
            // user
            // ────────────────────────────────────────────
            modelBuilder.Entity<User>(entity =>
            {

                entity.HasKey(e => e.Id);
                
                entity.Property(e => e.Id)
                      .HasColumnType("char(36)")
                      .HasColumnName("id")
                      .IsRequired();

                // preferred_language
                entity.Property(e => e.PreferredLanguage)
                      .HasConversion(new PreferredLanguageConverter())
                      .HasColumnName("preferred_language")
                      .HasMaxLength(2)
                      .IsRequired();

                entity.HasMany(e => e.UserSurveys)
                      .WithOne(u => u.User)
                      .HasForeignKey(e => e.UserId)
                      .HasConstraintName("fk_user_survey_user");

                // CHECK constraints
                entity.ToTable("user", t =>
                {
                    t.HasCheckConstraint(
                        "chk_user_preferred_language",
                        "`preferred_language` IN ('en','es')");
                });

                entity.HasMany(u => u.MusicalGenres)
                     .WithMany()
                     .UsingEntity<Dictionary<string, object>>(
                         "user_musical_genre",
                         j => j
                             .HasOne<MusicalGenre>()
                             .WithMany()
                             .HasForeignKey("musical_genre_id"),
                         j => j
                             .HasOne<User>()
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
            });

            // Survey related entities

            // ────────────────────────────────────────────
            // audio
            // ────────────────────────────────────────────
            modelBuilder.Entity<Audio>(entity =>
            {
                entity.ToTable("audio");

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

                entity.HasMany(e => e.UserSurveys)
                      .WithOne(us => us.Survey)
                      .HasForeignKey(us => us.SurveyId)
                      .HasConstraintName("fk_user_survey_survey")
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasMany(e => e.Audios)
                      .WithOne(a => a.Survey)
                      .HasForeignKey(a => a.SurveyId)
                      .HasConstraintName("fk_audio_survey")
                      .OnDelete(DeleteBehavior.Cascade);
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

                
                entity.HasOne(e => e.Progress)
                      .WithOne(s => s.UserSurvey) 
                      .HasForeignKey<UserSurveyProgress>(s => new { s.UserId, s.SurveyId })
                      .HasConstraintName("fk_progress_user_survey")
                      .OnDelete(DeleteBehavior.Cascade);

               entity.HasMany(e => e.Rankings)
                     .WithOne(s => s.UserSurvey)
                     .HasForeignKey(e => new { e.UserId, e.SurveyId })
                     .HasConstraintName("fk_ranking_user_survey")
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

                entity.HasOne(e => e.Audio)
                      .WithMany()
                      .HasForeignKey(e => e.AudioId)
                      .HasConstraintName("fk_audio_user_survey_ranking")
                      .OnDelete(DeleteBehavior.Restrict);
            });

            var options = new JsonSerializerOptions();

            // ────────────────────────────────────────────
            // user_survey_progress (transient state during survey completion)
            // ────────────────────────────────────────────
            modelBuilder.Entity<UserSurveyProgress>(entity =>
            {
                entity.ToTable("user_survey_progress");

                entity.HasKey(e => new { e.UserId, e.SurveyId })
                      .HasName("pk_user_survey_progress");

                entity.Property(e => e.UserId)
                      .HasColumnName("user_id");
                      
                entity.Property(e => e.SurveyId)
                      .HasColumnName("survey_id");

                entity.Property(e => e.IsFinished)
                      .HasColumnName("is_finished")
                      .IsRequired();

                entity.Property(e => e.StartedAt)
                      .HasColumnName("started_at")
                      .IsRequired();

                entity.Property<int>("_iteration")
                      .HasColumnName("iteration");

                entity.Property<int>("_winnerAB")
                      .HasColumnName("winner_ab");

                entity.Property<int>("_loserAB")
                      .HasColumnName("loser_ab");

                entity.Property<int>("_winnerCD")
                      .HasColumnName("winner_cd");

                entity.Property<int>("_loserCD")
                      .HasColumnName("loser_cd");

                entity.Property<int>("_top")
                      .HasColumnName("top");

                entity.Property<int>("_mid1")
                      .HasColumnName("mid1");

                entity.Property<int>("_mid2")
                      .HasColumnName("mid2");

                entity.Property<int>("_bottom")
                      .HasColumnName("bottom");

                entity.Property<int?>("_lastSelectedAudio")
                      .HasColumnName("last_selected_audio");

                var historyComparer = new ValueComparer<Stack<UserSurveyProgress.StateSnapshot>>(
                     (a, b) => a.SequenceEqual(b),
                     c => c.Aggregate(0, (x, v) => HashCode.Combine(x, v.GetHashCode())),
                     c => new Stack<UserSurveyProgress.StateSnapshot>(c.Reverse())
                );

                entity.Property<Stack<UserSurveyProgress.StateSnapshot>>("_history")
                    .HasColumnName("history")
                    .HasConversion(
                         v => JsonSerializer.Serialize(v.Reverse().ToList(), options), 
                         v => new Stack<UserSurveyProgress.StateSnapshot>(
                             JsonSerializer.Deserialize<List<UserSurveyProgress.StateSnapshot>>(v, options)
                             ?? new List<UserSurveyProgress.StateSnapshot>())
                    )
                    .Metadata.SetValueComparer(historyComparer);

                var initialOrderComparer = new ValueComparer<List<int>>(
                      (a, b) => a.SequenceEqual(b),
                      c => c.Aggregate(0, (x, v) => HashCode.Combine(x, v)),
                      c => c.ToList()
                );

                // Store the initial audio order as CSV string
                entity.Property<List<int>>("_initialOrder")
                      .HasColumnName("initial_order")
                      .HasConversion(
                          v => string.Join(",", v),
                          v => v.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToList()
                      )
                      .Metadata.SetValueComparer(initialOrderComparer);
            });

            // ────────────────────────────────────────────────────────────────────────────
            // prediction_log
            // ────────────────────────────────────────────────────────────────────────────
            modelBuilder.Entity<PredictionLog>(entity =>
            {
                entity.ToTable("prediction_log");

                entity.HasKey(e => e.Id);

                entity.Property(e => e.Id)
                      .HasColumnName("id")
                      .ValueGeneratedOnAdd();

                entity.Property(e => e.UserId)
                      .HasColumnName("user_id")
                      .HasColumnType("char(36)")
                      .IsRequired();

                entity.Property(e => e.SurveyId)
                      .HasColumnName("survey_id")
                      .IsRequired();

                entity.Property(e => e.Algorithm)
                      .HasColumnName("algorithm")
                      .HasConversion<int>()   // stores the enum integer value
                      .IsRequired();

                entity.Property(e => e.PredictedRanking)
                      .HasColumnName("predicted_ranking")
                      .HasColumnType("json")
                      .IsRequired();

                entity.Property(e => e.ActualRanking)
                      .HasColumnName("actual_ranking")
                      .HasColumnType("json")
                      .IsRequired();

                entity.Property(e => e.Mae)
                      .HasColumnName("mae")
                      .HasColumnType("double")
                      .IsRequired();

                entity.Property(e => e.Spearman)
                      .HasColumnName("spearman")
                      .HasColumnType("double")
                      .IsRequired();

                entity.Property(e => e.KendallTau)
                      .HasColumnName("kendall_tau")
                      .HasColumnType("double")
                      .IsRequired();

                entity.Property(e => e.Top1Correct)
                      .HasColumnName("top1_correct")
                      .IsRequired();

                entity.Property(e => e.DeltaMae)
                      .HasColumnName("delta_mae")
                      .HasColumnType("double");   // nullable

                entity.Property(e => e.Timestamp)
                      .HasColumnName("timestamp")
                      .IsRequired();

                // Indices for the most frequent queries
                entity.HasIndex(e => new { e.UserId, e.SurveyId, e.Algorithm })
                      .HasDatabaseName("ix_prediction_log_user_survey_algo");

                entity.HasIndex(e => new { e.SurveyId, e.Algorithm, e.Timestamp })
                      .HasDatabaseName("ix_prediction_log_survey_algo_ts");

                // FK → user (no cascade – keep logs even if user is deleted for research purposes)
                entity.HasOne<User>()
                      .WithMany()
                      .HasForeignKey(e => e.UserId)
                      .HasConstraintName("fk_prediction_log_user")
                      .OnDelete(DeleteBehavior.Restrict);

                // FK → survey
                entity.HasOne<Survey>()
                      .WithMany()
                      .HasForeignKey(e => e.SurveyId)
                      .HasConstraintName("fk_prediction_log_survey")
                      .OnDelete(DeleteBehavior.Restrict);
            });
        }

        private void ApplyHasData(ModelBuilder modelBuilder)
        {
            // Musical genres
            modelBuilder.Entity<MusicalGenre>().HasData(
                new MusicalGenre(1, "Rock"),
                new MusicalGenre(2, "Pop"),
                new MusicalGenre(3, "Jazz"),
                new MusicalGenre(4, "Flamenco")
            );

            // Rooms
            modelBuilder.Entity<Room>().HasData(
                new Room(1, "Parainfo", 1.19m, 8.5m, 0.24m),
                new Room(2, "Lonja", 3.08m, 13.5m, 0.18m),
                new Room(3, "Torrent", 1.87m, 6m, 0.18m),
                new Room(4, "Teatro", 0.35m, -2m, 0.01m)
            );

            // Survey
            modelBuilder.Entity<Survey>().HasData(
                new Survey(1, "Flamenco 1", 4)
            );

            // Audios
            modelBuilder.Entity<Audio>().HasData(
                new Audio(2, 1, "flamenco-1/lonja.mp3", 2),
                new Audio(3, 1, "flamenco-1/parainfo.mp3", 1),
                new Audio(4, 1, "flamenco-1/teatro.mp3", 4),
                new Audio(5, 1, "flamenco-1/torrent.mp3", 3)
            );
        }
    }
}
