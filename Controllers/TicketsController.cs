using System;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;
using CinemaApp.Models;
using Microsoft.AspNet.Identity;

namespace CinemaApp.Controllers
{
    public class TicketsController : Controller
    {
        private CinemaContext db = new CinemaContext();

        // Списки для Create та Edit
        private void FillLists(Ticket ticket = null)
        {
            ViewBag.UserId = new SelectList(
                db.Users, "Id", "Name", ticket?.UserId);

            ViewBag.SessionId = new SelectList(
                db.Sessions.ToList().Select(s => new
                {
                    s.Id,
                    Info = (s.Movie?.Title ?? "Без фільму") +
                           " | " + s.Date.ToShortDateString() +
                           " | " + s.StartTime +
                           " | " + (s.Hall?.Name ?? "Без залу")
                }),
                "Id", "Info", ticket?.SessionId);

            ViewBag.SeatId = new SelectList(
                db.Seats.ToList().Select(s => new
                {
                    s.Id,
                    Info = "Зал " + s.HallId +
                           " | Ряд " + s.Row +
                           " | Місце " + s.Number
                }),
                "Id", "Info", ticket?.SeatId);
        }
        // GET: Tickets/GetSeats?sessionId=5
        [HttpGet]
        public ActionResult GetSeats(int sessionId)
        {
            var session = db.Sessions
                .Include(s => s.Hall)
                .FirstOrDefault(s => s.Id == sessionId);

            if (session == null || !session.HallId.HasValue)
                return HttpNotFound();

            var occupiedIds = db.Tickets
                .Where(t => t.SessionId == sessionId &&
                            !t.IsCancelled &&
                            t.SeatId.HasValue)
                .Select(t => t.SeatId.Value)
                .ToList();

            var seats = db.Seats
                .Where(s => s.HallId == session.HallId)
                .OrderBy(s => s.Row)
                .ThenBy(s => s.Number)
                .ToList()
                .Select(s => new
                {
                    s.Id,
                    s.Row,
                    s.Number,
                    Price = GetTicketPrice(s.Row),
                    Occupied = occupiedIds.Contains(s.Id)
                });

            return Json(new
            {
                Hall = session.Hall.Name,
                Seats = seats
            }, JsonRequestBehavior.AllowGet);
        }
        // Перевірка місця
        private void CheckSeat(Ticket ticket)
        {
            if (!ticket.SessionId.HasValue || !ticket.SeatId.HasValue)
                return;
            var session = db.Sessions.Find(ticket.SessionId);
            var seat = db.Seats.Find(ticket.SeatId);

            if (session == null || seat == null ||
                session.HallId != seat.HallId)
            {
                ModelState.AddModelError("SeatId",
                    "Місце не належить залу цього сеансу");
                return;
            }

            bool occupied = db.Tickets.Any(t =>
                t.Id != ticket.Id &&
                t.SessionId == ticket.SessionId &&
                t.SeatId == ticket.SeatId &&
                !t.IsCancelled);

            if (occupied)
            {
                ModelState.AddModelError("SeatId",
                    "Це місце вже зайняте на цьому сеансі");
            }
        }
        // Тестова оплата власного квитка
        [HttpPost]
        [Authorize(Roles = "User")]
        [ValidateAntiForgeryToken]
        public ActionResult PayTicket(int id)
        {
            int userId = int.Parse(User.Identity.GetUserId());

            Ticket ticket = db.Tickets.FirstOrDefault(t =>
                t.Id == id && t.UserId == userId);

            if (ticket == null)
                return HttpNotFound();

            if (ticket.IsCancelled || ticket.IsPaid)
            {
                TempData["Error"] = "Цей квиток неможливо оплатити!";
                return RedirectToAction("MyTicket");
            }

            ticket.IsPaid = true;
            db.SaveChanges();

            TempData["Success"] = "Тестову оплату успішно виконано!";
            return RedirectToAction("MyTicket");
        }
        // Квитки поточного користувача
        [Authorize(Roles = "User")]
        public ActionResult MyTicket()
        {
            int userId = int.Parse(User.Identity.GetUserId());

            var tickets = db.Tickets
                .Include(t => t.Session.Movie)
                .Include(t => t.Seat)
                .Where(t => t.UserId == userId)
                .OrderByDescending(t => t.Id)
                .ToList();

            return View(tickets);
        }

