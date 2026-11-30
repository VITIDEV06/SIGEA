namespace SIGEA.Domain.Contracts;

/// <summary>
/// CONTRATO CRIPTOGRÁFICO ÚNICO (Programación por Interfaces).
/// Toda operación de transformación de datos del sistema (hash de contraseñas,
/// firma digital de certificados y huella de integridad de la bitácora) cumple
/// este mismo contrato. La lógica de negocio depende de la abstracción y nunca
/// de un algoritmo concreto (Principio de Inversión de Dependencias - SOLID "D").
/// Para migrar, por ejemplo, de PBKDF2 a Argon2 o de RSA a ECDSA, basta con
/// registrar una nueva implementación: no se toca la arquitectura central.
/// </summary>
public interface ICryptoService
{
    /// <summary>Nombre del algoritmo (queda registrado junto al dato transformado).</summary>
    string Algoritmo { get; }

    /// <summary>Transforma el dato de entrada (hash, firma, huella...).</summary>
    string Transformar(string entrada);

    /// <summary>Verifica que <paramref name="transformado"/> corresponde a <paramref name="entrada"/>.</summary>
    bool Verificar(string entrada, string transformado);
}

/// <summary>Claves con las que se registran las implementaciones del contrato en el contenedor de dependencias.</summary>
public static class CryptoKeys
{
    public const string Password = "password";
    public const string Firma = "firma";
    public const string Integridad = "integridad";
}
