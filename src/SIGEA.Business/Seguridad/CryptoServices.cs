using System.Security.Cryptography;
using System.Text;
using SIGEA.Domain.Contracts;

namespace SIGEA.Business.Seguridad;

/// <summary>
/// Implementación 1 del contrato: HASH DE CONTRASEÑAS con PBKDF2-HMAC-SHA256,
/// sal aleatoria de 16 bytes y 210 000 iteraciones (recomendación OWASP 2023+).
/// Formato almacenado: PBKDF2$iteraciones$salBase64$hashBase64
/// </summary>
public sealed class Pbkdf2PasswordService : ICryptoService
{
    private const int Iteraciones = 210_000;
    private const int TamSal = 16;
    private const int TamHash = 32;

    public string Algoritmo => "PBKDF2-HMAC-SHA256";

    public string Transformar(string entrada)
    {
        var sal = RandomNumberGenerator.GetBytes(TamSal);
        var hash = Rfc2898DeriveBytes.Pbkdf2(entrada, sal, Iteraciones, HashAlgorithmName.SHA256, TamHash);
        return $"PBKDF2${Iteraciones}${Convert.ToBase64String(sal)}${Convert.ToBase64String(hash)}";
    }

    public bool Verificar(string entrada, string transformado)
    {
        try
        {
            var partes = transformado.Split('$');
            if (partes.Length != 4 || partes[0] != "PBKDF2") return false;
            var iteraciones = int.Parse(partes[1]);
            var sal = Convert.FromBase64String(partes[2]);
            var esperado = Convert.FromBase64String(partes[3]);
            var calculado = Rfc2898DeriveBytes.Pbkdf2(entrada, sal, iteraciones, HashAlgorithmName.SHA256, esperado.Length);
            // Comparación en tiempo constante: evita ataques de temporización.
            return CryptographicOperations.FixedTimeEquals(calculado, esperado);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}

/// <summary>
/// Implementación 2 del contrato: FIRMA DIGITAL RSA-2048 con SHA-256 (PKCS#1 v1.5).
/// La llave privada firma los certificados; la pública permite a cualquiera verificarlos.
/// Garantiza integridad y NO REPUDIO de los certificados emitidos.
/// </summary>
public sealed class RsaFirmaDigitalService : ICryptoService, IDisposable
{
    private readonly RSA _rsa;

    public RsaFirmaDigitalService(string carpetaLlaves)
    {
        Directory.CreateDirectory(carpetaLlaves);
        var privada = Path.Combine(carpetaLlaves, "sigea_privada.pem");
        var publica = Path.Combine(carpetaLlaves, "sigea_publica.pem");
        _rsa = RSA.Create();

        if (File.Exists(privada))
        {
            _rsa.ImportFromPem(File.ReadAllText(privada));
        }
        else
        {
            // Primera ejecución: se genera el par de llaves y se guarda en disco (fuera de wwwroot).
            _rsa.KeySize = 2048;
            File.WriteAllText(privada, _rsa.ExportRSAPrivateKeyPem());
            File.WriteAllText(publica, _rsa.ExportSubjectPublicKeyInfoPem());
        }
        if (!File.Exists(publica)) File.WriteAllText(publica, _rsa.ExportSubjectPublicKeyInfoPem());
        LlavePublicaPem = File.ReadAllText(publica);
    }

    public string Algoritmo => "RSA-2048/SHA-256";

    public string LlavePublicaPem { get; }

    public string Transformar(string entrada)
    {
        var firma = _rsa.SignData(Encoding.UTF8.GetBytes(entrada), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return Convert.ToBase64String(firma);
    }

    public bool Verificar(string entrada, string transformado)
    {
        try
        {
            return _rsa.VerifyData(Encoding.UTF8.GetBytes(entrada), Convert.FromBase64String(transformado),
                HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    public void Dispose() => _rsa.Dispose();
}

/// <summary>
/// Implementación 3 del contrato: HUELLA DE INTEGRIDAD SHA-256 (hex).
/// Se usa para encadenar la bitácora de auditoría y para la huella impresa en los certificados.
/// </summary>
public sealed class Sha256IntegridadService : ICryptoService
{
    public string Algoritmo => "SHA-256";

    public string Transformar(string entrada) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(entrada)));

    public bool Verificar(string entrada, string transformado) =>
        CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(Transformar(entrada)),
            Encoding.ASCII.GetBytes(transformado.ToUpperInvariant()));
}
