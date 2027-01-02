namespace TaskManagerAPI.Options;

public class CineOpciones
{
    public MarcaOpciones Marca { get; set; } = new();
    public FuncionesOpciones Funciones { get; set; } = new();
    public List<SedeOpciones> Sedes { get; set; } = new();
    public string PrefijoSala { get; set; } = string.Empty;
    public CatalogosOpciones Catalogos { get; set; } = new();
    public RegistroOpciones Registro { get; set; } = new();
    public VerificacionOpciones Verificacion { get; set; } = new();
    public SeguridadOpciones Seguridad { get; set; } = new();
    public AdminOpciones Admin { get; set; } = new();
    public AsientosOpciones Asientos { get; set; } = new();
    public PagosOpciones Pagos {  get; set; } = new(); 


    public void Validar()
    {
        var faltas = new List<string>();

        void Texto(string valor, string ruta) { if (string.IsNullOrWhiteSpace(valor)) faltas.Add(ruta); }
        void Positivo(int valor, string ruta) { if (valor <= 0) faltas.Add(ruta); }
        void Lista(ICollection<string> valor, string ruta) { if (valor is null || valor.Count == 0) faltas.Add(ruta); }

        Texto(Marca.Nombre, "Cine:Marca:Nombre");
        Texto(PrefijoSala, "Cine:PrefijoSala");

        var f = Funciones;
        Positivo(f.DiasProgramados, "Cine:Funciones:DiasProgramados");
        Positivo(f.MaxPorDia, "Cine:Funciones:MaxPorDia");
        Positivo(f.FuncionesPorSalaYDia, "Cine:Funciones:FuncionesPorSalaYDia");
        Positivo(f.SeparacionMin, "Cine:Funciones:SeparacionMin");
        Positivo(f.Escalones, "Cine:Funciones:Escalones");
        Positivo(f.EscalonMin, "Cine:Funciones:EscalonMin");
        Positivo(f.LimpiezaMin, "Cine:Funciones:LimpiezaMin");
        Positivo(f.PasoMin, "Cine:Funciones:PasoMin");
        Positivo(f.RenovarCadaHoras, "Cine:Funciones:RenovarCadaHoras");
        if (f.PrimeraFuncion <= TimeSpan.Zero) faltas.Add("Cine:Funciones:PrimeraFuncion");
        if (f.PrimeraFuncionFamiliar <= TimeSpan.Zero) faltas.Add("Cine:Funciones:PrimeraFuncionFamiliar");
        if (f.UltimoInicio <= TimeSpan.Zero) faltas.Add("Cine:Funciones:UltimoInicio");
        Texto(f.FormatoPorDefecto, "Cine:Funciones:FormatoPorDefecto");
        Texto(f.IdiomaGeneral, "Cine:Funciones:IdiomaGeneral");
        Texto(f.IdiomaFamiliar, "Cine:Funciones:IdiomaFamiliar");
        if (f.GenerosFamiliares is null) faltas.Add("Cine:Funciones:GenerosFamiliares");
        if (f.Precios is null || f.Precios.Count == 0) faltas.Add("Cine:Funciones:Precios");
        else if (!f.Precios.ContainsKey(f.FormatoPorDefecto)) faltas.Add("Cine:Funciones:Precios (debe incluir el FormatoPorDefecto)");

        if (Sedes.Count == 0 || Sedes.Any(s => string.IsNullOrWhiteSpace(s.Nombre) || s.Salas <= 0))
            faltas.Add("Cine:Sedes (cada sede necesita Nombre y Salas > 0)");

        Lista(Catalogos.Ciudades, "Cine:Catalogos:Ciudades");
        Lista(Catalogos.Generos, "Cine:Catalogos:Generos");
        Lista(Catalogos.Clasificaciones, "Cine:Catalogos:Clasificaciones");
        Texto(Catalogos.ColorPorDefectoA, "Cine:Catalogos:ColorPorDefectoA");
        Texto(Catalogos.ColorPorDefectoB, "Cine:Catalogos:ColorPorDefectoB");
        if (f.GenerosFamiliares is not null && f.GenerosFamiliares.Any(g => !Catalogos.Generos.Contains(g)))
            faltas.Add("Cine:Funciones:GenerosFamiliares (todos deben estar en Cine:Catalogos:Generos)");

        Positivo(Registro.EdadMinima, "Cine:Registro:EdadMinima");

        Positivo(Verificacion.Digitos, "Cine:Verificacion:Digitos");
        Positivo(Verificacion.MinutosVigencia, "Cine:Verificacion:MinutosVigencia");
        Positivo(Verificacion.MaximoIntentos, "Cine:Verificacion:MaximoIntentos");
        Positivo(Verificacion.SegundosEntreEnvios, "Cine:Verificacion:SegundosEntreEnvios");

        Positivo(Seguridad.JwtHoras, "Cine:Seguridad:JwtHoras");
        Positivo(Seguridad.IntentosAuthPorMinuto, "Cine:Seguridad:IntentosAuthPorMinuto");

        Positivo(Admin.MaximoResultadosUsuarios, "Cine:Admin:MaximoResultadosUsuarios");
        Positivo(Admin.MaximoDiasReporte, "Cine:Admin:MaximoDiasReporte");
        Positivo(Admin.DiasReportePorDefecto, "Cine:Admin:DiasReportePorDefecto");
        if (Asientos.Filas is < 1 or > 26) faltas.Add("Cine:Asientos:Filas (entre 1 y 26");
        Positivo(Asientos.Columnas, "Cine:Asientos:Columnas");
        Positivo(Asientos.MaxPorCompra, "Cine:Asientos:MaxPorCompra");
        Positivo(Asientos.MinutosRetencion, "Cine:Asientos:MinutosRetencion");
        Texto(Pagos.PrefijoCodigo, "Cine:Pagos:PrefijoCodigo");

        if (faltas.Count > 0)
            throw new InvalidOperationException("Falta o es invalida la configuracion: " + string.Join(", ", faltas) + ". Revisa appsettings.json (seccion \"Cine\").");
    }
}