        // Сторінка купівлі квитка
        [HttpGet]
        [Authorize(Roles = "User")]
        public ActionResult BuyTicket()
        {
            ViewBag.SessionId = new SelectList(
                db.Sessions
                  .Include(s => s.Movie)
                  .Include(s => s.Hall)
                  .ToList()
                  .Where(s => s.Date.Date >= DateTime.Today)
                  .Select(s => new
                  {
                      s.Id,
                      Info = s.Movie.Title + " | " +
                             s.Date.ToShortDateString() + " | " +
                             s.StartTime + " | " + s.Hall.Name
                  }),
                "Id", "Info");

            return View();
        }
        private decimal GetTicketPrice(int row)
        {
            if (row <= 2) return 120;
            if (row <= 4) return 150;
            return 180;
        }

        // Збереження покупки
        [HttpPost]
        [Authorize(Roles = "User")]
        [ValidateAntiForgeryToken]
        public ActionResult BuyTicket(int sessionId, int seatId)
        {
            int userId = int.Parse(User.Identity.GetUserId());

            using (var transaction = db.Database.BeginTransaction(
                System.Data.IsolationLevel.Serializable))
            {
                try
                {
                    var user = db.Users.Find(userId);
                    var session = db.Sessions.Find(sessionId);
                    var seat = db.Seats.Find(seatId);

                    if (user == null || session == null || seat == null)
                    {
                        TempData["Error"] = "Некоректні дані квитка!";
                        return RedirectToAction("BuyTicket");
                    }

                    if (session.HallId != seat.HallId ||
                        session.Date.Date < DateTime.Today)
                    {
                        TempData["Error"] = "Це місце або сеанс недоступні!";
                        return RedirectToAction("BuyTicket");
                    }

                    bool occupied = db.Tickets.Any(t =>
                        t.SessionId == sessionId &&
                        t.SeatId == seatId &&
                        !t.IsCancelled);

                    if (occupied)
                    {
                        TempData["Error"] = "Це місце вже зайняте!";
                        return RedirectToAction("BuyTicket");
                    }

                    Ticket ticket = new Ticket
                    {
                        UserId = user.Id,
                        SessionId = sessionId,
                        SeatId = seatId,
                        Price = GetTicketPrice(seat.Row),
                        IsPaid = false,
                        IsCancelled = false
                    };

                    db.Tickets.Add(ticket);
                    db.SaveChanges();
                    ticket.Name = "Квиток №" + ticket.Id;
                    db.SaveChanges();
                    transaction.Commit();

                    return RedirectToAction("MyTicket");
                }
                catch (System.Data.Entity.Infrastructure.DbUpdateException)
                {
                    TempData["Error"] = "Не вдалося оформити квиток. Можливо, місце вже зайняте!";
                }
            }

            return RedirectToAction("BuyTicket");
        }

        // GET: Tickets
        [Authorize(Roles = "Admin")]
        public ActionResult Index(bool? onlyUnpaid)
        {
            var tickets = db.Tickets
                .Include(t => t.Session.Movie)
                .Include(t => t.Session.Hall)
                .Include(t => t.Seat)
                .Include(t => t.User)
                .AsQueryable();

            if (onlyUnpaid == true)
                tickets = tickets.Where(t => !t.IsPaid);

            ViewBag.TotalRevenue = db.Tickets
                .Where(t => t.IsPaid && !t.IsCancelled)
                .Sum(t => (decimal?)t.Price) ?? 0;

            ViewBag.TotalCount = db.Tickets.Count();
            ViewBag.UnpaidCount = db.Tickets.Count(t => !t.IsPaid);

            return View(tickets.ToList());
        }

