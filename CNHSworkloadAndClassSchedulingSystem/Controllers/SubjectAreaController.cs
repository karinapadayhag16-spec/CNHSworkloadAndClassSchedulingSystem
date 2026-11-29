
using CNHSworkloadAndClassSchedulingSystem.Data;
using CNHSworkloadAndClassSchedulingSystem.Models.Domain;
using CNHSworkloadAndClassSchedulingSystem.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CNHSworkloadAndClassSchedulingSystem.Controllers
{
    public class SubjectAreaController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SubjectAreaController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: SubjectArea
        public async Task<IActionResult> Index()
        {
            var subjectAreas = await _context.SubjectAreas
                .OrderBy(sa => sa.SubjectAreaName)
                .Select(sa => new SubjectAreaViewModel
                {
                    SubjectAreaID = sa.SubjectAreaID,
                    SubjectAreaName = sa.SubjectAreaName,
                    IsActive = sa.IsActive
                })
                .ToListAsync();

            return View(subjectAreas);
        }

        // GET: SubjectArea/Create
        public IActionResult Create()
        {
            return View(new SubjectAreaViewModel());
        }

        // POST: SubjectArea/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SubjectAreaViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            string name = model.SubjectAreaName.Trim();

            bool duplicateExists = await _context.SubjectAreas
                .AnyAsync(sa => sa.SubjectAreaName == name);

            if (duplicateExists)
            {
                ModelState.AddModelError(
                    nameof(model.SubjectAreaName),
                    "This subject area already exists.");

                return View(model);
            }

            var subjectArea = new SubjectArea
            {
                SubjectAreaName = name,
                IsActive = true
            };

            _context.SubjectAreas.Add(subjectArea);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Subject area added successfully.";

            return RedirectToAction(nameof(Index));
        }

        // GET: SubjectArea/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var subjectArea = await _context.SubjectAreas
                .FirstOrDefaultAsync(sa => sa.SubjectAreaID == id);

            if (subjectArea == null)
                return NotFound();

            var model = new SubjectAreaViewModel
            {
                SubjectAreaID = subjectArea.SubjectAreaID,
                SubjectAreaName = subjectArea.SubjectAreaName,
                IsActive = subjectArea.IsActive
            };

            return View(model);
        }

        // POST: SubjectArea/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id, SubjectAreaViewModel model)
        {
            if (id != model.SubjectAreaID)
                return BadRequest();

            if (!ModelState.IsValid)
                return View(model);

            string name = model.SubjectAreaName.Trim();

            bool duplicateExists = await _context.SubjectAreas
                .AnyAsync(sa =>
                    sa.SubjectAreaID != id &&
                    sa.SubjectAreaName == name);

            if (duplicateExists)
            {
                ModelState.AddModelError(
                    nameof(model.SubjectAreaName),
                    "This subject area already exists.");

                return View(model);
            }

            var subjectArea = await _context.SubjectAreas
                .FirstOrDefaultAsync(sa => sa.SubjectAreaID == id);

            if (subjectArea == null)
                return NotFound();

            subjectArea.SubjectAreaName = name;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Subject area updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // POST: SubjectArea/ToggleStatus/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var subjectArea = await _context.SubjectAreas
                .FirstOrDefaultAsync(sa => sa.SubjectAreaID == id);

            if (subjectArea == null)
                return NotFound();

            subjectArea.IsActive = !subjectArea.IsActive;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = subjectArea.IsActive
                ? "Subject area activated successfully."
                : "Subject area deactivated successfully.";

            return RedirectToAction(nameof(Index));
        }
    }
}
