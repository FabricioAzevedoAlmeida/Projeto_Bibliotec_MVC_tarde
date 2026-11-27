
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Projeto_Bibliotec_MVC_tarde.Data;
using Projeto_Bibliotec_MVC_tarde.Models;
using Projeto_Bibliotec_MVC_tarde.ViewModels;

namespace Projeto_Bibliotec_MVC_tarde.Controllers;

public class LoginController : Controller
{
    // RECEBENDO DEPENDENCIAS (registradas n aprogtam)
    // permite consultar e maniipular os dados do banco
    private readonly AppDbContext _context;
    // permite gerar e validar o hash das senha
    private readonly IPasswordHasher<Usuario> _passwordHasher;

    public LoginController(AppDbContext context, IPasswordHasher<Usuario> passwordHasher)
    {
        _context = context;
        _passwordHasher = passwordHasher;
    }


    // exiber a tela de login
    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }

    // Receber os dados enviados pelo formulário
    [HttpPost]
    public async Task<IActionResult> Index(LoginViewModel model)
    {
        // Verifica se os dados rscebidos atendem as regras de validacao
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Buscar um usuario pelo email informado e verifica se ele não está excluido
        // se não encontrar nenhum usuario ou se estiver excluido -> rtprna null
        Usuario usuario = await _context.Usuario.FirstOrDefaultAsync(u => u.Email == model.Email && u.Excluido == false);

        if (usuario == null)
        {
            ModelState.AddModelError("", "E-mail ou senha inválidos.");
            return View(model);
        }

        // Verifica se a senha informada correspode so hash armazenado
        // o metodo recebe 3 parâmetros
        var resultadoSenha = _passwordHasher.VerifyHashedPassword(
            usuario,
            usuario.Senha,
            model.Senha
        );

        // verifica se a senha esta incorreta
        if (resultadoSenha == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError("", "E-mail ou senha inválidos.");
            return View(model);
        }

        // verifica se a senha esta correta, mas om hash precisa ser atualizado
        if (resultadoSenha == PasswordVerificationResult.Success)
        {
            usuario.Senha = _passwordHasher.HashPassword(usuario, model.Senha);

            await _context.SaveChangesAsync();
        }

        // verifica se o usuario está cadastrado aomo admin9strador
        // verifica dentro da tabela de adm se o usuario possui registro
        // retorna true se existir pelo menos um registro que atende a condição informada.
        bool administrador = await _context.Administrador .AnyAsync(a => a.IdAdministrador == usuario.IdUsuario);

        bool aluno = await _context.Aluno.AnyAsync(a => a.IdAluno == usuario.IdUsuario);

        string? tipoUsuario = administrador ? "Adiministrador" : aluno ? "Aluno" : null;

        // cria uma lista de clais com as informação do usuario autencicado
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, usuario.IdUsuario.ToString()),
            
            new Claim(ClaimTypes.Name, usuario.Nome),

            new Claim(ClaimTypes.Email, usuario.Email),

            new Claim(ClaimTypes.Role, tipoUsuario)
        };

        // Cria a identidade do usuario utilizando as claims
        // ClaimsIdentit -> como fosse uma carterinha de identificação
        //cookies -> informa que estamos utilizando o tipo de autenticação por cookies.
        var identidade = new ClaimsIdentity(
            claims,
            CookieAuthenticationDefaults.AuthenticationScheme
        );

        // representar o usuario auecicado
        var principal = new ClaimsPrincipal(identidade);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal
        );

        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(
            CookieAuthenticationDefaults.AuthenticationScheme
        );


        return RedirectToAction("Index", "Login");
    }

    [HttpGet]
    public IActionResult AcessoNegado()
    {
        return View();
    }
}
