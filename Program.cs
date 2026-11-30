using DotNetEnv;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Projeto_Bibliotec_MVC.Data;
using Projeto_Bibliotec_MVC.Models;

// Carrega as variaveis de ambiente do arquivo .env
// a ordem é importante -> precisamos carregar as variaveis de ambiente(env) antes de inicializar as configurações da aplicação.
Env.Load();

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<AppDbContext>(options => 
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("ConexaoPadrao")
    )
);

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        // Pagina para qual o usuario sera direcionado caso não esteja autenticado.
        options.LoginPath = "/Login/Index";

        // Pagina para qual o usuario será direcionado caso não tenha permissão,
        options.AccessDeniedPath = "/Login/AcessoNegado";

        // define o tempo de validade da autenticação
        options.ExpireTimeSpan = TimeSpan.FromHours(2);

        // Renova a validade da autenticação conforme a atividade do usuario
        options.SlidingExpiration = true;

    });

    // Registra os recursos de autorização
    builder.Services.AddAuthorization();

// Registra o serviço responsavel pela geração e validação de hash de senhas
builder.Services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();

var app = builder.Build();
            
// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

// A ordem é importante -> primeiro identifica o usuario, depois ve se ele tem permissao
// primeiro -> useAuthentication();
// depois -> Useauthorization();

// Identifica o usuario do cookie de autenticação
app.UseAuthentication();

// Verifica se o usuario possui permissao para acessar o recurso solicitado
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Login}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
