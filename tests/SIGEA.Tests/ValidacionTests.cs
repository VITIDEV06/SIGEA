using SIGEA.Business.Validacion;

namespace SIGEA.Tests;

/// <summary>Pruebas de la clase de sanitización y de la clase de validación.</summary>
public class ValidacionTests
{
    [Theory]
    [InlineData("<script>alert('x')</script>Hola", "Hola")]
    [InlineData("<b>Negrita</b>  y   espacios", "Negrita y espacios")]
    [InlineData("javascript:alert(1)", "alert(1)")]
    [InlineData("&lt;img src=x onerror=alert(1)&gt;Texto", "Texto")]
    [InlineData("   ", "")]
    public void Sanitizador_Texto_EliminaContenidoPeligroso(string entrada, string esperado) =>
        Assert.Equal(esperado, Sanitizador.Texto(entrada));

    [Fact]
    public void Sanitizador_Texto_RespetaLongitudMaxima() =>
        Assert.Equal(10, Sanitizador.Texto(new string('a', 50), 10).Length);

    [Fact]
    public void Sanitizador_Nombre_AplicaFormatoTitulo() =>
        Assert.Equal("Ana María", Sanitizador.Nombre("  aNA   maRÍA "));

    [Fact]
    public void Sanitizador_Correo_NormalizaMinusculas() =>
        Assert.Equal("ana@universidad.edu", Sanitizador.Correo(" Ana@Universidad.EDU "));

    [Theory]
    [InlineData("../../web.config", "web.config")]
    [InlineData("..\\..\\appsettings.json", "appsettings.json")]
    [InlineData("foto con espacios.jpg", "fotoconespacios.jpg")]
    public void Sanitizador_NombreArchivo_EvitaPathTraversal(string entrada, string esperado) =>
        Assert.Equal(esperado, Sanitizador.NombreArchivo(entrada));

    [Theory]
    [InlineData("8-888-8888", true)]
    [InlineData("PE-12-345", true)]
    [InlineData("E-8-12345", true)]
    [InlineData("4AV-12-345", true)]
    [InlineData("8-888", false)]
    [InlineData("<script>", false)]
    [InlineData("", false)]
    public void Validador_Cedula(string cedula, bool valida) =>
        Assert.Equal(valida, Validador.EsCedulaValida(cedula));

    [Theory]
    [InlineData("usuario@universidad.edu", true)]
    [InlineData("sin-arroba.com", false)]
    [InlineData("a@b", false)]
    public void Validador_Correo(string correo, bool valido) =>
        Assert.Equal(valido, Validador.EsCorreoValido(correo));

    [Fact]
    public void Validador_Password_AceptaClaveFuerte() =>
        Assert.Empty(Validador.ValidarPassword("Sigea#2026", "admin@sigea.local"));

    [Theory]
    [InlineData("corta1!")]          // menos de 8
    [InlineData("sinmayuscula1!")]   // sin mayúscula
    [InlineData("SINMINUSCULA1!")]   // sin minúscula
    [InlineData("SinNumero!!")]      // sin número
    [InlineData("SinSimbolo123")]    // sin símbolo
    public void Validador_Password_RechazaClavesDebiles(string password) =>
        Assert.NotEmpty(Validador.ValidarPassword(password));

    [Fact]
    public void Validador_Password_NoPermiteContenerElUsuario() =>
        Assert.Contains(Validador.ValidarPassword("Victor#2026", "victor@universidad.edu"), e => e.Contains("usuario"));

    [Fact]
    public void Validador_Imagen_RechazaArchivoDisfrazado()
    {
        // Un .jpg que en realidad es texto/HTML: la firma binaria (magic bytes) no coincide.
        using var falso = new MemoryStream("<html><script>alert(1)</script></html>"u8.ToArray());
        Assert.NotNull(Validador.ValidarImagen("foto.jpg", falso.Length, falso));
    }

    [Fact]
    public void Validador_Imagen_AceptaPngReal()
    {
        byte[] png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0x0D, 0x49, 0x48, 0x44, 0x52];
        using var ms = new MemoryStream(png);
        Assert.Null(Validador.ValidarImagen("foto.png", ms.Length, ms));
    }
}
