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
    public class SeatsController : Controller
    {
        private CinemaContext db = new CinemaContext();

        // GET: Seats
        public ActionResult Index(int? sessionId)
        {
            // Отримуємо всі сеанси
            var sessions = db.Sessions.ToList();

            // Створюємо випадаючий список
            ViewBag.SessionId = new SelectList(
                sessions.Select(s => new
                {
                    s.Id,
                    Info = s.Movie.Title + " | " +
                           s.Date.ToShortDateString() + " | " +
                           s.StartTime
                }),
                "Id", "Info", sessionId);

            // Якщо сеанс не вибраний, місця не показуємо
            if (sessionId == null)
                return View(new List<Seat>());

            // Знаходимо вибраний сеанс
            var session = db.Sessions.Find(sessionId);

            if (session == null)
                return HttpNotFound();

            // Отримуємо місця тільки із залу цього сеансу
            var seats = db.Seats
                .Where(s => s.HallId == session.HallId)
                .OrderBy(s => s.Row)
                .ThenBy(s => s.Number)
                .ToList();

            // Отримуємо зайняті місця саме цього сеансу
            ViewBag.OccupiedSeatIds = db.Tickets
                .Where(t => t.SessionId == sessionId &&
                            !t.IsCancelled &&
                            t.SeatId != null)
                .Select(t => t.SeatId.Value)
                .ToList();

            ViewBag.SelectedSession = session;

            return View(seats);
        }

        // GET: Seats/Details/5
        public ActionResult Details(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Seat seat = db.Seats.Find(id);
            if (seat == null)
            {
                return HttpNotFound();
            }
            return View(seat);
        }


        // GET: Seats/Edit/5
        [Authorize(Roles = "Admin")]
        public ActionResult Edit(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Seat seat = db.Seats.Find(id);
            if (seat == null)
            {
                return HttpNotFound();
            }
            return View(seat);
        }

        // POST: Seats/Edit/5
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit([Bind(Include = "Id,Row,Number,Type,IsOccupied")] Seat seat)
        {
            if (ModelState.IsValid)
            {
                db.Entry(seat).State = EntityState.Modified;
                db.SaveChanges();
                return RedirectToAction("Index");
            }
            return View(seat);
        }

        // GET: Seats/Delete/5
        [Authorize(Roles = "Admin")]
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Seat seat = db.Seats.Find(id);
            if (seat == null)
            {
                return HttpNotFound();
            }
            return View(seat);
        }

        // POST: Seats/Delete/5
        [Authorize(Roles = "Admin")]
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            Seat seat = db.Seats.Find(id);
            db.Seats.Remove(seat);
            db.SaveChanges();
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
