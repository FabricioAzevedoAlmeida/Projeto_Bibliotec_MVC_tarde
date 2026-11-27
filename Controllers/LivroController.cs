using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Projeto_Bibliotec_MVC_tarde.Data;
using Projeto_Bibliotec_MVC_tarde.Models;

namespace Projeto_Bibliotec_MVC_tarde.Controllers;

[Authorize(Roles = "Administrador, Aluno")]
public class LivroController : Controller
{
    private readonly AppDbContext _context;

    public LivroController(AppDbContext context)
    {
        _context = context;
    }

    // Lista os livros cadastrados no banco de dados.
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        List<Livro> livros = await _context.Livro
            .Include(l => l.IdAutorNavigation)
            .Include(l => l.IdStatusNavigation)
            .Include(l => l.IdCategoria)
            .Include(l => l.Titulo)
            .ToListAsync();

        if (User.IsInRole("Administrador"))
        {

            return View("ListagemAdministrador", livros);
        }

        return View("ListagemAluno", livros);
    }
}