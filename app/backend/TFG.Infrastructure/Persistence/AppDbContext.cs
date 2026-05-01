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
                        "`preferred_language` IN ('en','es','va')");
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

                entity.Property(e => e.NameEs)
                      .HasColumnName("name_es")
                      .HasMaxLength(50)
                      .IsRequired();

                entity.Property(e => e.NameEn)
                      .HasColumnName("name_en")
                      .HasMaxLength(50)
                      .IsRequired();

                entity.HasIndex(e => e.NameEs)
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

                entity.Property(e => e.TitleEs)
                      .HasColumnName("title_es")
                      .HasMaxLength(150)
                      .IsRequired();

                entity.Property(e => e.TitleEn)
                     .HasColumnName("title_en")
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
                      .HasConstraintName("fk_user_survey_progress_user_survey")
                      .OnDelete(DeleteBehavior.Cascade);

               entity.HasMany(e => e.Rankings)
                     .WithOne(s => s.UserSurvey)
                     .HasForeignKey(e => new { e.UserId, e.SurveyId })
                     .HasConstraintName("fk_user_survey_ranking_user_survey")
                     .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(us => us.User)
                      .WithMany(u => u.UserSurveys)
                      .HasForeignKey(us => us.UserId)
                      .HasConstraintName("fk_user_user_survey")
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

                entity.HasOne(ur => ur.UserSurvey)
                      .WithMany(us => us.Rankings)
                      .HasForeignKey(ur => new { ur.UserId, ur.SurveyId })
                      .HasConstraintName("fk_user_survey_user_survey_ranking")
                      .OnDelete(DeleteBehavior.Cascade);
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

                // Indexes for the most frequent queries
                entity.HasIndex(e => new { e.UserId, e.SurveyId, e.Algorithm })
                      .HasDatabaseName("ix_prediction_log_user_survey_algo");

                entity.HasIndex(e => new { e.SurveyId, e.Algorithm, e.Timestamp })
                      .HasDatabaseName("ix_prediction_log_survey_algo_ts");

                // FK → user
                entity.HasOne<User>()
                      .WithMany()
                      .HasForeignKey(e => e.UserId)
                      .HasConstraintName("fk_prediction_log_user")
                      .OnDelete(DeleteBehavior.Cascade);  // Delete user's prediction logs along with them

                // FK → survey
                entity.HasOne<Survey>()
                      .WithMany()
                      .HasForeignKey(e => e.SurveyId)
                      .HasConstraintName("fk_prediction_log_survey")
                      .OnDelete(DeleteBehavior.Restrict); // Keep Restrict for survey (don't delete surveys)
            });
        }

        private void ApplyHasData(ModelBuilder modelBuilder)
        {
            // Musical genres
            modelBuilder.Entity<MusicalGenre>().HasData(

                 new MusicalGenre(1, "Flamenco", "Flamenco", "Flamenc"),
                 new MusicalGenre(2, "Piano", "Piano", "Piano"),
                 new MusicalGenre(3, "Ópera", "Opera", "Òpera"),
                 new MusicalGenre(4, "Blues", "Blues", "Blues"),
                 new MusicalGenre(5, "Canto Gregoriano", "Gregorian chant", "Cant gregorià")
            );

            // Rooms
            modelBuilder.Entity<Room>().HasData(

                new Room(1, "Paraninfo", 1.19m, 8.5m, 0.24m),
                new Room(2, "Lonja", 3.08m, 13.5m, 0.18m),
                new Room(3, "Torrent", 1.87m, 6m, 0.18m),
                new Room(4, "Principal", 0.49m, 3.5m, 0.02m)
            );

            // Survey
            modelBuilder.Entity<Survey>().HasData(

                new Survey(1, "Flamenco (Calmado)", "Flamenco (Relaxed)","Flamenc (Relaxat)", 1),
                new Survey(2, "Flamenco (Energético)", "Flamenco (Intense)", "Flamenc (Energètic)", 1),

                new Survey(3, "Piano (Animado)", "Piano (Lively)", "Piano (Animat)", 2),
                new Survey(4, "Piano (Triste)", "Piano (Sad)", "Piano (Trist)", 2),

                new Survey(5, "Ópera (Solo soprano)", "Opera (Soprano solo)", "Òpera (Només soprano)", 3),
                new Survey(6, "Ópera (Soprano acompañada)","Opera (Accompanied soprano)", "Òpera (Soprano amb acompanyament)", 3),

                new Survey(7, "Blues (Solo armónica)","Blues (Harmonica solo)", "Blues (Solo harmònica)", 4),
                new Survey(8, "Blues (Voz + Guitarra)","Blues (Voice + Guitar)", "Blues (Veu i guitarra)", 4),

                new Survey(9, "Canto gregoriano (Coro masculino)", "Gregorian chant (Male chorus)", "Cant gregorià (Cor masculí)", 5),
                new Survey(10, "Canto gregoriano (Niño)", "Gregorian chant (Child)", "Cant gregorià (Xiquet)", 5)

            );

            // Audios
            modelBuilder.Entity<Audio>().HasData(

                new Audio(1, 1, "flamenco-relaxed/1.mp3", 1),
                new Audio(2, 1, "flamenco-relaxed/2.mp3", 2),
                new Audio(3, 1, "flamenco-relaxed/3.mp3", 3),
                new Audio(4, 1, "flamenco-relaxed/4.mp3", 4),

                new Audio(5, 2, "flamenco-intense/2.mp3", 1),
                new Audio(6, 2, "flamenco-intense/3.mp3", 2),
                new Audio(7, 2, "flamenco-intense/4.mp3", 3),
                new Audio(8, 2, "flamenco-intense/1.mp3", 4),



                new Audio(9, 3, "piano-happy/1.mp3", 1),
                new Audio(10, 3, "piano-happy/4.mp3", 2),
                new Audio(11, 3, "piano-happy/2.mp3", 3),
                new Audio(12, 3, "piano-happy/3.mp3", 4),

                new Audio(13, 4, "piano-sad/4.mp3", 1),
                new Audio(14, 4, "piano-sad/3.mp3", 2),
                new Audio(15, 4, "piano-sad/1.mp3", 3),
                new Audio(16, 4, "piano-sad/2.mp3", 4),



                new Audio(17, 5, "opera-solo/4.mp3", 1),
                new Audio(18, 5, "opera-solo/2.mp3", 2),
                new Audio(19, 5, "opera-solo/3.mp3", 3),
                new Audio(20, 5, "opera-solo/1.mp3", 4),

                new Audio(21, 6, "opera-accompagnato/3.mp3", 1),
                new Audio(22, 6, "opera-accompagnato/1.mp3", 2),
                new Audio(23, 6, "opera-accompagnato/4.mp3", 3),
                new Audio(24, 6, "opera-accompagnato/2.mp3", 4),



                new Audio(25, 7, "blues-harmonica/2.mp3", 1),
                new Audio(26, 7, "blues-harmonica/1.mp3", 2),
                new Audio(27, 7, "blues-harmonica/3.mp3", 3),
                new Audio(28, 7, "blues-harmonica/4.mp3", 4),

                new Audio(29, 8, "blues-voice-guitar/4.mp3", 1),
                new Audio(30, 8, "blues-voice-guitar/3.mp3", 2),
                new Audio(31, 8, "blues-voice-guitar/2.mp3", 3),
                new Audio(32, 8, "blues-voice-guitar/1.mp3", 4),



                new Audio(33, 9, "gregorian-male/1.mp3", 1),
                new Audio(34, 9, "gregorian-male/3.mp3", 2),
                new Audio(35, 9, "gregorian-male/2.mp3", 3),
                new Audio(36, 9, "gregorian-male/4.mp3", 4),

                new Audio(37, 10, "gregorian-female/2.mp3", 1),
                new Audio(38, 10, "gregorian-female/3.mp3", 2),
                new Audio(39, 10, "gregorian-female/4.mp3", 3),
                new Audio(40, 10, "gregorian-female/1.mp3", 4)
            );

            // DATA FOR TRAINING PREDICTION MODELS

            // Add users
            modelBuilder.Entity<User>().HasData(
                  new User(Guid.Parse("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), PreferredLanguage.En),
                  new User(Guid.Parse("080513d6-4487-411d-bbf8-168bdcc6eed7"), PreferredLanguage.En)
            );

            // Add UserSurvey participations
            modelBuilder.Entity<UserSurvey>().HasData(
                // User 1 - Surveys 1-10
                CreateUserSurvey(Guid.Parse("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 1,
                    new DateTime(2026, 3, 30, 16, 1, 0, 982),
                    new DateTime(2026, 3, 30, 16, 2, 15, 545)),
                CreateUserSurvey(Guid.Parse("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 2,
                    new DateTime(2026, 3, 28, 18, 6, 16, 463),
                    new DateTime(2026, 3, 30, 16, 0, 54, 990)),
                CreateUserSurvey(Guid.Parse("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 3,
                    new DateTime(2026, 3, 28, 17, 36, 13, 805),
                    new DateTime(2026, 3, 28, 17, 38, 18, 245)),
                CreateUserSurvey(Guid.Parse("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 4,
                    new DateTime(2026, 3, 28, 17, 59, 22, 155),
                    new DateTime(2026, 3, 28, 18, 2, 22, 859)),
                CreateUserSurvey(Guid.Parse("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 5,
                    new DateTime(2026, 3, 30, 16, 3, 27, 449),
                    new DateTime(2026, 3, 30, 16, 4, 25, 970)),
                CreateUserSurvey(Guid.Parse("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 6,
                    new DateTime(2026, 3, 30, 16, 2, 21, 449),
                    new DateTime(2026, 3, 30, 16, 3, 23, 372)),
                CreateUserSurvey(Guid.Parse("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 7,
                    new DateTime(2026, 3, 28, 17, 47, 6, 907),
                    new DateTime(2026, 3, 28, 17, 49, 48, 191)),
                CreateUserSurvey(Guid.Parse("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 8,
                    new DateTime(2026, 3, 28, 17, 57, 47, 126),
                    new DateTime(2026, 3, 28, 17, 58, 58, 355)),
                CreateUserSurvey(Guid.Parse("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 9,
                    new DateTime(2026, 3, 28, 18, 4, 51, 62),
                    new DateTime(2026, 3, 28, 18, 6, 2, 401)),
                CreateUserSurvey(Guid.Parse("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 10,
                    new DateTime(2026, 3, 28, 18, 3, 8, 659),
                    new DateTime(2026, 3, 28, 18, 4, 42, 251)),

                // User 2 - Surveys 1-10 (with April dates)
                CreateUserSurvey(Guid.Parse("080513d6-4487-411d-bbf8-168bdcc6eed7"), 1,
                    new DateTime(2026, 4, 30, 16, 1, 0, 982),
                    new DateTime(2026, 4, 30, 16, 2, 15, 545)),
                CreateUserSurvey(Guid.Parse("080513d6-4487-411d-bbf8-168bdcc6eed7"), 2,
                    new DateTime(2026, 4, 28, 18, 6, 16, 463),
                    new DateTime(2026, 4, 30, 16, 0, 54, 990)),
                CreateUserSurvey(Guid.Parse("080513d6-4487-411d-bbf8-168bdcc6eed7"), 3,
                    new DateTime(2026, 4, 28, 17, 36, 13, 805),
                    new DateTime(2026, 4, 28, 17, 38, 18, 245)),
                CreateUserSurvey(Guid.Parse("080513d6-4487-411d-bbf8-168bdcc6eed7"), 4,
                    new DateTime(2026, 4, 28, 17, 59, 22, 155),
                    new DateTime(2026, 4, 28, 18, 2, 22, 859)),
                CreateUserSurvey(Guid.Parse("080513d6-4487-411d-bbf8-168bdcc6eed7"), 5,
                    new DateTime(2026, 4, 30, 16, 3, 27, 449),
                    new DateTime(2026, 4, 30, 16, 4, 25, 970)),
                CreateUserSurvey(Guid.Parse("080513d6-4487-411d-bbf8-168bdcc6eed7"), 6,
                    new DateTime(2026, 4, 30, 16, 2, 21, 449),
                    new DateTime(2026, 4, 30, 16, 3, 23, 372)),
                CreateUserSurvey(Guid.Parse("080513d6-4487-411d-bbf8-168bdcc6eed7"), 7,
                    new DateTime(2026, 4, 28, 17, 47, 6, 907),
                    new DateTime(2026, 4, 28, 17, 49, 48, 191)),
                CreateUserSurvey(Guid.Parse("080513d6-4487-411d-bbf8-168bdcc6eed7"), 8,
                    new DateTime(2026, 4, 28, 17, 57, 47, 126),
                    new DateTime(2026, 4, 28, 17, 58, 58, 355)),
                CreateUserSurvey(Guid.Parse("080513d6-4487-411d-bbf8-168bdcc6eed7"), 9,
                    new DateTime(2026, 4, 28, 18, 4, 51, 62),
                    new DateTime(2026, 4, 28, 18, 6, 2, 401)),
                CreateUserSurvey(Guid.Parse("080513d6-4487-411d-bbf8-168bdcc6eed7"), 10,
                    new DateTime(2026, 4, 28, 18, 3, 8, 659),
                    new DateTime(2026, 4, 28, 18, 4, 42, 251))
            );

            // Add rankings (UserSurveyRanking)
            // User 1
            AddRankingsForUser(modelBuilder, Guid.Parse("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 1,
                new Dictionary<int, int> { { 1, 2 }, { 2, 3 }, { 3, 1 }, { 4, 4 } });
            AddRankingsForUser(modelBuilder, Guid.Parse("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 2,
                new Dictionary<int, int> { { 5, 1 }, { 6, 2 }, { 7, 3 }, { 8, 4 } });
            AddRankingsForUser(modelBuilder, Guid.Parse("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 3,
                new Dictionary<int, int> { { 9, 1 }, { 10, 3 }, { 11, 2 }, { 12, 4 } });
            AddRankingsForUser(modelBuilder, Guid.Parse("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 4,
                new Dictionary<int, int> { { 13, 3 }, { 14, 2 }, { 15, 1 }, { 16, 4 } });
            AddRankingsForUser(modelBuilder, Guid.Parse("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 5,
                new Dictionary<int, int> { { 17, 2 }, { 18, 3 }, { 19, 1 }, { 20, 4 } });
            AddRankingsForUser(modelBuilder, Guid.Parse("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 6,
                new Dictionary<int, int> { { 21, 2 }, { 22, 3 }, { 23, 1 }, { 24, 4 } });
            AddRankingsForUser(modelBuilder, Guid.Parse("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 7,
                new Dictionary<int, int> { { 25, 1 }, { 26, 3 }, { 27, 2 }, { 28, 4 } });
            AddRankingsForUser(modelBuilder, Guid.Parse("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 8,
                new Dictionary<int, int> { { 29, 1 }, { 30, 3 }, { 31, 2 }, { 32, 4 } });
            AddRankingsForUser(modelBuilder, Guid.Parse("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 9,
                new Dictionary<int, int> { { 33, 3 }, { 34, 1 }, { 35, 2 }, { 36, 4 } });
            AddRankingsForUser(modelBuilder, Guid.Parse("548a6f59-4d37-4a46-8cf9-f297699a4ee3"), 10,
                new Dictionary<int, int> { { 37, 3 }, { 38, 1 }, { 39, 2 }, { 40, 4 } });

            // User 2
            AddRankingsForUser(modelBuilder, Guid.Parse("080513d6-4487-411d-bbf8-168bdcc6eed7"), 1,
                new Dictionary<int, int> { { 1, 1 }, { 2, 3 }, { 3, 4 }, { 4, 2 } });
            AddRankingsForUser(modelBuilder, Guid.Parse("080513d6-4487-411d-bbf8-168bdcc6eed7"), 2,
                new Dictionary<int, int> { { 5, 1 }, { 6, 4 }, { 7, 2 }, { 8, 3 } });
            AddRankingsForUser(modelBuilder, Guid.Parse("080513d6-4487-411d-bbf8-168bdcc6eed7"), 3,
                new Dictionary<int, int> { { 9, 2 }, { 10, 4 }, { 11, 3 }, { 12, 1 } });
            AddRankingsForUser(modelBuilder, Guid.Parse("080513d6-4487-411d-bbf8-168bdcc6eed7"), 4,
                new Dictionary<int, int> { { 13, 2 }, { 14, 1 }, { 15, 3 }, { 16, 4 } });
            AddRankingsForUser(modelBuilder, Guid.Parse("080513d6-4487-411d-bbf8-168bdcc6eed7"), 5,
                new Dictionary<int, int> { { 17, 3 }, { 18, 1 }, { 19, 2 }, { 20, 4 } });
            AddRankingsForUser(modelBuilder, Guid.Parse("080513d6-4487-411d-bbf8-168bdcc6eed7"), 6,
                new Dictionary<int, int> { { 21, 4 }, { 22, 2 }, { 23, 1 }, { 24, 3 } });
            AddRankingsForUser(modelBuilder, Guid.Parse("080513d6-4487-411d-bbf8-168bdcc6eed7"), 7,
                new Dictionary<int, int> { { 25, 3 }, { 26, 2 }, { 27, 1 }, { 28, 4 } });
            AddRankingsForUser(modelBuilder, Guid.Parse("080513d6-4487-411d-bbf8-168bdcc6eed7"), 8,
                new Dictionary<int, int> { { 29, 1 }, { 30, 4 }, { 31, 3 }, { 32, 2 } });
            AddRankingsForUser(modelBuilder, Guid.Parse("080513d6-4487-411d-bbf8-168bdcc6eed7"), 9,
                new Dictionary<int, int> { { 33, 3 }, { 34, 1 }, { 35, 2 }, { 36, 4 } });
            AddRankingsForUser(modelBuilder, Guid.Parse("080513d6-4487-411d-bbf8-168bdcc6eed7"), 10,
                new Dictionary<int, int> { { 37, 3 }, { 38, 2 }, { 39, 1 }, { 40, 4 } });
        }

        // Helper methods
        private UserSurvey CreateUserSurvey(Guid userId, int surveyId, DateTime startedAt, DateTime completedAt)
        {
            var userSurvey = new UserSurvey(userId, surveyId);
            // You'll need to make the Start method accessible or use reflection
            // Or create a public constructor for seed data
            return userSurvey;
        }

        private void AddRankingsForUser(ModelBuilder modelBuilder, Guid userId, int surveyId, Dictionary<int, int> rankings)
        {
            foreach (var (audioId, position) in rankings)
            {
                modelBuilder.Entity<UserSurveyRanking>().HasData(
                    new UserSurveyRanking(userId, surveyId, audioId, position)
                );
            }
        }
    }
}
