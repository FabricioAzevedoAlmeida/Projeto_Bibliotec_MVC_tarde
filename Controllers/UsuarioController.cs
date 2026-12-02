using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using Projeto_Bibliotec_MVC_tarde.Data;
using Projeto_Bibliotec_MVC_tarde.Models;
using Projeto_Bibliotec_MVC_tarde.ViewModels;

namespace Projeto_Bibliotec_MVC_tarde.Controllers;

[Authorize(Roles = "Administrador")]
public class UsuarioController : Controller
{
    private readonly AppDbContext _context;

    // Permite acessar as informações do ambiente da aplicação, como o caminho da pasta wwwroot
    private readonly IWebHostEnvironment _environment;
    private readonly IPasswordHasher<Usuario> _passwordHasher;

    public UsuarioController(
        AppDbContext context,
        IWebHostEnvironment environment,
        IPasswordHasher<Usuario> passwordHasher)
    {
        _context = context;
        _environment = environment;
        _passwordHasher = passwordHasher;
    }

    // carrega os cursos cadastrados no banco de dados
    // ViewBag -> utiliza tipagem dinâmica, permitindo criar e acessar as propriedades sem precisar realizar uma conversão explícita de tipo.
    private async Task CarregarCursos()
    {
        ViewBag.Cursos = await _context.Curso
            .OrderBy(c => c.Nome)
            .ToListAsync();
    }

