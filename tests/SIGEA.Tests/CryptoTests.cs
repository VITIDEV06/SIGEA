using SIGEA.Business.Seguridad;
using SIGEA.Domain.Contracts;

namespace SIGEA.Tests;

/// <summary>Pruebas del contrato único <see cref="ICryptoService"/> y sus tres implementaciones.</summary>
public class CryptoTests : IDisposable
{
    private readonly string _carpeta = Path.Combine(Path.GetTempPath(), "sigea-llaves-" + Guid.NewGuid());

    [Fact]
    public void Pbkdf2_GeneraHashConSalYVerifica()
    {
        ICryptoService svc = new Pbkdf2PasswordService();
        var h1 = svc.Transformar("Clave#Segura1");
        var h2 = svc.Transformar("Clave#Segura1");

        Assert.StartsWith("PBKDF2$", h1);
        Assert.NotEqual(h1, h2);                         // sal aleatoria: mismo password, hash distinto
        Assert.True(svc.Verificar("Clave#Segura1", h1));
        Assert.False(svc.Verificar("clave#segura1", h1));
        Assert.False(svc.Verificar("Clave#Segura1", "basura"));
    }

    [Fact]
    public void Sha256_EsDeterministaYDetectaCambios()
    {
        ICryptoService svc = new Sha256IntegridadService();
        var h = svc.Transformar("hola");

        Assert.Equal(64, h.Length);
        Assert.Equal(h, svc.Transformar("hola"));
        Assert.True(svc.Verificar("hola", h));
        Assert.False(svc.Verificar("hola!", h));
    }

    [Fact]
    public void Rsa_FirmaVerificaYDetectaAlteracion()
    {
        using var svc = new RsaFirmaDigitalService(_carpeta);
        var firma = svc.Transformar("{\"folio\":\"SIGEA-2026-000001\"}");

        Assert.True(svc.Verificar("{\"folio\":\"SIGEA-2026-000001\"}", firma));
        Assert.False(svc.Verificar("{\"folio\":\"SIGEA-2026-000002\"}", firma));
        Assert.False(svc.Verificar("{\"folio\":\"SIGEA-2026-000001\"}", "no-es-base64"));
        Assert.True(File.Exists(Path.Combine(_carpeta, "sigea_privada.pem")));
    }

    [Fact]
    public void Rsa_ReutilizaLaLlaveGuardada()
    {
        string firma;
        using (var primera = new RsaFirmaDigitalService(_carpeta)) firma = primera.Transformar("dato");
        using var segunda = new RsaFirmaDigitalService(_carpeta);
        Assert.True(segunda.Verificar("dato", firma));
    }

    public void Dispose()
    {
        if (Directory.Exists(_carpeta)) Directory.Delete(_carpeta, recursive: true);
    }
}
