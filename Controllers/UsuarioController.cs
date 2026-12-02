
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Projeto_Bibliotec_MVC.Data;
using Projeto_Bibliotec_MVC.Models;

namespace Projeto_Bibliotec_MVC;

[Authorize(Roles = "Administrador")]
public class UsuarioController : Controller
{
    private readonly AppDbContext _context;

// Permite acssar as informações do ambinte da aplicação, como o caminho da pasta wwwwroot
    private readonly IWebHostEnvironment _environment;
    private readonly IPasswordHasher<Usuario> _passwordHasher;

    public UsuarioController(AppDbContext context,IWebHostEnvironment environment,IPasswordHasher<Usuario> passwordHasher)
    { 
    _context = context;
    _environment = environment;
    _passwordHasher = passwordHasher;
    }

// carrega os cursos cadastrados no banco de dados
// Viewbag -> utiliza tipagem dinâmica, permitindo criar e acessar as propriedades sem precisar realizar uma conversão 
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
        if(model.TipoUsuario != "Aluno" && model.TipoUsuario != "Administrador")
        {
            ModelState.AddModelError("Tipousuario", "Tipo de usuário inválido.");
        }

        bool emailExiste = await _context.Usuario.AnyAsync(u => u.Email == model.Email);

        if(emailExiste)
        {
            ModelState.AddModelError("Email", "Este e-mail já está cadastrado.");
        }

        // valida campos especificos
        if(model.TipoUsuario == "Aluno")
        {
            // valida se o campo está vazio ou se possui espaços em branco
            if(string.IsNullOrWhiteSpace(model.Matricula))
            {
                ModelState.AddModelError("Matricula", "Informe a matricula.");
            }
            else
            {
                bool matriculaExiste = await _context.Aluno.AnyAsync(a => a.Matricula == model.Matricula);

                if(matriculaExiste)
                {
                    ModelState.AddModelError("Matricula", "Esta matrícula ja está cadastrada.");
                }
            }

            if(!model.DataNascimento.HasValue)
            {
                ModelState.AddModelError("DataNascimento", "Informe a data de nascimento");
            }
            else if( model.DataNascimento.Value >= DateOnly.FromDateTime(DateTime.Today))
            {
                ModelState.AddModelError("DataNascimento", "data de nascimento inválida");
            }

            bool cursoExiste = await _context.Curso.AnyAsync(c => c.IdCurso == model.IdCurso);
            if(!cursoExiste)
            {
                ModelState.AddModelError("IdCurso", "Selecione um curso válido");
            }
        }

        // valida os campos especificos do administrador
        if(model.TipoUsuario == "Administrador")
        {
            if(string.IsNullOrWhiteSpace(model.NIF))
            {
                ModelState.AddModelError("NIF", "Informe o NIF.");
            }
            else
            {
                bool nifExiste = await _context.Administrador.AnyAsync(a => a.NIF == model.NIF);

                if(nifExiste)
                {
                    ModelState.AddModelError("NIF", "Este NIF já está cadastrado.");
                }
            }
        } 

        //  verifica a extensão da imagem
        if(model.Foto != null)
        {
            // obtem a extensão do arquivo e converte para minúsculo
            var extensao = Path.GetExtension(model.Foto.FileName).ToLower();

            string[] extensoesPermitidas = { ".jpg", ".jpeg", ".png", ".webp" };

            // Verifica se a extensão do arquivo está na lista de extensões permitidas
            // Contains -> verifica se determinado valor esta dentro do array e retorna true ou false
            if(!extensoesPermitidas.Contains(extensao))
            {
                ModelState.AddModelError("Foto", "Formato de imagem inválida.");
            }
        }  