    [HttpGet]
    public async Task<IActionResult> Cadastrar()
    {
        // carrega os cursos cadastrados
        await CarregarCursos();

        // retorna a view com uma viewmodel vazia
        // por boas práticas, é legal retornar a view model para garantir que o model seja inicializado
        // instanciando o objeto CadastrarUsuarioViewModel
        return View(new CadastrarUsuarioViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Cadastrar(CadastrarUsuarioViewModel model)
    {
        if (model.TipoUsuario != "Aluno" && model.TipoUsuario != "Administrador")
        {
            ModelState.AddModelError("TipoUsuario", "Tipo de usuário inválido.");
        }

        bool emailExiste = await _context.Usuario.AnyAsync(u => u.Email == model.Email);

        if (emailExiste)
        {
            ModelState.AddModelError("Email", "Este e-mail já está cadastrado.");
        }

        // valida campos específicos de aluno
        if (model.TipoUsuario == "Aluno")
        {
            // valida se o campo está vazio ou se possui espaços em branco
            if (string.IsNullOrWhiteSpace(model.Matricula))
            {
                ModelState.AddModelError("Matricula", "Informe a matrícula.");
            }
            else
            {
                bool matriculaExiste = await _context.Aluno.AnyAsync(a => a.Matricula == model.Matricula);

                if (matriculaExiste)
                {
                    ModelState.AddModelError("Matricula", "Esta matrícula já está cadastrada.");
                }
            }

            if (!model.DataNascimento.HasValue)
            {
                ModelState.AddModelError("DataNascimento", "Informe a data de nascimento.");
            }
            else if (model.DataNascimento.Value >= DateOnly.FromDateTime(DateTime.Today))
            {
                ModelState.AddModelError("DataNascimento", "Data de nascimento inválida.");
            }

            bool cursoExiste = await _context.Curso.AnyAsync(c => c.IdCurso == model.IdCurso);

            if (!cursoExiste)
            {
                ModelState.AddModelError("IdCurso", "Selecione um curso válido.");
            }
        }

        // valida os campos especificos do administrador
        if (model.TipoUsuario == "Adminstrador")
        {
            if (string.IsNullOrWhiteSpace(model.NIF))
            {
                ModelState.AddModelError("NIF", "Informe o NIF.");
            }
            else
            {
                bool nifExiste = await _context.Administrador.AnyAsync(a => a.NIF == model.NIF);

                if (nifExiste)
                {
                    ModelState.AddModelError("NIF", "Este NIF já esta cadastrado.");
                }
            }
        }

        // verifica a extensao da imagem
        if (model.Foto != null)
        {
            // obtem a extensao do arquivo e converte para letras minusculas
            var extensao = Path.GetExtension(model.Foto.FileName).ToLower();

            string[] extensoesPermitidas = { ".jpg", ".jpeg", ".png", ".webp" };

            if (!extensoesPermitidas.Contains(extensao))
            {
                ModelState.AddModelError("Foto", "Formato de imagem inválido.");
            }
        }

        // verifica se existem erros de validacao
        if (!ModelState.IsValid)
        {
            // temos que carregar os cursos novamente, pois o viewbag nao mantem os dados entre as requisicoes
            // para preencher o select novamente, precisamos chamar CarregarCursos()
            await CarregarCursos();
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
        usuario.Senha = _passwordHasher.HashPassword(usuario, model.Senha);

        if (model.Foto != null)
        {
            // wwwroot/imgs/usuarios
            // define a pasta onde as fotos serao armazenadas
            // _environment.WebRootPath: retorna o caminho fisico da pasta wwwroot
            // Path.Combine(): combina as partes do caminho, utilizando separadores do sistema operacional
            var pasta = Path.Combine(_environment.WebRootPath, "imgs", "usuarios");

            // cria a pasta caso ela nao exista
            Directory.CreateDirectory(pasta);

            // obtem a extensao da imagem (que ja validamos antes)
            var extensao = Path.GetExtension(model.Foto.FileName).ToLower();

            // ex: "123456.png"
            var nomeArquivo = Guid.NewGuid().ToString() + extensao;

            // mostra o caminho completo do arquivo
            var caminho = Path.Combine(pasta, nomeArquivo);

            // salva a imagem
            // FileStream(): classe utilizada para realizar operacoes de leitura e escrita em arquivos
            // FileMode.Create: cria um novo arquivo ou sobrescreve um arquivo existente
            using (var stream = new FileStream(caminho, FileMode.Create))
            {
                // CopyToAsync(stream): copia o conteudo da foto que o usuario enviou (model.foto) enviando para o arquivo 
                await model.Foto.CopyToAsync(stream);
            }

            // define o caminho da foto no banco de dados
            usuario.CaminhoFoto = "/imgs/usuarios/" + nomeArquivo;

        }
        //adiciona o usuario ao contexto
        _context.Usuario.Add(usuario);{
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

        // salva o usuario e seu respectivo perfil (adm ou aluno)
        await _context.SaveChangesAsync();

        // armazena uma mensagem temporaria de sucesso
        // podemos estilizar depois
        TempData["Sucesso"] = "Usuário cadastrado com sucesso.";

        return RedirectToAction("Index");
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? busca, int? idCurso, string? tipoUsuario, bool? excluido)
    {
        // cria a consulta dos usuarios e seus relacionamentos (join)
        var consulta = _context.Usuario
            // carrega os dados do aluno e do curso associado a ele
            // Include: carrega um relacionamento direto da entidade principal (usuario)
            .Include(u => u.Aluno)
                // ThenInclude: carrega um relacionamento direto da entidade incluida anteriormente (aluno)
                .ThenInclude(a => a!.IdCursoNavigation)
            .Include(u => u.Administrador)
            // AsQueryable(): permite construir a consulta antes de executa-la
            // possibilita adicionar filtros, ordenacoes e outras condicoes antes da busca no banco de dados
            .AsQueryable();

        // se existir alguma coisa na busca vai procurar por email, nome ou curso
        if (!string.IsNullOrWhiteSpace(busca))
        {
            consulta = consulta.Where(u =>
                u.Nome.Contains(busca) ||
                u.Email.Contains(busca) ||
                (u.Aluno != null &&
                    u.Aluno.IdCursoNavigation.Nome.Contains(busca))
            );
        }

        // filtra pelo curso selecionado
        if (idCurso.HasValue)
        {
            consulta = consulta.Where(u =>
                u.Aluno != null &&
                u.Aluno.IdCurso == idCurso.Value
            );
        }

        // filtra pelo tipo de usuario
        if(tipoUsuario == "Aluno")
        {
            consulta = consulta.Where(u => u.Aluno != null);
        }
        else if(tipoUsuario == "Administrador")
        {
            consulta = consulta.Where(u => u.Administrador != null);
        }
        
        if(excluido.HasValue)
        {
            consulta = consulta.Where(u => u.Excluido == excluido.Value);
        }

        // carrega os cursos disponiveis para o filtro
        await CarregarCursos();

        // mantem os valores preenchidos nos campos de busca e filtros
        ViewBag.Busca = busca;
        ViewBag.IdCurso = idCurso;
        ViewBag.TipoUsuario = tipoUsuario;
        ViewBag.Excluido = excluido;

        var usuario = await consulta 
            .OrderBy(u => u.Nome)
            .ToListAsync();

        // retorna a visualizacao da index(listagem de usuarios), com os usuarios encontrados(com filtro ou nao).
        return View(usuario);
    }
}