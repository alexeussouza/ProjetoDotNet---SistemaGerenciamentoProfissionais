using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.EntityFrameworkCore;
using Projeto1_IF.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace Projeto1_IF
{
    [Authorize(Roles = "GerenteGeral,GerenteMedico,GerenteNutricionista, Medico, Nutricionista")]
    public class TbProfissionalsController : Controller
    {
        private readonly db_IFContext _context;

        public TbProfissionalsController(db_IFContext context)
        {
            _context = context;
        }

        public enum Plano
        {
            MedicoTotal = 1,
            MedicoParcial = 2,
            Nutricionista = 3
        }


        [Authorize]
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            var query = _context.TbProfissional.AsQueryable();

            if (User.IsInRole("GerenteGeral"))
            {
                // sem filtro
            }
            // 🔹 Médicos e nutricionistas veem apenas seus próprios dados
            else if (User.IsInRole("Medico") || User.IsInRole("Nutricionista"))
            {
                query = query.Where(p => p.IdUser == userId);
            }
            // 🔹 GerenteMedico vê todos os médicos
            else if (User.IsInRole("GerenteMedico"))
            {
                query = query.Where(p => p.Especialidade == "Medico");
            }
            // 🔹 GerenteNutricionista vê todos os nutricionistas
            else if (User.IsInRole("GerenteNutricionista"))
            {
                query = query.Where(p => p.Especialidade == "Nutricionista");
            }
            // 🔹 GerenteGeral vê todos — sem filtro

            // 🔹 Projeta os dados seguros
            var db_IFContent = await query
                .OrderBy(p => p.Nome) // ordena por nome
                .Select(pro => new TbProfissionalResumido
            {
                Nome = pro.Nome,
                Cidade = pro.IdCidadeNavigation.Nome,
                NomePlano = pro.IdContratoNavigation.IdPlanoNavigation.Nome,
                Cpf = pro.Cpf,
                CrmCrn = pro.CrmCrn,
                Especialidade = pro.Especialidade,
                Logradouro = pro.Logradouro,
                IdProfissional = pro.IdProfissional,
                Numero = pro.Numero,
                Bairro = pro.Bairro,
                Cep = pro.Cep,
                Estado = pro.Estado,
                Ddd1 = pro.Ddd1,
                Ddd2 = pro.Ddd2,
                Telefone1 = pro.Telefone1,
                Telefone2 = pro.Telefone2,
                Salario = pro.Salario,
            }).ToListAsync();

            return View(db_IFContent);
        }


        // GET: TbProfissionals/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            TbProfissional? tbProfissional = await _context.TbProfissional
                .Include(t => t.IdCidadeNavigation)
                .Include(t => t.IdContratoNavigation)
                .Include(t => t.IdTipoAcessoNavigation)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.IdProfissional == id);
            if (tbProfissional == null)
            {
                return NotFound();
            }

            return View(tbProfissional);
        }

        [Authorize(Roles = "GerenteGeral")]
        // GET: TbProfissionals/Create
        public IActionResult Create()
        {
            ViewData["IdCidade"] = new SelectList(_context.TbCidade, "IdCidade", "Nome");
            ViewData["IdPlano"] = new SelectList(_context.TbPlano, "IdPlano", "Nome");
            ViewData["IdTipoAcesso"] = new SelectList(_context.TbTipoAcesso, "IdTipoAcesso", "Nome");
            return View();
        }

        // POST: TbProfissionals/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
       
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IdTipoProfissional,IdContrato,IdTipoAcesso,IdCidade,Nome,Cpf,CrmCrn,Especialidade,Logradouro,Numero,Bairro,Cep,Cidade,Estado,Ddd1,Ddd2,Telefone1,Telefone2,Salario")] TbProfissional tbProfissional, [Bind("IdPlano")] TbContrato IdContratoNavigation)
        {
            ModelState.Remove("IdUser");
            ModelState.Remove("IdContrato");
           try
            {
                if (ModelState.IsValid)
                {
                    ////////////////////////////////////////////////
                    IdContratoNavigation.DataInicio = DateTime.UtcNow;
                    IdContratoNavigation.DataFim = IdContratoNavigation.DataInicio.Value.AddMonths(1);
                    _context.Add(IdContratoNavigation);
                    await _context.SaveChangesAsync(); // cria o id do contrato

                    var userManager = HttpContext.RequestServices.GetService<UserManager<IdentityUser>>();
                    if (userManager != null)
                    {
                        var email = User.Identity?.Name;
                        if (email != null)
                        {
                            var user = await userManager.FindByEmailAsync(email);
                            
                            if (user == null)
                            {
                                return NotFound();
                            }
                            tbProfissional.IdUser = user.Id;

                            if (tbProfissional.Especialidade.ToLower() == "medico")
                            {
                                await userManager.AddToRoleAsync(user, "Medico");
                            }
                            else
                            {
                                await userManager.AddToRoleAsync(user, "Nutricionista");
                            }
                            // Adiciona Role
                        }
                        else
                        {
                            return NotFound();
                        }
                    }
                    else
                    {
                        return NotFound();
                    }

                    tbProfissional.IdContrato = IdContratoNavigation.IdContrato;    // salva idcontrato como chave secundaria

                    _context.Add(tbProfissional);
                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
            }
            catch(Exception e)
            {
                ModelState.AddModelError("", "impossivel salver: " + e.ToString);
            }
            ViewData["IdCidade"] = new SelectList(_context.TbCidade, "IdCidade", "Nome", tbProfissional.IdCidade);
            ViewData["IdContrato"] = new SelectList(_context.TbContrato, "IdContrato", "Nome", IdContratoNavigation.IdPlano);
            ViewData["IdTipoAcesso"] = new SelectList(_context.TbTipoAcesso, "IdTipoAcesso", "Nome", tbProfissional.IdTipoAcesso);
            return View(tbProfissional);
        }

        // GET: TbProfissionals/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return RedirectToAction("Error", "Home");
            }

            var tbProfissional = await _context.TbProfissional.Include(t => t.IdContratoNavigation).FirstOrDefaultAsync(s => s.IdProfissional == id);
            if (tbProfissional == null)
            {
                return NotFound();
            }
            ViewData["IdCidade"] = new SelectList(_context.TbCidade, "IdCidade", "Nome", tbProfissional.IdCidade);
            ViewData["IdContrato"] = new SelectList(_context.TbPlano, "IdPlano", "Nome", tbProfissional.IdContratoNavigation.IdPlano);
            ViewData["IdTipoAcesso"] = new SelectList(_context.TbTipoAcesso, "IdTipoAcesso", "Nome", tbProfissional.IdTipoAcesso);
            return View(tbProfissional);
        }

        [HttpPost, ActionName("Edit")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditPost(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            // Carrega o profissional com navegação para contrato
            var tbProfissional = await _context.TbProfissional
                .Include(p => p.IdContratoNavigation)
                .FirstOrDefaultAsync(p => p.IdProfissional == id);

            if (tbProfissional == null)
            {
                return NotFound();
            }

            // Atualiza os dados do profissional
            if (await TryUpdateModelAsync<TbProfissional>(
                tbProfissional,
                "",
                p => p.IdTipoAcesso, p => p.IdCidade, p => p.Nome, p => p.Cpf, p => p.CrmCrn,
                p => p.Especialidade, p => p.Logradouro, p => p.Numero, p => p.Bairro, p => p.Cep, p => p.Cidade, p => p.Estado,
                p => p.Ddd1, p => p.Ddd2, p => p.Telefone1, p => p.Telefone2, p => p.Salario))
            {
                try
                {
                    // Atualiza o plano do contrato (IdPlano)
                    if (int.TryParse(Request.Form["IdContrato"], out int novoIdPlano))
                    {
                        tbProfissional.IdContratoNavigation.IdPlano = novoIdPlano;
                    }

                    await _context.SaveChangesAsync();
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateException ex)
                {
                    ModelState.AddModelError("", "Erro ao salvar: " + ex.Message);
                    if (ex.InnerException != null)
                    {
                        ModelState.AddModelError("", "Detalhes técnicos: " + ex.InnerException.Message);
                    }
                }
            }

            // Recarrega os dados para os selects
            ViewData["IdCidade"] = new SelectList(_context.TbCidade, "IdCidade", "Nome", tbProfissional.IdCidade);
            ViewData["IdContrato"] = new SelectList(_context.TbPlano, "IdPlano", "Nome", tbProfissional.IdContratoNavigation.IdPlano);
            ViewData["IdTipoAcesso"] = new SelectList(_context.TbTipoAcesso, "IdTipoAcesso", "Nome", tbProfissional.IdTipoAcesso);

            return View(tbProfissional);
        }


        // GET: TbProfissionals/Delete/5
        [Authorize(Roles = "GerenteGeral, GerenteMedico, GerenteNutricionista")]
        public async Task<IActionResult> Delete(int? id, bool? saveChaangesError = false)
        {
            if (id == null)
            {
                return NotFound();
            }

            var tbProfissional = await _context.TbProfissional
                .Include(t => t.IdCidadeNavigation)
                .Include(t => t.IdTipoAcessoNavigation)
                .Include(t => t.IdContratoNavigation)
                .ThenInclude(t => t.IdPlanoNavigation)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.IdProfissional == id);
            if (tbProfissional == null)
            {
                return NotFound();
            }
            if (saveChaangesError.GetValueOrDefault())
            {
                ViewData["ErrorMessage"] = "Não foi possível excluir este profissional porque ele está vinculado a um paciente. Remova os vínculos antes de tentar novamente.";
            }

            return View(tbProfissional);
        }

        // POST: TbProfissionals/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var tbProfissional = await _context.TbProfissional.FindAsync(id);
            if (tbProfissional == null)
            {
                return RedirectToAction(nameof(Index)); // Se não existe, volta para a lista
            }
            try
            {
                _context.TbProfissional.Remove(tbProfissional);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index)); // retorna para o Index após excluir
            }
            catch (DbUpdateException ex)
            {
                return RedirectToAction(nameof(Delete), new {id = id, savechangesError = true});
            }
        }
    }
}
