using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using CinemaApp.Models; //простір імен моделей

namespace CinemaApp.Controllers
{
    public class HomeController : Controller
    {
        // об'єкт контексту для роботи з базою даних
        CinemaContext db = new CinemaContext();

        // Головна сторінка
        public ActionResult Index()
        {
            var movies = db.Movies.ToList();
            return View(movies);
        }
    }
}