using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Projeto_Bibliotec_MVC_tarde.Data;
using Projeto_Bibliotec_MVC_tarde.Models;
using Projeto_Bibliotec_MVC_tarde.ViewModels;

namespace Projeto_Bibliotec_MVC_tarde.Controllers;

[Authorize(Roles = "Administrador")]
public class UsuarioController : Controller
{
    private readonly AppDbContext _context;

    // Permite acessar as infomações do ambiente da aplicação, como o caminho da pasta wwwroot
    private readonly IWebHostEnvironment _environmet;
    private readonly IPasswordHasher<Usuario> _passordHasher;

    public UsuarioController(
        AppDbContext context,
        IWebHostEnvironment environment,
        IPasswordHasher<Usuario> passordHasher)
    {
        _context = context;
        _environmet = environment;
        _passordHasher = passordHasher;
    }

    // carrega os cursos cadastrados no banco de dados
    // ViewBag -> uiliza tipagem dinamica, permitindo criar e acessar as propriedades
    private async Task CarregarCurso()
    {
        ViewBag.Cursos = await _context.Curso
            .OrderBy(c => c.Nome)
            .ToListAsync();
    }

    [HttpGet]
    public async Task<IActionResult> Cadastrar()
    {
        await CarregarCurso();

        return View(new CadastrarUsuarioViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Cadastrar(CadastrarUsuarioViewModel model)
    {
        if (model.TipoUsuario != "Aluno" && model.TipoUsuario != "Administrador")
        {
            ModelState.AddModelError("TipoUsuario", "Tipo de usuário inválido");
        }

        bool emailExiste = await _context.Usuario.AnyAsync(u => u.Email == model.Email);

        if (emailExiste)
        {
            ModelState.AddModelError("Email", "Este e-mail já está cadastrado.");
        }

        // valida campos especificos de aluno
        if (model.TipoUsuario == "Aluno")
        {
            // valida se o campo  esta vazio ou se possui espaços em branco
            if (string.IsNullOrWhiteSpace(model.Matricula))
            {
                ModelState.AddModelError("Matricula", "Informe a matricula");
            }
            else
            {
                bool matriculaExiste = await _context.Aluno.AnyAsync(a => a.Matricula == model.Matricula);

                if (matriculaExiste)
                {
                    ModelState.AddModelError("Matricula", "esta matricula ja esta cadastrada");
                }
            }

            if (!model.DataNascimento.HasValue)
            {
                ModelState.AddModelError("DataNascimento", "Informe a data de nascimento");
            }
            else if (model.DataNascimento.Value >= DateOnly.FromDateTime(DateTime.Today))
            {
                ModelState.AddModelError("DataNascimento", "Data de nascimento inválida");
            }

            bool cursoExiste = await _context.Curso.AnyAsync(c => c.IdCurso == model.IdCurso);

            if (!cursoExiste)
            {
                ModelState.AddModelError("IdCurso", "Selecione um curso valido");
            }
        }

        // Valida os campos especificos do administrador
        if (model.TipoUsuario == "Administrador")
        {
            if (string.IsNullOrWhiteSpace(model.NIF))
            {
                ModelState.AddModelError("NIF", "Informe o NIF");
            }
            else
            {
                bool nifExiste = await _context.Administrador.AnyAsync(a => a.NIF == model.NIF);

                if (nifExiste)
                {
                    ModelState.AddModelError("NIF", "Este NIF já está  cadastrado.");
                }
            }
        }

        // Verifica a extensão da imagem
        if (model.Foto != null)
        {
            // obtém a extensão do arquivo e converte para letras minúsculas
            var extensao = Path.GetExtension(model.Foto.FileName).ToLower();

            string[] extensoesPermitidas = { ".jpg", ".jpeg", ".png", ".webp" };

            if (!extensoesPermitidas.Contains(extensao))
            {
                ModelState.AddModelError("Foto", "Formato de imagem invalido.");
            }
        }

        if (!ModelState.IsValid)
        {
            // temos que carregar os cursos novamente, pois o viewbag não mantém os dados entre as requisiçõoes
            await CarregarCurso();
            return View(model);
        }

        Usuario usuario = new Usuario
        {
            Nome = model.Nome,
            Email = model.Email,
            DataCadastro = DateTime.Now,
            Excluido = false
        };

        // gera o hash da senha
        usuario.Senha = _passordHasher.HashPassword(usuario, model.Senha);

        if (model.Foto != null)
        {
            // Define a pasta onde as fotos serão armaznadas
            // _environmet.WebRootPath: retorna o caminho fisico da pasta wwwroot
            var pasta = Path.Combine(_environmet.WebRootPath, "imgs", "usuarios");

            // Cria a pasta caso ela não exista
            Directory.CreateDirectory(pasta);

            var extensao = Path.GetExtension(model.Foto.FileName).ToLower();

            var nomeArquivo = Guid.NewGuid().ToString() + extensao;

            var caminho = Path.Combine(pasta, nomeArquivo);

            // Salva a imagem
            // fileStream(); classe utilizada para realizar operações de leitura e escrita em arquivo
            //  FileMode.Create: Cria um novo arquivo ou sobrescreve um arquivo existente
            using (var stream = new FileStream(caminho, FileMode.Create))
            {
                await model.Foto.CopyToAsync(stream);
            }

            // Define o caminho da foto do banco de dados
            usuario.CaminhoFoto = "/img/usuarios" + nomeArquivo;
        }

        _context.Usuario.Add(usuario);

        if (model.TipoUsuario == "Aluno")
        {
            Aluno aluno = new Aluno
            {
                IdAlunoNavigation = usuario,
                Matricula = model.Matricula!,
                Celular = model.Celular,
                DataNascimento = model.DataNascimento!.Value,
                IdCurso = model.IdCurso!.Value,
                EmailVerificado = false
            };

            _context.Aluno.Add(aluno);
        }

        if (model.TipoUsuario == "Administrador")
        {
            Administrador administrador = new Administrador
            {
                IdAdministradorNavigation = usuario,
                NIF = model.NIF!,
                NivelAcesso = 1
            };

            _context.Administrador.Add(administrador);
        }

        await _context.SaveChangesAsync();

        TempData["Sucesso"] = "Usuário cadstrado com sucesso";

        return RedirectToAction("Index");
    }
}