
using CNHSworkloadAndClassSchedulingSystem.Data;
using CNHSworkloadAndClassSchedulingSystem.Models.Domain;
using CNHSworkloadAndClassSchedulingSystem.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CNHSworkloadAndClassSchedulingSystem.Controllers
{
    public class SubjectController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SubjectController(ApplicationDbContext context)
        {
            _context = context;
        }
        private async Task LoadSubjectAreas(SubjectViewModel model)
        {
            model.AvailableSubjectAreas = await _context.SubjectAreas
                .Where(sa => sa.IsActive)
                .OrderBy(sa => sa.SubjectAreaName)
                .Select(sa => new SelectListItem
                {
                    Value = sa.SubjectAreaID.ToString(),
                    Text = sa.SubjectAreaName
                })
                .ToListAsync();
        }

        // GET: Subject
        public async Task<IActionResult> Index()
        {
            var subjects = await _context.Subjects
                .OrderBy(s => s.SubjectName)
                .Select(s => new SubjectViewModel
                {
                    SubjectID = s.SubjectID,
                    SubjectName = s.SubjectName,
                    GradeLevel = s.GradeLevel,
                    SubjectAreaID = s.SubjectAreaID,
                    SubjectAreaName = s.SubjectArea.SubjectAreaName,
                    DifficultyLevel = s.DifficultyLevel,
                    IsActive = s.IsActive
                })
                .ToListAsync();

            return View(subjects);
        }

        // GET: Subject/Create
        public async Task<IActionResult> Create()
        {
            var model = new SubjectViewModel();

            await LoadSubjectAreas(model);

            return View(model);
        }

        // POST: Subject/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SubjectViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await LoadSubjectAreas(model);
                return View(model);
            }

            string subjectName = model.SubjectName.Trim();

            bool duplicateExists = await _context.Subjects
                .AnyAsync(s =>
                    s.SubjectName == subjectName &&
                    s.GradeLevel == model.GradeLevel);

            if (duplicateExists)
            {
                ModelState.AddModelError(
                    nameof(model.SubjectName),
                    "This subject already exists for the selected grade level.");

                await LoadSubjectAreas(model);
                return View(model);
            }

            bool subjectAreaExists = await _context.SubjectAreas
                .AnyAsync(sa =>
                    sa.SubjectAreaID == model.SubjectAreaID &&
                    sa.IsActive);

            if (!subjectAreaExists)
            {
                ModelState.AddModelError(
                    nameof(model.SubjectAreaID),
                    "Please select a valid active subject area.");

                await LoadSubjectAreas(model);
                return View(model);
            }

            var subject = new Subject
            {
                SubjectName = subjectName,
                GradeLevel = model.GradeLevel,
                SubjectAreaID = model.SubjectAreaID,
                DifficultyLevel = model.DifficultyLevel,
                IsActive = true
            };

            _context.Subjects.Add(subject);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Subject added successfully.";

            return RedirectToAction(nameof(Index));
        }

        // GET: Subject/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var subject = await _context.Subjects
                .FirstOrDefaultAsync(s => s.SubjectID == id);

            if (subject == null)
                return NotFound();

            var model = new SubjectViewModel
            {
                SubjectID = subject.SubjectID,
                SubjectName = subject.SubjectName,
                GradeLevel = subject.GradeLevel,
                SubjectAreaID = subject.SubjectAreaID,
                DifficultyLevel = subject.DifficultyLevel,
                IsActive = subject.IsActive
            };

            await LoadSubjectAreas(model);

            return View(model);
        }

        // POST: Subject/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
    int id, SubjectViewModel model)
        {
            if (id != model.SubjectID)
                return BadRequest();

            if (!ModelState.IsValid)
            {
                await LoadSubjectAreas(model);
                return View(model);
            }

            string subjectName = model.SubjectName.Trim();

            bool duplicateExists = await _context.Subjects
                .AnyAsync(s =>
                    s.SubjectID != id &&
                    s.SubjectName == subjectName &&
                    s.GradeLevel == model.GradeLevel);

            if (duplicateExists)
            {
                ModelState.AddModelError(
                    nameof(model.SubjectName),
                    "This subject already exists for the selected grade level.");

                await LoadSubjectAreas(model);
                return View(model);
            }

            bool subjectAreaExists = await _context.SubjectAreas
                .AnyAsync(sa =>
                    sa.SubjectAreaID == model.SubjectAreaID &&
                    sa.IsActive);

            if (!subjectAreaExists)
            {
                ModelState.AddModelError(
                    nameof(model.SubjectAreaID),
                    "Please select a valid active subject area.");

                await LoadSubjectAreas(model);
                return View(model);
            }

            var subject = await _context.Subjects
                .FirstOrDefaultAsync(s => s.SubjectID == id);

            if (subject == null)
                return NotFound();

            subject.SubjectName = subjectName;
            subject.GradeLevel = model.GradeLevel;
            subject.SubjectAreaID = model.SubjectAreaID;
            subject.DifficultyLevel = model.DifficultyLevel;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Subject updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // POST: Subject/ToggleStatus/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var subject = await _context.Subjects
                .FirstOrDefaultAsync(s => s.SubjectID == id);

            if (subject == null)
                return NotFound();

            subject.IsActive = !subject.IsActive;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = subject.IsActive
                ? "Subject activated successfully."
                : "Subject deactivated successfully.";

            return RedirectToAction(nameof(Index));
        }
    }
}
