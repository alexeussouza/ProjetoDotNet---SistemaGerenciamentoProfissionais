// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
#nullable disable

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Projeto1_IF.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Threading;
using System.Threading.Tasks;

namespace Projeto1_IF.Areas.Identity.Pages.Account
{ 
    public class RegisterModelMedico : PageModel
    {
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IUserStore<IdentityUser> _userStore;
        private readonly IUserEmailStore<IdentityUser> _emailStore;
        private readonly ILogger<RegisterModel> _logger;
        private readonly IEmailSender _emailSender;
        private readonly db_IFContext _context;

        public RegisterModelMedico(
            UserManager<IdentityUser> userManager,
            IUserStore<IdentityUser> userStore,
            SignInManager<IdentityUser> signInManager,
            ILogger<RegisterModel> logger,
            IEmailSender emailSender,
            db_IFContext context)
        {
            _userManager = userManager;
            _userStore = userStore;
            _emailStore = GetEmailStore();
            _signInManager = signInManager;
            _logger = logger;
            _emailSender = emailSender;
            _context = context;
        }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        [BindProperty]
        public InputModel Input { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        public string ReturnUrl { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        public IList<AuthenticationScheme> ExternalLogins { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        public class InputModel
        {
            /// <summary>
            ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
            ///     directly from your code. This API may change or be removed in future releases.
            /// </summary>
            [Required]
            [EmailAddress]
            [Display(Name = "Email")]
            public string Email { get; set; }

            /// <summary>
            ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
            ///     directly from your code. This API may change or be removed in future releases.
            /// </summary>
            [Required]
            [StringLength(100, ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.", MinimumLength = 6)]
            [DataType(DataType.Password)]
            [Display(Name = "Password")]
            public string Password { get; set; }

            /// <summary>
            ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
            ///     directly from your code. This API may change or be removed in future releases.
            /// </summary>
            [DataType(DataType.Password)]
            [Display(Name = "Confirm password")]
            [Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]
            public string ConfirmPassword { get; set; }

            public TbProfissional tbProfissional { get; set; }
        }


        public async Task OnGetAsync(string returnUrl = null)
        {
            ViewData["IdCidade"] = new SelectList(_context.TbCidade, "IdCidade", "Nome");
            ViewData["IdPlano"] = new SelectList(_context.TbPlano, "IdPlano", "Nome");
            ViewData["IdTipoAcesso"] = new SelectList(_context.TbTipoAcesso, "IdTipoAcesso", "Nome");

            ReturnUrl = returnUrl;
            ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();
        }

        [AllowAnonymous]
        public async Task<IActionResult> OnPostAsync(string returnUrl = null)
        {
            returnUrl ??= Url.Content("~/");
            ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();
            try
            {
                if (User.Identity.IsAuthenticated)
                {
                    if (User.IsInRole("GerenteMedico") || User.IsInRole("GerenteNutricionista"))
                    {
                        return RedirectToPage("/AccessDenied"); // ou qualquer página de bloqueio
                    }
                }

                ModelState.Remove("Input.tbProfissional.IdUser");
                ModelState.Remove("Input.tbProfissional.IdContrato");
                if (Input.tbProfissional == null)
                {
                    ModelState.AddModelError("", "Profissional não preenchido.");
                    return Page();
                }

                if (Input.tbProfissional.IdContratoNavigation == null)
                {
                    ModelState.AddModelError("", "Contrato não preenchido.");
                    return Page();
                }

                if (ModelState.IsValid)
                {

                    var user = CreateUser();

                    await _userStore.SetUserNameAsync(user, Input.Email, CancellationToken.None);
                    await _emailStore.SetEmailAsync(user, Input.Email, CancellationToken.None);
                    var result = await _userManager.CreateAsync(user, Input.Password);
                    _logger.LogInformation("Resultado do CreateAsync: {0}", result.Succeeded);

                    if (result.Succeeded)
                    {
                        _logger.LogInformation("User created a new account with password.");


                        // Atribuir a role especifica ao usuário
                        await _userManager.AddToRoleAsync(user, "Medico");

                        ////////////////////////////////////////////////////////////////
                        Input.tbProfissional.IdContratoNavigation.DataInicio = DateTime.UtcNow;
                        Input.tbProfissional.IdContratoNavigation.DataFim = Input.tbProfissional.IdContratoNavigation.DataInicio.Value.AddMonths(1);
                        _context.Add(Input.tbProfissional.IdContratoNavigation);
                        await _context.SaveChangesAsync();

                        ///////////////////////////////////////////////////////////////
                        Input.tbProfissional.IdUser = user.Id;
                        Input.tbProfissional.IdContrato = Input.tbProfissional.IdContratoNavigation.IdContrato;
                        _logger.LogInformation("Dados do profissional:");
                        _logger.LogInformation("Nome: {0}", Input.tbProfissional.Nome);
                        _logger.LogInformation("CPF: {0}", Input.tbProfissional.Cpf);
                        _logger.LogInformation("IdTipoProfissional: {0}", Input.tbProfissional.IdTipoProfissional);
                        _logger.LogInformation("IdTipoAcesso: {0}", Input.tbProfissional.IdTipoAcesso);
                        _logger.LogInformation("IdCidade: {0}", Input.tbProfissional.IdCidade);
                        _logger.LogInformation("IdContrato: {0}", Input.tbProfissional.IdContrato);
                        _logger.LogInformation("Salario: {0}", Input.tbProfissional.Salario);

                        _context.TbProfissional.Add(Input.tbProfissional); // adiciona ao banco
                        await _context.SaveChangesAsync(); // salva alterações

                        // ✅ Autentica o usuário criado no sistema
                        await _signInManager.SignInAsync(user, isPersistent: false);

                    // Envia email de confirmação para o usuario cadastrado
                    //    var userId = await _userManager.GetUserIdAsync(user);
                    //    var code = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                    //    code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));
                    //    var callbackURL = Url.Page(
                    //        "/Account/ConfirmEmail",
                    //        pageHandler: null,
                    //        values: new { area = "Identity", userId = userId, code = code, returnUrl = returnUrl },
                    //        protocol: Request.Scheme);
                    }
                }
                _logger.LogInformation("ModelState.IsValid: {0}", ModelState.IsValid);

                if (!ModelState.IsValid)
                {
                    foreach (var entry in ModelState)
                    {
                        foreach (var error in entry.Value.Errors)
                        {
                            _logger.LogWarning("Erro de validação em '{0}': {1}", entry.Key, error.ErrorMessage);
                        }
                    }

                    ModelState.AddModelError("", "Erro de validação. Verifique os campos obrigatórios.");
                    //return Page(); retorna pagina com os dados do formulario

                    return RedirectToAction("Index", "TbProfissionals");

                }


            }
            catch (Exception ex)
            {
                // Log completo para desenvolvedores
                _logger.LogError(ex, "Erro ao registrar médico. Detalhes: {Message}", ex.Message);

                // Mensagem amigável para o usuário
                ModelState.AddModelError(string.Empty, "Ocorreu um erro ao salvar os dados. Verifique os campos e tente novamente.");

                // Se houver uma exceção interna, exiba também
                if (ex.InnerException != null)
                {
                    _logger.LogError("InnerException: {InnerMessage}", ex.InnerException.Message);
                    ModelState.AddModelError(string.Empty, "Detalhes técnicos: " + ex.InnerException.Message);
                }

                // Opcional: mostrar a stack trace em ambiente de desenvolvimento
                #if DEBUG
                    ModelState.AddModelError(string.Empty, "StackTrace: " + ex.StackTrace);
                #endif
            }
            ViewData["IdCidade"] = new SelectList(_context.TbCidade, "IdCidade", "Nome", Input.tbProfissional.IdCidade);
            ViewData["IdContrato"] = new SelectList(_context.TbContrato, "IdContrato", "Nome", Input.tbProfissional.IdContratoNavigation.IdPlano);
            ViewData["IdTipoAcesso"] = new SelectList(_context.TbTipoAcesso, "IdTipoAcesso", "Nome", Input.tbProfissional.IdTipoAcesso);
            return Page();
        }

        private IdentityUser CreateUser()
        {
            try
            {
                return Activator.CreateInstance<IdentityUser>();
            }
            catch
            {
                throw new InvalidOperationException($"Can't create an instance of '{nameof(IdentityUser)}'. " +
                    $"Ensure that '{nameof(IdentityUser)}' is not an abstract class and has a parameterless constructor, or alternatively " +
                    $"override the register page in /Areas/Identity/Pages/Account/Register.cshtml");
            }
        }

        private IUserEmailStore<IdentityUser> GetEmailStore()
        {
            if (!_userManager.SupportsUserEmail)
            {
                throw new NotSupportedException("The default UI requires a user store with email support.");
            }
            return (IUserEmailStore<IdentityUser>)_userStore;
        }
    }
}
