using Microsoft.AspNetCore.Mvc;
using TaskManagerAPI.DTOs;
using TaskManagerAPI.Models;
using TaskManagerAPI.Options;

namespace TaskManagerAPI.Controllers;

// Listas y reglas que el frontend necesita para armar formularios (ciudades, generos, etc.).
// Es publico: no contiene datos de nadie, y asi el frontend no tiene que repetir estos valores.
[ApiController]
[Route("api/[controller]")]
public class CatalogosController : ControllerBase
{
    private readonly CineOpciones _cine;

    public CatalogosController(CineOpciones cine)
    {
        _cine = cine;
    }

    [HttpGet]
    [ResponseCache(Duration = 300)]
    public ActionResult<CatalogosDto> Obtener() => Ok(new CatalogosDto(
        _cine.Catalogos.Ciudades,
        _cine.Catalogos.Generos,
        _cine.Catalogos.Clasificaciones,
        Roles.Todos,
        _cine.Catalogos.ColorPorDefectoA,
        _cine.Catalogos.ColorPorDefectoB,
        new ReglasDto(
            RegisterDto.PasswordMinimo,
            RegisterDto.PasswordMaximo,
            _cine.Registro.EdadMinima,
            _cine.Verificacion.Digitos,
            _cine.Verificacion.MinutosVigencia,
            _cine.Verificacion.SegundosEntreEnvios)));
}