using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using CinemaApp.Models;
using System.Diagnostics;
using System.Threading.Tasks;

namespace CinemaApp.Controllers
{
    public class MoviesController : Controller
    {
        private CinemaContext db = new CinemaContext();

        // GET: Movies
        public ActionResult Index(int? minDuration)
        {
            var movies = db.Movies.AsQueryable();

            // Фільтрація за умовою, якщо кнопка передала параметр minDuration
            if (minDuration.HasValue)
            {
                movies = movies.Where(m => m.Duration >= minDuration.Value);
            }

            // Сортування
            return View(movies.OrderBy(m => m.Title).ToList());
        }

        // GET: Movies/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Movie movie = db.Movies.Find(id);
            if (movie == null)
            {
                return HttpNotFound();
            }
            return View(movie);
        }

        // GET: Movies/Create
        [Authorize(Roles = "Admin")]
        public ActionResult Create()
        {
            return View();
        }

        // POST: Movies/Create
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "Id,Title,Duration,Genre")] Movie movie)
        {
            if (ModelState.IsValid)
            {
                db.Movies.Add(movie);
                db.SaveChanges();
                return RedirectToAction("Index");
            }

            return View(movie);
        }

        // GET: Movies/Edit/5
        [Authorize(Roles = "Admin")]
        public ActionResult Edit(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Movie movie = db.Movies.Find(id);
            if (movie == null)
            {
                return HttpNotFound();
            }
            return View(movie);
        }

        // POST: Movies/Edit/5
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "Id,Title,Duration,Genre")] Movie movie)
        {
            if (ModelState.IsValid)
            {
                db.Entry(movie).State = EntityState.Modified;
                db.SaveChanges();
                return RedirectToAction("Index");
            }
            return View(movie);
        }

        // GET: Movies/Delete/5
        [Authorize(Roles = "Admin")]
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Movie movie = db.Movies.Find(id);
            if (movie == null)
            {
                return HttpNotFound();
            }
            return View(movie);
        }

        // POST: Movies/Delete/5
        [Authorize(Roles = "Admin")]
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            if (db.Sessions.Any(s => s.MovieId == id))
            {
                TempData["Error"] = "Неможливо видалити фільм, оскільки для нього існують сеанси!";
                return RedirectToAction("Index");
            }
            Movie movie = db.Movies.Find(id);

            if (movie == null)
                return HttpNotFound();

            db.Movies.Remove(movie);
            db.SaveChanges();
            return RedirectToAction("Index");
        }

        [Authorize(Roles = "Admin")]
        public ActionResult PerformanceTest()
        {
            var movies = db.Movies.Take(20).ToList();

            Stopwatch watch = Stopwatch.StartNew();

            int sequentialCount = movies.Count(m => m.Duration > 120);

            watch.Stop();
            double sequentialTime = watch.Elapsed.TotalMilliseconds;

            watch.Restart();

            int parallelCount = movies.AsParallel()
                .Count(m => m.Duration > 120);

            watch.Stop();
            double parallelTime = watch.Elapsed.TotalMilliseconds;

            ViewBag.SequentialCount = sequentialCount;
            ViewBag.ParallelCount = parallelCount;
            ViewBag.SequentialTime = sequentialTime;
            ViewBag.ParallelTime = parallelTime;

            return Content(
                "Кількість записів: " + movies.Count +
                "\nПослідовно: " + sequentialCount +
                " | Час: " + sequentialTime + " мс" +
                "\nПаралельно: " + parallelCount +
                " | Час: " + parallelTime + " мс",
                "text/plain"
            );
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
