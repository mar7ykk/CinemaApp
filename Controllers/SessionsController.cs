using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;
using CinemaApp.Models;

namespace CinemaApp.Controllers
{
    public class SessionsController : Controller
    {
        private CinemaContext db = new CinemaContext();

        // GET: Sessions
        public ActionResult Index(bool onlyFuture = false)
        {
            // зв'язуємо сеанс із конкретним фільмом та залом
            var sessions = db.Sessions
                             .Include(s => s.Movie)
                             .Include(s => s.Hall)
                             .OrderBy(s => s.Date)
                             .ThenBy(s => s.StartTime)
                             .AsQueryable();

            if (onlyFuture)
            {
                sessions = sessions.Where(s => s.Date >= DateTime.Today);
            }

            return View(sessions);
        }

        private string CalculateEndTime(string startTime, int? movieId)
        {
            Movie movie = db.Movies.Find(movieId);

            if (movie == null || !TimeSpan.TryParse(startTime, out TimeSpan start))
                return null;

            DateTime end = DateTime.Today.Add(start).AddMinutes(movie.Duration);

            return end.ToString("HH:mm");
        }
        private bool IsHallBusy(Session session)
        {
            if (!session.HallId.HasValue ||
                !TimeSpan.TryParse(session.StartTime, out TimeSpan start) ||
                !TimeSpan.TryParse(session.EndTime, out TimeSpan end))
                return false;

            DateTime newStart = session.Date.Date.Add(start);
            DateTime newEnd = session.Date.Date.Add(end);

            if (newEnd <= newStart)
                newEnd = newEnd.AddDays(1);

            // Отримуємо сеанси цього залу за сусідні дати
            var sessions = db.Sessions
                .Where(s => s.HallId == session.HallId &&
                            s.Id != session.Id &&
                            s.Date >= DbFunctions.AddDays(session.Date, -1) &&
                            s.Date < DbFunctions.AddDays(session.Date, 2))
                .ToList();

            foreach (var s in sessions)
            {
                if (!TimeSpan.TryParse(s.StartTime, out TimeSpan oldStart) ||
                    !TimeSpan.TryParse(s.EndTime, out TimeSpan oldEnd))
                    continue;

                DateTime existingStart = s.Date.Date.Add(oldStart);
                DateTime existingEnd = s.Date.Date.Add(oldEnd);

                if (existingEnd <= existingStart)
                    existingEnd = existingEnd.AddDays(1);

                // Перевіряємо перетин проміжків часу
                if (newStart < existingEnd && newEnd > existingStart)
                    return true;
            }

            return false;
        }

        // GET: Sessions/Create
        [Authorize(Roles = "Admin")]
        public ActionResult Create()
        {
            // Готуємо випадаючі списки фільмів і залів для створення сеансу
            ViewBag.MovieId = new SelectList(db.Movies, "Id", "Title");
            ViewBag.HallId = new SelectList(db.Halls, "Id", "Name");
            return View();
        }

        // POST: Sessions/Create
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create([Bind(Include = "Id,StartTime,Date,MovieId,HallId")] Session session)
        {
            session.EndTime = CalculateEndTime(session.StartTime, session.MovieId);

            if (session.EndTime == null)
                ModelState.AddModelError("", "Перевірте фільм або час початку сеансу!");

            if (session.EndTime != null && IsHallBusy(session))
            {
                ModelState.AddModelError("", "Цей зал уже зайнятий у вибраний час. Оберіть інший час або зал.");
            }

            if (ModelState.IsValid)
            {
                db.Sessions.Add(session);
                db.SaveChanges();
                return RedirectToAction("Index");
            }

            ViewBag.MovieId = new SelectList(db.Movies, "Id", "Title", session.MovieId);
            ViewBag.HallId = new SelectList(db.Halls, "Id", "Name", session.HallId);

            return View(session);
        }

        // GET: Sessions/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Session session = db.Sessions.Find(id);
            if (session == null)
            {
                return HttpNotFound();
            }
            return View(session);
        }

        // GET: Sessions/Edit/5
        [Authorize(Roles = "Admin")]
        public ActionResult Edit(int? id)
        {
            if (id == null)
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            Session session = db.Sessions.Find(id);

            if (session == null)
                return HttpNotFound();

            ViewBag.MovieId = new SelectList(db.Movies, "Id", "Title", session.MovieId);
            ViewBag.HallId = new SelectList(db.Halls, "Id", "Name", session.HallId);

            return View(session);
        }

        // POST: Sessions/Edit/5
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "Id,StartTime,Date,MovieId,HallId")] Session session)
        {
            session.EndTime = CalculateEndTime(session.StartTime, session.MovieId);

            // Перевіряємо правильність часу та фільму
            if (session.EndTime == null)
                ModelState.AddModelError("", "Перевірте фільм або час початку сеансу!");

            // Перевіряємо, чи не зайнятий зал
            if (session.EndTime != null && IsHallBusy(session))
                ModelState.AddModelError("", "Цей зал уже зайнятий у вибраний час! Оберіть інший час або зал.");

            Session existing = db.Sessions.Find(session.Id);

            if (existing == null)
                return HttpNotFound();

            // Перевіряємо, чи є квитки на сеанс
            if (db.Tickets.Any(t => t.SessionId == session.Id) &&
                (existing.MovieId != session.MovieId || existing.HallId != session.HallId))
            {
                ModelState.AddModelError("", "Не можна змінити фільм або зал, оскільки на сеанс уже є квитки!");
            }

            // Зберігаємо тільки тоді, коли немає жодної помилки
            if (ModelState.IsValid)
            {
                existing.StartTime = session.StartTime;
                existing.EndTime = session.EndTime;
                existing.Date = session.Date;
                existing.MovieId = session.MovieId;
                existing.HallId = session.HallId;

                db.SaveChanges();
                return RedirectToAction("Index");
            }

            ViewBag.MovieId = new SelectList(db.Movies, "Id", "Title", session.MovieId);
            ViewBag.HallId = new SelectList(db.Halls, "Id", "Name", session.HallId);

            return View(session);
        }

        // GET: Sessions/Delete/5
        [Authorize(Roles = "Admin")]
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Session session = db.Sessions.Find(id);
            if (session == null)
            {
                return HttpNotFound();
            }
            return View(session);
        }

        // POST: Sessions/Delete/5
        [Authorize(Roles = "Admin")]
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            if (db.Tickets.Any(t => t.SessionId == id))
            {
                TempData["Error"] = "Неможливо видалити сеанс, оскільки на нього є квитки!";
                return RedirectToAction("Index");
            }

            Session session = db.Sessions.Find(id);

            if (session == null)
                return HttpNotFound();

            try
            {
                db.Sessions.Remove(session);
                db.SaveChanges();
            }
            catch (System.Data.Entity.Infrastructure.DbUpdateException)
            {
                TempData["Error"] = "Неможливо видалити сеанс, оскільки з ним пов'язані записи!";
            }

            return RedirectToAction("Index");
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
