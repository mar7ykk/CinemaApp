using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Mvc;
using CinemaApp.Models;

namespace CinemaApp.Controllers
{
    public class Lab6Controller : Controller
    {
        string connection = @"Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=CinemaStore_Lab6;Integrated Security=True";

        // Завдання 1, 2, 4, 5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Run()
        {
            using (var context = new CinemaContext())
            {
                // Тимчасово використовуємо окреме підключення
                // до тестової бази через SQL
                List<Movie> allMovies = LoadMovies();

                var movies = allMovies
                    .OrderBy(m => m.Id)
                    .Take(20)
                    .ToList();

                Stopwatch watch = Stopwatch.StartNew();

                int sequential = movies.Count(m => m.Duration > 120);

                watch.Stop();
                double sequentialTime = watch.Elapsed.TotalMilliseconds;

                watch.Restart();

                int parallel = movies.AsParallel()
                    .Count(m => m.Duration > 120);

                watch.Stop();
                double parallelTime = watch.Elapsed.TotalMilliseconds;

                ViewBag.Small = new List<TestResult>
                {
                    new TestResult("LINQ", sequential, sequentialTime),
                    new TestResult("PLINQ", parallel, parallelTime)
                };

                watch.Restart();

                var sequentialAll = allMovies
                    .Where(m => m.Duration > 120)
                    .ToList();

                watch.Stop();
                double sequentialAllTime = watch.Elapsed.TotalMilliseconds;

                watch.Restart();

                var parallelAll = allMovies
                    .AsParallel()
                    .Where(m => m.Duration > 120)
                    .ToList();

                watch.Stop();
                double parallelAllTime = watch.Elapsed.TotalMilliseconds;

                ViewBag.Large = new List<TestResult>
                {
                    new TestResult("LINQ", sequentialAll.Count, sequentialAllTime),
                    new TestResult("PLINQ", parallelAll.Count, parallelAllTime)
                };

                ViewBag.Methods = CompareMethods(allMovies);
                ViewBag.SmallCount = movies.Count;
                ViewBag.LargeCount = allMovies.Count;
            }

            return View("Index");
        }

        public ActionResult Index()
        {
            return View();
        }

        // Завантаження фільмів із тестової бази
        private List<Movie> LoadMovies()
        {
            List<Movie> movies = new List<Movie>();

            using (SqlConnection db = new SqlConnection(connection))
            {
                db.Open();

                using (SqlCommand command = new SqlCommand(
                    "SELECT Id, Title, Genre, Duration FROM dbo.Movies", db))
                using (SqlDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        movies.Add(new Movie
                        {
                            Id = reader.GetInt32(0),
                            Title = reader.GetString(1),
                            Genre = reader.GetString(2),
                            Duration = reader.GetInt32(3)
                        });
                    }
                }
            }

            return movies;
        }

        // Завдання 3. Генерація тестових записів
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Generate()
        {
            using (SqlConnection db = new SqlConnection(connection))
            {
                db.Open();

                if (db.Database != "CinemaStore_Lab6")
                    throw new Exception("Це не тестова база");

                int total = (int)new SqlCommand(
                    "SELECT COUNT(*) FROM dbo.Movies", db).ExecuteScalar();

                int existingTests = (int)new SqlCommand(
                    "SELECT COUNT(*) FROM dbo.Movies WHERE Title LIKE 'LAB6[_]TEST[_]%'",
                    db).ExecuteScalar();

                int needed = Math.Max(0, 100000 - total);

                for (int i = 0; i < needed; i += 1000)
                {
                    DataTable table = new DataTable();
                    table.Columns.Add("Title", typeof(string));
                    table.Columns.Add("Genre", typeof(string));
                    table.Columns.Add("Duration", typeof(int));

                    for (int j = 0; j < Math.Min(1000, needed - i); j++)
                    {
                        int number = existingTests + i + j + 1;

                        table.Rows.Add(
                            "LAB6_TEST_" + number,
                            "Тестовий",
                            90 + number % 120
                        );
                    }

                    using (SqlBulkCopy bulk = new SqlBulkCopy(db))
                    {
                        bulk.DestinationTableName = "dbo.Movies";
                        bulk.ColumnMappings.Add("Title", "Title");
                        bulk.ColumnMappings.Add("Genre", "Genre");
                        bulk.ColumnMappings.Add("Duration", "Duration");
                        bulk.WriteToServer(table);
                    }
                }

                ViewBag.Message = "Усього фільмів: " +
                    new SqlCommand(
                        "SELECT COUNT(*) FROM dbo.Movies", db
                    ).ExecuteScalar();
            }

            return View("Index");
        }

        // Завдання 5. Порівняння технологій
        private List<TestResult> CompareMethods(List<Movie> movies)
        {
            List<TestResult> results = new List<TestResult>();
            Stopwatch watch = new Stopwatch();

            // PLINQ, 2 виконавці
            watch.Start();

            int count2 = movies.AsParallel()
                .WithDegreeOfParallelism(2)
                .Count(m => m.Duration > 120);

            watch.Stop();

            results.Add(new TestResult(
                "PLINQ (2)", count2, watch.Elapsed.TotalMilliseconds));

            // PLINQ, 4 виконавці
            watch.Restart();

            int count4 = movies.AsParallel()
                .WithDegreeOfParallelism(4)
                .Count(m => m.Duration > 120);

            watch.Stop();

            results.Add(new TestResult(
                "PLINQ (4)", count4, watch.Elapsed.TotalMilliseconds));

            // Thread
            int threadCount = 0;
            Thread[] threads = new Thread[4];

            watch.Restart();

            for (int i = 0; i < 4; i++)
            {
                int start = i * movies.Count / 4;
                int end = (i + 1) * movies.Count / 4;

                threads[i] = new Thread(() =>
                {
                    int localCount = 0;

                    for (int j = start; j < end; j++)
                    {
                        if (movies[j].Duration > 120)
                            localCount++;
                    }

                    Interlocked.Add(ref threadCount, localCount);
                });

                threads[i].Start();
            }

            foreach (Thread thread in threads)
                thread.Join();

            watch.Stop();

            results.Add(new TestResult(
                "Thread", threadCount, watch.Elapsed.TotalMilliseconds));

            // TPL
            int tplCount = 0;

            watch.Restart();

            Parallel.For(0, 4, i =>
            {
                int start = i * movies.Count / 4;
                int end = (i + 1) * movies.Count / 4;
                int localCount = 0;

                for (int j = start; j < end; j++)
                {
                    if (movies[j].Duration > 120)
                        localCount++;
                }

                Interlocked.Add(ref tplCount, localCount);
            });

            watch.Stop();

            results.Add(new TestResult(
                "TPL (Parallel.For)", tplCount,
                watch.Elapsed.TotalMilliseconds));

            return results;
        }

        public class TestResult
        {
            public string Name { get; set; }
            public int Count { get; set; }
            public double Time { get; set; }

            public TestResult(string name, int count, double time)
            {
                Name = name;
                Count = count;
                Time = time;
            }
        }
    }
}