        // GET: Tickets/Details/5
        [Authorize(Roles = "Admin")]
        public ActionResult Details(int? id)
        {
            if (id == null)
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var ticket = db.Tickets
                .Include(t => t.Session.Movie)
                .Include(t => t.Session.Hall)
                .Include(t => t.Seat)
                .Include(t => t.User)
                .FirstOrDefault(t => t.Id == id);

            if (ticket == null)
                return HttpNotFound();

            return View(ticket);
        }

        // GET: Tickets/Create
        [Authorize(Roles = "Admin")]
        public ActionResult Create()
        {
            FillLists();
            return View();
        }
        // POST: Tickets/Create
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(
            [Bind(Include = "Name,IsPaid,Price,UserId,SessionId,SeatId")]
    Ticket ticket)
        {
            if (string.IsNullOrWhiteSpace(ticket.Name))
                ModelState.AddModelError("Name", "Введіть ім'я!");

            if (!ticket.UserId.HasValue)
                ModelState.AddModelError("UserId", "Оберіть користувача!");

            if (!ticket.SessionId.HasValue)
                ModelState.AddModelError("SessionId", "Оберіть сеанс!");

            if (!ticket.SeatId.HasValue)
                ModelState.AddModelError("SeatId", "Оберіть місце!");

            if (ticket.Price <= 0)
                ModelState.AddModelError("Price", "Ціна повинна бути більшою за нуль!");

            if (ModelState.IsValid)
            {
                using (var transaction = db.Database.BeginTransaction(
                    System.Data.IsolationLevel.Serializable))
                {
                    try
                    {
                        CheckSeat(ticket);

                        if (ModelState.IsValid)
                        {
                            db.Tickets.Add(ticket);
                            db.SaveChanges();
                            transaction.Commit();

                            return RedirectToAction("Index");
                        }
                    }
                    catch (System.Data.Entity.Infrastructure.DbUpdateException)
                    {
                        ModelState.AddModelError("SeatId",
                            "Не вдалося зберегти квиток. Можливо, місце вже зайняте!");
                    }
                    catch (System.Data.SqlClient.SqlException)
                    {
                        ModelState.AddModelError("",
                            "Помилка бази даних під час створення квитка!");
                    }
                }
            }

            FillLists(ticket);
            return View(ticket);
        }
        // GET: Tickets/Edit/5
        [Authorize(Roles = "Admin")]
        public ActionResult Edit(int? id)
        {
            if (id == null)
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            Ticket ticket = db.Tickets.Find(id);

            if (ticket == null)
                return HttpNotFound();

            FillLists(ticket);
            return View(ticket);
        }

        // POST: Tickets/Edit/5
        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(
            [Bind(Include = "Id,Name,IsPaid,Price,UserId,SessionId,SeatId")]
    Ticket ticket)
        {
            if (string.IsNullOrWhiteSpace(ticket.Name))
                ModelState.AddModelError("Name", "Введіть ім'я!");

            if (!ticket.UserId.HasValue)
                ModelState.AddModelError("UserId", "Оберіть користувача!");

            if (!ticket.SessionId.HasValue)
                ModelState.AddModelError("SessionId", "Оберіть сеанс!");

            if (!ticket.SeatId.HasValue)
                ModelState.AddModelError("SeatId", "Оберіть місце!");

            if (ticket.Price <= 0)
                ModelState.AddModelError("Price", "Ціна повинна бути більшою за нуль!");

            if (ModelState.IsValid)
            {
                using (var transaction = db.Database.BeginTransaction(
                    System.Data.IsolationLevel.Serializable))
                {
                    try
                    {
                        CheckSeat(ticket);

                        if (ModelState.IsValid)
                        {
                            var existing = db.Tickets.Find(ticket.Id);

                            if (existing == null)
                                return HttpNotFound();

                            existing.Name = ticket.Name;
                            existing.IsPaid = ticket.IsPaid;
                            existing.Price = ticket.Price;
                            existing.UserId = ticket.UserId;
                            existing.SessionId = ticket.SessionId;
                            existing.SeatId = ticket.SeatId;

                            db.SaveChanges();
                            transaction.Commit();

                            return RedirectToAction("Index");
                        }
                    }
                    catch (System.Data.Entity.Infrastructure.DbUpdateException)
                    {
                        ModelState.AddModelError("SeatId", "Не вдалося змінити квиток. Можливо, місце вже зайняте!");
                    }
                    catch (System.Data.SqlClient.SqlException)
                    {
                        ModelState.AddModelError("", "Помилка бази даних під час редагування квитка!");
                    }
                }
            }

            FillLists(ticket);
            return View(ticket);
        }

