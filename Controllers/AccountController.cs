
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementSystem.Models;
using SchoolManagementSystem.Models.ViewModels;

namespace SchoolManagementSystem.Controllers
{
	public class AccountController : Controller
	{
		private readonly UserManager<ApplicationUser> _userManager;
		private readonly SignInManager<ApplicationUser> _signInManager;

		public AccountController(
			UserManager<ApplicationUser> userManager,
			SignInManager<ApplicationUser> signInManager)
		{
			_userManager = userManager;
			_signInManager = signInManager;
		}

		// GET: Account/Register
		[HttpGet]
		[AllowAnonymous]
		public IActionResult Register()
		{
			if (User.Identity?.IsAuthenticated == true)
				return RedirectToAction("Index", "Home");

			return View();
		}

		// POST: Account/Register
		[HttpPost]
		[AllowAnonymous]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Register(RegisterViewModel model)
		{
			if (!ModelState.IsValid)
				return View(model);

			var user = new ApplicationUser
			{
				FullName = model.FullName,
				UserName = model.Email,
				Email = model.Email,
				IsActive = true,
				CreatedAtUtc = DateTime.UtcNow
			};

			var result = await _userManager.CreateAsync(
				user,
				model.Password);

			if (result.Succeeded)
			{
				await _signInManager.SignInAsync(user, false);

				return RedirectToAction("Index", "Home");
			}

			foreach (var error in result.Errors)
			{
				ModelState.AddModelError(string.Empty, error.Description);
			}

			return View(model);
		}

		// GET: Account/Login
		[HttpGet]
		[AllowAnonymous]
		public IActionResult Login(string? returnUrl = null)
		{
			if (User.Identity?.IsAuthenticated == true)
				return RedirectToAction("Index", "Home");

			ViewData["ReturnUrl"] = returnUrl;

			return View();
		}

		// POST: Account/Login
		[HttpPost]
		[AllowAnonymous]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Login(
			LoginViewModel model,
			string? returnUrl = null)
		{
			ViewData["ReturnUrl"] = returnUrl;

			if (!ModelState.IsValid)
				return View(model);

			var user = await _userManager.FindByEmailAsync(model.Email);

			if (user == null || !user.IsActive)
			{
				ModelState.AddModelError(
					string.Empty,
					"Invalid login attempt or inactive account.");

				return View(model);
			}

			var result = await _signInManager.PasswordSignInAsync(
				user,
				model.Password,
				model.RememberMe,
				lockoutOnFailure: true);

			if (result.Succeeded)
			{
				if (!string.IsNullOrEmpty(returnUrl) &&
					Url.IsLocalUrl(returnUrl))
				{
					return LocalRedirect(returnUrl);
				}

				return RedirectToAction("Index", "Home");
			}

			if (result.IsLockedOut)
			{
				ModelState.AddModelError(
					string.Empty,
					"Your account is temporarily locked. Please try again later.");
			}
			else
			{
				ModelState.AddModelError(
					string.Empty,
					"Invalid email or password.");
			}

			return View(model);
		}

		// POST: Account/Logout
		[HttpPost]
		[Authorize]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Logout()
		{
			await _signInManager.SignOutAsync();

			return RedirectToAction("Index", "Home");
		}

		// GET: Account/AccessDenied
		[HttpGet]
		public IActionResult AccessDenied()
		{
			return View();
		}
	}
}
