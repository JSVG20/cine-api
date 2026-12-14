using TaskManagerAPI.Data;

namespace TaskManagerAPI.Services;
public class RenovadorFuncionesService : BackgroundService
{
    private static readonly TimeSpan Intervalo = TimeSpan.FromHours(6);

    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<RenovadorFuncionesService> _log;

    public RenovadorFuncionesService(IServiceScopeFactory scopes, ILogger<RenovadorFuncionesService> log)
    {
        _scopes = scopes;
        _log = log;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var temporizador = new PeriodicTimer(Intervalo);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<CineDbContext>();
                var nuevas = await GeneradorFunciones.GenerarAsync(db, ct: stoppingToken);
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