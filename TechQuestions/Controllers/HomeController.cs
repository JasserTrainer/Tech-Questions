using System.Diagnostics;
using TechQuestions.Models;
using Microsoft.AspNetCore.Mvc;
using TechQuestions.Context;
using TechQuestions.DTOs;
using Microsoft.EntityFrameworkCore;
using TechQuestions.Entites;

namespace TechQuestions.Controllers
{
    public class HomeController : Controller
    {
        private readonly TechQuestionDbContext dbContext;

        public HomeController(TechQuestionDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<IActionResult> Index()
        {
            //Statsics 
            var dashboard = new MainPageCounterDTO();
            dashboard.CustomerCount = dbContext.Users.Where(x => x.IsDeleted == false
            && x.UserType == "Customer").Count();
            dashboard.QuestionCount = dbContext.Questions.Where(x => x.IsDeleted == false).Count();
            dashboard.JobTitlesCount = dbContext.JobTitles.Where(x => x.IsDeleted == false).Count();
            dashboard.ExamCount = dbContext.Exams.Where(x => x.IsDeleted == false).Count();

            var query = await dbContext.JobTitles
                       .Where(x => !x.IsDeleted) 
                       .GroupBy(x => x.CategoryId) 
                       .Select(group => new CategoryDTO
                       {
                           Id = group.Key,
                           Name = group.FirstOrDefault().Category ,
                           VacancyCount = dbContext.JobTitles.Where(x => x.IsDeleted == false && x.CategoryId == group.Key).Count()
                       })
                       .ToListAsync();

            var query2 = await (from comment in dbContext.Testimoials
                         join user in dbContext.Users
                         on comment.CustomerId equals user.Id
                         where comment.IsDeleted == false
                         && user.IsDeleted == false
                         && user.UserType == "Customer"
                         select new CommentDTO
                         {
                             Id = comment.Id,   
                             IsDeleted = comment.IsDeleted,
                             Comment = comment.Comment,
                             Date = comment.CreationDate.ToShortDateString(),
                             Image = user.Image,
                             Title = comment.Title, 
                             UserEmail = user.Email,
                             UserName = user.FirstName + " " + user.LastName
                         }).ToListAsync();
            return View(Tuple.Create(dashboard,query,query2));
        }
        public async Task<IActionResult> JobTitles()
        {
            var titles = dbContext.JobTitles.Where(x => x.IsDeleted == false).
                Select(x=> new JobTitleDto
                {
                    Id= x.Id,
                    Description = x.Description,    
                    Image = x.Image,    
                    Title = x.Title,
                    CategoryId = x.CategoryId,
                    Time = $"{x.CreationDate.ToShortDateString()}"
                })
                .ToList();
            var query = await dbContext.JobTitles
                      .Where(x => !x.IsDeleted)
                      .GroupBy(x => x.CategoryId)
                      .Select(group => new CategoryDTO
                      {
                          Id = group.Key,
                          Name = group.FirstOrDefault().Category,
                          VacancyCount = dbContext.JobTitles.Where(x => x.IsDeleted == false && x.CategoryId == group.Key).Count()
                      })
                      .ToListAsync();
            return View(Tuple.Create(titles,query));
        }
        public async Task<IActionResult> Error()
        {
            ViewBag.ErrorTitle = "";
            ViewBag.Time = DateTime.Now.ToShortDateString();
            return View();
        }
        public async Task<IActionResult> Login()
        {
            return View();
        }
        public async Task<IActionResult> Register()
        {
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> Login(string email, string password)
        {
            var user = await dbContext.Users.FirstOrDefaultAsync(x => x.Email == email
            && x.Password == password && x.IsDeleted == false);
            if (user == null)
            {

                var query = await dbContext.Users.FirstOrDefaultAsync(x => x.Email == email);
                if (query != null)
                {
                    if (query.IsDeleted)
                        ViewBag.ErrorTitle = "Your Account Has Been Suspend";

                    else
                        ViewBag.ErrorTitle = "Wrong User Name Or Password";
                }
                else
                {
                    ViewBag.ErrorTitle = "User Not Found";
                }
                ViewBag.ReturnController = "Login";
                ViewBag.ReturnAction = "Home";
                ViewBag.Time = DateTime.Now.ToShortDateString();
                return View("Error");
            }
            else
            {
                HttpContext.Session.SetInt32("Id", user.Id);
                if (user.UserType == "Admin")
                {
                    return RedirectToAction("Index", "Admin");
                }
                else
                {
                    return RedirectToAction("Index", "Customer");
                }

            }
        }
        [HttpPost]
        public async Task<IActionResult> Register(string firstname, string lastname,
            string email, string password, string nationality, string phone, string countrycode)
        {
            User cutomer = new User()
            {
                FirstName = firstname,
                LastName = lastname,
                Email = email,
                Password = password,
                Nationality = nationality,
                CountryCode = countrycode,
                CreationDate = DateTime.Now,
                UpdateDate = null,
                Image = null,
                Phone = phone,
                UserType = "Customer",
                IsDeleted = false,
            };
            await dbContext.Users.AddAsync(cutomer);
            await dbContext.SaveChangesAsync();
            if (cutomer.Id > 0)
                return RedirectToAction("Login", "Home");
            else
            {
                ViewBag.ReturnController = "Register";
                ViewBag.ReturnAction = "Home";
                ViewBag.Time = DateTime.Now.ToShortDateString();
                ViewBag.ErrorTitle = "Failed To Register New Customer";
                return RedirectToAction("Error");
            }
        }
    }
}
