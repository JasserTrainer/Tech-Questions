using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TechQuestions.Context;
using TechQuestions.DTOs;
using TechQuestions.Entites;

namespace TechQuestions.Controllers
{
    public class CustomerController : Controller
    {
        private readonly TechQuestionDbContext dbContext;
        public static List<Question> currentExam = new List<Question>();
        public static List<string> userAnswer = new List<string>();
        public static int examIndexPointer = 0;
        public CustomerController(TechQuestionDbContext dbContext)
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
                           Name = group.FirstOrDefault().Category,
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
            return View(Tuple.Create(dashboard, query, query2));
        }
        public async Task<IActionResult> JobTitles()
        {
            var titles = dbContext.JobTitles.Where(x => x.IsDeleted == false).
                Select(x => new JobTitleDto
                {
                    Id = x.Id,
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
            return View(Tuple.Create(titles, query));
        }
        public async Task<IActionResult> Error()
        {
            ViewBag.ErrorTitle = "";
            ViewBag.Time = DateTime.Now.ToShortDateString();
            return View();
        }
        public async Task<IActionResult> GetExam()
        {
            return View(dbContext.JobTitles.ToList());
        }
        public async Task<IActionResult> GetExamByJobTitle(int Id)
        {
            return View(dbContext.JobTitles.Where(x => x.Id == Id).ToList());
        }
        [HttpPost]
        public async Task<IActionResult> RequesitExam(string level, int jobTitleid)
        {
            var jobTitle = dbContext.JobTitles.FirstOrDefault(x => x.Id == jobTitleid);
            var Id = HttpContext.Session.GetInt32("Id");
            int minutes = 0;
            int questionEasy = 0, questionMid = 0, questionAdvance = 0;
            if (level.Equals("Easy"))
            {
                minutes = 30;
                questionEasy = 30;
            }
            if (level.Equals("Mid"))
            {
                minutes = 45;
                questionEasy = 12;
                questionMid = 18;
            }
            if (level.Equals("Advance"))
            {
                minutes = 60;
                questionEasy = 5;
                questionMid = 8;
                questionAdvance = 17;
            }
            Exam exam = new Exam()
            {
                CreationDate = DateTime.Now,
                CustomerId = (int)Id,
                ExamDate = DateTime.Now,
                ExamLevel = level,
                ExamDeadLine = DateTime.Now.AddMinutes(minutes),
                JobTitle = jobTitle != null ? jobTitle.Title : "",
                QuestionCountInEasyLevel = questionEasy,
                QuestionCountInIntermidateLevel = questionMid,
                QuestionCountInHardLevel = questionAdvance,
                IsDeleted = false,
                Score = "",
                Title = jobTitle.Title + $"  {level}  Exam",
                UpdateDate = null

            };
            dbContext.Add(exam);
            dbContext.SaveChanges();
            HttpContext.Session.SetInt32("ExamId", exam.Id);
            var easyoptions = dbContext.Questions.Where(recprd => recprd.JobTitleId == jobTitleid
            && recprd.Level == "Easy")
                .Take(questionEasy).ToList();
            var midoptions = dbContext.Questions.Where(recprd => recprd.JobTitleId == jobTitleid
            && recprd.Level == "Mid")
                .Take(questionMid).ToList();
            var advanceoptions = dbContext.Questions.Where(recprd => recprd.JobTitleId == jobTitleid
            && recprd.Level == "Advance")
                .Take(questionAdvance).ToList();

            currentExam.AddRange(easyoptions);
            currentExam.AddRange(midoptions);
            currentExam.AddRange(advanceoptions);
            foreach (var item in currentExam)
            {
                var examoptions = new ExamQuestion
                {
                    QuestionId = item.Id,
                    ExamId = exam.Id,
                    IsDeleted = false,
                    AnswerBody = "",
                    AnswerId = item.Id,
                    IsCorrect = false,
                    Mark = 0,
                    UpdateDate = null,
                    CreationDate = DateTime.Now
                };
                await  dbContext.AddAsync(examoptions);
                await dbContext.SaveChangesAsync();
            }
            return RedirectToAction("ExamContent");
        }
        public async Task<IActionResult> ExamContent()
        {
            ViewBag.Index = examIndexPointer;
            ViewBag.Text = "Next";
            return View(currentExam.ElementAt(0));
        }
        [HttpPost]
        public async Task<IActionResult> IncreaseExamIndex(int id, string Answer)
        {
            userAnswer.Insert(examIndexPointer, Answer);
            if (userAnswer.Count() == currentExam.Count())
            {
                return Redirect("SubmitExam");
            }
            if ((examIndexPointer + 3) > currentExam.Count())
            {
                ++examIndexPointer;

                ViewBag.Index = examIndexPointer;
                ViewBag.IsFinish = true;
                ViewBag.Text = "Submit And Finish";
                userAnswer.Count();
                return View("ExamContent", currentExam.ElementAt(examIndexPointer));

            }
            else
            {
                ++examIndexPointer;

                ViewBag.Index = examIndexPointer;
                ViewBag.IsFinish = false;
                ViewBag.Text = "Next";
                userAnswer.Count();
                return View("ExamContent", currentExam.ElementAt(examIndexPointer));

            }

        }
        public async Task<IActionResult> SubmitExam()
        {
            int result = 0;
            var examInfo = dbContext.Exams.Where(recored => recored.Id == HttpContext.Session.GetInt32("ExamId")).SingleOrDefault();
            if (examInfo == null)
            {
                return RedirectToAction("Index");
            }
            else
            {
               
                int j = 0;
                foreach (var item in currentExam)
                {
                    var examQuestion = dbContext.ExamQuestions.FirstOrDefault(x => x.ExamId == examInfo.Id
                    && x.QuestionId == item.Id);
                    if (examQuestion != null)
                    {
                        examQuestion.AnswerBody = userAnswer.ElementAt(j);
                        examQuestion.AnswerId = 1;
                        if (userAnswer.ElementAt(j) == currentExam.ElementAt(j).CorrectAnswer
                            && !string.IsNullOrEmpty(userAnswer.ElementAt(j))
                            && !string.IsNullOrWhiteSpace(userAnswer.ElementAt(j)))
                        {
                            result++;
                            examQuestion.Mark = 1;
                        }
                        else
                        {
                            examQuestion.Mark = 0;
                        }
                        dbContext.Update(examQuestion);
                        dbContext.SaveChanges();
                        j++;
                    }
                }
                examInfo.Score = result+"/"+currentExam.Count();
                dbContext.Update(examInfo);
                dbContext.SaveChanges();
                return RedirectToAction("MyExamHistory");
            }

        }
        public async Task<IActionResult> MyExamHistory()
        {
            var Id = HttpContext.Session.GetInt32("Id");
            var isHaveTestimonial = await dbContext.Testimoials.AnyAsync(x => x.CustomerId == Id);
            var exams = dbContext.Exams.Where(x => x.CustomerId == Id)
                .ToList();
            ViewBag.IsHaveTest = isHaveTestimonial;
            return View(exams);
        }
        public async Task<IActionResult> CreateTestimonial()
        {
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> CreateTestimonial(string title,string comment)
        {
            var Id = HttpContext.Session.GetInt32("Id");
            Testimoial testimoial = new Testimoial();
            testimoial.Title = title;
            testimoial.Comment = comment;   
            testimoial.CreationDate = DateTime.Now;
            testimoial.IsDeleted = true;
            testimoial.CustomerId = (int)Id;

            dbContext.Add(testimoial);
            dbContext.SaveChanges();

            return RedirectToAction("MyExamHistory");
        }
        public async Task<IActionResult> Logout()
        {
            HttpContext.Session.Remove("Id");
            HttpContext.Session.Remove("Type");
            HttpContext.Session.Clear();
            return RedirectToAction("Index", "Home");
        }
    }
}