        // Verifica se existem erros de validação 
        if(!ModelState.IsValid)
        {
            // temos que carregar os cursos novamente, pois o viewbag não mantem os dados entre as requisisções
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

        if(model.Foto != null)
        {
            // wwwroot/imgs/usuarios
            // Define a pasta onde as fotos sao armazenadas
            // _environment.WebRootPath -> retorna o caminho fisico da pasta wwwroot
            // Path.Combine()-> combina as partes docaminho , utilizando separadores do sistema operacional
            // "imgs", "usuarios" -> são as subpastas onde as imagens serão armazenadas
           var pasta = Path.Combine(_environment.WebRootPath, "imgs", "usuarios");

            // Cria a pasta caso ela não exista
           Directory.CreateDirectory(pasta);

            // Obtem a extensão da imagem( wue ja validamos antes)
           var extensao = Path.GetExtension(model.Foto.FileName).ToLower();

        //    "ex: 123456.png"
        var nomeArquivo = Guid.NewGuid().ToString() + extensao;

        // Monta o caminho completo do arquivo
        var caminho = Path.Combine(pasta, nomeArquivo);

        // Salva a imagem
        // FileStream -> classe utilizada para realizar operações de leitura e escrista em arquivos
        // FileMode.Create -> cria um novo arquivo, se o arquivo já existir, ele será substituido
        using(var stream = new FileStream(caminho, FileMode.Create))
            {
                // CopyToAsync -> copia o conteúdo da foto que o usuário enviou(model.Foto) enviando para o arquivo.
                await model.Foto.CopyToAsync(stream);
            }

            // Define o caminhho da foto no banco de dados.
            usuario.CaminhoFoto = "/imgs/usuarios/" + nomeArquivo;

        }


            // adiciona o usuário ao contexto
            _context.Usuario.Add(usuario);

            // Cria o registro especifico do aluno
            if(model.TipoUsuario == "Aluno")
            {
                Aluno aluno = new Aluno
                {
                    IdAlunoNavigation = usuario,
                    Matricula = model.Matricula,
                    Celular = model.Celular,
                    DataNascimento = model.DataNascimento.Value,
                    IdCurso = model.IdCurso!.Value

                };

                _context.Aluno.Add(aluno);
            }

            if(model.TipoUsuario == "Administrador")
            {
                Administrador administrador = new Administrador
                {
                    IdAdministradorNavigation = usuario,
                    NIF = model.NIF
                };

                _context.Administrador.Add(administrador);
            }   

            // Salva o usuario e seu respectivo perfil(adm ou aluno
            await _context.SaveChangesAsync();

            // Armazena uma mensagem temporaria de sucesso
            // podeos estilizar depois
            TempData["Sucesso"] = "Usuário cadastrado com sucesso.";

            return RedirectToAction("Index");
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? busca, int? IdCurso, string? TipoUsuario, bool? excluido)
    {
        // Cria a consulta dos usuarios e seus relacionamentos(JOIN)
       var consulta = _context.Usuario
    //    Carrega os dados do aluno e do curso associado a ele
    // Include: carrega um relacionamento direto da entidade principal (usuario)
        .Include(u => u.Aluno)
        // ThenInclude: carrega um relacionamento direto da entidade incluida anteriormente(aluno)
        .ThenInclude(a => a!.IdCursoNavigation)
        .Include(u => u.Administrador)
        // AsQueryable(): Permite construir a consulta antes de executa la 
        // possibilitando adicionar filtros , ordenações e outras condções antes da busca no banco de dados
        .AsQueryable();


    // se existir alguma coisa na busca, vai procurar por email, nome ou curso
        if(!string.IsNullOrWhiteSpace(busca))
        {
            consulta = consulta.Where(u =>
            u.Nome.Contains(busca) || 
            u.Email.Contains(busca) ||
            (u.Aluno != null &&
                 u.Aluno.IdCursoNavigation.Nome.Contains(busca))
            );
        }

        // Filtra pelo curso selecionado
        if(IdCurso.HasValue)
        {
            consulta = consulta.Where(u =>
             u.Aluno != null &&
              u.Aluno.IdCurso == IdCurso.Value
            );
        }
        
        // Filtra pelo tipo do usuario
        if(TipoUsuario == "Aluno")
        {
            consulta = consulta.Where(u => u.Aluno != null);
        }
        else if(TipoUsuario == "Administrador")
        {
            consulta = consulta.Where(u => u.Administrador != null);
        }
        
        // Filtra pelo status do usuario
        if(excluido.HasValue)
        {
            consulta = consulta.Where(u => u.Excluido == excluido.Value);
        }


        // Carrega os cursos disponiveis para o filtro
        await CarregarCursos();

        ViewBag.Busca = busca;
        ViewBag.IdCurso = IdCurso;
        ViewBag.TipoUsuario = TipoUsuario;
        ViewBag.Excluido = excluido;

        // executa a consulta e orderna os usuarios pelo nome
        var usuarios = await consulta
        .OrderBy(u => u.Nome)
        .ToListAsync();

    // retorna a vizualização da index(listagem de usuarios), com os usuarios filtrados e ordenados
        return View(usuarios);

    }
}
