using Moonwell.GameRun;

namespace Moonwell.Build.Tests
{
    /// <summary>
    /// How the runner tells its own processes of the game's name from a second game: faked lists of processes, so no game starts. A process
    /// of the run's own job, one a process of ours started, and one that came and went is never another game; one that started before the
    /// run's game, or that stays with no tie to ours, is.
    /// </summary>
    public sealed class OtherGameTests
    {
        private const int Game = 100;
        private static readonly DateTime Begin = new(2026, 12, 19, 10, 0, 0, DateTimeKind.Utc);

        private static OtherGameCheck Make()
        {
            return new OtherGameCheck(Game, Begin);
        }

        private static SeenProcess Seen(int id, int? parent = null, double secondsAfterBegin = 1, string? path = @"C:\Games\Warcraft III\_retail_\x86_64\Warcraft III.exe")
        {
            return new SeenProcess(id, parent, Begin.AddSeconds(secondsAfterBegin), path);
        }

        [Fact]
        public void the_game_and_the_processes_of_its_job_are_never_another_game()
        {
            var look = Make().Look(new[] { Seen(Game, 7), Seen(101, Game), Seen(102, 555) }, new[] { Game, 101, 102 });

            Assert.False(look.Another);
            Assert.Empty(look.Notes);
        }

        [Fact]
        public void a_process_the_job_gained_after_the_list_was_read_is_ours_by_its_parent()
        {
            var look = Make().Look(new[] { Seen(Game, 7), Seen(103, Game) }, new[] { Game });

            Assert.False(look.Another);
            Assert.Contains(look.Notes, note => note.Contains("started by one of the run's own") && note.Contains("process 103, parent 100"));
        }

        [Fact]
        public void a_process_started_by_a_child_of_ours_is_ours_whatever_order_the_list_gives()
        {
            var check = Make();
            var look = check.Look(new[] { Seen(105, 104), Seen(104, Game) }, new[] { Game });

            Assert.False(look.Another);
            Assert.Equal(2, look.Notes.Count);

            // Known from then on: said once, and still ours when it is alone in a later look.
            var later = check.Look(new[] { Seen(105, 104) }, new[] { Game });
            Assert.False(later.Another);
            Assert.Empty(later.Notes);
        }

        [Fact]
        public void a_process_of_the_job_that_ended_but_is_still_listed_is_ours_at_a_later_look()
        {
            var check = Make();
            check.Look(new[] { Seen(Game), Seen(110, Game) }, new[] { Game, 110 });

            var look = check.Look(new[] { Seen(Game), new SeenProcess(110, null, null, null) }, new[] { Game });

            Assert.False(look.Another);
            Assert.Empty(look.Notes);
        }

        [Fact]
        public void a_process_that_started_before_the_runs_game_is_another_game_at_once_whatever_it_is_tied_to()
        {
            var look = Make().Look(new[] { Seen(Game), Seen(200, 999, secondsAfterBegin: -5) }, new[] { Game });

            Assert.True(look.Another);
            Assert.Contains(look.Notes, note => note.Contains("started before this run's game") && note.Contains("process 200"));
        }

        [Fact]
        public void a_process_a_moment_after_the_game_whose_parent_is_the_game_is_ours()
        {
            var look = Make().Look(new[] { Seen(Game), Seen(201, Game, secondsAfterBegin: 2) }, new[] { Game });

            Assert.False(look.Another);
        }

        [Fact]
        public void a_process_tied_to_nothing_of_ours_that_started_after_it_is_not_counted_at_its_first_sight_and_is_at_the_second()
        {
            var check = Make();
            var first = check.Look(new[] { Seen(Game), Seen(300, 555) }, new[] { Game });
            Assert.False(first.Another);
            Assert.Contains(first.Notes, note => note.Contains("counts as another game if it is still there at the next look") && note.Contains("process 300, parent 555"));

            var second = check.Look(new[] { Seen(Game), Seen(300, 555) }, new[] { Game });
            Assert.True(second.Another);
            Assert.Contains(second.Notes, note => note.Contains("two looks in a row"));
        }

        [Fact]
        public void a_process_tied_to_nothing_that_is_gone_at_the_next_look_is_never_another_game()
        {
            var check = Make();
            check.Look(new[] { Seen(Game), Seen(301, 555) }, new[] { Game });

            var second = check.Look(new[] { Seen(Game) }, new[] { Game });
            var third = check.Look(new[] { Seen(Game) }, new[] { Game });

            Assert.False(second.Another);
            Assert.Contains(second.Notes, note => note.Contains("process 301") && note.Contains("is gone"));
            Assert.False(third.Another);
            Assert.Empty(third.Notes);
        }

        [Fact]
        public void a_process_that_comes_back_under_the_same_id_after_a_gap_starts_its_wait_again()
        {
            var check = Make();
            check.Look(new[] { Seen(302, 555) }, new[] { Game });
            check.Look(new[] { Seen(Game) }, new[] { Game });

            var look = check.Look(new[] { Seen(302, 555) }, new[] { Game });

            Assert.False(look.Another);
        }

        [Fact]
        public void an_id_reused_by_a_later_process_does_not_make_the_one_before_it_stay()
        {
            var check = Make();
            check.Look(new[] { Seen(303, 555, secondsAfterBegin: 1) }, new[] { Game });

            var look = check.Look(new[] { Seen(303, 556, secondsAfterBegin: 3) }, new[] { Game });

            Assert.False(look.Another);
        }

        [Fact]
        public void a_process_whose_start_and_parent_are_not_known_is_treated_as_tied_to_nothing()
        {
            var check = Make();
            var first = check.Look(new[] { new SeenProcess(304, null, null, null) }, new[] { Game });
            var second = check.Look(new[] { new SeenProcess(304, null, null, null) }, new[] { Game });

            Assert.False(first.Another);
            Assert.True(second.Another);
            Assert.Contains(first.Notes, note => note.Contains("process 304, parent not known, started not known, path not known"));
        }

        [Fact]
        public void the_line_that_names_a_process_gives_its_id_parent_start_and_path()
        {
            var process = new SeenProcess(9384, 4242, new DateTime(2026, 12, 17, 9, 5, 7, 123, DateTimeKind.Utc), @"C:\Program Files (x86)\Warcraft III\_retail_\x86_64\Warcraft III.exe", "Battle.net");

            Assert.Equal(
                @"process 9384, parent 4242 (Battle.net), started 09:05:07.123Z, path C:\Program Files (x86)\Warcraft III\_retail_\x86_64\Warcraft III.exe",
                process.Describe());
        }

        [Fact]
        public void the_checks_own_game_is_never_looked_at_as_another_when_the_list_names_it_alone()
        {
            var look = Make().Look(new[] { Seen(Game) }, Array.Empty<int>());

            Assert.False(look.Another);
        }
    }
}