        // GET: Tickets/Delete/5
        [Authorize(Roles = "Admin")]
        public ActionResult Delete(int? id)
        {
            if (id == null)
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);

            var ticket = db.Tickets
                .Include(t => t.Session.Movie)
                .Include(t => t.Session.Hall)
                .Include(t => t.Seat)
                .Include(t => t.User)
                .FirstOrDefault(t => t.Id == id);

            if (ticket == null)
                return HttpNotFound();

            return View(ticket);
        }

        // POST: Tickets/Delete/5
        [Authorize(Roles = "Admin")]
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            Ticket ticket = db.Tickets.Find(id);

            if (ticket == null)
                return HttpNotFound();

            try
            {
                ticket.IsCancelled = true;
                db.SaveChanges();
            }
            catch (System.Data.Entity.Infrastructure.DbUpdateException)
            {
                TempData["Error"] = "Не вдалося скасувати квиток!";
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public ActionResult DeletePermanently(int id)
        {
            Ticket ticket = db.Tickets.Find(id);

            if (ticket == null)
                return HttpNotFound();

            if (!ticket.IsCancelled)
            {
                TempData["Error"] = "Спочатку потрібно скасувати квиток!";
                return RedirectToAction("Index");
            }

            db.Tickets.Remove(ticket);
            db.SaveChanges();

            return RedirectToAction("Index");
        }


        [Authorize(Roles = "Admin")]
        public ActionResult HalfYearReport(int months = 6, int? month = null)
        {

            if (months != 1 && months != 6 && months != 12)
                months = 6;

            DateTime start = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

            if (months == 1)
            {
                if (month.HasValue && (month.Value < 1 || month.Value > 12))
                    return new HttpStatusCodeResult(400);

                start = new DateTime(DateTime.Today.Year, month ?? DateTime.Today.Month, 1);
            }
            else
            {
                start = start.AddMonths(1 - months);
            }

            DateTime end = start.AddMonths(months);

            var tickets = db.Tickets
                .Include(t => t.Session)
                .Where(t => t.IsPaid && !t.IsCancelled
                         && t.SessionId.HasValue
                         && t.Session.Date >= start
                         && t.Session.Date < end)
                .ToList();

            var report = new System.Collections.Generic.List<Tuple<string, int, decimal>>();

            for (int i = 0; i < months; i++)
            {
                DateTime month_c = start.AddMonths(i);

                var monthlyTickets = tickets
                    .Where(t => t.Session.Date.Year == month_c.Year
                             && t.Session.Date.Month == month_c.Month)
                    .ToList();

                string monthName = month_c.ToString("MMMM yyyy",
                    new System.Globalization.CultureInfo("uk-UA"));

                report.Add(Tuple.Create(
                    monthName,
                    monthlyTickets.Count,
                    monthlyTickets.Sum(t => t.Price)
                ));
            }

            ViewBag.Months = months;

            return View(report);
        }


        protected override void Dispose(bool disposing)
        {
            if (disposing)
                db.Dispose();

            base.Dispose(disposing);
        }
    }
}
