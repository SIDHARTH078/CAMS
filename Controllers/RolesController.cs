using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CAMS.Controllers
{
    [Authorize(Roles = "Admin,Manager")]
    public class RolesController : Controller
    {
        private readonly RoleManager<IdentityRole> _roleManager;

        public RolesController(
            RoleManager<IdentityRole> roleManager)
        {
            _roleManager = roleManager;
        }

        // Display all roles
        public async Task<IActionResult> Index()
        {
            var roles = await _roleManager.Roles
                .OrderBy(r => r.Name)
                .ToListAsync();

            return View(roles);
        }

        // Create a new role
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string roleName)
        {
            roleName = roleName?.Trim() ?? "";

            if (!System.Text.RegularExpressions.Regex.IsMatch(
                roleName, @"^[A-Za-z][A-Za-z0-9 _-]{1,49}$"))
            {
                TempData["Error"] = "Enter a valid role name.";

                return RedirectToAction(nameof(Index));
            }

            if (await _roleManager.RoleExistsAsync(roleName))
            {
                TempData["Error"] = "Role already exists.";

                return RedirectToAction(nameof(Index));
            }

            var result = await _roleManager.CreateAsync(
                new IdentityRole(roleName));

            if (result.Succeeded)
            {
                TempData["Success"] =
                    "Role created successfully.";
            }
            else
            {
                TempData["Error"] = string.Join("; ",
                    result.Errors.Select(e => e.Description));
            }

            return RedirectToAction(nameof(Index));
        }
    }
}