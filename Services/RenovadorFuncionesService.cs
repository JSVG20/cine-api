using TaskManagerAPI.Data;
using TaskManagerAPI.Options;

namespace TaskManagerAPI.Services;

// Mantiene siempre vigentes los horarios de los proximos dias: corre al arrancar la API y despues cada
// Cine:Funciones:RenovarCadaHoras horas.
// Si falla (por ejemplo la base de datos no responde) solo lo registra en el log y lo reintenta en el siguiente ciclo.
public class RenovadorFuncionesService : BackgroundService
{
    private readonly CineOpciones _cine;
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<RenovadorFuncionesService> _log;

    public RenovadorFuncionesService(CineOpciones cine, IServiceScopeFactory scopes, ILogger<RenovadorFuncionesService> log)
    {
        _cine = cine;
        _scopes = scopes;
        _log = log;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var temporizador = new PeriodicTimer(TimeSpan.FromHours(_cine.Funciones.RenovarCadaHoras));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<CineDbContext>();
                var nuevas = await GeneradorFunciones.GenerarAsync(db, _cine.Funciones, ct: stoppingToken);
                if (nuevas > 0) _log.LogInformation("Se generaron {Cantidad} funciones nuevas.", nuevas);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "No se pudieron renovar las funciones; se reintentara en el siguiente ciclo.");
            }

            try
            {
                await temporizador.WaitForNextTickAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}