public class MarcaOpciones
{
    public string Nombre { get; set; } = string.Empty;
}

public class FuncionesOpciones
{
    public int DiasProgramados { get; set; }
    public int MaxPorDia { get; set; }
    public int FuncionesPorSalaYDia { get; set; }
    public int SeparacionMin { get; set; }
    public int Escalones { get; set; }
    public int EscalonMin { get; set; }
    public int LimpiezaMin { get; set; }
    public int PasoMin { get; set; }
    public int RenovarCadaHoras { get; set; }
    public TimeSpan PrimeraFuncion { get; set; }
    public TimeSpan PrimeraFuncionFamiliar { get; set; }
    public TimeSpan UltimoInicio { get; set; }
    public string FormatoPorDefecto { get; set; } = string.Empty;
    public string IdiomaGeneral { get; set; } = string.Empty;
    public string IdiomaFamiliar { get; set; } = string.Empty;
    public List<string> GenerosFamiliares { get; set; } = new();
    public Dictionary<string, decimal> Precios { get; set; } = new();  
}

public class SedeOpciones
{
    public string Nombre { get; set; } = string.Empty;
    public int Salas { get; set; }
}

public class CatalogosOpciones
{
    public List<string> Ciudades { get; set; } = new();
    public List<string> Generos { get; set; } = new();
    public List<string> Clasificaciones { get; set; } = new();
    public string ColorPorDefectoA { get; set; } = string.Empty;
    public string ColorPorDefectoB { get; set; } = string.Empty;
}

public class RegistroOpciones
{
    public int EdadMinima { get; set; }
}

public class VerificacionOpciones
{
    public int Digitos { get; set; }
    public int MinutosVigencia { get; set; }
    public int MaximoIntentos { get; set; }
    public int SegundosEntreEnvios { get; set; }
}

public class SeguridadOpciones
{
    public int JwtHoras { get; set; }
    public int IntentosAuthPorMinuto { get; set; }
}

public class AdminOpciones
{
    public int MaximoResultadosUsuarios { get; set; }
    public int MaximoDiasReporte { get; set; }
    public int DiasReportePorDefecto { get; set; }
}

public class AsientosOpciones
{
    public int Filas {  get; set; }
    public int Columnas { get; set; }
    public int MaxPorCompra {  get; set; }
    public int MinutosRetencion {  get; set; }
}

public class PagosOpciones
{
    public string PrefijoCodigo { get; set; } = string.Empty;

}
