using Clutchova.Models;
using Microsoft.EntityFrameworkCore;

namespace Clutchova.Data
{
    public static class CoachingSeedData
    {
        public static void Seed(ModelBuilder builder)
        {
            var games = new[]
            {
                new Game
                {
                    Id = 1,
                    Name = "Fortnite",
                    Icon = "🎮"
                },
                new Game
                {
                    Id = 2,
                    Name = "Call of Duty",
                    Icon = "🎯"
                },
                new Game
                {
                    Id = 3,
                    Name = "Call of Duty: Mobile",
                    Icon = "📱"
                },
                new Game
                {
                    Id = 4,
                    Name = "Valorant",
                    Icon = "⚡"
                },
                new Game
                {
                    Id = 5,
                    Name = "EA Sports FC",
                    Icon = "⚽"
                },
                new Game
                {
                    Id = 6,
                    Name = "Rocket League",
                    Icon = "🚗"
                },
                new Game
                {
                    Id = 7,
                    Name = "Counter-Strike 2",
                    Icon = "🏆"
                },
                new Game
                {
                    Id = 8,
                    Name = "Clash Royale",
                    Icon = "👑"
                }
            };

            builder.Entity<Game>().HasData(games);

            var categories = new List<CoachingCategory>();

            var specializations =
                new List<CoachingSpecialization>();

            int categoryId = 1;
            int specializationId = 1;

            void AddCategory(
                int gameId,
                string categoryName,
                params string[] modes)
            {
                int id = categoryId++;

                categories.Add(new CoachingCategory
                {
                    Id = id,
                    GameId = gameId,
                    Name = categoryName
                });

                foreach (var mode in modes)
                {
                    specializations.Add(
                        new CoachingSpecialization
                        {
                            Id = specializationId++,
                            CoachingCategoryId = id,
                            Name = mode
                        });
                }
            }

            // FORTNITE

            AddCategory(1, "Battle Royale (Competitive)",
                "Fighter",
                "IGL",
                "VOD Review",
                "Tournament Preparation",
                "Endgame Strategies");

            AddCategory(1, "Creative",
                "Zone Wars",
                "Box Fights",
                "Pillars",
                "Realistics",
                "Build Fights",
                "Piece Control",
                "Aim and Mechanics");

            AddCategory(1, "Zero Build",
                "Competitive Zero Build",
                "Aim and Positioning",
                "Movement and Rotations");

            // CALL OF DUTY

            AddCategory(2, "Multiplayer",
                "Ranked",
                "Movement",
                "Sniping",
                "Aim and Gunskill");

            AddCategory(2, "Warzone",
                "Battle Royale",
                "Competitive",
                "Rotations",
                "Movement");

            // CALL OF DUTY MOBILE

            AddCategory(3, "Multiplayer",
                "Ranked",
                "Gunsmith",
                "Movement",
                "Aim and Gunskill");

            AddCategory(3, "Battle Royale",
                "Competitive",
                "Movement",
                "Positioning");

            // VALORANT

            AddCategory(4, "Competitive",
                "Ranked",
                "Aim",
                "Agents",
                "Utility",
                "Game Sense",
                "IGL");

            // EA SPORTS FC

            AddCategory(5, "Ultimate Team",
                "Rivals",
                "Champions",
                "Defending",
                "Attacking",
                "Formations");

            AddCategory(5, "Competitive",
                "Tactics",
                "Skill Moves");

            // ROCKET LEAGUE

            AddCategory(6, "Competitive",
                "1v1",
                "2v2",
                "3v3",
                "Rotations");

            AddCategory(6, "Mechanics",
                "Freestyle",
                "Aerial Mechanics",
                "Dribbling");

            // COUNTER-STRIKE 2

            AddCategory(7, "Competitive",
                "Premier",
                "FACEIT",
                "Aim",
                "Utility",
                "IGL",
                "Team Strategies");

            // CLASH ROYALE

            AddCategory(8, "Competitive",
                "Ladder",
                "Path of Legends",
                "Tournament Preparation",
                "Gameplay / VOD Review");

            AddCategory(8, "Deck Strategy",
                "Deck Building",
                "Matchup Analysis",
                "Elixir Management",
                "Card Cycle",
                "Counter-Pushing");

            builder.Entity<CoachingCategory>()
                .HasData(categories.ToArray());

            builder.Entity<CoachingSpecialization>()
                .HasData(specializations.ToArray());
        }
    }
} 