
using System;
using System.Linq;
using System.Security.Claims;
using System.Web;
using System.Web.Mvc;
using CinemaApp.Models;
using Microsoft.AspNet.Identity;
using Microsoft.Owin.Security;

namespace CinemaApp.Controllers
{
    public class AccountController : Controller
    {
        private CinemaContext db = new CinemaContext();
        private PasswordHasher hasher = new PasswordHasher();

        // Реєстрація
        [HttpGet]
        [AllowAnonymous]
        public ActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public ActionResult Register(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                string email = model.Email.Trim();

                if (db.Users.Any(u => u.Email == email))
                {
                    ModelState.AddModelError("Email",
                        "Користувач із такою поштою вже існує!");
                    return View(model);
                }

                User user = new User
                {
                    Name = model.Name,
                    Email = email,
                    Number = model.Number,
                    PasswordHash = hasher.HashPassword(model.Password),
                    Role = "User"
                };

                db.Users.Add(user);
                db.SaveChanges();

                SignInUser(user);
                return RedirectToAction("Index", "Home");
            }

            return View(model);
        }

        // Вхід
        [HttpGet]
        [AllowAnonymous]
        public ActionResult Login(string returnUrl)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public ActionResult Login(LoginViewModel model, string returnUrl)
        {
            if (ModelState.IsValid)
            {
                string login = model.Email.Trim();

                // Спочатку перевіряємо звичайного користувача
                User user = db.Users.FirstOrDefault(u => u.Email == login);

                if (user != null &&
                    !string.IsNullOrEmpty(user.PasswordHash) &&
                    hasher.VerifyHashedPassword(user.PasswordHash, model.Password)
                        != PasswordVerificationResult.Failed)
                {
                    SignInUser(user);

                    if (Url.IsLocalUrl(returnUrl))
                        return Redirect(returnUrl);

                    return RedirectToAction("Index", "Home");
                }

                // Якщо це не користувач, перевіряємо адміністратора
                Admin admin = db.Admins.FirstOrDefault(a => a.Login == login);

                if (admin != null &&
                    !string.IsNullOrEmpty(admin.Password) &&
                    hasher.VerifyHashedPassword(admin.Password, model.Password)
                        != PasswordVerificationResult.Failed)
                {
                    SignInAdmin(admin);

                    if (Url.IsLocalUrl(returnUrl))
                        return Redirect(returnUrl);

                    return RedirectToAction("Index", "Home");
                }

                ModelState.AddModelError("", "Неправильний логін або пароль!");
            }

            ViewBag.ReturnUrl = returnUrl;
            return View(model);
        }

        // Створюємо авторизований сеанс
        private void SignInUser(User user)
        {
            var identity = new ClaimsIdentity(
                DefaultAuthenticationTypes.ApplicationCookie);

            identity.AddClaim(new Claim(
                ClaimTypes.NameIdentifier, user.Id.ToString()));

            identity.AddClaim(new Claim(
                ClaimTypes.Name, user.Name));

            identity.AddClaim(new Claim(
                ClaimTypes.Role, user.Role ?? "User"));

            HttpContext.GetOwinContext().Authentication.SignIn(
                new AuthenticationProperties
                {
                    IsPersistent = false
                },
                identity);
        }

        // Вхід адміністратора
        private void SignInAdmin(Admin admin)
        {
            var identity = new ClaimsIdentity(
                DefaultAuthenticationTypes.ApplicationCookie);

            identity.AddClaim(new Claim(
                ClaimTypes.NameIdentifier, "Admin_" + admin.Id));

            identity.AddClaim(new Claim(
                ClaimTypes.Name, admin.Login));

            identity.AddClaim(new Claim(
                ClaimTypes.Role, "Admin"));

            HttpContext.GetOwinContext().Authentication.SignOut(
                DefaultAuthenticationTypes.ApplicationCookie);

            HttpContext.GetOwinContext().Authentication.SignIn(
                new AuthenticationProperties
                {
                    IsPersistent = false
                },
                identity);
        }

        // Вихід
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public ActionResult Logout()
        {
            HttpContext.GetOwinContext().Authentication.SignOut(
                DefaultAuthenticationTypes.ApplicationCookie);

            return RedirectToAction("Index", "Home");
        }


        protected override void Dispose(bool disposing)
        {
            if (disposing)
                db.Dispose();

            base.Dispose(disposing);
        }
    }
}
