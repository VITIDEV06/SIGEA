using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace SIGEA.Data;

/// <summary>
/// CLASE DE CONEXIÓN. Centraliza la obtención y validación de la cadena de conexión
/// a SQL Server. Ninguna otra clase del sistema conoce la cadena de conexión.
/// </summary>
public class ConexionBD
{
    public const string NombreCadena = "SigeaDb";
    private readonly string _cadena;

    public ConexionBD(IConfiguration configuration)
    {
        _cadena = configuration.GetConnectionString(NombreCadena)
            ?? throw new InvalidOperationException($"No se encontró la cadena de conexión '{NombreCadena}' en appsettings.json.");

        // Se valida que sea una cadena de conexión bien formada (falla temprano).
        var builder = new SqlConnectionStringBuilder(_cadena);
        if (string.IsNullOrWhiteSpace(builder.DataSource))
            throw new InvalidOperationException("La cadena de conexión no indica el servidor (Server / Data Source).");
    }

    public string Cadena => _cadena;

    /// <summary>Nombre de la base de datos configurada.</summary>
    public string BaseDatos => new SqlConnectionStringBuilder(_cadena).InitialCatalog;

    /// <summary>Servidor configurado.</summary>
    public string Servidor => new SqlConnectionStringBuilder(_cadena).DataSource;

    /// <summary>Crea una conexión ADO.NET (por si se requiere ejecutar SQL directo, siempre parametrizado).</summary>
    public SqlConnection CrearConexion() => new(_cadena);

    /// <summary>Prueba la conexión con el servidor. Útil para la página de diagnóstico.</summary>
    public async Task<(bool Ok, string Mensaje)> ProbarAsync(CancellationToken ct = default)
    {
        try
        {
            var builder = new SqlConnectionStringBuilder(_cadena) { InitialCatalog = "master", ConnectTimeout = 5 };
            await using var cn = new SqlConnection(builder.ConnectionString);
            await cn.OpenAsync(ct);
            return (true, $"Conectado a {cn.DataSource} (SQL Server {cn.ServerVersion}).");
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    /// <summary>
    /// Genera un respaldo completo (.bak) de la base de datos en la carpeta indicada y lo verifica.
    /// La ruta y el nombre de la BD viajan como parámetros (sin concatenar SQL).
    /// </summary>
    public async Task<string> RespaldarAsync(string carpeta, CancellationToken ct = default)
    {
        Directory.CreateDirectory(carpeta);
        var archivo = Path.Combine(Path.GetFullPath(carpeta), $"{BaseDatos}_{DateTime.Now:yyyyMMdd_HHmmss}.bak");

        await using var cn = CrearConexion();
        await cn.OpenAsync(ct);
        await using (var cmd = cn.CreateCommand())
        {
            cmd.CommandTimeout = 300;
            cmd.CommandText = "BACKUP DATABASE @bd TO DISK = @ruta WITH FORMAT, INIT, NAME = @nombre; RESTORE VERIFYONLY FROM DISK = @ruta;";
            cmd.Parameters.AddWithValue("@bd", BaseDatos);
            cmd.Parameters.AddWithValue("@ruta", archivo);
            cmd.Parameters.AddWithValue("@nombre", $"{BaseDatos} - Respaldo completo");
            await cmd.ExecuteNonQueryAsync(ct);
        }
        return archivo;
    }
}
