using CinemaApp.Models;
using System;
using System.Linq;
using System.Net;
using System.Web.Mvc;

namespace CinemaApp.Controllers
{
    public class HallsController : Controller
    {
        private CinemaContext db = new CinemaContext();

        // Список усіх залів
        public ActionResult Index()
        {
            return View(db.Halls.ToList());
        }

        // GET: Halls/Create
        [Authorize(Roles = "Admin")]
        public ActionResult Create()
        {
            return View();
        }

        // POST: Halls/Create
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(string name, int rows, int seatsPerRow)
        {
            if (string.IsNullOrWhiteSpace(name))
                ModelState.AddModelError("name", "Введіть назву залу!");

            if (rows < 1 || rows > 30)
                ModelState.AddModelError("rows", "Кількість рядів має бути від 1 до 30!");

            if (seatsPerRow < 1 || seatsPerRow > 30)
                ModelState.AddModelError("seatsPerRow", "Кількість місць у ряду має бути від 1 до 30!");

            if (!string.IsNullOrWhiteSpace(name) &&
                db.Halls.Any(h => h.Name == name.Trim()))
                ModelState.AddModelError("name", "Зал із такою назвою вже існує!");

            if (ModelState.IsValid)
            {
                using (var transaction = db.Database.BeginTransaction())
                {
                    try
                    {
                        Hall hall = new Hall { Name = name.Trim() };
                        db.Halls.Add(hall);
                        db.SaveChanges();

                        for (int row = 1; row <= rows; row++)
                        {
                            for (int number = 1; number <= seatsPerRow; number++)
                            {
                                db.Seats.Add(new Seat
                                {
                                    HallId = hall.Id,
                                    Row = row,
                                    Number = number,
                                });
                            }
                        }

                        db.SaveChanges();
                        transaction.Commit();

                        return RedirectToAction("Index");
                    }
                    catch (Exception)
                    {
                        transaction.Rollback();
                        ModelState.AddModelError("", "Не вдалося створити зал!");
                    }
                }
            }

            return View();
        }

        // GET: Halls/Delete/5
        [Authorize(Roles = "Admin")]
        public ActionResult Delete(int? id)
        {
            if (id == null)
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            Hall hall = db.Halls.Find(id);

            if (hall == null)
                return HttpNotFound();

            return View(hall);
        }

        // POST: Halls/Delete/5
        [Authorize(Roles = "Admin")]
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            Hall hall = db.Halls.Find(id);

            if (hall == null)
                return HttpNotFound();

            // Не видаляємо зал, якщо є сеанси або квитки
            if (db.Sessions.Any(s => s.HallId == id) ||
                db.Tickets.Any(t => t.Seat.HallId == id))
            {
                TempData["Error"] = "Неможливо видалити зал, оскільки з ним пов'язані сеанси або квитки!";
                return RedirectToAction("Index");
            }

            using (var transaction = db.Database.BeginTransaction())
            {
                try
                {
                    // Видаляємо місця залу
                    var seats = db.Seats.Where(s => s.HallId == id).ToList();
                    db.Seats.RemoveRange(seats);

                    // Видаляємо сам зал
                    db.Halls.Remove(hall);
                    db.SaveChanges();

                    transaction.Commit();
                }
                catch (System.Data.Entity.Infrastructure.DbUpdateException)
                {
                    transaction.Rollback();
                    TempData["Error"] = "Не вдалося видалити зал через обмеження бази даних!";
                }
            }

            return RedirectToAction("Index");
        }
    }
}