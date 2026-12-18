using System.ComponentModel.DataAnnotations;
using CAMS.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace CAMS.Areas.Identity.Pages.Account
{
    [Authorize(Roles = "Admin,Manager")]
    public class RegisterModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;

        private readonly RoleManager<IdentityRole> _roleManager;

        private readonly AppDbContext _context;

        // Constructor
        public RegisterModel(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            AppDbContext context)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public List<SelectListItem> Roles { get; set; } = new();

        // Registration form fields
        public class InputModel
        {
            [Required]
            [Display(Name = "Username")]
            [RegularExpression(
                @"^[a-zA-Z0-9._-]{3,50}$",
                ErrorMessage = "Enter a valid username.")]
            public string UserName { get; set; } = "";

            [Required]
            [EmailAddress]
            public string Email { get; set; } = "";

            [Required]
            [StringLength(100, MinimumLength = 8)]
            [DataType(DataType.Password)]
            public string Password { get; set; } = "";

            [Required]
            [DataType(DataType.Password)]
            [Compare("Password")]
            [Display(Name = "Confirm Password")]
            public string ConfirmPassword { get; set; } = "";

            [Required]
            [Display(Name = "Assigned Role")]
            public string RoleId { get; set; } = "";
        }

        // Load registration page
        public async Task OnGetAsync()
        {
            await LoadRolesAsync();
        }

        // Fetch available roles from database
        private async Task LoadRolesAsync()
        {
            var roles = await _roleManager.Roles
                .OrderBy(r => r.Name)
                .ToListAsync();

            Roles = roles
                .Where(r => CanAssignRole(r))
                .Select(r => new SelectListItem
                {
                    Value = r.Id,
                    Text = r.Name
                })
                .ToList();
        }

        // Check role assignment permission
        private bool CanAssignRole(IdentityRole role)
        {
            if (User.IsInRole("Admin"))
            {
                return true;
            }

            return User.IsInRole("Manager")
                && role.NormalizedName != "ADMIN"
                && role.NormalizedName != "MANAGER";
        }

        // Create a new account
        public async Task<IActionResult> OnPostAsync()
        {
            await LoadRolesAsync();

            // Validate form
            if (!ModelState.IsValid)
            {
                return Page();
            }

            // Fetch selected role
            var role = await _roleManager
                .FindByIdAsync(Input.RoleId);

            // Validate role assignment permission
            if (role == null || !CanAssignRole(role))
            {
                ModelState.AddModelError(
                    "Input.RoleId",
                    "Invalid or unauthorized role.");

                return Page();
            }

            // Check duplicate email
            if (await _userManager.FindByEmailAsync(
                Input.Email.Trim()) != null)
            {
                ModelState.AddModelError(
                    "Input.Email",
                    "Email already exists.");

                return Page();
            }

            // Check duplicate username
            if (await _userManager.FindByNameAsync(
                Input.UserName.Trim()) != null)
            {
                ModelState.AddModelError(
                    "Input.UserName",
                    "Username already exists.");

                return Page();
            }

            // Start database transaction
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            // Prepare new user
            var user = new ApplicationUser
            {
                UserName = Input.UserName.Trim(),
                Email = Input.Email.Trim()
            };

            // Create user account
            var result = await _userManager.CreateAsync(
                user, Input.Password);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty, error.Description);
                }

                return Page();
            }

            // Assign selected role
            var roleResult = await _userManager
                .AddToRoleAsync(user, role.Name!);

            if (!roleResult.Succeeded)
            {
                foreach (var error in roleResult.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty, error.Description);
                }

                return Page();
            }

            // Save account and role assignment
            await transaction.CommitAsync();

            TempData["Success"] =
                "User account created successfully.";

            return RedirectToPage("./Register");
        }
    }
}